using UnityEngine;

namespace ArtOfDeduction
{
    public enum Sfx
    {
        Paper, Inspect, Collect, UiClick, UiHover, Success, Fail, Contradiction,
        DoorOpen, DoorClose, Drawer, Chime, Thunder
    }

    /// <summary>Clip table. Any entry may be empty; the game stays silent there instead of failing.</summary>
    [CreateAssetMenu(menuName = "Art of Deduction/Audio Library")]
    public class AudioLibrary : ScriptableObject
    {
        [System.Serializable]
        public class Entry { public Sfx id; public AudioClip clip; [Range(0, 1)] public float volume = 1f; }

        public Entry[] effects = new Entry[0];
        public AudioClip[] footsteps = new AudioClip[0];
        public AudioClip music;
        public AudioClip rain;
        public AudioClip room;

        public Entry Find(Sfx id)
        {
            foreach (var e in effects) if (e.id == id) return e;
            return null;
        }
    }
}
