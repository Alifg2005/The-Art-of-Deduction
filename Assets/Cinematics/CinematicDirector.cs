using System;
using System.Collections;
using UnityEngine;

namespace ArtOfDeduction
{
    /// <summary>Plays short lists of camera moves with captions. Space skips the whole sequence.</summary>
    public class CinematicDirector : MonoBehaviour
    {
        [Serializable]
        public class Shot
        {
            public Vector3 fromPosition, fromLook, toPosition, toLook;
            public float fieldOfView = 40f;
            public float seconds = 5f;
            [TextArea] public string caption;
            [Tooltip("Text on black, with no picture.")]
            public bool titleCard;
            public bool fadeIn, fadeOut;
        }

        [SerializeField] Camera cinemaCamera;
        [SerializeField] Shot[] opening;
        [SerializeField] Shot[] arrival;
        [SerializeField] Shot[] watchDiscovery;
        [SerializeField] Shot[] finale;
        [SerializeField] Shot[] unresolved;

        public bool Playing { get; private set; }

        void Awake() { cinemaCamera.enabled = false; }

        public IEnumerator PlayOpening()
        {
            yield return Play(opening);
            yield return Play(arrival);
        }

        public IEnumerator PlayWatchDiscovery() => Play(watchDiscovery);
        public IEnumerator PlayFinale() => Play(finale);
        public IEnumerator PlayUnresolved() => Play(unresolved);

        IEnumerator Play(Shot[] shots)
        {
            if (shots == null || shots.Length == 0) yield break;
            var hud = UIManager.Instance.Hud;
            var playerCamera = GameManager.Instance.Player.ViewCamera;
            Playing = true;
            hud.BeginCinema();
            bool skipped = false;
            foreach (var shot in shots)
            {
                if (skipped) break;
                cinemaCamera.enabled = !shot.titleCard;
                playerCamera.enabled = false;
                if (shot.titleCard) { hud.SetFade(1f); hud.SetCard(shot.caption); }
                else { hud.SetCard(null); hud.SetCaption(shot.caption); if (!shot.fadeIn) hud.SetFade(0f); }

                for (float t = 0f; t < shot.seconds; t += Time.deltaTime)
                {
                    if (GameInput.Shared.Skip) { skipped = true; break; }
                    float k = Mathf.SmoothStep(0f, 1f, t / shot.seconds);
                    if (!shot.titleCard)
                    {
                        cinemaCamera.fieldOfView = shot.fieldOfView;
                        Vector3 pos = Vector3.Lerp(shot.fromPosition, shot.toPosition, k);
                        cinemaCamera.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(Vector3.Lerp(shot.fromLook, shot.toLook, k) - pos));
                        float fade = 0f;
                        if (shot.fadeIn) fade = Mathf.Max(fade, 1f - t / 1.2f);
                        if (shot.fadeOut) fade = Mathf.Max(fade, 1f - (shot.seconds - t) / 1.0f);
                        hud.SetFade(Mathf.Clamp01(fade));
                    }
                    yield return null;
                }
            }
            hud.SetCaption(null);
            hud.SetCard(null);
            hud.SetFade(1f);
            yield return null;
            cinemaCamera.enabled = false;
            playerCamera.enabled = true;
            hud.EndCinema();
            hud.FadeFromBlack(0.9f);
            Playing = false;
        }
    }
}
