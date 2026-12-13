using UnityEngine;
using UnityEngine.AI;
using Alaca.Core.Interfaces;
using Alaca.TacticalAI.EW;

namespace Alaca.TacticalAI.StateMachines
{
    /// <summary>
    /// NavMesh üzerinde devriye gezen, radar/sensör tehdidi algıladığında kaçınma veya angajmana geçen
    /// ve IDamageable + IThermalSignature arayüzlerini uygulayan zırhlı araç yapay zekası.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class ConvoyVehicleAI : MonoBehaviour, IDamageable, IThermalSignature
    {
        [Header("Navigation & Waypoints")]
        [SerializeField] private Transform[] waypoints;
        [SerializeField] private float patrolSpeed = 8f;
        [SerializeField] private float evadeSpeed = 14f;
        [SerializeField] private float waypointTolerance = 2.5f;

        [Header("Combat & Armor")]
        [SerializeField] private float maxHealth = 250f;
        [SerializeField] private float armorThicknessMm = 45f;
        [SerializeField] private bool canEngageThreat = true;
        [SerializeField] private float engageRange = 90f;
        [SerializeField] private Transform turretTransform;
        [SerializeField] private float turretTurnSpeedDeg = 75f;

        [Header("Thermal Signature")]
        [SerializeField] private float runningEngineTempCelsius = 88f;
        [SerializeField] private float ambientTempCelsius = 20f;

        [Header("Sensors")]
        [SerializeField] private RadarSensor attachedRadar;

        private NavMeshAgent _agent;
        private AIStateMachine _stateMachine;
        private PatrolState _patrolState;
        private EvadeState _evadeState;
        private EngageState _engageState;

        public NavMeshAgent Agent => _agent;
        public Transform[] Waypoints => waypoints;
        public float PatrolSpeed => patrolSpeed;
        public float EvadeSpeed => evadeSpeed;
        public float WaypointTolerance => waypointTolerance;
        public bool CanEngageThreat => canEngageThreat;
        public float EngageRange => engageRange;
        public Transform DetectedThreat { get; private set; }
        public float DistanceToThreat => DetectedThreat != null ? Vector3.Distance(transform.position, DetectedThreat.position) : float.MaxValue;

        // IDamageable
        public float CurrentHealth { get; private set; }
        public float MaxHealth => maxHealth;
        public float ArmorThicknessMm => armorThicknessMm;
        public bool IsDestroyed => CurrentHealth <= 0f;

        // IThermalSignature
        public float TemperatureCelsius => IsDestroyed ? ambientTempCelsius + 120f : runningEngineTempCelsius;
        public float NormalizedHeat => Mathf.InverseLerp(ambientTempCelsius, 120f, TemperatureCelsius);
        public Transform ThermalTransform => transform;

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            CurrentHealth = maxHealth;

            _stateMachine = new AIStateMachine();
            _patrolState = new PatrolState(this);
            _evadeState = new EvadeState(this);
            _engageState = new EngageState(this);
        }

        private void OnEnable()
        {
            if (attachedRadar != null)
            {
                attachedRadar.OnTargetDetected += HandleTargetDetected;
                attachedRadar.OnTargetLost += HandleTargetLost;
            }
        }

        private void OnDisable()
        {
            if (attachedRadar != null)
            {
                attachedRadar.OnTargetDetected -= HandleTargetDetected;
                attachedRadar.OnTargetLost -= HandleTargetLost;
            }
        }

        private void Start()
        {
            _stateMachine.ChangeState(_patrolState);
        }

        private void Update()
        {
            if (IsDestroyed)
            {
                return;
            }

            _stateMachine.Tick(Time.deltaTime);
        }

        public void SetMovementSpeed(float speed)
        {
            if (_agent != null)
            {
                _agent.speed = speed;
            }
        }

        public void TransitionToPatrol() => _stateMachine.ChangeState(_patrolState);
        public void TransitionToEvade() => _stateMachine.ChangeState(_evadeState);
        public void TransitionToEngage() => _stateMachine.ChangeState(_engageState);

        public void AimTurretAt(Vector3 worldPoint, float deltaTime)
        {
            if (turretTransform == null) return;

            Vector3 dir = worldPoint - turretTransform.position;
            if (dir.sqrMagnitude < 0.01f) return;

            Quaternion targetRot = Quaternion.LookRotation(dir.normalized, Vector3.up);
            turretTransform.rotation = Quaternion.RotateTowards(turretTransform.rotation, targetRot, turretTurnSpeedDeg * deltaTime);
        }

        public void ApplyDamage(DamageInfo damageInfo)
        {
            if (IsDestroyed) return;

            float penetrationRatio = armorThicknessMm <= 0.1f
                ? 1f
                : Mathf.Clamp01(damageInfo.EffectivePenetration / armorThicknessMm);

            // Zırhı tam delemeyen vuruşlar düşük spalling hasarı bırakır
            float finalDamage = damageInfo.BaseDamage * Mathf.Lerp(0.15f, 1f, penetrationRatio);
            CurrentHealth = Mathf.Max(0f, CurrentHealth - finalDamage);

            if (IsDestroyed)
            {
                HandleDestroyed();
            }
        }

        private void HandleDestroyed()
        {
            if (_agent != null && _agent.isOnNavMesh)
            {
                _agent.isStopped = true;
            }

            if (attachedRadar != null)
            {
                attachedRadar.enabled = false;
            }

            SpawnDestroyedSmokePlume();
        }

        private void SpawnDestroyedSmokePlume()
        {
            var smokeObj = new GameObject("DestroyedVehicleSmoke");
            smokeObj.transform.SetParent(transform, false);
            smokeObj.transform.localPosition = new Vector3(0f, 1.7f, -1.5f);

            var ps = smokeObj.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 3.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.8f, 3.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(1.0f, 2.4f);
            main.startColor = new Color(0.12f, 0.12f, 0.12f, 0.72f);

            var emission = ps.emission;
            emission.rateOverTime = 14f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 18f;
            shape.radius = 0.6f;

            ps.Play();
        }

        private void HandleTargetDetected(Transform threat) => DetectedThreat = threat;

        private void HandleTargetLost(Transform threat)
        {
            if (DetectedThreat == threat)
            {
                DetectedThreat = null;
            }
        }
    }
}
