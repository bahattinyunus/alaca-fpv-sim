using UnityEngine;

namespace Alaca.Core.Interfaces
{
    public enum JammerType
    {
        Omnidirectional,
        DirectionalCone,
        GnssSpoofer
    }

    /// <summary>
    /// Elektronik Harp (EW) karıştırıcı ve aldatıcı kaynakların uyguladığı ortak arayüz.
    /// </summary>
    public interface IJammerSource
    {
        bool IsActive { get; }
        JammerType Type { get; }
        Vector3 Position { get; }
        float EffectiveRadius { get; }
        float TransmitPowerWatts { get; }

        /// <summary>
        /// Verilen dünya konumundaki karıştırma şiddetini [0..1] aralığında döndürür.
        /// 0 = etki yok, 1 = tam sinyal kaybı / failsafe.
        /// </summary>
        float EvaluateJammingIntensity(Vector3 targetWorldPosition);
    }
}
