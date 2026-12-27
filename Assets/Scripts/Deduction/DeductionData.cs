using UnityEngine;

namespace ArtOfDeduction
{
    /// <summary>A predefined link between two pieces of evidence.</summary>
    [CreateAssetMenu(menuName = "Art of Deduction/Deduction")]
    public class DeductionData : ScriptableObject
    {
        public string id;
        public string title;
        public EvidenceData first;
        public EvidenceData second;
        [TextArea] public string question;
        [TextArea] public string explanation;
        [Tooltip("Deductions that must be made before this one makes sense.")]
        public DeductionData[] requires = new DeductionData[0];
        [TextArea] public string notReadyText;

        public bool Matches(string a, string b) =>
            (first.id == a && second.id == b) || (first.id == b && second.id == a);
    }
}
