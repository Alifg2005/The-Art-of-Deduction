using System;
using UnityEngine;

namespace ArtOfDeduction
{
    /// <summary>Everything the game needs to know about one case.</summary>
    [CreateAssetMenu(menuName = "Art of Deduction/Case Database")]
    public class CaseDatabase : ScriptableObject
    {
        [Serializable]
        public class NearMiss
        {
            public string first;
            public string second;
            [TextArea] public string text;
        }

        [Serializable]
        public class Option
        {
            public string id;
            [TextArea] public string text;
            [TextArea] public string whyNot;
        }

        [Serializable]
        public class ProofSlot
        {
            public string id;
            public string question;
            public string[] accepted;
            [TextArea] public string whyNot;
        }

        public string caseId = "case_001";
        public string caseTitle = "The Missing Hour";
        public EvidenceData[] evidence;
        public DeductionData[] deductions;
        public SuspectData[] suspects;
        public NearMiss[] nearMisses;

        [Header("Final deduction")]
        public int evidenceNeededForConclusion = 6;
        public Option[] explanations;
        public string correctExplanation;
        public Option[] culprits;
        public string correctCulprit;
        public ProofSlot[] proofSlots;

        public EvidenceData FindEvidence(string id) => Array.Find(evidence, e => e.id == id);
        public SuspectData FindSuspect(string id) => Array.Find(suspects, s => s.id == id);
    }
}
