using UnityEngine;
using Alaca.FlightPhysics.Data;

namespace Alaca.FlightPhysics.Controllers
{
    /// <summary>
    /// Anti-windup ve türev filtreli (derivative-on-measurement) tek eksenli PID kontrolcü.
    /// </summary>
    public class PIDController
    {
        private float _integral;
        private float _previousMeasurement;
        private bool _hasPrevious;

        public float LastError { get; private set; }

        public float Update(float setpoint, float measurement, in PIDAxisGains gains, float deltaTime)
        {
            if (deltaTime <= Mathf.Epsilon)
            {
                return 0f;
            }

            float error = setpoint - measurement;
            LastError = error;

            // Proportional
            float pTerm = gains.P * error;

            // Integral with anti-windup clamp
            _integral = Mathf.Clamp(_integral + error * deltaTime, -gains.MaxIntegral, gains.MaxIntegral);
            float iTerm = gains.I * _integral;

            // Derivative on measurement (avoids setpoint kick)
            float dTerm = 0f;
            if (_hasPrevious)
            {
                float derivative = (measurement - _previousMeasurement) / deltaTime;
                dTerm = -gains.D * derivative;
            }

            _previousMeasurement = measurement;
            _hasPrevious = true;

            return Mathf.Clamp(pTerm + iTerm + dTerm, -1f, 1f);
        }

        public void Reset()
        {
            _integral = 0f;
            _previousMeasurement = 0f;
            _hasPrevious = false;
            LastError = 0f;
        }
    }
}
