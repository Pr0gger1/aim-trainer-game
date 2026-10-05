using System.IO;
using AimTrainer.Audio;
using AimTrainer.Core;
using AimTrainer.Progress;
using AimTrainer.UI.Components;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AimTrainer.UI.Controllers {
    /// <summary>
    ///     Экран настроек.
    ///     Список собирается декларативно: каждая строка — один вызов,
    ///     возвращающий готовый виджет.
    /// </summary>
    public sealed class SettingsController : MonoBehaviour {
        [SerializeField] private Transform content;
        [SerializeField] private TextMeshProUGUI creditsLabel;
        [SerializeField] private TextMeshProUGUI savePathLabel;

        private GameManager _game;

        private void Start() {
            _game = GameManager.Ensure();
            Build();

            if (savePathLabel != null) {
                // Полный путь не помещается в подвал, поэтому показываем имя файла:
                // этого достаточно, чтобы игрок нашёл сохранение вручную.
                savePathLabel.text = Localization.F(Localization.SettingsScreen.SavePath, Path.GetFileName(ProgressManager.SavePath));
            }
        }

        private void OnEnable() {
            ProgressManager.Changed += RefreshCredits;
        }

        private void OnDisable() {
            ProgressManager.Changed -= RefreshCredits;
        }

        private void Build() {
            if (content == null)
                return;

            UiPanel root = UiKit.Panel(content, "Settings", Theme.WithAlpha(Theme.Surface, 0f));
            MakeVerticalLayout(root);

            root.SliderRow(Localization.T(Localization.SettingsScreen.MasterVolume), ProgressManager.MasterVolume, 0f, 1f,
                value => ProgressManager.MasterVolume = value, ApplyAudioVolumes);

            root.SliderRow(Localization.T(Localization.SettingsScreen.SfxVolume), ProgressManager.SfxVolume, 0f, 1f,
                value => ProgressManager.SfxVolume = value, ApplyAudioVolumes);

            root.SliderRow(Localization.T(Localization.SettingsScreen.MusicVolume), ProgressManager.MusicVolume, 0f, 1f,
                value => ProgressManager.MusicVolume = value, ApplyAudioVolumes);

            root.SliderRow(Localization.T(Localization.SettingsScreen.Sensitivity), ProgressManager.MouseSensitivity, 0.2f, 6f,
                value => ProgressManager.MouseSensitivity = value);

            root.SliderRow(Localization.T(Localization.SettingsScreen.CrosshairScale), ProgressManager.CrosshairScale, 0.5f, 2f,
                value => ProgressManager.CrosshairScale = value);

            root.ToggleRow(Localization.T(Localization.SettingsScreen.InvertPitch), ProgressManager.InvertPitch,
                value => ProgressManager.InvertPitch = value);

            root.ToggleRow(Localization.T(Localization.SettingsScreen.ShowFps), ProgressManager.ShowFps,
                value => ProgressManager.ShowFps = value);

            root.ActionRow(Localization.T(Localization.SettingsScreen.ResetProgress), Localization.T(Localization.SettingsScreen.Reset), Theme.SurfaceDanger, ResetProgress);

            RefreshCredits();
        }

        private static void MakeVerticalLayout(UiPanel panel) {
            VerticalLayoutGroup layout = panel.GameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 14f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = false;
        }

        private static void ApplyAudioVolumes() {
            if (AudioManager.Exists)
                AudioManager.Instance.ApplyVolumes();
        }

        private void ResetProgress() {
            ProgressManager.ResetAll();

            AudioManager.Instance?.PlaySfx(Sfx.UiDenied);
            RefreshCredits();

            // Экран остаётся открытым, но остальные разделы перестроится
            // при следующем посещении.
            _game.RestoreSelectionFromProgress();
        }

        private void RefreshCredits() {
            if (creditsLabel != null)
                creditsLabel.text = Localization.F(Localization.Common.Credits, $"{ProgressManager.Credits:N0}");
        }
    }
}