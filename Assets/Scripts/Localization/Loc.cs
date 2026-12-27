using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace ArtOfDeduction
{
    public enum GameLanguage { English, Arabic }

    /// <summary>
    /// Finds the text of the chosen language. The English line is the key, so the case files, the scenes and the
    /// game rules stay exactly as they are, and a line without a translation still reads correctly in English.
    /// </summary>
    public static class Loc
    {
        [Serializable] class Entry { public string en; public string ar; }
        [Serializable] class Table { public Entry[] entries; }

        const string PrefsKey = "aod.language";
        const string ArabicFile = "Localization/ar";
        const string ArabicClass = "lang-ar";
        const char LeftToRightMark = '\u200E';

        static Dictionary<string, string> arabic;
        static GameLanguage language;
        static bool loaded;

        /// <summary>Raised after the language has changed. Screens rebuild themselves.</summary>
        public static event Action Changed;

        /// <summary>English lines that were shown in Arabic mode without a translation. The playtest expects none.</summary>
        public static readonly HashSet<string> Missing = new HashSet<string>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay()
        {
            arabic = null;
            loaded = false;
            Changed = null;
            Missing.Clear();
        }

        public static GameLanguage Language
        {
            get
            {
                if (!loaded)
                {
                    language = PlayerPrefs.GetString(PrefsKey, "en") == "ar" ? GameLanguage.Arabic : GameLanguage.English;
                    loaded = true;
                }
                return language;
            }
            set
            {
                if (value == Language) return;
                language = value;
                PlayerPrefs.SetString(PrefsKey, value == GameLanguage.Arabic ? "ar" : "en");
                PlayerPrefs.Save();
                Changed?.Invoke();
            }
        }

        public static bool IsArabic => Language == GameLanguage.Arabic;

        public static void Toggle() => Language = IsArabic ? GameLanguage.English : GameLanguage.Arabic;

        /// <summary>The line in the chosen language.</summary>
        public static string T(string english)
        {
            if (string.IsNullOrEmpty(english) || !IsArabic) return english;
            if (arabic == null) Load();
            if (arabic.TryGetValue(english, out var text)) return text;
            if (NeedsTranslation(english)) Missing.Add(english);
            return english;
        }

        /// <summary>A line with values in it, such as "{0} of {1}".</summary>
        public static string F(string english, params object[] values) => string.Format(T(english), values);

        /// <summary>Keeps something like "1920 x 1080" in its normal order inside Arabic text.</summary>
        public static string Ltr(string text) => IsArabic ? LeftToRightMark + text + LeftToRightMark : text;

        /// <summary>Gives a screen the direction, font and mirrored layout of the chosen language.</summary>
        public static void Apply(VisualElement root)
        {
            root.EnableInClassList(ArabicClass, IsArabic);
            root.languageDirection = IsArabic ? LanguageDirection.RTL : LanguageDirection.Inherit;
        }

        static void Load()
        {
            arabic = new Dictionary<string, string>();
            var file = Resources.Load<TextAsset>(ArabicFile);
            if (file == null) { Debug.LogError("The Arabic text file is missing: Resources/" + ArabicFile + ".json"); return; }
            foreach (var e in JsonUtility.FromJson<Table>(file.text).entries) arabic[e.en] = e.ar;
        }

        /// <summary>Key names, numbers and text that is already Arabic are fine as they are.</summary>
        static bool NeedsTranslation(string s)
        {
            int letters = 0;
            foreach (char c in s)
            {
                if (c >= '\u0600' && c <= '\u06FF') return false;
                if (c >= 'a' && c <= 'z') letters++;
            }
            return letters > 2 && s != "Shift" && s != "Tab" && s != "Esc" && s != "Space" && s != "English";
        }
    }
}
