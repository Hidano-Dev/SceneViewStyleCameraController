using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace SceneViewStyleCameraController.Tests
{
    /// <summary>
    /// F キーフォーカス（Frame Selected 相当）の統合動作を検証する。
    /// FocusBoundsCalculator によるバウンズ算出（Renderer / Collider / フォールバック）と、
    /// Focus() によるピボット移動・カメラ再配置・直交投影時の orthographicSize 更新を確認する。
    /// </summary>
    public class FocusIntegrationTests
    {
        private GameObject _cameraGo;
        private GameObject _controllerGo;
        private Camera _camera;
        private SceneViewStyleCameraController _controller;
        private GameObject _targetGo;

        private static void InvokeOnEnable(SceneViewStyleCameraController controller)
        {
            typeof(SceneViewStyleCameraController)
                .GetMethod("OnEnable", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(controller, null);
        }

        [SetUp]
        public void SetUp()
        {
            _cameraGo = new GameObject("TestCamera");
            _camera = _cameraGo.AddComponent<Camera>();
            _cameraGo.transform.position = new Vector3(0f, 0f, -10f);

            _controllerGo = new GameObject("Controller");
            _controller = _controllerGo.AddComponent<SceneViewStyleCameraController>();

            var so = new UnityEditor.SerializedObject(_controller);
            so.FindProperty("targetCamera").objectReferenceValue = _camera;
            // フレーミング結果を直接検証するため、デフォルトでは即時移動にする
            // （アニメーション挙動は末尾のアニメーションテスト群で個別に duration を設定して検証）
            so.FindProperty("focusAnimationDuration").floatValue = 0f;
            so.ApplyModifiedPropertiesWithoutUndo();

            InvokeOnEnable(_controller);
        }

        private void SetAnimationDuration(float duration)
        {
            var so = new UnityEditor.SerializedObject(_controller);
            so.FindProperty("focusAnimationDuration").floatValue = duration;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown]
        public void TearDown()
        {
            if (_targetGo != null)
                Object.DestroyImmediate(_targetGo);
            Object.DestroyImmediate(_controllerGo);
            Object.DestroyImmediate(_cameraGo);
        }

        // =================================================================
        // FocusBoundsCalculator: バウンズ算出
        // =================================================================

        [Test]
        public void CalculateBounds_RendererTarget_UsesRendererBounds()
        {
            _targetGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _targetGo.transform.position = new Vector3(5f, 3f, -2f);

            var bounds = FocusBoundsCalculator.Calculate(_targetGo.transform);

            Assert.AreEqual(0f, Vector3.Distance(new Vector3(5f, 3f, -2f), bounds.center), 0.001f);
            Assert.AreEqual(0f, Vector3.Distance(new Vector3(0.5f, 0.5f, 0.5f), bounds.extents), 0.001f);
        }

        [Test]
        public void CalculateBounds_ChildRenderers_EncapsulatesAll()
        {
            _targetGo = new GameObject("Parent");
            var childA = GameObject.CreatePrimitive(PrimitiveType.Cube);
            childA.transform.SetParent(_targetGo.transform);
            childA.transform.position = Vector3.zero;
            var childB = GameObject.CreatePrimitive(PrimitiveType.Cube);
            childB.transform.SetParent(_targetGo.transform);
            childB.transform.position = new Vector3(10f, 0f, 0f);

            var bounds = FocusBoundsCalculator.Calculate(_targetGo.transform);

            // 各キューブは 1×1×1 なので全体は x: -0.5〜10.5 → 中心 (5,0,0)
            Assert.AreEqual(0f, Vector3.Distance(new Vector3(5f, 0f, 0f), bounds.center), 0.001f);
            Assert.AreEqual(5.5f, bounds.extents.x, 0.001f);
        }

        [Test]
        public void CalculateBounds_ColliderOnlyTarget_UsesColliderBounds()
        {
            _targetGo = new GameObject("ColliderOnly");
            _targetGo.transform.position = new Vector3(2f, 4f, 6f);
            _targetGo.AddComponent<BoxCollider>();
            Physics.SyncTransforms();

            var bounds = FocusBoundsCalculator.Calculate(_targetGo.transform);

            Assert.AreEqual(0f, Vector3.Distance(new Vector3(2f, 4f, 6f), bounds.center), 0.001f);
        }

        [Test]
        public void CalculateBounds_EmptyTarget_FallsBackToUnitBoundsAtPosition()
        {
            _targetGo = new GameObject("Empty");
            _targetGo.transform.position = new Vector3(-3f, 7f, 1f);

            var bounds = FocusBoundsCalculator.Calculate(_targetGo.transform);

            Assert.AreEqual(0f, Vector3.Distance(new Vector3(-3f, 7f, 1f), bounds.center), 0.001f);
            Assert.AreEqual(0f, Vector3.Distance(new Vector3(0.5f, 0.5f, 0.5f), bounds.extents), 0.001f);
        }

        // =================================================================
        // Focus(): コントローラ統合
        // =================================================================

        [Test]
        public void Focus_RendererTarget_PivotMovesToBoundsCenter()
        {
            _targetGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _targetGo.transform.position = new Vector3(5f, 0f, 0f);

            bool focused = _controller.Focus(_targetGo.transform);

            Assert.IsTrue(focused);
            Assert.AreEqual(0f,
                Vector3.Distance(new Vector3(5f, 0f, 0f), _controller.CurrentState.pivotPoint), 0.001f,
                "Pivot must move to the target bounds center");
        }

        [Test]
        public void Focus_KeepsRotation_AndPlacesCameraOnBackwardAxis()
        {
            _targetGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _targetGo.transform.position = new Vector3(3f, 2f, 5f);

            var rotationBefore = _controller.CurrentState.rotation;
            _controller.Focus(_targetGo.transform);

            var state = _controller.CurrentState;
            Assert.Greater(Quaternion.Dot(rotationBefore, state.rotation), 0.9999f,
                "Focus must not change the camera rotation");

            Vector3 expectedPosition =
                state.pivotPoint - (state.rotation * Vector3.forward) * state.pivotDistance;
            Assert.AreEqual(0f, Vector3.Distance(expectedPosition, state.position), 0.001f,
                "Camera must sit on the backward view axis from the pivot");
        }

        [Test]
        public void Focus_WritesResultToCameraTransform()
        {
            _targetGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _targetGo.transform.position = new Vector3(-4f, 1f, 2f);

            _controller.Focus(_targetGo.transform);

            Assert.AreEqual(0f,
                Vector3.Distance(_controller.CurrentState.position, _camera.transform.position), 0.001f,
                "Focused state must be written to the camera transform");
        }

        [Test]
        public void Focus_NullTarget_ReturnsFalse_StateUnchanged()
        {
            var stateBefore = _controller.CurrentState;

            bool focused = _controller.Focus(null);

            Assert.IsFalse(focused);
            Assert.AreEqual(stateBefore.position, _controller.CurrentState.position);
            Assert.AreEqual(stateBefore.pivotPoint, _controller.CurrentState.pivotPoint);
        }

        [Test]
        public void Focus_InactiveController_ReturnsFalse()
        {
            var inactiveGo = new GameObject("InactiveController");
            var inactiveController = inactiveGo.AddComponent<SceneViewStyleCameraController>();
            _targetGo = GameObject.CreatePrimitive(PrimitiveType.Cube);

            // OnEnable を呼んでいないため非アクティブのまま
            bool focused = inactiveController.Focus(_targetGo.transform);

            Assert.IsFalse(focused);
            Object.DestroyImmediate(inactiveGo);
        }

        [Test]
        public void Focus_PivotDistanceRespectsMinimum()
        {
            _targetGo = new GameObject("TinyTarget");
            _targetGo.transform.position = Vector3.one;

            _controller.Focus(_targetGo.transform);

            Assert.GreaterOrEqual(_controller.CurrentState.pivotDistance, _controller.MinPivotDistance);
        }

        [Test]
        public void Focus_Orthographic_UpdatesOrthographicSize()
        {
            _camera.orthographic = true;
            _camera.orthographicSize = 100f;
            _targetGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _targetGo.transform.position = new Vector3(2f, 0f, 0f);

            _controller.Focus(_targetGo.transform);

            // 1×1×1 キューブの半径は √3/2 ≈ 0.866。aspect 依存の係数はあるが、
            // 100 のままではなく対象サイズ相当まで縮むこと
            Assert.Less(_camera.orthographicSize, 10f);
            Assert.Greater(_camera.orthographicSize, 0f);
            Assert.AreEqual(0f,
                Vector3.Distance(new Vector3(2f, 0f, 0f), _controller.CurrentState.pivotPoint), 0.001f);
        }

        [Test]
        public void FocusTarget_Property_IsAssignable()
        {
            _targetGo = GameObject.CreatePrimitive(PrimitiveType.Cube);

            _controller.FocusTarget = _targetGo.transform;

            Assert.AreEqual(_targetGo.transform, _controller.FocusTarget);
        }

        // =================================================================
        // フォーカスアニメーション（スムーズ移動）
        // =================================================================

        private const float AnimDuration = 0.25f;

        [Test]
        public void Focus_Animated_DoesNotJumpImmediately()
        {
            SetAnimationDuration(AnimDuration);
            _targetGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _targetGo.transform.position = new Vector3(20f, 0f, 0f);
            var stateBefore = _controller.CurrentState;

            bool focused = _controller.Focus(_targetGo.transform);

            Assert.IsTrue(focused);
            Assert.IsTrue(_controller.IsFocusAnimating);
            Assert.AreEqual(0f,
                Vector3.Distance(stateBefore.position, _controller.CurrentState.position), 0.001f,
                "Animated focus must not move the camera on the starting frame");
        }

        [Test]
        public void Focus_Animated_AdvanceFullDuration_ReachesTarget()
        {
            SetAnimationDuration(AnimDuration);
            _targetGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _targetGo.transform.position = new Vector3(20f, 5f, 3f);

            _controller.Focus(_targetGo.transform);
            _controller.AdvanceFocusAnimation(AnimDuration);

            Assert.IsFalse(_controller.IsFocusAnimating);
            Assert.AreEqual(0f,
                Vector3.Distance(new Vector3(20f, 5f, 3f), _controller.CurrentState.pivotPoint), 0.001f,
                "Pivot must reach the bounds center after the full animation duration");
            Assert.AreEqual(0f,
                Vector3.Distance(_controller.CurrentState.position, _camera.transform.position), 0.001f,
                "Final state must be written to the camera transform");
        }

        [Test]
        public void Focus_Animated_PartialAdvance_MovesTowardTargetKeepingInvariant()
        {
            SetAnimationDuration(AnimDuration);
            _targetGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _targetGo.transform.position = new Vector3(20f, 0f, 0f);
            var startPivot = _controller.CurrentState.pivotPoint;

            _controller.Focus(_targetGo.transform);
            _controller.AdvanceFocusAnimation(AnimDuration * 0.4f);

            var state = _controller.CurrentState;
            var targetPivot = new Vector3(20f, 0f, 0f);

            Assert.IsTrue(_controller.IsFocusAnimating);
            Assert.Greater(Vector3.Distance(startPivot, state.pivotPoint), 0.01f,
                "Pivot must have started moving");
            Assert.Greater(Vector3.Distance(targetPivot, state.pivotPoint), 0.01f,
                "Pivot must not have arrived yet");

            // 補間中も「ピボットはカメラ前方軸上、距離 = pivotDistance」の不変条件を保つ
            Vector3 expectedPivot = state.position + (state.rotation * Vector3.forward) * state.pivotDistance;
            Assert.AreEqual(0f, Vector3.Distance(expectedPivot, state.pivotPoint), 0.001f,
                "Pivot must stay on the camera forward axis during the animation");
        }

        [Test]
        public void Focus_Animated_Cancel_StopsInPlace()
        {
            SetAnimationDuration(AnimDuration);
            _targetGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _targetGo.transform.position = new Vector3(20f, 0f, 0f);

            _controller.Focus(_targetGo.transform);
            _controller.AdvanceFocusAnimation(AnimDuration * 0.4f);
            var stateAtCancel = _controller.CurrentState;

            _controller.CancelFocusAnimation();
            _controller.AdvanceFocusAnimation(AnimDuration);

            Assert.IsFalse(_controller.IsFocusAnimating);
            Assert.AreEqual(0f,
                Vector3.Distance(stateAtCancel.position, _controller.CurrentState.position), 0.001f,
                "Cancelled animation must stop in place and no longer advance");
        }

        [Test]
        public void Focus_InstantOverload_BypassesAnimation()
        {
            SetAnimationDuration(AnimDuration);
            _targetGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _targetGo.transform.position = new Vector3(20f, 0f, 0f);

            _controller.Focus(_targetGo.transform, instant: true);

            Assert.IsFalse(_controller.IsFocusAnimating);
            Assert.AreEqual(0f,
                Vector3.Distance(new Vector3(20f, 0f, 0f), _controller.CurrentState.pivotPoint), 0.001f,
                "Instant focus must frame the target immediately");
        }

        [Test]
        public void Focus_Animated_RefocusDuringAnimation_RetargetsSmoothly()
        {
            SetAnimationDuration(AnimDuration);
            _targetGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _targetGo.transform.position = new Vector3(20f, 0f, 0f);

            _controller.Focus(_targetGo.transform);
            _controller.AdvanceFocusAnimation(AnimDuration * 0.4f);
            var stateMidway = _controller.CurrentState;

            var secondTarget = GameObject.CreatePrimitive(PrimitiveType.Cube);
            secondTarget.transform.position = new Vector3(0f, 30f, 0f);
            _controller.Focus(secondTarget.transform);

            // 再フォーカス直後は現在の補間位置が始点になる（ジャンプしない）
            Assert.AreEqual(0f,
                Vector3.Distance(stateMidway.position, _controller.CurrentState.position), 0.001f);

            _controller.AdvanceFocusAnimation(AnimDuration);
            Assert.AreEqual(0f,
                Vector3.Distance(new Vector3(0f, 30f, 0f), _controller.CurrentState.pivotPoint), 0.001f,
                "Refocus must animate to the new target");

            Object.DestroyImmediate(secondTarget);
        }

        [Test]
        public void Focus_Animated_Orthographic_SizeReachesTarget()
        {
            SetAnimationDuration(AnimDuration);
            _camera.orthographic = true;
            _camera.orthographicSize = 100f;
            _targetGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _targetGo.transform.position = new Vector3(2f, 0f, 0f);

            _controller.Focus(_targetGo.transform);
            _controller.AdvanceFocusAnimation(AnimDuration);

            Assert.Less(_camera.orthographicSize, 10f,
                "orthographicSize must shrink to fit the target after the animation completes");
        }
    }
}
