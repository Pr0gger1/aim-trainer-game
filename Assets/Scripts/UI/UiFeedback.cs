using AimTrainer.Audio;
using UnityEngine;
using UnityEngine.EventSystems;

namespace AimTrainer.UI
{
    /// <summary>
    /// Звуковая отдача от элементов интерфейса (раздел 14 ТЗ).
    /// Навешивается на любой Button: клик и наведение озвучиваются одинаково
    /// во всех экранах.
    /// </summary>
    public sealed class UiFeedback : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
    {
        public void OnPointerEnter(PointerEventData eventData)
        {
            AudioManager.Instance?.PlaySfx(Sfx.UiHover, 0.8f);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            AudioManager.Instance?.PlaySfx(Sfx.UiClick);
        }
    }
}