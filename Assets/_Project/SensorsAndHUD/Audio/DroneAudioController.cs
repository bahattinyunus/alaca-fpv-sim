using UnityEngine;
using Alaca.Core.Events;

namespace Alaca.SensorsAndHUD.Audio
{
    /// <summary>
    /// Telemetri olay kanalından gelen gaz, hız, EW parazit ve düşük batarya verilerine göre
    /// FPV motor sesi, analog radyo paraziti ve piezo batarya uyarısını dinamik olarak sentezler.
    /// </summary>
    public class DroneAudioController : MonoBehaviour
    {
        [Header("Event Channels")]
        [SerializeField] private FlightTelemetryChannelSO telemetryChannel;

        [Header("Audio Clips")]
        [SerializeField] private AudioClip motorLoopClip;
        [SerializeField] private AudioClip ewStaticLoopClip;
        [SerializeField] private AudioClip lowBatteryBeepClip;

        [Header("Tuning")]
        [SerializeField, Range(0f, 1f)] private float maxMotorVolume = 0.55f;
        [SerializeField, Range(0f, 1f)] private float maxEwStaticVolume = 0.45f;
        [SerializeField] private float beepIntervalSeconds = 1.6f;

        private AudioSource _motorSource;
        private AudioSource _ewSource;
        private AudioSource _alertSource;

        private float _targetMotorPitch = 0.65f;
        private float _targetMotorVol;
        private float _targetEwVol;
        private bool _alertActive;
        private float _beepTimer;

        private void Awake()
        {
            _motorSource = CreateSource("MotorAudio", motorLoopClip, loop: true);
            _ewSource = CreateSource("EWStaticAudio", ewStaticLoopClip, loop: true);
            _alertSource = CreateSource("AlertAudio", lowBatteryBeepClip, loop: false);
        }

        private void OnEnable()
        {
            if (telemetryChannel != null)
            {
                telemetryChannel.OnEventRaised += HandleTelemetry;
            }
        }

        private void OnDisable()
        {
            if (telemetryChannel != null)
            {
                telemetryChannel.OnEventRaised -= HandleTelemetry;
            }

            if (_motorSource != null) _motorSource.volume = 0f;
            if (_ewSource != null) _ewSource.volume = 0f;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            float smooth = 1f - Mathf.Exp(-12f * dt);

            if (_motorSource != null)
            {
                _motorSource.pitch = Mathf.Lerp(_motorSource.pitch, _targetMotorPitch, smooth);
                _motorSource.volume = Mathf.Lerp(_motorSource.volume, _targetMotorVol, smooth);
            }

            if (_ewSource != null)
            {
                _ewSource.volume = Mathf.Lerp(_ewSource.volume, _targetEwVol, smooth);
            }

            if (_alertActive && _alertSource != null && lowBatteryBeepClip != null)
            {
                _beepTimer -= dt;
                if (_beepTimer <= 0f)
                {
                    _alertSource.PlayOneShot(lowBatteryBeepClip, 0.55f);
                    _beepTimer = beepIntervalSeconds;
                }
            }
        }

        private void HandleTelemetry(FlightTelemetryData data)
        {
            if (data.IsArmed)
            {
                float speedBoost = Mathf.Clamp01(data.GroundSpeedMps / 45f) * 0.25f;
                _targetMotorPitch = Mathf.Lerp(0.65f, 2.35f, Mathf.Clamp01(data.ThrottleNormalized + speedBoost));
                _targetMotorVol = Mathf.Lerp(0.14f, maxMotorVolume, Mathf.Clamp01(data.ThrottleNormalized));
            }
            else
            {
                _targetMotorPitch = 0.55f;
                _targetMotorVol = 0f;
            }

            float jam = Mathf.Clamp01(data.EWStatus.JammingIntensity);
            _targetEwVol = jam > 0.05f ? jam * jam * maxEwStaticVolume : 0f;
            _alertActive = data.IsLowBattery || data.EWStatus.IsFailsafeTriggered;
        }

        private AudioSource CreateSource(string childName, AudioClip clip, bool loop)
        {
            var go = new GameObject(childName);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.clip = clip;
            src.loop = loop;
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.volume = 0f;
            if (loop && clip != null)
            {
                src.Play();
            }
            return src;
        }
    }
}
