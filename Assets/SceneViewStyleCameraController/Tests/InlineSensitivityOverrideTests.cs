using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace SceneViewStyleCameraController.Tests
{
    /// <summary>
    /// インライン感度のオーバーライド挙動を検証する。
    /// - Enable ON: Preset の有無にかかわらずインライン値を使用する
    /// - Enable OFF: Preset の値を使用する（Preset 未設定時はインライン値にフォールバック）
    /// - インライン値の変更は次の取得時に即時反映される（Play モード中の編集に相当）
    /// </summary>
    public class InlineSensitivityOverrideTests
    {
        private GameObject _gameObject;
        private SceneViewStyleCameraController _controller;
        private SensitivitySettings _preset;

        [SetUp]
        public void SetUp()
        {
            _gameObject = new GameObject("InlineSensitivityOverrideTests", typeof(Camera));
            _controller = _gameObject.AddComponent<SceneViewStyleCameraController>();
            _preset = ScriptableObject.CreateInstance<SensitivitySettings>();

            // Preset にインラインのデフォルト値と重ならない値を設定する
            var presetSo = new SerializedObject(_preset);
            presetSo.FindProperty("orbitSensitivity").floatValue = 11f;
            presetSo.FindProperty("panSensitivity").floatValue = 12f;
            presetSo.FindProperty("dollyDragSensitivity").floatValue = 13f;
            presetSo.FindProperty("dollyScrollSensitivity").floatValue = 14f;
            presetSo.FindProperty("lookAroundSensitivity").floatValue = 15f;
            presetSo.FindProperty("flyMoveSensitivity").floatValue = 16f;
            presetSo.FindProperty("flyBoostMultiplier").floatValue = 17f;
            presetSo.FindProperty("fovSensitivity").floatValue = 18f;
            presetSo.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_gameObject);
            Object.DestroyImmediate(_preset);
        }

        private void Configure(bool hasPreset, bool inlineEnabled)
        {
            var so = new SerializedObject(_controller);
            so.FindProperty("sensitivityPreset").objectReferenceValue = hasPreset ? _preset : null;
            so.FindProperty("inlineSensitivityEnabled").boolValue = inlineEnabled;
            so.FindProperty("orbitSensitivity").floatValue = 21f;
            so.FindProperty("panSensitivity").floatValue = 22f;
            so.FindProperty("dollyDragSensitivity").floatValue = 23f;
            so.FindProperty("dollyScrollSensitivity").floatValue = 24f;
            so.FindProperty("lookAroundSensitivity").floatValue = 25f;
            so.FindProperty("flyMoveSensitivity").floatValue = 26f;
            so.FindProperty("flyBoostMultiplier").floatValue = 27f;
            so.FindProperty("fovSensitivity").floatValue = 28f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private void AssertAllSensitivities(float baseValue, string context)
        {
            Assert.AreEqual(baseValue + 0f, _controller.GetOrbitSensitivity(), $"{context}: Orbit");
            Assert.AreEqual(baseValue + 1f, _controller.GetPanSensitivity(), $"{context}: Pan");
            Assert.AreEqual(baseValue + 2f, _controller.GetDollyDragSensitivity(), $"{context}: DollyDrag");
            Assert.AreEqual(baseValue + 3f, _controller.GetDollyScrollSensitivity(), $"{context}: DollyScroll");
            Assert.AreEqual(baseValue + 4f, _controller.GetLookAroundSensitivity(), $"{context}: LookAround");
            Assert.AreEqual(baseValue + 5f, _controller.GetFlyMoveSensitivity(), $"{context}: FlyMove");
            Assert.AreEqual(baseValue + 6f, _controller.GetFlyBoostMultiplier(), $"{context}: FlyBoost");
            Assert.AreEqual(baseValue + 7f, _controller.GetFovSensitivity(), $"{context}: Fov");
        }

        [Test]
        public void PresetSet_InlineDisabled_UsesPresetValues()
        {
            Configure(hasPreset: true, inlineEnabled: false);
            AssertAllSensitivities(11f, "Preset + inline disabled");
        }

        [Test]
        public void PresetSet_InlineEnabled_UsesInlineValues()
        {
            Configure(hasPreset: true, inlineEnabled: true);
            AssertAllSensitivities(21f, "Preset + inline enabled");
        }

        [Test]
        public void NoPreset_InlineDisabled_FallsBackToInlineValues()
        {
            Configure(hasPreset: false, inlineEnabled: false);
            AssertAllSensitivities(21f, "No preset + inline disabled");
        }

        [Test]
        public void NoPreset_InlineEnabled_UsesInlineValues()
        {
            Configure(hasPreset: false, inlineEnabled: true);
            AssertAllSensitivities(21f, "No preset + inline enabled");
        }

        [Test]
        public void InlineValueChange_WhileEnabled_ReflectedImmediately()
        {
            Configure(hasPreset: true, inlineEnabled: true);
            Assert.AreEqual(21f, _controller.GetOrbitSensitivity());

            // Play モード中の Inspector 編集に相当する変更が次の取得で即時反映されること
            var so = new SerializedObject(_controller);
            so.FindProperty("orbitSensitivity").floatValue = 42f;
            so.ApplyModifiedPropertiesWithoutUndo();

            Assert.AreEqual(42f, _controller.GetOrbitSensitivity(),
                "Inline sensitivity change must be reflected immediately");
        }

        [Test]
        public void InlineEnabledToggle_ReflectedImmediately()
        {
            Configure(hasPreset: true, inlineEnabled: false);
            Assert.AreEqual(11f, _controller.GetOrbitSensitivity());

            var so = new SerializedObject(_controller);
            so.FindProperty("inlineSensitivityEnabled").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();

            Assert.AreEqual(21f, _controller.GetOrbitSensitivity(),
                "Enabling inline sensitivity must switch to inline values immediately");
        }
    }
}
