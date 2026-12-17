using System.Collections;
using AimTrainer.Core;
using AimTrainer.Data;
using AimTrainer.Foundation;
using AimTrainer.Gameplay.Audio;
using AimTrainer.Gameplay.Scoring;
using AimTrainer.Progress;
using AimTrainer.Scoring;
using AimTrainer.UI.Toolkit;
using UnityEngine;
using UnityEngine.UIElements;

namespace AimTrainer.UI.Controllers {
    /// <summary>
    ///     Экран результатов уровня.
    ///     Показывает итоговый счёт, точность, время, попадания, промахи,
    ///     оценку звёздами и полученную награду.
    ///
    ///     Звёзды — три готовых элемента Image из разметки, а не созданные кодом:
    ///     их всегда ровно три, и появление каждой анимируется масштабом.
    /// </summary>
    public sealed class ResultsController : ToolkitScreen {
        private const int StarsPerResult = 3;

        private GameManager _game;
        private LevelResult _result;
        private Image[] _stars;
        private Button _next;

        private IEnumerator Start() {
            _game = GameManager.Ensure();
            _result = _game.LastResult;

            yield return Localization.WaitForReady();

            if (_result == null) {
                _game.GoToLevelMap();
                yield break;
            }

            if (!HasRoot) {
                Debug.LogError("[Results] UIDocument не построил дерево: " +
                               "проверьте panelSettings и visualTreeAsset на объекте сцены.");
                yield break;
            }

            if (AudioManager.Exists)
                AudioManager.Instance.PlayMusic("MenuTheme");

            Tabulate();
            Fill();
        }

        /// <summary>Подписи колонок — из таблицы переводов, значения — из результата.</summary>
        private void Tabulate() {
            SetText("title", Localization.T(Localization.Results.Title));
            SetText("scoreCaption", Localization.T(Localization.Results.Score));
            SetText("accuracyCaption", Localization.T(Localization.Results.StatAccuracy));
            SetText("timeCaption", Localization.T(Localization.Results.Time));
            SetText("hitsCaption", Localization.T(Localization.Results.StatHits));
            SetText("missesCaption", Localization.T(Localization.Results.StatMisses));
            SetText("comboCaption", Localization.T(Localization.Results.BestCombo));

            BindFooter("menu", Localization.Common.Back, MenuDestination.MainMenu);
            BindFooter("again", Localization.Common.Repeat, MenuDestination.ReloadLevel);

            _next = GetButton("next");

            if (_next == null) {
                LogMissing("next");
                return;
            }

            _next.clicked += () => ToolkitNavigation.Go(MenuDestination.StartNextLevel);
        }

        private void Fill() {
            bool passed = _result.passed;

            SetText("headline", passed
                ? Localization.T(Localization.Results.Passed)
                : Localization.T(Localization.Results.Failed));

            Label headline = GetLabel("headline");

            if (headline != null)
                headline.style.color = passed ? Theme.Positive : Theme.Negative;

            if (_game.SelectedLevel != null) {
                SetText(
                    "level", 
                    Localization.F(
                        Localization.Results.LevelLine,
                        _result.levelNumber,
                        _game.SelectedLevel.TypeLabel.ToUpperInvariant()
                    )
                );
            }

            SetText("verdict", Localization.T(StarEvaluator.KeyFor(_result.stars)).ToUpperInvariant());

            SetText("score", _result.score.ToString("N0"));
            SetText("accuracy", $"{_result.accuracy:0.#}%");
            SetText("time", _result.FormatTime());
            SetText("hits", _result.hits.ToString());
            SetText("misses", _result.misses.ToString());
            SetText("combo", _result.bestCombo.ToString());

            SetText("reward", Localization.F(Localization.Results.Reward, $"{_result.creditsAwarded:N0}"));

            Label reward = GetLabel("reward");

            if (reward != null)
                reward.style.color = _result.creditsAwarded > 0 ? Theme.Positive : Theme.TextDim;

            SetText("note", BuildRecordNote() + BuildBestTimeNote());

            FillStars();
            SetupNextLevel();
        }

        /// <summary>Подсказывает, чего не хватило до зачёта, либо сообщает о новом рекорде.</summary>
        private string BuildRecordNote() {
            LevelEntity level = _game.SelectedLevel;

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

        private void FillStars() {
            _stars = new[] {Get<Image>("star0"), Get<Image>("star1"), Get<Image>("star2")};

            for (int i = 0; i < StarsPerResult; i++) {
                Image star = _stars[i];

                if (star == null)
                    continue;

                bool filled = i < _result.stars;

                star.sprite = ToolkitImages.Star;
                star.tintColor = filled ? Theme.Star : Theme.StarEmpty;
            }

            StartCoroutine(RevealStars());
        }

        /// <summary>Появление звезды с небольшой задержкой: подчёркивает награду.</summary>
        private IEnumerator RevealStars() {
            for (int i = 0; i < StarsPerResult; i++)
                SetStarScale(i, i < _result.stars ? 0.3f : 0.6f);

            float elapsed = 0f;

            while (elapsed < 0.18f * StarsPerResult + 0.25f) {
                elapsed += Time.unscaledDeltaTime;

                for (int i = 0; i < StarsPerResult; i++) {
                    if (i >= _result.stars)
                        continue;

                    float progress = Mathf.Clamp01((elapsed - i * 0.18f) / 0.25f);
                    float scale = Mathf.Lerp(0.3f, 1f, 1f - (1f - progress) * (1f - progress));

                    SetStarScale(i, scale);
                }

                yield return null;
            }

            for (int i = 0; i < StarsPerResult; i++)
                SetStarScale(i, i < _result.stars ? 1f : 0.6f);
        }

        private void SetStarScale(int index, float scale) {
            if (_stars == null || _stars[index] == null)
                return;

            _stars[index].style.scale = new Scale(new Vector2(scale, scale));
        }

        private void SetupNextLevel() {
            if (_next == null)
                return;

            Show(_next, _result.passed);

            if (!_result.passed)
                return;

            LevelEntity next = _game.Database != null
                ? _game.Database.FindLevel(_result.levelNumber + 1)
                : null;

            bool available = next != null && ProgressManager.IsUnlocked(next.number);

            _next.SetEnabled(available);
            _next.text = available
                ? Localization.T(Localization.Common.Next)
                : Localization.T(Localization.Common.LevelsLocked);
        }
    }
}
