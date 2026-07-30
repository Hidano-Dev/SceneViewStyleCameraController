using NUnit.Framework;
using UnityEngine;
using SceneViewStyleCameraController.Handlers;

namespace SceneViewStyleCameraController.Tests
{
    public class DollyHandlerTests
    {
        // 移動量は dollyAmount * sensitivity * pivotDistance。
        // デフォルト状態（pivotDistance = 10）で dollyAmount がそのまま移動量になるよう 0.1 とする。
        private const float DefaultSensitivity = 0.1f;
        private const float DefaultMinPivotDistance = 0.1f;

        private static CameraState CreateDefaultState()
        {
            var position = new Vector3(0f, 0f, -10f);
            var rotation = Quaternion.identity;
            var pivotPoint = Vector3.zero;
            var pivotDistance = 10f;
            return new CameraState(position, rotation, pivotPoint, pivotDistance);
        }

        // =================================================================
        // ApplyScroll: ホイールドリー（ピボット固定・カメラのみ移動）
        // =================================================================

        [Test]
        public void ApplyScroll_ZeroSensitivity_ReturnsOriginalState()
        {
            var state = CreateDefaultState();
            var result = DollyHandler.ApplyScroll(state, 5f, 0f, DefaultMinPivotDistance);

            Assert.AreEqual(state.position, result.position);
            Assert.AreEqual(state.rotation, result.rotation);
            Assert.AreEqual(state.pivotPoint, result.pivotPoint);
            Assert.AreEqual(state.pivotDistance, result.pivotDistance);
        }

        [Test]
        public void ApplyScroll_NegativeSensitivity_ReturnsOriginalState()
        {
            var state = CreateDefaultState();
            var result = DollyHandler.ApplyScroll(state, 5f, -1f, DefaultMinPivotDistance);

            Assert.AreEqual(state.position, result.position);
            Assert.AreEqual(state.rotation, result.rotation);
            Assert.AreEqual(state.pivotPoint, result.pivotPoint);
            Assert.AreEqual(state.pivotDistance, result.pivotDistance);
        }

        [Test]
        public void ApplyScroll_PivotPointUnchanged()
        {
            var state = CreateDefaultState();
            var result = DollyHandler.ApplyScroll(state, 3f, DefaultSensitivity, DefaultMinPivotDistance);

            Assert.AreEqual(state.pivotPoint, result.pivotPoint);
        }

        [Test]
        public void ApplyScroll_PositiveDolly_MovesForward()
        {
            var state = CreateDefaultState();
            var result = DollyHandler.ApplyScroll(state, 3f, DefaultSensitivity, DefaultMinPivotDistance);

            // identity 回転なので前方は +Z。カメラは z=-10 から z=-7 へ近づく
            Assert.Greater(result.position.z, state.position.z);
            Assert.Less(result.pivotDistance, state.pivotDistance);
        }

        [Test]
        public void ApplyScroll_NegativeDolly_MovesBackward()
        {
            var state = CreateDefaultState();
            var result = DollyHandler.ApplyScroll(state, -3f, DefaultSensitivity, DefaultMinPivotDistance);

            // 後退するので z が減少、pivotDistance が増加
            Assert.Less(result.position.z, state.position.z);
            Assert.Greater(result.pivotDistance, state.pivotDistance);
        }

        [Test]
        public void ApplyScroll_PivotDistanceUpdated()
        {
            var state = CreateDefaultState();
            var result = DollyHandler.ApplyScroll(state, 3f, DefaultSensitivity, DefaultMinPivotDistance);

            float expectedDistance = 10f - 3f; // 3 * 0.1 * 10 = 3 前進
            Assert.AreEqual(expectedDistance, result.pivotDistance, 0.001f);
        }

        [Test]
        public void ApplyScroll_MovementScalesWithPivotDistance()
        {
            // 同一入力でもピボット距離が 2 倍なら移動量も 2 倍
            var nearState = CreateDefaultState(); // distance 10
            var farState = new CameraState(
                new Vector3(0f, 0f, -20f), Quaternion.identity, Vector3.zero, 20f);

            var nearResult = DollyHandler.ApplyScroll(nearState, 2f, DefaultSensitivity, DefaultMinPivotDistance);
            var farResult = DollyHandler.ApplyScroll(farState, 2f, DefaultSensitivity, DefaultMinPivotDistance);

            float nearMove = Vector3.Distance(nearState.position, nearResult.position);
            float farMove = Vector3.Distance(farState.position, farResult.position);

            Assert.AreEqual(2f, nearMove, 0.001f);
            Assert.AreEqual(4f, farMove, 0.001f);
        }

