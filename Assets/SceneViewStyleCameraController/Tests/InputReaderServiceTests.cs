using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SceneViewStyleCameraController.Tests
{
    public class InputReaderServiceTests : InputTestFixture
    {
        private InputReaderService _service;
        private Mouse _mouse;
        private Keyboard _keyboard;

        public override void Setup()
        {
            base.Setup();
            _service = new InputReaderService();
            _service.IsFocused = () => true;
            _mouse = InputSystem.AddDevice<Mouse>();
            _keyboard = InputSystem.AddDevice<Keyboard>();
        }

        [Test]
        public void ReadFrame_NotFocused_ReturnsEmpty()
        {
            _service.IsFocused = () => false;
            Press(_mouse.leftButton);

            var frame = _service.ReadFrame();

            Assert.AreEqual(Vector2.zero, frame.mouseDelta);
            Assert.IsFalse(frame.isLeftButtonHeld);
        }

        [Test]
        public void ReadFrame_NoDevices_ReturnsEmpty()
        {
            InputSystem.RemoveDevice(_mouse);
            InputSystem.RemoveDevice(_keyboard);

            var frame = _service.ReadFrame();

            Assert.AreEqual(InputFrame.Empty.mouseDelta, frame.mouseDelta);
            Assert.AreEqual(InputFrame.Empty.scrollDelta, frame.scrollDelta);
            Assert.IsFalse(frame.isLeftButtonHeld);
            Assert.IsFalse(frame.isRightButtonHeld);
            Assert.IsFalse(frame.isMiddleButtonHeld);
        }

        [Test]
        public void ReadFrame_NoMouse_ReturnsEmpty()
        {
            InputSystem.RemoveDevice(_mouse);

            var frame = _service.ReadFrame();

            Assert.AreEqual(Vector2.zero, frame.mouseDelta);
            Assert.IsFalse(frame.isLeftButtonHeld);
        }

        [Test]
        public void ReadFrame_NoKeyboard_ReturnsEmpty()
        {
            InputSystem.RemoveDevice(_keyboard);

            var frame = _service.ReadFrame();

            Assert.AreEqual(Vector2.zero, frame.mouseDelta);
            Assert.IsFalse(frame.isAltHeld);
        }

        [Test]
        public void ReadFrame_LeftButtonHeld_ReturnsTrue()
        {
            Press(_mouse.leftButton);

            var frame = _service.ReadFrame();

            Assert.IsTrue(frame.isLeftButtonHeld);
            Assert.IsFalse(frame.isRightButtonHeld);
            Assert.IsFalse(frame.isMiddleButtonHeld);
        }

        [Test]
        public void ReadFrame_RightButtonHeld_ReturnsTrue()
        {
            Press(_mouse.rightButton);

            var frame = _service.ReadFrame();

            Assert.IsTrue(frame.isRightButtonHeld);
        }

        [Test]
        public void ReadFrame_MiddleButtonHeld_ReturnsTrue()
        {
            Press(_mouse.middleButton);

            var frame = _service.ReadFrame();

            Assert.IsTrue(frame.isMiddleButtonHeld);
        }

        [Test]
        public void ReadFrame_AltKeyHeld_ReturnsTrue()
        {
            Press(_keyboard.altKey);

            var frame = _service.ReadFrame();

            Assert.IsTrue(frame.isAltHeld);
        }

        [Test]
        public void ReadFrame_ShiftKeyHeld_ReturnsTrue()
        {
            Press(_keyboard.shiftKey);

            var frame = _service.ReadFrame();

            Assert.IsTrue(frame.isShiftHeld);
        }

        [Test]
        public void ReadFrame_WASDQEKeys_ReturnCorrectState()
        {
            Press(_keyboard.wKey);
            Press(_keyboard.aKey);
            Press(_keyboard.eKey);

            var frame = _service.ReadFrame();

            Assert.IsTrue(frame.isWHeld);
            Assert.IsTrue(frame.isAHeld);
            Assert.IsTrue(frame.isEHeld);
            Assert.IsFalse(frame.isSHeld);
            Assert.IsFalse(frame.isDHeld);
            Assert.IsFalse(frame.isQHeld);
        }

        [Test]
        public void ReadFrame_UnscaledDeltaTime_IsSet()
        {
            var frame = _service.ReadFrame();

            Assert.AreEqual(Time.unscaledDeltaTime, frame.unscaledDeltaTime);
        }

        [Test]
        public void ReadFrame_NoDrag_IsDragBlockedByUI_IsFalse()
        {
            var frame = _service.ReadFrame();

            Assert.IsFalse(frame.isDragBlockedByUI);
        }

        [Test]
        public void ReadFrame_DragWithoutEventSystem_IsDragBlockedByUI_IsFalse()
        {
            // EventSystem.current が null のとき UI ブロックなし
            Press(_mouse.leftButton);

            var frame = _service.ReadFrame();

            Assert.IsFalse(frame.isDragBlockedByUI);
        }

        [Test]
        public void ReadFrame_DragContinuation_DoesNotChangeBlockedFlag()
        {
            // 最初のフレームでドラッグ開始（EventSystem なし → blocked = false）
            Press(_mouse.leftButton);
            _service.ReadFrame();

            // 2 フレーム目：ドラッグ継続中は isDragBlockedByUI を変更しない
            var frame2 = _service.ReadFrame();

            Assert.IsFalse(frame2.isDragBlockedByUI);
        }

        [Test]
        public void ReadFrame_AfterDragRelease_BlockedFlagResets()
        {
            // ドラッグ開始
            Press(_mouse.leftButton);
            _service.ReadFrame();

            // ドラッグ終了
            Release(_mouse.leftButton);
            var frame = _service.ReadFrame();

            Assert.IsFalse(frame.isDragBlockedByUI);
        }

        [Test]
        public void ReadFrame_InputNotConsumed_DevicesStillReadable()
        {
            // 入力イベントを消費しないことの間接確認：
            // ReadFrame() 呼び出し後も同じフレーム内でデバイスから値を読めること
            Press(_mouse.leftButton);
            Press(_keyboard.wKey);

            _service.ReadFrame();

            Assert.IsTrue(_mouse.leftButton.isPressed);
            Assert.IsTrue(_keyboard.wKey.isPressed);
        }
    }
}
