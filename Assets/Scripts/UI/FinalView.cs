using System.Collections.Generic;
using UnityEngine.UIElements;

namespace ArtOfDeduction
{
    /// <summary>The conclusion: what happened, who did it, and which exhibit proves each point.</summary>
    public class FinalView : UIPanel
    {
        readonly VisualElement accounts, people, proofs;
        readonly Button submit;
        FinalAnswer answer = new FinalAnswer();

        public FinalView(VisualElement parent, UIManager ui) : base(parent, "dim final")
        {
            var frame = UIBuild.Box("final__frame", Root);
            UIBuild.Text("Your conclusion", "head-title head-title--big", frame);
            UIBuild.Text("State your case. Every part must hold, and each exhibit must prove the point beside it.", "side-text", frame);
            var cols = UIBuild.Box("final__cols", frame);
            accounts = Column(cols, "What happened?", "final__col final__col--wide");
            people = Column(cols, "Who is responsible?", "final__col");
            proofs = Column(cols, "What proves it?", "final__col final__col--wide");
            var row = UIBuild.Box("row row--end", frame);
            UIBuild.Button("Not yet", () => ui.CloseTopPanel(), "btn", row, "final-cancel");
            submit = UIBuild.Button("Close the case", () => GameManager.Instance.SubmitConclusion(answer), "btn btn--seal", row, "final-submit");
        }

        static VisualElement Column(VisualElement parent, string title, string classes)
        {
            var c = UIBuild.Box(classes, parent);
            UIBuild.Text(title, "final__title", c);
            return UIBuild.Scroll("final__scroll", c).contentContainer;
        }

        public void Open()
        {
            answer = new FinalAnswer();
            Fill();
            Show();
        }

        void Fill()
        {
            var gm = GameManager.Instance;
            accounts.Clear();
            foreach (var o in gm.Database.explanations)
                UIBuild.Button(o.text, () => { answer.explanation = o.id; Fill(); }, answer.explanation == o.id ? "choice choice--on" : "choice", accounts, "account-" + o.id);
            people.Clear();
            foreach (var o in gm.Database.culprits)
                UIBuild.Button(o.text, () => { answer.culprit = o.id; Fill(); }, answer.culprit == o.id ? "choice choice--on" : "choice", people, "person-" + o.id);
            proofs.Clear();
            foreach (var slot in gm.Database.proofSlots)
            {
                var box = UIBuild.Box("proof", proofs);
                UIBuild.Text(slot.question, "proof__question", box);
                var grid = UIBuild.Box("proof__grid", box);
                answer.proofs.TryGetValue(slot.id, out var chosen);
                foreach (var e in gm.Database.evidence)
                {
                    if (!gm.State.HasEvidence(e.id)) continue;
                    string id = e.id, sid = slot.id;
                    var b = UIBuild.Button("", () => { answer.proofs[sid] = id; Fill(); }, chosen == id ? "exhibit exhibit--on" : "exhibit", grid, "proof-" + sid + "-" + id);
                    UIBuild.Image(e.thumbnail, "exhibit__thumb", b);
                }
                UIBuild.Text(chosen == null ? "No exhibit chosen" : gm.Database.FindEvidence(chosen).displayName, "proof__chosen", box);
            }
            submit.SetEnabled(answer.explanation != null && answer.culprit != null && answer.proofs.Count == gm.Database.proofSlots.Length);
        }
    }
}
