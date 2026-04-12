using NUnit.Framework;
using UnityEngine;

namespace SceneViewStyleCameraController.Tests
{
    public class CameraStateTests
    {
        [Test]
        public void Constructor_SetsAllFields()
        {
            var position = new Vector3(1f, 2f, 3f);
            var rotation = Quaternion.Euler(30f, 60f, 0f);
            var pivotPoint = new Vector3(0f, 0f, 10f);
            var pivotDistance = 10f;

            var state = new CameraState(position, rotation, pivotPoint, pivotDistance);

            Assert.AreEqual(position, state.position);
            Assert.AreEqual(rotation, state.rotation);
            Assert.AreEqual(pivotPoint, state.pivotPoint);
            Assert.AreEqual(pivotDistance, state.pivotDistance);
        }

        [Test]
        public void ValueType_CopySemantics()
        {
            var original = new CameraState(
                Vector3.zero,
                Quaternion.identity,
                new Vector3(0f, 0f, 10f),
                10f
            );

            var copy = original;
            copy.position = new Vector3(5f, 5f, 5f);
            copy.pivotDistance = 20f;

            // original は変更されないこと（値型コピーの動作確認）
            Assert.AreEqual(Vector3.zero, original.position);
            Assert.AreEqual(10f, original.pivotDistance);
            Assert.AreEqual(new Vector3(5f, 5f, 5f), copy.position);
            Assert.AreEqual(20f, copy.pivotDistance);
        }

        [Test]
        public void HandlerPattern_ReturnsNewInstance()
        {
            var state = new CameraState(
                Vector3.zero,
                Quaternion.identity,
                new Vector3(0f, 0f, 10f),
                10f
            );

            // ハンドラに渡して新インスタンスが返せることのシミュレーション
            var newState = SimulateHandler(state);

            Assert.AreEqual(Vector3.zero, state.position);
            Assert.AreEqual(new Vector3(1f, 0f, 0f), newState.position);
        }

        private static CameraState SimulateHandler(CameraState input)
        {
            input.position += new Vector3(1f, 0f, 0f);
            return input;
        }
    }
}
