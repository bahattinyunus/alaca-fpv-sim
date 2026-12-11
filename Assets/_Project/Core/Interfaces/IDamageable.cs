using UnityEngine;

namespace Alaca.Core.Interfaces
{
    /// <summary>
    /// Fiziksel çarpışma, vuruş açısı ve zırh delme bilgilerini taşıyan hasar verisi.
    /// </summary>
    public struct DamageInfo
    {
        public float BaseDamage;
        public float ImpactSpeed;
        public float ArmorPenetrationMm;
        public float ImpactAngleDegrees;
        public Vector3 HitPoint;
        public Vector3 HitNormal;
        public GameObject Instigator;

        /// <summary>
        /// Çarpma açısına göre efektif delme çarpanı (dik vuruş = 1.0, yatık vuruş = düşük).
        /// </summary>
        public float EffectivePenetration => ArmorPenetrationMm * Mathf.Clamp01(Mathf.Cos(ImpactAngleDegrees * Mathf.Deg2Rad));
    }

    /// <summary>
    /// Hasar alabilen tüm taktiksel hedeflerin (zırhlı araç, radar, piyade vb.) uyguladığı ortak arayüz.
    /// </summary>
    public interface IDamageable
    {
        float CurrentHealth { get; }
        float MaxHealth { get; }
        float ArmorThicknessMm { get; }
        bool IsDestroyed { get; }

        void ApplyDamage(DamageInfo damageInfo);
    }
}
