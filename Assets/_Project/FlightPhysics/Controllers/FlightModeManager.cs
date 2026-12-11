using UnityEngine;
using Alaca.Core.Events;
using Alaca.FlightPhysics.Data;

namespace Alaca.FlightPhysics.Controllers
{
    /// <summary>
    /// Acro (Rate), Angle (Self-Level) ve Horizon uçuş modları için hedef açısal hızları (deg/s) hesaplar.
    /// </summary>
    public class FlightModeManager
    {
        public FlightMode CurrentMode { get; private set; } = FlightMode.Acro;

        public void SetMode(FlightMode mode)
        {
            CurrentMode = mode;
        }

        /// <summary>
        /// Pilot stick girdilerini ve drone'un mevcut yönelimini kullanarak
        /// hedef Pitch (X), Yaw (Y) ve Roll (Z) açısal hızlarını (deg/s) döndürür.
        /// </summary>
        public Vector3 ComputeTargetAngularRatesDeg(
            float pitchInput,
            float yawInput,
            float rollInput,
            Quaternion currentRotation,
            PIDPresetSO preset)
        {
            float targetYawRate = yawInput * preset.MaxYawRateDeg;

            if (CurrentMode == FlightMode.Acro)
            {
                return new Vector3(
                    pitchInput * preset.MaxPitchRateDeg,
                    targetYawRate,
                    -rollInput * preset.MaxRollRateDeg);
            }

            Vector3 localEuler = NormalizeAngles(currentRotation.eulerAngles);
            float currentPitchDeg = localEuler.x;
            float currentRollDeg = localEuler.z;

            float desiredPitchAngle = pitchInput * preset.MaxTiltAngleDeg;
            float desiredRollAngle = -rollInput * preset.MaxTiltAngleDeg;

            float anglePitchRate = (desiredPitchAngle - currentPitchDeg) * preset.AngleStabilizeGain;
            float angleRollRate = (desiredRollAngle - currentRollDeg) * preset.AngleStabilizeGain;

            if (CurrentMode == FlightMode.Angle)
            {
                return new Vector3(
                    Mathf.Clamp(anglePitchRate, -preset.MaxPitchRateDeg, preset.MaxPitchRateDeg),
                    targetYawRate,
                    Mathf.Clamp(angleRollRate, -preset.MaxRollRateDeg, preset.MaxRollRateDeg));
            }

            // Horizon: merkez civarında Angle, stick uçlarında Acro karışımı
            float stickDeflection = Mathf.Max(Mathf.Abs(pitchInput), Mathf.Abs(rollInput));
            float acroBlend = Mathf.InverseLerp(preset.HorizonTransitionStick * 0.5f, preset.HorizonTransitionStick, stickDeflection);

            float acroPitchRate = pitchInput * preset.MaxPitchRateDeg;
            float acroRollRate = -rollInput * preset.MaxRollRateDeg;

            return new Vector3(
                Mathf.Lerp(anglePitchRate, acroPitchRate, acroBlend),
                targetYawRate,
                Mathf.Lerp(angleRollRate, acroRollRate, acroBlend));
        }

        private static Vector3 NormalizeAngles(Vector3 euler)
        {
            return new Vector3(
                NormalizeAngle(euler.x),
                NormalizeAngle(euler.y),
                NormalizeAngle(euler.z));
        }

        private static float NormalizeAngle(float angle)
        {
            angle %= 360f;
            if (angle > 180f) angle -= 360f;
            if (angle < -180f) angle += 360f;
            return angle;
        }
    }
}
