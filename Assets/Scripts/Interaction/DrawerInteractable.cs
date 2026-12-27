using System.Collections;
using UnityEngine;

namespace ArtOfDeduction
{
    public class DrawerInteractable : Interactable
    {
        [SerializeField] Vector3 openOffset = new Vector3(0f, 0f, 0.42f);
        [SerializeField] float seconds = 0.6f;
        Vector3 closed;
        bool open, moving;

        public bool IsOpen => open;
        public override bool Available => base.Available && !moving;
        public override string Prompt => Loc.T(open ? "Close drawer" : "Open drawer");

        void Awake() { closed = transform.localPosition; }

        public override void Interact() => StartCoroutine(Slide(!open));

        IEnumerator Slide(bool toOpen)
        {
            moving = true;
            if (!toOpen) open = false;
            AudioManager.Play(Sfx.Drawer);
            Vector3 from = transform.localPosition;
            Vector3 to = toOpen ? closed + transform.localRotation * openOffset : closed;
            for (float t = 0f; t < 1f; t += Time.deltaTime / seconds)
            {
                transform.localPosition = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t));
                yield return null;
            }
            transform.localPosition = to;
            open = toOpen;
            moving = false;
        }
    }
}
