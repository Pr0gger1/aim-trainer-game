using AimTrainer.Core;
using AimTrainer.Weapons;
using UnityEngine;

namespace AimTrainer.UI.Controllers {
    public class ScopeController: MonoBehaviour {
        [Header("Настройки зума")]
        public float defaultZoom = 60f;
        public float zoomedInValue = 30f;
        public float smoothSpeed = 12f;
        
        [SerializeField]
        private Canvas scopeCanvas;
        private LevelManager _level;
        
        [SerializeField]
        private Camera camera;
        
        private void Start() {
            _level = LevelManager.Instance;
            SetVisible(false);
        }

        private void Update() {
            WeaponController weapon = _level.Weapon;
            
            if (!weapon) {
                SetVisible(false);
            }

            bool isVisible = weapon.IsAiming && weapon.HasScope;
            
            SetVisible(weapon.IsAiming && weapon.HasScope);
            SetZoom(isVisible);
        }

        private void SetZoom(bool isVisible) {
            float targetZoom = isVisible ?  zoomedInValue : defaultZoom;
            
            camera.fieldOfView = Mathf.Lerp(camera.fieldOfView, targetZoom, Time.deltaTime * smoothSpeed);
        }

        public void SetVisible(bool visible) {
            scopeCanvas.enabled = visible;
        }
    }
}