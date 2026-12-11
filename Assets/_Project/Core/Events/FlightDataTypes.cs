using System;
using UnityEngine;

namespace Alaca.Core.Events
{
    public enum FlightMode
    {
        Acro = 0,
        Angle = 1,
        Horizon = 2
    }

    public enum CameraSensorMode
    {
        ElectroOptical = 0,
        ThermalWhiteHot = 1,
        ThermalBlackHot = 2,
        NightVision = 3
    }

    /// <summary>
    /// Elektronik Harp (EW) sinyal durumu, RSSI, Link Quality ve komut gecikmesi verileri.
    /// </summary>
    [Serializable]
    public struct EWStatusData
    {
        /// <summary>0 = temiz sinyal, 1 = tam karıştırma.</summary>
        public float JammingIntensity;

        /// <summary>Alınan sinyal gücü (dBm). Tipik aralık: -40 (mükemmel) ile -115 (kopuk).</summary>
        public float RssiDbm;

        /// <summary>Bağlantı kalitesi (0..100%).</summary>
        public float LinkQualityPercent;

        /// <summary>Kontrol linki gecikmesi (milisaniye).</summary>
        public float ControlLatencyMs;

        /// <summary>GNSS/GPS aldatma (spoofing) aktif mi?</summary>
        public bool IsGnssSpoofed;

        /// <summary>Sinyal eşiği aşıldıysa failsafe aktif.</summary>
        public bool IsFailsafeTriggered;

        public static EWStatusData Clean => new EWStatusData
        {
            JammingIntensity = 0f,
            RssiDbm = -42f,
            LinkQualityPercent = 100f,
            ControlLatencyMs = 4f,
            IsGnssSpoofed = false,
            IsFailsafeTriggered = false
        };
    }

    /// <summary>
    /// OSD ve 50 Hz telemetri kaydı için anlık uçuş verisi paketi.
    /// </summary>
    [Serializable]
    public struct FlightTelemetryData
    {
        public float TimestampSeconds;
        public bool IsArmed;
        public FlightMode CurrentFlightMode;
        public Vector3 Position;
        public Vector3 Velocity;
        public Vector3 AngularVelocityDeg;
        public Vector3 EulerAngles;
        public Vector3 PidError;
        public float AltitudeMeters;
        public float GroundSpeedMps;
        public float ThrottleNormalized;
        public float BatteryVoltage;
        public float CellVoltage;
        public float CurrentDrawAmps;
        public float ConsumedMah;
        public bool IsLowBattery;
        public EWStatusData EWStatus;
    }
}
