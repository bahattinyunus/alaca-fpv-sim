using UnityEngine;
using Alaca.Core.Events;
using Alaca.Core.Interfaces;

namespace Alaca.Core.Environment
{
    /// <summary>
    /// İrtifa katmanlı rüzgar makaslaması (wind shear), Perlin tabanlı ani rüzgar hamleleri (gust)
    /// ve opsiyonel sınırlı rüzgar tüneli bölgesi sağlayan rüzgar alanı bileşeni.
    /// </summary>
    public class WindZoneField : MonoBehaviour, IWindField
    {
        [Header("Base Wind")]
        [SerializeField] private bool isActive = true;
        [SerializeField] private Vector3 windDirection = new(1f, 0f, 0.35f);
        [SerializeField, Range(0f, 35f)] private float baseSpeedMps = 4.5f;

        [Header("Altitude Shear & Gusts")]
        [Tooltip("Her 50 metre irtifa artışında rüzgar hızına eklenen çarpan.")]
        [SerializeField, Range(0f, 1.5f)] private float altitudeShearPer50m = 0.25f;
        [SerializeField, Range(0f, 15f)] private float gustStrengthMps = 2.5f;
        [SerializeField, Range(0.05f, 2f)] private float gustFrequencyHz = 0.28f;
        [SerializeField, Range(0f, 4f)] private float turbulenceAmplitudeMps = 1.1f;

        [Header("Optional Local Tunnel Bounds")]
        [SerializeField] private bool useLocalBounds;
        [SerializeField] private Vector3 boundsSize = new(40f, 25f, 80f);

        public bool IsActive => isActive && isActiveAndEnabled;
        public Vector3 BaseWindVector => windDirection.sqrMagnitude > 0.0001f ? windDirection.normalized * baseSpeedMps : Vector3.zero;

        private void OnEnable()
        {
            EnvironmentRegistry.RegisterWind(this);
        }

        private void OnDisable()
        {
            EnvironmentRegistry.UnregisterWind(this);
        }

        public void Configure(Vector3 direction, float speedMps, float gustMps, float turbulenceMps)
        {
            windDirection = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.right;
            baseSpeedMps = Mathf.Max(0f, speedMps);
            gustStrengthMps = Mathf.Max(0f, gustMps);
            turbulenceAmplitudeMps = Mathf.Max(0f, turbulenceMps);
        }

        public Vector3 SampleWindVelocity(Vector3 worldPosition, float timeSeconds)
        {
            if (!IsActive)
            {
                return Vector3.zero;
            }

            float envelope = 1f;
            if (useLocalBounds)
            {
                Vector3 localPos = transform.InverseTransformPoint(worldPosition);
                Vector3 half = boundsSize * 0.5f;
                if (Mathf.Abs(localPos.x) > half.x || Mathf.Abs(localPos.y) > half.y || Mathf.Abs(localPos.z) > half.z)
                {
                    return Vector3.zero;
                }

                float edgeFadeX = 1f - Mathf.Clamp01((Mathf.Abs(localPos.x) - half.x * 0.8f) / Mathf.Max(0.1f, half.x * 0.2f));
                float edgeFadeY = 1f - Mathf.Clamp01((Mathf.Abs(localPos.y) - half.y * 0.8f) / Mathf.Max(0.1f, half.y * 0.2f));
                float edgeFadeZ = 1f - Mathf.Clamp01((Mathf.Abs(localPos.z) - half.z * 0.8f) / Mathf.Max(0.1f, half.z * 0.2f));
                envelope = edgeFadeX * edgeFadeY * edgeFadeZ;
            }

            Vector3 dir = windDirection.sqrMagnitude > 0.0001f ? windDirection.normalized : Vector3.right;

            // İrtifa makaslaması (zemin yakınında daha düşük, yüksek irtifada daha güçlü rüzgar)
            float altitudeMeters = Mathf.Max(0f, worldPosition.y);
            float shearMultiplier = 1f + (altitudeMeters / 50f) * altitudeShearPer50m;

            // Düşük frekanslı rüzgar hamlesi (gust)
            float gustNoise = Mathf.PerlinNoise(timeSeconds * gustFrequencyHz + worldPosition.x * 0.008f, worldPosition.z * 0.008f + 3.1f);
            float gust = (gustNoise - 0.35f) * gustStrengthMps;

            // 3 eksenli mikro türbülans
            float tX = (Mathf.PerlinNoise(worldPosition.x * 0.05f + timeSeconds * 0.9f, worldPosition.y * 0.05f) - 0.5f) * 2f;
            float tY = (Mathf.PerlinNoise(worldPosition.y * 0.05f + 7.2f, timeSeconds * 0.8f) - 0.5f) * 1.2f;
            float tZ = (Mathf.PerlinNoise(worldPosition.z * 0.05f + 13.7f, timeSeconds * 0.9f) - 0.5f) * 2f;
            Vector3 turbulence = new Vector3(tX, tY, tZ) * turbulenceAmplitudeMps;

            float speed = Mathf.Max(0f, baseSpeedMps * shearMultiplier + gust);
            return (dir * speed + turbulence) * envelope;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.2f, 0.75f, 1f, 0.45f);
            if (useLocalBounds)
            {
                Gizmos.matrix = transform.localToWorldMatrix;
                Gizmos.DrawWireCube(Vector3.zero, boundsSize);
                Gizmos.matrix = Matrix4x4.identity;
            }

            Vector3 dir = windDirection.sqrMagnitude > 0.0001f ? windDirection.normalized : Vector3.right;
            Gizmos.DrawRay(transform.position, dir * Mathf.Max(5f, baseSpeedMps * 2f));
        }
    }
}
