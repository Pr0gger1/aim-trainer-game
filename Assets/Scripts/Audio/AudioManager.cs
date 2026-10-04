using System.Collections.Generic;
using AimTrainer.Data;
using AimTrainer.Progress;
using UnityEngine;

namespace AimTrainer.Audio
{
    /// <summary>Звуковые события приложения (раздел 14 ТЗ).</summary>
    public enum Sfx
    {
        ShotPistol,
        ShotRifle,
        ShotShotgun,
        ShotSniper,
        Hit,
        CriticalHit,
        Miss,
        TargetSpawn,
        Reload,
        Combo,
        LevelComplete,
        LevelFailed,
        StarEarned,
        UiClick,
        UiHover,
        UiDenied
    }

    /// <summary>
    /// Управление звуковым сопровождением (раздел 16 ТЗ).
    /// Однократный экземпляр живёт между сценами: пул источников для эффектов
    /// и отдельный источник для музыки с плавным переходом.
    /// </summary>
    public sealed class AudioManager : MonoBehaviour
    {
        private const int SfxVoices = 12;
        private const string SfxFolder = "Audio/Sfx/";
        private const string MusicFolder = "Audio/Music/";

        private static readonly Dictionary<Sfx, string> ClipNames = new()
        {
            [Sfx.ShotPistol] = "shot_pistol",
            [Sfx.ShotRifle] = "shot_rifle",
            [Sfx.ShotShotgun] = "shot_shotgun",
            [Sfx.ShotSniper] = "shot_sniper",
            [Sfx.Hit] = "hit",
            [Sfx.CriticalHit] = "critical_hit",
            [Sfx.Miss] = "miss",
            [Sfx.TargetSpawn] = "target_spawn",
            [Sfx.Reload] = "reload",
            [Sfx.Combo] = "combo",
            [Sfx.LevelComplete] = "level_complete",
            [Sfx.LevelFailed] = "level_failed",
            [Sfx.StarEarned] = "star_earned",
            [Sfx.UiClick] = "ui_click",
            [Sfx.UiHover] = "ui_hover",
            [Sfx.UiDenied] = "ui_denied"
        };

        private static readonly Dictionary<Sfx, AudioClip> Cache = new();

        private readonly List<AudioSource> _voices = new();

        private AudioSource _musicSource;
        private AudioSource _uiSource;
        private Coroutine _musicFade;

        public static AudioManager Instance { get; private set; }

        public static bool Exists => Instance != null;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            CreateVoices();
            ApplyVolumes();
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        private void CreateVoices()
        {
            for (int i = 0; i < SfxVoices; i++)
            {
                var voice = gameObject.AddComponent<AudioSource>();
                voice.playOnAwake = false;
                voice.spatialBlend = 0f;
                voice.volume = 1f;
                _voices.Add(voice);
            }

            _uiSource = gameObject.AddComponent<AudioSource>();
            _uiSource.playOnAwake = false;
            _uiSource.spatialBlend = 0f;

            _musicSource = gameObject.AddComponent<AudioSource>();
            _musicSource.playOnAwake = false;
            _musicSource.spatialBlend = 0f;
            _musicSource.loop = true;
        }

        /// <summary>Применяет громкости из сохранённых настроек.</summary>
        public void ApplyVolumes()
        {
            float master = ProgressManager.MasterVolume;
            float sfx = ProgressManager.SfxVolume * master;
            float music = ProgressManager.MusicVolume * master;

            foreach (AudioSource voice in _voices)
                voice.volume = sfx;

            _uiSource.volume = sfx * 0.7f;
            _musicSource.volume = music;
        }

        /// <summary>Проигрывает эффект из ближайшего свободного голоса.</summary>
        public void PlaySfx(Sfx sfx, float volumeScale = 1f, float pitchJitter = 0f)
        {
            AudioClip clip = ResolveClip(sfx);
            if (clip == null)
                return;

            AudioSource voice = FindFreeVoice();
            if (voice == null)
                return;

            voice.pitch = 1f + UnityEngine.Random.Range(-pitchJitter, pitchJitter);
            voice.PlayOneShot(clip, Mathf.Clamp01(volumeScale));
        }

        /// <summary>
        /// Выбирает источник звука: сначала ассеты из Asset Store, затем сгенерированные.
        /// Случайный выбор из набора даёт разнообразие без ручной настройки.
        /// </summary>
        private static AudioClip ResolveClip(Sfx sfx)
        {
            GameAssets assets = GameAssetsAccess.Current;

            if (assets != null)
            {
                AudioClip[] set = CategoryFor(sfx) switch
                {
                    SfxCategory.Shot => assets.shotSounds,
                    SfxCategory.Impact => assets.impactSounds,
                    SfxCategory.Interface => assets.uiSounds,
                    SfxCategory.Complete => assets.completeSounds,
                    _ => null
                };

                AudioClip picked = GameAssetsAccess.Pick(set);
                if (picked != null)
                    return picked;
            }

            return LoadClip(sfx);
        }

