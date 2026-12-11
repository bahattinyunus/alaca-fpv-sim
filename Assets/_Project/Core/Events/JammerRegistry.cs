using System.Collections.Generic;
using UnityEngine;
using Alaca.Core.Interfaces;

namespace Alaca.Core.Events
{
    /// <summary>
    /// Modüller arası doğrudan referans olmadan aktif IJammerSource vericilerini yöneten merkezi kayıt.
    /// TacticalAI kaynakları kaydeder; FlightPhysics ve SensorsAndHUD bu kayıt üzerinden EW durumunu sorgular.
    /// </summary>
    public static class JammerRegistry
    {
        private static readonly HashSet<IJammerSource> Sources = new();

        public static int ActiveCount => Sources.Count;

        public static void Register(IJammerSource source)
        {
            if (source != null)
            {
                Sources.Add(source);
            }
        }

        public static void Unregister(IJammerSource source)
        {
            if (source != null)
            {
                Sources.Remove(source);
            }
        }

        public static void Clear()
        {
            Sources.Clear();
        }

        /// <summary>
        /// Verilen konumdaki tüm aktif karıştırıcıların birleşik elektronik harp etkisini hesaplar.
        /// </summary>
        public static EWStatusData EvaluateAggregateEW(Vector3 worldPosition, float failsafeThreshold = 0.88f)
        {
            if (Sources.Count == 0)
            {
                return EWStatusData.Clean;
            }

            float combinedJamming = 0f;
            bool gnssSpoofed = false;

            foreach (var source in Sources)
            {
                if (source == null || !source.IsActive)
                {
                    continue;
                }

                float intensity = Mathf.Clamp01(source.EvaluateJammingIntensity(worldPosition));
                if (intensity <= 0.001f)
                {
                    continue;
                }

                if (source.Type == JammerType.GnssSpoofer && intensity > 0.25f)
                {
                    gnssSpoofed = true;
                }

                // Olasılıksal birleşim: birden fazla jammer etkiyi gerçekçi biçimde artırır.
                combinedJamming = 1f - (1f - combinedJamming) * (1f - intensity);
            }

            combinedJamming = Mathf.Clamp01(combinedJamming);

            float rssiDbm = Mathf.Lerp(-42f, -115f, combinedJamming);
            float lqPercent = Mathf.Lerp(100f, 0f, Mathf.Pow(combinedJamming, 1.15f));
            float latencyMs = Mathf.Lerp(4f, 420f, combinedJamming * combinedJamming);

            return new EWStatusData
            {
                JammingIntensity = combinedJamming,
                RssiDbm = rssiDbm,
                LinkQualityPercent = lqPercent,
                ControlLatencyMs = latencyMs,
                IsGnssSpoofed = gnssSpoofed,
                IsFailsafeTriggered = combinedJamming >= failsafeThreshold
            };
        }
    }
}
