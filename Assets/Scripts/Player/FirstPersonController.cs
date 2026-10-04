using AimTrainer.Progress;
using AimTrainer.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AimTrainer.Player {
    /// <summary>
    ///     Управление игроком от первого лица.
    ///     Обзор мышью с учётом настроек чувствительности и инверсии,
    ///     движение с ускорением, прыжком и гравитацией.
    /// </summary>
    public sealed class FirstPersonController : MonoBehaviour {
        [Header("Ссылки")] public CharacterController controller;

        public Transform playerCamera;

        [Header("Движение")] [Min(0.1f)] public float speed = 6f;

        [Min(1f)] public float sprintMultiplier = 1.7f;
        [Min(0.1f)] public float jumpHeight = 1.2f;
        public float gravity = -20f;

        [Header("Обзор")] [Min(0.1f)] public float defaultMouseSensitivity = 2f;

        [Min(1f)] public float maxPitch = 90f;
        [Min(0f)] public float recoilRecovery = 9f;
        private bool _lookEnabled = true;

        private float _pitch;
        private float _recoilPitch;
        private float _verticalVelocity;

        /// <summary>Текущая чувствительность мыши с учётом настроек игрока.</summary>
        public float MouseSensitivity =>
            ProgressManager.MouseSensitivity > 0f ? ProgressManager.MouseSensitivity : defaultMouseSensitivity;

        private void Start() {
            LockCursor();
        }

        private void Update() {
            if (Cursor.lockState != CursorLockMode.Locked)
                return;

            if (_lookEnabled)
                HandleLook();

            HandleMovement();
        }

        private void HandleLook() {
            if (Mouse.current == null || playerCamera == null)
                return;

            Vector2 delta = Mouse.current.delta.ReadValue();
            float sensitivity = MouseSensitivity * 0.02f;

            float pitchDelta = delta.y * sensitivity;
            if (ProgressManager.InvertPitch)
                pitchDelta = -pitchDelta;

            _pitch = Mathf.Clamp(_pitch - pitchDelta, -maxPitch, maxPitch);
            transform.Rotate(Vector3.up, delta.x * sensitivity, Space.World);

            _recoilPitch = Mathf.MoveTowards(_recoilPitch, 0f, recoilRecovery * Time.deltaTime);

            playerCamera.localRotation = Quaternion.Euler(_pitch - _recoilPitch, 0f, 0f);
        }

        private void HandleMovement() {
            if (controller == null || Keyboard.current == null)
                return;

            Vector3 move = ReadMoveDirection();
            if (move.sqrMagnitude > 1f)
                move.Normalize();

            float currentSpeed = Keyboard.current.shiftKey.isPressed ? speed * sprintMultiplier : speed;
            controller.Move(move * (currentSpeed * Time.deltaTime));

            ApplyGravityAndJump();
        }

        private Vector3 ReadMoveDirection() {
            float right = Axis(Keyboard.current.dKey.isPressed, Keyboard.current.aKey.isPressed);
            float forward = Axis(Keyboard.current.wKey.isPressed, Keyboard.current.sKey.isPressed);

            return transform.right * right + transform.forward * forward;
        }

        private static float Axis(bool positive, bool negative) {
            return (positive ? 1f : 0f) - (negative ? 1f : 0f);
        }

        private void ApplyGravityAndJump() {
            if (controller.isGrounded) {
                _verticalVelocity = -2f;

                if (Keyboard.current.spaceKey.wasPressedThisFrame)
                    _verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            }
            else {
                _verticalVelocity += gravity * Time.deltaTime;
            }

            controller.Move(new Vector3(0f, _verticalVelocity, 0f) * Time.deltaTime);
        }

        /// <summary>Импульс отдачи: камера коротко уходит вверх и возвращается.</summary>
        public void AddRecoil(float degrees) {
            _recoilPitch = Mathf.Min(_recoilPitch + degrees, maxPitch);
        }

        /// <summary>Отключает обзор, например при открытом интерфейсе поверх игры.</summary>
        public void SetLookEnabled(bool value) {
            _lookEnabled = value;
        }

        public void LockCursor() {
            UIManager.SetCursorLocked(true);
        }
    }
}