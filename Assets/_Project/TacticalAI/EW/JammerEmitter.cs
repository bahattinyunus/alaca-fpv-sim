using UnityEngine;
using Alaca.Core.Events;
using Alaca.Core.Interfaces;

namespace Alaca.TacticalAI.EW
{
    /// <summary>
    /// Elektronik Harp (EW) karıştırıcı ve GNSS aldatıcı verici bileşeni.
    /// Aktif olduğunda kendisini Alaca.Core.Events.JammerRegistry'ye kaydeder.
    /// </summary>
    public class JammerEmitter : MonoBehaviour, IJammerSource
    {
        [Header("Emitter Profile")]
        [SerializeField] private bool isActive = true;
        [SerializeField] private JammerType jammerType = JammerType.Omnidirectional;
        [SerializeField] private float effectiveRadius = 120f;
        [SerializeField] private float transmitPowerWatts = 50f;
        [SerializeField, Range(5f, 180f)] private float directionalConeHalfAngleDeg = 35f;
        [SerializeField] private AnimationCurve falloffCurve = AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);

        public bool IsActive => isActive && isActiveAndEnabled;
        public JammerType Type => jammerType;
        public Vector3 Position => transform.position;
        public float EffectiveRadius => effectiveRadius;
        public float TransmitPowerWatts => transmitPowerWatts;

        private void OnEnable()
        {
            JammerRegistry.Register(this);
        }

        private void OnDisable()
        {
            JammerRegistry.Unregister(this);
        }

        public void SetActiveState(bool active)
        {
            isActive = active;
        }

        public float EvaluateJammingIntensity(Vector3 targetWorldPosition)
        {
            if (!IsActive || effectiveRadius <= 0.01f)
            {
                return 0f;
            }

            Vector3 toTarget = targetWorldPosition - transform.position;
            float distance = toTarget.magnitude;
            if (distance >= effectiveRadius)
            {
                return 0f;
            }

            float normalizedDist = Mathf.Clamp01(distance / effectiveRadius);
            float baseIntensity = Mathf.Clamp01(falloffCurve.Evaluate(normalizedDist));

            if (jammerType == JammerType.DirectionalCone && distance > 0.01f)
            {
                float angle = Vector3.Angle(transform.forward, toTarget / distance);
                if (angle > directionalConeHalfAngleDeg)
                {
                    // Yan lob (side-lobe) sızıntısı: koni dışında çok zayıf etki
                    return baseIntensity * 0.08f;
                }

                float coneFactor = 1f - (angle / directionalConeHalfAngleDeg) * 0.45f;
                return Mathf.Clamp01(baseIntensity * coneFactor);
            }

            return baseIntensity;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = jammerType == JammerType.GnssSpoofer
                ? new Color(1f, 0.7f, 0.1f, 0.35f)
                : new Color(1f, 0.15f, 0.25f, 0.35f);

            Gizmos.DrawWireSphere(transform.position, effectiveRadius);

            if (jammerType == JammerType.DirectionalCone)
            {
                Vector3 leftDir = Quaternion.Euler(0f, -directionalConeHalfAngleDeg, 0f) * transform.forward;
                Vector3 rightDir = Quaternion.Euler(0f, directionalConeHalfAngleDeg, 0f) * transform.forward;
                Gizmos.DrawRay(transform.position, leftDir * effectiveRadius);
                Gizmos.DrawRay(transform.position, rightDir * effectiveRadius);
            }
        }
    }
}
