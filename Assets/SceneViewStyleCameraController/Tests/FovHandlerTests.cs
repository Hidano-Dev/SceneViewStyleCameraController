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

        [Test]
        public void Apply_FovAtMin1_FurtherDecreaseStaysClamped()
        {
            var state = CreateDefaultState();
            var (_, newFov) = FovHandler.Apply(state, 1f, -10f, DefaultSensitivity, DefaultMinPivotDistance, false);

            Assert.GreaterOrEqual(newFov, 1f);
        }

        [Test]
        public void Apply_FovAtMax179_FurtherIncreaseStaysClamped()
        {
            var state = CreateDefaultState();
            var (_, newFov) = FovHandler.Apply(state, 179f, 10f, DefaultSensitivity, DefaultMinPivotDistance, false);

            Assert.LessOrEqual(newFov, 179f);
        }

        [Test]
        public void Apply_DollyZoomFormula_AtLowFov()
        {
            var state = CreateDefaultState();
            // 低い FoV から操作しても Dolly-Zoom 式が成り立つ
            float lowFov = 5f;
            var (result, newFov) = FovHandler.Apply(state, lowFov, 2f, DefaultSensitivity, DefaultMinPivotDistance, false);

            float lhs = state.pivotDistance * Mathf.Tan(lowFov * 0.5f * Mathf.Deg2Rad);
            float rhs = result.pivotDistance * Mathf.Tan(newFov * 0.5f * Mathf.Deg2Rad);

            Assert.AreEqual(lhs, rhs, 0.01f);
        }

        [Test]
        public void Apply_DollyZoomFormula_AtHighFov()
        {
            var state = CreateDefaultState();
            float highFov = 150f;
            var (result, newFov) = FovHandler.Apply(state, highFov, -10f, DefaultSensitivity, DefaultMinPivotDistance, false);

            float lhs = state.pivotDistance * Mathf.Tan(highFov * 0.5f * Mathf.Deg2Rad);
            float rhs = result.pivotDistance * Mathf.Tan(newFov * 0.5f * Mathf.Deg2Rad);

            Assert.AreEqual(lhs, rhs, 0.1f);
        }

        [Test]
        public void Apply_MinPivotDistanceClamp_FovStillIncreases()
        {
            // minPivotDistance でクランプされても FoV は要求どおり増加する（逆算で固定されない）
            var state = new CameraState(new Vector3(0f, 0f, -1f), Quaternion.identity, Vector3.zero, 1f);
            float largeFovIncrease = 200f;
            var (result, newFov) = FovHandler.Apply(state, DefaultFov, largeFovIncrease, DefaultSensitivity, DefaultMinPivotDistance, false);

            Assert.AreEqual(DefaultMinPivotDistance, result.pivotDistance, 0.0001f);
            Assert.AreEqual(179f, newFov, 0.0001f);
        }

        [Test]
        public void Apply_AtMinPivotDistance_FovWideningNotBlocked()
        {
            // 距離が既に minPivotDistance に張り付いていても FoV を広げられる（回帰テスト）
            var position = new Vector3(0f, 0f, -DefaultMinPivotDistance);
            var state = new CameraState(position, Quaternion.identity, Vector3.zero, DefaultMinPivotDistance);
            var (result, newFov) = FovHandler.Apply(state, DefaultFov, 10f, DefaultSensitivity, DefaultMinPivotDistance, false);

            Assert.AreEqual(DefaultFov + 10f, newFov, 0.0001f);
            Assert.AreEqual(DefaultMinPivotDistance, result.pivotDistance, 0.0001f);
            // カメラ位置は pivotPoint から pivotDistance の距離を維持
            float actualDist = Vector3.Distance(result.pivotPoint, result.position);
            Assert.AreEqual(result.pivotDistance, actualDist, 0.0001f);
        }

        [Test]
        public void Apply_VerySmallScrollDelta_SmallFovChange()
        {
            var state = CreateDefaultState();
            var (_, newFov) = FovHandler.Apply(state, DefaultFov, 0.01f, DefaultSensitivity, DefaultMinPivotDistance, false);

            float change = Mathf.Abs(newFov - DefaultFov);
            Assert.Greater(change, 0f);
            Assert.Less(change, 1f);
        }

        [Test]
        public void Apply_EpsilonSensitivity_StillApplies()
        {
            var state = CreateDefaultState();
            var (_, newFov) = FovHandler.Apply(state, DefaultFov, 100f, 0.001f, DefaultMinPivotDistance, false);

            Assert.AreNotEqual(DefaultFov, newFov);
        }

        [Test]
        public void Apply_Orthographic_WithLargeScroll_StillIgnored()
        {
            var state = CreateDefaultState();
            var (result, resultFov) = FovHandler.Apply(state, DefaultFov, 10000f, DefaultSensitivity, DefaultMinPivotDistance, true);

            Assert.AreEqual(state.position, result.position);
            Assert.AreEqual(state.pivotDistance, result.pivotDistance);
            Assert.AreEqual(DefaultFov, resultFov);
        }

        [Test]
        public void Apply_PivotDistanceClamp_CameraPositionConsistent()
        {
            // クランプ後もカメラ位置が pivotPoint から pivotDistance の距離にある
            var state = CreateDefaultState();
            var (result, _) = FovHandler.Apply(state, DefaultFov, 200f, DefaultSensitivity, DefaultMinPivotDistance, false);

            float actualDist = Vector3.Distance(result.pivotPoint, result.position);
            Assert.AreEqual(result.pivotDistance, actualDist, 0.001f);
        }
    }
}
