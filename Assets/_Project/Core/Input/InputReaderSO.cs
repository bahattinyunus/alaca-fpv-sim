using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Alaca.Core.Events;

namespace Alaca.Core.Input
{
    /// <summary>
    /// Unity New Input System tabanlı Mode 2 radyo kumanda (ELRS/Crossfire HID),
    /// Gamepad ve Klavye girişlerini tek arayüzde toplayan ScriptableObject okuyucu.
    /// </summary>
    [CreateAssetMenu(menuName = "Alaca/Input/Input Reader", fileName = "InputReader")]
    public class InputReaderSO : ScriptableObject
    {
        [Header("Input Action Asset")]
        [SerializeField] private InputActionAsset inputActions;

        [Header("Keyboard Throttle Tuning")]
        [SerializeField, Range(0.2f, 3f)] private float keyboardThrottleRate = 1.2f;
        [SerializeField] private bool useSelfCenteringThrottle;

        public float Throttle { get; private set; }
        public float Yaw { get; private set; }
        public float Pitch { get; private set; }
        public float Roll { get; private set; }

        public event Action<FlightMode> OnFlightModeSelected;
        public event Action OnCameraModeCycled;
        public event Action OnArmToggled;
        public event Action OnOsdToggled;
        public event Action OnResetRequested;
        public event Action OnWeatherCycled;

        private InputAction _throttleAction;
        private InputAction _yawAction;
        private InputAction _pitchAction;
        private InputAction _rollAction;
        private InputAction _modeAcroAction;
        private InputAction _modeAngleAction;
        private InputAction _modeHorizonAction;
        private InputAction _cameraCycleAction;
        private InputAction _armToggleAction;
        private InputAction _osdToggleAction;
        private InputAction _resetAction;
        private InputAction _weatherCycleAction;

        private bool _isBound;

        public void Enable()
        {
            if (inputActions == null)
            {
                Debug.LogWarning("[Alaca.Core] InputReaderSO: InputActionAsset atanmamış.");
                return;
            }

            var flightMap = inputActions.FindActionMap("Flight", throwIfNotFound: false);
            if (flightMap == null)
            {
                Debug.LogError("[Alaca.Core] 'Flight' ActionMap bulunamadı.");
                return;
            }

            if (!_isBound)
            {
                _throttleAction = flightMap.FindAction("Throttle");
                _yawAction = flightMap.FindAction("Yaw");
                _pitchAction = flightMap.FindAction("Pitch");
                _rollAction = flightMap.FindAction("Roll");

                _modeAcroAction = flightMap.FindAction("ModeAcro");
                _modeAngleAction = flightMap.FindAction("ModeAngle");
                _modeHorizonAction = flightMap.FindAction("ModeHorizon");
                _cameraCycleAction = flightMap.FindAction("CycleCamera");
                _armToggleAction = flightMap.FindAction("ToggleArm");
                _osdToggleAction = flightMap.FindAction("ToggleOSD");
                _resetAction = flightMap.FindAction("ResetDrone");
                _weatherCycleAction = flightMap.FindAction("CycleWeather");

                BindCallbacks();
                _isBound = true;
            }

            flightMap.Enable();
        }

        public void Disable()
        {
            if (inputActions == null)
            {
                return;
            }

            var flightMap = inputActions.FindActionMap("Flight", throwIfNotFound: false);
            flightMap?.Disable();

            if (_isBound)
            {
                UnbindCallbacks();
                _isBound = false;
            }
        }

        /// <summary>
        /// Her Update veya FixedUpdate adımında analog eksen değerlerini günceller.
        /// </summary>
        public void PollAxes(float deltaTime)
        {
            if (!_isBound)
            {
                return;
            }

            float rawThrottle = _throttleAction != null ? _throttleAction.ReadValue<float>() : 0f;
            if (useSelfCenteringThrottle)
            {
                Throttle = Mathf.Clamp01((rawThrottle + 1f) * 0.5f);
            }
            else if (_throttleAction != null && _throttleAction.activeControl?.device is Keyboard)
            {
                Throttle = Mathf.Clamp01(Throttle + rawThrottle * keyboardThrottleRate * deltaTime);
            }
            else
            {
                Throttle = Mathf.Clamp01((rawThrottle + 1f) * 0.5f);
            }

            Yaw = _yawAction != null ? Mathf.Clamp(_yawAction.ReadValue<float>(), -1f, 1f) : 0f;
            Pitch = _pitchAction != null ? Mathf.Clamp(_pitchAction.ReadValue<float>(), -1f, 1f) : 0f;
            Roll = _rollAction != null ? Mathf.Clamp(_rollAction.ReadValue<float>(), -1f, 1f) : 0f;
        }

        public void ResetThrottle()
        {
            Throttle = 0f;
        }

        private void BindCallbacks()
        {
            if (_modeAcroAction != null) _modeAcroAction.performed += HandleAcro;
            if (_modeAngleAction != null) _modeAngleAction.performed += HandleAngle;
            if (_modeHorizonAction != null) _modeHorizonAction.performed += HandleHorizon;
            if (_cameraCycleAction != null) _cameraCycleAction.performed += HandleCameraCycle;
            if (_armToggleAction != null) _armToggleAction.performed += HandleArmToggle;
            if (_osdToggleAction != null) _osdToggleAction.performed += HandleOsdToggle;
            if (_resetAction != null) _resetAction.performed += HandleReset;
            if (_weatherCycleAction != null) _weatherCycleAction.performed += HandleWeatherCycle;
        }

        private void UnbindCallbacks()
        {
            if (_modeAcroAction != null) _modeAcroAction.performed -= HandleAcro;
            if (_modeAngleAction != null) _modeAngleAction.performed -= HandleAngle;
            if (_modeHorizonAction != null) _modeHorizonAction.performed -= HandleHorizon;
            if (_cameraCycleAction != null) _cameraCycleAction.performed -= HandleCameraCycle;
            if (_armToggleAction != null) _armToggleAction.performed -= HandleArmToggle;
            if (_osdToggleAction != null) _osdToggleAction.performed -= HandleOsdToggle;
            if (_resetAction != null) _resetAction.performed -= HandleReset;
            if (_weatherCycleAction != null) _weatherCycleAction.performed -= HandleWeatherCycle;
        }

        private void HandleAcro(InputAction.CallbackContext _) => OnFlightModeSelected?.Invoke(FlightMode.Acro);
        private void HandleAngle(InputAction.CallbackContext _) => OnFlightModeSelected?.Invoke(FlightMode.Angle);
        private void HandleHorizon(InputAction.CallbackContext _) => OnFlightModeSelected?.Invoke(FlightMode.Horizon);
        private void HandleCameraCycle(InputAction.CallbackContext _) => OnCameraModeCycled?.Invoke();
        private void HandleArmToggle(InputAction.CallbackContext _) => OnArmToggled?.Invoke();
        private void HandleOsdToggle(InputAction.CallbackContext _) => OnOsdToggled?.Invoke();
        private void HandleReset(InputAction.CallbackContext _) => OnResetRequested?.Invoke();
        private void HandleWeatherCycle(InputAction.CallbackContext _) => OnWeatherCycled?.Invoke();
    }
}