        private enum SfxCategory
        {
            None,
            Shot,
            Impact,
            Interface,
            Complete
        }

        private static SfxCategory CategoryFor(Sfx sfx)
        {
            switch (sfx)
            {
                case Sfx.ShotPistol:
                case Sfx.ShotRifle:
                case Sfx.ShotShotgun:
                case Sfx.ShotSniper:
                    return SfxCategory.Shot;

                case Sfx.Hit:
                case Sfx.CriticalHit:
                case Sfx.Miss:
                case Sfx.Reload:
                case Sfx.TargetSpawn:
                case Sfx.Combo:
                    return SfxCategory.Impact;

                case Sfx.LevelComplete:
                case Sfx.LevelFailed:
                case Sfx.StarEarned:
                    return SfxCategory.Complete;

                default:
                    return SfxCategory.Interface;
            }
        }

        /// <summary>Проигрывает эффект, выбирая звук оружия по его типу.</summary>
        public void PlayShot(WeaponDefinition weapon)
        {
            if (weapon == null)
                return;

            float jitter = weapon.pellets > 1 ? 0.06f : 0.04f;
            PlaySfx(ShotSoundFor(weapon.id), 1f, jitter);
        }

        public static Sfx ShotSoundFor(string weaponId)
        {
            switch (weaponId)
            {
                case "rifle": return Sfx.ShotRifle;
                case "shotgun": return Sfx.ShotShotgun;
                case "sniper": return Sfx.ShotSniper;
                default: return Sfx.ShotPistol;
            }
        }

        /// <summary>Запускает фоновую музыку с плавным нарастанием громкости.</summary>
        public void PlayMusic(string clipName, float fadeSeconds = 1.2f)
        {
            if (string.IsNullOrEmpty(clipName))
                return;

            AudioClip clip = GameAssetsAccess.Current != null ? GameAssetsAccess.Current.gameMusic : null;
            clip ??= Resources.Load<AudioClip>(MusicFolder + clipName);

            if (clip == null)
            {
                Debug.LogWarning($"[AudioManager] Музыка '{clipName}' не найдена.");
                return;
            }


            if (_musicSource.clip == clip && _musicSource.isPlaying)
                return;

            if (_musicFade != null)
                StopCoroutine(_musicFade);

            _musicFade = StartCoroutine(CrossfadeTo(clip, fadeSeconds));
        }

        public void StopMusic(float fadeSeconds = 0.8f)
        {
            if (_musicFade != null)
                StopCoroutine(_musicFade);

            _musicFade = StartCoroutine(FadeOutAndStop(fadeSeconds));
        }

        private System.Collections.IEnumerator CrossfadeTo(AudioClip clip, float fadeSeconds)
        {
            if (_musicSource.isPlaying)
                yield return FadeOutAndStop(fadeSeconds * 0.5f);

            _musicSource.clip = clip;
            _musicSource.Play();

            yield return FadeIn(fadeSeconds * 0.5f);
            _musicFade = null;
        }

        private System.Collections.IEnumerator FadeIn(float duration)
        {
            float target = ProgressManager.MusicVolume * ProgressManager.MasterVolume;
            yield return RampVolume(target, duration);
        }

        private System.Collections.IEnumerator FadeOutAndStop(float duration)
        {
            yield return RampVolume(0f, duration);
            _musicSource.Stop();
            _musicFade = null;
        }

        private System.Collections.IEnumerator RampVolume(float target, float duration)
        {
            float start = _musicSource.volume;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;

                float progress = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
                _musicSource.volume = Mathf.Lerp(start, target, progress);

                yield return null;
            }

            _musicSource.volume = target;
        }

        private AudioSource FindFreeVoice()
        {
            foreach (AudioSource voice in _voices)
            {
                if (!voice.isPlaying)
                    return voice;
            }

            return _voices.Count > 0 ? _voices[0] : null;
        }

        /// <summary>
        /// Кэшируются только найденные клипы. Неудачная попытка не запоминается:
        /// сразу после входа в Play Mode ресурсы бывают недоступны,
        /// и закэшированный null оставил бы игру без звука навсегда.
        /// </summary>
        private static AudioClip LoadClip(Sfx sfx)
        {
            if (Cache.TryGetValue(sfx, out AudioClip cached))
                return cached;

            if (!ClipNames.TryGetValue(sfx, out string clipName))
                return null;

            AudioClip clip = Resources.Load<AudioClip>(SfxFolder + clipName);
            if (clip == null)
                return null;

            Cache[sfx] = clip;
            return clip;
        }
    }
}