using System;
using UnityEngine;

namespace Alaca.Core.Events
{
    [CreateAssetMenu(menuName = "Alaca/Events/Void Event Channel", fileName = "VoidEventChannel")]
    public class VoidEventChannelSO : ScriptableObject
    {
        public event Action OnEventRaised;

        public void RaiseEvent()
        {
            OnEventRaised?.Invoke();
        }
    }
}
