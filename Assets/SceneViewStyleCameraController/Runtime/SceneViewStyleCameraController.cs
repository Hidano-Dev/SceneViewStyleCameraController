using SceneViewStyleCameraController.Handlers;
using UnityEngine;

namespace SceneViewStyleCameraController
{
    public class SceneViewStyleCameraController : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private Camera targetCamera;

        [Header("Sensitivity Preset")]
        [SerializeField] private SensitivitySettings sensitivityPreset;

        [Header("Pivot")]
        [SerializeField] private float initialPivotDistance = 10f;
        [SerializeField] private float minPivotDistance = 0.1f;

        [Header("Inline Sensitivity (used when Preset is null)")]
        [SerializeField] private float orbitSensitivity = 0.3f;
        [SerializeField] private float panSensitivity = 0.001f;
        [SerializeField] private float dollyDragSensitivity = 0.05f;
        [SerializeField] private float dollyScrollSensitivity = 1.0f;
        [SerializeField] private float lookAroundSensitivity = 0.3f;
        [SerializeField] private float flyMoveSensitivity = 5.0f;
        [SerializeField] private float flyBoostMultiplier = 5.0f;
        [SerializeField] private float fovSensitivity = 2.0f;

        private CameraState _cameraState;
        private CameraState _initialCameraState;
        private float _initialFov;
        private InputReaderService _inputReader;
        private bool _isActive;
        private float _lastValidInitialPivotDistance = 10f;
        private Camera _lastTargetCamera;
        private float _currentFov;

        internal CameraState CurrentState => _cameraState;
        internal bool IsActive => _isActive;

        internal float GetOrbitSensitivity() =>
            sensitivityPreset != null ? sensitivityPreset.OrbitSensitivity : orbitSensitivity;
        internal float GetPanSensitivity() =>
            sensitivityPreset != null ? sensitivityPreset.PanSensitivity : panSensitivity;
        internal float GetDollyDragSensitivity() =>
            sensitivityPreset != null ? sensitivityPreset.DollyDragSensitivity : dollyDragSensitivity;
        internal float GetDollyScrollSensitivity() =>
            sensitivityPreset != null ? sensitivityPreset.DollyScrollSensitivity : dollyScrollSensitivity;
        internal float GetLookAroundSensitivity() =>
            sensitivityPreset != null ? sensitivityPreset.LookAroundSensitivity : lookAroundSensitivity;
        internal float GetFlyMoveSensitivity() =>
            sensitivityPreset != null ? sensitivityPreset.FlyMoveSensitivity : flyMoveSensitivity;
        internal float GetFlyBoostMultiplier() =>
            sensitivityPreset != null ? sensitivityPreset.FlyBoostMultiplier : flyBoostMultiplier;
        internal float GetFovSensitivity() =>
            sensitivityPreset != null ? sensitivityPreset.FovSensitivity : fovSensitivity;

        internal float MinPivotDistance => minPivotDistance;

        private void OnEnable()
        {
            _isActive = false;

            if (targetCamera == null)
            {
                Debug.LogWarning(
                    $"[{nameof(SceneViewStyleCameraController)}] targetCamera is not assigned. " +
                    "Input processing will be disabled until a camera is assigned.",
                    this);
                return;
            }

            InitializeState();
        }

        private void OnDisable()
        {
            _isActive = false;
            _inputReader = null;
            _lastTargetCamera = null;
        }

        private void OnValidate()
        {
            if (initialPivotDistance <= 0f)
            {
                Debug.LogWarning(
                    $"[{nameof(SceneViewStyleCameraController)}] initialPivotDistance must be greater than 0. " +
                    $"Reverting to previous valid value ({_lastValidInitialPivotDistance}).",
                    this);
                initialPivotDistance = _lastValidInitialPivotDistance;
            }
            else
            {
                _lastValidInitialPivotDistance = initialPivotDistance;
            }
        }

        private void Update()
        {
            if (targetCamera == null)
            {
                if (_isActive)
                {
                    _isActive = false;
                    _lastTargetCamera = null;
                }
                return;
            }

            if (targetCamera != _lastTargetCamera)
            {
                InitializeState();
            }

            if (!_isActive)
                return;

            var frame = _inputReader.ReadFrame();

            // Ctrl+R → 初期状態にリセット
            if (frame.isCtrlHeld && frame.isRPressed)
            {
                _cameraState = _initialCameraState;
                _currentFov = _initialFov;
                WriteCameraState();
                return;
            }

            bool isDragging = frame.isLeftButtonHeld || frame.isRightButtonHeld || frame.isMiddleButtonHeld;
            bool dragBlocked = frame.isDragBlockedByUI && isDragging;
            bool hasScrollInput = Mathf.Abs(frame.scrollDelta) > 0f;

            var state = _cameraState;

            if (!dragBlocked)
            {
                // Alt + left drag → Orbit
                if (frame.isAltHeld && frame.isLeftButtonHeld && !frame.isRightButtonHeld && !frame.isMiddleButtonHeld)
                {
                    state = OrbitHandler.Apply(state, frame.mouseDelta, GetOrbitSensitivity(), minPivotDistance);
                }
                // Middle drag (with or without Alt) → Pan
                else if (frame.isMiddleButtonHeld)
                {
                    state = PanHandler.Apply(state, frame.mouseDelta, GetPanSensitivity(), minPivotDistance);
                }
                // Alt + right drag → Dolly (drag-based)
                else if (frame.isAltHeld && frame.isRightButtonHeld)
                {
                    float dollyDelta = frame.mouseDelta.x + frame.mouseDelta.y;
                    state = DollyHandler.Apply(state, dollyDelta, GetDollyDragSensitivity(), minPivotDistance);
                }
                // Right drag without Alt → LookAround + FlyThrough
                else if (frame.isRightButtonHeld && !frame.isAltHeld)
                {
                    state = LookAroundHandler.Apply(state, frame.mouseDelta, GetLookAroundSensitivity(), minPivotDistance);
                    state = FlyThroughHandler.Apply(state, frame, GetFlyMoveSensitivity(), GetFlyBoostMultiplier(), minPivotDistance);
                }
            }

            // Shift + scroll → FoV (independent of drag)
            if (frame.isShiftHeld && hasScrollInput)
            {
                var result = FovHandler.Apply(
                    state, _currentFov, frame.scrollDelta, GetFovSensitivity(),
                    minPivotDistance, targetCamera.orthographic);
                state = result.newState;
                _currentFov = result.newFov;
            }
            // Scroll without Shift → Dolly (scroll-based, independent of drag)
            else if (!frame.isShiftHeld && hasScrollInput)
            {
                state = DollyHandler.Apply(state, frame.scrollDelta, GetDollyScrollSensitivity(), minPivotDistance);
            }

            _cameraState = state;

            WriteCameraState();
        }

        private void WriteCameraState()
        {
            targetCamera.transform.position = _cameraState.position;
            targetCamera.transform.rotation = _cameraState.rotation;
            targetCamera.fieldOfView = _currentFov;
        }

        private void InitializeState()
        {
            var t = targetCamera.transform;
            var forward = t.forward;
            var pivotPoint = t.position + forward * initialPivotDistance;

            _cameraState = new CameraState(
                t.position,
                t.rotation,
                pivotPoint,
                initialPivotDistance
            );

            _initialCameraState = _cameraState;
            _currentFov = targetCamera.fieldOfView;
            _initialFov = _currentFov;
            _inputReader = new InputReaderService();
            _lastTargetCamera = targetCamera;
            _isActive = true;
        }
    }
}
