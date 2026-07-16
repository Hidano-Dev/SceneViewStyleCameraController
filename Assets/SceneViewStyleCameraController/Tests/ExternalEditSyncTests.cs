using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace SceneViewStyleCameraController.Tests
{
    /// <summary>
    /// Inspector 等の外部からカメラの Transform / FoV を編集した際に、
    /// SyncFromExternalChanges が内部状態へ取り込むこと（相互編集）を検証する。
    /// </summary>
    public class ExternalEditSyncTests
    {
        private GameObject _cameraGo;
        private GameObject _controllerGo;
        private Camera _camera;
        private SceneViewStyleCameraController _controller;

        private static void InvokeOnEnable(SceneViewStyleCameraController controller)
        {
            typeof(SceneViewStyleCameraController)
                .GetMethod("OnEnable", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(controller, null);
        }

        private static float GetCurrentFov(SceneViewStyleCameraController controller)
        {
            return (float)typeof(SceneViewStyleCameraController)
                .GetField("_currentFov", BindingFlags.NonPublic | BindingFlags.Instance)
                .GetValue(controller);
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
            so.ApplyModifiedPropertiesWithoutUndo();

            InvokeOnEnable(_controller);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_controllerGo);
            Object.DestroyImmediate(_cameraGo);
        }

        [Test]
        public void ExternalPositionEdit_IsAdoptedIntoState()
        {
            var newPosition = new Vector3(5f, 2f, -20f);
            _camera.transform.position = newPosition;

            _controller.SyncFromExternalChanges();

            var state = _controller.CurrentState;
            Assert.AreEqual(0f, Vector3.Distance(state.position, newPosition), 0.001f,
                "Externally edited position must be adopted into the internal state");
        }

        [Test]
        public void ExternalRotationEdit_IsAdoptedIntoState()
        {
            var newRotation = Quaternion.Euler(30f, 45f, 0f);
            _camera.transform.rotation = newRotation;

            _controller.SyncFromExternalChanges();

            var state = _controller.CurrentState;
            Assert.Greater(Quaternion.Dot(state.rotation, newRotation), 0.9999f,
                "Externally edited rotation must be adopted into the internal state");
        }

        [Test]
        public void ExternalTransformEdit_PreservesPivotDistance_AndKeepsPivotOnForwardAxis()
        {
            float originalDistance = _controller.CurrentState.pivotDistance;

            _camera.transform.position = new Vector3(3f, 1f, -15f);
            _camera.transform.rotation = Quaternion.Euler(10f, -60f, 0f);

            _controller.SyncFromExternalChanges();

            var state = _controller.CurrentState;
            Assert.AreEqual(originalDistance, state.pivotDistance, 0.001f,
                "pivotDistance must be preserved across external edits");

            Vector3 expectedPivot = state.position + (state.rotation * Vector3.forward) * state.pivotDistance;
            Assert.AreEqual(0f, Vector3.Distance(state.pivotPoint, expectedPivot), 0.001f,
                "pivotPoint must be relocated onto the new camera forward axis");
        }

        [Test]
        public void ExternalFovEdit_IsAdoptedIntoState()
        {
            _camera.fieldOfView = 42f;

            _controller.SyncFromExternalChanges();

            Assert.AreEqual(42f, GetCurrentFov(_controller), 0.001f,
                "Externally edited fieldOfView must be adopted into the internal state");
        }

        [Test]
        public void NoExternalEdit_StateIsUnchanged()
        {
            var before = _controller.CurrentState;
            float fovBefore = GetCurrentFov(_controller);

            _controller.SyncFromExternalChanges();

            var after = _controller.CurrentState;
            Assert.AreEqual(0f, Vector3.Distance(before.position, after.position), 0.0001f);
            Assert.Greater(Quaternion.Dot(before.rotation, after.rotation), 0.99999f);
            Assert.AreEqual(0f, Vector3.Distance(before.pivotPoint, after.pivotPoint), 0.0001f);
            Assert.AreEqual(before.pivotDistance, after.pivotDistance, 0.0001f);
            Assert.AreEqual(fovBefore, GetCurrentFov(_controller), 0.0001f);
        }
    }
}
