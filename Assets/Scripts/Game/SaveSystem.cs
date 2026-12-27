using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace ArtOfDeduction
{
    [Serializable]
    public class SaveData
    {
        public int version = 1;
        public string caseId = "case_001";
        public List<string> evidence = new List<string>();
        public List<string> deductions = new List<string>();
        public List<string> contradictions = new List<string>();
        public List<string> statements = new List<string>();
        public List<string> askedQuestions = new List<string>();
        public List<string> flags = new List<string>();
        public bool hasPosition;
        public Vector3 position;
        public float yaw;
        public float playSeconds;
        public string ending = "";
    }

    /// <summary>One JSON file in the user's persistent data folder.</summary>
    public static class SaveSystem
    {
        /// <summary>The automated playtest points this at its own file so it never touches a real save.</summary>
        public static string FileName = "investigation.json";

        public static string FilePath => Path.Combine(Application.persistentDataPath, FileName);
        public static bool Exists => File.Exists(FilePath);

        public static void Write(SaveData data)
        {
            try
            {
                string temp = FilePath + ".tmp";
                File.WriteAllText(temp, JsonUtility.ToJson(data, true));
                if (File.Exists(FilePath)) File.Delete(FilePath);
                File.Move(temp, FilePath);
            }
            catch (Exception e)
            {
                Debug.LogWarning("Could not write the save file: " + e.Message);
            }
        }

        public static SaveData Read()
        {
            if (!Exists) return null;
            try
            {
                var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
                return data != null && data.version == 1 ? data : null;
            }
            catch (Exception e)
            {
                Debug.LogWarning("The save file could not be read: " + e.Message);
                return null;
            }
        }

        public static void Delete()
        {
            try { if (Exists) File.Delete(FilePath); }
            catch (Exception e) { Debug.LogWarning("Could not delete the save file: " + e.Message); }
        }
    }
}
