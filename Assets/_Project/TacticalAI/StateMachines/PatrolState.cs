using UnityEngine;

namespace Alaca.TacticalAI.StateMachines
{
    /// <summary>
    /// Belirlenen waypoint rotası boyunca standart konvoy devriyesi durumu.
    /// </summary>
    public class PatrolState : IAIState
    {
        private readonly ConvoyVehicleAI _owner;
        private int _waypointIndex;

        public PatrolState(ConvoyVehicleAI owner)
        {
            _owner = owner;
        }

        public void Enter()
        {
            _owner.SetMovementSpeed(_owner.PatrolSpeed);
            MoveToCurrentWaypoint();
        }

        public void Tick(float deltaTime)
        {
            if (_owner.DetectedThreat != null)
            {
                _owner.TransitionToEvade();
                return;
            }

            if (_owner.Waypoints == null || _owner.Waypoints.Length == 0)
            {
                return;
            }

            if (!_owner.Agent.pathPending && _owner.Agent.remainingDistance <= _owner.WaypointTolerance)
            {
                _waypointIndex = (_waypointIndex + 1) % _owner.Waypoints.Length;
                MoveToCurrentWaypoint();
            }
        }

        public void Exit() { }

        private void MoveToCurrentWaypoint()
        {
            if (_owner.Waypoints == null || _owner.Waypoints.Length == 0)
            {
                return;
            }

            Transform target = _owner.Waypoints[_waypointIndex];
            if (target != null && _owner.Agent.isOnNavMesh)
            {
                _owner.Agent.SetDestination(target.position);
            }
        }
    }
}
