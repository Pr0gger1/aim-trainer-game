using AimTrainer.UI.Controllers;
using UnityEngine;
using UnityEngine.UI;

namespace AimTrainer.UI
{
    /// <summary>Действия, доступные из меню паузы.</summary>
    public enum LevelAction
    {
        Resume,
        Restart,
        ExitToMenu
    }

    /// <summary>
    /// Кнопка меню паузы. Ссылается на контроллер паузы по типу, а не на объект в сцене,
    /// поэтому перенос или переименование объектов не ломает привязку.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class LevelActionButton : MonoBehaviour
    {
        [SerializeField] private LevelAction action = LevelAction.Resume;

        private PauseModeController _pause;

        public LevelAction Action => action;

        public void SetAction(LevelAction value) => action = value;

        private void Awake()
        {
            Button button = GetComponent<Button>();
            if (button != null)
                button.onClick.AddListener(Perform);
        }

        private void Perform()
        {
            if (_pause == null)
                _pause = FindFirstObjectByType<PauseModeController>();

            if (_pause == null)
                return;

            switch (action)
            {
                case LevelAction.Resume:
                    _pause.Continue();
                    break;
                case LevelAction.Restart:
                    _pause.RestartLevel();
                    break;
                case LevelAction.ExitToMenu:
                    _pause.ExitMenu();
                    break;
            }
        }
    }
}