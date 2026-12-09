using System;
using AimTrainer.Core;
using AimTrainer.Foundation;
using AimTrainer.Gameplay.Audio;
using UnityEngine;
using UnityEngine.UIElements;

namespace AimTrainer.UI.Toolkit {
    /// <summary>
    ///     Общая часть экранов на UI Toolkit: корень документа, поиск элементов
    ///     по имени и звуковой отклик.
    ///
    ///     Раскладка целиком лежит в UXML/USS. Контроллер не задаёт ни одной
    ///     координаты — только тексты, состояния и обработчики, поэтому правка
    ///     внешнего вида не требует пересборки кода.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public abstract class ToolkitScreen : MonoBehaviour {
        private VisualElement _root;

        /// <summary>
        ///     Корень строится в OnEnable документа, то есть до Start контроллера.
        ///     Свойство берёт его лениво: в Awake дерева ещё может не быть.
        /// </summary>
        protected VisualElement Root {
            get {
                if (_root == null) {
                    UIDocument document = GetComponent<UIDocument>();
                    _root = document != null ? document.rootVisualElement : null;
                }

                return _root;
            }
        }

        protected bool HasRoot => Root != null;

        protected VisualElement Get(string elementName) => Root?.Q(elementName);

        protected T Get<T>(string elementName) where T : VisualElement {
            return Root?.Q<T>(elementName);
        }

        protected Label GetLabel(string elementName) => Get<Label>(elementName);

        protected Button GetButton(string elementName, bool withFeedback = true) {
            Button button = Get<Button>(elementName);

            if (withFeedback) {
                HookFeedback(button);
            }
            
            return button;
        }

        protected void SetText(string elementName, string value) {
            Label label = GetLabel(elementName);

            if (label != null)
                label.text = value ?? string.Empty;
        }

        protected static void SetText(VisualElement scope, string elementName, string value) {
            Label label = scope?.Q<Label>(elementName);

            if (label != null)
                label.text = value ?? string.Empty;
        }

        /// <summary>Заголовок и подзаголовок из общего шаблона Header.uxml.</summary>
        protected void BindHeader(string titleKey, string subtitleKey = null) {
            SetText("title", Localization.T(titleKey));

            if (!string.IsNullOrEmpty(subtitleKey))
                SetText("subtitle", Localization.T(subtitleKey));
        }

        /// <summary>Подвал с одной кнопкой: «назад» есть у большинства экранов.</summary>
        protected void BindFooter(string elementName, string key, MenuDestination destination) {
            Button button = GetButton(elementName);

            if (button == null) {
                LogMissing(elementName);
                return;
            }

            button.text = Localization.T(key);
            button.clicked += () => ToolkitNavigation.Go(destination);
        }

        /// <summary>Прячет элемент вместе с местом, которое он занимал.</summary>
        protected static void Show(VisualElement element, bool visible) {
            if (element != null)
                element.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>
        ///     Заполнение полосы. У VisualElement нет fillAmount, как у Image,
        ///     поэтому заливка — дочерний элемент с шириной в процентах.
        /// </summary>
        protected static void SetFill(VisualElement fill, float progress) {
            if (fill != null)
                fill.style.width = Length.Percent(Mathf.Clamp01(progress) * 100f);
        }

        protected static void ApplyClass(VisualElement element, string className, bool on) {
            if (element == null)
                return;

            if (on)
                element.AddToClassList(className);
            else
                element.RemoveFromClassList(className);
        }

        /// <summary>
        ///     Звук наведения и клика. В Canvas это делал компонент UiFeedback,
        ///     здесь хватает двух подписок — общего интерфейса у VisualElement нет.
        /// </summary>
        protected static void HookFeedback(VisualElement element) {
            if (element == null)
                return;

            element.RegisterCallback<PointerEnterEvent>(_ => AudioManager.Instance?.PlaySfx(Sfx.UiHover, 0.8f));
            element.RegisterCallback<ClickEvent>(_ => AudioManager.Instance?.PlaySfx(Sfx.UiClick));
        }

        protected static void OnClick(VisualElement element, Action action) {
            if (element != null)
                element.RegisterCallback<ClickEvent>(_ => action());
        }

        protected void LogMissing(string elementName) {
            Debug.LogError($"[{GetType().Name}] В разметке нет элемента '{elementName}'.");
        }
    }
}
