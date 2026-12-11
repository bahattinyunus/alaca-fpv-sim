using UnityEngine;

namespace Alaca.Core.Interfaces
{
    /// <summary>
    /// Termal (FLIR) kamera katmanında ısı imzası verecek nesnelerin uyguladığı arayüz.
    /// </summary>
    public interface IThermalSignature
    {
        /// <summary>
        /// Nesnenin efektif yüzey sıcaklığı (Santigrat). Örn: motor bloğu 85°C, ortam 20°C.
        /// </summary>
        float TemperatureCelsius { get; }

        /// <summary>
        /// Normalize edilmiş ısı yoğunluğu [0..1].
        /// </summary>
        float NormalizedHeat { get; }

        Transform ThermalTransform { get; }
    }
}
