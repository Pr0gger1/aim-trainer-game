using AimTrainer.Core;
using AimTrainer.Data;
using AimTrainer.UI;
using AimTrainer.UI.Components;
using AimTrainer.UI.Controllers;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace AimTrainer.EditorTools {
    /// <summary>
    ///     Сборка интерфейса игровой сцены: прицел, показатели тренировки и меню паузы.
    /// </summary>
    public static class GameHudComposer {
        private const float Margin = 60f;
        private const int MaxVisibleBonuses = 4;

        private static Sprite _solidSprite;

        /// <summary>Белый спрайт-заглушка: без него Image типа Filled не рисуется.</summary>
        private static Sprite SolidSprite() {
            return _solidSprite != null
                ? _solidSprite
                : _solidSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Sprites/White.png");
        }

        // ─── Корневой HUD ──────────────────────────────────────────

        public static HudController ComposeHud(LevelManager level) {
            Canvas canvas = SceneComposer.CreateCanvas("HudCanvas");
            RectTransform root = (RectTransform)canvas.transform;

            CrosshairController crosshair = ComposeCrosshair(root);
            TopBarParts topBar = ComposeTopBar(root);
            StatsParts stats = ComposeStats(root);
            WeaponParts weapon = ComposeWeaponPanel(root);
            RectTransform bonuses = ComposeBonusBar(root);

            HudController controller = canvas.gameObject.AddComponent<HudController>();
            SceneComposer.SetObjectReferences(controller,
                ("level", level),
                ("crosshair", crosshair),
                ("scoreLabel", topBar.Score),
                ("timerLabel", topBar.Timer),
                ("levelLabel", topBar.Level),
                ("hitsLabel", stats.Hits),
                ("missesLabel", stats.Misses),
                ("accuracyLabel", stats.Accuracy),
                ("comboLabel", stats.Combo),
                ("comboFill", stats.ComboFill),
                ("weaponLabel", weapon.Name),
                ("ammoLabel", weapon.Ammo),
                ("reserveLabel", weapon.Reserve),
                ("reloadFill", weapon.ReloadFill),
                ("bonusContainer", bonuses));

            return controller;
        }

        // ─── Прицел ───────────────────────────────────────────────

        private static CrosshairController ComposeCrosshair(RectTransform root) {
            UiPanel holder = UiKit.Panel(root, "Crosshair", Color.clear);
            holder.At(UiEdge.Center).Size(120, 120);

            Sprite external = ExternalCrosshair();
            Image[] segments = external != null
                ? new[] {
                    ExternalSegment(holder, external)
                }
                : DrawnSegments(holder);

            CrosshairController controller = root.gameObject.AddComponent<CrosshairController>();
            SceneComposer.SetObjectReference(controller, "crosshair", holder.Rect);
            AssignArray(controller, "segments", segments);

            return controller;
        }

        /// <summary>
        ///     Набор прицелов из Asset Store заменяет четыре нарисованных штриха.
        /// </summary>
        private static Image ExternalSegment(UiPanel holder, Sprite sprite) {
            UiPanel segment = holder.Panel("CrosshairImage", UiTheme.TextMain);
            segment.At(UiEdge.Center).Size(80, 80);
            segment.Image.sprite = sprite;
            return segment.Image;
        }

        private static Image[] DrawnSegments(UiPanel holder) {
            const float arm = 26f;
            const float offset = 30f;

            UiPanel[] parts = {
                Arm(holder, "ArmLeft", new Vector2(2f, arm), new Vector2(-offset, 0f)),
                Arm(holder, "ArmRight", new Vector2(2f, arm), new Vector2(offset, 0f)),
                Arm(holder, "ArmDown", new Vector2(arm, 2f), new Vector2(0f, -offset)),
                Arm(holder, "ArmUp", new Vector2(arm, 2f), new Vector2(0f, offset))
            };

            Image[] segments = new Image[parts.Length];
            for (int i = 0; i < parts.Length; i++)
                segments[i] = parts[i].Image;

            return segments;
        }

        private static UiPanel Arm(UiPanel parent, string name, Vector2 size, Vector2 position) {
            return parent.Panel(name, UiTheme.TextMain).At(UiEdge.Center, position.x, position.y).Size(size.x, size.y);
        }

        private static Sprite ExternalCrosshair() {
            GameAssets assets = AssetDatabase.LoadAssetAtPath<GameAssets>(GameAssets.ResourcePath);
            if (assets?.crosshairSprites == null)
                return null;

            foreach (Sprite sprite in assets.crosshairSprites) {
                if (sprite != null)
                    return sprite;
            }

            return null;
        }

        // ─── Верхняя панель ────────────────────────────────────────

        private static TopBarParts ComposeTopBar(RectTransform root) {
            UiPanel bar = UiKit.Panel(root, "TopBar", UiTheme.WithAlpha(UiTheme.Background, 0.5f));
            bar.Rect.anchorMin = new Vector2(0f, 1f);
            bar.Rect.anchorMax = new Vector2(1f, 1f);
            bar.Rect.pivot = new Vector2(0.5f, 1f);
            bar.Rect.sizeDelta = new Vector2(0f, 150f);
            bar.Rect.anchoredPosition = Vector2.zero;

            // Три подписи делят панель на доли: так они не сталкиваются
            // ни на широком экране, ни на узком окне.
            UiText level = bar.Text("LevelLabel", string.Empty)
                .Font(UiTheme.FontCaption, UiTheme.TextDim)
                .InColumn(0).VAlign(UiEdge.TopCenter, -34).Size(0, 40);

            UiText timer = bar.Text("Timer", "00:00")
                .Font(66, UiTheme.TextMain).Bold().Align(TextAlignmentOptions.Center)
                .InColumn(1).VAlign(UiEdge.TopCenter, -30).Size(0, 96);

            UiText score = bar.Text("Score", "0")
                .Font(50, UiTheme.Accent).Bold().Align(TextAlignmentOptions.Right)
                .InColumn(2).VAlign(UiEdge.TopCenter, -30).Size(0, 70);

            return new TopBarParts {
                Level = level.Label,
                Timer = timer.Label,
                Score = score.Label
            };
        }

        // ─── Статистика попаданий ──────────────────────────────────

        private static StatsParts ComposeStats(RectTransform root) {
            UiPanel panel = UiKit.Panel(root, "StatsPanel", UiTheme.WithAlpha(UiTheme.Background, 0.55f));
            panel.At(UiEdge.BottomLeft, Margin, Margin).Size(330, 190);

            UiText hits = Stat(panel, "Hits", "ПОПАДАНИЯ  0", 24, UiTheme.TextMain);
            UiText misses = Stat(panel, "Misses", "ПРОМАХИ  0", 58, UiTheme.TextDim);
            UiText accuracy = Stat(panel, "Accuracy", "ТОЧНОСТЬ  0%", 92, UiTheme.TextDim);
            UiText combo = Stat(panel, "Combo", "СЕРИЯ  —", 130, UiTheme.TextDim);

            UiPanel track = panel.Panel("ComboTrack", UiTheme.WithAlpha(UiTheme.Accent, 0.25f));
            track.At(UiEdge.MiddleLeft, 24, -130).Size(280, 4);

            Image fill = FillRect(track, "ComboFill", false);

            return new StatsParts {
                Hits = hits.Label,
                Misses = misses.Label,
                Accuracy = accuracy.Label,
                Combo = combo.Label,
                ComboFill = fill
            };
        }

        private static UiText Stat(UiPanel parent, string name, string caption, float top, Color color) {
            return parent.Text(name, caption)
                .Font(UiTheme.FontCaption, color)
                .At(UiEdge.MiddleLeft, 24, top).Size(280, 28);
        }

        // ─── Панель оружия ─────────────────────────────────────────

        private static WeaponParts ComposeWeaponPanel(RectTransform root) {
            UiPanel panel = UiKit.Panel(root, "WeaponPanel", UiTheme.WithAlpha(UiTheme.Background, 0.55f));
            panel.At(UiEdge.BottomRight, -Margin, Margin).Size(360, 160);

            UiText name = panel.Text("WeaponName", "ОРУЖИЕ")
                .Font(UiTheme.FontCaption, UiTheme.TextDim)
                .At(UiEdge.MiddleLeft, 24, 44).Size(312, 28);

            UiText ammo = panel.Text("Ammo", "0")
                .Font(46, UiTheme.TextMain).Bold().Align(TextAlignmentOptions.Center)
                .At(UiEdge.MiddleLeft, 24, -6).Size(312, 60);

            UiText reserve = panel.Text("Reserve", string.Empty)
                .Font(UiTheme.FontCaption, UiTheme.TextDim).Align(TextAlignmentOptions.Center)
                .At(UiEdge.MiddleLeft, 24, -45).Size(312, 26);

            UiPanel track = panel.Panel("ReloadTrack", UiTheme.WithAlpha(UiTheme.Accent, 0.25f));
            track.At(UiEdge.MiddleLeft, 24, -65).Size(312, 6);

            Image fill = FillRect(track, "ReloadFill", false);

            return new WeaponParts {
                Name = name.Label,
                Ammo = ammo.Label,
                Reserve = reserve.Label,
                ReloadFill = fill
            };
        }

        // ─── Активные бонусы ───────────────────────────────────────

        private static RectTransform ComposeBonusBar(RectTransform root) {
            UiPanel bar = UiKit.Panel(root, "BonusBar", Color.clear);
            bar.Rect.anchorMin = new Vector2(0.3f, 0f);
            bar.Rect.anchorMax = new Vector2(0.7f, 0f);
            bar.Rect.pivot = new Vector2(0.5f, 0f);
            bar.Rect.sizeDelta = new Vector2(0f, 130f);
            bar.Rect.anchoredPosition = new Vector2(0f, Margin + 150f);

            VerticalLayoutGroup layout = bar.GameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 6f;
            layout.childAlignment = TextAnchor.LowerCenter;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;

            return bar.Rect;
        }

        // ─── Меню паузы ───────────────────────────────────────────

        /// <summary>
        ///     Меню паузы собирается выключенным, а сам контроллер живёт на активном
        ///     объекте: на неактивном объекте Update не выполняется и Escape не сработал бы.
        /// </summary>
        public static void ComposePauseMenu(HudController hud, Transform owner) {
            Canvas canvas = SceneComposer.CreateCanvas("PauseCanvas", 10);
            canvas.gameObject.SetActive(false);

            RectTransform root = (RectTransform)canvas.transform;

            UiPanel dim = UiKit.Panel(root, "Dim", UiTheme.WithAlpha(UiTheme.Background, 0.84f));
            dim.At(UiEdge.StretchAll);

            UiPanel panel = UiKit.Panel(root, "Panel", UiTheme.Surface);
            panel.At(UiEdge.Center).Size(540, 460);

            panel.Text("Title", "ПАУЗА")
                .Font(UiTheme.FontTitle, UiTheme.TextMain).Bold().Align(TextAlignmentOptions.Center)
                .At(UiEdge.MiddleLeft, 0, 156).Size(540, 80);

            panel.Text("Subtitle", "ИГРА ПРИОСТАНОВЛЕНА")
                .Font(UiTheme.FontBody, UiTheme.TextDim).Align(TextAlignmentOptions.Center)
                .At(UiEdge.MiddleLeft, 0, 96).Size(540, 32);

            Button resume = PauseButton(panel, "ResumeButton", "ПРОДОЛЖИТЬ", 21, true,
                LevelAction.Resume);

            PauseButton(panel, "RestartButton", "НАЧАТЬ ЗАНОВО", -75, false, LevelAction.Restart);
            PauseButton(panel, "ExitButton", "ВЫЙТИ В МЕНЮ", -171, false, LevelAction.ExitToMenu);

            PauseModeController controller = owner.gameObject.AddComponent<PauseModeController>();
            SceneComposer.SetObjectReferences(controller,
                ("pauseMenu", canvas.gameObject),
                ("firstSelectedButton", resume.gameObject),
                ("hud", hud));
        }

        private static Button PauseButton(UiPanel parent, string name, string caption, float y,
            bool accent, LevelAction action) {
            UiButton button = parent.Button(name, caption, accent ? UiTheme.Accent : UiTheme.ButtonNormal)
                .At(UiEdge.MiddleLeft, 80, y).Size(380, 66);

            SceneComposer.MakeLevelActionButton(button.Button, action);
            return button.Button;
        }

        // ─── Примитивы ────────────────────────────────────────────

        /// <summary>Полоска заполнения: спрайт обязателен, иначе Filled не рисуется.</summary>
        private static Image FillRect(UiPanel track, string name, bool enabled) {
            UiPanel fill = track.Panel(name, UiTheme.Accent);
            fill.At(UiEdge.StretchAll);
            fill.Image.sprite = SolidSprite();
            fill.Image.type = Image.Type.Filled;
            fill.Image.fillMethod = Image.FillMethod.Horizontal;
            fill.Image.fillAmount = 0f;
            fill.Image.enabled = enabled;
            return fill.Image;
        }

        private static void AssignArray(Component component, string fieldName, Object[] values) {
            SerializedObject serialized = new SerializedObject(component);
            SerializedProperty property = serialized.FindProperty(fieldName);
            property.arraySize = values.Length;

            for (int i = 0; i < values.Length; i++)
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private sealed class TopBarParts {
            public TextMeshProUGUI Level;
            public TextMeshProUGUI Score;
            public TextMeshProUGUI Timer;
        }

        private sealed class StatsParts {
            public TextMeshProUGUI Accuracy;
            public TextMeshProUGUI Combo;
            public Image ComboFill;
            public TextMeshProUGUI Hits;
            public TextMeshProUGUI Misses;
        }

        private sealed class WeaponParts {
            public TextMeshProUGUI Ammo;
            public TextMeshProUGUI Name;
            public Image ReloadFill;
            public TextMeshProUGUI Reserve;
        }
    }
}