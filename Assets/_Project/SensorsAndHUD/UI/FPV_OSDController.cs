using TMPro;
using UnityEngine;
using Alaca.Core.Events;
using Alaca.Core.Input;

namespace Alaca.SensorsAndHUD.UI
{
    /// <summary>
    /// FPV On-Screen Display (OSD) yöneticisi: Yapay ufuk, pusula, irtifa, yer hızı,
    /// batarya voltajı/mAh, RSSI/LQ ve Elektronik Harp uyarılarını günceller.
    /// </summary>
    public class FPV_OSDController : MonoBehaviour
    {
        [Header("Event Channels")]
        [SerializeField] private FlightTelemetryChannelSO telemetryChannel;
        [SerializeField] private CameraModeChannelSO cameraModeChannel;
        [SerializeField] private EnvironmentStateChannelSO environmentChannel;
        [SerializeField] private InputReaderSO inputReader;

        [Header("OSD Root")]
        [SerializeField] private GameObject osdRootCanvasGroup;

        [Header("HUD Elements")]
        [SerializeField] private RectTransform artificialHorizon;
        [SerializeField] private TMP_Text altitudeText;
        [SerializeField] private TMP_Text speedText;
        [SerializeField] private TMP_Text headingText;
        [SerializeField] private TMP_Text batteryText;
        [SerializeField] private TMP_Text rssiLqText;
        [SerializeField] private TMP_Text flightModeText;
        [SerializeField] private TMP_Text sensorModeText;
        [SerializeField] private TMP_Text weatherText;
        [SerializeField] private TMP_Text warningBannerText;

        [Header("Artificial Horizon Tuning")]
        [SerializeField] private float pitchPixelsPerDegree = 3.5f;

        private bool _isOsdVisible = true;

        private void OnEnable()
        {
            if (telemetryChannel != null)
            {
                telemetryChannel.OnEventRaised += HandleTelemetry;
            }

            if (cameraModeChannel != null)
            {
                cameraModeChannel.OnEventRaised += HandleCameraMode;
            }

            if (environmentChannel != null)
            {
                environmentChannel.OnEventRaised += HandleEnvironmentState;
            }

            if (inputReader != null)
            {
                inputReader.OnOsdToggled += ToggleOsdVisibility;
            }
        }

        private void OnDisable()
        {
            if (telemetryChannel != null)
            {
                telemetryChannel.OnEventRaised -= HandleTelemetry;
            }

            if (cameraModeChannel != null)
            {
                cameraModeChannel.OnEventRaised -= HandleCameraMode;
            }

            if (environmentChannel != null)
            {
                environmentChannel.OnEventRaised -= HandleEnvironmentState;
            }

            if (inputReader != null)
            {
                inputReader.OnOsdToggled -= ToggleOsdVisibility;
            }
        }

        public void ToggleOsdVisibility()
        {
            _isOsdVisible = !_isOsdVisible;
            if (osdRootCanvasGroup != null)
            {
                osdRootCanvasGroup.SetActive(_isOsdVisible);
            }
        }

        private void HandleTelemetry(FlightTelemetryData data)
        {
            if (!_isOsdVisible)
            {
                return;
            }

            if (altitudeText != null)
            {
                altitudeText.text = $"ALT {data.AltitudeMeters:F1}m";
            }

            if (speedText != null)
            {
                speedText.text = $"GS {data.GroundSpeedMps * 3.6f:F0} km/h";
            }

            if (headingText != null)
            {
                int heading = Mathf.RoundToInt(data.EulerAngles.y) % 360;
                headingText.text = $"HDG {heading:000}°";
            }

            if (batteryText != null)
            {
                batteryText.text = $"{data.BatteryVoltage:F1}V ({data.CellVoltage:F2}V) | {data.ConsumedMah:F0} mAh";
            }

            if (rssiLqText != null)
            {
                rssiLqText.text = $"LQ {data.EWStatus.LinkQualityPercent:F0}% | {data.EWStatus.RssiDbm:F0} dBm | {data.EWStatus.ControlLatencyMs:F0}ms";
            }

            if (flightModeText != null)
            {
                string armLabel = data.IsArmed ? "ARMED" : "DISARM";
                flightModeText.text = $"{armLabel} | {data.CurrentFlightMode.ToString().ToUpperInvariant()}";
            }

            UpdateArtificialHorizon(data.EulerAngles);
            UpdateWarnings(data);
        }

        private void HandleCameraMode(CameraSensorMode mode)
        {
            if (sensorModeText == null) return;

            sensorModeText.text = mode switch
            {
                CameraSensorMode.ElectroOptical => "CAM: EO-WIDE",
                CameraSensorMode.ThermalWhiteHot => "CAM: FLIR W-HOT",
                CameraSensorMode.ThermalBlackHot => "CAM: FLIR B-HOT",
                CameraSensorMode.NightVision => "CAM: NVG-GEN3",
                _ => "CAM: EO"
            };
        }

        private void HandleEnvironmentState(EnvironmentStateData env)
        {
            if (weatherText == null) return;
            float windSpeed = env.BaseWindVelocityMps.magnitude;
            string opsTag = env.IsNightOperation ? "NIGHT OPS" : env.Preset.ToString().ToUpperInvariant();
            weatherText.text = $"WX: {opsTag} | WIND {windSpeed:F1} m/s";
        }

        private void UpdateArtificialHorizon(Vector3 euler)
        {
            if (artificialHorizon == null) return;

            float pitch = euler.x > 180f ? euler.x - 360f : euler.x;
            float roll = euler.z > 180f ? euler.z - 360f : euler.z;

            artificialHorizon.localRotation = Quaternion.Euler(0f, 0f, -roll);
            artificialHorizon.anchoredPosition = new Vector2(0f, Mathf.Clamp(-pitch * pitchPixelsPerDegree, -160f, 160f));
        }

        private void UpdateWarnings(in FlightTelemetryData data)
        {
            if (warningBannerText == null) return;

            if (data.EWStatus.IsFailsafeTriggered)
            {
                warningBannerText.text = "!! RX LOSS — EW FAILSAFE !!";
            }
            else if (data.EWStatus.IsGnssSpoofed)
            {
                warningBannerText.text = "WARN: GNSS SPOOFING DETECTED";
            }
            else if (data.EWStatus.JammingIntensity > 0.35f)
            {
                warningBannerText.text = $"EW JAMMING ({data.EWStatus.JammingIntensity * 100f:F0}%)";
            }
            else if (data.IsLowBattery)
            {
                warningBannerText.text = "LOW BATTERY — LAND NOW";
            }
            else
            {
                warningBannerText.text = string.Empty;
            }
        }
    }
}
