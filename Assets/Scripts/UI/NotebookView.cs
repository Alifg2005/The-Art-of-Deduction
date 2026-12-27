using UnityEngine.UIElements;

namespace ArtOfDeduction
{
    /// <summary>The investigation notebook: evidence, testimony, and conclusions so far.</summary>
    public class NotebookView : UIPanel
    {
        readonly UIManager ui;
        readonly ScrollView left, right;
        readonly Button[] tabs = new Button[3];
        readonly Label counter;
        int tab;

        public NotebookView(VisualElement parent, UIManager ui) : base(parent, "dim notebook")
        {
            this.ui = ui;
            var book = UIBuild.Box("notebook__book", Root);
            var head = UIBuild.Box("notebook__head", book);
            UIBuild.Text("Case 001: The Missing Hour", "head-title", head);
            var strip = UIBuild.Box("row", head);
            string[] names = { "Evidence", "Testimony", "Conclusions" };
            for (int i = 0; i < 3; i++)
            {
                int n = i;
                tabs[i] = UIBuild.Button(names[i], () => { tab = n; Fill(); AudioManager.Play(Sfx.Paper, 0.6f); }, "tab", strip, "tab-" + i);
            }
            var pages = UIBuild.Box("notebook__pages", book);
            left = UIBuild.Scroll("paper notebook__page", pages);
            right = UIBuild.Scroll("paper notebook__page", pages);
            var foot = UIBuild.Box("notebook__foot", book);
            counter = UIBuild.Text("", "foot-text", foot);
            UIBuild.Button("Close", () => ui.CloseTopPanel(), "btn", foot, "notebook-close");
        }

        public void Open()
        {
            AudioManager.Play(Sfx.Paper);
            Fill();
            Show();
        }

        void Fill()
        {
            for (int i = 0; i < 3; i++) tabs[i].EnableInClassList("tab--on", i == tab);
            left.Clear();
            right.Clear();
            var gm = GameManager.Instance;
            counter.text = Loc.F("{0} of {1} pieces of evidence recorded", gm.State.EvidenceCount, gm.Database.evidence.Length);
            if (tab == 0) FillEvidence(gm);
            else if (tab == 1) FillTestimony(gm);
            else FillConclusions(gm);
        }

        void FillEvidence(GameManager gm)
        {
            UIBuild.Text("Evidence", "ink-title", left);
            EvidenceData first = null;
            foreach (var e in gm.Database.evidence)
            {
                if (!gm.State.HasEvidence(e.id)) continue;
                if (first == null) first = e;
                var item = UIBuild.Button("", () => FillDetail(e), "entry", left, "entry-" + e.id);
                UIBuild.Image(e.thumbnail, "entry__thumb", item);
                var col = UIBuild.Box("entry__col", item);
                col.pickingMode = PickingMode.Ignore;
                UIBuild.Text(e.displayName, "entry__name", col);
                UIBuild.Text(e.foundAt, "ink-small", col);
            }
            if (first == null) UIBuild.Text("Nothing recorded yet. Examine objects in the house and add them here.", "ink-body", left);
            else FillDetail(first);
        }

        void FillDetail(EvidenceData e)
        {
            right.Clear();
            UIBuild.Text(Loc.F("Found: {0}", Loc.T(e.foundAt)), "ink-small", right);
            UIBuild.Text(e.displayName, "ink-title", right);
            UIBuild.Text(e.description, "ink-lead", right);
            UIBuild.Text(e.inspectionText, "ink-body", right);
            foreach (var d in e.details) UIBuild.Text(Loc.F("<b>{0}.</b> {1}", Loc.T(d.label), Loc.T(d.text)), "ink-body", right);
            UIBuild.Button("Look at it again", () => ui.OpenInspection(e), "btn btn--ink", right, "notebook-inspect");
        }

        void FillTestimony(GameManager gm)
        {
            UIBuild.Text("Statements", "ink-title", left);
            UIBuild.Text("What they revealed", "ink-title", right);
            bool any = false, revealed = false;
            foreach (var s in gm.Database.suspects)
            {
                if (gm.State.HasStatement(s.id))
                {
                    any = true;
                    UIBuild.Text(Loc.F("{0}, {1}", Loc.T(s.displayName), Loc.T(s.role)), "entry__name", left);
                    UIBuild.Text(s.background, "ink-small", left);
                    UIBuild.Text((Loc.IsArabic ? "\u00AB" : "\u201C") + Loc.T(s.statement) + (Loc.IsArabic ? "\u00BB" : "\u201D"), "ink-quote", left);
                    for (int i = 0; i < s.questions.Length; i++)
                        if (gm.State.HasAsked(GameState.QuestionKey(s, i)) && !string.IsNullOrEmpty(s.questions[i].notebookLine))
                            UIBuild.Text("\u2022 " + Loc.T(s.questions[i].notebookLine), "ink-body", left);
                }
                if (gm.State.HasContradiction(s.id))
                {
                    revealed = true;
                    UIBuild.Text(s.displayName, "entry__name", right);
                    UIBuild.Text(s.revelation, "ink-body", right);
                }
            }
            if (!any) UIBuild.Text("You have not spoken to anyone yet.", "ink-body", left);
            if (!revealed) UIBuild.Text("When a statement does not fit the evidence, confront the person with the piece that contradicts it.", "ink-body", right);
        }

        void FillConclusions(GameManager gm)
        {
            UIBuild.Text("Conclusions", "ink-title", left);
            UIBuild.Text("Still open", "ink-title", right);
            int open = 0;
            foreach (var d in gm.Database.deductions)
            {
                if (gm.State.HasDeduction(d.id))
                {
                    UIBuild.Text(d.title, "entry__name", left);
                    UIBuild.Text(Loc.T(d.first.displayName) + " + " + Loc.T(d.second.displayName), "ink-small", left);
                    UIBuild.Text(d.explanation, "ink-body", left);
                }
                else { open++; UIBuild.Text("\u2022 " + Loc.T(d.question), "ink-body", right); }
            }
            if (gm.State.DeductionCount == 0) UIBuild.Text("None yet. Connect evidence on the deduction board.", "ink-body", left);
            if (open == 0) UIBuild.Text("Nothing. Present your conclusion from the deduction board.", "ink-body", right);
        }
    }
}
