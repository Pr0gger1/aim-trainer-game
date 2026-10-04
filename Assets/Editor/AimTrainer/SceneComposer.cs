using AimTrainer.Core;
using AimTrainer.UI;
using AimTrainer.UI.Components;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AimTrainer.EditorTools
{
    /// <summary>
    /// Общие приёмы сборки сцен из кода: камера, канвас, прокручиваемый
    /// список, кнопки навигации. Вёрстка описана декларативно через UiKit,
    /// поэтому экраны собираются однородно и без ручной арифметики якорей.
    /// </summary>
    public static class SceneComposer
    {
        public const string ScenesFolder = "Assets/Scenes";

        private static readonly Vector2 ReferenceResolution = new(1920f, 1080f);

        /// <summary>Отступ между полосой и краем экрана.</summary>
        private const float BandInset = 24f;

        public static void NewScene() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        public static void Save(string sceneName) =>
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), $"{ScenesFolder}/{sceneName}.unity");

        // ─── Базовая обстановка сцены ──────────────────────────────

        /// <summary>Камера с однотонным фоном в стилистике приложения.</summary>
        public static Camera CreateCamera()
        {
            var host = new GameObject("Main Camera");
            host.tag = "MainCamera";
            host.transform.position = new Vector3(0f, 1f, -10f);

            var camera = host.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = UiTheme.Background;
            camera.orthographic = true;

            host.AddComponent<AudioListener>();
            return camera;
        }

        public static void CreateEventSystem()
        {
            var host = new GameObject("EventSystem");
            host.AddComponent<EventSystem>();
            host.AddComponent<InputSystemUIInputModule>();
        }

        /// <summary>
        /// Хост игрового менеджера. Он переживает смену сцены, поэтому кнопки
        /// могут ссылаться на него постоянными слушателями.
        /// </summary>
        public static Core.GameManager CreateGameManager()
        {
            var host = new GameObject("GameManager");
            return host.AddComponent<Core.GameManager>();
        }

        public static Canvas CreateCanvas(string name, int sortOrder = 0)
        {
            var host = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            host.layer = LayerMask.NameToLayer("UI");

            var canvas = host.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortOrder;

            var scaler = host.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            scaler.matchWidthOrHeight = 0.5f;

            return canvas;
        }

        /// <summary>Превращает кнопку в кнопку навигации по разделам игры.</summary>
        public static NavigationButton MakeNavigationButton(Button button, MenuDestination destination)
        {
            var link = button.gameObject.AddComponent<NavigationButton>();
            SetEnum(link, "destination", (int)destination);
            return link;
        }

        /// <summary>Превращает кнопку в кнопку действия меню паузы.</summary>
        public static LevelActionButton MakeLevelActionButton(Button button, LevelAction action)
        {
            var relay = button.gameObject.AddComponent<LevelActionButton>();
            SetEnum(relay, "action", (int)action);
            return relay;
        }

        // ─── Элементы экранов ──────────────────────────────────────

        /// <summary>Заголовок экрана с подзаголовком и акцентной линией.</summary>
        public static TextMeshProUGUI CreateHeader(Transform parent, string title, string subtitle,
            float topInset = 40f)
        {
            UiPanel header = UiKit.Panel(parent, "Header", UiTheme.WithAlpha(UiTheme.Surface, 0.75f));
            header.At(UiEdge.TopCenter, 0f, -topInset).Size(1600, 150);

            UiText titleLabel = header.Text("Title", title)
                .Font(UiTheme.FontTitle, UiTheme.TextMain).Bold().Align(TextAlignmentOptions.Center)
                .At(UiEdge.StretchTop).Size(0, 84);

            if (!string.IsNullOrEmpty(subtitle))
            {
                header.Text("Subtitle", subtitle)
                    .Font(UiTheme.FontBody, UiTheme.TextDim).Align(TextAlignmentOptions.Center)
                    .At(UiEdge.StretchTop, 0f, -88).Size(0, 40);
            }

            header.Panel("AccentRule", UiTheme.Accent)
                .At(UiEdge.BottomCenter, 0f, 22).Size(360, 3);

            return titleLabel.Label;
        }

        /// <summary>
        /// Прокручиваемая область. Возвращает контейнер, который наполняется
        /// контроллером экрана во время выполнения.
        /// </summary>
        public static RectTransform CreateScrollArea(Transform parent, string name,
            float horizontalInset, float bottomInset, float topInset)
        {
            UiPanel root = UiKit.Panel(parent, name, Color.clear);
            root.Rect.anchorMin = Vector2.zero;
            root.Rect.anchorMax = Vector2.one;
            root.Rect.offsetMin = new Vector2(horizontalInset, bottomInset);
            root.Rect.offsetMax = new Vector2(-horizontalInset, -topInset);

            var scroll = root.GameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;

            UiPanel viewport = root.Panel("Viewport", UiTheme.WithAlpha(UiTheme.Background, 0.55f));
            viewport.At(UiEdge.StretchAll);

            var mask = viewport.GameObject.AddComponent<RectMask2D>();
            mask.softness = new Vector2Int(0, 20);

            UiPanel content = viewport.Panel("Content", Color.clear);
            content.Rect.anchorMin = new Vector2(0.5f, 1f);
            content.Rect.anchorMax = new Vector2(0.5f, 1f);
            content.Rect.pivot = new Vector2(0.5f, 1f);
            content.Rect.sizeDelta = new Vector2(1500f, 100f);
            content.Rect.anchoredPosition = Vector2.zero;

            MakeVerticalList(content, padding: 30, spacing: 18);

            scroll.viewport = viewport.Rect;
            scroll.content = content.Rect;

            return content.Rect;
        }

        /// <summary>Вертикальный список: элементы выстраиваются сверху вниз.</summary>
        public static void MakeVerticalList(UiPanel panel, float padding, float spacing)
        {
            var layout = panel.GameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.padding = new RectOffset((int)padding, (int)padding, (int)padding, (int)padding);
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = false;

            var fitter = panel.GameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        /// <summary>Нижняя панель с кнопками навигации.</summary>
        public static RectTransform CreateFooter(Transform parent, float height = 120f)
        {
            UiPanel footer = UiKit.Panel(parent, "Footer", UiTheme.WithAlpha(UiTheme.Surface, 0.9f));
            footer.At(UiEdge.BottomCenter).Size(1600, height);
            return footer.Rect;
        }

        /// <summary>Ширина кнопки подвала: запас на длинные подписи вроде «СЛЕДУЮЩИЙ УРОВЕНЬ».</summary>
        public const float FooterButtonWidth = 420f;

        /// <summary>Кнопка в нижней панели.</summary>
        public static Button FooterButton(Transform parent, string name, string caption, float x,
            bool accent = false)
        {
            return UiKit.Button(parent, name, caption, accent ? UiTheme.Accent : UiTheme.ButtonNormal)
                .At(UiEdge.Center, x).Size(FooterButtonWidth, 66)
                .Button;
        }

        /// <summary>
        /// Подпись на одной из трёх равных долей канваса по горизонтали.
        /// Доли не пересекаются при любой ширине окна, в отличие от фиксированных
        /// координат, которые налезают друг на друга на узком экране.
        /// </summary>
        public static TextMeshProUGUI Third(Transform parent, string name, int column, float offsetY,
            float fontSize, Color color)
        {
            return Band(parent, name, column, offsetY, fontSize, color, UiEdge.BottomCenter, height: 40f).Label;
        }

        /// <summary>
        /// Подпись, привязанная к верхнему краю экрана на заданной глубине.
        /// Положение не зависит от высоты окна, поэтому подпись всегда остаётся
        /// под заголовком и не наезжает на список ниже.
        /// </summary>
        public static TextMeshProUGUI TopLabel(Transform parent, string name, string caption,
            float depth, float width, float fontSize, Color color)
        {
            return UiKit.Label(parent, name, caption)
                .Font(fontSize, color).Bold().Align(TextAlignmentOptions.Center)
                .At(UiEdge.TopCenter, 0f, -depth).Size(width, fontSize * 1.6f)
                .Label;
        }

        /// <summary>Полоса канваса: равная доля по ширине, заданная привязка по вертикали.</summary>
        private static UiText Band(Transform parent, string name, int column, float offsetY,
            float fontSize, Color color, UiEdge vertical, float height)
        {
            return UiKit.Label(parent, name, string.Empty)
                .Font(fontSize, color).Bold().Align(TextAlignmentOptions.Center)
                .InColumn(column, 3, BandInset)
                .VAlign(vertical, offsetY)
                .Size(0f, height);
        }

        // ─── Работа с компонентами ────────────────────────────────

        public static void SetObjectReference(Component component, string fieldName, UnityEngine.Object value) =>
            SetObjectReferences(component, (fieldName, value));

        /// <summary>Заполняет несколько объектных полей компонента за одну правку.</summary>
        public static void SetObjectReferences(Component component,
            params (string Field, UnityEngine.Object Value)[] values)
        {
            var serialized = new SerializedObject(component);

            foreach ((string field, UnityEngine.Object value) in values)
            {
                SerializedProperty property = serialized.FindProperty(field);

                if (property == null)
                {
                    Debug.LogError($"[SceneComposer] Поле '{field}' не найдено в {component.GetType().Name}.");
                    continue;
                }

                property.objectReferenceValue = value;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Присваивает перечисляемое поле компонента.</summary>
        public static void SetEnum(Component component, string fieldName, int value)
        {
            var serialized = new SerializedObject(component);
            SerializedProperty property = serialized.FindProperty(fieldName);

            if (property == null)
            {
                Debug.LogError($"[SceneComposer] Поле '{fieldName}' не найдено в {component.GetType().Name}.");
                return;
            }

            property.enumValueIndex = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}