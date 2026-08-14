using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace SceneViewStyleCameraController
{
    /// <summary>
    /// 新 Input System の直接 API からフレームごとの入力を読み取り、
    /// UI ブロック判定を付加して <see cref="InputFrame"/> を返すサービス。
    /// 入力イベントの消費（event.Use() 等）は一切行わない。
    /// </summary>
    internal class InputReaderService
    {
        private bool _wasDragging;
        private bool _isDragBlockedByUI;

        internal System.Func<bool> IsFocused = () => Application.isFocused;

        public InputFrame ReadFrame()
        {
            if (!IsFocused())
                return InputFrame.Empty;

            var mouse = Mouse.current;
            var keyboard = Keyboard.current;

            if (mouse == null || keyboard == null)
                return InputFrame.Empty;

            bool leftHeld = mouse.leftButton.isPressed;
            bool rightHeld = mouse.rightButton.isPressed;
            bool middleHeld = mouse.middleButton.isPressed;

            bool anyDragButton = leftHeld || rightHeld || middleHeld;
            bool wasDragStartThisFrame = anyDragButton && !_wasDragging;

            if (wasDragStartThisFrame)
            {
                var eventSystem = EventSystem.current;
                _isDragBlockedByUI = eventSystem != null && eventSystem.IsPointerOverGameObject();
            }
            else if (!anyDragButton)
            {
                _isDragBlockedByUI = false;
            }

            _wasDragging = anyDragButton;

            var frame = new InputFrame
            {
                mouseDelta = mouse.delta.ReadValue(),
                scrollDelta = mouse.scroll.ReadValue().y,

                isLeftButtonHeld = leftHeld,
                isRightButtonHeld = rightHeld,
                isMiddleButtonHeld = middleHeld,

                isAltHeld = keyboard.altKey.isPressed,
                isShiftHeld = keyboard.shiftKey.isPressed,
                isCtrlHeld = keyboard.ctrlKey.isPressed,

                isWHeld = keyboard.wKey.isPressed,
                isSHeld = keyboard.sKey.isPressed,
                isAHeld = keyboard.aKey.isPressed,
                isDHeld = keyboard.dKey.isPressed,
                isQHeld = keyboard.qKey.isPressed,
                isEHeld = keyboard.eKey.isPressed,
                isRPressed = keyboard.rKey.wasPressedThisFrame,
                isFPressed = keyboard.fKey.wasPressedThisFrame,

                unscaledDeltaTime = Time.unscaledDeltaTime,
                isDragBlockedByUI = _isDragBlockedByUI
            };

            return frame;
        }
    }
}
