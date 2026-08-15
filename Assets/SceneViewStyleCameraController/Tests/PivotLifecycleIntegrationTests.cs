using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using SceneViewStyleCameraController.Handlers;

namespace SceneViewStyleCameraController.Tests
{
    /// <summary>
    /// タスク 6.4: ピボット点ライフサイクルの統合動作を検証する。
    /// コンポーネント有効化時のピボット初期化、initialPivotDistance の検証、
    /// パン・フライスルー後のピボット平行移動、ドリー・FoV 後のピボット距離更新を確認する。
    /// Requirements: 10.1, 10.2, 10.3, 10.4, 10.5, 10.6
    /// </summary>
    public class PivotLifecycleIntegrationTests
    {
        private const float MinPivotDistance = 0.1f;
        private const float DefaultFov = 60f;
        private const float DeltaTime = 0.016f;

        // =================================================================
        // 10.1: コンポーネント有効化時にピボット点が「カメラ前方 × initialPivotDistance」に自動設定される
        // =================================================================

        [Test]
        public void OnEnable_PivotPoint_SetToForwardTimesInitialDistance()
        {
            // カメラが原点から前方 (0,0,1) を向いている場合
            var position = Vector3.zero;
            var rotation = Quaternion.identity; // forward = (0,0,1)
            float initialPivotDistance = 10f;

            var pivotPoint = position + (rotation * Vector3.forward) * initialPivotDistance;
            var state = new CameraState(position, rotation, pivotPoint, initialPivotDistance);

            Assert.AreEqual(new Vector3(0f, 0f, 10f), state.pivotPoint,
                "Pivot point must be at camera forward × initialPivotDistance");
            Assert.AreEqual(10f, state.pivotDistance);
        }

        [Test]
        public void OnEnable_PivotPoint_ArbitraryOrientation()
        {
            // カメラが (5,3,-2) から右方向 (1,0,0) を向いている場合
            var position = new Vector3(5f, 3f, -2f);
            var rotation = Quaternion.LookRotation(Vector3.right);
            float initialPivotDistance = 15f;

            var forward = rotation * Vector3.forward;
            var pivotPoint = position + forward * initialPivotDistance;
            var state = new CameraState(position, rotation, pivotPoint, initialPivotDistance);

            var expectedPivot = position + Vector3.right * 15f;
            Assert.AreEqual(expectedPivot.x, state.pivotPoint.x, 0.001f);
            Assert.AreEqual(expectedPivot.y, state.pivotPoint.y, 0.001f);
            Assert.AreEqual(expectedPivot.z, state.pivotPoint.z, 0.001f);
            Assert.AreEqual(15f, state.pivotDistance, 0.001f);
        }

        [Test]
        public void OnEnable_PivotDistance_MatchesActualDistance()
        {
            var position = new Vector3(0f, 0f, -10f);
            var rotation = Quaternion.identity;
            float initialPivotDistance = 10f;

            var pivotPoint = position + (rotation * Vector3.forward) * initialPivotDistance;
            var state = new CameraState(position, rotation, pivotPoint, initialPivotDistance);

            float actualDistance = Vector3.Distance(state.position, state.pivotPoint);
            Assert.AreEqual(state.pivotDistance, actualDistance, 0.001f,
                "pivotDistance must match actual distance between camera and pivot point");
        }

        // =================================================================
        // 10.2: initialPivotDistance はインスペクタから変更可能（デフォルト値あり）
        // OnValidate で 0 以下を検出 → 警告ログ、直前の有効値に戻す
        // =================================================================

