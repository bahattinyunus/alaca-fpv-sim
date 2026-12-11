using UnityEngine;

namespace Alaca.FlightPhysics.Data
{
    public enum DroneAirframeClass
    {
        FiveInchFreestyle,
        SevenInchLongRange,
        TenInchHeavyPayload
    }

    /// <summary>
    /// Drone kütle, itki, batarya ve aerodinamik profilini tanımlayan ScriptableObject.
    /// </summary>
    [CreateAssetMenu(menuName = "Alaca/Flight/Drone Profile", fileName = "DroneProfile_5Inch")]
    public class DroneProfileSO : ScriptableObject
    {
        [Header("Airframe")]
        public string ProfileName = "ALACA-5X Tactical FPV";
        public DroneAirframeClass AirframeClass = DroneAirframeClass.FiveInchFreestyle;
        public float MassKg = 0.72f;
        public float ArmLengthMeters = 0.125f;

        [Header("Propulsion")]
        [Tooltip("Tek bir motorun tam gazda üretebileceği maksimum itki (Newton).")]
        public float MaxThrustPerMotorNewtons = 12.5f;
        public float YawTorqueFactor = 0.18f;
        [Range(0.01f, 0.25f)] public float MotorResponseTimeSeconds = 0.035f;

        [Header("Aerodynamics")]
        public Vector3 LinearDragCoefficients = new(0.28f, 0.45f, 0.28f);
        public float GroundEffectMaxHeightMeters = 0.6f;
        [Range(0f, 0.35f)] public float GroundEffectMaxBoost = 0.18f;
        [Range(0f, 2f)] public float PropwashIntensity = 0.55f;

        [Header("LiPo Battery")]
        [Range(3, 6)] public int CellCount = 6;
        public float CapacityMah = 1550f;
        public float MaxCurrentDrawAmps = 95f;
        public float IdleCurrentAmps = 2.5f;
        public float InternalResistanceOhms = 0.045f;
        public float LowCellVoltageWarning = 3.55f;
        public float CriticalCellVoltage = 3.30f;

        [Header("PID")]
        public PIDPresetSO PidPreset;
    }
}
