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
            if (!s.HasEvidence("letter")) return Loc.F("Search the study: hearth, desk, floor and window ({0} of 4)", study);
            if (!s.HasFlag(GameState.FlagArchiveKey)) return "The letter mentions an archive. Ask Thomas Reed for the key";
            if (archive < 3) return Loc.F("Search the archive across the hall ({0} of 3)", archive);
            if (study < 4) return Loc.F("Something in the study is still unrecorded ({0} of 4)", study);
            if (s.DeductionCount < db.deductions.Length) return Loc.F("Connect the evidence on the deduction board [B] ({0} of {1})", s.DeductionCount, db.deductions.Length);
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
