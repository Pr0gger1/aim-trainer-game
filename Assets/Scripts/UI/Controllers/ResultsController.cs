using AimTrainer.Audio;
using AimTrainer.Core;
using AimTrainer.Data;
using AimTrainer.Progress;
using AimTrainer.Scoring;
using AimTrainer.UI.Components;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AimTrainer.UI.Controllers
{
    /// <summary>
    /// Экран результатов уровня (раздел 13 ТЗ).
    /// Показывает итоговый счёт, точность, время, попадания, промахи,
    /// оценку звёздами и полученную награду.
    /// </summary>
    public sealed class ResultsController : MonoBehaviour
    {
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

        private void Start()
        {
            _game = GameManager.Ensure();
            _result = _game.LastResult;

            if (_result == null)
            {
                _game.GoToLevelMap();
                return;
            }

            if (AudioManager.Exists)
                AudioManager.Instance.PlayMusic("MenuTheme");

            Fill();
        }

        private void Fill()
        {
            bool passed = _result.passed;

            if (titleLabel != null)
            {
                titleLabel.text = passed ? "ИСПЫТАНИЕ ПРОЙДЕНО" : "ИСПЫТАНИЕ НЕ ЗАЧТЕНО";
                titleLabel.color = passed ? UiTheme.Positive : UiTheme.Negative;
            }

            if (levelLabel != null && _game.SelectedLevel != null)
            {
                levelLabel.text =
                    $"УРОВЕНЬ {_result.levelNumber}  ·  {_game.SelectedLevel.TypeLabel.ToUpperInvariant()}";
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

            if (rewardLabel != null)
            {
                rewardLabel.text = $"НАГРАДА  +{_result.creditsAwarded:N0}";
                rewardLabel.color = _result.creditsAwarded > 0 ? UiTheme.Positive : UiTheme.TextDim;
            }

            if (recordLabel != null)
                recordLabel.text = BuildRecordNote() + BuildBestTimeNote();

            SetupNextLevel();
        }

        /// <summary>Подсказывает, чего не хватило до зачёта, либо сообщает о новом рекорде.</summary>
        private string BuildRecordNote()
        {
            LevelDefinition level = _game.SelectedLevel;
            if (level == null)
                return string.Empty;

            int best = ProgressManager.BestScoreFor(_result.levelNumber);

            if (_result.stars <= 0)
            {
                bool accuracyFailed = _result.accuracy < level.minAccuracy;
                string reason = accuracyFailed
                    ? $"точность ниже требуемых {level.minAccuracy:0}%"
                    : $"нужно {level.scoreOneStar:N0} очков";

                return $"Не зачтено: {reason}. Порог зачёта — {level.scoreOneStar:N0} очков.";
            }

            if (_result.score >= best)
                return $"НОВЫЙ РЕКОРД  {_result.score:N0}";

            return $"Рекорд уровня  {best:N0}";
        }

        /// <summary>Показывает лучшее время уровня, если оно уже зафиксировано.</summary>
        private string BuildBestTimeNote()
        {
            float best = ProgressManager.BestTimeFor(_result.levelNumber);
            return best > 0f ? $"   ·   Лучшее время  {LevelResult.FormatSeconds(best)}" : string.Empty;
        }

        private void BuildStars()
        {
            if (starsContainer == null)
                return;

            for (int i = starsContainer.childCount - 1; i >= 0; i--)
                Destroy(starsContainer.GetChild(i).gameObject);

            const float spacing = 120f;

            for (int i = 0; i < StarsPerResult; i++)
            {
                bool filled = i < _result.stars;

                UiText star = UiKit.Label(starsContainer, $"Star{i}", "★")
                    .Font(76, filled ? UiTheme.Hex("#1A1408") : UiTheme.Hex("#2A3345"))
                    .Bold().Align(TextAlignmentOptions.Center)
                    .At(UiEdge.Center, (i - 1) * spacing).Size(96, 96);

                star.GameObject.AddComponent<StarReveal>().Play(i, filled);
            }
        }

        private const int StarsPerResult = 3;

        private void SetupNextLevel()
        {
            if (nextLevelButton == null)
                return;

            LevelDefinition next = _game.Database != null ? _game.Database.FindLevel(_result.levelNumber + 1) : null;

            bool available = next != null && ProgressManager.IsUnlocked(next);

            nextLevelButton.interactable = available;
            if (nextLevelCaption != null)
                nextLevelCaption.text = available ? "СЛЕДУЮЩИЙ УРОВЕНЬ" : "УРОВНИ ЗАКРЫТЫ";
        }

        private static void Set(TextMeshProUGUI label, string value)
        {
            if (label != null)
                label.text = value;
        }
    }

    /// <summary>Появление звезды результата с небольшой задержкой.</summary>
    public sealed class StarReveal : MonoBehaviour
    {
        public void Play(int index, bool filled)
        {
            if (!filled)
            {
                transform.localScale = Vector3.one * 0.6f;
                return;
            }

            StartCoroutine(Animate(index));
        }

        private System.Collections.IEnumerator Animate(int index)
        {
            float delay = index * 0.18f;

            while (delay > 0f)
            {
                delay -= Time.unscaledDeltaTime;
                yield return null;
            }

            float elapsed = 0f;
            const float duration = 0.25f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);
                float scale = Mathf.Lerp(0.3f, 1f, 1f - (1f - progress) * (1f - progress));

                transform.localScale = Vector3.one * scale;
                yield return null;
            }
        }
    }
}