using UnityEngine;
using Alaca.Core.Events;
using Alaca.Core.Input;

namespace Alaca.SensorsAndHUD.UI
{
    /// <summary>
    /// EO (Standart FPV), Termal (White-Hot / Black-Hot) ve Gece Görüşü (NVG) kamera modları arasında geçiş yapar.
    /// </summary>
    public class CameraSensorController : MonoBehaviour
    {
        private static readonly int SensorModeShaderId = Shader.PropertyToID("_AlacaSensorMode");

        [Header("Core References")]
        [SerializeField] private InputReaderSO inputReader;
        [SerializeField] private CameraModeChannelSO cameraModeChannel;

        [Header("Camera Settings")]
        [SerializeField] private Camera fpvCamera;
        [SerializeField, Range(90f, 155f)] private float eoFieldOfView = 135f;
        [SerializeField, Range(40f, 120f)] private float thermalFieldOfView = 85f;
        [SerializeField, Range(60f, 130f)] private float nvgFieldOfView = 105f;

        private CameraSensorMode _currentMode = CameraSensorMode.ElectroOptical;

        public CameraSensorMode CurrentMode => _currentMode;

        private void Awake()
        {
            if (fpvCamera == null)
            {
                fpvCamera = Camera.main;
            }

            ApplySensorMode(_currentMode);
        }

        private void OnEnable()
        {
            if (inputReader != null)
            {
                inputReader.OnCameraModeCycled += CycleMode;
            }
        }

        private void OnDisable()
        {
            if (inputReader != null)
            {
                inputReader.OnCameraModeCycled -= CycleMode;
            }

            Shader.SetGlobalFloat(SensorModeShaderId, 0f);
        }

        public void CycleMode()
        {
            int next = ((int)_currentMode + 1) % 4;
            ApplySensorMode((CameraSensorMode)next);
        }

        public void ApplySensorMode(CameraSensorMode mode)
        {
            _currentMode = mode;
            Shader.SetGlobalFloat(SensorModeShaderId, (float)mode);

            if (fpvCamera != null)
            {
                fpvCamera.fieldOfView = mode switch
                {
                    CameraSensorMode.ElectroOptical => eoFieldOfView,
                    CameraSensorMode.ThermalWhiteHot => thermalFieldOfView,
                    CameraSensorMode.ThermalBlackHot => thermalFieldOfView,
                    CameraSensorMode.NightVision => nvgFieldOfView,
                    _ => eoFieldOfView
                };
            }

            cameraModeChannel?.RaiseEvent(mode);
        }
    }
}
