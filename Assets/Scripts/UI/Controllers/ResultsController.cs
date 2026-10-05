using System.Collections;
using AimTrainer.Audio;
using AimTrainer.Core;
using AimTrainer.Data;
using AimTrainer.Progress;
using AimTrainer.Scoring;
using AimTrainer.UI.Components;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AimTrainer.UI.Controllers {
    /// <summary>
    ///     Экран результатов уровня.
    ///     Показывает итоговый счёт, точность, время, попадания, промахи,
    ///     оценку звёздами и полученную награду.
    /// </summary>
    public sealed class ResultsController : MonoBehaviour {
        private const int StarsPerResult = 3;
        [SerializeField] private TextMeshProUGUI titleLabel;
        [SerializeField] private TextMeshProUGUI levelLabel;
        [SerializeField] private TextMeshProUGUI verdictLabel;
        [SerializeField] private RectTransform starsContainer;
        [SerializeField] private Button nextLevelButton;
        [SerializeField] private TextMeshProUGUI nextLevelCaption;

        [SerializeField] private TextMeshProUGUI scoreLabel;
        [SerializeField] private TextMeshProUGUI accuracyLabel;
        [SerializeField] private TextMeshProUGUI timeLabel;
        [SerializeField] private TextMeshProUGUI hitsLabel;
        [SerializeField] private TextMeshProUGUI missesLabel;
        [SerializeField] private TextMeshProUGUI comboLabel;
        [SerializeField] private TextMeshProUGUI rewardLabel;
        [SerializeField] private TextMeshProUGUI recordLabel;

        private GameManager _game;
        private LevelResult _result;

        private void Start() {
            _game = GameManager.Ensure();
            _result = _game.LastResult;

            if (_result == null) {
                _game.GoToLevelMap();
                return;
            }

            if (AudioManager.Exists)
                AudioManager.Instance.PlayMusic("MenuTheme");

            Fill();
        }

        private void Fill() {
            bool passed = _result.passed;

            if (titleLabel != null) {
                titleLabel.text = passed ? Localization.T(Localization.Results.Passed) : Localization.T(Localization.Results.Failed);
                titleLabel.color = passed ? Theme.Positive : Theme.Negative;
            }

            if (levelLabel != null && _game.SelectedLevel != null) {
                levelLabel.text =
                    Localization.F(Localization.Results.LevelLine,
                        _result.levelNumber,
                        _game.SelectedLevel.TypeLabel.ToUpperInvariant());
            }

            if (verdictLabel != null)
                verdictLabel.text = StarEvaluator.Label(_result.stars).ToUpperInvariant();

            BuildStars();

            Set(scoreLabel, _result.score.ToString("N0"));
            Set(accuracyLabel, $"{_result.accuracy:0.#}%");
            Set(timeLabel, _result.FormatTime());
            Set(hitsLabel, _result.hits.ToString());
            Set(missesLabel, _result.misses.ToString());
            Set(comboLabel, _result.bestCombo.ToString());

            if (rewardLabel != null) {
                rewardLabel.text = Localization.F(Localization.Results.Reward, $"{_result.creditsAwarded:N0}");
                rewardLabel.color = _result.creditsAwarded > 0 ? Theme.Positive : Theme.TextDim;
            }

            if (recordLabel != null)
                recordLabel.text = BuildRecordNote() + BuildBestTimeNote();

            SetupNextLevel();
        }

        /// <summary>Подсказывает, чего не хватило до зачёта, либо сообщает о новом рекорде.</summary>
        private string BuildRecordNote() {
            LevelDefinition level = _game.SelectedLevel;
            if (level == null)
                return string.Empty;

            int best = ProgressManager.BestScoreFor(_result.levelNumber);

            if (_result.stars <= 0) {
                bool accuracyFailed = _result.accuracy < level.minAccuracy;
                string reason = accuracyFailed
                    ? Localization.F(Localization.Results.ReasonAccuracy, $"{level.minAccuracy:0}")
                    : Localization.F(Localization.Results.ReasonScore, $"{level.scoreOneStar:N0}");

                return Localization.F(Localization.Results.NotCounted, reason, $"{level.scoreOneStar:N0}");
            }

            if (_result.score >= best)
                return Localization.F(Localization.Results.NewRecord, $"{_result.score:N0}");

            return Localization.F(Localization.Results.BestScore, $"{best:N0}");
        }

        /// <summary>Показывает лучшее время уровня, если оно уже зафиксировано.</summary>
        private string BuildBestTimeNote() {
            float best = ProgressManager.BestTimeFor(_result.levelNumber);
            return best > 0f
                ? Localization.F(Localization.Results.BestTime, LevelResult.FormatSeconds(best))
                : string.Empty;
        }

        private void BuildStars() {
            if (starsContainer == null)
                return;

            for (int i = starsContainer.childCount - 1; i >= 0; i--)
                Destroy(starsContainer.GetChild(i).gameObject);

            const float spacing = 120f;

            for (int i = 0; i < StarsPerResult; i++) {
                bool filled = i < _result.stars;

                UiText star = UiKit.Label(starsContainer, $"Star{i}", "★")
                    .Font(76, filled ? Theme.OnAccent : Theme.StarEmpty)
                    .Bold().Align(TextAlignmentOptions.Center)
                    .At(UiEdge.Center, (i - 1) * spacing).Size(96, 96);

                star.GameObject.AddComponent<StarReveal>().Play(i, filled);
            }
        }

        private void SetupNextLevel() {
            if (nextLevelButton == null)
                return;

            LevelDefinition next = _game.Database != null ? _game.Database.FindLevel(_result.levelNumber + 1) : null;

            bool available = next != null && ProgressManager.IsUnlocked(next);

            nextLevelButton.interactable = available;
            if (nextLevelCaption != null)
                nextLevelCaption.text = available ? Localization.T(Localization.Common.Next) : Localization.T(Localization.Common.LevelsLocked);
        }

        private static void Set(TextMeshProUGUI label, string value) {
            if (label != null)
                label.text = value;
        }
    }

    /// <summary>Появление звезды результата с небольшой задержкой.</summary>
    public sealed class StarReveal : MonoBehaviour {
        public void Play(int index, bool filled) {
            if (!filled) {
                transform.localScale = Vector3.one * 0.6f;
                return;
            }

            StartCoroutine(Animate(index));
        }

        private IEnumerator Animate(int index) {
            float delay = index * 0.18f;

            while (delay > 0f) {
                delay -= Time.unscaledDeltaTime;
                yield return null;
            }

            float elapsed = 0f;
            const float duration = 0.25f;

            while (elapsed < duration) {
                elapsed += Time.unscaledDeltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);
                float scale = Mathf.Lerp(0.3f, 1f, 1f - (1f - progress) * (1f - progress));

                transform.localScale = Vector3.one * scale;
                yield return null;
            }
        }
    }
}