using System.Collections;
using UnityEngine;

namespace ArtOfDeduction
{
    public class DoorInteractable : Interactable
    {
        [SerializeField] float openAngle = 95f;
        [SerializeField] float seconds = 0.9f;
        [Tooltip("Story flag needed to open this door. Empty means it is unlocked.")]
        [SerializeField] string requiredFlag;
        [SerializeField] string roomName = "door";
        [SerializeField, TextArea] string lockedText;

        Quaternion closed;
        Collider[] colliders;
        bool open, moving;

        public bool IsOpen => open;

        void Awake()
        {
            closed = transform.localRotation;
            colliders = GetComponentsInChildren<Collider>();
        }

        bool Locked => !string.IsNullOrEmpty(requiredFlag) && !(GameSession.State != null && GameSession.State.HasFlag(requiredFlag));

        public override bool Available => base.Available && !moving;
        public override string Prompt => Locked ? "Try the " + roomName + " door" : (open ? "Close" : "Open") + " the " + roomName + " door";

        public override void Interact()
        {
            if (Locked)
            {
                AudioManager.Play(Sfx.DoorClose, 0.4f);
                UIManager.Instance.Hud.ShowThought(lockedText);
                return;
            }
            StartCoroutine(Swing(!open));
        }

        IEnumerator Swing(bool toOpen)
        {
            moving = true;
            // The leaf must not trap or shove the player while it moves.
            foreach (var c in colliders) c.enabled = false;
            AudioManager.Play(toOpen ? Sfx.DoorOpen : Sfx.DoorClose);
            Quaternion from = transform.localRotation;
            Quaternion to = toOpen ? closed * Quaternion.Euler(0f, openAngle, 0f) : closed;
            for (float t = 0f; t < 1f; t += Time.deltaTime / seconds)
            {
                transform.localRotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0f, 1f, t));
                yield return null;
            }
            transform.localRotation = to;
            open = toOpen;
            foreach (var c in colliders) c.enabled = true;
            moving = false;
        }
    }
}
