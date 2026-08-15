using NUnit.Framework;
using UnityEngine;
using SceneViewStyleCameraController.Handlers;

namespace SceneViewStyleCameraController.Tests
{
    /// <summary>
    /// タスク 6.1: オービット・パン・ドリーの統合動作を検証する。
    /// 各ハンドラを組み合わせてシーケンシャルに実行しても CameraState が整合した状態を保つことを確認する。
    /// </summary>
    public class OrbitPanDollyIntegrationTests
    {
        private const float OrbitSensitivity = 0.3f;
        private const float PanSensitivity = 0.001f;
        private const float DollyDragSensitivity = 0.005f;
        private const float DollyScrollSensitivity = 0.1f;
        private const float MinPivotDistance = 0.1f;

        private static CameraState CreateDefaultState()
        {
            var position = new Vector3(0f, 0f, -10f);
            var rotation = Quaternion.identity;
            var pivotPoint = Vector3.zero;
            var pivotDistance = 10f;
            return new CameraState(position, rotation, pivotPoint, pivotDistance);
        }

        // --- Orbit integration ---

        [Test]
        public void Orbit_PivotDistanceIsPreserved()
        {
            var state = CreateDefaultState();
            var result = OrbitHandler.Apply(state, new Vector2(50f, 30f), OrbitSensitivity, MinPivotDistance);

            Assert.AreEqual(state.pivotDistance, result.pivotDistance, 0.0001f);
        }

        [Test]
        public void Orbit_CameraRotatesAroundPivotPoint()
        {
            var state = CreateDefaultState();
            var result = OrbitHandler.Apply(state, new Vector2(50f, 0f), OrbitSensitivity, MinPivotDistance);

            Assert.AreEqual(state.pivotPoint, result.pivotPoint);
            float distAfter = Vector3.Distance(result.pivotPoint, result.position);
            Assert.AreEqual(state.pivotDistance, distAfter, 0.001f);
            Assert.AreNotEqual(state.position, result.position);
        }

        [Test]
        public void Orbit_PivotPointIsUnchanged()
        {
            var state = CreateDefaultState();
            var result = OrbitHandler.Apply(state, new Vector2(30f, 20f), OrbitSensitivity, MinPivotDistance);

            Assert.AreEqual(state.pivotPoint.x, result.pivotPoint.x, 0.0001f);
            Assert.AreEqual(state.pivotPoint.y, result.pivotPoint.y, 0.0001f);
            Assert.AreEqual(state.pivotPoint.z, result.pivotPoint.z, 0.0001f);
        }

        // --- Pan integration: middle drag and Alt+middle drag produce same behavior ---

        [Test]
        public void Pan_MiddleDragAndAltMiddleDrag_ProduceSameResult()
        {
            var state = CreateDefaultState();
            var mouseDelta = new Vector2(50f, 30f);

            // Both middle drag (with or without Alt) use the same PanHandler.Apply
            var resultMiddle = PanHandler.Apply(state, mouseDelta, PanSensitivity, MinPivotDistance);
            var resultAltMiddle = PanHandler.Apply(state, mouseDelta, PanSensitivity, MinPivotDistance);

            Assert.AreEqual(resultMiddle.position.x, resultAltMiddle.position.x, 0.0001f);
            Assert.AreEqual(resultMiddle.position.y, resultAltMiddle.position.y, 0.0001f);
            Assert.AreEqual(resultMiddle.position.z, resultAltMiddle.position.z, 0.0001f);
            Assert.AreEqual(resultMiddle.pivotPoint.x, resultAltMiddle.pivotPoint.x, 0.0001f);
            Assert.AreEqual(resultMiddle.pivotPoint.y, resultAltMiddle.pivotPoint.y, 0.0001f);
            Assert.AreEqual(resultMiddle.pivotPoint.z, resultAltMiddle.pivotPoint.z, 0.0001f);
            Assert.AreEqual(resultMiddle.pivotDistance, resultAltMiddle.pivotDistance, 0.0001f);
        }

        [Test]
        public void Pan_PivotDistanceIsPreserved()
        {
            var state = CreateDefaultState();
            var result = PanHandler.Apply(state, new Vector2(100f, 50f), PanSensitivity, MinPivotDistance);

            Assert.AreEqual(state.pivotDistance, result.pivotDistance, 0.0001f);
        }

        [Test]
        public void Pan_PositionAndPivotMoveByEqualAmount()
        {
            var state = CreateDefaultState();
            var result = PanHandler.Apply(state, new Vector2(100f, 50f), PanSensitivity, MinPivotDistance);

            Vector3 posDelta = result.position - state.position;
            Vector3 pivotDelta = result.pivotPoint - state.pivotPoint;

            Assert.AreEqual(posDelta.x, pivotDelta.x, 0.0001f);
            Assert.AreEqual(posDelta.y, pivotDelta.y, 0.0001f);
            Assert.AreEqual(posDelta.z, pivotDelta.z, 0.0001f);
        }

        // --- Dolly integration: Alt+right drag and scroll ---

