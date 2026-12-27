using UnityEngine;

namespace ArtOfDeduction
{
    /// <summary>A suspect standing in the house. Breathes, and turns a little toward whoever is near.</summary>
    public class SuspectInteractable : Interactable
    {
        [SerializeField] SuspectData suspect;
        [SerializeField] Transform model;
        [SerializeField] float turnLimit = 55f;
        [SerializeField] float headHeight = 1.6f;

        float homeYaw, phase;

        public SuspectData Suspect => suspect;
        public Vector3 HeadPosition => transform.position + Vector3.up * headHeight;
        public override string Prompt => Loc.F("Talk to {0}", Loc.T(suspect.displayName));

        void Awake()
        {
            homeYaw = transform.eulerAngles.y;
            phase = Random.value * 6f;
        }

        void Update()
        {
            float target = homeYaw;
            var player = GameManager.Instance != null ? GameManager.Instance.Player : null;
            if (player != null)
            {
                Vector3 d = player.transform.position - transform.position; d.y = 0f;
                if (d.magnitude < 3.2f && d.sqrMagnitude > 0.01f)
                {
                    float want = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                    target = homeYaw + Mathf.Clamp(Mathf.DeltaAngle(homeYaw, want), -turnLimit, turnLimit);
                }
            }
            float yaw = Mathf.LerpAngle(transform.eulerAngles.y, target, 1.8f * Time.deltaTime);
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            if (model == null) return;
            float b = Mathf.Sin(Time.time * 1.5f + phase);
            model.localScale = new Vector3(1f, 1f + b * 0.0022f, 1f + b * 0.006f);
            model.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 0.45f + phase) * 0.45f);
        }

        public override void Interact() => UIManager.Instance.OpenDialogue(this);
    }
}
