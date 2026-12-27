using System;
using System.Collections.Generic;

namespace ArtOfDeduction
{
    /// <summary>The investigation so far. All progress goes through here, so saving is one call.</summary>
    public class GameState
    {
        public const string FlagArchiveKey = "archive_key";
        public const string FlagIntroSeen = "intro_seen";
        public const string FlagWatchSceneSeen = "watch_scene_seen";
        public const string FlagConclusionAnnounced = "conclusion_announced";

        public SaveData Data { get; }
        public event Action Changed;

        public GameState(SaveData data = null) { Data = data ?? new SaveData(); }

        public int EvidenceCount => Data.evidence.Count;
        public int DeductionCount => Data.deductions.Count;
        public int ContradictionCount => Data.contradictions.Count;

        public bool HasEvidence(string id) => Data.evidence.Contains(id);
        public bool HasDeduction(string id) => Data.deductions.Contains(id);
        public bool HasContradiction(string suspectId) => Data.contradictions.Contains(suspectId);
        public bool HasStatement(string suspectId) => Data.statements.Contains(suspectId);
        public bool HasAsked(string key) => Data.askedQuestions.Contains(key);
        public bool HasFlag(string flag) => Data.flags.Contains(flag);

        /// <returns>False when it was already collected, so duplicates are impossible.</returns>
        public bool AddEvidence(string id) => Add(Data.evidence, id);
        public bool AddDeduction(string id) => Add(Data.deductions, id);
        public bool AddContradiction(string suspectId) => Add(Data.contradictions, suspectId);
        public bool AddStatement(string suspectId) => Add(Data.statements, suspectId);
        public bool AddAsked(string key) => Add(Data.askedQuestions, key);
        public bool SetFlag(string flag) => Add(Data.flags, flag);

        public static string QuestionKey(SuspectData s, int index) => s.id + ":" + index;

        bool Add(List<string> list, string value)
        {
            if (string.IsNullOrEmpty(value) || list.Contains(value)) return false;
            list.Add(value);
            Changed?.Invoke();
            return true;
        }
    }

    /// <summary>Carries the current investigation between the menu and the mansion.</summary>
    public static class GameSession
    {
        public static GameState State;
        public const string MenuScene = "MainMenu";
        public const string MansionScene = "BlackwoodMansion";

        public static void StartNew() { State = new GameState(); }

        public static bool TryContinue()
        {
            var data = SaveSystem.Read();
            if (data == null) return false;
            State = new GameState(data);
            return true;
        }
    }
}