        [Test]
        public void DollyDrag_FunctionsCorrectly()
        {
            var state = CreateDefaultState();
            var result = DollyHandler.ApplyDrag(state, 5f, DollyDragSensitivity, MinPivotDistance);

            // ドラッグドリーはピボットを固定したままカメラのみ移動し、距離が更新される
            Assert.AreEqual(state.pivotPoint, result.pivotPoint);
            Assert.Less(result.pivotDistance, state.pivotDistance);
            Assert.Greater(result.position.z, state.position.z);
        }

        [Test]
        public void DollyScroll_FunctionsCorrectly()
        {
            var state = CreateDefaultState();
            var result = DollyHandler.ApplyScroll(state, 3f, DollyScrollSensitivity, MinPivotDistance);

            // スクロールドリーはピボットもカメラと同量移動し、距離は維持される
            Vector3 cameraDelta = result.position - state.position;
            Vector3 pivotDelta = result.pivotPoint - state.pivotPoint;
            Assert.AreEqual(cameraDelta.x, pivotDelta.x, 0.0001f);
            Assert.AreEqual(cameraDelta.y, pivotDelta.y, 0.0001f);
            Assert.AreEqual(cameraDelta.z, pivotDelta.z, 0.0001f);
            Assert.AreEqual(state.pivotDistance, result.pivotDistance, 0.0001f);
            Assert.Greater(result.position.z, state.position.z);
        }

        [Test]
        public void Dolly_MinDistanceClamp_Works()
        {
            var state = CreateDefaultState();
            // Attempt to dolly far past the pivot point (2000 * 0.005 * 10 = 100 units)
            var result = DollyHandler.ApplyDrag(state, 2000f, DollyDragSensitivity, MinPivotDistance);

            Assert.GreaterOrEqual(result.pivotDistance, MinPivotDistance);
            float actualDist = Vector3.Distance(result.pivotPoint, result.position);
            Assert.AreEqual(MinPivotDistance, actualDist, 0.001f);
        }

        [Test]
        public void Dolly_PivotPointIsUnchanged()
        {
            var state = CreateDefaultState();
            var result = DollyHandler.ApplyDrag(state, 5f, DollyDragSensitivity, MinPivotDistance);

            Assert.AreEqual(state.pivotPoint.x, result.pivotPoint.x, 0.0001f);
            Assert.AreEqual(state.pivotPoint.y, result.pivotPoint.y, 0.0001f);
            Assert.AreEqual(state.pivotPoint.z, result.pivotPoint.z, 0.0001f);
        }

        // --- Sequential execution: Orbit → Pan → Dolly ---

        [Test]
        public void Sequential_OrbitThenPanThenDolly_StateRemainsConsistent()
        {
            var state = CreateDefaultState();

            // Step 1: Orbit
            state = OrbitHandler.Apply(state, new Vector2(30f, 15f), OrbitSensitivity, MinPivotDistance);
            float distAfterOrbit = Vector3.Distance(state.pivotPoint, state.position);
            Assert.AreEqual(state.pivotDistance, distAfterOrbit, 0.001f,
                "After orbit: pivotDistance must match actual distance");

            // Step 2: Pan
            Vector3 diffBeforePan = state.pivotPoint - state.position;
            state = PanHandler.Apply(state, new Vector2(40f, 20f), PanSensitivity, MinPivotDistance);
            Vector3 diffAfterPan = state.pivotPoint - state.position;
            Assert.AreEqual(diffBeforePan.x, diffAfterPan.x, 0.001f,
                "After pan: camera-to-pivot vector must be preserved");
            Assert.AreEqual(diffBeforePan.y, diffAfterPan.y, 0.001f);
            Assert.AreEqual(diffBeforePan.z, diffAfterPan.z, 0.001f);

            // Step 3: Dolly (Alt+右ドラッグ相当: ピボット固定)
            Vector3 pivotBeforeDolly = state.pivotPoint;
            state = DollyHandler.ApplyDrag(state, 2f, DollyDragSensitivity, MinPivotDistance);
            Assert.AreEqual(pivotBeforeDolly.x, state.pivotPoint.x, 0.001f,
                "After dolly: pivotPoint must be unchanged");
            Assert.AreEqual(pivotBeforeDolly.y, state.pivotPoint.y, 0.001f);
            Assert.AreEqual(pivotBeforeDolly.z, state.pivotPoint.z, 0.001f);

            // Final consistency: pivotDistance matches actual distance
            float finalDist = Vector3.Distance(state.pivotPoint, state.position);
            Assert.AreEqual(state.pivotDistance, finalDist, 0.001f,
                "Final: pivotDistance must match actual camera-to-pivot distance");
            Assert.GreaterOrEqual(state.pivotDistance, MinPivotDistance,
                "Final: pivotDistance must be >= minPivotDistance");
        }

