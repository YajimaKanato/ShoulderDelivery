using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace ShoulderDelivery.Infrastructure
{
    public sealed class CameraSensitivitySlider : Slider
    {
        const float GamepadMoveThreshold = 0.5f;

        InputAction _move;
        InputAction _submit;
        InputAction _click;
        [SerializeField] TMP_Text _label;
        bool _useGamepad;
        bool _moveFromGamepad;
        int? _pointerId;

        internal void BindMenuInput(InputSystemUIInputModule module)
        {
            _move = module?.move?.action;
            _submit = module?.submit?.action;
            _click = module?.leftClick?.action;
            if (_move != null) _move.performed += OnMenuMove;
            if (_submit != null) _submit.performed += OnMenuSubmit;
            if (_click != null) _click.performed += OnMenuClick;

            Refresh();
            onValueChanged.AddListener(SaveValue);
        }

        void OnMenuMove(InputAction.CallbackContext context)
        {
            _moveFromGamepad = context.control.device is Gamepad;
            var movement = context.ReadValue<Vector2>();
            var threshold = _moveFromGamepad ? GamepadMoveThreshold : 0f;
            if (Mathf.Max(Mathf.Abs(movement.x), Mathf.Abs(movement.y)) > threshold)
                SelectDevice(_moveFromGamepad);
        }

        void OnMenuSubmit(InputAction.CallbackContext context) =>
            SelectDevice(context.control.device is Gamepad);

        void OnMenuClick(InputAction.CallbackContext context)
        {
            if (context.ReadValueAsButton())
                SelectDevice(false);
        }

        public override void OnMove(AxisEventData eventData)
        {
            if (eventData.moveDir is MoveDirection.Left or MoveDirection.Right)
            {
                if (_pointerId.HasValue ||
                    (_moveFromGamepad && Mathf.Abs(eventData.moveVector.x) <= GamepadMoveThreshold))
                    return;

                SelectDevice(_moveFromGamepad);
            }

            base.OnMove(eventData);
        }

        public override void OnPointerDown(PointerEventData eventData)
        {
            if (_pointerId.HasValue || !IsInteractable() || eventData.button != PointerEventData.InputButton.Left)
                return;

            SelectDevice(false);
            _pointerId = eventData.pointerId;
            base.OnPointerDown(eventData);
        }

        public override void OnDrag(PointerEventData eventData)
        {
            if (_pointerId == eventData.pointerId)
                base.OnDrag(eventData);
        }

        public override void OnPointerUp(PointerEventData eventData)
        {
            if (_pointerId == eventData.pointerId && eventData.button == PointerEventData.InputButton.Left)
                _pointerId = null;

            base.OnPointerUp(eventData);
        }

        protected override void OnDisable()
        {
            _pointerId = null;
            base.OnDisable();
        }

        protected override void OnDestroy()
        {
            if (_move != null) _move.performed -= OnMenuMove;
            if (_submit != null) _submit.performed -= OnMenuSubmit;
            if (_click != null) _click.performed -= OnMenuClick;
            onValueChanged.RemoveListener(SaveValue);
            base.OnDestroy();
        }

        void SelectDevice(bool gamepad)
        {
            if (_pointerId.HasValue || _useGamepad == gamepad) return;

            _useGamepad = gamepad;
            Refresh();
        }

        void Refresh()
        {
            SetValueWithoutNotify(CameraSensitivitySettings.GetValue(_useGamepad));
            UpdateLabel();
        }

        void SaveValue(float value)
        {
            CameraSensitivitySettings.SetValue(_useGamepad, Mathf.RoundToInt(value));
            UpdateLabel();
        }

        void UpdateLabel() =>
            _label.text = $"{(_useGamepad ? "ゲームパッド" : "マウス")}  {value:0}";
    }
}
