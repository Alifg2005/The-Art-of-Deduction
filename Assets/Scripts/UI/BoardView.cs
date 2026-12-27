using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace ArtOfDeduction
{
    /// <summary>The deduction board: pick two exhibits and tie them together.</summary>
    public class BoardView : UIPanel
    {
        readonly VisualElement cork, threads, list;
        readonly Label feedbackTitle, feedback, pair;
        readonly VisualElement feedbackBox;
        readonly Button connect, conclude;
        readonly Dictionary<string, Button> cards = new Dictionary<string, Button>();
        readonly List<string> selected = new List<string>();
        static readonly float[] Tilt = { -2.2f, 1.4f, -0.8f, 2.4f, 1.8f, -1.6f, 0.9f, -2.0f };

        public BoardView(VisualElement parent, UIManager ui) : base(parent, "dim board")
        {
            var frame = UIBuild.Box("board__frame", Root);
            cork = UIBuild.Box("board__cork", frame);
            threads = UIBuild.Box("board__threads");
            threads.pickingMode = PickingMode.Ignore;
            threads.generateVisualContent += DrawThreads;

            var side = UIBuild.Box("board__side", frame);
            UIBuild.Text("Deduction board", "head-title", side);
            UIBuild.Text("Choose two exhibits. Connect them if one changes the meaning of the other.", "side-text", side);
            pair = UIBuild.Text("", "board__pair", side);
            var row = UIBuild.Box("row", side);
            connect = UIBuild.Button("Connect", Connect, "btn btn--seal btn--grow", row, "board-connect");
            UIBuild.Button("Clear", () => { selected.Clear(); Refresh(); }, "btn", row, "board-clear");
            feedbackBox = UIBuild.Box("feedback", side);
            feedbackTitle = UIBuild.Text("", "feedback__title", feedbackBox);
            feedback = UIBuild.Text("", "feedback__text", feedbackBox);
            var scroll = UIBuild.Scroll("board__list", side);
            list = scroll.contentContainer;
            conclude = UIBuild.Button("Present your conclusion", ui.OpenFinal, "btn btn--seal", side, "board-conclude");
            UIBuild.Button("Close", () => ui.CloseTopPanel(), "btn", side, "board-close");
        }

        public void Open()
        {
            selected.Clear();
            SetFeedback(null, null, null);
            Build();
            Refresh();
            AudioManager.Play(Sfx.Paper);
            Show();
        }

        void Build()
        {
            cork.Clear();
            cards.Clear();
            var gm = GameManager.Instance;
            for (int i = 0; i < gm.Database.evidence.Length; i++)
            {
                var e = gm.Database.evidence[i];
                bool have = gm.State.HasEvidence(e.id);
                string id = e.id;
                var c = UIBuild.Button("", () => Toggle(id), have ? "note" : "note note--empty", cork, "card-" + id);
                c.style.rotate = new Rotate(Tilt[i % Tilt.Length]);
                UIBuild.Box("note__pin", c).pickingMode = PickingMode.Ignore;
                if (have)
                {
                    UIBuild.Image(e.thumbnail, "note__thumb", c);
                    UIBuild.Text(e.displayName, "note__name", c);
                    cards[id] = c;
                }
                else
                {
                    UIBuild.Text("Not found", "note__missing", c);
                    c.SetEnabled(false);
                }
            }
            cork.Add(threads);
        }

        void Toggle(string id)
        {
            if (!selected.Remove(id))
            {
                if (selected.Count == 2) selected.RemoveAt(0);
                selected.Add(id);
            }
            SetFeedback(null, null, null);
            Refresh();
        }

        void Connect()
        {
            if (selected.Count != 2) return;
            var gm = GameManager.Instance;
            var r = DeductionEvaluator.Connect(gm.Database, gm.State, selected[0], selected[1]);
            if (r.outcome == ConnectionOutcome.Correct)
            {
                AudioManager.Play(Sfx.Success);
                SetFeedback(r.deduction.title, r.message, "feedback--good");
                selected.Clear();
            }
            else
            {
                AudioManager.Play(Sfx.Fail, 0.8f);
                string title = r.outcome == ConnectionOutcome.NotReady ? "Not yet" : r.outcome == ConnectionOutcome.AlreadyKnown ? "Already known" : "No link";
                SetFeedback(title, r.message, "feedback--miss");
            }
            Refresh();
        }

        void SetFeedback(string title, string text, string style)
        {
            feedbackBox.style.display = title == null ? DisplayStyle.None : DisplayStyle.Flex;
            feedbackTitle.text = Loc.T(title) ?? "";
            feedback.text = Loc.T(text) ?? "";
            feedbackBox.RemoveFromClassList("feedback--good");
            feedbackBox.RemoveFromClassList("feedback--miss");
            if (style != null) feedbackBox.AddToClassList(style);
        }

        void Refresh()
        {
            var gm = GameManager.Instance;
            foreach (var kv in cards) kv.Value.EnableInClassList("note--selected", selected.Contains(kv.Key));
            string Name(int i) => i < selected.Count ? Loc.T(gm.Database.FindEvidence(selected[i]).displayName) : "...";
            pair.text = Name(0) + "  +  " + Name(1);
            connect.SetEnabled(selected.Count == 2);
            list.Clear();
            foreach (var d in gm.Database.deductions)
            {
                bool done = gm.State.HasDeduction(d.id);
                var item = UIBuild.Box(done ? "ded ded--done" : "ded", list);
                UIBuild.Text(done ? d.title : d.question, "ded__title", item);
                UIBuild.Text(done ? Loc.T(d.first.displayName) + " + " + Loc.T(d.second.displayName) : "Open question", "ded__text", item);
            }
            bool ready = FinalDeductionEvaluator.IsUnlocked(gm.Database, gm.State);
            conclude.SetEnabled(ready);
            conclude.text = ready ? Loc.T("Present your conclusion") : Loc.F("Conclusion: {0} of {1} deductions, {2} of {3} exhibits", gm.State.DeductionCount, gm.Database.deductions.Length,
                Mathf.Min(gm.State.EvidenceCount, gm.Database.evidenceNeededForConclusion), gm.Database.evidenceNeededForConclusion);
            threads.MarkDirtyRepaint();
        }

        void DrawThreads(MeshGenerationContext ctx)
        {
            if (GameManager.Instance == null) return;
            var gm = GameManager.Instance;
            var p = ctx.painter2D;
            foreach (var d in gm.Database.deductions)
                if (gm.State.HasDeduction(d.id)) Thread(p, d.first.id, d.second.id, new Color(0.62f, 0.14f, 0.12f, 0.95f), 4f);
            if (selected.Count == 2) Thread(p, selected[0], selected[1], new Color(0.82f, 0.66f, 0.38f, 0.8f), 2.5f);
        }

        void Thread(Painter2D p, string a, string b, Color color, float width)
        {
            if (!cards.TryGetValue(a, out var ca) || !cards.TryGetValue(b, out var cb)) return;
            Vector2 A = threads.WorldToLocal(ca.LocalToWorld(new Vector2(ca.layout.width * 0.5f, 10f)));
            Vector2 B = threads.WorldToLocal(cb.LocalToWorld(new Vector2(cb.layout.width * 0.5f, 10f)));
            Vector2 mid = (A + B) * 0.5f + new Vector2(0f, 26f);
            p.lineWidth = width;
            p.lineCap = LineCap.Round;
            p.strokeColor = color;
            p.BeginPath();
            p.MoveTo(A);
            p.QuadraticCurveTo(mid, B);
            p.Stroke();
        }
    }
}
