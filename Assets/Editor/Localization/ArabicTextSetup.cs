using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ArtOfDeduction.EditorTools
{
    /// <summary>
    /// Arabic letters are only joined when the project allows UI Toolkit's Advanced Text Generator.
    /// This turns that one project setting on when the project opens, and stops a build that would ship without it.
    /// </summary>
    public class ArabicTextSetup : IPreprocessBuildWithReport
    {
        const string Manual = "Open Edit > Project Settings > UI Toolkit and tick 'Enable Advanced Text Generator'. Arabic letters stay disconnected without it.";

        public int callbackOrder => 0;

        [InitializeOnLoadMethod]
        static void OnLoad() => EditorApplication.delayCall += () => { if (IsOn() == false) TurnOn(); };

        [MenuItem("Deduction/Dev/Check Arabic Text Setting")]
        static void Report()
        {
            bool? on = IsOn();
            if (on == true) Debug.Log("AOD Arabic text: the Advanced Text Generator is on.");
            else if (on == false) TurnOn();
            else Debug.LogWarning("AOD Arabic text: this Unity version hides the setting from scripts. " + Manual);
        }

        public void OnPreprocessBuild(BuildReport report)
        {
            if (IsOn() == false) throw new BuildFailedException("AOD Arabic text: " + Manual);
        }

        static Type SettingsType()
        {
            foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
            {
                var t = a.GetType("UnityEditor.UIElements.UIToolkitProjectSettings");
                if (t != null) return t;
            }
            return null;
        }

        static PropertyInfo Setting() => SettingsType()?.GetProperty("enableAdvancedText", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);

        /// <summary>Null when the setting cannot be read.</summary>
        static bool? IsOn()
        {
            try { return Setting()?.GetValue(null) as bool?; }
            catch (Exception) { return null; }
        }

        static void TurnOn()
        {
            try { Setting().SetValue(null, true); }
            catch (Exception e) { Debug.LogWarning("AOD Arabic text: " + e.Message); }
            if (IsOn() == true) Debug.Log("AOD Arabic text: the Advanced Text Generator has been turned on for this project.");
            else Debug.LogWarning("AOD Arabic text: " + Manual);
        }
    }
}
