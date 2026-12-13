using System.Collections.Generic;
using UnityEngine;
using Alaca.Core.Events;
using Alaca.Core.Input;
using Alaca.FlightPhysics.Data;
using Alaca.FlightPhysics.Propulsion;

namespace Alaca.FlightPhysics.Controllers
{
    /// <summary>
    /// ALACA-FPV 6-DOF Quadcopter ana uçuş kontrolcüsü.
    /// PID döngüsü, motor mikseri, batarya, aerodinamik ve Elektronik Harp (EW) gecikme/failsafe tepkilerini yönetir.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class DroneFlightController : MonoBehaviour
    {
        [Header("Core References")]
        [SerializeField] private InputReaderSO inputReader;
        [SerializeField] private DroneProfileSO droneProfile;

        [Header("Event Channels")]
        [SerializeField] private FlightTelemetryChannelSO telemetryChannel;
        [SerializeField] private SignalStrengthChannelSO signalStrengthChannel;
        [SerializeField] private VoidEventChannelSO failsafeChannel;

        [Header("Physics & Environment")]
        [SerializeField] private LayerMask groundLayerMask = ~0;
        [SerializeField] private bool startArmed = false;

        private Rigidbody _rb;
        private readonly PIDController _pitchPid = new();
        private readonly PIDController _rollPid = new();
        private readonly PIDController _yawPid = new();
        private readonly FlightModeManager _modeManager = new();
        private readonly MotorMixer _motorMixer = new();
        private readonly BatterySimulator _battery = new();
        private readonly Aerodynamics _aerodynamics = new();

        private struct DelayedCommand
        {
            public float ExecuteTime;
            public float Throttle;
            public float Pitch;
            public float Yaw;
            public float Roll;
        }

        private readonly Queue<DelayedCommand> _latencyBuffer = new();
        private DelayedCommand _activeCommand;

        private Vector3 _spawnPosition;
        private Quaternion _spawnRotation;
        private bool _isArmed;
        private bool _wasFailsafe;
        private EWStatusData _currentEW = EWStatusData.Clean;

        public bool IsArmed => _isArmed;
        public FlightMode CurrentFlightMode => _modeManager.CurrentMode;
        public EWStatusData CurrentEWStatus => _currentEW;
        public float[] MotorOutputs => _motorMixer.MotorOutputs;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _spawnPosition = transform.position;
            _spawnRotation = transform.rotation;

            if (droneProfile != null)
            {
                _rb.mass = droneProfile.MassKg;
            }

            _battery.Reset(droneProfile);
            _isArmed = startArmed;
        }

        private void OnEnable()
        {
            if (inputReader == null) return;

            inputReader.Enable();
            inputReader.OnFlightModeSelected += HandleFlightModeSelected;
            inputReader.OnArmToggled += HandleArmToggled;
            inputReader.OnResetRequested += ResetDrone;
        }

        private void OnDisable()
        {
            if (inputReader == null) return;

            inputReader.OnFlightModeSelected -= HandleFlightModeSelected;
            inputReader.OnArmToggled -= HandleArmToggled;
            inputReader.OnResetRequested -= ResetDrone;
            inputReader.Disable();
        }

        private void FixedUpdate()
        {
            if (droneProfile == null || droneProfile.PidPreset == null)
            {
                return;
            }

            float dt = Time.fixedDeltaTime;

            // 1. Elektronik Harp (EW) durumunu değerlendir
            _currentEW = JammerRegistry.EvaluateAggregateEW(transform.position);
            signalStrengthChannel?.RaiseEvent(_currentEW);

            if (_currentEW.IsFailsafeTriggered && !_wasFailsafe)
            {
                _wasFailsafe = true;
                failsafeChannel?.RaiseEvent();
            }
            else if (!_currentEW.IsFailsafeTriggered)
            {
                _wasFailsafe = false;
            }

            // 2. Girdileri oku ve EW gecikme kuyruğundan geçir
            if (inputReader != null)
            {
                inputReader.PollAxes(dt);
                EnqueueInputWithLatency(inputReader.Throttle, inputReader.Pitch, inputReader.Yaw, inputReader.Roll);
            }

            ConsumeDelayedCommand();

            // 3. Failsafe veya Disarm kontrolü
            if (!_isArmed || _battery.IsDepleted)
            {
                _motorMixer.CutMotors();
                _battery.Step(0f, false, droneProfile, dt);
                PublishTelemetry(Vector3.zero);
                return;
            }

            float throttle = _currentEW.IsFailsafeTriggered ? 0.15f : _activeCommand.Throttle;
            float pitchIn = _currentEW.IsFailsafeTriggered ? 0f : _activeCommand.Pitch;
            float yawIn = _currentEW.IsFailsafeTriggered ? 0f : _activeCommand.Yaw;
            float rollIn = _currentEW.IsFailsafeTriggered ? 0f : _activeCommand.Roll;

            // 4. Uçuş modu ve PID hesaplaması
            Vector3 targetRatesDeg = _modeManager.ComputeTargetAngularRatesDeg(
                pitchIn, yawIn, rollIn, transform.rotation, droneProfile.PidPreset);

            Vector3 localAngVelDeg = transform.InverseTransformDirection(_rb.angularVelocity) * Mathf.Rad2Deg;

            float pitchOut = _pitchPid.Update(targetRatesDeg.x, localAngVelDeg.x, droneProfile.PidPreset.PitchGains, dt);
            float yawOut = _yawPid.Update(targetRatesDeg.y, localAngVelDeg.y, droneProfile.PidPreset.YawGains, dt);
            float rollOut = _rollPid.Update(targetRatesDeg.z, localAngVelDeg.z, droneProfile.PidPreset.RollGains, dt);

            // 5. Motor mikseri ve batarya adımı
            _motorMixer.Mix(throttle, pitchOut, rollOut, yawOut, droneProfile.MotorResponseTimeSeconds, dt);
            _battery.Step(_motorMixer.AverageOutput, true, droneProfile, dt);

            // 6. 6-DOF İtki, tork ve aerodinamik kuvvetler
            ApplyPropulsionAndAerodynamics(dt, throttle);

            // 7. Telemetri yayını
            Vector3 pidError = new(_pitchPid.LastError, _yawPid.LastError, _rollPid.LastError);
            PublishTelemetry(pidError);
        }

