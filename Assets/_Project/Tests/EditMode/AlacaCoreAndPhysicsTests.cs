using NUnit.Framework;
using UnityEngine;
using Alaca.Core.Events;
using Alaca.Core.Interfaces;
using Alaca.FlightPhysics.Controllers;
using Alaca.FlightPhysics.Data;
using Alaca.FlightPhysics.Propulsion;

namespace Alaca.Tests.EditMode
{
    public class AlacaCoreAndPhysicsTests
    {
        private sealed class MockJammer : IJammerSource
        {
            public bool IsActive { get; set; } = true;
            public JammerType Type { get; set; } = JammerType.Omnidirectional;
            public Vector3 Position { get; set; } = Vector3.zero;
            public float EffectiveRadius { get; set; } = 100f;
            public float TransmitPowerWatts { get; set; } = 50f;
            public float FixedIntensity { get; set; } = 0.5f;
            public float EvaluateJammingIntensity(Vector3 targetWorldPosition) => IsActive ? FixedIntensity : 0f;
        }

        private sealed class MockWind : IWindField
        {
            public bool IsActive { get; set; } = true;
            public Vector3 ConstantWind { get; set; } = new(10f, 0f, 0f);
            public Vector3 SampleWindVelocity(Vector3 worldPosition, float timeSeconds) => IsActive ? ConstantWind : Vector3.zero;
        }

        [TearDown]
        public void TearDown()
        {
            JammerRegistry.Clear();
            EnvironmentRegistry.Clear();
        }

        [Test]
        public void PIDController_ProducesPositiveOutputForPositiveError_AndClampsIntegral()
        {
            var pid = new PIDController();
            var gains = new PIDAxisGains(0.02f, 0.01f, 0.002f, 5f);

            float out1 = pid.Update(100f, 0f, gains, 0.02f);
            Assert.Greater(out1, 0f);

            for (int i = 0; i < 500; i++)
            {
                pid.Update(100f, 0f, gains, 0.02f);
            }

            // Integral clamping prevents runaway output
            float saturated = pid.Update(100f, 0f, gains, 0.02f);
            Assert.Less(saturated, 10f);
        }

        [Test]
        public void MotorMixer_AppliesQuadXThrustAndCutsOnDisarm()
        {
            var mixer = new MotorMixer();
            for (int i = 0; i < 50; i++)
            {
                mixer.Mix(0.6f, 0.1f, 0f, 0f, 0.02f, 0.02f);
            }

            Assert.Greater(mixer.AverageOutput, 0.5f);
            // Pitch command creates differential thrust between front (0) and rear (1) motors
            Assert.That(Mathf.Abs(mixer.MotorOutputs[0] - mixer.MotorOutputs[1]), Is.GreaterThan(0.001f));

            mixer.CutMotors();
            Assert.AreEqual(0f, mixer.AverageOutput, 0.0001f);
        }

        [Test]
        public void BatterySimulator_ConsumesMahAndSagsUnderLoad()
        {
            var profile = ScriptableObject.CreateInstance<DroneProfileSO>();
            var battery = new BatterySimulator();
            battery.Reset(profile);

            float initialVoltage = battery.PackVoltage;
            for (int i = 0; i < 200; i++)
            {
                battery.Step(0.85f, true, profile, 0.05f);
            }

            Assert.Greater(battery.ConsumedMah, 0f);
            Assert.Less(battery.PackVoltage, initialVoltage);
            Object.DestroyImmediate(profile);
        }

        [Test]
        public void Aerodynamics_RespondsToWindFieldVelocity()
        {
            var profile = ScriptableObject.CreateInstance<DroneProfileSO>();
            var go = new GameObject("TestDroneBody");
            var aero = new Aerodynamics();

            var wind = new MockWind { ConstantWind = new Vector3(12f, 0f, 0f) };
            EnvironmentRegistry.RegisterWind(wind);

            Vector3 sampled = EnvironmentRegistry.SampleAggregateWind(Vector3.zero, 0f);
            Vector3 drag = aero.ComputeDragForce(go.transform, Vector3.zero, profile, sampled);

            // Wind blowing in +X pushes stationary drone in +X
            Assert.Greater(drag.x, 0.5f);

            Object.DestroyImmediate(go);
            Object.DestroyImmediate(profile);
        }

        [Test]
        public void JammerRegistry_AggregatesJammingAndTriggersFailsafeAndSpoofing()
        {
            var j1 = new MockJammer { FixedIntensity = 0.7f, Type = JammerType.Omnidirectional };
            var j2 = new MockJammer { FixedIntensity = 0.7f, Type = JammerType.GnssSpoofer };
            JammerRegistry.Register(j1);
            JammerRegistry.Register(j2);

            EWStatusData status = JammerRegistry.EvaluateAggregateEW(Vector3.zero, failsafeThreshold: 0.88f);

            // 1 - (1-0.7)*(1-0.7) = 0.91 >= 0.88
            Assert.AreEqual(0.91f, status.JammingIntensity, 0.001f);
            Assert.IsTrue(status.IsFailsafeTriggered);
            Assert.IsTrue(status.IsGnssSpoofed);
            Assert.Less(status.LinkQualityPercent, 20f);
            Assert.Greater(status.ControlLatencyMs, 250f);
        }

        [Test]
        public void DamageInfo_EffectivePenetrationDecreasesWithObliqueAngle()
        {
            var direct = new DamageInfo { ArmorPenetrationMm = 100f, ImpactAngleDegrees = 0f };
            var oblique = new DamageInfo { ArmorPenetrationMm = 100f, ImpactAngleDegrees = 60f };

            Assert.AreEqual(100f, direct.EffectivePenetration, 0.1f);
            Assert.AreEqual(50f, oblique.EffectivePenetration, 0.1f);
        }
    }
}
