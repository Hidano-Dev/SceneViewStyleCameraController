using NUnit.Framework;
using UnityEngine;
using SceneViewStyleCameraController.Handlers;

namespace SceneViewStyleCameraController.Tests
{
    /// <summary>
    /// タスク 6.2: ルックアラウンド・フライスルー・FoV の統合動作を検証する。
    /// </summary>
    public class LookAroundFlyThroughFovIntegrationTests
    {
        private const float LookAroundSensitivity = 0.3f;
        private const float FlyMoveSensitivity = 5.0f;
        private const float FlyBoostMultiplier = 5.0f;
        private const float FovSensitivity = 2.0f;
        private const float MinPivotDistance = 0.1f;
        private const float DefaultFov = 60f;
        private const float DeltaTime = 0.016f; // ~60fps

        private static CameraState CreateDefaultState()
        {
            var position = new Vector3(0f, 0f, -10f);
            var rotation = Quaternion.identity;
            var pivotPoint = Vector3.zero;
            var pivotDistance = 10f;
            return new CameraState(position, rotation, pivotPoint, pivotDistance);
        }

        private static InputFrame CreateFlyFrame(
            bool w = false, bool s = false, bool a = false, bool d = false,
            bool q = false, bool e = false, bool shift = false)
        {
            return new InputFrame
            {
                isRightButtonHeld = true,
                isWHeld = w,
                isSHeld = s,
                isAHeld = a,
                isDHeld = d,
                isQHeld = q,
                isEHeld = e,
                isShiftHeld = shift,
                unscaledDeltaTime = DeltaTime
            };
        }

        // --- LookAround: 右ドラッグ（Alt なし）でカメラ位置固定のまま回転 ---

        [Test]
        public void LookAround_PositionIsFixed()
        {
            var state = CreateDefaultState();
            var result = LookAroundHandler.Apply(state, new Vector2(50f, 30f), LookAroundSensitivity, MinPivotDistance);

            Assert.AreEqual(state.position.x, result.position.x, 0.0001f);
            Assert.AreEqual(state.position.y, result.position.y, 0.0001f);
            Assert.AreEqual(state.position.z, result.position.z, 0.0001f);
        }

        [Test]
        public void LookAround_RotationChanges()
        {
            var state = CreateDefaultState();
            var result = LookAroundHandler.Apply(state, new Vector2(50f, 0f), LookAroundSensitivity, MinPivotDistance);

            Assert.AreNotEqual(state.rotation, result.rotation);
        }

        [Test]
        public void LookAround_PivotPointRelocatedToNewForward()
        {
            var state = CreateDefaultState();
            var result = LookAroundHandler.Apply(state, new Vector2(30f, 20f), LookAroundSensitivity, MinPivotDistance);

            // pivotPoint should be at position + newForward * pivotDistance
            Vector3 newForward = result.rotation * Vector3.forward;
            Vector3 expectedPivot = result.position + newForward * result.pivotDistance;

            Assert.AreEqual(expectedPivot.x, result.pivotPoint.x, 0.001f);
            Assert.AreEqual(expectedPivot.y, result.pivotPoint.y, 0.001f);
            Assert.AreEqual(expectedPivot.z, result.pivotPoint.z, 0.001f);
        }

        [Test]
        public void LookAround_PivotDistanceIsPreserved()
        {
            var state = CreateDefaultState();
            var result = LookAroundHandler.Apply(state, new Vector2(50f, 30f), LookAroundSensitivity, MinPivotDistance);

            Assert.AreEqual(state.pivotDistance, result.pivotDistance, 0.0001f);
        }

        [Test]
        public void LookAround_PitchIsClamped()
        {
            var state = CreateDefaultState();
            // 大きな下向き入力でピッチが -89 度を超えないことを確認
            var result = LookAroundHandler.Apply(state, new Vector2(0f, 1000f), LookAroundSensitivity, MinPivotDistance);

            Vector3 euler = result.rotation.eulerAngles;
            float pitch = euler.x;
            if (pitch > 180f) pitch -= 360f;
            // Quaternion.Euler の往復で微小誤差が生じるため許容値を設ける
            Assert.AreEqual(-89f, pitch, 0.01f);
        }

        // --- FlyThrough: 右ボタン保持中の WASDQE 移動 ---

        [Test]
        public void FlyThrough_WASDMovesCamera()
        {
            var state = CreateDefaultState();
            var frame = CreateFlyFrame(w: true);

            var result = FlyThroughHandler.Apply(state, frame, FlyMoveSensitivity, FlyBoostMultiplier, MinPivotDistance);

            Assert.AreNotEqual(state.position, result.position);
        }

