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
    ///     Экран настроек (раздел 5.1 ТЗ).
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
                savePathLabel.text = $"СОХРАНЕНИЕ ПРОГРЕССА:  {Path.GetFileName(ProgressManager.SavePath)}";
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

            UiPanel root = UiKit.Panel(content, "Settings", UiTheme.WithAlpha(UiTheme.Surface, 0f));
            MakeVerticalLayout(root);

            root.SliderRow("Общая громкость", ProgressManager.MasterVolume, 0f, 1f,
                value => ProgressManager.MasterVolume = value, ApplyAudioVolumes);

            root.SliderRow("Громкость эффектов", ProgressManager.SfxVolume, 0f, 1f,
                value => ProgressManager.SfxVolume = value, ApplyAudioVolumes);

            root.SliderRow("Громкость музыки", ProgressManager.MusicVolume, 0f, 1f,
                value => ProgressManager.MusicVolume = value, ApplyAudioVolumes);

            root.SliderRow("Чувствительность мыши", ProgressManager.MouseSensitivity, 0.2f, 6f,
                value => ProgressManager.MouseSensitivity = value);

            root.SliderRow("Размер прицела", ProgressManager.CrosshairScale, 0.5f, 2f,
                value => ProgressManager.CrosshairScale = value);

            root.ToggleRow("Инверсия вертикали", ProgressManager.InvertPitch,
                value => ProgressManager.InvertPitch = value);

            root.ToggleRow("Показывать FPS", ProgressManager.ShowFps,
                value => ProgressManager.ShowFps = value);

            root.ActionRow("Сбросить прогресс", "СБРОСИТЬ", UiTheme.Hex("#3A2028"), ResetProgress);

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
                creditsLabel.text = $"КРЕДИТЫ  {ProgressManager.Credits:N0}";
        }
    }
}