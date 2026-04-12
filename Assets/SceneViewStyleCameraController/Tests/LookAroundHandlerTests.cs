using NUnit.Framework;
using UnityEngine;
using SceneViewStyleCameraController.Handlers;

namespace SceneViewStyleCameraController.Tests
{
    public class LookAroundHandlerTests
    {
        private const float DefaultSensitivity = 0.3f;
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
            var result = LookAroundHandler.Apply(state, new Vector2(100f, 50f), 0f, DefaultMinPivotDistance);

            Assert.AreEqual(state.position, result.position);
            Assert.AreEqual(state.rotation, result.rotation);
            Assert.AreEqual(state.pivotPoint, result.pivotPoint);
            Assert.AreEqual(state.pivotDistance, result.pivotDistance);
        }

        [Test]
        public void Apply_NegativeSensitivity_ReturnsOriginalState()
        {
            var state = CreateDefaultState();
            var result = LookAroundHandler.Apply(state, new Vector2(100f, 50f), -1f, DefaultMinPivotDistance);

            Assert.AreEqual(state.position, result.position);
            Assert.AreEqual(state.rotation, result.rotation);
            Assert.AreEqual(state.pivotPoint, result.pivotPoint);
            Assert.AreEqual(state.pivotDistance, result.pivotDistance);
        }

        [Test]
        public void Apply_PositionUnchanged()
        {
            var state = CreateDefaultState();
            var result = LookAroundHandler.Apply(state, new Vector2(30f, 20f), DefaultSensitivity, DefaultMinPivotDistance);

            Assert.AreEqual(state.position, result.position);
        }

        [Test]
        public void Apply_PivotDistanceUnchanged()
        {
            var state = CreateDefaultState();
            var result = LookAroundHandler.Apply(state, new Vector2(30f, 20f), DefaultSensitivity, DefaultMinPivotDistance);

            Assert.AreEqual(state.pivotDistance, result.pivotDistance, 0.0001f);
        }

        [Test]
        public void Apply_PivotPointRelocatedToNewForward()
        {
            var state = CreateDefaultState();
            var result = LookAroundHandler.Apply(state, new Vector2(30f, 0f), DefaultSensitivity, DefaultMinPivotDistance);

            // ピボット点はカメラ位置 + 新しい前方向 × pivotDistance に配置される
            Vector3 newForward = result.rotation * Vector3.forward;
            Vector3 expectedPivotPoint = result.position + newForward * result.pivotDistance;

            Assert.AreEqual(expectedPivotPoint.x, result.pivotPoint.x, 0.001f);
            Assert.AreEqual(expectedPivotPoint.y, result.pivotPoint.y, 0.001f);
            Assert.AreEqual(expectedPivotPoint.z, result.pivotPoint.z, 0.001f);
        }

        [Test]
        public void Apply_PivotPointDistanceFromPositionEqualsPivotDistance()
        {
            var state = CreateDefaultState();
            var result = LookAroundHandler.Apply(state, new Vector2(20f, 15f), DefaultSensitivity, DefaultMinPivotDistance);

            float distance = Vector3.Distance(result.position, result.pivotPoint);
            Assert.AreEqual(result.pivotDistance, distance, 0.001f);
        }

        [Test]
        public void Apply_PitchClamp_UpperBound()
        {
            // カメラを下向き（ピッチ +80 度）にセットアップ
            var rotation = Quaternion.Euler(80f, 0f, 0f);
            var pivotPoint = Vector3.zero;
            var pivotDistance = 10f;
            var position = new Vector3(0f, 0f, -10f);
            var state = new CameraState(position, rotation, pivotPoint, pivotDistance);

            // さらに大きくピッチを加える（y が負 = ピッチ増加）
            var result = LookAroundHandler.Apply(state, new Vector2(0f, -100f), 1f, DefaultMinPivotDistance);

            // ピッチが 89 度付近を超えないこと（Quaternion.Euler の往復で微小誤差が生じるため許容値を設ける）
            float pitch = result.rotation.eulerAngles.x;
            if (pitch > 180f) pitch -= 360f;
            Assert.AreEqual(89f, pitch, 0.01f);
        }

        [Test]
        public void Apply_PitchClamp_LowerBound()
        {
            // カメラを上向き（ピッチ -80 度）にセットアップ
            var rotation = Quaternion.Euler(-80f, 0f, 0f);
            var pivotPoint = Vector3.zero;
            var pivotDistance = 10f;
            var position = new Vector3(0f, 0f, -10f);
            var state = new CameraState(position, rotation, pivotPoint, pivotDistance);

            // さらに大きくピッチを引く（y が正 = ピッチ減少）
            var result = LookAroundHandler.Apply(state, new Vector2(0f, 100f), 1f, DefaultMinPivotDistance);

            // ピッチが -89 度付近を下回らないこと（Quaternion.Euler の往復で微小誤差が生じるため許容値を設ける）
            float pitch = result.rotation.eulerAngles.x;
            if (pitch > 180f) pitch -= 360f;
            Assert.AreEqual(-89f, pitch, 0.01f);
        }

