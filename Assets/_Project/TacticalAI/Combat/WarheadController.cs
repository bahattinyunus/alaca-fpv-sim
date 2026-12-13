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

        [Header("Audio & Visual Feedback")]
        [SerializeField] private AudioClip detonationClip;
        [SerializeField] private bool spawnDetonationVfx = true;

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

            if (detonationClip != null)
            {
                AudioSource.PlayClipAtPoint(detonationClip, point, 1f);
            }

            if (spawnDetonationVfx)
            {
                SpawnExplosionVfx(point);
            }

            if (destroyOnDetonate)
            {
                Destroy(gameObject);
            }
        }

        private static void SpawnExplosionVfx(Vector3 point)
        {
            var vfxObj = new GameObject("WarheadDetonationVFX");
            vfxObj.transform.position = point;
            var ps = vfxObj.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 0.6f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 1.1f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(6f, 22f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.6f, 2.2f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.55f, 0.1f, 0.95f), new Color(0.25f, 0.22f, 0.2f, 0.85f));
            main.gravityModifier = 0.35f;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 45) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.6f;

            ps.Play();
            Destroy(vfxObj, 2.5f);
        }
    }
}
