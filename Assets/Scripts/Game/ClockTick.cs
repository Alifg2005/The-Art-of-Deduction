using UnityEngine;

namespace ArtOfDeduction
{
    /// <summary>One tick a second from the clock's own audio source.</summary>
    [RequireComponent(typeof(AudioSource))]
    public class ClockTick : MonoBehaviour
    {
        AudioSource source;
        float next;

        void Awake() { source = GetComponent<AudioSource>(); }

        void Update()
        {
            if (source.clip == null || Time.time < next) return;
            next = Mathf.Floor(Time.time) + 1f;
            source.pitch = Mathf.FloorToInt(Time.time) % 2 == 0 ? 1f : 0.93f;
            source.PlayOneShot(source.clip);
        }
    }
}
