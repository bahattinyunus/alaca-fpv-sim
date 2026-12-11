using UnityEngine;
using Alaca.FlightPhysics.Data;

namespace Alaca.FlightPhysics.Propulsion
{
    /// <summary>
    /// LiPo batarya deşarj eğrisi, yüksek akımda voltaj düşümü (voltage sag) ve mAh tüketimi simülasyonu.
    /// </summary>
    public class BatterySimulator
    {
        private const float FullCellVoltage = 4.20f;
        private const float NominalCellVoltage = 3.70f;
        private const float EmptyCellVoltage = 3.20f;

        public float ConsumedMah { get; private set; }
        public float CurrentDrawAmps { get; private set; }
        public float PackVoltage { get; private set; }
        public float CellVoltage { get; private set; }
        public bool IsLowVoltage { get; private set; }
        public bool IsDepleted { get; private set; }

        /// <summary>
        /// Batarya voltajına bağlı efektif itki çarpanı (düşük voltajda maksimum itki azalır).
        /// </summary>
        public float ThrustEfficiency => Mathf.Clamp(CellVoltage / FullCellVoltage, 0.55f, 1f);

        public void Reset(DroneProfileSO profile)
        {
            ConsumedMah = 0f;
            CurrentDrawAmps = profile != null ? profile.IdleCurrentAmps : 2f;
            CellVoltage = FullCellVoltage;
            PackVoltage = CellVoltage * (profile != null ? profile.CellCount : 6);
            IsLowVoltage = false;
            IsDepleted = false;
        }

        public void Step(float averageMotorOutput, bool isArmed, DroneProfileSO profile, float deltaTime)
        {
            if (profile == null)
            {
                return;
            }

            float loadFactor = isArmed ? Mathf.Pow(Mathf.Clamp01(averageMotorOutput), 1.65f) : 0f;
            CurrentDrawAmps = profile.IdleCurrentAmps + loadFactor * profile.MaxCurrentDrawAmps;

            // mAh = A * 1000 * (dt / 3600)
            ConsumedMah += CurrentDrawAmps * (deltaTime / 3.6f);
            float stateOfCharge = Mathf.Clamp01(1f - (ConsumedMah / Mathf.Max(100f, profile.CapacityMah)));

            // Basitleştirilmiş LiPo açık devre voltaj (OCV) eğrisi
            float openCircuitCellV = stateOfCharge > 0.2f
                ? Mathf.Lerp(NominalCellVoltage, FullCellVoltage, (stateOfCharge - 0.2f) / 0.8f)
                : Mathf.Lerp(EmptyCellVoltage, NominalCellVoltage, stateOfCharge / 0.2f);

            // Yük altında voltaj düşümü (V_sag = I * R_internal)
            float totalSagV = CurrentDrawAmps * profile.InternalResistanceOhms;
            float cellSagV = totalSagV / Mathf.Max(1, profile.CellCount);

            CellVoltage = Mathf.Max(2.8f, openCircuitCellV - cellSagV);
            PackVoltage = CellVoltage * profile.CellCount;

            IsLowVoltage = CellVoltage <= profile.LowCellVoltageWarning;
            IsDepleted = CellVoltage <= profile.CriticalCellVoltage || stateOfCharge <= 0.01f;
        }
    }
}
