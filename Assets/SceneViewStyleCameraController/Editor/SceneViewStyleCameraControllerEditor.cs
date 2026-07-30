using UnityEditor;
using UnityEngine;

namespace SceneViewStyleCameraController.Editor
{
    [CustomEditor(typeof(SceneViewStyleCameraController))]
    [CanEditMultipleObjects]
    public class SceneViewStyleCameraControllerEditor : UnityEditor.Editor
    {
        private static readonly string[] InlineSensitivityProperties =
        {
            "orbitSensitivity",
            "panSensitivity",
            "dollyDragSensitivity",
            "dollyScrollSensitivity",
            "lookAroundSensitivity",
            "flyMoveSensitivity",
            "flyBoostMultiplier",
            "fovSensitivity",
        };

        private static readonly string[] ExcludedProperties;

        static SceneViewStyleCameraControllerEditor()
        {
            ExcludedProperties = new string[InlineSensitivityProperties.Length + 2];
            ExcludedProperties[0] = "m_Script";
            ExcludedProperties[1] = "inlineSensitivityEnabled";
            InlineSensitivityProperties.CopyTo(ExcludedProperties, 2);
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            using (new EditorGUI.DisabledScope(true))
            {
                EditorGUILayout.PropertyField(serializedObject.FindProperty("m_Script"));
            }

            DrawPropertiesExcluding(serializedObject, ExcludedProperties);

            var enabledProperty = serializedObject.FindProperty("inlineSensitivityEnabled");
            EditorGUILayout.PropertyField(enabledProperty, new GUIContent(
                "Enable",
                "有効にすると Preset の有無にかかわらずインライン感度値を使用する。" +
                "無効時は Preset の値を使用する（Preset 未設定時はインライン値にフォールバック）。"));

            // Enable が OFF の間はインライン値の編集を受け付けない
            using (new EditorGUI.DisabledScope(!enabledProperty.boolValue))
            {
                foreach (var propertyName in InlineSensitivityProperties)
                {
                    EditorGUILayout.PropertyField(serializedObject.FindProperty(propertyName));
                }
            }

            var presetProperty = serializedObject.FindProperty("sensitivityPreset");
            var preset = presetProperty.objectReferenceValue as SensitivitySettings;

            using (new EditorGUI.DisabledScope(preset == null || presetProperty.hasMultipleDifferentValues))
            {
                if (GUILayout.Button(new GUIContent(
                        "Copy From Preset",
                        "Sensitivity Preset の各感度値をインライン側へコピーする（Preset 設定時のみ有効）")))
                {
                    CopyPresetToInline(preset);
                }
            }

            serializedObject.ApplyModifiedProperties();
        }

        private void CopyPresetToInline(SensitivitySettings preset)
        {
            serializedObject.FindProperty("orbitSensitivity").floatValue = preset.OrbitSensitivity;
            serializedObject.FindProperty("panSensitivity").floatValue = preset.PanSensitivity;
            serializedObject.FindProperty("dollyDragSensitivity").floatValue = preset.DollyDragSensitivity;
            serializedObject.FindProperty("dollyScrollSensitivity").floatValue = preset.DollyScrollSensitivity;
            serializedObject.FindProperty("lookAroundSensitivity").floatValue = preset.LookAroundSensitivity;
            serializedObject.FindProperty("flyMoveSensitivity").floatValue = preset.FlyMoveSensitivity;
            serializedObject.FindProperty("flyBoostMultiplier").floatValue = preset.FlyBoostMultiplier;
            serializedObject.FindProperty("fovSensitivity").floatValue = preset.FovSensitivity;
        }
    }
}