        [Test]
        public void ApplyScroll_ClampAtMinPivotDistance()
        {
            var state = CreateDefaultState();
            // pivotDistance=10 のところ 20 前進しようとする → クランプ
            var result = DollyHandler.ApplyScroll(state, 20f, DefaultSensitivity, DefaultMinPivotDistance);

            Assert.AreEqual(DefaultMinPivotDistance, result.pivotDistance, 0.0001f);
            Assert.GreaterOrEqual(result.pivotDistance, DefaultMinPivotDistance);
        }

        [Test]
        public void ApplyScroll_ClampAtMinPivotDistance_PositionCorrect()
        {
            var state = CreateDefaultState();
            var result = DollyHandler.ApplyScroll(state, 20f, DefaultSensitivity, DefaultMinPivotDistance);

            // クランプ後、カメラはピボット点から minPivotDistance の距離にある
            float actualDistance = Vector3.Distance(result.pivotPoint, result.position);
            Assert.AreEqual(DefaultMinPivotDistance, actualDistance, 0.001f);
        }

        [Test]
        public void ApplyScroll_ZeroDollyAmount_NoChange()
        {
            var state = CreateDefaultState();
            var result = DollyHandler.ApplyScroll(state, 0f, DefaultSensitivity, DefaultMinPivotDistance);

            Assert.AreEqual(state.position.x, result.position.x, 0.0001f);
            Assert.AreEqual(state.position.y, result.position.y, 0.0001f);
            Assert.AreEqual(state.position.z, result.position.z, 0.0001f);
            Assert.AreEqual(state.pivotDistance, result.pivotDistance, 0.0001f);
        }

        [Test]
        public void ApplyScroll_RotationUnchanged()
        {
            var state = CreateDefaultState();
            var result = DollyHandler.ApplyScroll(state, 5f, DefaultSensitivity, DefaultMinPivotDistance);

            Assert.AreEqual(state.rotation, result.rotation);
        }

        [Test]
        public void ApplyScroll_RotatedCamera_MovesAlongViewDirection()
        {
            // 90度 Y軸回転：前方は +X 方向
            var rotation = Quaternion.Euler(0f, 90f, 0f);
            var pivotPoint = Vector3.zero;
            var pivotDistance = 10f;
            var position = pivotPoint - rotation * Vector3.forward * pivotDistance;
            var state = new CameraState(position, rotation, pivotPoint, pivotDistance);

            var result = DollyHandler.ApplyScroll(state, 3f, DefaultSensitivity, DefaultMinPivotDistance);

            // +X 方向に移動するはず
            Assert.Greater(result.position.x, state.position.x);
            Assert.AreEqual(state.position.y, result.position.y, 0.001f);
        }

        [Test]
        public void ApplyScroll_SensitivityScalesMovement()
        {
            var state = CreateDefaultState();

            var resultLow = DollyHandler.ApplyScroll(state, 0.5f, 0.05f, DefaultMinPivotDistance);
            var resultHigh = DollyHandler.ApplyScroll(state, 0.5f, 0.2f, DefaultMinPivotDistance);

            float moveLow = Vector3.Distance(state.position, resultLow.position);
            float moveHigh = Vector3.Distance(state.position, resultHigh.position);

            Assert.Greater(moveHigh, moveLow);
        }

        [Test]
        public void ApplyScroll_DollyExactlyToMinPivotDistance()
        {
            var state = CreateDefaultState();
            // pivotDistance=10, 9.9 前進 → 残り 0.1 = minPivotDistance
            var result = DollyHandler.ApplyScroll(state, 9.9f, DefaultSensitivity, DefaultMinPivotDistance);

            Assert.AreEqual(DefaultMinPivotDistance, result.pivotDistance, 0.001f);
        }

        [Test]
        public void ApplyScroll_AlreadyAtMinDistance_ForwardDollyClamps()
        {
            // 既に minPivotDistance の位置にいる場合、さらに前進してもクランプ
            var rotation = Quaternion.identity;
            var pivotPoint = Vector3.zero;
            var position = pivotPoint - rotation * Vector3.forward * DefaultMinPivotDistance;
            var state = new CameraState(position, rotation, pivotPoint, DefaultMinPivotDistance);

            var result = DollyHandler.ApplyScroll(state, 5f, DefaultSensitivity, DefaultMinPivotDistance);

            Assert.AreEqual(DefaultMinPivotDistance, result.pivotDistance, 0.001f);
        }

