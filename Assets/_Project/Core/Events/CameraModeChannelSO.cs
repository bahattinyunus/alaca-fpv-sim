using System;
using UnityEngine;

namespace Alaca.Core.Events
{
    [CreateAssetMenu(menuName = "Alaca/Events/Camera Mode Channel", fileName = "CameraModeChannel")]
    public class CameraModeChannelSO : ScriptableObject
    {
        public event Action<CameraSensorMode> OnEventRaised;

        public CameraSensorMode LastMode { get; private set; } = CameraSensorMode.ElectroOptical;

        public void RaiseEvent(CameraSensorMode mode)
        {
            LastMode = mode;
            OnEventRaised?.Invoke(mode);
        }
    }
}
