using NUnit.Framework;
using UnityEngine;
using SceneViewStyleCameraController.Handlers;

namespace SceneViewStyleCameraController.Tests
{
    public class DollyHandlerTests
    {
        private const float DefaultSensitivity = 1f;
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
            var result = DollyHandler.Apply(state, 5f, 0f, DefaultMinPivotDistance);

            Assert.AreEqual(state.position, result.position);
            Assert.AreEqual(state.rotation, result.rotation);
            Assert.AreEqual(state.pivotPoint, result.pivotPoint);
            Assert.AreEqual(state.pivotDistance, result.pivotDistance);
        }

        [Test]
        public void Apply_NegativeSensitivity_ReturnsOriginalState()
        {
            var state = CreateDefaultState();
            var result = DollyHandler.Apply(state, 5f, -1f, DefaultMinPivotDistance);

            Assert.AreEqual(state.position, result.position);
            Assert.AreEqual(state.rotation, result.rotation);
            Assert.AreEqual(state.pivotPoint, result.pivotPoint);
            Assert.AreEqual(state.pivotDistance, result.pivotDistance);
        }

        [Test]
        public void Apply_PivotPointUnchanged()
        {
            var state = CreateDefaultState();
            var result = DollyHandler.Apply(state, 3f, DefaultSensitivity, DefaultMinPivotDistance);

            Assert.AreEqual(state.pivotPoint, result.pivotPoint);
        }

        [Test]
        public void Apply_PositiveDolly_MovesForward()
        {
            var state = CreateDefaultState();
            var result = DollyHandler.Apply(state, 3f, DefaultSensitivity, DefaultMinPivotDistance);

            // identity 回転なので前方は +Z。カメラは z=-10 から z=-7 へ近づく
            Assert.Greater(result.position.z, state.position.z);
            Assert.Less(result.pivotDistance, state.pivotDistance);
        }

        [Test]
        public void Apply_NegativeDolly_MovesBackward()
        {
            var state = CreateDefaultState();
            var result = DollyHandler.Apply(state, -3f, DefaultSensitivity, DefaultMinPivotDistance);

            // 後退するので z が減少、pivotDistance が増加
            Assert.Less(result.position.z, state.position.z);
            Assert.Greater(result.pivotDistance, state.pivotDistance);
        }

        [Test]
        public void Apply_PivotDistanceUpdated()
        {
            var state = CreateDefaultState();
            var result = DollyHandler.Apply(state, 3f, DefaultSensitivity, DefaultMinPivotDistance);

            float expectedDistance = 10f - 3f; // 前方に3移動
            Assert.AreEqual(expectedDistance, result.pivotDistance, 0.001f);
        }

        [Test]
        public void Apply_ClampAtMinPivotDistance()
        {
            var state = CreateDefaultState();
            // pivotDistance=10 のところ 20 前進しようとする → クランプ
            var result = DollyHandler.Apply(state, 20f, DefaultSensitivity, DefaultMinPivotDistance);

            Assert.AreEqual(DefaultMinPivotDistance, result.pivotDistance, 0.0001f);
            Assert.GreaterOrEqual(result.pivotDistance, DefaultMinPivotDistance);
        }

        [Test]
        public void Apply_ClampAtMinPivotDistance_PositionCorrect()
        {
            var state = CreateDefaultState();
            var result = DollyHandler.Apply(state, 20f, DefaultSensitivity, DefaultMinPivotDistance);

            // クランプ後、カメラはピボット点から minPivotDistance の距離にある
            float actualDistance = Vector3.Distance(result.pivotPoint, result.position);
            Assert.AreEqual(DefaultMinPivotDistance, actualDistance, 0.001f);
        }

        [Test]
        public void Apply_ZeroDollyAmount_NoChange()
        {
            var state = CreateDefaultState();
            var result = DollyHandler.Apply(state, 0f, DefaultSensitivity, DefaultMinPivotDistance);

            Assert.AreEqual(state.position.x, result.position.x, 0.0001f);
            Assert.AreEqual(state.position.y, result.position.y, 0.0001f);
            Assert.AreEqual(state.position.z, result.position.z, 0.0001f);
            Assert.AreEqual(state.pivotDistance, result.pivotDistance, 0.0001f);
        }

        [Test]
        public void Apply_RotationUnchanged()
        {
            var state = CreateDefaultState();
            var result = DollyHandler.Apply(state, 5f, DefaultSensitivity, DefaultMinPivotDistance);

            Assert.AreEqual(state.rotation, result.rotation);
        }

