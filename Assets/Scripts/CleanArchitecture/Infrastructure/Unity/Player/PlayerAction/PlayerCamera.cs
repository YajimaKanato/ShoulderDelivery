using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ShoulderDelivery.Infrastructure
{
    public class PlayerCamera : PlayerActionBase
    {
        [Header("カメラの操作関連のパラメータ")]
        [SerializeField, Tooltip("カメラオブジェクト")] Transform _cameraTransform;
        [SerializeField, Tooltip("横方向の首振り制限")] float _shakeMaxRange = 45;
        [SerializeField, Tooltip("縦方向の首振り制限")] float _nodMaxRange = 30;
        [SerializeField, Tooltip("マウス感度")] float _mouseSensitivity = 0.01f;
        [SerializeField, Tooltip("コントローラー感度")] float _controllerSensitivity = 1f;
        InputAction _camera;
        Vector2 _lookAngles;
        [SerializeField]
        CinemachineImpulseDefinition _hitImpulse = new()
        {
            ImpulseChannel = 1,
            ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Bump,
            ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Uniform,
            ImpulseDuration = 0.25f
        };
        [SerializeField, Min(0), Tooltip("衝突時のカメラシェイクの最大の強さ")] float _hitImpulseStrength = 0.2f;
        [SerializeField, Min(0.01f), Tooltip("衝突時の揺れが最大になる移動速度")] float _hitImpulseMaxSpeed = 14.95f;

        public void ShakeOnHit(float speed)
        {
            if (_hitImpulseStrength <= 0f || _hitImpulse.ImpulseDuration <= 0f) return;
            var strength = _hitImpulseStrength * Mathf.Clamp01(speed / _hitImpulseMaxSpeed);
            if (strength > 0f)
                _hitImpulse.CreateEvent(transform.position, Vector3.down * strength);
        }

        public override void CacheAction(Actions actions = null)
        {
            base.CacheAction(actions);
            _camera = _actions.Ingame.Camera;
        }

        public override void OnUpdate()
        {
            if (UpdateLookAngles(_camera, ref _lookAngles))
                _cameraTransform.localRotation = LookRotation(_lookAngles);
        }

        internal bool UpdateLookAngles(InputAction camera, ref Vector2 angles)
        {
            var look = camera.ReadValue<Vector2>();
            if (look.sqrMagnitude == 0f) return false;

            var useGamepad = camera.activeControl?.device is Gamepad;

            var sensitivity = useGamepad ? Time.deltaTime * _controllerSensitivity : _mouseSensitivity;
            look *= sensitivity * CameraSensitivitySettings.GetMultiplier(useGamepad);

            angles.x = Mathf.Clamp(angles.x + look.x * _shakeMaxRange, -_shakeMaxRange, _shakeMaxRange);
            angles.y = Mathf.Clamp(angles.y + look.y * _nodMaxRange, -_nodMaxRange, _nodMaxRange);
            return true;
        }

        internal static Quaternion LookRotation(Vector2 angles) =>
            Quaternion.Euler(-angles.y, angles.x, 0f);
    }
}
