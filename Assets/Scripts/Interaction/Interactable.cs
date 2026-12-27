using UnityEngine;

namespace ArtOfDeduction
{
    /// <summary>Anything the player can use with E.</summary>
    public abstract class Interactable : MonoBehaviour
    {
        [SerializeField] protected string prompt = "Examine";

        public virtual string Prompt => Loc.T(prompt);
        public virtual bool Available => isActiveAndEnabled;
        /// <summary>Small objects get a little help from the aim assist.</summary>
        public virtual bool AssistAim => false;
        public abstract void Interact();
    }
}