        [Test]
        public void Apply_RotatedCamera_MovesAlongViewDirection()
        {
            // 90度 Y軸回転：前方は +X 方向
            var rotation = Quaternion.Euler(0f, 90f, 0f);
            var pivotPoint = Vector3.zero;
            var pivotDistance = 10f;
            var position = pivotPoint - rotation * Vector3.forward * pivotDistance;
            var state = new CameraState(position, rotation, pivotPoint, pivotDistance);

            var result = DollyHandler.Apply(state, 3f, DefaultSensitivity, DefaultMinPivotDistance);

            // +X 方向に移動するはず
            Assert.Greater(result.position.x, state.position.x);
            Assert.AreEqual(state.position.y, result.position.y, 0.001f);
        }

        [Test]
        public void Apply_SensitivityScalesMovement()
        {
            var state = CreateDefaultState();

            var resultLow = DollyHandler.Apply(state, 5f, 0.5f, DefaultMinPivotDistance);
            var resultHigh = DollyHandler.Apply(state, 5f, 2.0f, DefaultMinPivotDistance);

            float moveLow = Vector3.Distance(state.position, resultLow.position);
            float moveHigh = Vector3.Distance(state.position, resultHigh.position);

            Assert.Greater(moveHigh, moveLow);
        }

        [Test]
        public void Apply_DollyExactlyToMinPivotDistance()
        {
            var state = CreateDefaultState();
            // pivotDistance=10, 9.9 前進 → 残り 0.1 = minPivotDistance
            var result = DollyHandler.Apply(state, 9.9f, DefaultSensitivity, DefaultMinPivotDistance);

            Assert.AreEqual(DefaultMinPivotDistance, result.pivotDistance, 0.001f);
        }

        [Test]
        public void Apply_AlreadyAtMinDistance_ForwardDollyClamps()
        {
            // 既に minPivotDistance の位置にいる場合、さらに前進してもクランプ
            var rotation = Quaternion.identity;
            var pivotPoint = Vector3.zero;
            var position = pivotPoint - rotation * Vector3.forward * DefaultMinPivotDistance;
            var state = new CameraState(position, rotation, pivotPoint, DefaultMinPivotDistance);

            var result = DollyHandler.Apply(state, 5f, DefaultSensitivity, DefaultMinPivotDistance);

            Assert.AreEqual(DefaultMinPivotDistance, result.pivotDistance, 0.001f);
        }

        [Test]
        public void Apply_OvershootPivotPoint_ClampsProperly()
        {
            var state = CreateDefaultState();
            // pivotDistance=10 のところ 100 前進（ピボット点を大幅に超過）
            var result = DollyHandler.Apply(state, 100f, DefaultSensitivity, DefaultMinPivotDistance);

            Assert.AreEqual(DefaultMinPivotDistance, result.pivotDistance, 0.001f);
            Assert.AreEqual(state.pivotPoint, result.pivotPoint);
        }

        [Test]
        public void Apply_LargeMinPivotDistance_ClampsCorrectly()
        {
            var state = CreateDefaultState();
            float largeMinDist = 5f;
            // pivotDistance=10, 8 前進 → 残り 2 だが minPivotDistance=5 なのでクランプ
            var result = DollyHandler.Apply(state, 8f, DefaultSensitivity, largeMinDist);

            Assert.AreEqual(largeMinDist, result.pivotDistance, 0.001f);
        }

        [Test]
        public void Apply_BackwardDolly_NeverClamps()
        {
            var state = CreateDefaultState();
            // 後退はクランプ不要
            var result = DollyHandler.Apply(state, -100f, DefaultSensitivity, DefaultMinPivotDistance);

            Assert.Greater(result.pivotDistance, state.pivotDistance);
            Assert.AreEqual(state.pivotPoint, result.pivotPoint);
        }

        [Test]
        public void Apply_EpsilonSensitivity_StillMoves()
        {
            var state = CreateDefaultState();
            var result = DollyHandler.Apply(state, 1000f, 0.001f, DefaultMinPivotDistance);

            Assert.AreNotEqual(state.position.z, result.position.z);
        }

        [Test]
        public void Apply_ClampPosition_IsOnForwardVector()
        {
            // クランプされたカメラ位置が、ピボット点からの前方向（カメラの後方）上に正しく配置される
            var state = CreateDefaultState();
            var result = DollyHandler.Apply(state, 20f, DefaultSensitivity, DefaultMinPivotDistance);

            Vector3 forward = state.rotation * Vector3.forward;
            Vector3 expectedPos = state.pivotPoint - forward * DefaultMinPivotDistance;

            Assert.AreEqual(expectedPos.x, result.position.x, 0.001f);
            Assert.AreEqual(expectedPos.y, result.position.y, 0.001f);
            Assert.AreEqual(expectedPos.z, result.position.z, 0.001f);
        }
    }
}
