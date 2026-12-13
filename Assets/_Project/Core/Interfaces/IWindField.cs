using UnityEngine;

namespace Alaca.Core.Interfaces
{
    /// <summary>
    /// Dinamik rüzgar tüneli ve irtifa katmanlı rüzgar alanları için ortak arayüz.
    /// </summary>
    public interface IWindField
    {
        bool IsActive { get; }
        Vector3 SampleWindVelocity(Vector3 worldPosition, float timeSeconds);
    }
}
