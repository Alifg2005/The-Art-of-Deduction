using UnityEngine;

namespace ArtOfDeduction
{
    /// <summary>A soft light near the camera that only comes up during interviews, so faces can be read. The view also moves in a little.</summary>
    [RequireComponent(typeof(Light))]
    public class ConversationLight : MonoBehaviour
    {
        [SerializeField] float peak = 0.9f;
        [SerializeField] float framing = 0.56f;
        Light source;
        float normalView, interviewView = 45f, blend;

        void Awake() { source = GetComponent<Light>(); }

        void Update()
        {
            var ui = UIManager.Instance;
            bool on = ui != null && ui.Dialogue != null && ui.Dialogue.IsOpen;
            source.intensity = Mathf.MoveTowards(source.intensity, on ? peak : 0f, peak * 2.5f * Time.deltaTime);
            source.enabled = source.intensity > 0.001f;

            var player = GameManager.Instance != null ? GameManager.Instance.Player : null;
            if (player == null) return;
            var view = player.ViewCamera;
            if (normalView <= 0f) normalView = view.fieldOfView;
            if (on && ui.Speaker != null)
            {
                // Same size of head and shoulders, whatever the distance.
                float d = Vector3.Distance(view.transform.position, ui.Speaker.HeadPosition);
                interviewView = Mathf.Clamp(2f * Mathf.Atan(framing / Mathf.Max(d, 0.5f)) * Mathf.Rad2Deg, 30f, normalView);
            }
            blend = Mathf.MoveTowards(blend, on ? 1f : 0f, Time.deltaTime / 0.5f);
            view.fieldOfView = Mathf.Lerp(normalView, interviewView, Mathf.SmoothStep(0f, 1f, blend));
        }
    }
}
