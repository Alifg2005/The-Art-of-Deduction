using System;
using UnityEngine;

namespace ArtOfDeduction
{
    /// <summary>Drives a clock from the shared house time. The study clock carries a one hour offset.</summary>
    public class ClockHands : MonoBehaviour
    {
        [SerializeField] Transform hourHand;
        [SerializeField] Transform minuteHand;
        [SerializeField] float offsetHours;
        [SerializeField] float startHour = 8.17f;

        void Update()
        {
            float hours = startHour + offsetHours + Time.timeSinceLevelLoad / 3600f;
            if (hourHand != null) hourHand.localRotation = Quaternion.Euler(0f, 0f, hours / 12f * 360f);
            if (minuteHand != null) minuteHand.localRotation = Quaternion.Euler(0f, 0f, Mathf.Repeat(hours, 1f) * 360f);
        }
    }
}
