#!/usr/bin/env python3
"""Генерация звуковых эффектов и музыкальной темы для Aim Trainer.

Скрипт не требует сторонних библиотек: чистый Python, модуль `wave`.
Запуск:  python3 Tools/generate_sfx.py
Результат кладётся в Assets/Resources/Audio и импортируется Unity.
"""

from __future__ import annotations

import math
import os
import random
import struct
import wave

SAMPLE_RATE = 44100
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..")
SFX_DIR = os.path.join(ROOT, "Assets", "Resources", "Audio", "Sfx")
MUSIC_DIR = os.path.join(ROOT, "Assets", "Resources", "Audio", "Music")

random.seed(20240501)


# ─── Базовые примитивы ──────────────────────────────────────────────

def silence(duration: float) -> list[float]:
    return [0.0] * int(SAMPLE_RATE * duration)


def envelope(length: int, attack: float, decay: float) -> list[float]:
    """Огибающая: линейная атака и экспоненциальный спад."""
    values = []
    attack_samples = max(1, int(SAMPLE_RATE * attack))
    for i in range(length):
        if i < attack_samples:
            values.append(i / attack_samples)
        else:
            t = (i - attack_samples) / max(1, length - attack_samples)
            values.append(math.exp(-t / max(1e-4, decay)))
    return values


def noise(length: int) -> list[float]:
    return [random.uniform(-1.0, 1.0) for _ in range(length)]


def sine(length: int, start_hz: float, end_hz: float, phase: float = 0.0) -> list[float]:
    values = []
    for i in range(length):
        t = i / length
        hz = start_hz + (end_hz - start_hz) * t
        values.append(math.sin(phase + 2.0 * math.pi * hz * i / SAMPLE_RATE))
    return values


def square(length: int, hz: float, duty: float = 0.5) -> list[float]:
    period = SAMPLE_RATE / hz
    return [1.0 if (i % period) / period < duty else -1.0 for i in range(length)]


def lowpass(samples: list[float], cutoff_hz: float) -> list[float]:
    """Однополюсный фильтр нижних частот."""
    dt = 1.0 / SAMPLE_RATE
    rc = 1.0 / (2.0 * math.pi * cutoff_hz)
    alpha = dt / (rc + dt)
    out = []
    previous = 0.0
    for sample in samples:
        previous += alpha * (sample - previous)
        out.append(previous)
    return out


def highpass(samples: list[float], cutoff_hz: float) -> list[float]:
    dt = 1.0 / SAMPLE_RATE
    rc = 1.0 / (2.0 * math.pi * cutoff_hz)
    alpha = rc / (rc + dt)
    out = []
    previous_in = 0.0
    previous_out = 0.0
    for sample in samples:
        previous_out = alpha * (previous_out + sample - previous_in)
        previous_in = sample
        out.append(previous_out)
    return out


def mix(*layers: list[float]) -> list[float]:
    length = max(len(layer) for layer in layers)
    out = [0.0] * length
    for layer in layers:
        for i, sample in enumerate(layer):
            out[i] += sample
    return out


def apply_env(samples: list[float], attack: float, decay: float) -> list[float]:
    env = envelope(len(samples), attack, decay)
    return [samples[i] * env[i] for i in range(len(samples))]


def normalize(samples: list[float], peak: float = 0.85) -> list[float]:
    highest = max((abs(s) for s in samples), default=0.0)
    if highest < 1e-6:
        return samples
    gain = peak / highest
    return [s * gain for s in samples]


