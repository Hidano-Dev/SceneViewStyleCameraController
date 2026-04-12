using NUnit.Framework;
using UnityEngine;
using SceneViewStyleCameraController.Handlers;

namespace SceneViewStyleCameraController.Tests
{
    public class FlyThroughHandlerTests
    {
        private const float DefaultSensitivity = 5f;
        private const float DefaultBoostMultiplier = 2f;
        private const float DefaultMinPivotDistance = 0.1f;
        private const float DefaultDeltaTime = 0.016f;

        private static CameraState CreateDefaultState()
        {
            var position = new Vector3(0f, 0f, -10f);
            var rotation = Quaternion.identity;
            var pivotPoint = Vector3.zero;
            var pivotDistance = 10f;
            return new CameraState(position, rotation, pivotPoint, pivotDistance);
        }

        private static InputFrame CreateFrame(
            bool w = false, bool s = false, bool a = false, bool d = false,
            bool q = false, bool e = false,
            bool rightButton = true, bool shift = false,
            float deltaTime = DefaultDeltaTime)
        {
            var frame = InputFrame.Empty;
            frame.isRightButtonHeld = rightButton;
            frame.isShiftHeld = shift;
            frame.isWHeld = w;
            frame.isSHeld = s;
            frame.isAHeld = a;
            frame.isDHeld = d;
            frame.isQHeld = q;
            frame.isEHeld = e;
            frame.unscaledDeltaTime = deltaTime;
            return frame;
        }

        [Test]
        public void Apply_ZeroSensitivity_ReturnsOriginalState()
        {
            var state = CreateDefaultState();
            var frame = CreateFrame(w: true);

            var result = FlyThroughHandler.Apply(state, frame, 0f, DefaultBoostMultiplier, DefaultMinPivotDistance);

            Assert.AreEqual(state.position, result.position);
            Assert.AreEqual(state.rotation, result.rotation);
            Assert.AreEqual(state.pivotPoint, result.pivotPoint);
            Assert.AreEqual(state.pivotDistance, result.pivotDistance);
        }

        [Test]
        public void Apply_NegativeSensitivity_ReturnsOriginalState()
        {
            var state = CreateDefaultState();
            var frame = CreateFrame(w: true);

            var result = FlyThroughHandler.Apply(state, frame, -1f, DefaultBoostMultiplier, DefaultMinPivotDistance);

            Assert.AreEqual(state.position, result.position);
        }

        [Test]
        public void Apply_RightButtonNotHeld_ReturnsOriginalState()
        {
            var state = CreateDefaultState();
            var frame = CreateFrame(w: true, rightButton: false);

            var result = FlyThroughHandler.Apply(state, frame, DefaultSensitivity, DefaultBoostMultiplier, DefaultMinPivotDistance);

            Assert.AreEqual(state.position, result.position);
            Assert.AreEqual(state.pivotPoint, result.pivotPoint);
        }

        [Test]
        public void Apply_NoKeysPressed_ReturnsOriginalState()
        {
            var state = CreateDefaultState();
            var frame = CreateFrame();

            var result = FlyThroughHandler.Apply(state, frame, DefaultSensitivity, DefaultBoostMultiplier, DefaultMinPivotDistance);

            Assert.AreEqual(state.position, result.position);
            Assert.AreEqual(state.pivotPoint, result.pivotPoint);
        }

        [Test]
        public void Apply_WKey_MovesForwardInLocalSpace()
        {
            var state = CreateDefaultState();
            var frame = CreateFrame(w: true);

            var result = FlyThroughHandler.Apply(state, frame, DefaultSensitivity, DefaultBoostMultiplier, DefaultMinPivotDistance);

            // identity rotation: forward = +Z
            Assert.Greater(result.position.z, state.position.z);
        }

        [Test]
        public void Apply_SKey_MovesBackwardInLocalSpace()
        {
            var state = CreateDefaultState();
            var frame = CreateFrame(s: true);

            var result = FlyThroughHandler.Apply(state, frame, DefaultSensitivity, DefaultBoostMultiplier, DefaultMinPivotDistance);

            Assert.Less(result.position.z, state.position.z);
        }

        [Test]
        public void Apply_DKey_MovesRightInLocalSpace()
        {
            var state = CreateDefaultState();
            var frame = CreateFrame(d: true);

            var result = FlyThroughHandler.Apply(state, frame, DefaultSensitivity, DefaultBoostMultiplier, DefaultMinPivotDistance);

            Assert.Greater(result.position.x, state.position.x);
        }

        [Test]
        public void Apply_AKey_MovesLeftInLocalSpace()
        {
            var state = CreateDefaultState();
            var frame = CreateFrame(a: true);

            var result = FlyThroughHandler.Apply(state, frame, DefaultSensitivity, DefaultBoostMultiplier, DefaultMinPivotDistance);

            Assert.Less(result.position.x, state.position.x);
        }

