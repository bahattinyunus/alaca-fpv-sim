using UnityEngine;
using UnityEngine.AI;

namespace Alaca.TacticalAI.StateMachines
{
    /// <summary>
    /// Hava tehdidi (FPV drone) algılandığında hızlanma ve zikzak kaçınma manevrası durumu.
    /// </summary>
    public class EvadeState : IAIState
    {
        private readonly ConvoyVehicleAI _owner;
        private float _repathTimer;

        public EvadeState(ConvoyVehicleAI owner)
        {
            _owner = owner;
        }

        public void Enter()
        {
            _owner.SetMovementSpeed(_owner.EvadeSpeed);
            _repathTimer = 0f;
        }

        public void Tick(float deltaTime)
        {
            if (_owner.DetectedThreat == null)
            {
                _owner.TransitionToPatrol();
                return;
            }

            if (_owner.CanEngageThreat && _owner.DistanceToThreat <= _owner.EngageRange)
            {
                _owner.TransitionToEngage();
                return;
            }

            _repathTimer -= deltaTime;
            if (_repathTimer <= 0f)
            {
                _repathTimer = 1.25f;
                PickEvasivePoint();
            }
        }

        public void Exit() { }

        private void PickEvasivePoint()
        {
            if (!_owner.Agent.isOnNavMesh || _owner.DetectedThreat == null)
            {
                return;
            }

            Vector3 away = (_owner.transform.position - _owner.DetectedThreat.position).normalized;
            away.y = 0f;
            Vector3 lateral = Vector3.Cross(Vector3.up, away) * (Random.value > 0.5f ? 1f : -1f);
            Vector3 candidate = _owner.transform.position + (away * 22f + lateral * 14f);

            if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 18f, NavMesh.AllAreas))
            {
                _owner.Agent.SetDestination(hit.position);
            }
        }
    }
}
