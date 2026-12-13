using UnityEngine;
using Alaca.FlightPhysics.Data;

namespace Alaca.FlightPhysics.Propulsion
{
    /// <summary>
    /// Hava direnci (anizotropik drag), yer etkisi (ground effect) ve pervane türbülansı (propwash) hesaplayıcı.
    /// </summary>
    public class Aerodynamics
    {
        /// <summary>
        /// Drone'un yerel eksenlerine göre bağıl hava hızı (dünya hızı - rüzgar) üzerinden kuadratik hava direnci kuvveti (Newton).
        /// </summary>
        public Vector3 ComputeDragForce(Transform body, Vector3 worldVelocity, DroneProfileSO profile, Vector3 windVelocity = default)
        {
            Vector3 relativeAirVelocity = worldVelocity - windVelocity;
            Vector3 localVel = body.InverseTransformDirection(relativeAirVelocity);
            Vector3 coeffs = profile.LinearDragCoefficients;

            Vector3 localDrag = new Vector3(
                -Mathf.Sign(localVel.x) * localVel.x * localVel.x * coeffs.x,
                -Mathf.Sign(localVel.y) * localVel.y * localVel.y * coeffs.y,
                -Mathf.Sign(localVel.z) * localVel.z * localVel.z * coeffs.z);

            return body.TransformDirection(localDrag);
        }

        /// <summary>
        /// Rüzgar hamleleri ve yanal kesme akımının gövde üzerinde oluşturduğu aerodinamik türbülans torku.
        /// </summary>
        public Vector3 ComputeWindTurbulenceTorque(Vector3 windVelocity, DroneProfileSO profile, float time)
        {
            float windSpeed = windVelocity.magnitude;
            if (windSpeed < 0.5f)
            {
                return Vector3.zero;
            }

            float scale = Mathf.Clamp01(windSpeed / 18f) * profile.ArmLengthMeters * 0.45f;
            float nX = (Mathf.PerlinNoise(time * 9.5f, 2.1f) - 0.5f) * 2f;
            float nY = (Mathf.PerlinNoise(5.3f, time * 7.2f) - 0.5f) * 1.2f;
            float nZ = (Mathf.PerlinNoise(time * 9.5f + 11.4f, 8.7f) - 0.5f) * 2f;
            return new Vector3(nX, nY, nZ) * scale;
        }

        /// <summary>
        /// Zemine yaklaştıkça artan yer etkisi itki çarpanını döndürür (1.0 .. 1.0 + MaxBoost).
        /// </summary>
        public float ComputeGroundEffectMultiplier(Vector3 position, Vector3 downDirection, DroneProfileSO profile, LayerMask groundMask)
        {
            if (profile.GroundEffectMaxHeightMeters <= 0.01f || profile.GroundEffectMaxBoost <= 0.001f)
            {
                return 1f;
            }

            if (Physics.Raycast(position, downDirection, out RaycastHit hit, profile.GroundEffectMaxHeightMeters, groundMask))
            {
                float ratio = 1f - Mathf.Clamp01(hit.distance / profile.GroundEffectMaxHeightMeters);
                return 1f + ratio * ratio * profile.GroundEffectMaxBoost;
            }

            return 1f;
        }

        /// <summary>
        /// Kendi pervane akımına (dirty air) hızlı inişlerde oluşan propwash titreşim torku.
        /// </summary>
        public Vector3 ComputePropwashTorque(Transform body, Vector3 worldVelocity, float throttle, DroneProfileSO profile, float time)
        {
            if (profile.PropwashIntensity <= 0.001f)
            {
                return Vector3.zero;
            }

            float descentSpeed = Mathf.Max(0f, -Vector3.Dot(worldVelocity, body.up));
            if (descentSpeed < 2.5f)
            {
                return Vector3.zero;
            }

            float intensity = Mathf.Clamp01((descentSpeed - 2.5f) / 12f) * throttle * profile.PropwashIntensity;
            float nX = (Mathf.PerlinNoise(time * 28f, 1.3f) - 0.5f) * 2f;
            float nZ = (Mathf.PerlinNoise(4.7f, time * 28f) - 0.5f) * 2f;

            return new Vector3(nX, 0f, nZ) * (intensity * 0.35f);
        }
    }
}
