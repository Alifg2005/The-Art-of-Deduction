namespace ArtOfDeduction
{
    public enum ConnectionOutcome { Correct, AlreadyKnown, NotReady, Incorrect }

    public struct ConnectionResult
    {
        public ConnectionOutcome outcome;
        public DeductionData deduction;
        public string message;
    }

    /// <summary>Pure rules for the deduction board. No UI in here.</summary>
    public static class DeductionEvaluator
    {
        public const string DefaultMiss = "Both facts may be true, but one does not explain the other.";

        public static ConnectionResult Connect(CaseDatabase db, GameState state, string a, string b)
        {
            foreach (var d in db.deductions)
            {
                if (!d.Matches(a, b)) continue;
                if (state.HasDeduction(d.id))
                    return new ConnectionResult { outcome = ConnectionOutcome.AlreadyKnown, deduction = d, message = "You have already drawn this conclusion." };
                foreach (var r in d.requires)
                    if (!state.HasDeduction(r.id))
                        return new ConnectionResult { outcome = ConnectionOutcome.NotReady, deduction = d, message = d.notReadyText };
                state.AddDeduction(d.id);
                return new ConnectionResult { outcome = ConnectionOutcome.Correct, deduction = d, message = d.explanation };
            }
            foreach (var h in db.nearMisses)
                if ((h.first == a && h.second == b) || (h.first == b && h.second == a))
                    return new ConnectionResult { outcome = ConnectionOutcome.Incorrect, message = h.text };
            return new ConnectionResult { outcome = ConnectionOutcome.Incorrect, message = DefaultMiss };
        }
    }
}