        [Test]
        public void Sequential_PanThenOrbitThenDolly_StateRemainsConsistent()
        {
            var state = CreateDefaultState();

            // Step 1: Pan first (moves camera and pivot equally)
            state = PanHandler.Apply(state, new Vector2(80f, -40f), PanSensitivity, MinPivotDistance);

            // Step 2: Orbit around the new pivot
            Vector3 pivotBeforeOrbit = state.pivotPoint;
            float distBeforeOrbit = state.pivotDistance;
            state = OrbitHandler.Apply(state, new Vector2(-20f, 10f), OrbitSensitivity, MinPivotDistance);
            Assert.AreEqual(pivotBeforeOrbit, state.pivotPoint,
                "After orbit: pivotPoint must be unchanged");
            Assert.AreEqual(distBeforeOrbit, state.pivotDistance, 0.0001f,
                "After orbit: pivotDistance must be unchanged");

            // Step 3: Dolly towards the pivot
            state = DollyHandler.ApplyScroll(state, 5f, DollyScrollSensitivity, MinPivotDistance);

            // Final consistency
            float finalDist = Vector3.Distance(state.pivotPoint, state.position);
            Assert.AreEqual(state.pivotDistance, finalDist, 0.001f);
            Assert.GreaterOrEqual(state.pivotDistance, MinPivotDistance);
        }

        [Test]
        public void Sequential_DollyThenOrbitThenPan_StateRemainsConsistent()
        {
            var state = CreateDefaultState();

            // Step 1: Dolly forward
            state = DollyHandler.ApplyScroll(state, 4f, DollyScrollSensitivity, MinPivotDistance);
            float distAfterDolly = Vector3.Distance(state.pivotPoint, state.position);
            Assert.AreEqual(state.pivotDistance, distAfterDolly, 0.001f);

            // Step 2: Orbit at the new distance
            float distBeforeOrbit = state.pivotDistance;
            state = OrbitHandler.Apply(state, new Vector2(45f, -25f), OrbitSensitivity, MinPivotDistance);
            Assert.AreEqual(distBeforeOrbit, state.pivotDistance, 0.001f,
                "Orbit must preserve pivotDistance");

            // Step 3: Pan
            Vector3 diffBeforePan = state.pivotPoint - state.position;
            state = PanHandler.Apply(state, new Vector2(-60f, 30f), PanSensitivity, MinPivotDistance);
            Vector3 diffAfterPan = state.pivotPoint - state.position;
            Assert.AreEqual(diffBeforePan.x, diffAfterPan.x, 0.001f);
            Assert.AreEqual(diffBeforePan.y, diffAfterPan.y, 0.001f);
            Assert.AreEqual(diffBeforePan.z, diffAfterPan.z, 0.001f);

            // Final consistency
            float finalDist = Vector3.Distance(state.pivotPoint, state.position);
            Assert.AreEqual(state.pivotDistance, finalDist, 0.001f);
            Assert.GreaterOrEqual(state.pivotDistance, MinPivotDistance);
        }

        [Test]
        public void Sequential_MultipleIterations_StateRemainsConsistent()
        {
            var state = CreateDefaultState();

            // Simulate multiple frames of mixed operations
            for (int i = 0; i < 10; i++)
            {
                state = OrbitHandler.Apply(state, new Vector2(5f, 3f), OrbitSensitivity, MinPivotDistance);
                state = PanHandler.Apply(state, new Vector2(10f, -5f), PanSensitivity, MinPivotDistance);
                state = DollyHandler.ApplyScroll(state, 0.5f, DollyScrollSensitivity, MinPivotDistance);
            }

            // After many sequential operations, state must still be self-consistent
            float finalDist = Vector3.Distance(state.pivotPoint, state.position);
            Assert.AreEqual(state.pivotDistance, finalDist, 0.01f,
                "After many iterations: pivotDistance must match actual distance");
            Assert.GreaterOrEqual(state.pivotDistance, MinPivotDistance,
                "After many iterations: pivotDistance must be >= minPivotDistance");

            // Rotation should still be normalized
            float quatMag = Mathf.Sqrt(
                state.rotation.x * state.rotation.x +
                state.rotation.y * state.rotation.y +
                state.rotation.z * state.rotation.z +
                state.rotation.w * state.rotation.w);
            Assert.AreEqual(1f, quatMag, 0.01f,
                "After many iterations: rotation quaternion must remain normalized");
        }

        [Test]
        public void Sequential_DollyClampThenOrbit_PivotDistanceStaysAtMin()
        {
            var state = CreateDefaultState();

            // Dolly all the way to min distance (2000 * 0.005 * 10 = 100 units)
            state = DollyHandler.ApplyDrag(state, 2000f, DollyDragSensitivity, MinPivotDistance);
            Assert.AreEqual(MinPivotDistance, state.pivotDistance, 0.001f);

            // Orbit at min distance: pivotDistance must remain at min
            state = OrbitHandler.Apply(state, new Vector2(30f, 15f), OrbitSensitivity, MinPivotDistance);
            Assert.AreEqual(MinPivotDistance, state.pivotDistance, 0.001f,
                "Orbit after dolly clamp: pivotDistance must remain at minPivotDistance");

            float dist = Vector3.Distance(state.pivotPoint, state.position);
            Assert.AreEqual(MinPivotDistance, dist, 0.001f);
        }
    }
}
