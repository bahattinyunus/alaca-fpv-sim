using System;
using UnityEngine;

namespace Alaca.TacticalAI.EW
{
    /// <summary>
    /// Görüş hattı (Line-of-Sight) ve Radar Kesit Alanı (RCS) hesabı yapan erken uyarı radar sensörü.
    /// </summary>
    public class RadarSensor : MonoBehaviour
    {
        [Header("Radar Parameters")]
        [SerializeField] private float maxDetectionRange = 180f;
        [SerializeField] private float referenceRcsM2 = 0.05f;
        [SerializeField] private float assumedTargetRcsM2 = 0.04f;
        [SerializeField, Range(0.1f, 2f)] private float scanIntervalSeconds = 0.25f;
        [SerializeField] private LayerMask targetLayerMask = ~0;
        [SerializeField] private LayerMask occlusionLayerMask = ~0;
        [SerializeField] private string targetTag = "Player";

        public event Action<Transform> OnTargetDetected;
        public event Action<Transform> OnTargetLost;

        public Transform CurrentTarget { get; private set; }

        private float _scanTimer;
        private readonly Collider[] _overlapBuffer = new Collider[16];

        private void Update()
        {
            _scanTimer -= Time.deltaTime;
            if (_scanTimer > 0f)
            {
                return;
            }

            _scanTimer = scanIntervalSeconds;
            PerformScan();
        }

        private void PerformScan()
        {
            // Radar menzili RCS'in 4. köküne orantılıdır (R_eff = R_max * (RCS / RCS_ref)^0.25)
            float rcsRatio = Mathf.Max(0.001f, assumedTargetRcsM2 / Mathf.Max(0.001f, referenceRcsM2));
            float effectiveRange = maxDetectionRange * Mathf.Pow(rcsRatio, 0.25f);

            int hitCount = Physics.OverlapSphereNonAlloc(transform.position, effectiveRange, _overlapBuffer, targetLayerMask);
            Transform bestTarget = null;
            float bestDistSq = float.MaxValue;

            for (int i = 0; i < hitCount; i++)
            {
                Collider col = _overlapBuffer[i];
                if (col == null || (!string.IsNullOrEmpty(targetTag) && !col.CompareTag(targetTag)))
                {
                    continue;
                }

                Vector3 targetPos = col.transform.position;
                Vector3 toTarget = targetPos - transform.position;
                float distSq = toTarget.sqrMagnitude;

                if (distSq >= bestDistSq)
                {
                    continue;
                }

                if (HasLineOfSight(transform.position + Vector3.up * 1.5f, targetPos, col.transform))
                {
                    bestDistSq = distSq;
                    bestTarget = col.transform;
                }
            }

            if (bestTarget != CurrentTarget)
            {
                Transform previous = CurrentTarget;
                CurrentTarget = bestTarget;

                if (previous != null)
                {
                    OnTargetLost?.Invoke(previous);
                }

                if (CurrentTarget != null)
                {
                    OnTargetDetected?.Invoke(CurrentTarget);
                }
            }
        }

        private bool HasLineOfSight(Vector3 origin, Vector3 targetPos, Transform targetTransform)
        {
            Vector3 dir = targetPos - origin;
            float dist = dir.magnitude;
            if (dist <= 0.01f) return true;

            if (Physics.Raycast(origin, dir / dist, out RaycastHit hit, dist, occlusionLayerMask))
            {
                return hit.transform == targetTransform || hit.transform.IsChildOf(targetTransform);
            }

            return true;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.2f, 0.9f, 0.4f, 0.25f);
            Gizmos.DrawWireSphere(transform.position, maxDetectionRange);
        }
    }
}
