using UnityEngine;
using UnityEngine.UIElements;

namespace ArtOfDeduction
{
    public class EndingView : UIPanel
    {
        readonly Label kicker, title;
        readonly VisualElement body, buttons;

        public EndingView(VisualElement parent) : base(parent, "ending")
        {
            var page = UIBuild.Box("paper ending__page", Root);
            kicker = UIBuild.Text("", "ink-small", page);
            title = UIBuild.Text("", "ink-title ink-title--big", page);
            body = UIBuild.Scroll("ending__body", page).contentContainer;
            buttons = UIBuild.Box("row row--end", page);
        }

        public void Open(Verdict v)
        {
            body.Clear();
            buttons.Clear();
            var gm = GameManager.Instance;
            var s = gm.State;
            if (v.correct)
            {
                kicker.text = Loc.T("Case 001: solved");
                title.text = Loc.T("The missing hour");
                Line("Arthur Vale had been selling what the folios recorded. When Edward Blackwood found Folio 27 gone, he arranged to settle the matter at ten.");
                Line("Vale brought the coffee himself, with a sleeping draught in it. While Blackwood slept, he moved the study clock forward one hour. At ten it struck eleven. Vale called good night to a man who could not answer, let Thomas Reed see him out, and came back by the archive door.");
                Line("The watch fell as he moved Blackwood, and stopped at 10:02. The scratched latch was for the police to find. An hour later Vale was at the telegraph office, exactly on time for an alibi that began at the wrong eleven.");
                Line(s.HasContradiction("elena")
                    ? "Elena Cross remembered the rest of the letter: the old pump-house, below the garden. The constables broke the lock before dawn. Edward Blackwood was cold, furious, and alive."
                    : "The constables searched the grounds until dawn and broke open the old pump-house below the garden. Edward Blackwood was cold, furious, and alive.");
            }
            else
            {
                kicker.text = Loc.T("Case 001: unresolved");
                title.text = Loc.T("The case stays open");
                Line("The inspector hears you out, then closes his notebook. Your account does not hold together, and he will not make an arrest on it. Edward Blackwood is still missing.");
                Line("<b>Where it failed</b>");
                foreach (var f in v.flaws) Line("\u2022 " + Loc.T(f));
            }
            int minutes = Mathf.Max(1, Mathf.RoundToInt(s.Data.playSeconds / 60f));
            UIBuild.Text(Loc.F("Evidence {0} of {1}     Deductions {2} of {3}     Contradictions {4} of {5}     Time {6} min", s.EvidenceCount, gm.Database.evidence.Length,
                s.DeductionCount, gm.Database.deductions.Length, s.ContradictionCount, gm.Database.suspects.Length, minutes), "ending__score", body);
            if (!v.correct) UIBuild.Button("Look again", gm.ReopenCase, "btn btn--ink", buttons, "ending-reopen");
            UIBuild.Button("Main menu", gm.ReturnToMenu, "btn btn--seal", buttons, "ending-menu");
            Show();
        }

        void Line(string text) => UIBuild.Text(text, "ink-body ink-body--big", body);
    }
}
