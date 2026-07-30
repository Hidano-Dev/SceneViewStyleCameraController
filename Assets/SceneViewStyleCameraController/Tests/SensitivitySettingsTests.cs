using NUnit.Framework;
using UnityEngine;

namespace SceneViewStyleCameraController.Tests
{
    public class SensitivitySettingsTests
    {
        private SensitivitySettings CreateInstance()
        {
            return ScriptableObject.CreateInstance<SensitivitySettings>();
        }

        [Test]
        public void DefaultValues_MatchSceneViewDefaults()
        {
            var settings = CreateInstance();

            Assert.AreEqual(0.3f, settings.OrbitSensitivity);
            Assert.AreEqual(0.001f, settings.PanSensitivity);
            Assert.AreEqual(0.005f, settings.DollyDragSensitivity);
            Assert.AreEqual(0.1f, settings.DollyScrollSensitivity);
            Assert.AreEqual(0.3f, settings.LookAroundSensitivity);
            Assert.AreEqual(5.0f, settings.FlyMoveSensitivity);
            Assert.AreEqual(5.0f, settings.FlyBoostMultiplier);
            Assert.AreEqual(2.0f, settings.FovSensitivity);

            Object.DestroyImmediate(settings);
        }

        [Test]
        public void AllEightSensitivityFields_AreExposed()
        {
            var settings = CreateInstance();

            // 8 操作系の感度倍率フィールドがすべて公開プロパティとして存在すること
            Assert.IsNotNull(settings.OrbitSensitivity.GetType());
            Assert.IsNotNull(settings.PanSensitivity.GetType());
            Assert.IsNotNull(settings.DollyDragSensitivity.GetType());
            Assert.IsNotNull(settings.DollyScrollSensitivity.GetType());
            Assert.IsNotNull(settings.LookAroundSensitivity.GetType());
            Assert.IsNotNull(settings.FlyMoveSensitivity.GetType());
            Assert.IsNotNull(settings.FlyBoostMultiplier.GetType());
            Assert.IsNotNull(settings.FovSensitivity.GetType());

            Object.DestroyImmediate(settings);
        }

        [Test]
        public void OnValidate_ClampsNegativeValuesToZero()
        {
            var settings = CreateInstance();

            // SerializedObject を使って負値を直接設定し OnValidate の挙動を検証する
            var so = new UnityEditor.SerializedObject(settings);
            so.FindProperty("orbitSensitivity").floatValue = -1f;
            so.FindProperty("panSensitivity").floatValue = -0.5f;
            so.FindProperty("dollyDragSensitivity").floatValue = -10f;
            so.FindProperty("dollyScrollSensitivity").floatValue = -2f;
            so.FindProperty("lookAroundSensitivity").floatValue = -3f;
            so.FindProperty("flyMoveSensitivity").floatValue = -100f;
            so.FindProperty("flyBoostMultiplier").floatValue = -5f;
            so.FindProperty("fovSensitivity").floatValue = -1f;
            so.ApplyModifiedPropertiesWithoutUndo();

            // OnValidate を呼び出す（インスペクタ変更時に Unity が呼ぶメソッド）
            var method = typeof(SensitivitySettings).GetMethod("OnValidate",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Assert.IsNotNull(method, "OnValidate method should exist");
            method.Invoke(settings, null);

            Assert.AreEqual(0f, settings.OrbitSensitivity);
            Assert.AreEqual(0f, settings.PanSensitivity);
            Assert.AreEqual(0f, settings.DollyDragSensitivity);
            Assert.AreEqual(0f, settings.DollyScrollSensitivity);
            Assert.AreEqual(0f, settings.LookAroundSensitivity);
            Assert.AreEqual(0f, settings.FlyMoveSensitivity);
            Assert.AreEqual(0f, settings.FlyBoostMultiplier);
            Assert.AreEqual(0f, settings.FovSensitivity);

            Object.DestroyImmediate(settings);
        }

        [Test]
        public void OnValidate_KeepsPositiveValuesUnchanged()
        {
            var settings = CreateInstance();

            // 正値はそのまま保持されること
            var so = new UnityEditor.SerializedObject(settings);
            so.FindProperty("orbitSensitivity").floatValue = 1.5f;
            so.FindProperty("panSensitivity").floatValue = 0.01f;
            so.ApplyModifiedPropertiesWithoutUndo();

            var method = typeof(SensitivitySettings).GetMethod("OnValidate",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            method.Invoke(settings, null);

            Assert.AreEqual(1.5f, settings.OrbitSensitivity);
            Assert.AreEqual(0.01f, settings.PanSensitivity);

            Object.DestroyImmediate(settings);
        }

        [Test]
        public void OnValidate_ClampsZeroToZero()
        {
            var settings = CreateInstance();

            var so = new UnityEditor.SerializedObject(settings);
            so.FindProperty("orbitSensitivity").floatValue = 0f;
            so.ApplyModifiedPropertiesWithoutUndo();

            var method = typeof(SensitivitySettings).GetMethod("OnValidate",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            method.Invoke(settings, null);

            // 0 はそのまま 0（クランプ済み）
            Assert.AreEqual(0f, settings.OrbitSensitivity);

            Object.DestroyImmediate(settings);
        }

        [Test]
        public void IsScriptableObject()
        {
            var settings = CreateInstance();

            Assert.IsInstanceOf<ScriptableObject>(settings);

            Object.DestroyImmediate(settings);
        }

        [Test]
        public void CreateAssetMenu_AttributeExists()
        {
            var attr = System.Attribute.GetCustomAttribute(
                typeof(SensitivitySettings),
                typeof(CreateAssetMenuAttribute)) as CreateAssetMenuAttribute;

            Assert.IsNotNull(attr, "CreateAssetMenu attribute should be present");
            Assert.AreEqual("SceneViewCamera/SensitivitySettings", attr.menuName);
        }
    }
}
