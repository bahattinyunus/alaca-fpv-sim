using System;
using System.Collections.Generic;
using UnityEngine;
using Alaca.Core.Interfaces;

namespace Alaca.Core.Events
{
    public enum WeatherPreset
    {
        ClearDay = 0,
        OvercastWindy = 1,
        HeavyFog = 2,
        NightOps = 3,
        Storm = 4
    }

    [Serializable]
    public struct EnvironmentStateData
    {
        public WeatherPreset Preset;
        public Vector3 BaseWindVelocityMps;
        public float AmbientTemperatureCelsius;
        public float FogDensity;
        public float TimeOfDayHours;
        public bool IsNightOperation;
    }

    /// <summary>
    /// Modüller arası doğrudan referans olmadan rüzgar alanlarını ve çevre durumunu yöneten merkezi kayıt.
    /// </summary>
    public static class EnvironmentRegistry
    {
        private static readonly HashSet<IWindField> WindFields = new();

        public static int ActiveWindFieldCount => WindFields.Count;

        public static EnvironmentStateData CurrentEnvironment { get; private set; } = new()
        {
            Preset = WeatherPreset.ClearDay,
            BaseWindVelocityMps = Vector3.zero,
            AmbientTemperatureCelsius = 20f,
            FogDensity = 0.002f,
            TimeOfDayHours = 13.5f,
            IsNightOperation = false
        };

        public static void RegisterWind(IWindField field)
        {
            if (field != null)
            {
                WindFields.Add(field);
            }
        }

        public static void UnregisterWind(IWindField field)
        {
            if (field != null)
            {
                WindFields.Remove(field);
            }
        }

        public static void Clear()
        {
            WindFields.Clear();
        }

        public static void SetEnvironmentState(EnvironmentStateData state)
        {
            CurrentEnvironment = state;
        }

        public static Vector3 SampleAggregateWind(Vector3 worldPosition, float timeSeconds)
        {
            if (WindFields.Count == 0)
            {
                return Vector3.zero;
            }

            Vector3 totalWind = Vector3.zero;
            foreach (var field in WindFields)
            {
                if (field == null || !field.IsActive)
                {
                    continue;
                }

                totalWind += field.SampleWindVelocity(worldPosition, timeSeconds);
            }

            return totalWind;
        }
    }
}