        [Test]
        public void ApplyScroll_OvershootPivotPoint_ClampsProperly()
        {
            var state = CreateDefaultState();
            // pivotDistance=10 のところ 100 前進（ピボット点を大幅に超過）
            var result = DollyHandler.ApplyScroll(state, 100f, DefaultSensitivity, DefaultMinPivotDistance);

            Assert.AreEqual(DefaultMinPivotDistance, result.pivotDistance, 0.001f);
            Assert.AreEqual(state.pivotPoint, result.pivotPoint);
        }

        [Test]
        public void ApplyScroll_LargeMinPivotDistance_ClampsCorrectly()
        {
            var state = CreateDefaultState();
            float largeMinDist = 5f;
            // pivotDistance=10, 8 前進 → 残り 2 だが minPivotDistance=5 なのでクランプ
            var result = DollyHandler.ApplyScroll(state, 8f, DefaultSensitivity, largeMinDist);

            Assert.AreEqual(largeMinDist, result.pivotDistance, 0.001f);
        }

        [Test]
        public void ApplyScroll_BackwardDolly_NeverClamps()
        {
            var state = CreateDefaultState();
            // 後退はクランプ不要
            var result = DollyHandler.ApplyScroll(state, -100f, DefaultSensitivity, DefaultMinPivotDistance);

            Assert.Greater(result.pivotDistance, state.pivotDistance);
            Assert.AreEqual(state.pivotPoint, result.pivotPoint);
        }

        [Test]
        public void ApplyScroll_EpsilonSensitivity_StillMoves()
        {
            var state = CreateDefaultState();
            var result = DollyHandler.ApplyScroll(state, 1000f, 0.001f, DefaultMinPivotDistance);

            Assert.AreNotEqual(state.position.z, result.position.z);
        }

        [Test]
        public void ApplyScroll_ClampPosition_IsOnForwardVector()
        {
            // クランプされたカメラ位置が、ピボット点からの前方向（カメラの後方）上に正しく配置される
            var state = CreateDefaultState();
            var result = DollyHandler.ApplyScroll(state, 20f, DefaultSensitivity, DefaultMinPivotDistance);

            Vector3 forward = state.rotation * Vector3.forward;
            Vector3 expectedPos = state.pivotPoint - forward * DefaultMinPivotDistance;

            Assert.AreEqual(expectedPos.x, result.position.x, 0.001f);
            Assert.AreEqual(expectedPos.y, result.position.y, 0.001f);
            Assert.AreEqual(expectedPos.z, result.position.z, 0.001f);
        }

        // =================================================================
        // ApplyDrag: Alt + 右ドラッグドリー（ピボットもカメラと同時に移動）
        // =================================================================

        [Test]
        public void ApplyDrag_ZeroSensitivity_ReturnsOriginalState()
        {
            var state = CreateDefaultState();
            var result = DollyHandler.ApplyDrag(state, 5f, 0f, DefaultMinPivotDistance);

            Assert.AreEqual(state.position, result.position);
            Assert.AreEqual(state.rotation, result.rotation);
            Assert.AreEqual(state.pivotPoint, result.pivotPoint);
            Assert.AreEqual(state.pivotDistance, result.pivotDistance);
        }

        [Test]
        public void ApplyDrag_NegativeSensitivity_ReturnsOriginalState()
        {
            var state = CreateDefaultState();
            var result = DollyHandler.ApplyDrag(state, 5f, -1f, DefaultMinPivotDistance);

            Assert.AreEqual(state.position, result.position);
            Assert.AreEqual(state.pivotPoint, result.pivotPoint);
        }

        [Test]
        public void ApplyDrag_PivotMovesWithCamera()
        {
            var state = CreateDefaultState();
            var result = DollyHandler.ApplyDrag(state, 3f, DefaultSensitivity, DefaultMinPivotDistance);

            Vector3 cameraDelta = result.position - state.position;
            Vector3 pivotDelta = result.pivotPoint - state.pivotPoint;

            Assert.AreEqual(cameraDelta.x, pivotDelta.x, 0.0001f);
            Assert.AreEqual(cameraDelta.y, pivotDelta.y, 0.0001f);
            Assert.AreEqual(cameraDelta.z, pivotDelta.z, 0.0001f);
        }

