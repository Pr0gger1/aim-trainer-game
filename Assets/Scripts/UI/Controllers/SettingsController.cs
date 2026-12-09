using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using AimTrainer.Core;
using AimTrainer.Foundation;
using AimTrainer.Gameplay.Audio;
using AimTrainer.Progress;
using AimTrainer.UI.Toolkit;
using UnityEngine;
using UnityEngine.UIElements;

namespace AimTrainer.UI.Controllers {
    /// <summary>
    ///     Экран настроек.
    ///     Строки — общие шаблоны UXML (ползунок, тумблер, действие), поэтому
    ///     пять одинаковых по устройству настроек не собираются кодом по одной.
    ///     Контроллер только связывает элементы с прогрессом.
    /// </summary>
    public sealed class SettingsController : ToolkitScreen {
        private readonly List<SliderBinding> _sliders = new List<SliderBinding>();
        private readonly List<ToggleBinding> _toggles = new List<ToggleBinding>();

        private IEnumerator Start() {
            yield return Localization.WaitForReady();

            // Менеджер создаёт GameManager и AudioManager, если их ещё нет
            // в сцене: экран может открыться первым.
            GameManager.Ensure();

            if (!HasRoot) {
                Debug.LogError("[Settings] UIDocument не построил дерево: " +
                               "проверьте panelSettings и visualTreeAsset на объекте сцены.");
                yield break;
            }

            BindHeader(Localization.SettingsScreen.Title, Localization.SettingsScreen.Subtitle);
            BindSliders();
            BindToggles();
            BindButtons();

            ProgressManager.Changed += RefreshSummary;
            RefreshSummary();
        }

        private void OnDisable() {
            ProgressManager.Changed -= RefreshSummary;
        }

        private void BindSliders() {
            BindSlider("masterVolume", Localization.SettingsScreen.MasterVolume, 0f, 1f,
                () => ProgressManager.MasterVolume,
                value => ProgressManager.MasterVolume = value,
                ApplyAudioVolumes);

            BindSlider("sfxVolume", Localization.SettingsScreen.SfxVolume, 0f, 1f,
                () => ProgressManager.SfxVolume,
                value => ProgressManager.SfxVolume = value,
                ApplyAudioVolumes);

            BindSlider("musicVolume", Localization.SettingsScreen.MusicVolume, 0f, 1f,
                () => ProgressManager.MusicVolume,
                value => ProgressManager.MusicVolume = value,
                ApplyAudioVolumes);

            BindSlider("sensitivity", Localization.SettingsScreen.Sensitivity, 0.2f, 6f,
                () => ProgressManager.MouseSensitivity,
                value => ProgressManager.MouseSensitivity = value);

            BindSlider("crosshairScale", Localization.SettingsScreen.CrosshairScale, 0.5f, 2f,
                () => ProgressManager.CrosshairScale,
                value => ProgressManager.CrosshairScale = value);
        }

        private void BindToggles() {
            BindToggle("invertPitch", Localization.SettingsScreen.InvertPitch,
                () => ProgressManager.InvertPitch,
                value => ProgressManager.InvertPitch = value);

            BindToggle("showFps", Localization.SettingsScreen.ShowFps,
                () => ProgressManager.ShowFps,
                value => ProgressManager.ShowFps = value);
        }

        private void BindButtons() {
            BindFooter("back", Localization.Common.Back, MenuDestination.MainMenu);

            VisualElement resetRow = Get("reset");
            Button reset = resetRow?.Q<Button>("action");

            if (reset == null) {
                LogMissing("reset.action");
                return;
            }

            reset.text = Localization.T(Localization.SettingsScreen.Reset);
            HookFeedback(reset);
            reset.clicked += ResetProgress;
        }

        private void BindSlider(string rowName, string captionKey, float minimum, float maximum,
            Func<float> read, Action<float> write, Action onApplied = null) {
            VisualElement row = Get(rowName);
            Slider slider = row?.Q<Slider>("slider");

            if (slider == null) {
                Debug.LogWarning($"[Settings] В шаблоне строки '{rowName}' нет Slider.");
                return;
            }

            SetCaption(row, captionKey);

            slider.lowValue = minimum;
            slider.highValue = maximum;

            // Значение выставляется до подписки: иначе первый же SetValue
            // записал бы настройку обратно в прогресс и сохранил файл при открытии.
            slider.SetValueWithoutNotify(Mathf.Clamp(read(), minimum, maximum));
            slider.RegisterValueChangedCallback(evt => {
                write(evt.newValue);
                onApplied?.Invoke();
            });

            _sliders.Add(new SliderBinding(slider, read, minimum, maximum));
        }

        private void BindToggle(string rowName, string captionKey, Func<bool> read, Action<bool> write) {
            VisualElement row = Get(rowName);
            Toggle toggle = row?.Q<Toggle>("toggle");

            if (toggle == null) {
                Debug.LogWarning($"[Settings] В шаблоне строки '{rowName}' нет Toggle.");
                return;
            }

            SetCaption(row, captionKey);
            toggle.SetValueWithoutNotify(read());
            toggle.RegisterValueChangedCallback(evt => write(evt.newValue));

            _toggles.Add(new ToggleBinding(toggle, read));
        }

        /// <summary>Возвращает элементы к значениям прогресса после сброса настроек.</summary>
        private void SyncControls() {
            foreach (SliderBinding binding in _sliders)
                binding.Slider.SetValueWithoutNotify(Mathf.Clamp(binding.Read(), binding.Minimum, binding.Maximum));

            foreach (ToggleBinding binding in _toggles)
                binding.Toggle.SetValueWithoutNotify(binding.Read());
        }

        private void RefreshSummary() {
            SetText("savePath", Localization.F(Localization.SettingsScreen.SavePath,
                Path.GetFileName(ProgressManager.SavePath)));

            SetText("credits", Localization.F(Localization.Common.Credits, $"{ProgressManager.Credits:N0}"));
        }

        private void ResetProgress() {
            ProgressManager.ResetAll();

            if (AudioManager.Exists)
                AudioManager.Instance.PlaySfx(Sfx.UiDenied);

            GameManager.Instance?.RestoreSelectionFromProgress();

            SyncControls();
            RefreshSummary();
        }

        private void SetCaption(VisualElement row, string captionKey) {
            Label caption = row?.Q<Label>("caption");

            if (caption != null)
                caption.text = Localization.T(captionKey);
        }

        private static void ApplyAudioVolumes() {
            if (AudioManager.Exists)
                AudioManager.Instance.ApplyVolumes();
        }

        private readonly struct SliderBinding {
            public SliderBinding(Slider slider, Func<float> read, float minimum, float maximum) {
                Slider = slider;
                Read = read;
                Minimum = minimum;
                Maximum = maximum;
            }

            public Slider Slider { get; }
            public Func<float> Read { get; }
            public float Minimum { get; }
            public float Maximum { get; }
        }

        private readonly struct ToggleBinding {
            public ToggleBinding(Toggle toggle, Func<bool> read) {
                Toggle = toggle;
                Read = read;
            }

            public Toggle Toggle { get; }
            public Func<bool> Read { get; }
        }
    }
}
