using System;
using UnityEngine;

namespace ArtOfDeduction
{
    /// <summary>One piece of physical evidence. Collection state lives in <see cref="GameState"/>, never in the asset.</summary>
    [CreateAssetMenu(menuName = "Art of Deduction/Evidence")]
    public class EvidenceData : ScriptableObject
    {
        [Serializable]
        public class Detail
        {
            public string label;
            [TextArea] public string text;
        }

        public string id;
        public string displayName;
        public string caseId = "case_001";
        public string foundAt;
        [TextArea] public string description;
        [TextArea] public string inspectionText;
        public Detail[] details = Array.Empty<Detail>();
        public Texture2D thumbnail;
        public GameObject inspectionModel;
        [Tooltip("Euler rotation that shows the model's best side to the inspection camera.")]
        public Vector3 inspectionRotation;
    }
}
