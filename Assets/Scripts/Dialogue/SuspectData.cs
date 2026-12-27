using System;
using UnityEngine;

namespace ArtOfDeduction
{
    [CreateAssetMenu(menuName = "Art of Deduction/Suspect")]
    public class SuspectData : ScriptableObject
    {
        [Serializable]
        public class Question
        {
            public string prompt;
            [TextArea(3, 8)] public string response;
            [Tooltip("Evidence id that unlocks this question. Empty means always available.")]
            public string requiredEvidence;
            [Tooltip("Optional line copied into the notebook when asked.")]
            public string notebookLine;
            [Tooltip("Optional story flag set when asked.")]
            public string setsFlag;
        }

        public string id;
        public string displayName;
        public string role;
        [TextArea] public string background;
        [TextArea(3, 8)] public string introduction;
        [TextArea(2, 6)] public string returnGreeting;
        [TextArea] public string statement;
        public Question[] questions = Array.Empty<Question>();

        [Header("Contradiction")]
        public string contradictingEvidence;
        [TextArea(3, 10)] public string contradictionResponse;
        [TextArea] public string revelation;
        [TextArea] public string[] neutralResponses = Array.Empty<string>();
        [TextArea] public string afterContradiction;
    }
}