        [Test]
        public void Apply_EKey_MovesUpInWorldSpace()
        {
            var state = CreateDefaultState();
            var frame = CreateFrame(e: true);

            var result = FlyThroughHandler.Apply(state, frame, DefaultSensitivity, DefaultBoostMultiplier, DefaultMinPivotDistance);

            Assert.Greater(result.position.y, state.position.y);
            // X and Z should not change (only world up)
            Assert.AreEqual(state.position.x, result.position.x, 0.0001f);
            Assert.AreEqual(state.position.z, result.position.z, 0.0001f);
        }

        [Test]
        public void Apply_QKey_MovesDownInWorldSpace()
        {
            var state = CreateDefaultState();
            var frame = CreateFrame(q: true);

            var result = FlyThroughHandler.Apply(state, frame, DefaultSensitivity, DefaultBoostMultiplier, DefaultMinPivotDistance);

            Assert.Less(result.position.y, state.position.y);
            Assert.AreEqual(state.position.x, result.position.x, 0.0001f);
            Assert.AreEqual(state.position.z, result.position.z, 0.0001f);
        }

        [Test]
        public void Apply_PositionAndPivotMoveSameAmount()
        {
            var state = CreateDefaultState();
            var frame = CreateFrame(w: true, d: true);

            var result = FlyThroughHandler.Apply(state, frame, DefaultSensitivity, DefaultBoostMultiplier, DefaultMinPivotDistance);

            Vector3 positionDelta = result.position - state.position;
            Vector3 pivotDelta = result.pivotPoint - state.pivotPoint;

            Assert.AreEqual(positionDelta.x, pivotDelta.x, 0.0001f);
            Assert.AreEqual(positionDelta.y, pivotDelta.y, 0.0001f);
            Assert.AreEqual(positionDelta.z, pivotDelta.z, 0.0001f);
        }

        [Test]
        public void Apply_PivotDistanceUnchanged()
        {
            var state = CreateDefaultState();
            var frame = CreateFrame(w: true, a: true, e: true);

            var result = FlyThroughHandler.Apply(state, frame, DefaultSensitivity, DefaultBoostMultiplier, DefaultMinPivotDistance);

            Assert.AreEqual(state.pivotDistance, result.pivotDistance, 0.0001f);
        }

        [Test]
        public void Apply_RotationUnchanged()
        {
            var state = CreateDefaultState();
            var frame = CreateFrame(w: true, d: true, e: true);

            var result = FlyThroughHandler.Apply(state, frame, DefaultSensitivity, DefaultBoostMultiplier, DefaultMinPivotDistance);

            Assert.AreEqual(state.rotation, result.rotation);
        }

        [Test]
        public void Apply_ShiftBoost_IncreasesMovementSpeed()
        {
            var state = CreateDefaultState();
            var frameNormal = CreateFrame(w: true, shift: false);
            var frameBoosted = CreateFrame(w: true, shift: true);

            var resultNormal = FlyThroughHandler.Apply(state, frameNormal, DefaultSensitivity, DefaultBoostMultiplier, DefaultMinPivotDistance);
            var resultBoosted = FlyThroughHandler.Apply(state, frameBoosted, DefaultSensitivity, DefaultBoostMultiplier, DefaultMinPivotDistance);

            float distNormal = Vector3.Distance(state.position, resultNormal.position);
            float distBoosted = Vector3.Distance(state.position, resultBoosted.position);

            Assert.Greater(distBoosted, distNormal);
            Assert.AreEqual(distBoosted, distNormal * DefaultBoostMultiplier, 0.0001f);
        }

        [Test]
        public void Apply_MovementScalesWithDeltaTime()
        {
            var state = CreateDefaultState();
            var frameShort = CreateFrame(w: true, deltaTime: 0.008f);
            var frameLong = CreateFrame(w: true, deltaTime: 0.032f);

            var resultShort = FlyThroughHandler.Apply(state, frameShort, DefaultSensitivity, DefaultBoostMultiplier, DefaultMinPivotDistance);
            var resultLong = FlyThroughHandler.Apply(state, frameLong, DefaultSensitivity, DefaultBoostMultiplier, DefaultMinPivotDistance);

            float distShort = Vector3.Distance(state.position, resultShort.position);
            float distLong = Vector3.Distance(state.position, resultLong.position);

            // 4x deltaTime should give 4x movement
            Assert.AreEqual(distLong / distShort, 4f, 0.001f);
        }

        [Test]
        public void Apply_RotatedCamera_WKeyMovesAlongLocalForward()
        {
            // カメラを Y 軸 90 度回転（前方が +X）
            var rotation = Quaternion.Euler(0f, 90f, 0f);
            var position = Vector3.zero;
            var pivotPoint = rotation * Vector3.forward * 10f;
            var state = new CameraState(position, rotation, pivotPoint, 10f);

            var frame = CreateFrame(w: true);

            var result = FlyThroughHandler.Apply(state, frame, DefaultSensitivity, DefaultBoostMultiplier, DefaultMinPivotDistance);

            // Y=90 のとき forward ≈ +X
            Assert.Greater(result.position.x, state.position.x);
            Assert.AreEqual(state.position.y, result.position.y, 0.001f);
        }
    }
}
