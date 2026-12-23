using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Events;

namespace PunkGame
{
    public class TriggerCollider : MonoBehaviour
    {
        [SerializeField] private LayerMask _agentsLayer;
        [ReadOnly, SerializeField] private List<GameObject> agentsInRange;

        public UnityEvent<GameObject> AgentEntered = new();
        public UnityEvent<GameObject> AgentExited = new();

        private void OnTriggerEnter(Collider other)
        {
            if (other == null || other.isTrigger) return;

            bool isInMask = (_agentsLayer.value & (1 << other.gameObject.layer)) != 0;
            if (!isInMask) return;

            if (agentsInRange.Contains(other.gameObject)) return;
            agentsInRange.Add(other.gameObject);
            AgentEntered?.Invoke(other.gameObject);
        }

        private void OnTriggerExit(Collider other)
        {
            if (other == null || other.isTrigger) return;
            bool isInMask = (_agentsLayer.value & (1 << other.gameObject.layer)) != 0;
            if (!isInMask) return;
            if (agentsInRange.Contains(other.gameObject))
            {
                agentsInRange.Remove(other.gameObject);
                AgentExited?.Invoke(other.gameObject);
            }
        }

        private void OnDisable()
        {
            agentsInRange.Clear();
        }
    }
}