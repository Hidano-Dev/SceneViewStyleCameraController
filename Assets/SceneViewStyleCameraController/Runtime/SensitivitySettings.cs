using UnityEngine;

namespace SceneViewStyleCameraController
{
    [CreateAssetMenu(fileName = "SensitivitySettings", menuName = "SceneViewCamera/SensitivitySettings")]
    public class SensitivitySettings : ScriptableObject
    {
        [SerializeField] private float orbitSensitivity = 0.3f;
        [SerializeField] private float panSensitivity = 0.001f;
        [SerializeField] private float dollyDragSensitivity = 0.005f;
        [SerializeField] private float dollyScrollSensitivity = 0.1f;
        [SerializeField] private float lookAroundSensitivity = 0.3f;
        [SerializeField] private float flyMoveSensitivity = 5.0f;
        [SerializeField] private float flyBoostMultiplier = 5.0f;
        [SerializeField] private float fovSensitivity = 2.0f;

        public float OrbitSensitivity => orbitSensitivity;
        public float PanSensitivity => panSensitivity;
        public float DollyDragSensitivity => dollyDragSensitivity;
        public float DollyScrollSensitivity => dollyScrollSensitivity;
        public float LookAroundSensitivity => lookAroundSensitivity;
        public float FlyMoveSensitivity => flyMoveSensitivity;
        public float FlyBoostMultiplier => flyBoostMultiplier;
        public float FovSensitivity => fovSensitivity;

        private void OnValidate()
        {
            orbitSensitivity = Mathf.Max(0f, orbitSensitivity);
            panSensitivity = Mathf.Max(0f, panSensitivity);
            dollyDragSensitivity = Mathf.Max(0f, dollyDragSensitivity);
            dollyScrollSensitivity = Mathf.Max(0f, dollyScrollSensitivity);
            lookAroundSensitivity = Mathf.Max(0f, lookAroundSensitivity);
            flyMoveSensitivity = Mathf.Max(0f, flyMoveSensitivity);
            flyBoostMultiplier = Mathf.Max(0f, flyBoostMultiplier);
            fovSensitivity = Mathf.Max(0f, fovSensitivity);
        }
    }
}
