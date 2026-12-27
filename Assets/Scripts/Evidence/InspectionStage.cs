using UnityEngine;

namespace ArtOfDeduction
{
    /// <summary>A small studio far from the house. It films the evidence model for the inspection screen.</summary>
    public class InspectionStage : MonoBehaviour
    {
        [SerializeField] Camera stageCamera;
        [SerializeField] Transform pivot;
        [SerializeField] int textureSize = 1024;

        RenderTexture texture;
        GameObject model;
        Vector2 spin;
        float idle;
        Quaternion baseRotation;

        public RenderTexture Texture
        {
            get
            {
                if (texture == null)
                {
                    texture = new RenderTexture(textureSize, textureSize, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4, name = "InspectionStage" };
                    stageCamera.targetTexture = texture;
                }
                return texture;
            }
        }

        void Awake()
        {
            stageCamera.enabled = false;
            stageCamera.transform.localPosition = new Vector3(0f, 0f, -1.95f);
            stageCamera.backgroundColor = new Color(0.060f, 0.050f, 0.043f);
        }

        public void Show(EvidenceData e)
        {
            Clear();
            if (e.inspectionModel == null) return;
            pivot.localRotation = Quaternion.identity;
            model = Instantiate(e.inspectionModel, pivot);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            LocalizedPapers.Refresh(model);
            foreach (var c in model.GetComponentsInChildren<Collider>()) Destroy(c);
            foreach (var i in model.GetComponentsInChildren<Interactable>()) Destroy(i);
            var bounds = new Bounds();
            bool first = true;
            foreach (var r in model.GetComponentsInChildren<Renderer>())
            {
                if (first) { bounds = r.bounds; first = false; } else bounds.Encapsulate(r.bounds);
            }
            float size = Mathf.Max(bounds.size.magnitude, 0.001f);
            float scale = 1f / size;
            model.transform.localScale = Vector3.one * scale;
            model.transform.localPosition = -(bounds.center - pivot.position) * scale;
            baseRotation = Quaternion.Euler(e.inspectionRotation);
            spin = Vector2.zero;
            idle = 0f;
            _ = Texture;
            stageCamera.enabled = true;
            Apply();
        }

        /// <summary>Turns the model by a drag in screen pixels.</summary>
        public void Drag(Vector2 delta)
        {
            idle = -3f;
            spin.x -= delta.x * 0.4f;
            spin.y = Mathf.Clamp(spin.y - delta.y * 0.4f, -80f, 80f);
        }

        void LateUpdate()
        {
            if (model == null) return;
            idle += Time.unscaledDeltaTime;
            Apply();
        }

        void Apply()
        {
            float sway = idle > 0f ? Mathf.Sin(idle * 0.7f) * 7f * Mathf.Clamp01(idle) : 0f;
            pivot.localRotation = Quaternion.Euler(spin.y, 0f, 0f) * Quaternion.Euler(0f, spin.x + sway, 0f) * baseRotation;
        }

        public void Clear()
        {
            if (model != null) Destroy(model);
            model = null;
            stageCamera.enabled = false;
        }

        void OnDestroy() { if (texture != null) texture.Release(); }
    }
}
