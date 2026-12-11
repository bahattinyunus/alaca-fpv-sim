using System;
using UnityEngine;

namespace Alaca.Core.Events
{
    [CreateAssetMenu(menuName = "Alaca/Events/Flight Telemetry Channel", fileName = "FlightTelemetryChannel")]
    public class FlightTelemetryChannelSO : ScriptableObject
    {
        public event Action<FlightTelemetryData> OnEventRaised;

        public FlightTelemetryData LastTelemetry { get; private set; }

        public void RaiseEvent(FlightTelemetryData data)
        {
            LastTelemetry = data;
            OnEventRaised?.Invoke(data);
        }
    }
}
