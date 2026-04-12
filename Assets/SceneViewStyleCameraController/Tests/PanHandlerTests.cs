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

        [Test]
        public void Apply_EpsilonSensitivity_StillMoves()
        {
            var state = CreateDefaultState();
            var result = PanHandler.Apply(state, new Vector2(10000f, 0f), 0.0001f, DefaultMinPivotDistance);

            // 極小だが正の感度であれば移動する
            Assert.AreNotEqual(state.position.x, result.position.x);
        }

        [Test]
        public void Apply_VeryLargeDelta_PositionAndPivotStillMoveSameAmount()
        {
            var state = CreateDefaultState();
            var result = PanHandler.Apply(state, new Vector2(100000f, 100000f), DefaultSensitivity, DefaultMinPivotDistance);

            Vector3 posDelta = result.position - state.position;
            Vector3 pivotDelta = result.pivotPoint - state.pivotPoint;

            Assert.AreEqual(posDelta.x, pivotDelta.x, 0.01f);
            Assert.AreEqual(posDelta.y, pivotDelta.y, 0.01f);
            Assert.AreEqual(posDelta.z, pivotDelta.z, 0.01f);
        }

        [Test]
        public void Apply_VerySmallPivotDistance_SmallMovement()
        {
            // pivotDistance が小さいとパン移動量も小さい（距離に比例）
            var state = new CameraState(new Vector3(0f, 0f, -0.2f), Quaternion.identity, Vector3.zero, 0.2f);
            var result = PanHandler.Apply(state, new Vector2(100f, 0f), DefaultSensitivity, DefaultMinPivotDistance);

            float moveAmount = Vector3.Distance(state.position, result.position);
            Assert.Greater(moveAmount, 0f);
            Assert.Less(moveAmount, 1f); // 小さな pivotDistance なので移動量は小さい
        }

        [Test]
        public void Apply_DiagonalDelta_MovesInBothAxes()
        {
            var state = CreateDefaultState();
            var result = PanHandler.Apply(state, new Vector2(100f, 100f), DefaultSensitivity, DefaultMinPivotDistance);

            // X と Y の両方が変化すること
            Assert.AreNotEqual(state.position.x, result.position.x);
            Assert.AreNotEqual(state.position.y, result.position.y);
        }

        [Test]
        public void Apply_SensitivityScalesMovement()
        {
            var state = CreateDefaultState();
            var delta = new Vector2(100f, 0f);

            var resultLow = PanHandler.Apply(state, delta, 0.0005f, DefaultMinPivotDistance);
            var resultHigh = PanHandler.Apply(state, delta, 0.002f, DefaultMinPivotDistance);

            float moveLow = Vector3.Distance(state.position, resultLow.position);
            float moveHigh = Vector3.Distance(state.position, resultHigh.position);

            Assert.Greater(moveHigh, moveLow);
            Assert.AreEqual(moveHigh / moveLow, 0.002f / 0.0005f, 0.001f);
        }
    }
}
