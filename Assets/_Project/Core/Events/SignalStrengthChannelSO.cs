using System;
using UnityEngine;

namespace Alaca.Core.Events
{
    [CreateAssetMenu(menuName = "Alaca/Events/Signal Strength Channel", fileName = "SignalStrengthChannel")]
    public class SignalStrengthChannelSO : ScriptableObject
    {
        public event Action<EWStatusData> OnEventRaised;

        public EWStatusData LastValue { get; private set; } = EWStatusData.Clean;

        public void RaiseEvent(EWStatusData status)
        {
            LastValue = status;
            OnEventRaised?.Invoke(status);
        }
    }
}