        [Test]
        public void FlyThrough_PositionAndPivotMoveEqually()
        {
            var state = CreateDefaultState();
            var frame = CreateFlyFrame(w: true, d: true);

            var result = FlyThroughHandler.Apply(state, frame, FlyMoveSensitivity, FlyBoostMultiplier, MinPivotDistance);

            Vector3 posDelta = result.position - state.position;
            Vector3 pivotDelta = result.pivotPoint - state.pivotPoint;

            Assert.AreEqual(posDelta.x, pivotDelta.x, 0.0001f);
            Assert.AreEqual(posDelta.y, pivotDelta.y, 0.0001f);
            Assert.AreEqual(posDelta.z, pivotDelta.z, 0.0001f);
        }

        [Test]
        public void FlyThrough_PivotDistanceIsPreserved()
        {
            var state = CreateDefaultState();
            var frame = CreateFlyFrame(w: true, e: true);

            var result = FlyThroughHandler.Apply(state, frame, FlyMoveSensitivity, FlyBoostMultiplier, MinPivotDistance);

            Assert.AreEqual(state.pivotDistance, result.pivotDistance, 0.0001f);
        }

        [Test]
        public void FlyThrough_ShiftBoostIncreasesSpeed()
        {
            var state = CreateDefaultState();
            var frameNormal = CreateFlyFrame(w: true, shift: false);
            var frameBoosted = CreateFlyFrame(w: true, shift: true);

            var resultNormal = FlyThroughHandler.Apply(state, frameNormal, FlyMoveSensitivity, FlyBoostMultiplier, MinPivotDistance);
            var resultBoosted = FlyThroughHandler.Apply(state, frameBoosted, FlyMoveSensitivity, FlyBoostMultiplier, MinPivotDistance);

            float distNormal = Vector3.Distance(state.position, resultNormal.position);
            float distBoosted = Vector3.Distance(state.position, resultBoosted.position);

            Assert.Greater(distBoosted, distNormal, "Shift boost should increase movement distance");
        }

        [Test]
        public void FlyThrough_FrameRateIndependent()
        {
            var state = CreateDefaultState();

            // 1 フレーム 0.032s で 1 回
            var frameLong = CreateFlyFrame(w: true);
            frameLong.unscaledDeltaTime = 0.032f;
            var resultLong = FlyThroughHandler.Apply(state, frameLong, FlyMoveSensitivity, FlyBoostMultiplier, MinPivotDistance);

            // 2 フレーム 0.016s で 2 回
            var frameShort = CreateFlyFrame(w: true);
            frameShort.unscaledDeltaTime = 0.016f;
            var resultShort = FlyThroughHandler.Apply(state, frameShort, FlyMoveSensitivity, FlyBoostMultiplier, MinPivotDistance);
            resultShort = FlyThroughHandler.Apply(resultShort, frameShort, FlyMoveSensitivity, FlyBoostMultiplier, MinPivotDistance);

            // 合計移動量はほぼ同じ
            Vector3 deltaLong = resultLong.position - state.position;
            Vector3 deltaShort = resultShort.position - state.position;

            Assert.AreEqual(deltaLong.x, deltaShort.x, 0.001f);
            Assert.AreEqual(deltaLong.y, deltaShort.y, 0.001f);
            Assert.AreEqual(deltaLong.z, deltaShort.z, 0.001f);
        }

        [Test]
        public void FlyThrough_NoMoveWhenRightButtonNotHeld()
        {
            var state = CreateDefaultState();
            var frame = new InputFrame
            {
                isRightButtonHeld = false,
                isWHeld = true,
                unscaledDeltaTime = DeltaTime
            };

            var result = FlyThroughHandler.Apply(state, frame, FlyMoveSensitivity, FlyBoostMultiplier, MinPivotDistance);

            Assert.AreEqual(state.position, result.position);
            Assert.AreEqual(state.pivotPoint, result.pivotPoint);
        }

        // --- FoV: Shift+ホイールで Dolly-Zoom 式の FoV 変更 ---

        [Test]
        public void Fov_DollyZoomFormulaIsSatisfied()
        {
            var state = CreateDefaultState();
            float scrollDelta = 5f;

            var (newState, newFov) = FovHandler.Apply(
                state, DefaultFov, scrollDelta, FovSensitivity, MinPivotDistance, false);

            // Dolly-Zoom: d_old * tan(fov_old/2) == d_new * tan(fov_new/2)
            float lhs = state.pivotDistance * Mathf.Tan(DefaultFov * 0.5f * Mathf.Deg2Rad);
            float rhs = newState.pivotDistance * Mathf.Tan(newFov * 0.5f * Mathf.Deg2Rad);

            Assert.AreEqual(lhs, rhs, 0.01f, "Dolly-Zoom formula must be satisfied");
        }

