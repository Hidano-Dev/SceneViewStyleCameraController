using NUnit.Framework;
using UnityEngine;
using SceneViewStyleCameraController.Handlers;

namespace SceneViewStyleCameraController.Tests
{
    public class PanHandlerTests
    {
        private const float DefaultSensitivity = 0.001f;
        private const float DefaultMinPivotDistance = 0.1f;

        private static CameraState CreateDefaultState()
        {
            var position = new Vector3(0f, 0f, -10f);
            var rotation = Quaternion.identity;
            var pivotPoint = Vector3.zero;
            var pivotDistance = 10f;
            return new CameraState(position, rotation, pivotPoint, pivotDistance);
        }

        [Test]
        public void Apply_ZeroSensitivity_ReturnsOriginalState()
        {
            var state = CreateDefaultState();
            var result = PanHandler.Apply(state, new Vector2(100f, 50f), 0f, DefaultMinPivotDistance);

            Assert.AreEqual(state.position, result.position);
            Assert.AreEqual(state.rotation, result.rotation);
            Assert.AreEqual(state.pivotPoint, result.pivotPoint);
            Assert.AreEqual(state.pivotDistance, result.pivotDistance);
        }

        [Test]
        public void Apply_NegativeSensitivity_ReturnsOriginalState()
        {
            var state = CreateDefaultState();
            var result = PanHandler.Apply(state, new Vector2(100f, 50f), -1f, DefaultMinPivotDistance);

            Assert.AreEqual(state.position, result.position);
            Assert.AreEqual(state.rotation, result.rotation);
            Assert.AreEqual(state.pivotPoint, result.pivotPoint);
            Assert.AreEqual(state.pivotDistance, result.pivotDistance);
        }

        [Test]
        public void Apply_PivotDistanceUnchanged()
        {
            var state = CreateDefaultState();
            var result = PanHandler.Apply(state, new Vector2(30f, 20f), DefaultSensitivity, DefaultMinPivotDistance);

            Assert.AreEqual(state.pivotDistance, result.pivotDistance, 0.0001f);
        }

        [Test]
        public void Apply_PositionAndPivotMoveBySameAmount()
        {
            var state = CreateDefaultState();
            var result = PanHandler.Apply(state, new Vector2(50f, 30f), DefaultSensitivity, DefaultMinPivotDistance);

            Vector3 positionDelta = result.position - state.position;
            Vector3 pivotDelta = result.pivotPoint - state.pivotPoint;

            Assert.AreEqual(positionDelta.x, pivotDelta.x, 0.0001f);
            Assert.AreEqual(positionDelta.y, pivotDelta.y, 0.0001f);
            Assert.AreEqual(positionDelta.z, pivotDelta.z, 0.0001f);
        }

        [Test]
        public void Apply_RotationUnchanged()
        {
            var state = CreateDefaultState();
            var result = PanHandler.Apply(state, new Vector2(50f, 30f), DefaultSensitivity, DefaultMinPivotDistance);

            Assert.AreEqual(state.rotation, result.rotation);
        }

        [Test]
        public void Apply_MovesAlongLocalRightAxis()
        {
            var state = CreateDefaultState();
            // 水平方向のみの入力（identity 回転なので右は +X）
            var result = PanHandler.Apply(state, new Vector2(100f, 0f), DefaultSensitivity, DefaultMinPivotDistance);

            // X 方向に移動するが Y は変わらない（マイナス方向：ドラッグ方向と逆にパン）
            Assert.Less(result.position.x, state.position.x);
            Assert.AreEqual(state.position.y, result.position.y, 0.0001f);
        }

        [Test]
        public void Apply_MovesAlongLocalUpAxis()
        {
            var state = CreateDefaultState();
            // 垂直方向のみの入力（identity 回転なので上は +Y）
            var result = PanHandler.Apply(state, new Vector2(0f, 100f), DefaultSensitivity, DefaultMinPivotDistance);

            // Y 方向に移動するが X は変わらない
            Assert.Less(result.position.y, state.position.y);
            Assert.AreEqual(state.position.x, result.position.x, 0.0001f);
        }

        [Test]
        public void Apply_MoveScalesWithPivotDistance()
        {
            var nearState = new CameraState(new Vector3(0f, 0f, -2f), Quaternion.identity, Vector3.zero, 2f);
            var farState = new CameraState(new Vector3(0f, 0f, -20f), Quaternion.identity, Vector3.zero, 20f);
            var delta = new Vector2(100f, 0f);

            var nearResult = PanHandler.Apply(nearState, delta, DefaultSensitivity, DefaultMinPivotDistance);
            var farResult = PanHandler.Apply(farState, delta, DefaultSensitivity, DefaultMinPivotDistance);

            float nearMove = Vector3.Distance(nearState.position, nearResult.position);
            float farMove = Vector3.Distance(farState.position, farResult.position);

            // 遠い方が大きく動く（pivotDistance に比例）
            Assert.Greater(farMove, nearMove);
            Assert.AreEqual(farMove / nearMove, 20f / 2f, 0.001f);
        }

        [Test]
        public void Apply_ZeroDelta_NoChange()
        {
            var state = CreateDefaultState();
            var result = PanHandler.Apply(state, Vector2.zero, DefaultSensitivity, DefaultMinPivotDistance);

            Assert.AreEqual(state.position, result.position);
            Assert.AreEqual(state.pivotPoint, result.pivotPoint);
            Assert.AreEqual(state.pivotDistance, result.pivotDistance, 0.0001f);
        }

        [Test]
        public void Apply_DifferenceVectorPreserved()
        {
            var state = CreateDefaultState();
            var result = PanHandler.Apply(state, new Vector2(50f, 30f), DefaultSensitivity, DefaultMinPivotDistance);

            // position と pivotPoint の差分ベクトルが移動前後で等しい
            Vector3 diffBefore = state.pivotPoint - state.position;
            Vector3 diffAfter = result.pivotPoint - result.position;

            Assert.AreEqual(diffBefore.x, diffAfter.x, 0.0001f);
            Assert.AreEqual(diffBefore.y, diffAfter.y, 0.0001f);
            Assert.AreEqual(diffBefore.z, diffAfter.z, 0.0001f);
        }

        [Test]
        public void Apply_RotatedCamera_PansAlongLocalAxes()
        {
            // 90度 Y軸回転：ローカル右は -Z、ローカル上は +Y
            var rotation = Quaternion.Euler(0f, 90f, 0f);
            var pivotPoint = Vector3.zero;
            var pivotDistance = 10f;
            var position = pivotPoint - rotation * Vector3.forward * pivotDistance;
            var state = new CameraState(position, rotation, pivotPoint, pivotDistance);

            var result = PanHandler.Apply(state, new Vector2(100f, 0f), DefaultSensitivity, DefaultMinPivotDistance);

            // 右ドラッグで Z 方向に移動するはず（ローカル右が -Z 方向なので）
            Assert.AreEqual(state.position.x, result.position.x, 0.001f);
            Assert.AreEqual(state.position.y, result.position.y, 0.001f);
            Assert.AreNotEqual(state.position.z, result.position.z);
        }
    }
}
