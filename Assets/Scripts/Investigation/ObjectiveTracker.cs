namespace ArtOfDeduction
{
    /// <summary>Turns the current state into one line of direction.</summary>
    public static class ObjectiveTracker
    {
        static readonly string[] StudyIds = { "letter", "watch", "cup", "latch" };
        static readonly string[] ArchiveIds = { "record", "ink", "photo" };

        public static string Current(CaseDatabase db, GameState s)
        {
            if (FinalDeductionEvaluator.IsUnlocked(db, s)) return "Present your conclusion from the deduction board [B]";
            if (s.EvidenceCount == 0 && !s.HasStatement("thomas")) return "Speak to Thomas Reed, then look around the hall";
            if (!s.HasEvidence("statement")) return "Read the witness statement on the hall table";
            int study = Count(s, StudyIds), archive = Count(s, ArchiveIds);
            if (!s.HasEvidence("letter")) return "Search the study: hearth, desk, floor and window (" + study + " of 4)";
            if (!s.HasFlag(GameState.FlagArchiveKey)) return "The letter mentions an archive. Ask Thomas Reed for the key";
            if (archive < 3) return "Search the archive across the hall (" + archive + " of 3)";
            if (study < 4) return "Something in the study is still unrecorded (" + study + " of 4)";
            if (s.DeductionCount < db.deductions.Length) return "Connect the evidence on the deduction board [B] (" + s.DeductionCount + " of " + db.deductions.Length + ")";
            return "Review the case";
        }

        static int Count(GameState s, string[] ids)
        {
            int n = 0;
            foreach (var id in ids) if (s.HasEvidence(id)) n++;
            return n;
        }
    }
}
