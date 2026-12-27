using UnityEngine;

namespace ArtOfDeduction
{
    /// <summary>A physical clue. It can be examined freely and collected once.</summary>
    public class EvidenceInteractable : Interactable
    {
        [SerializeField] EvidenceData evidence;
        [Tooltip("Fixtures such as the window latch stay in place after being recorded.")]
        [SerializeField] bool staysInWorld;
        [SerializeField] DrawerInteractable insideDrawer;

        public EvidenceData Evidence => evidence;
        public override bool AssistAim => true;
        public override bool Available => base.Available && (insideDrawer == null || insideDrawer.IsOpen);

        public override string Prompt =>
            GameSession.State != null && GameSession.State.HasEvidence(evidence.id) ? Loc.T(prompt) + "  " + Loc.T("(recorded)") : Loc.T(prompt);

        public override void Interact()
        {
            AudioManager.Play(Sfx.Inspect);
            UIManager.Instance.OpenInspection(evidence);
        }

        /// <summary>Called when evidence is collected and again after loading a save.</summary>
        public void Refresh(GameState state)
        {
            if (!staysInWorld && state.HasEvidence(evidence.id)) gameObject.SetActive(false);
        }
    }
}
