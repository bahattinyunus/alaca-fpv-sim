using UnityEngine;
using Alaca.Core.Interfaces;

namespace Alaca.TacticalAI.Combat
{
    /// <summary>
    /// FPV çarpışma anında vuruş hızı, çarpma açısı ve zırh delme katsayısına göre
    /// IDamageable hedeflere doğrudan + şarapnel alan (AoE) hasarı uygulayan harp başlığı modeli.
    /// </summary>
    public class WarheadController : MonoBehaviour
    {
        [Header("Warhead Parameters")]
        [SerializeField] private float directBaseDamage = 180f;
        [SerializeField] private float armorPenetrationMm = 65f;
        [SerializeField] private float shrapnelRadiusMeters = 8f;
        [SerializeField] private float shrapnelMaxDamage = 75f;
        [SerializeField] private float minDetonationImpactSpeed = 6f;
        [SerializeField] private LayerMask damageableLayerMask = ~0;
        [SerializeField] private bool destroyOnDetonate = false;

        private bool _hasDetonated;
        private readonly Collider[] _aoeBuffer = new Collider[24];

        public void Rearm()
        {
            _hasDetonated = false;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (_hasDetonated)
            {
                return;
            }

            float impactSpeed = collision.relativeVelocity.magnitude;
            if (impactSpeed < minDetonationImpactSpeed)
            {
                return;
            }

            ContactPoint contact = collision.GetContact(0);
            Vector3 impactDir = -collision.relativeVelocity.normalized;
            float impactAngleDeg = Vector3.Angle(-impactDir, contact.normal);

            Detonate(contact.point, contact.normal, impactSpeed, impactAngleDeg, collision.collider);
        }

        public void Detonate(Vector3 point, Vector3 normal, float impactSpeed, float impactAngleDeg, Collider directHitCollider = null)
        {
            if (_hasDetonated)
            {
                return;
            }

            _hasDetonated = true;

            IDamageable directTarget = directHitCollider != null
                ? directHitCollider.GetComponentInParent<IDamageable>()
                : null;

            if (directTarget != null)
            {
                float speedMultiplier = Mathf.Clamp(impactSpeed / 20f, 0.7f, 1.5f);
                directTarget.ApplyDamage(new DamageInfo
                {
                    BaseDamage = directBaseDamage * speedMultiplier,
                    ImpactSpeed = impactSpeed,
                    ArmorPenetrationMm = armorPenetrationMm,
                    ImpactAngleDegrees = impactAngleDeg,
                    HitPoint = point,
                    HitNormal = normal,
                    Instigator = gameObject
                });
            }

            // Şarapnel etki alanı (AoE)
            int count = Physics.OverlapSphereNonAlloc(point, shrapnelRadiusMeters, _aoeBuffer, damageableLayerMask);
            for (int i = 0; i < count; i++)
            {
                Collider col = _aoeBuffer[i];
                if (col == null) continue;

                IDamageable target = col.GetComponentInParent<IDamageable>();
                if (target == null || ReferenceEquals(target, directTarget))
                {
                    continue;
                }

                float dist = Vector3.Distance(point, col.ClosestPoint(point));
                float falloff = 1f - Mathf.Clamp01(dist / Mathf.Max(0.1f, shrapnelRadiusMeters));
                if (falloff <= 0.01f) continue;

                target.ApplyDamage(new DamageInfo
                {
                    BaseDamage = shrapnelMaxDamage * falloff,
                    ImpactSpeed = impactSpeed * 0.5f,
                    ArmorPenetrationMm = armorPenetrationMm * 0.25f * falloff,
                    ImpactAngleDegrees = 35f,
                    HitPoint = col.ClosestPoint(point),
                    HitNormal = (point - col.transform.position).normalized,
                    Instigator = gameObject
                });
            }

            if (destroyOnDetonate)
            {
                Destroy(gameObject);
            }
        }
    }
}
