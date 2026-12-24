using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using HelloDev.Bootstrap;
using UnityEngine;

namespace PunkGame
{
    public class EncounterArea : MonoBehaviour
    {
        [SerializeField] private TriggerCollider trigger;

        private void OnEnable()
        {
            trigger.AgentEntered.AddListener(OnAgentEntered);
            trigger.AgentExited.AddListener(OnAgentExited);
        }

        private void OnDisable()
        {
            trigger.AgentEntered.RemoveListener(OnAgentEntered);
            trigger.AgentExited.RemoveListener(OnAgentExited);
        }
        

        private void OnAgentExited(GameObject player)
        {
            HelloDev.Logging.Logger.Log("Encounters", $"Player {player.name} left encounter area {gameObject.name}", this);
        }

        private void OnAgentEntered(GameObject player)
        {
            HelloDev.Logging.Logger.Log("Encounters", $"Player {player.name} entered encounter area {gameObject.name}", this);
        }
    }
}