        [Test]
        public void Fov_PivotPointIsUnchanged()
        {
            var state = CreateDefaultState();

            var (newState, _) = FovHandler.Apply(
                state, DefaultFov, 5f, FovSensitivity, MinPivotDistance, false);

            Assert.AreEqual(state.pivotPoint.x, newState.pivotPoint.x, 0.0001f);
            Assert.AreEqual(state.pivotPoint.y, newState.pivotPoint.y, 0.0001f);
            Assert.AreEqual(state.pivotPoint.z, newState.pivotPoint.z, 0.0001f);
        }

        [Test]
        public void Fov_CameraPositionAndFovUpdateInSameFrame()
        {
            var state = CreateDefaultState();
            float scrollDelta = 10f;

            var (newState, newFov) = FovHandler.Apply(
                state, DefaultFov, scrollDelta, FovSensitivity, MinPivotDistance, false);

            // FoV が変化していること
            Assert.AreNotEqual(DefaultFov, newFov);
            // カメラ位置も変化していること
            Assert.AreNotEqual(state.position, newState.position);
            // pivotDistance が更新されていること
            float actualDist = Vector3.Distance(newState.pivotPoint, newState.position);
            Assert.AreEqual(newState.pivotDistance, actualDist, 0.001f);
        }

        [Test]
        public void Fov_ClampedTo1_179()
        {
            var state = CreateDefaultState();

            // 極端な正方向スクロール
            var (_, fovUp) = FovHandler.Apply(
                state, DefaultFov, 100f, FovSensitivity, MinPivotDistance, false);
            Assert.LessOrEqual(fovUp, 179f);
            Assert.GreaterOrEqual(fovUp, 1f);

            // 極端な負方向スクロール
            var (_, fovDown) = FovHandler.Apply(
                state, DefaultFov, -100f, FovSensitivity, MinPivotDistance, false);
            Assert.LessOrEqual(fovDown, 179f);
            Assert.GreaterOrEqual(fovDown, 1f);
        }

        [Test]
        public void Fov_OrthographicCamera_IgnoresInput()
        {
            var state = CreateDefaultState();

            var (newState, newFov) = FovHandler.Apply(
                state, DefaultFov, 10f, FovSensitivity, MinPivotDistance, true);

            Assert.AreEqual(DefaultFov, newFov);
            Assert.AreEqual(state.position, newState.position);
            Assert.AreEqual(state.pivotDistance, newState.pivotDistance, 0.0001f);
        }

        // --- シーケンシャル統合テスト ---

        [Test]
        public void Sequential_LookAroundThenFlyThrough_StateRemainsConsistent()
        {
            var state = CreateDefaultState();

            // Step 1: LookAround（カメラ位置固定で回転）
            state = LookAroundHandler.Apply(state, new Vector2(30f, 10f), LookAroundSensitivity, MinPivotDistance);
            Assert.AreEqual(state.pivotDistance, Vector3.Distance(state.position, state.pivotPoint), 0.001f);

            // Step 2: FlyThrough（新しい向きで前進）
            var frame = CreateFlyFrame(w: true);
            state = FlyThroughHandler.Apply(state, frame, FlyMoveSensitivity, FlyBoostMultiplier, MinPivotDistance);
            Assert.AreEqual(state.pivotDistance, Vector3.Distance(state.position, state.pivotPoint), 0.001f);

            // pivotPoint は position + forward * pivotDistance にあること
            Vector3 forward = state.rotation * Vector3.forward;
            Vector3 expectedPivot = state.position + forward * state.pivotDistance;
            Assert.AreEqual(expectedPivot.x, state.pivotPoint.x, 0.01f);
            Assert.AreEqual(expectedPivot.y, state.pivotPoint.y, 0.01f);
            Assert.AreEqual(expectedPivot.z, state.pivotPoint.z, 0.01f);
        }

