using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ShoulderDelivery.Infrastructure
{
    [RequireComponent(typeof(CinemachineBrain))]
    public sealed class TitleCameraPreview : MonoBehaviour
    {
        const float ReturnDuration = 0.55f;

        [SerializeField] PlayerCamera _playerCamera;

        CinemachineBrain _brain;
        CinemachineBrain.UpdateMethods _originalUpdateMethod;
        Actions _actions;
        InputAction _lookAction;
        Quaternion _originalRotation;
        Vector2 _lookAngles;
        Vector2 _returnFrom;
        float _returnElapsed;
        bool _hasCameraControl;

        internal bool IsPreviewing => _lookAction?.enabled == true;

        void Awake()
        {
            _brain = GetComponent<CinemachineBrain>();
            _actions = new Actions();
            _lookAction = _actions.Ingame.Camera;
        }

        internal void Begin()
        {
            if (!_hasCameraControl)
            {
                _originalRotation = transform.rotation;
                _originalUpdateMethod = _brain.UpdateMethod;
                // Keep the final Timeline shot and temporarily control its rotation.
                _brain.UpdateMethod = CinemachineBrain.UpdateMethods.ManualUpdate;
                _hasCameraControl = true;
            }

            _lookAction.Enable();
        }

        internal void End()
        {
            _lookAction.Disable();
            _returnFrom = _lookAngles;
            _returnElapsed = 0f;
        }

        void LateUpdate()
        {
            if (!_hasCameraControl) return;

            if (IsPreviewing)
            {
                if (!_playerCamera.UpdateLookAngles(_lookAction, ref _lookAngles)) return;
            }
            else
            {
                _returnElapsed += Time.unscaledDeltaTime;
                if (_returnElapsed >= ReturnDuration)
                {
                    RestoreCamera();
                    return;
                }

                var progress = Mathf.SmoothStep(0f, 1f, _returnElapsed / ReturnDuration);
                _lookAngles = Vector2.Lerp(_returnFrom, Vector2.zero, progress);
            }

            transform.rotation = _originalRotation * PlayerCamera.LookRotation(_lookAngles);
        }

        void OnDisable()
        {
            _lookAction?.Disable();
            if (_hasCameraControl) RestoreCamera();
        }

        void OnDestroy()
        {
            _actions?.Dispose();
        }

        void RestoreCamera()
        {
            transform.rotation = _originalRotation;
            _brain.UpdateMethod = _originalUpdateMethod;
            _lookAngles = Vector2.zero;
            _hasCameraControl = false;
        }
    }
}
