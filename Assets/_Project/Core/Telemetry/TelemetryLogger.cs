using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using Alaca.Core.Events;

namespace Alaca.Core.Telemetry
{
    public enum TelemetryLogFormat
    {
        Csv,
        JsonLines
    }

    /// <summary>
    /// Uçuş verilerini 50 Hz (20 ms) örnekleme hızıyla CSV veya JSON Lines formatında
    /// Application.persistentDataPath/TelemetryLogs/ dizinine kaydeder.
    /// </summary>
    public class TelemetryLogger : MonoBehaviour
    {
        [Header("Event Channel")]
        [SerializeField] private FlightTelemetryChannelSO telemetryChannel;

        [Header("Logging Settings")]
        [SerializeField] private bool recordOnStart = true;
        [SerializeField] private TelemetryLogFormat logFormat = TelemetryLogFormat.Csv;
        [SerializeField, Range(1f, 100f)] private float sampleRateHz = 50f;

        private StreamWriter _writer;
        private float _sampleInterval;
        private float _accumulator;
        private bool _isRecording;
        private string _activeFilePath;

        public bool IsRecording => _isRecording;
        public string ActiveFilePath => _activeFilePath;

        private void Awake()
        {
            _sampleInterval = 1f / Mathf.Max(1f, sampleRateHz);
        }

        private void OnEnable()
        {
            if (telemetryChannel != null)
            {
                telemetryChannel.OnEventRaised += HandleTelemetry;
            }

            if (recordOnStart)
            {
                StartRecording();
            }
        }

        private void OnDisable()
        {
            if (telemetryChannel != null)
            {
                telemetryChannel.OnEventRaised -= HandleTelemetry;
            }

            StopRecording();
        }

        public void StartRecording()
        {
            if (_isRecording)
            {
                return;
            }

            string logDir = Path.Combine(Application.persistentDataPath, "TelemetryLogs");
            Directory.CreateDirectory(logDir);

            string ext = logFormat == TelemetryLogFormat.Csv ? "csv" : "jsonl";
            string fileName = $"alaca_flight_{DateTime.UtcNow:yyyyMMdd_HHmmss}.{ext}";
            _activeFilePath = Path.Combine(logDir, fileName);

            _writer = new StreamWriter(_activeFilePath, append: false, Encoding.UTF8);

            if (logFormat == TelemetryLogFormat.Csv)
            {
                _writer.WriteLine(
                    "timestamp_s,armed,mode,alt_m,speed_mps,throttle,gyro_x,gyro_y,gyro_z," +
                    "pid_err_x,pid_err_y,pid_err_z,batt_v,cell_v,amps,mah,rssi_dbm,lq_pct,jamming,latency_ms");
            }

            _accumulator = 0f;
            _isRecording = true;
        }

        public void StopRecording()
        {
            if (!_isRecording)
            {
                return;
            }

            _writer?.Flush();
            _writer?.Dispose();
            _writer = null;
            _isRecording = false;
        }

        private void HandleTelemetry(FlightTelemetryData data)
        {
            if (!_isRecording || _writer == null)
            {
                return;
            }

            _accumulator += Time.fixedDeltaTime;
            if (_accumulator < _sampleInterval)
            {
                return;
            }

            _accumulator -= _sampleInterval;

            if (logFormat == TelemetryLogFormat.Csv)
            {
                WriteCsvRow(data);
            }
            else
            {
                _writer.WriteLine(JsonUtility.ToJson(data));
            }
        }

        private void WriteCsvRow(in FlightTelemetryData d)
        {
            var inv = CultureInfo.InvariantCulture;
            _writer.WriteLine(string.Format(
                inv,
                "{0:F3},{1},{2},{3:F2},{4:F2},{5:F3},{6:F2},{7:F2},{8:F2},{9:F3},{10:F3},{11:F3},{12:F2},{13:F2},{14:F2},{15:F1},{16:F1},{17:F1},{18:F3},{19:F1}",
                d.TimestampSeconds,
                d.IsArmed ? 1 : 0,
                d.CurrentFlightMode,
                d.AltitudeMeters,
                d.GroundSpeedMps,
                d.ThrottleNormalized,
                d.AngularVelocityDeg.x,
                d.AngularVelocityDeg.y,
                d.AngularVelocityDeg.z,
                d.PidError.x,
                d.PidError.y,
                d.PidError.z,
                d.BatteryVoltage,
                d.CellVoltage,
                d.CurrentDrawAmps,
                d.ConsumedMah,
                d.EWStatus.RssiDbm,
                d.EWStatus.LinkQualityPercent,
                d.EWStatus.JammingIntensity,
                d.EWStatus.ControlLatencyMs));
        }
    }
}