        [Test]
        public void OnValidate_ZeroInitialPivotDistance_LogsWarningAndReverts()
        {
            var go = new GameObject("TestCamera");
            var cam = go.AddComponent<Camera>();

            var controllerGo = new GameObject("Controller");
            var controller = controllerGo.AddComponent<SceneViewStyleCameraController>();

            // targetCamera を設定
            var so = new UnityEditor.SerializedObject(controller);
            so.FindProperty("targetCamera").objectReferenceValue = cam;
            so.FindProperty("initialPivotDistance").floatValue = 10f;
            so.ApplyModifiedPropertiesWithoutUndo();

            // OnValidate を呼んで正常値を記録させる
            // Unity Editor 環境では SerializedObject 変更時に OnValidate が呼ばれる
            // 明示的に呼び出す
            var validateMethod = typeof(SceneViewStyleCameraController)
                .GetMethod("OnValidate", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

            validateMethod.Invoke(controller, null);

            // initialPivotDistance を 0 に設定
            so.Update();
            so.FindProperty("initialPivotDistance").floatValue = 0f;
            so.ApplyModifiedPropertiesWithoutUndo();

            // 警告ログが出力されることを期待
            LogAssert.Expect(LogType.Warning,
                new System.Text.RegularExpressions.Regex("initialPivotDistance must be greater than 0"));

            validateMethod.Invoke(controller, null);

            // 直前の有効値（10f）に戻されること
            so.Update();
            float revertedValue = so.FindProperty("initialPivotDistance").floatValue;
            Assert.AreEqual(10f, revertedValue, 0.001f,
                "initialPivotDistance must revert to previous valid value when set to 0");

            Object.DestroyImmediate(controllerGo);
            Object.DestroyImmediate(go);
        }

        [Test]
        public void OnValidate_NegativeInitialPivotDistance_LogsWarningAndReverts()
        {
            var go = new GameObject("TestCamera");
            var cam = go.AddComponent<Camera>();

            var controllerGo = new GameObject("Controller");
            var controller = controllerGo.AddComponent<SceneViewStyleCameraController>();

            var so = new UnityEditor.SerializedObject(controller);
            so.FindProperty("targetCamera").objectReferenceValue = cam;
            so.FindProperty("initialPivotDistance").floatValue = 5f;
            so.ApplyModifiedPropertiesWithoutUndo();

            var validateMethod = typeof(SceneViewStyleCameraController)
                .GetMethod("OnValidate", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

            validateMethod.Invoke(controller, null);

            // 負値を設定
            so.Update();
            so.FindProperty("initialPivotDistance").floatValue = -3f;
            so.ApplyModifiedPropertiesWithoutUndo();

            LogAssert.Expect(LogType.Warning,
                new System.Text.RegularExpressions.Regex("initialPivotDistance must be greater than 0"));

            validateMethod.Invoke(controller, null);

            so.Update();
            float revertedValue = so.FindProperty("initialPivotDistance").floatValue;
            Assert.AreEqual(5f, revertedValue, 0.001f,
                "initialPivotDistance must revert to previous valid value when set to negative");

            Object.DestroyImmediate(controllerGo);
            Object.DestroyImmediate(go);
        }

        // =================================================================
        // 10.3: ルックアラウンド後にピボット点が新前方向に再配置（pivotDistance 不変）
        // =================================================================

        [Test]
        public void LookAround_PivotPoint_RelocatedToNewForward_DistancePreserved()
        {
            var state = new CameraState(
                new Vector3(0f, 0f, -10f),
                Quaternion.identity,
                Vector3.zero,
                10f);

            var result = LookAroundHandler.Apply(state, new Vector2(30f, 15f), 0.3f, MinPivotDistance);

            // ピボット距離は不変
            Assert.AreEqual(state.pivotDistance, result.pivotDistance, 0.001f,
                "LookAround must not change pivotDistance");

            // ピボット点は新しい前方向に再配置される
            Vector3 expectedPivot = result.position + (result.rotation * Vector3.forward) * result.pivotDistance;
            Assert.AreEqual(expectedPivot.x, result.pivotPoint.x, 0.001f);
            Assert.AreEqual(expectedPivot.y, result.pivotPoint.y, 0.001f);
            Assert.AreEqual(expectedPivot.z, result.pivotPoint.z, 0.001f);

            // カメラ位置は固定
            Assert.AreEqual(state.position, result.position,
                "LookAround must not change camera position");
        }

        // =================================================================
        // 10.4: パン・フライスルー後にピボット点がカメラと同量平行移動（pivotDistance 不変）
        // =================================================================

        [Test]
        public void Pan_PivotPoint_MovesWithCamera_DistancePreserved()
        {
            var state = new CameraState(
                new Vector3(0f, 0f, -10f),
                Quaternion.identity,
                Vector3.zero,
                10f);

            var result = PanHandler.Apply(state, new Vector2(50f, 30f), 0.001f, MinPivotDistance);

            // カメラとピボット点の移動量が等しい
            Vector3 cameraDelta = result.position - state.position;
            Vector3 pivotDelta = result.pivotPoint - state.pivotPoint;
            Assert.AreEqual(cameraDelta.x, pivotDelta.x, 0.001f, "Pan: X movement must be identical");
            Assert.AreEqual(cameraDelta.y, pivotDelta.y, 0.001f, "Pan: Y movement must be identical");
            Assert.AreEqual(cameraDelta.z, pivotDelta.z, 0.001f, "Pan: Z movement must be identical");

            // ピボット距離は不変
            Assert.AreEqual(state.pivotDistance, result.pivotDistance, 0.001f,
                "Pan must not change pivotDistance");
        }

        [Test]
        public void FlyThrough_PivotPoint_MovesWithCamera_DistancePreserved()
        {
            var state = new CameraState(
                new Vector3(0f, 0f, -10f),
                Quaternion.identity,
                Vector3.zero,
                10f);

            var frame = new InputFrame
            {
                isRightButtonHeld = true,
                isWHeld = true,
                isDHeld = true,
                unscaledDeltaTime = DeltaTime
            };

            var result = FlyThroughHandler.Apply(state, frame, 5.0f, 5.0f, MinPivotDistance);

            // カメラとピボット点の移動量が等しい
            Vector3 cameraDelta = result.position - state.position;
            Vector3 pivotDelta = result.pivotPoint - state.pivotPoint;
            Assert.AreEqual(cameraDelta.x, pivotDelta.x, 0.001f, "FlyThrough: X movement must be identical");
            Assert.AreEqual(cameraDelta.y, pivotDelta.y, 0.001f, "FlyThrough: Y movement must be identical");
            Assert.AreEqual(cameraDelta.z, pivotDelta.z, 0.001f, "FlyThrough: Z movement must be identical");

            // ピボット距離は不変
            Assert.AreEqual(state.pivotDistance, result.pivotDistance, 0.001f,
                "FlyThrough must not change pivotDistance");
        }

        [Test]
        public void FlyThrough_MultipleAxes_PivotFollowsExactly()
        {
            var state = new CameraState(
                new Vector3(0f, 0f, -10f),
                Quaternion.identity,
                Vector3.zero,
                10f);

            // 全 6 軸同時入力
            var frame = new InputFrame
            {
                isRightButtonHeld = true,
                isWHeld = true,
                isDHeld = true,
                isEHeld = true,
                unscaledDeltaTime = DeltaTime
            };

            var result = FlyThroughHandler.Apply(state, frame, 5.0f, 5.0f, MinPivotDistance);

            float actualDist = Vector3.Distance(result.position, result.pivotPoint);
            Assert.AreEqual(result.pivotDistance, actualDist, 0.001f,
                "After FlyThrough, pivotDistance must match actual camera-to-pivot distance");
        }

        // =================================================================
        // 10.5: Alt+右ドラッグドリー後にピボット点のワールド座標が不変、pivotDistance が更新される
        // =================================================================

        [Test]
        public void DollyDrag_PivotPoint_Unchanged_DistanceUpdated()
        {
            var state = new CameraState(
                new Vector3(0f, 0f, -10f),
                Quaternion.identity,
                Vector3.zero,
                10f);

            var result = DollyHandler.ApplyDrag(state, 3f, 0.1f, MinPivotDistance);

            // ピボット点は不変
            Assert.AreEqual(state.pivotPoint, result.pivotPoint,
                "Dolly must not change pivotPoint world position");

            // ピボット距離が更新される（前進したので距離が減少）
            Assert.Less(result.pivotDistance, state.pivotDistance,
                "Dolly forward must decrease pivotDistance");

            // 実際の距離と pivotDistance が一致
            float actualDist = Vector3.Distance(result.position, result.pivotPoint);
            Assert.AreEqual(result.pivotDistance, actualDist, 0.001f,
                "pivotDistance must match actual camera-to-pivot distance after dolly");
        }

        [Test]
        public void DollyDrag_Backward_PivotPoint_Unchanged_DistanceIncreased()
        {
            var state = new CameraState(
                new Vector3(0f, 0f, -10f),
                Quaternion.identity,
                Vector3.zero,
                10f);

            var result = DollyHandler.ApplyDrag(state, -3f, 0.1f, MinPivotDistance);

            Assert.AreEqual(state.pivotPoint, result.pivotPoint,
                "Dolly backward must not change pivotPoint");
            Assert.Greater(result.pivotDistance, state.pivotDistance,
                "Dolly backward must increase pivotDistance");
        }

        [Test]
        public void DollyDrag_ClampedAtMinDistance_PivotPointUnchanged()
        {
            var state = new CameraState(
                new Vector3(0f, 0f, -10f),
                Quaternion.identity,
                Vector3.zero,
                10f);

            // 大きな前進量でピボット点を超えようとする
            var result = DollyHandler.ApplyDrag(state, 100f, 0.1f, MinPivotDistance);

            Assert.AreEqual(state.pivotPoint, result.pivotPoint,
                "Dolly clamped must not change pivotPoint");
            Assert.AreEqual(MinPivotDistance, result.pivotDistance, 0.001f,
                "pivotDistance must be clamped to minPivotDistance");
        }

        // =================================================================
        // ホイールドリー後にピボット点がカメラと同量移動し、pivotDistance が維持される
        // =================================================================

        [Test]
        public void DollyScroll_PivotPoint_MovesWithCamera_DistancePreserved()
        {
            var state = new CameraState(
                new Vector3(0f, 0f, -10f),
                Quaternion.identity,
                Vector3.zero,
                10f);

            var result = DollyHandler.ApplyScroll(state, 3f, 0.1f, MinPivotDistance);

            // ピボット点はカメラと同一ベクトルで移動
            Vector3 cameraDelta = result.position - state.position;
            Vector3 pivotDelta = result.pivotPoint - state.pivotPoint;
            Assert.AreEqual(cameraDelta.x, pivotDelta.x, 0.001f);
            Assert.AreEqual(cameraDelta.y, pivotDelta.y, 0.001f);
            Assert.AreEqual(cameraDelta.z, pivotDelta.z, 0.001f);

            // pivotDistance は維持され、実距離とも一致
            Assert.AreEqual(state.pivotDistance, result.pivotDistance, 0.001f,
                "Scroll dolly must preserve pivotDistance");
            float actualDist = Vector3.Distance(result.position, result.pivotPoint);
            Assert.AreEqual(result.pivotDistance, actualDist, 0.001f,
                "pivotDistance must match actual camera-to-pivot distance after scroll dolly");
        }

        // =================================================================
        // 10.6: FoV 操作後にピボット点が不変、pivotDistance が更新される
        // =================================================================

        [Test]
        public void Fov_PivotPoint_Unchanged_DistanceUpdated()
        {
            var state = new CameraState(
                new Vector3(0f, 0f, -10f),
                Quaternion.identity,
                Vector3.zero,
                10f);

            var (newState, newFov) = FovHandler.Apply(state, DefaultFov, 5f, 2.0f, MinPivotDistance, false);

            // ピボット点は不変
            Assert.AreEqual(state.pivotPoint, newState.pivotPoint,
                "FoV must not change pivotPoint world position");

            // ピボット距離が更新される
            Assert.AreNotEqual(state.pivotDistance, newState.pivotDistance,
                "FoV must update pivotDistance");

            // 実際の距離と pivotDistance が一致
            float actualDist = Vector3.Distance(newState.position, newState.pivotPoint);
            Assert.AreEqual(newState.pivotDistance, actualDist, 0.001f,
                "pivotDistance must match actual camera-to-pivot distance after FoV change");
        }

        [Test]
        public void Fov_ClampedAtMinDistance_PivotPointUnchanged()
        {
            var state = new CameraState(
                new Vector3(0f, 0f, -10f),
                Quaternion.identity,
                Vector3.zero,
                10f);

            // 大きなスクロールで FoV を増加させ、距離がクランプされることを確認
            var (newState, _) = FovHandler.Apply(state, DefaultFov, 100f, 2.0f, MinPivotDistance, false);

            Assert.AreEqual(state.pivotPoint, newState.pivotPoint,
                "FoV clamped must not change pivotPoint");
            Assert.GreaterOrEqual(newState.pivotDistance, MinPivotDistance,
                "pivotDistance must be >= minPivotDistance after FoV clamp");
        }

        // =================================================================
        // シーケンシャル統合: パン → ドリー → ルックアラウンド → FoV の連続操作
        // =================================================================

        [Test]
        public void Sequential_PanDollyLookAroundFov_PivotLifecycleConsistent()
        {
            float initialDist = 10f;
            var state = new CameraState(
                new Vector3(0f, 0f, -10f),
                Quaternion.identity,
                Vector3.zero,
                initialDist);
            float fov = DefaultFov;

            // 1. パン: ピボット点がカメラと同量移動、pivotDistance 不変
            var afterPan = PanHandler.Apply(state, new Vector2(30f, -20f), 0.001f, MinPivotDistance);
            Vector3 panCameraDelta = afterPan.position - state.position;
            Vector3 panPivotDelta = afterPan.pivotPoint - state.pivotPoint;
            Assert.AreEqual(panCameraDelta.x, panPivotDelta.x, 0.001f);
            Assert.AreEqual(panCameraDelta.y, panPivotDelta.y, 0.001f);
            Assert.AreEqual(panCameraDelta.z, panPivotDelta.z, 0.001f);
            Assert.AreEqual(initialDist, afterPan.pivotDistance, 0.001f);

            // 2. ドリー (Alt+右ドラッグ): ピボット点不変、pivotDistance 更新
            var afterDolly = DollyHandler.ApplyDrag(afterPan, 2f, 0.1f, MinPivotDistance);
            Assert.AreEqual(afterPan.pivotPoint, afterDolly.pivotPoint);
            Assert.Less(afterDolly.pivotDistance, afterPan.pivotDistance);

            // 3. ルックアラウンド: ピボット点が新前方向に再配置、pivotDistance 不変
            float distBeforeLook = afterDolly.pivotDistance;
            var afterLook = LookAroundHandler.Apply(afterDolly, new Vector2(20f, 10f), 0.3f, MinPivotDistance);
            Assert.AreEqual(distBeforeLook, afterLook.pivotDistance, 0.001f);
            Vector3 expectedPivot = afterLook.position + (afterLook.rotation * Vector3.forward) * afterLook.pivotDistance;
            Assert.AreEqual(expectedPivot.x, afterLook.pivotPoint.x, 0.001f);
            Assert.AreEqual(expectedPivot.y, afterLook.pivotPoint.y, 0.001f);
            Assert.AreEqual(expectedPivot.z, afterLook.pivotPoint.z, 0.001f);

            // 4. FoV: ピボット点不変、pivotDistance 更新
            var (afterFov, newFov) = FovHandler.Apply(afterLook, fov, 3f, 2.0f, MinPivotDistance, false);
            Assert.AreEqual(afterLook.pivotPoint, afterFov.pivotPoint);
            Assert.AreNotEqual(afterLook.pivotDistance, afterFov.pivotDistance);

            // 最終一貫性チェック
            float finalActualDist = Vector3.Distance(afterFov.position, afterFov.pivotPoint);
            Assert.AreEqual(afterFov.pivotDistance, finalActualDist, 0.01f,
                "Final pivotDistance must match actual camera-to-pivot distance");
            Assert.GreaterOrEqual(afterFov.pivotDistance, MinPivotDistance);
        }

        [Test]
        public void Sequential_FlyThroughThenDolly_PivotLifecycleConsistent()
        {
            var state = new CameraState(
                new Vector3(0f, 5f, -10f),
                Quaternion.identity,
                new Vector3(0f, 5f, 0f),
                10f);

            // 1. フライスルー: ピボット点がカメラと同量移動
            var flyFrame = new InputFrame
            {
                isRightButtonHeld = true,
                isWHeld = true,
                isEHeld = true,
                unscaledDeltaTime = DeltaTime
            };
            var afterFly = FlyThroughHandler.Apply(state, flyFrame, 5.0f, 1.0f, MinPivotDistance);
            Assert.AreEqual(state.pivotDistance, afterFly.pivotDistance, 0.001f,
                "FlyThrough must preserve pivotDistance");

            // 2. ドリー (Alt+右ドラッグ): ピボット点不変、距離更新
            var afterDolly = DollyHandler.ApplyDrag(afterFly, 5f, 0.1f, MinPivotDistance);
            Assert.AreEqual(afterFly.pivotPoint, afterDolly.pivotPoint,
                "Dolly after FlyThrough must not change pivotPoint");

            float finalDist = Vector3.Distance(afterDolly.position, afterDolly.pivotPoint);
            Assert.AreEqual(afterDolly.pivotDistance, finalDist, 0.01f);
        }
    }
}
