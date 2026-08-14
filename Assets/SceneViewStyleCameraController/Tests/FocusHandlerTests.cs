using NUnit.Framework;
using UnityEngine;
using SceneViewStyleCameraController.Handlers;

namespace SceneViewStyleCameraController.Tests
{
    public class FocusHandlerTests
    {
        private const float DefaultFov = 60f;
        private const float DefaultAspect = 1f;
        private const float DefaultMinPivotDistance = 0.1f;

        private static CameraState CreateDefaultState()
        {
            var position = new Vector3(0f, 0f, -10f);
            var rotation = Quaternion.identity;
            var pivotPoint = Vector3.zero;
            var pivotDistance = 10f;
            return new CameraState(position, rotation, pivotPoint, pivotDistance);
        }

        private static CameraState ApplyDefault(
            CameraState state, Vector3 center, float radius,
            float fov = DefaultFov, float aspect = DefaultAspect, bool orthographic = false)
        {
            return FocusHandler.Apply(
                state, center, radius, fov, aspect, orthographic, DefaultMinPivotDistance);
        }

        // =================================================================
        // 基本挙動: ピボット移動・回転維持・前方軸配置
        // =================================================================

        [Test]
        public void Apply_PivotPointBecomesBoundsCenter()
        {
            var state = CreateDefaultState();
            var center = new Vector3(5f, 2f, 8f);

            var result = ApplyDefault(state, center, 1f);

            Assert.AreEqual(0f, Vector3.Distance(center, result.pivotPoint), 0.001f,
                "Pivot point must move to the bounds center");
        }

        [Test]
        public void Apply_RotationUnchanged()
        {
            var rotation = Quaternion.Euler(20f, 45f, 0f);
            var state = new CameraState(
                new Vector3(1f, 2f, 3f), rotation, new Vector3(4f, 5f, 6f), 5f);

            var result = ApplyDefault(state, new Vector3(10f, 0f, 0f), 2f);

            Assert.Greater(Quaternion.Dot(state.rotation, result.rotation), 0.9999f,
                "Focus must not change the camera rotation");
        }

        [Test]
        public void Apply_PositionOnBackwardAxis_AtPivotDistance()
        {
            var rotation = Quaternion.Euler(30f, -60f, 0f);
            var state = new CameraState(
                Vector3.zero, rotation, rotation * Vector3.forward * 10f, 10f);
            var center = new Vector3(3f, 1f, -4f);

            var result = ApplyDefault(state, center, 1.5f);

            Vector3 forward = result.rotation * Vector3.forward;
            Vector3 expectedPosition = center - forward * result.pivotDistance;

            Assert.AreEqual(0f, Vector3.Distance(expectedPosition, result.position), 0.001f,
                "Camera must be placed on the backward view axis from the bounds center");
            Assert.AreEqual(result.pivotDistance,
                Vector3.Distance(result.position, result.pivotPoint), 0.001f,
                "pivotDistance must match the actual camera-to-pivot distance");
        }

        // =================================================================
        // 透視投影の距離計算: distance = radius / sin(min(vFoV, hFoV) / 2)
        // =================================================================

        [Test]
        public void Apply_Fov60_Aspect1_DistanceIsTwiceRadius()
        {
            // sin(30°) = 0.5 なので distance = radius / 0.5 = 2 × radius
            var state = CreateDefaultState();

            var result = ApplyDefault(state, Vector3.zero, 1f, fov: 60f, aspect: 1f);

            Assert.AreEqual(2f, result.pivotDistance, 0.001f);
        }

        [Test]
        public void Apply_WideAspect_VerticalFovIsLimiting()
        {
            // aspect > 1 では水平 FoV が垂直より広いため、距離は垂直 FoV で決まる
            var state = CreateDefaultState();

            var square = ApplyDefault(state, Vector3.zero, 1f, aspect: 1f);
            var wide = ApplyDefault(state, Vector3.zero, 1f, aspect: 2f);

            Assert.AreEqual(square.pivotDistance, wide.pivotDistance, 0.001f);
        }

        [Test]
        public void Apply_TallAspect_HorizontalFovIsLimiting()
        {
            // aspect < 1 では水平 FoV が狭くなるため、より遠くまで後退する
            var state = CreateDefaultState();

            var square = ApplyDefault(state, Vector3.zero, 1f, aspect: 1f);
            var tall = ApplyDefault(state, Vector3.zero, 1f, aspect: 0.5f);

            Assert.Greater(tall.pivotDistance, square.pivotDistance);
        }

        [Test]
        public void Apply_LargerFov_ShorterDistance()
        {
            var state = CreateDefaultState();

            var narrow = ApplyDefault(state, Vector3.zero, 1f, fov: 30f);
            var wide = ApplyDefault(state, Vector3.zero, 1f, fov: 90f);

            Assert.Greater(narrow.pivotDistance, wide.pivotDistance);
        }

        [Test]
        public void Apply_DistanceScalesWithRadius()
        {
            var state = CreateDefaultState();

            var small = ApplyDefault(state, Vector3.zero, 1f);
            var large = ApplyDefault(state, Vector3.zero, 3f);

            Assert.AreEqual(small.pivotDistance * 3f, large.pivotDistance, 0.001f);
        }

        // =================================================================
        // クランプ・退避挙動
        // =================================================================

        [Test]
        public void Apply_TinyRadius_ClampsToMinPivotDistance()
        {
            var state = CreateDefaultState();

            var result = ApplyDefault(state, Vector3.zero, 1e-6f);

            Assert.AreEqual(DefaultMinPivotDistance, result.pivotDistance, 0.0001f);
        }

        [Test]
        public void Apply_ZeroRadius_ProducesFiniteState()
        {
            var state = CreateDefaultState();

            var result = ApplyDefault(state, new Vector3(1f, 2f, 3f), 0f);

            Assert.IsFalse(float.IsNaN(result.position.x) || float.IsInfinity(result.position.x));
            Assert.GreaterOrEqual(result.pivotDistance, DefaultMinPivotDistance);
        }

        // =================================================================
        // 直交投影
        // =================================================================

        [Test]
        public void Apply_Orthographic_DistanceIsTwiceRadius()
        {
            var state = CreateDefaultState();

            var result = ApplyDefault(state, Vector3.zero, 3f, orthographic: true);

            Assert.AreEqual(6f, result.pivotDistance, 0.001f);
        }

        [Test]
        public void Apply_Orthographic_TinyRadius_ClampsToMinPivotDistance()
        {
            var state = CreateDefaultState();

            var result = ApplyDefault(state, Vector3.zero, 1e-6f, orthographic: true);

            Assert.AreEqual(DefaultMinPivotDistance, result.pivotDistance, 0.0001f);
        }

        [Test]
        public void ComputeOrthographicSize_WideAspect_ReturnsRadius()
        {
            // 横長画面では縦（orthographicSize そのもの）が律速
            Assert.AreEqual(2f, FocusHandler.ComputeOrthographicSize(2f, 2f), 0.001f);
        }

        [Test]
        public void ComputeOrthographicSize_TallAspect_ReturnsRadiusOverAspect()
        {
            // 縦長画面では横幅（size × aspect）が律速なので size = radius / aspect
            Assert.AreEqual(4f, FocusHandler.ComputeOrthographicSize(2f, 0.5f), 0.001f);
        }
    }
}
