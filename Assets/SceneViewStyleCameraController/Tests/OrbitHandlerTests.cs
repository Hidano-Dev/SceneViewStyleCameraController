using NUnit.Framework;
using UnityEngine;
using SceneViewStyleCameraController.Handlers;

namespace SceneViewStyleCameraController.Tests
{
    public class OrbitHandlerTests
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
            var result = OrbitHandler.Apply(state, new Vector2(100f, 50f), 0f, DefaultMinPivotDistance);

            Assert.AreEqual(state.position, result.position);
            Assert.AreEqual(state.rotation, result.rotation);
            Assert.AreEqual(state.pivotPoint, result.pivotPoint);
            Assert.AreEqual(state.pivotDistance, result.pivotDistance);
        }

        [Test]
        public void Apply_NegativeSensitivity_ReturnsOriginalState()
        {
            var state = CreateDefaultState();
            var result = OrbitHandler.Apply(state, new Vector2(100f, 50f), -1f, DefaultMinPivotDistance);

            Assert.AreEqual(state.position, result.position);
            Assert.AreEqual(state.rotation, result.rotation);
            Assert.AreEqual(state.pivotPoint, result.pivotPoint);
            Assert.AreEqual(state.pivotDistance, result.pivotDistance);
        }

        [Test]
        public void Apply_PivotPointUnchanged()
        {
            var state = CreateDefaultState();
            var result = OrbitHandler.Apply(state, new Vector2(30f, 20f), DefaultSensitivity, DefaultMinPivotDistance);

            Assert.AreEqual(state.pivotPoint, result.pivotPoint);
        }

        [Test]
        public void Apply_PivotDistanceUnchanged()
        {
            var state = CreateDefaultState();
            var result = OrbitHandler.Apply(state, new Vector2(30f, 20f), DefaultSensitivity, DefaultMinPivotDistance);

            Assert.AreEqual(state.pivotDistance, result.pivotDistance, 0.0001f);
        }

        [Test]
        public void Apply_CameraPositionOrbitsAroundPivot()
        {
            var state = CreateDefaultState();
            var result = OrbitHandler.Apply(state, new Vector2(30f, 0f), DefaultSensitivity, DefaultMinPivotDistance);

            // ピボット点からカメラまでの距離が維持されること
            float distanceBefore = Vector3.Distance(state.pivotPoint, state.position);
            float distanceAfter = Vector3.Distance(result.pivotPoint, result.position);
            Assert.AreEqual(distanceBefore, distanceAfter, 0.001f);

            // カメラ位置が変化していること
            Assert.AreNotEqual(state.position, result.position);
        }

        [Test]
        public void Apply_YawRotation_AroundWorldYAxis()
        {
            var state = CreateDefaultState();
            // 水平方向のみの入力
            var result = OrbitHandler.Apply(state, new Vector2(10f, 0f), 1f, DefaultMinPivotDistance);

            // Y 軸周りに回転するため、カメラの Y 座標は変わらない
            Assert.AreEqual(state.position.y, result.position.y, 0.001f);
        }

        [Test]
        public void Apply_PitchClamp_UpperBound()
        {
            // カメラを下向き（ピッチ +80 度）にセットアップ
            var rotation = Quaternion.Euler(80f, 0f, 0f);
            var pivotPoint = Vector3.zero;
            var pivotDistance = 10f;
            var position = pivotPoint - rotation * Vector3.forward * pivotDistance;
            var state = new CameraState(position, rotation, pivotPoint, pivotDistance);

            // さらに大きくピッチを加える（y が負 = ピッチ増加）
            var result = OrbitHandler.Apply(state, new Vector2(0f, -100f), 1f, DefaultMinPivotDistance);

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
            var position = pivotPoint - rotation * Vector3.forward * pivotDistance;
            var state = new CameraState(position, rotation, pivotPoint, pivotDistance);

            // さらに大きくピッチを引く（y が正 = ピッチ減少）
            var result = OrbitHandler.Apply(state, new Vector2(0f, 100f), 1f, DefaultMinPivotDistance);

            // ピッチが -89 度付近を下回らないこと（Quaternion.Euler の往復で微小誤差が生じるため許容値を設ける）
            float pitch = result.rotation.eulerAngles.x;
            if (pitch > 180f) pitch -= 360f;
            Assert.AreEqual(-89f, pitch, 0.01f);
        }

        [Test]
        public void Apply_ZeroDelta_NoChange()
        {
            var state = CreateDefaultState();
            var result = OrbitHandler.Apply(state, Vector2.zero, DefaultSensitivity, DefaultMinPivotDistance);

            Assert.AreEqual(state.pivotPoint, result.pivotPoint);
            Assert.AreEqual(state.pivotDistance, result.pivotDistance, 0.0001f);
            Assert.AreEqual(state.position.x, result.position.x, 0.001f);
            Assert.AreEqual(state.position.y, result.position.y, 0.001f);
            Assert.AreEqual(state.position.z, result.position.z, 0.001f);
        }

        [Test]
        public void Apply_SensitivityScalesRotation()
        {
            var state = CreateDefaultState();
            var delta = new Vector2(10f, 0f);

            var resultLow = OrbitHandler.Apply(state, delta, 0.1f, DefaultMinPivotDistance);
            var resultHigh = OrbitHandler.Apply(state, delta, 1.0f, DefaultMinPivotDistance);

            // 高感度のほうが大きく回転する
            float yawLow = resultLow.rotation.eulerAngles.y;
            float yawHigh = resultHigh.rotation.eulerAngles.y;

            Assert.Greater(Mathf.Abs(yawHigh), Mathf.Abs(yawLow));
        }

        [Test]
        public void Apply_PitchExactlyAt89_StaysAt89()
        {
            // ピッチが正確に 89° のとき、さらにピッチを加えても 89° 付近に留まる
            var rotation = Quaternion.Euler(89f, 0f, 0f);
            var pivotPoint = Vector3.zero;
            var pivotDistance = 10f;
            var position = pivotPoint - rotation * Vector3.forward * pivotDistance;
            var state = new CameraState(position, rotation, pivotPoint, pivotDistance);

            var result = OrbitHandler.Apply(state, new Vector2(0f, -10f), 1f, DefaultMinPivotDistance);

            float pitch = result.rotation.eulerAngles.x;
            if (pitch > 180f) pitch -= 360f;
            Assert.AreEqual(89f, pitch, 0.01f);
        }

        [Test]
        public void Apply_PitchExactlyAtMinus89_StaysAtMinus89()
        {
            var rotation = Quaternion.Euler(-89f, 0f, 0f);
            var pivotPoint = Vector3.zero;
            var pivotDistance = 10f;
            var position = pivotPoint - rotation * Vector3.forward * pivotDistance;
            var state = new CameraState(position, rotation, pivotPoint, pivotDistance);

            var result = OrbitHandler.Apply(state, new Vector2(0f, 10f), 1f, DefaultMinPivotDistance);

            float pitch = result.rotation.eulerAngles.x;
            if (pitch > 180f) pitch -= 360f;
            Assert.AreEqual(-89f, pitch, 0.01f);
        }

        [Test]
        public void Apply_VeryLargeDelta_PitchStillClamped()
        {
            var state = CreateDefaultState();
            var result = OrbitHandler.Apply(state, new Vector2(10000f, -10000f), 1f, DefaultMinPivotDistance);

            float pitch = result.rotation.eulerAngles.x;
            if (pitch > 180f) pitch -= 360f;
            // Quaternion.Euler 往復の微小誤差を許容
            Assert.AreEqual(89f, pitch, 0.01f);
            Assert.AreEqual(state.pivotDistance, result.pivotDistance, 0.001f);
        }

        [Test]
        public void Apply_EpsilonSensitivity_StillApplies()
        {
            var state = CreateDefaultState();
            // 極小の正値 → 有効（0より大きい）
            var result = OrbitHandler.Apply(state, new Vector2(1000f, 0f), 0.001f, DefaultMinPivotDistance);

            float yaw = result.rotation.eulerAngles.y;
            Assert.AreNotEqual(0f, yaw);
        }

        [Test]
        public void Apply_CombinedYawAndPitch_PivotDistancePreserved()
        {
            var state = CreateDefaultState();
            var result = OrbitHandler.Apply(state, new Vector2(45f, -30f), DefaultSensitivity, DefaultMinPivotDistance);

            float distanceAfter = Vector3.Distance(result.pivotPoint, result.position);
            Assert.AreEqual(state.pivotDistance, distanceAfter, 0.001f);
        }

        [Test]
        public void Apply_FullYawRotation_ReturnsToApproximateSamePosition()
        {
            var state = CreateDefaultState();
            // 360 度回転（sensitivity=1 で delta.x=360）
            var result = OrbitHandler.Apply(state, new Vector2(360f, 0f), 1f, DefaultMinPivotDistance);

            Assert.AreEqual(state.position.x, result.position.x, 0.01f);
            Assert.AreEqual(state.position.y, result.position.y, 0.01f);
            Assert.AreEqual(state.position.z, result.position.z, 0.01f);
        }
    }
}
