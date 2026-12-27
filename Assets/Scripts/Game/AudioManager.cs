using System.Collections;
using UnityEngine;

namespace ArtOfDeduction
{
    /// <summary>Survives scene loads. Every call is safe when a clip or the manager itself is missing.</summary>
    public class AudioManager : MonoBehaviour
    {
        static AudioManager instance;

        [SerializeField] AudioLibrary library;
        [SerializeField, Range(0, 1)] float musicVolume = 0.42f;
        [SerializeField, Range(0, 1)] float rainVolume = 0.30f;
        [SerializeField, Range(0, 1)] float roomVolume = 0.25f;

        AudioSource effects, steps, music, rain, room;
        int lastStep = -1;

        void Awake()
        {
            if (instance != null) { Destroy(gameObject); return; }
            instance = this;
            DontDestroyOnLoad(gameObject);
            effects = NewSource(false);
            steps = NewSource(false);
            music = NewSource(true);
            rain = NewSource(true);
            room = NewSource(true);
            if (library == null) return;
            StartLoop(music, library.music, musicVolume);
            StartLoop(rain, library.rain, rainVolume);
            StartLoop(room, library.room, roomVolume);
        }

        AudioSource NewSource(bool loop)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.spatialBlend = 0f;
            return s;
        }

        void StartLoop(AudioSource source, AudioClip clip, float volume)
        {
            if (clip == null) return;
            source.clip = clip;
            source.volume = 0f;
            source.Play();
            StartCoroutine(FadeIn(source, volume));
        }

        IEnumerator FadeIn(AudioSource source, float target)
        {
            for (float t = 0; t < 3f; t += Time.unscaledDeltaTime)
            {
                source.volume = target * t / 3f;
                yield return null;
            }
            source.volume = target;
        }

        public static void Play(Sfx id, float scale = 1f)
        {
            if (instance == null || instance.library == null) return;
            var e = instance.library.Find(id);
            if (e != null && e.clip != null) instance.effects.PlayOneShot(e.clip, e.volume * scale);
        }

        public static void Footstep(bool running)
        {
            if (instance == null || instance.library == null || instance.library.footsteps.Length == 0) return;
            var clips = instance.library.footsteps;
            int i = Random.Range(0, clips.Length);
            if (i == instance.lastStep) i = (i + 1) % clips.Length;
            instance.lastStep = i;
            if (clips[i] == null) return;
            instance.steps.pitch = Random.Range(0.94f, 1.06f);
            instance.steps.PlayOneShot(clips[i], running ? 0.55f : 0.36f);
        }
    }
}
