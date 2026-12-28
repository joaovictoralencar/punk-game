using System.Threading;
using Cysharp.Threading.Tasks;
using HelloDev.Bootstrap;
using PunkGame.Data;
using UnityEngine;

namespace PunkGame
{
    public class EncounterArea : BootstrapSystemBehaviour
    {
        [SerializeField] private TriggerCollider _trigger;
        [SerializeField] private EncounterAreaData _data;
        [SerializeField] private Transform _spawnPoint;

        private IEncounterAreaService _service;

        private void OnEnable()
        {
            _trigger.AgentEntered.AddListener(OnAgentEntered);
            _trigger.AgentExited.AddListener(OnAgentExited);
        }

        private void OnDisable()
        {
            _trigger.AgentEntered.RemoveListener(OnAgentEntered);
            _trigger.AgentExited.RemoveListener(OnAgentExited);
        }

        protected override async UniTask OnInitializeAsync(CancellationToken cancellationToken)
        {
            _service = await Context.WaitForAsync<IEncounterAreaService>(cancellationToken);
        }

        private void OnAgentEntered(GameObject player)
        {
            HelloDev.Logging.Logger.Log("Encounters", $"Player {player.name} entered encounter area {gameObject.name}", this);
            _service.RaisePlayerEnteredCombatArea(player, _data);
        }

        private void OnAgentExited(GameObject player)
        {
            HelloDev.Logging.Logger.Log("Encounters", $"Player {player.name} left encounter area {gameObject.name}", this);
            _service.RaisePlayerExitedCombatArea(player, _data);
        }
    }
}