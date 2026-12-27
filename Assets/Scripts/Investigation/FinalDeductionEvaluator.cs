using System;
using System.Collections.Generic;

namespace ArtOfDeduction
{
    public class FinalAnswer
    {
        public string explanation;
        public string culprit;
        public readonly Dictionary<string, string> proofs = new Dictionary<string, string>();
    }

    public class Verdict
    {
        public bool correct;
        public readonly List<string> flaws = new List<string>();
    }

    /// <summary>Checks the reasoning: the account, the person, and what each exhibit is meant to prove.</summary>
    public static class FinalDeductionEvaluator
    {
        public static bool IsUnlocked(CaseDatabase db, GameState state)
        {
            if (state.EvidenceCount < db.evidenceNeededForConclusion) return false;
            foreach (var d in db.deductions)
                if (!state.HasDeduction(d.id)) return false;
            return true;
        }

        public static Verdict Evaluate(CaseDatabase db, GameState state, FinalAnswer answer)
        {
            var v = new Verdict();
            if (answer.explanation != db.correctExplanation)
                v.flaws.Add(Why(db.explanations, answer.explanation, "You gave no account of what happened."));
            if (answer.culprit != db.correctCulprit)
                v.flaws.Add(Why(db.culprits, answer.culprit, "You named nobody."));
            foreach (var slot in db.proofSlots)
            {
                answer.proofs.TryGetValue(slot.id, out var chosen);
                bool ok = !string.IsNullOrEmpty(chosen) && state.HasEvidence(chosen) && Array.IndexOf(slot.accepted, chosen) >= 0;
                if (!ok) v.flaws.Add(slot.whyNot);
            }
            v.correct = v.flaws.Count == 0;
            return v;
        }

        static string Why(CaseDatabase.Option[] options, string id, string fallback)
        {
            var o = Array.Find(options, x => x.id == id);
            return o == null ? fallback : o.whyNot;
        }
    }
}
