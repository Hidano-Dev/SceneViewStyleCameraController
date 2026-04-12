using NUnit.Framework;
using UnityEngine;
using SceneViewStyleCameraController.Handlers;

namespace SceneViewStyleCameraController.Tests
{
    public class FovHandlerTests
    {
        private const float DefaultFov = 60f;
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
            var (result, resultFov) = FovHandler.Apply(state, DefaultFov, 10f, 0f, DefaultMinPivotDistance, false);

            Assert.AreEqual(state.position, result.position);
            Assert.AreEqual(state.rotation, result.rotation);
            Assert.AreEqual(state.pivotPoint, result.pivotPoint);
            Assert.AreEqual(state.pivotDistance, result.pivotDistance);
            Assert.AreEqual(DefaultFov, resultFov);
        }

        [Test]
        public void Apply_NegativeSensitivity_ReturnsOriginalState()
        {
            var state = CreateDefaultState();
            var (result, resultFov) = FovHandler.Apply(state, DefaultFov, 10f, -1f, DefaultMinPivotDistance, false);

            Assert.AreEqual(state.position, result.position);
            Assert.AreEqual(state.pivotPoint, result.pivotPoint);
            Assert.AreEqual(state.pivotDistance, result.pivotDistance);
            Assert.AreEqual(DefaultFov, resultFov);
        }

        [Test]
        public void Apply_Orthographic_ReturnsOriginalState()
        {
            var state = CreateDefaultState();
            var (result, resultFov) = FovHandler.Apply(state, DefaultFov, 10f, DefaultSensitivity, DefaultMinPivotDistance, true);

            Assert.AreEqual(state.position, result.position);
            Assert.AreEqual(state.rotation, result.rotation);
            Assert.AreEqual(state.pivotPoint, result.pivotPoint);
            Assert.AreEqual(state.pivotDistance, result.pivotDistance);
            Assert.AreEqual(DefaultFov, resultFov);
        }

        [Test]
        public void Apply_PivotPointUnchanged()
        {
            var state = CreateDefaultState();
            var (result, _) = FovHandler.Apply(state, DefaultFov, 5f, DefaultSensitivity, DefaultMinPivotDistance, false);

            Assert.AreEqual(state.pivotPoint, result.pivotPoint);
        }

        [Test]
        public void Apply_RotationUnchanged()
        {
            var state = CreateDefaultState();
            var (result, _) = FovHandler.Apply(state, DefaultFov, 5f, DefaultSensitivity, DefaultMinPivotDistance, false);

            Assert.AreEqual(state.rotation, result.rotation);
        }

        [Test]
        public void Apply_DollyZoomFormula_Satisfied()
        {
            var state = CreateDefaultState();
            float scrollDelta = 10f;
            var (result, newFov) = FovHandler.Apply(state, DefaultFov, scrollDelta, DefaultSensitivity, DefaultMinPivotDistance, false);

            // d_old × tan(FoV_old/2) should equal d_new × tan(FoV_new/2)
            float lhs = state.pivotDistance * Mathf.Tan(DefaultFov * 0.5f * Mathf.Deg2Rad);
            float rhs = result.pivotDistance * Mathf.Tan(newFov * 0.5f * Mathf.Deg2Rad);

            Assert.AreEqual(lhs, rhs, 0.001f);
        }

        [Test]
        public void Apply_PositiveScroll_IncreasesFov()
        {
            var state = CreateDefaultState();
            var (_, newFov) = FovHandler.Apply(state, DefaultFov, 10f, DefaultSensitivity, DefaultMinPivotDistance, false);

            Assert.Greater(newFov, DefaultFov);
        }

        [Test]
        public void Apply_NegativeScroll_DecreasesFov()
        {
            var state = CreateDefaultState();
            var (_, newFov) = FovHandler.Apply(state, DefaultFov, -10f, DefaultSensitivity, DefaultMinPivotDistance, false);

            Assert.Less(newFov, DefaultFov);
        }

