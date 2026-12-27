using UnityEngine;
using UnityEngine.UIElements;

namespace ArtOfDeduction
{
    /// <summary>Close look at one piece of evidence: a turnable model, its text, and its details.</summary>
    public class InspectionView : UIPanel
    {
        readonly UIManager ui;
        readonly VisualElement viewport, details;
        readonly Label found, title, description, inspection, detailText;
        readonly Button collect;
        EvidenceData current;
        bool dragging;

        public EvidenceData Current => current;

        public InspectionView(VisualElement parent, UIManager ui) : base(parent, "dim inspection")
        {
            this.ui = ui;
            var frame = UIBuild.Box("inspection__frame", Root);
            viewport = UIBuild.Box("inspection__viewport", frame);
            UIBuild.Text("Drag to turn", "inspection__hint", viewport);
            viewport.RegisterCallback<PointerDownEvent>(e => { dragging = true; viewport.CapturePointer(e.pointerId); });
            viewport.RegisterCallback<PointerUpEvent>(e => { dragging = false; viewport.ReleasePointer(e.pointerId); });
            viewport.RegisterCallback<PointerMoveEvent>(e => { if (dragging) GameManager.Instance.Stage.Drag(e.deltaPosition); });

            var side = UIBuild.Box("paper inspection__side", frame);
            var scroll = UIBuild.Scroll("inspection__scroll", side);
            found = UIBuild.Text("", "ink-small", scroll);
            title = UIBuild.Text("", "ink-title", scroll);
            description = UIBuild.Text("", "ink-lead", scroll);
            inspection = UIBuild.Text("", "ink-body", scroll);
            details = UIBuild.Box("inspection__details", scroll);
            detailText = UIBuild.Text("", "ink-note", scroll);
            var row = UIBuild.Box("row row--end", side);
            UIBuild.Button("Close", () => ui.CloseTopPanel(), "btn btn--ink", row, "inspect-close");
            collect = UIBuild.Button("Add to notebook", Collect, "btn btn--seal", row, "inspect-collect");
        }

        public void Open(EvidenceData e)
        {
            current = e;
            found.text = Loc.F("Case 001   |   Found: {0}", Loc.T(e.foundAt));
            title.text = Loc.T(e.displayName);
            description.text = Loc.T(e.description);
            inspection.text = Loc.T(e.inspectionText);
            detailText.text = "";
            detailText.style.display = DisplayStyle.None;
            details.Clear();
            for (int i = 0; i < e.details.Length; i++)
            {
                var d = e.details[i];
                Button b = null;
                b = UIBuild.Button(d.label, () =>
                {
                    detailText.text = Loc.T(d.text);
                    detailText.style.display = DisplayStyle.Flex;
                    AudioManager.Play(Sfx.Paper, 0.6f);
                    foreach (var c in details.Children()) c.RemoveFromClassList("detail--on");
                    b.AddToClassList("detail--on");
                }, "detail", details, "detail-" + i);
            }
            var stage = GameManager.Instance.Stage;
            stage.Show(e);
            viewport.style.backgroundImage = new StyleBackground(Background.FromRenderTexture(stage.Texture));
            RefreshCollect();
            Show();
        }

        void Collect()
        {
            GameManager.Instance.CollectEvidence(current);
            RefreshCollect();
        }

        void RefreshCollect()
        {
            bool have = GameManager.Instance.State.HasEvidence(current.id);
            collect.text = Loc.T(have ? "In your notebook" : "Add to notebook");
            collect.SetEnabled(!have);
        }

        public override void Hide()
        {
            if (IsOpen && GameManager.Instance != null) GameManager.Instance.Stage.Clear();
            base.Hide();
        }
    }
}
