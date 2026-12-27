using UnityEngine;

namespace ArtOfDeduction
{
    /// <summary>Casts from the camera, keeps the prompt in step, and fires E.</summary>
    public class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] Camera viewCamera;
        [SerializeField] float reach = 2.7f;
        [SerializeField] float assistRadius = 0.09f;

        public Interactable Current { get; private set; }
        public bool ControlEnabled { get; set; }

        static readonly RaycastHit[] Hits = new RaycastHit[16];

        void Update()
        {
            var ui = UIManager.Instance;
            Interactable found = ControlEnabled ? Find() : null;
            if (found != Current)
            {
                Current = found;
                if (ui != null) ui.Hud.SetPrompt(found == null ? null : found.Prompt);
            }
            else if (found != null && ui != null) ui.Hud.SetPrompt(found.Prompt);

            if (Current != null && GameInput.Shared.Interact) Current.Interact();
        }

        /// <summary>Nearest solid thing on the ray, ignoring the player's own collider.</summary>
        bool Nearest(Ray ray, out RaycastHit nearest)
        {
            nearest = default;
            bool any = false;
            int n = Physics.RaycastNonAlloc(ray, Hits, reach, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                if (Hits[i].collider.transform.IsChildOf(transform)) continue;
                if (!any || Hits[i].distance < nearest.distance) { nearest = Hits[i]; any = true; }
            }
            return any;
        }

        Interactable Find()
        {
            var ray = new Ray(viewCamera.transform.position, viewCamera.transform.forward);
            bool any = Nearest(ray, out var hit);
            if (any)
            {
                var direct = hit.collider.GetComponentInParent<Interactable>();
                if (direct != null && direct.Available) return direct;
            }
            // A thin sphere makes small props forgiving to aim at, without reaching through walls.
            float limit = any ? hit.distance + 0.12f : reach;
            int n = Physics.SphereCastNonAlloc(ray, assistRadius, Hits, limit, ~0, QueryTriggerInteraction.Ignore);
            Interactable best = null;
            float bestAngle = 999f;
            for (int i = 0; i < n; i++)
            {
                var c = Hits[i].collider.GetComponentInParent<Interactable>();
                if (c == null || !c.Available || !c.AssistAim) continue;
                float angle = Vector3.Angle(ray.direction, Hits[i].collider.bounds.center - ray.origin);
                if (angle < bestAngle) { bestAngle = angle; best = c; }
            }
            return best;
        }

        /// <summary>What the view ray touches, for the automated playtest.</summary>
        public string DescribeAim()
        {
            var ray = new Ray(viewCamera.transform.position, viewCamera.transform.forward);
            var text = new System.Text.StringBuilder("from " + ray.origin + " along " + ray.direction + ":");
            foreach (var h in Physics.RaycastAll(ray, reach, ~0, QueryTriggerInteraction.Ignore))
                text.Append(" " + h.collider.name + "@" + h.distance.ToString("0.00"));
            return text.ToString();
        }
    }
}
