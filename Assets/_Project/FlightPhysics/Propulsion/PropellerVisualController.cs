using UnityEngine;
using Alaca.FlightPhysics.Controllers;

namespace Alaca.FlightPhysics.Propulsion
{
    /// <summary>
    /// DroneFlightController motor çıkışlarına göre 4 pervane görselini (CW/CCW yönlerinde) döndürür.
    /// </summary>
    public class PropellerVisualController : MonoBehaviour
    {
        [SerializeField] private DroneFlightController flightController;
        [SerializeField] private Transform[] propellers = new Transform[4];
        [SerializeField] private float maxVisualRpmDegPerSec = 4200f;

        // MotorMixer Quad-X: M0(FR)=CCW, M1(RR)=CW, M2(RL)=CCW, M3(FL)=CW
        private static readonly float[] SpinDirections = { -1f, 1f, -1f, 1f };

        private void Awake()
        {
            if (flightController == null)
            {
                flightController = GetComponentInParent<DroneFlightController>();
            }
        }

        private void Update()
        {
            if (flightController == null || propellers == null) return;

            float[] outputs = flightController.MotorOutputs;
            if (outputs == null) return;

            int count = Mathf.Min(propellers.Length, outputs.Length);
            float dt = Time.deltaTime;

            for (int i = 0; i < count; i++)
            {
                if (propellers[i] == null) continue;
                float speed = outputs[i] * maxVisualRpmDegPerSec * SpinDirections[i % 4];
                propellers[i].Rotate(Vector3.up, speed * dt, Space.Self);
            }
        }
    }
}
