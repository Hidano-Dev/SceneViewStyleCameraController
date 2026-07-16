using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace SceneViewStyleCameraController.Tests
{
    /// <summary>
    /// targetCamera の自動解決（GetComponent → シーン内 depth 最大カメラ）と
    /// defaultPivotTarget による初期注視点指定の動作を検証する。
    /// </summary>
    public class CameraResolutionAndPivotTargetTests
    {
        private static void InvokeOnEnable(SceneViewStyleCameraController controller)
        {
            typeof(SceneViewStyleCameraController)
                .GetMethod("OnEnable", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(controller, null);
        }

        private static void DestroyAllSceneCameras()
        {
            foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
                Object.DestroyImmediate(cam.gameObject);
        }

        private static Camera GetResolvedTargetCamera(SceneViewStyleCameraController controller)
        {
            var so = new UnityEditor.SerializedObject(controller);
            so.Update();
            return so.FindProperty("targetCamera").objectReferenceValue as Camera;
        }

        // =================================================================
        // targetCamera 自動解決
        // =================================================================

        [Test]
        public void OnEnable_NoTargetCamera_ResolvesFromOwnGameObject()
        {
            var go = new GameObject("ControllerWithCamera");
            var ownCamera = go.AddComponent<Camera>();
            var controller = go.AddComponent<SceneViewStyleCameraController>();

            InvokeOnEnable(controller);

            Assert.AreEqual(ownCamera, GetResolvedTargetCamera(controller),
                "Camera on the same GameObject must be resolved first");
            Assert.IsTrue(controller.IsActive);

            Object.DestroyImmediate(go);
        }

        [Test]
        public void OnEnable_NoTargetCamera_NoOwnCamera_PicksHighestDepthCamera()
        {
            DestroyAllSceneCameras();

            var camLow = new GameObject("CamLow").AddComponent<Camera>();
            camLow.depth = 1f;
            var camHigh = new GameObject("CamHigh").AddComponent<Camera>();
            camHigh.depth = 100f;
            var camNegative = new GameObject("CamNegative").AddComponent<Camera>();
            camNegative.depth = -3f;

            var controllerGo = new GameObject("Controller");
            var controller = controllerGo.AddComponent<SceneViewStyleCameraController>();

            InvokeOnEnable(controller);

            Assert.AreEqual(camHigh, GetResolvedTargetCamera(controller),
                "Camera with the highest depth must be resolved");
            Assert.IsTrue(controller.IsActive);

            Object.DestroyImmediate(controllerGo);
            Object.DestroyImmediate(camLow.gameObject);
            Object.DestroyImmediate(camHigh.gameObject);
            Object.DestroyImmediate(camNegative.gameObject);
        }

        [Test]
        public void OnEnable_OwnCameraTakesPriorityOverHigherDepthSceneCamera()
        {
            DestroyAllSceneCameras();

            var sceneCam = new GameObject("SceneCam").AddComponent<Camera>();
            sceneCam.depth = 50f;

            var go = new GameObject("ControllerWithCamera");
            var ownCamera = go.AddComponent<Camera>();
            ownCamera.depth = 0f;
            var controller = go.AddComponent<SceneViewStyleCameraController>();

            InvokeOnEnable(controller);

            Assert.AreEqual(ownCamera, GetResolvedTargetCamera(controller),
                "GetComponent must take priority over scene-wide depth search");

            Object.DestroyImmediate(go);
            Object.DestroyImmediate(sceneCam.gameObject);
        }

        [Test]
        public void OnEnable_NoCameraAnywhere_LogsWarningAndStaysInactive()
        {
            DestroyAllSceneCameras();

            var controllerGo = new GameObject("Controller");
            var controller = controllerGo.AddComponent<SceneViewStyleCameraController>();

            LogAssert.Expect(LogType.Warning,
                new System.Text.RegularExpressions.Regex("targetCamera is not assigned"));

            InvokeOnEnable(controller);

            Assert.IsNull(GetResolvedTargetCamera(controller));
            Assert.IsFalse(controller.IsActive);

            Object.DestroyImmediate(controllerGo);
        }

        // =================================================================
        // defaultPivotTarget による初期注視点指定
        // =================================================================

        private static (GameObject cameraGo, GameObject controllerGo, SceneViewStyleCameraController controller)
            CreateControllerWithCamera(Vector3 cameraPosition)
        {
            var cameraGo = new GameObject("TestCamera");
            var cam = cameraGo.AddComponent<Camera>();
            cameraGo.transform.position = cameraPosition;

            var controllerGo = new GameObject("Controller");
            var controller = controllerGo.AddComponent<SceneViewStyleCameraController>();

            var so = new UnityEditor.SerializedObject(controller);
            so.FindProperty("targetCamera").objectReferenceValue = cam;
            so.ApplyModifiedPropertiesWithoutUndo();

            return (cameraGo, controllerGo, controller);
        }

        private static void SetDefaultPivotTarget(SceneViewStyleCameraController controller, Transform target)
        {
            var so = new UnityEditor.SerializedObject(controller);
            so.FindProperty("defaultPivotTarget").objectReferenceValue = target;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        [Test]
        public void DefaultPivotTarget_OnAxis_SetsPivotPointAndDistance()
        {
            var (cameraGo, controllerGo, controller) = CreateControllerWithCamera(new Vector3(0f, 0f, -10f));

            var targetGo = new GameObject("PivotTarget");
            targetGo.transform.position = new Vector3(0f, 0f, 5f);
            SetDefaultPivotTarget(controller, targetGo.transform);

            InvokeOnEnable(controller);

            var state = controller.CurrentState;
            Assert.AreEqual(15f, state.pivotDistance, 0.001f,
                "pivotDistance must equal camera-to-target distance");
            Assert.AreEqual(0f, Vector3.Distance(state.pivotPoint, targetGo.transform.position), 0.001f,
                "pivotPoint must be at the target position");

            Object.DestroyImmediate(controllerGo);
            Object.DestroyImmediate(cameraGo);
            Object.DestroyImmediate(targetGo);
        }

        [Test]
        public void DefaultPivotTarget_OffAxis_CameraLooksAtTarget()
        {
            var (cameraGo, controllerGo, controller) = CreateControllerWithCamera(Vector3.zero);

            var targetGo = new GameObject("PivotTarget");
            targetGo.transform.position = new Vector3(10f, 0f, 0f);
            SetDefaultPivotTarget(controller, targetGo.transform);

            InvokeOnEnable(controller);

            var state = controller.CurrentState;
            Vector3 forward = state.rotation * Vector3.forward;
            Assert.AreEqual(1f, Vector3.Dot(forward, Vector3.right), 0.001f,
                "Camera must look toward the pivot target");
            Assert.AreEqual(0f, Vector3.Distance(state.pivotPoint, targetGo.transform.position), 0.001f);
            Assert.AreEqual(10f, state.pivotDistance, 0.001f);

            // WriteCameraState によりカメラ transform にも即時反映される
            Assert.AreEqual(1f, Vector3.Dot(cameraGo.transform.forward, Vector3.right), 0.001f,
                "Camera transform must be updated to look at the pivot target");

            Object.DestroyImmediate(controllerGo);
            Object.DestroyImmediate(cameraGo);
            Object.DestroyImmediate(targetGo);
        }

        [Test]
        public void DefaultPivotTarget_CloserThanMinDistance_ClampedToMin()
        {
            var (cameraGo, controllerGo, controller) = CreateControllerWithCamera(Vector3.zero);

            var targetGo = new GameObject("PivotTarget");
            targetGo.transform.position = new Vector3(0f, 0f, 0.05f);
            SetDefaultPivotTarget(controller, targetGo.transform);

            InvokeOnEnable(controller);

            var state = controller.CurrentState;
            Assert.AreEqual(0.1f, state.pivotDistance, 0.001f,
                "pivotDistance must be clamped to minPivotDistance");

            // ピボットは前方軸上（不変条件の維持）
            Vector3 expectedPivot = state.position + (state.rotation * Vector3.forward) * state.pivotDistance;
            Assert.AreEqual(0f, Vector3.Distance(state.pivotPoint, expectedPivot), 0.001f,
                "pivotPoint must stay on the camera forward axis after clamping");

            Object.DestroyImmediate(controllerGo);
            Object.DestroyImmediate(cameraGo);
            Object.DestroyImmediate(targetGo);
        }

        [Test]
        public void DefaultPivotTarget_SamePositionAsCamera_FallsBackWithWarning()
        {
            var cameraPosition = new Vector3(3f, 2f, 1f);
            var (cameraGo, controllerGo, controller) = CreateControllerWithCamera(cameraPosition);

            var targetGo = new GameObject("PivotTarget");
            targetGo.transform.position = cameraPosition;
            SetDefaultPivotTarget(controller, targetGo.transform);

            LogAssert.Expect(LogType.Warning,
                new System.Text.RegularExpressions.Regex("defaultPivotTarget is at the same position"));

            InvokeOnEnable(controller);

            var state = controller.CurrentState;
            // フォールバック時の距離は min(initialPivotDistance, |カメラのグローバルZ|) → min(10, |1|) = 1
            Assert.AreEqual(1f, state.pivotDistance, 0.001f,
                "Must fall back to min(initialPivotDistance, abs(camera global Z))");
            Vector3 expectedPivot = state.position + (state.rotation * Vector3.forward) * 1f;
            Assert.AreEqual(0f, Vector3.Distance(state.pivotPoint, expectedPivot), 0.001f);

            Object.DestroyImmediate(controllerGo);
            Object.DestroyImmediate(cameraGo);
            Object.DestroyImmediate(targetGo);
        }

        [Test]
        public void NoDefaultPivotTarget_UsesForwardTimesInitialDistance()
        {
            var (cameraGo, controllerGo, controller) = CreateControllerWithCamera(new Vector3(0f, 0f, -10f));

            InvokeOnEnable(controller);

            var state = controller.CurrentState;
            Assert.AreEqual(10f, state.pivotDistance, 0.001f);
            Assert.AreEqual(0f, Vector3.Distance(state.pivotPoint, Vector3.zero), 0.001f,
                "Pivot must default to camera forward × initialPivotDistance");

            Object.DestroyImmediate(controllerGo);
            Object.DestroyImmediate(cameraGo);
        }

        [Test]
        public void NoDefaultPivotTarget_CameraCloseToZeroZ_UsesAbsGlobalZ()
        {
            // |Z| = 4 < initialPivotDistance(10) → 距離は 4
            var (cameraGo, controllerGo, controller) = CreateControllerWithCamera(new Vector3(2f, 3f, -4f));

            InvokeOnEnable(controller);

            var state = controller.CurrentState;
            Assert.AreEqual(4f, state.pivotDistance, 0.001f,
                "pivotDistance must be abs(camera global Z) when it is smaller than initialPivotDistance");
            Assert.AreEqual(0f, Vector3.Distance(state.pivotPoint, new Vector3(2f, 3f, 0f)), 0.001f,
                "Pivot must be on the camera forward axis at abs(global Z)");

            Object.DestroyImmediate(controllerGo);
            Object.DestroyImmediate(cameraGo);
        }

        [Test]
        public void NoDefaultPivotTarget_CameraFarFromZeroZ_CappedAtInitialDistance()
        {
            // |Z| = 50 > initialPivotDistance(10) → 距離は 10
            var (cameraGo, controllerGo, controller) = CreateControllerWithCamera(new Vector3(0f, 0f, -50f));

            InvokeOnEnable(controller);

            var state = controller.CurrentState;
            Assert.AreEqual(10f, state.pivotDistance, 0.001f,
                "pivotDistance must be capped at initialPivotDistance");
            Assert.AreEqual(0f, Vector3.Distance(state.pivotPoint, new Vector3(0f, 0f, -40f)), 0.001f);

            Object.DestroyImmediate(controllerGo);
            Object.DestroyImmediate(cameraGo);
        }

        [Test]
        public void NoDefaultPivotTarget_CameraAtZeroZ_ClampedToMinPivotDistance()
        {
            // |Z| = 0 → ゼロ距離は不正なので minPivotDistance(0.1) にクランプ
            var (cameraGo, controllerGo, controller) = CreateControllerWithCamera(new Vector3(0f, 5f, 0f));

            InvokeOnEnable(controller);

            var state = controller.CurrentState;
            Assert.AreEqual(0.1f, state.pivotDistance, 0.001f,
                "pivotDistance must be clamped to minPivotDistance when camera global Z is 0");

            Object.DestroyImmediate(controllerGo);
            Object.DestroyImmediate(cameraGo);
        }
    }
}
