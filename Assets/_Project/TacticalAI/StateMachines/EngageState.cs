using UnityEngine;

namespace Alaca.TacticalAI.StateMachines
{
    /// <summary>
    /// Nokta hava savunma veya silahlı eskort araçlarının tehdide yönelme ve angajman durumu.
    /// </summary>
    public class EngageState : IAIState
    {
        private readonly ConvoyVehicleAI _owner;

        public EngageState(ConvoyVehicleAI owner)
        {
            _owner = owner;
        }

        public void Enter()
        {
            _owner.SetMovementSpeed(_owner.PatrolSpeed * 0.5f);
        }

        public void Tick(float deltaTime)
        {
            if (_owner.DetectedThreat == null)
            {
                _owner.TransitionToPatrol();
                return;
            }

            if (_owner.DistanceToThreat > _owner.EngageRange * 1.15f)
            {
                _owner.TransitionToEvade();
                return;
            }

            _owner.AimTurretAt(_owner.DetectedThreat.position, deltaTime);
        }

        public void Exit() { }
    }
}