        [Test]
        public void Sequential_LookAroundThenFov_StateRemainsConsistent()
        {
            var state = CreateDefaultState();
            float fov = DefaultFov;

            // Step 1: LookAround
            state = LookAroundHandler.Apply(state, new Vector2(20f, -15f), LookAroundSensitivity, MinPivotDistance);

            // Step 2: FoV 変更
            var (newState, newFov) = FovHandler.Apply(
                state, fov, 5f, FovSensitivity, MinPivotDistance, false);

            // pivotPoint は不変
            Assert.AreEqual(state.pivotPoint.x, newState.pivotPoint.x, 0.001f);
            Assert.AreEqual(state.pivotPoint.y, newState.pivotPoint.y, 0.001f);
            Assert.AreEqual(state.pivotPoint.z, newState.pivotPoint.z, 0.001f);

            // Dolly-Zoom 式が成立
            float lhs = state.pivotDistance * Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);
            float rhs = newState.pivotDistance * Mathf.Tan(newFov * 0.5f * Mathf.Deg2Rad);
            Assert.AreEqual(lhs, rhs, 0.01f);
        }

        [Test]
        public void Sequential_FlyThroughThenFov_StateRemainsConsistent()
        {
            var state = CreateDefaultState();
            float fov = DefaultFov;

            // Step 1: FlyThrough
            var frame = CreateFlyFrame(w: true, d: true);
            state = FlyThroughHandler.Apply(state, frame, FlyMoveSensitivity, FlyBoostMultiplier, MinPivotDistance);

            // Step 2: FoV 変更
            var (newState, newFov) = FovHandler.Apply(
                state, fov, -3f, FovSensitivity, MinPivotDistance, false);

            float finalDist = Vector3.Distance(newState.pivotPoint, newState.position);
            Assert.AreEqual(newState.pivotDistance, finalDist, 0.001f);
            Assert.GreaterOrEqual(newState.pivotDistance, MinPivotDistance);
        }

        [Test]
        public void Sequential_AllThreeOperations_StateRemainsConsistent()
        {
            var state = CreateDefaultState();
            float fov = DefaultFov;

            // Step 1: LookAround
            state = LookAroundHandler.Apply(state, new Vector2(15f, -10f), LookAroundSensitivity, MinPivotDistance);

            // Step 2: FlyThrough
            var frame = CreateFlyFrame(w: true, e: true);
            state = FlyThroughHandler.Apply(state, frame, FlyMoveSensitivity, FlyBoostMultiplier, MinPivotDistance);

            // Step 3: FoV
            var (newState, newFov) = FovHandler.Apply(
                state, fov, 8f, FovSensitivity, MinPivotDistance, false);

            // 最終一貫性チェック
            float finalDist = Vector3.Distance(newState.pivotPoint, newState.position);
            Assert.AreEqual(newState.pivotDistance, finalDist, 0.001f,
                "Final: pivotDistance must match actual camera-to-pivot distance");
            Assert.GreaterOrEqual(newState.pivotDistance, MinPivotDistance,
                "Final: pivotDistance must be >= minPivotDistance");
            Assert.GreaterOrEqual(newFov, 1f);
            Assert.LessOrEqual(newFov, 179f);

            // 回転の正規化チェック
            float quatMag = Mathf.Sqrt(
                newState.rotation.x * newState.rotation.x +
                newState.rotation.y * newState.rotation.y +
                newState.rotation.z * newState.rotation.z +
                newState.rotation.w * newState.rotation.w);
            Assert.AreEqual(1f, quatMag, 0.01f,
                "Final: rotation quaternion must remain normalized");
        }

        [Test]
        public void Sequential_MultipleIterations_StateRemainsConsistent()
        {
            var state = CreateDefaultState();
            float fov = DefaultFov;

            for (int i = 0; i < 10; i++)
            {
                // LookAround
                state = LookAroundHandler.Apply(state, new Vector2(3f, 2f), LookAroundSensitivity, MinPivotDistance);

                // FlyThrough
                var frame = CreateFlyFrame(w: true);
                state = FlyThroughHandler.Apply(state, frame, FlyMoveSensitivity, FlyBoostMultiplier, MinPivotDistance);

                // FoV
                var (newState, newFov) = FovHandler.Apply(
                    state, fov, 0.5f, FovSensitivity, MinPivotDistance, false);
                state = newState;
                fov = newFov;
            }

            float finalDist = Vector3.Distance(state.pivotPoint, state.position);
            Assert.AreEqual(state.pivotDistance, finalDist, 0.01f,
                "After many iterations: pivotDistance must match actual distance");
            Assert.GreaterOrEqual(state.pivotDistance, MinPivotDistance);
            Assert.GreaterOrEqual(fov, 1f);
            Assert.LessOrEqual(fov, 179f);

            float quatMag = Mathf.Sqrt(
                state.rotation.x * state.rotation.x +
                state.rotation.y * state.rotation.y +
                state.rotation.z * state.rotation.z +
                state.rotation.w * state.rotation.w);
            Assert.AreEqual(1f, quatMag, 0.01f);
        }
    }
}