def fade_edges(samples: list[float], seconds: float = 0.01) -> list[float]:
    """Убирает щелчок на стыках при зацикливании."""
    count = int(SAMPLE_RATE * seconds)
    count = min(count, len(samples) // 2)
    for i in range(count):
        factor = i / count
        samples[i] *= factor
        samples[-1 - i] *= factor
    return samples


# ─── Звуковые эффекты ───────────────────────────────────────────────

def shot(duration: float, body_hz: float, brightness: float, snap: float) -> list[float]:
    """Выстрел: резкий шумовой фронт плюс низкий «удар» корпуса."""
    length = int(SAMPLE_RATE * duration)

    crack = apply_env(lowpass(noise(length), 1800 * brightness), 0.001, 0.035)
    crack = apply_env(crack, 0.0005, 0.03)

    body = apply_env(sine(length, body_hz * 1.6, body_hz * 0.55), 0.002, duration * 0.28)

    tail = apply_env(lowpass(noise(length), 900 * brightness), 0.004, duration * 0.35)

    mixed = mix(
        [c * 0.9 for c in crack],
        [b * 0.8 for b in body],
        [t * 0.35 * snap for t in tail],
    )
    return fade_edges(normalize(mixed))


def blip(freq: float, duration: float, decay: float, tone: float = 0.5) -> list[float]:
    length = int(SAMPLE_RATE * duration)
    body = apply_env(sine(length, freq, freq * 1.05), 0.002, decay)
    overtone = apply_env(sine(length, freq * 2.0, freq * 2.1), 0.002, decay * 0.6)
    return normalize(mix([b * (1.0 - tone) for b in body], [o * tone for o in overtone]))


def sweep(start: float, end: float, duration: float, decay: float = 0.3) -> list[float]:
    length = int(SAMPLE_RATE * duration)
    return apply_env(sine(length, start, end), 0.01, decay)


def click_sequence(click_count: int, spacing: float, freq: float = 2200.0) -> list[float]:
    """Несколько щелчков: перезарядка, подтверждения интерфейса."""
    step = max(1, int(SAMPLE_RATE * spacing))
    click_length = min(int(SAMPLE_RATE * 0.03), step)
    out = [0.0] * (step * (click_count - 1) + click_length)

    for index in range(click_count):
        body = apply_env(lowpass(noise(click_length), freq), 0.001, 0.008)
        start = index * step
        for i in range(click_length):
            out[start + i] += body[i] * (1.0 - index * 0.12)
    return normalize(out)


def build_sfx() -> dict[str, list[float]]:
    effects: dict[str, list[float]] = {}

    effects["shot_pistol"] = shot(0.22, 150.0, 1.0, 0.9)
    effects["shot_rifle"] = shot(0.16, 210.0, 1.35, 0.7)
    effects["shot_shotgun"] = shot(0.42, 105.0, 0.7, 1.4)
    effects["shot_sniper"] = mix(
        shot(0.75, 78.0, 0.55, 1.6),
        apply_env(sine(int(SAMPLE_RATE * 0.75), 320.0, 60.0), 0.002, 0.22),
    )
    effects["shot_sniper"] = normalize(effects["shot_sniper"], 0.9)

    # Попадание: короткий щелчок с металлическим призвуком.
    effects["hit"] = mix(
        blip(880.0, 0.12, 0.05),
        apply_env(lowpass(noise(int(SAMPLE_RATE * 0.06)), 4200.0), 0.001, 0.02),
    )
    effects["hit"] = normalize(effects["hit"])

    # Критическое попадание: две восходящие ноты.
    effects["critical_hit"] = normalize(mix(
        sweep(880.0, 1320.0, 0.16, 0.12),
        [0.0] * int(SAMPLE_RATE * 0.05) + sweep(1320.0, 1760.0, 0.16, 0.12),
    ))

    # Промах: глухой рассеянный удар.
    miss = apply_env(lowpass(noise(int(SAMPLE_RATE * 0.18)), 700.0), 0.002, 0.07)
    effects["miss"] = normalize(highpass(miss, 120.0), 0.55)

    # Появление мишени: мягкий короткий тон.
    effects["target_spawn"] = blip(520.0, 0.1, 0.04, tone=0.25)
    effects["target_spawn"] = [s * 0.55 for s in effects["target_spawn"]]

    effects["reload"] = click_sequence(3, 0.07)
    effects["combo"] = normalize(mix(
        sweep(660.0, 990.0, 0.18, 0.14),
        [0.0] * int(SAMPLE_RATE * 0.04) + sweep(990.0, 1320.0, 0.18, 0.14),
    ))
    effects["combo"] = [s * 0.7 for s in effects["combo"]]

    # Успешное завершение: восходящее арпеджио.
    complete = [0.0] * int(SAMPLE_RATE * 0.9)
    for index, freq in enumerate((523.25, 659.25, 783.99, 1046.50)):
        note = blip(freq, 0.35, 0.16, tone=0.35)
        offset = int(SAMPLE_RATE * 0.11 * index)
        for i, sample in enumerate(note):
            complete[offset + i] += sample * 0.8
    effects["level_complete"] = normalize(complete)

    # Провал: нисходящий мотив.
    failed = [0.0] * int(SAMPLE_RATE * 0.8)
    for index, freq in enumerate((392.0, 311.13, 233.08)):
        note = blip(freq, 0.4, 0.2, tone=0.3)
        offset = int(SAMPLE_RATE * 0.16 * index)
        for i, sample in enumerate(note):
            failed[offset + i] += sample * 0.85
    effects["level_failed"] = normalize(failed)

    effects["star_earned"] = blip(1318.5, 0.4, 0.22, tone=0.4)

    effects["ui_click"] = [s * 0.7 for s in click_sequence(1, 0.02, 3000.0)]
    effects["ui_hover"] = [s * 0.32 for s in blip(1200.0, 0.06, 0.02, tone=0.2)]

    denied = apply_env(square(int(SAMPLE_RATE * 0.16), 150.0), 0.005, 0.08)
    effects["ui_denied"] = normalize(lowpass(denied, 900.0), 0.5)

    return effects


# ─── Музыкальная тема ──────────────────────────────────────────────

def build_game_theme(bars: int = 8) -> list[float]:
    """Тёмный синтетический луп: бас, арпеджио и мягкая подушка."""
    beats_per_bar = 4
    tempo = 96.0
    beat = 60.0 / tempo
    total_beats = bars * beats_per_bar
    duration = total_beats * beat

    length = int(SAMPLE_RATE * duration)
    track = [0.0] * length

    # Пентатоника ре-минор.
    bass_notes = (73.42, 73.42, 82.41, 65.41)
    arp_notes = (220.00, 261.63, 329.63, 392.00, 440.00, 523.25)

    for beat_index in range(total_beats):
        start = int(SAMPLE_RATE * beat * beat_index)
        bar = beat_index // beats_per_bar

        # Бас на первом и третьем доле такта.
        if beat_index % 2 == 0:
            hz = bass_notes[bar % len(bass_notes)]
            note_length = int(SAMPLE_RATE * beat * 1.8)
            note = apply_env(sine(note_length, hz, hz * 0.98), 0.01, 0.55)
            for i, sample in enumerate(note):
                if start + i < length:
                    track[start + i] += sample * 0.30

        # Арпеджио шестнадцатыми.
        for sub in range(4):
            offset = start + int(SAMPLE_RATE * beat * sub / 4)
            hz = arp_notes[(beat_index * 4 + sub) % len(arp_notes)]
            note_length = int(SAMPLE_RATE * beat * 0.45)
            note = apply_env(sine(note_length, hz, hz), 0.004, 0.16)
            for i, sample in enumerate(note):
                if offset + i < length:
                    track[offset + i] += sample * 0.13

        # Подшушка — тихий шум с медленной фильтрацией.
        if beat_index % beats_per_bar == 0:
            pad_length = int(SAMPLE_RATE * beat * beats_per_bar)
            pad = apply_env(lowpass(noise(pad_length), 420.0), 0.6, 1.2)
            for i, sample in enumerate(pad):
                if start + i < length:
                    track[start + i] += sample * 0.05

    track = lowpass(track, 6000.0)
    track = fade_edges(track, 0.05)
    return normalize(track, 0.7)


# ─── Запись ─────────────────────────────────────────────────────────

def write_wav(path: str, samples: list[float]) -> None:
    os.makedirs(os.path.dirname(path), exist_ok=True)
    frames = bytearray()
    for sample in samples:
        value = max(-1.0, min(1.0, sample))
        frames += struct.pack("<h", int(value * 32767))

    with wave.open(path, "wb") as handle:
        handle.setnchannels(1)
        handle.setsampwidth(2)
        handle.setframerate(SAMPLE_RATE)
        handle.writeframes(bytes(frames))


def main() -> None:
    for name, samples in build_sfx().items():
        path = os.path.join(SFX_DIR, f"{name}.wav")
        write_wav(path, samples)
        print(f"  {name}.wav  {len(samples) / SAMPLE_RATE:.2f}s")

    theme = build_game_theme()
    write_wav(os.path.join(MUSIC_DIR, "GameTheme.wav"), theme)
    print(f"  GameTheme.wav  {len(theme) / SAMPLE_RATE:.2f}s")


if __name__ == "__main__":
    main()