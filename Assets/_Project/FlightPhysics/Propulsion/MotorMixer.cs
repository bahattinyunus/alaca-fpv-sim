using UnityEngine;

namespace Alaca.FlightPhysics.Propulsion
{
    /// <summary>
    /// Standart Quad-X motor mikseri.
    /// İndeksler: 0 = Front-Right (CCW), 1 = Rear-Right (CW), 2 = Rear-Left (CCW), 3 = Front-Left (CW).
    /// </summary>
    public class MotorMixer
    {
        public readonly float[] MotorOutputs = new float[4];

        public void Mix(float throttle, float pitchCmd, float rollCmd, float yawCmd, float responseTime, float deltaTime)
        {
            float[] targets =
            {
                throttle - pitchCmd - rollCmd - yawCmd, // Front-Right
                throttle + pitchCmd - rollCmd + yawCmd, // Rear-Right
                throttle + pitchCmd + rollCmd - yawCmd, // Rear-Left
                throttle - pitchCmd + rollCmd + yawCmd  // Front-Left
            };

            // Airmode desaturation: herhangi bir motor >1 veya <0 olursa torku koruyarak kaydır
            float maxMotor = Mathf.Max(targets[0], targets[1], targets[2], targets[3]);
            if (maxMotor > 1f)
            {
                float excess = maxMotor - 1f;
                for (int i = 0; i < 4; i++) targets[i] -= excess;
            }

            float minMotor = Mathf.Min(targets[0], targets[1], targets[2], targets[3]);
            if (minMotor < 0f)
            {
                float deficit = -minMotor;
                for (int i = 0; i < 4; i++) targets[i] += deficit;
            }

            float alpha = responseTime > 0.0001f ? 1f - Mathf.Exp(-deltaTime / responseTime) : 1f;
            for (int i = 0; i < 4; i++)
            {
                float clamped = Mathf.Clamp01(targets[i]);
                MotorOutputs[i] = Mathf.Lerp(MotorOutputs[i], clamped, alpha);
            }
        }

        public void CutMotors()
        {
            for (int i = 0; i < 4; i++)
            {
                MotorOutputs[i] = 0f;
            }
        }

        public float AverageOutput => (MotorOutputs[0] + MotorOutputs[1] + MotorOutputs[2] + MotorOutputs[3]) * 0.25f;
    }
}