        [Test]
        public void ApplyDrag_PivotDistanceUnchanged()
        {
            var state = CreateDefaultState();
            var result = DollyHandler.ApplyDrag(state, 3f, DefaultSensitivity, DefaultMinPivotDistance);

            Assert.AreEqual(state.pivotDistance, result.pivotDistance, 0.0001f);

            float actualDistance = Vector3.Distance(result.pivotPoint, result.position);
            Assert.AreEqual(state.pivotDistance, actualDistance, 0.001f);
        }

        [Test]
        public void ApplyDrag_PositiveDolly_MovesForward()
        {
            var state = CreateDefaultState();
            var result = DollyHandler.ApplyDrag(state, 3f, DefaultSensitivity, DefaultMinPivotDistance);

            // identity 回転なので前方は +Z。3 * 0.1 * 10 = 3 前進
            Assert.AreEqual(state.position.z + 3f, result.position.z, 0.001f);
            Assert.AreEqual(state.pivotPoint.z + 3f, result.pivotPoint.z, 0.001f);
        }

        [Test]
        public void ApplyDrag_NegativeDolly_MovesBackward()
        {
            var state = CreateDefaultState();
            var result = DollyHandler.ApplyDrag(state, -3f, DefaultSensitivity, DefaultMinPivotDistance);

            Assert.Less(result.position.z, state.position.z);
            Assert.Less(result.pivotPoint.z, state.pivotPoint.z);
            Assert.AreEqual(state.pivotDistance, result.pivotDistance, 0.0001f);
        }

        [Test]
        public void ApplyDrag_CanTravelPastOriginalPivotPoint()
        {
            // ピボットが同時に動くため、元のピボット位置を通り越して前進し続けられる
            var state = CreateDefaultState();
            var result = DollyHandler.ApplyDrag(state, 20f, DefaultSensitivity, DefaultMinPivotDistance);

            // 20 * 0.1 * 10 = 20 前進 → z = -10 + 20 = +10（元のピボット z=0 を超えている）
            Assert.AreEqual(10f, result.position.z, 0.001f);
            Assert.AreEqual(state.pivotDistance, result.pivotDistance, 0.0001f);
        }

        [Test]
        public void ApplyDrag_MovementScalesWithPivotDistance()
        {
            // 同一入力でもピボット距離が 2 倍なら移動量も 2 倍
            var nearState = CreateDefaultState(); // distance 10
            var farState = new CameraState(
                new Vector3(0f, 0f, -20f), Quaternion.identity, Vector3.zero, 20f);

            var nearResult = DollyHandler.ApplyDrag(nearState, 2f, DefaultSensitivity, DefaultMinPivotDistance);
            var farResult = DollyHandler.ApplyDrag(farState, 2f, DefaultSensitivity, DefaultMinPivotDistance);

            float nearMove = Vector3.Distance(nearState.position, nearResult.position);
            float farMove = Vector3.Distance(farState.position, farResult.position);

            Assert.AreEqual(2f, nearMove, 0.001f);
            Assert.AreEqual(4f, farMove, 0.001f);
        }

        [Test]
        public void ApplyDrag_RotationUnchanged()
        {
            var state = CreateDefaultState();
            var result = DollyHandler.ApplyDrag(state, 5f, DefaultSensitivity, DefaultMinPivotDistance);

            Assert.AreEqual(state.rotation, result.rotation);
        }

        [Test]
        public void ApplyDrag_RotatedCamera_MovesAlongViewDirection()
        {
            // 90度 Y軸回転：前方は +X 方向
            var rotation = Quaternion.Euler(0f, 90f, 0f);
            var pivotPoint = Vector3.zero;
            var pivotDistance = 10f;
            var position = pivotPoint - rotation * Vector3.forward * pivotDistance;
            var state = new CameraState(position, rotation, pivotPoint, pivotDistance);

            var result = DollyHandler.ApplyDrag(state, 3f, DefaultSensitivity, DefaultMinPivotDistance);

            Assert.Greater(result.position.x, state.position.x);
            Assert.Greater(result.pivotPoint.x, state.pivotPoint.x);
            Assert.AreEqual(state.position.y, result.position.y, 0.001f);
        }
    }
}
