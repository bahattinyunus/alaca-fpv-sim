using UnityEngine;
using Alaca.Core.Events;
using Alaca.Core.Input;

namespace Alaca.Core.Environment
{
    /// <summary>
    /// Dinamik hava durumu, sis, rüzgar ve gündüz/gece operasyon profillerini yönetir.
    /// </summary>
    public class WeatherOperationsController : MonoBehaviour
    {
        [Header("Core Channels")]
        [SerializeField] private EnvironmentStateChannelSO environmentChannel;
        [SerializeField] private InputReaderSO inputReader;

        [Header("Scene References")]
        [SerializeField] private Light sunLight;
        [SerializeField] private WindZoneField primaryWindField;

        [Header("Initial Preset")]
        [SerializeField] private WeatherPreset initialPreset = WeatherPreset.ClearDay;

        public WeatherPreset CurrentPreset { get; private set; }

        private void OnEnable()
        {
            if (inputReader != null)
            {
                inputReader.OnWeatherCycled += CycleWeatherPreset;
            }
        }

        private void OnDisable()
        {
            if (inputReader != null)
            {
                inputReader.OnWeatherCycled -= CycleWeatherPreset;
            }
        }

        private void Start()
        {
            ApplyPreset(initialPreset);
        }

        public void CycleWeatherPreset()
        {
            int next = ((int)CurrentPreset + 1) % 5;
            ApplyPreset((WeatherPreset)next);
        }

        public void ApplyPreset(WeatherPreset preset)
        {
            CurrentPreset = preset;

            EnvironmentStateData state = preset switch
            {
                WeatherPreset.ClearDay => new EnvironmentStateData
                {
                    Preset = WeatherPreset.ClearDay,
                    BaseWindVelocityMps = new Vector3(3.5f, 0f, 1.2f),
                    AmbientTemperatureCelsius = 22f,
                    FogDensity = 0.0012f,
                    TimeOfDayHours = 13.5f,
                    IsNightOperation = false
                },
                WeatherPreset.OvercastWindy => new EnvironmentStateData
                {
                    Preset = WeatherPreset.OvercastWindy,
                    BaseWindVelocityMps = new Vector3(9.5f, 0f, 3.8f),
                    AmbientTemperatureCelsius = 14f,
                    FogDensity = 0.0045f,
                    TimeOfDayHours = 16.0f,
                    IsNightOperation = false
                },
                WeatherPreset.HeavyFog => new EnvironmentStateData
                {
                    Preset = WeatherPreset.HeavyFog,
                    BaseWindVelocityMps = new Vector3(2.2f, 0f, -1.0f),
                    AmbientTemperatureCelsius = 11f,
                    FogDensity = 0.018f,
                    TimeOfDayHours = 7.5f,
                    IsNightOperation = false
                },
                WeatherPreset.NightOps => new EnvironmentStateData
                {
                    Preset = WeatherPreset.NightOps,
                    BaseWindVelocityMps = new Vector3(4.0f, 0f, -2.5f),
                    AmbientTemperatureCelsius = 6f,
                    FogDensity = 0.006f,
                    TimeOfDayHours = 23.0f,
                    IsNightOperation = true
                },
                WeatherPreset.Storm => new EnvironmentStateData
                {
                    Preset = WeatherPreset.Storm,
                    BaseWindVelocityMps = new Vector3(14.0f, 0f, 6.5f),
                    AmbientTemperatureCelsius = 9f,
                    FogDensity = 0.012f,
                    TimeOfDayHours = 18.5f,
                    IsNightOperation = false
                },
                _ => EnvironmentRegistry.CurrentEnvironment
            };

            ApplyLightingAndFog(preset, state);

            if (primaryWindField != null)
            {
                float speed = state.BaseWindVelocityMps.magnitude;
                float gust = preset == WeatherPreset.Storm ? 7.5f : preset == WeatherPreset.OvercastWindy ? 4.0f : 1.8f;
                float turb = preset == WeatherPreset.Storm ? 2.8f : preset == WeatherPreset.OvercastWindy ? 1.5f : 0.6f;
                primaryWindField.Configure(state.BaseWindVelocityMps, speed, gust, turb);
            }

            EnvironmentRegistry.SetEnvironmentState(state);
            environmentChannel?.RaiseEvent(state);
        }

        private void ApplyLightingAndFog(WeatherPreset preset, EnvironmentStateData state)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = state.FogDensity;

            switch (preset)
            {
                case WeatherPreset.ClearDay:
                    RenderSettings.fogColor = new Color(0.68f, 0.76f, 0.85f);
                    RenderSettings.ambientLight = new Color(0.32f, 0.36f, 0.42f);
                    ConfigureSun(new Vector3(48f, -35f, 0f), new Color(1.0f, 0.96f, 0.88f), 1.45f);
                    break;

                case WeatherPreset.OvercastWindy:
                    RenderSettings.fogColor = new Color(0.55f, 0.59f, 0.63f);
                    RenderSettings.ambientLight = new Color(0.28f, 0.30f, 0.33f);
                    ConfigureSun(new Vector3(32f, -20f, 0f), new Color(0.82f, 0.86f, 0.92f), 0.75f);
                    break;

                case WeatherPreset.HeavyFog:
                    RenderSettings.fogColor = new Color(0.62f, 0.66f, 0.68f);
                    RenderSettings.ambientLight = new Color(0.30f, 0.32f, 0.34f);
                    ConfigureSun(new Vector3(22f, 40f, 0f), new Color(0.88f, 0.90f, 0.92f), 0.55f);
                    break;

                case WeatherPreset.NightOps:
                    RenderSettings.fogColor = new Color(0.03f, 0.04f, 0.07f);
                    RenderSettings.ambientLight = new Color(0.05f, 0.07f, 0.11f);
                    ConfigureSun(new Vector3(28f, 145f, 0f), new Color(0.35f, 0.48f, 0.72f), 0.18f);
                    break;

                case WeatherPreset.Storm:
                    RenderSettings.fogColor = new Color(0.26f, 0.30f, 0.35f);
                    RenderSettings.ambientLight = new Color(0.16f, 0.19f, 0.23f);
                    ConfigureSun(new Vector3(24f, -65f, 0f), new Color(0.62f, 0.68f, 0.78f), 0.42f);
                    break;
            }
        }

        private void ConfigureSun(Vector3 euler, Color color, float intensity)
        {
            if (sunLight == null) return;
            sunLight.transform.rotation = Quaternion.Euler(euler);
            sunLight.color = color;
            sunLight.intensity = intensity;
        }
    }
}