        [Test]
        public void Apply_ZeroDelta_NoChange()
        {
            var state = CreateDefaultState();
            var result = LookAroundHandler.Apply(state, Vector2.zero, DefaultSensitivity, DefaultMinPivotDistance);

            Assert.AreEqual(state.position, result.position);
            Assert.AreEqual(state.pivotDistance, result.pivotDistance, 0.0001f);
            Assert.AreEqual(state.pivotPoint.x, result.pivotPoint.x, 0.001f);
            Assert.AreEqual(state.pivotPoint.y, result.pivotPoint.y, 0.001f);
            Assert.AreEqual(state.pivotPoint.z, result.pivotPoint.z, 0.001f);
        }

        [Test]
        public void Apply_SensitivityScalesRotation()
        {
            var state = CreateDefaultState();
            var delta = new Vector2(10f, 0f);

            var resultLow = LookAroundHandler.Apply(state, delta, 0.1f, DefaultMinPivotDistance);
            var resultHigh = LookAroundHandler.Apply(state, delta, 1.0f, DefaultMinPivotDistance);

            // 高感度のほうが大きく回転する
            float yawLow = resultLow.rotation.eulerAngles.y;
            float yawHigh = resultHigh.rotation.eulerAngles.y;

            Assert.Greater(Mathf.Abs(yawHigh), Mathf.Abs(yawLow));
        }

        [Test]
        public void Apply_PitchExactlyAt89_StaysAt89()
        {
            var rotation = Quaternion.Euler(89f, 0f, 0f);
            var position = new Vector3(0f, 0f, -10f);
            var pivotPoint = position + rotation * Vector3.forward * 10f;
            var state = new CameraState(position, rotation, pivotPoint, 10f);

            var result = LookAroundHandler.Apply(state, new Vector2(0f, -10f), 1f, DefaultMinPivotDistance);

            float pitch = result.rotation.eulerAngles.x;
            if (pitch > 180f) pitch -= 360f;
            Assert.AreEqual(89f, pitch, 0.01f);
        }

        [Test]
        public void Apply_PitchExactlyAtMinus89_StaysAtMinus89()
        {
            var rotation = Quaternion.Euler(-89f, 0f, 0f);
            var position = new Vector3(0f, 0f, -10f);
            var pivotPoint = position + rotation * Vector3.forward * 10f;
            var state = new CameraState(position, rotation, pivotPoint, 10f);

            var result = LookAroundHandler.Apply(state, new Vector2(0f, 10f), 1f, DefaultMinPivotDistance);

            float pitch = result.rotation.eulerAngles.x;
            if (pitch > 180f) pitch -= 360f;
            Assert.AreEqual(-89f, pitch, 0.01f);
        }

        [Test]
        public void Apply_VeryLargeDelta_PitchStillClamped()
        {
            var state = CreateDefaultState();
            var result = LookAroundHandler.Apply(state, new Vector2(10000f, -10000f), 1f, DefaultMinPivotDistance);

            float pitch = result.rotation.eulerAngles.x;
            if (pitch > 180f) pitch -= 360f;
            // Quaternion.Euler 往復の微小誤差を許容
            Assert.AreEqual(89f, pitch, 0.01f);
            Assert.AreEqual(state.position, result.position);
        }

        [Test]
        public void Apply_CombinedYawAndPitch_PositionFixed_PivotRelocated()
        {
            var state = CreateDefaultState();
            var result = LookAroundHandler.Apply(state, new Vector2(45f, -30f), DefaultSensitivity, DefaultMinPivotDistance);

            // 位置は固定
            Assert.AreEqual(state.position, result.position);
            // ピボット点は新前方向に再配置
            Vector3 newForward = result.rotation * Vector3.forward;
            Vector3 expectedPivot = result.position + newForward * result.pivotDistance;
            Assert.AreEqual(expectedPivot.x, result.pivotPoint.x, 0.001f);
            Assert.AreEqual(expectedPivot.y, result.pivotPoint.y, 0.001f);
            Assert.AreEqual(expectedPivot.z, result.pivotPoint.z, 0.001f);
        }

        [Test]
        public void Apply_RotatedInitialState_PositionFixed()
        {
            var rotation = Quaternion.Euler(30f, 45f, 0f);
            var position = new Vector3(5f, 3f, -8f);
            var pivotPoint = position + rotation * Vector3.forward * 10f;
            var state = new CameraState(position, rotation, pivotPoint, 10f);

            var result = LookAroundHandler.Apply(state, new Vector2(10f, 5f), DefaultSensitivity, DefaultMinPivotDistance);

            Assert.AreEqual(state.position, result.position);
            Assert.AreEqual(state.pivotDistance, result.pivotDistance, 0.0001f);
        }

        [Test]
        public void Apply_EpsilonSensitivity_StillApplies()
        {
            var state = CreateDefaultState();
            var result = LookAroundHandler.Apply(state, new Vector2(1000f, 0f), 0.001f, DefaultMinPivotDistance);

            float yaw = result.rotation.eulerAngles.y;
            Assert.AreNotEqual(0f, yaw);
        }
    }
}
