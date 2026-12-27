using System;
using System.Collections.Generic;
using UnityEngine;

namespace ArtOfDeduction
{
    /// <summary>Player preferences, stored with PlayerPrefs.</summary>
    public static class GameSettings
    {
        public static event Action Changed;

        public static float MasterVolume
        {
            get => PlayerPrefs.GetFloat("aod.volume", 0.8f);
            set { PlayerPrefs.SetFloat("aod.volume", Mathf.Clamp01(value)); ApplyAudio(); Changed?.Invoke(); }
        }

        public static float MouseSensitivity
        {
            get => PlayerPrefs.GetFloat("aod.sensitivity", 1f);
            set { PlayerPrefs.SetFloat("aod.sensitivity", Mathf.Clamp(value, 0.2f, 3f)); Changed?.Invoke(); }
        }

        public static int Quality
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt("aod.quality", QualitySettings.names.Length - 1), 0, QualitySettings.names.Length - 1);
            set { PlayerPrefs.SetInt("aod.quality", value); QualitySettings.SetQualityLevel(Quality, true); Changed?.Invoke(); }
        }

        public static void ApplyAudio() => AudioListener.volume = MasterVolume;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void ApplyAll()
        {
            ApplyAudio();
            if (QualitySettings.GetQualityLevel() != Quality) QualitySettings.SetQualityLevel(Quality, true);
        }

        /// <summary>Distinct sizes, largest last.</summary>
        public static List<Vector2Int> Resolutions()
        {
            var list = new List<Vector2Int>();
            foreach (var r in Screen.resolutions)
            {
                var v = new Vector2Int(r.width, r.height);
                if (v.x >= 1024 && !list.Contains(v)) list.Add(v);
            }
            var now = new Vector2Int(Screen.width, Screen.height);
            if (!list.Contains(now)) list.Add(now);
            list.Sort((a, b) => (a.x * a.y).CompareTo(b.x * b.y));
            return list;
        }

        public static void SetResolution(Vector2Int size, bool fullscreen) =>
            Screen.SetResolution(size.x, size.y, fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
    }
}
