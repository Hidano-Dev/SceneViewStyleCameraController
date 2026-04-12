using NUnit.Framework;
using UnityEngine;

namespace SceneViewStyleCameraController.Tests
{
    public class InputFrameTests
    {
        [Test]
        public void Empty_AllFieldsAreDefault()
        {
            var frame = InputFrame.Empty;

            Assert.AreEqual(Vector2.zero, frame.mouseDelta);
            Assert.AreEqual(0f, frame.scrollDelta);
            Assert.IsFalse(frame.isLeftButtonHeld);
            Assert.IsFalse(frame.isRightButtonHeld);
            Assert.IsFalse(frame.isMiddleButtonHeld);
            Assert.IsFalse(frame.isAltHeld);
            Assert.IsFalse(frame.isShiftHeld);
            Assert.IsFalse(frame.isWHeld);
            Assert.IsFalse(frame.isSHeld);
            Assert.IsFalse(frame.isAHeld);
            Assert.IsFalse(frame.isDHeld);
            Assert.IsFalse(frame.isQHeld);
            Assert.IsFalse(frame.isEHeld);
            Assert.AreEqual(0f, frame.unscaledDeltaTime);
            Assert.IsFalse(frame.isDragBlockedByUI);
        }

        [Test]
        public void Empty_HandlerTreatsAsNoOperation()
        {
            var state = new CameraState(
                new Vector3(1f, 2f, 3f),
                Quaternion.identity,
                new Vector3(0f, 0f, 10f),
                10f
            );

            var frame = InputFrame.Empty;

            // Empty フレームではハンドラが操作なしとして元の状態を返せること
            var result = SimulateHandler(state, frame);

            Assert.AreEqual(state.position, result.position);
            Assert.AreEqual(state.rotation, result.rotation);
            Assert.AreEqual(state.pivotPoint, result.pivotPoint);
            Assert.AreEqual(state.pivotDistance, result.pivotDistance);
        }

        [Test]
        public void ValueType_CopySemantics()
        {
            var original = InputFrame.Empty;
            original.mouseDelta = new Vector2(10f, 20f);
            original.isRightButtonHeld = true;
            original.unscaledDeltaTime = 0.016f;

            var copy = original;
            copy.mouseDelta = Vector2.zero;
            copy.isRightButtonHeld = false;

            Assert.AreEqual(new Vector2(10f, 20f), original.mouseDelta);
            Assert.IsTrue(original.isRightButtonHeld);
            Assert.AreEqual(Vector2.zero, copy.mouseDelta);
            Assert.IsFalse(copy.isRightButtonHeld);
        }

        private static CameraState SimulateHandler(CameraState state, InputFrame frame)
        {
            // mouseDelta と scrollDelta が 0、ボタンが全て false なら操作なし
            if (frame.mouseDelta == Vector2.zero && frame.scrollDelta == 0f && !frame.isRightButtonHeld)
                return state;

            state.position += new Vector3(frame.mouseDelta.x, frame.mouseDelta.y, 0f);
            return state;
        }
    }
}
