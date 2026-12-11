using UnityEngine;
using Alaca.Core.Events;

namespace Alaca.SensorsAndHUD.UI
{
    /// <summary>
    /// SignalStrengthChannelSO üzerinden gelen Elektronik Harp verilerini URP shader global değişkenlerine bağlar.
    /// </summary>
    public class TelemetryBinder : MonoBehaviour
    {
        private static readonly int JammingShaderId = Shader.PropertyToID("_AlacaJammingIntensity");

        [SerializeField] private SignalStrengthChannelSO signalStrengthChannel;
        [SerializeField, Range(1f, 30f)] private float smoothingSpeed = 12f;

        private float _targetJamming;
        private float _smoothedJamming;

        private void OnEnable()
        {
            if (signalStrengthChannel != null)
            {
                signalStrengthChannel.OnEventRaised += HandleSignalUpdate;
            }
        }

        private void OnDisable()
        {
            if (signalStrengthChannel != null)
            {
                signalStrengthChannel.OnEventRaised -= HandleSignalUpdate;
            }

            Shader.SetGlobalFloat(JammingShaderId, 0f);
        }

        private void Update()
        {
            _smoothedJamming = Mathf.Lerp(_smoothedJamming, _targetJamming, 1f - Mathf.Exp(-smoothingSpeed * Time.deltaTime));
            Shader.SetGlobalFloat(JammingShaderId, _smoothedJamming);
        }

        private void HandleSignalUpdate(EWStatusData status)
        {
            _targetJamming = Mathf.Clamp01(status.JammingIntensity);
        }
    }
}