        private void ApplyPropulsionAndAerodynamics(float dt, float throttle)
        {
            float groundEffect = _aerodynamics.ComputeGroundEffectMultiplier(
                transform.position, -transform.up, droneProfile, groundLayerMask);
            float efficiency = _battery.ThrustEfficiency * groundEffect;

            float maxMotorThrust = droneProfile.MaxThrustPerMotorNewtons * efficiency;
            float[] m = _motorMixer.MotorOutputs;

            float totalThrust = (m[0] + m[1] + m[2] + m[3]) * maxMotorThrust;
            _rb.AddForce(transform.up * totalThrust, ForceMode.Force);

            // Quad-X kol momenti üzerinden Pitch/Roll/Yaw torkları
            float arm = droneProfile.ArmLengthMeters;
            float pitchTorque = ((m[1] + m[2]) - (m[0] + m[3])) * maxMotorThrust * arm;
            float rollTorque = ((m[2] + m[3]) - (m[0] + m[1])) * maxMotorThrust * arm;
            float yawTorque = ((m[1] + m[3]) - (m[0] + m[2])) * maxMotorThrust * droneProfile.YawTorqueFactor;

            Vector3 windVelocity = EnvironmentRegistry.SampleAggregateWind(transform.position, Time.time);

            Vector3 propwash = _aerodynamics.ComputePropwashTorque(transform, _rb.linearVelocity - windVelocity, throttle, droneProfile, Time.time);
            Vector3 windTorque = _aerodynamics.ComputeWindTurbulenceTorque(windVelocity, droneProfile, Time.time);
            _rb.AddRelativeTorque(new Vector3(pitchTorque, yawTorque, rollTorque) + propwash + windTorque, ForceMode.Force);

            Vector3 drag = _aerodynamics.ComputeDragForce(transform, _rb.linearVelocity, droneProfile, windVelocity);
            _rb.AddForce(drag, ForceMode.Force);
        }

        private void EnqueueInputWithLatency(float throttle, float pitch, float yaw, float roll)
        {
            float delaySeconds = Mathf.Max(0f, _currentEW.ControlLatencyMs * 0.001f);
            _latencyBuffer.Enqueue(new DelayedCommand
            {
                ExecuteTime = Time.time + delaySeconds,
                Throttle = throttle,
                Pitch = pitch,
                Yaw = yaw,
                Roll = roll
            });
        }

        private void ConsumeDelayedCommand()
        {
            while (_latencyBuffer.Count > 0 && _latencyBuffer.Peek().ExecuteTime <= Time.time)
            {
                _activeCommand = _latencyBuffer.Dequeue();
            }
        }

        private void HandleFlightModeSelected(FlightMode mode)
        {
            _modeManager.SetMode(mode);
        }

        private void HandleArmToggled()
        {
            _isArmed = !_isArmed;
            if (!_isArmed)
            {
                _pitchPid.Reset();
                _rollPid.Reset();
                _yawPid.Reset();
                _motorMixer.CutMotors();
            }
        }

        public void ResetDrone()
        {
            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
            transform.SetPositionAndRotation(_spawnPosition, _spawnRotation);

            _pitchPid.Reset();
            _rollPid.Reset();
            _yawPid.Reset();
            _motorMixer.CutMotors();
            _latencyBuffer.Clear();
            _battery.Reset(droneProfile);
            inputReader?.ResetThrottle();
        }

        private void PublishTelemetry(Vector3 pidError)
        {
            if (telemetryChannel == null) return;

            Vector3 horizontalVel = new(_rb.linearVelocity.x, 0f, _rb.linearVelocity.z);
            var data = new FlightTelemetryData
            {
                TimestampSeconds = Time.time,
                IsArmed = _isArmed,
                CurrentFlightMode = _modeManager.CurrentMode,
                Position = transform.position,
                Velocity = _rb.linearVelocity,
                AngularVelocityDeg = transform.InverseTransformDirection(_rb.angularVelocity) * Mathf.Rad2Deg,
                EulerAngles = transform.eulerAngles,
                PidError = pidError,
                AltitudeMeters = transform.position.y,
                GroundSpeedMps = horizontalVel.magnitude,
                ThrottleNormalized = _activeCommand.Throttle,
                BatteryVoltage = _battery.PackVoltage,
                CellVoltage = _battery.CellVoltage,
                CurrentDrawAmps = _battery.CurrentDrawAmps,
                ConsumedMah = _battery.ConsumedMah,
                IsLowBattery = _battery.IsLowVoltage,
                EWStatus = _currentEW
            };

            telemetryChannel.RaiseEvent(data);
        }
    }
}
