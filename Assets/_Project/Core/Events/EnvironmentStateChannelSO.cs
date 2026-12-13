using System;
using UnityEngine;

namespace Alaca.Core.Events
{
    /// <summary>
    /// Hava durumu, rüzgar ve gece/gündüz operasyon durumunu yayınlayan ScriptableObject olay kanalı.
    /// </summary>
    [CreateAssetMenu(menuName = "Alaca/Events/Environment State Channel", fileName = "EnvironmentStateChannel")]
    public class EnvironmentStateChannelSO : ScriptableObject
    {
        public event Action<EnvironmentStateData> OnEventRaised;

        public void RaiseEvent(EnvironmentStateData data)
        {
            OnEventRaised?.Invoke(data);
        }
    }
}
