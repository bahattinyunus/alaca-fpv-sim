namespace Alaca.TacticalAI.StateMachines
{
    public interface IAIState
    {
        void Enter();
        void Tick(float deltaTime);
        void Exit();
    }

    /// <summary>
    /// Taktiksel birimler (konvoy, radar, hava savunma) için hafif Sonlu Durum Makinesi (FSM).
    /// </summary>
    public class AIStateMachine
    {
        public IAIState CurrentState { get; private set; }

        public void ChangeState(IAIState nextState)
        {
            if (CurrentState == nextState)
            {
                return;
            }

            CurrentState?.Exit();
            CurrentState = nextState;
            CurrentState?.Enter();
        }

        public void Tick(float deltaTime)
        {
            CurrentState?.Tick(deltaTime);
        }
    }
}
