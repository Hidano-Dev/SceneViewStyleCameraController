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
        private InputReaderService _inputReader;
        private bool _isActive;
        private float _lastValidInitialPivotDistance = 10f;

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

            _inputReader = new InputReaderService();
            _isActive = true;
        }
    }
}
