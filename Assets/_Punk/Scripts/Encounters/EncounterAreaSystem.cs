using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using HelloDev.Bootstrap;
using UnityEngine;

namespace PunkGame
{
    public class EncounterAreaSystem : BootstrapSystemBehaviour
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

        protected override UniTask OnInitializeAsync(CancellationToken cancellationToken)
        {
            return UniTask.CompletedTask;
        }


        private void OnAgentExited(GameObject player)
        {
            if (!Initialized) return;
            HelloDev.Logging.Logger.Log("Encounters", $"Player {player.name} left encounter area {gameObject.name}", this);
        }

        private void OnAgentEntered(GameObject player)
        {
            if (!Initialized) return;
            HelloDev.Logging.Logger.Log("Encounters", $"Player {player.name} entered encounter area {gameObject.name}", this);
        }
    }
}