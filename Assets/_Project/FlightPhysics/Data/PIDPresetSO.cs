using System;
using UnityEngine;

namespace Alaca.FlightPhysics.Data
{
    [Serializable]
    public struct PIDAxisGains
    {
        public float P;
        public float I;
        public float D;
        public float MaxIntegral;

        public PIDAxisGains(float p, float i, float d, float maxIntegral = 25f)
        {
            P = p;
            I = i;
            D = d;
            MaxIntegral = maxIntegral;
        }
    }

    /// <summary>
    /// Betaflight / INAV benzeri PID ve rate profili (5-inch Freestyle / 7-inch Long Range).
    /// </summary>
    [CreateAssetMenu(menuName = "Alaca/Flight/PID Preset", fileName = "PIDPreset_5Inch")]
    public class PIDPresetSO : ScriptableObject
    {
        [Header("Axis PID Gains")]
        public PIDAxisGains PitchGains = new(0.018f, 0.004f, 0.0025f, 20f);
        public PIDAxisGains RollGains = new(0.018f, 0.004f, 0.0025f, 20f);
        public PIDAxisGains YawGains = new(0.025f, 0.006f, 0.0005f, 15f);

        [Header("Rate Limits (deg/s)")]
        public float MaxPitchRateDeg = 670f;
        public float MaxRollRateDeg = 670f;
        public float MaxYawRateDeg = 420f;

        [Header("Angle / Horizon Mode")]
        [Range(15f, 75f)] public float MaxTiltAngleDeg = 45f;
        [Range(1f, 12f)] public float AngleStabilizeGain = 5.5f;
        [Range(0.2f, 0.9f)] public float HorizonTransitionStick = 0.65f;
    }
}
