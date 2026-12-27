using System.Collections;
using UnityEngine;

namespace ArtOfDeduction
{
    /// <summary>Fire flicker on one light and occasional lightning on another.</summary>
    public class AtmosphereLights : MonoBehaviour
    {
        [SerializeField] Light fire;
        [SerializeField] Light lightning;
        [SerializeField] Vector2 lightningGap = new Vector2(28f, 70f);
        float fireBase;

        void Start()
        {
            if (fire != null) fireBase = fire.intensity;
            if (lightning != null) { lightning.enabled = false; StartCoroutine(Storm()); }
        }

        void Update()
        {
            if (fire == null) return;
            float n = Mathf.PerlinNoise(Time.time * 4.2f, 0.3f) * 0.6f + Mathf.PerlinNoise(Time.time * 11f, 7.1f) * 0.4f;
            fire.intensity = fireBase * Mathf.Lerp(0.72f, 1.18f, n);
        }

        IEnumerator Storm()
        {
            float peak = lightning.intensity;
            while (true)
            {
                yield return new WaitForSeconds(Random.Range(lightningGap.x, lightningGap.y));
                for (int i = 0; i < 2; i++)
                {
                    lightning.enabled = true;
                    for (float t = 0f; t < 1f; t += Time.deltaTime / 0.16f) { lightning.intensity = peak * (1f - t) * (i == 0 ? 0.6f : 1f); yield return null; }
                    lightning.enabled = false;
                    yield return new WaitForSeconds(0.07f);
                }
                yield return new WaitForSeconds(Random.Range(0.8f, 2.2f));
                AudioManager.Play(Sfx.Thunder, Random.Range(0.35f, 0.7f));
            }
        }
    }
}
