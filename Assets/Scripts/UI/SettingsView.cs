using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace ArtOfDeduction
{
    /// <summary>Settings, shared by the main menu and the pause menu.</summary>
    public class SettingsView : UIPanel
    {
        readonly Label volumeValue, sensitivityValue, resolutionValue, qualityValue, windowValue, languageValue;
        readonly Slider volume, sensitivity;
        List<Vector2Int> sizes;
        int sizeIndex;
        bool fullscreen;

        public SettingsView(VisualElement parent, Action close) : base(parent, "dim settings")
        {
            var frame = UIBuild.Box("settings__frame", Root);
            UIBuild.Text("Settings", "head-title head-title--big", frame);
            languageValue = StepRow(frame, "Language", "language", d => Loc.Toggle());
            volume = SliderRow(frame, "Master volume", 0f, 1f, out volumeValue, v => { GameSettings.MasterVolume = v; });
            sensitivity = SliderRow(frame, "Mouse sensitivity", 0.2f, 3f, out sensitivityValue, v => { GameSettings.MouseSensitivity = v; });
            qualityValue = StepRow(frame, "Graphics quality", "quality", d => { GameSettings.Quality = Mathf.Clamp(GameSettings.Quality + d, 0, QualitySettings.names.Length - 1); });
            resolutionValue = StepRow(frame, "Resolution", "resolution", d => { sizeIndex = Mathf.Clamp(sizeIndex + d, 0, sizes.Count - 1); GameSettings.SetResolution(sizes[sizeIndex], fullscreen); });
            windowValue = StepRow(frame, "Display", "display", d => { fullscreen = !fullscreen; GameSettings.SetResolution(sizes[sizeIndex], fullscreen); });
            var row = UIBuild.Box("row row--end", frame);
            UIBuild.Button("Done", () => { PlayerPrefs.Save(); close(); }, "btn btn--seal", row, "settings-done");
        }

        Slider SliderRow(VisualElement parent, string label, float min, float max, out Label value, Action<float> apply)
        {
            var row = UIBuild.Box("setting", parent);
            UIBuild.Text(label, "setting__label", row);
            var s = new Slider(min, max) { focusable = false };
            s.AddToClassList("setting__slider");
            s.inverted = Loc.IsArabic;
            row.Add(s);
            value = UIBuild.Text("", "setting__value", row);
            s.RegisterValueChangedCallback(e => { apply(e.newValue); Refresh(); });
            return s;
        }

        Label StepRow(VisualElement parent, string label, string id, Action<int> step)
        {
            var row = UIBuild.Box("setting", parent);
            UIBuild.Text(label, "setting__label", row);
            var box = UIBuild.Box("stepper", row);
            UIBuild.Button("<", () => { step(-1); Refresh(); }, "stepper__btn", box, id + "-down");
            var v = UIBuild.Text("", "stepper__value", box);
            UIBuild.Button(">", () => { step(1); Refresh(); }, "stepper__btn", box, id + "-up");
            return v;
        }

        public void Open()
        {
            sizes = GameSettings.Resolutions();
            sizeIndex = Mathf.Max(0, sizes.IndexOf(new Vector2Int(Screen.width, Screen.height)));
            fullscreen = Screen.fullScreen;
            volume.SetValueWithoutNotify(GameSettings.MasterVolume);
            sensitivity.SetValueWithoutNotify(GameSettings.MouseSensitivity);
            Refresh();
            Show();
        }

        void Refresh()
        {
            volumeValue.text = Mathf.RoundToInt(GameSettings.MasterVolume * 100f) + "%";
            sensitivityValue.text = GameSettings.MouseSensitivity.ToString("0.0");
            qualityValue.text = Loc.T(QualitySettings.names[GameSettings.Quality]);
            languageValue.text = Loc.IsArabic ? "\u0627\u0644\u0639\u0631\u0628\u064A\u0629" : "English";
            resolutionValue.text = Loc.Ltr(sizes[sizeIndex].x + " x " + sizes[sizeIndex].y);
            windowValue.text = Loc.T(fullscreen ? "Full screen" : "Window");
        }
    }
}