        [Test]
        public void Apply_FovClampedToMax179()
        {
            var state = CreateDefaultState();
            // 大きなスクロールで FoV が 179 を超えようとする
            var (_, newFov) = FovHandler.Apply(state, 170f, 100f, DefaultSensitivity, DefaultMinPivotDistance, false);

            Assert.LessOrEqual(newFov, 179f);
        }

        [Test]
        public void Apply_FovClampedToMin1()
        {
            var state = CreateDefaultState();
            // 大きな負のスクロールで FoV が 1 を下回ろうとする
            var (_, newFov) = FovHandler.Apply(state, 10f, -100f, DefaultSensitivity, DefaultMinPivotDistance, false);

            Assert.GreaterOrEqual(newFov, 1f);
        }

        [Test]
        public void Apply_MinPivotDistanceClamp()
        {
            // FoV を大幅に増加させると pivotDistance が縮む → minPivotDistance でクランプ
            var state = CreateDefaultState();
            float largeFovIncrease = 100f;
            var (result, _) = FovHandler.Apply(state, DefaultFov, largeFovIncrease, DefaultSensitivity, DefaultMinPivotDistance, false);

            Assert.GreaterOrEqual(result.pivotDistance, DefaultMinPivotDistance);
        }

        [Test]
        public void Apply_ZeroScrollDelta_NoChange()
        {
            var state = CreateDefaultState();
            var (result, resultFov) = FovHandler.Apply(state, DefaultFov, 0f, DefaultSensitivity, DefaultMinPivotDistance, false);

            Assert.AreEqual(state.position.x, result.position.x, 0.0001f);
            Assert.AreEqual(state.position.y, result.position.y, 0.0001f);
            Assert.AreEqual(state.position.z, result.position.z, 0.0001f);
            Assert.AreEqual(state.pivotDistance, result.pivotDistance, 0.0001f);
            Assert.AreEqual(DefaultFov, resultFov, 0.0001f);
        }

        [Test]
        public void Apply_CameraPositionUpdatedWithPivotDistance()
        {
            var state = CreateDefaultState();
            var (result, _) = FovHandler.Apply(state, DefaultFov, 10f, DefaultSensitivity, DefaultMinPivotDistance, false);

            // カメラはピボット点から pivotDistance の距離にある
            float actualDistance = Vector3.Distance(result.pivotPoint, result.position);
            Assert.AreEqual(result.pivotDistance, actualDistance, 0.001f);
        }

        [Test]
        public void Apply_SensitivityScalesFovChange()
        {
            var state = CreateDefaultState();

            var (_, fovLow) = FovHandler.Apply(state, DefaultFov, 10f, 0.5f, DefaultMinPivotDistance, false);
            var (_, fovHigh) = FovHandler.Apply(state, DefaultFov, 10f, 2.0f, DefaultMinPivotDistance, false);

            float changeLow = Mathf.Abs(fovLow - DefaultFov);
            float changeHigh = Mathf.Abs(fovHigh - DefaultFov);

            Assert.Greater(changeHigh, changeLow);
        }

        [Test]
        public void Apply_RotatedCamera_PositionAlongViewDirection()
        {
            // 90度 Y 軸回転：前方は +X 方向
            var rotation = Quaternion.Euler(0f, 90f, 0f);
            var pivotPoint = Vector3.zero;
            var pivotDistance = 10f;
            var position = pivotPoint - rotation * Vector3.forward * pivotDistance;
            var state = new CameraState(position, rotation, pivotPoint, pivotDistance);

            var (result, _) = FovHandler.Apply(state, DefaultFov, 10f, DefaultSensitivity, DefaultMinPivotDistance, false);

            // ピボット点は不変
            Assert.AreEqual(pivotPoint, result.pivotPoint);
            // カメラはピボット点から -X 方向（前方の逆）に配置される
            float actualDistance = Vector3.Distance(result.pivotPoint, result.position);
            Assert.AreEqual(result.pivotDistance, actualDistance, 0.001f);
        }
    }
}
