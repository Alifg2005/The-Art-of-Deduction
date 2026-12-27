using UnityEngine;

namespace ArtOfDeduction
{
    /// <summary>Scenery with a remark. Not evidence, though some remarks are worth remembering.</summary>
    public class ExamineInteractable : Interactable
    {
        [SerializeField, TextArea] string[] remarks = new string[0];
        [SerializeField] Sfx sound = Sfx.Inspect;
        int next;

        public override void Interact()
        {
            if (remarks.Length == 0) return;
            AudioManager.Play(sound, 0.7f);
            UIManager.Instance.Hud.ShowThought(remarks[next]);
            next = Mathf.Min(next + 1, remarks.Length - 1);
        }
    }
}
