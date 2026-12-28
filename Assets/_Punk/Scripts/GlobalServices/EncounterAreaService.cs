using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using HelloDev.Bootstrap;
using PunkGame.Data;
using PunkGame.GlobalServices;
using UnityEngine;

namespace PunkGame
{
    public class EncounterAreaService : BootstrapServiceBehaviour<IEncounterAreaService>, IEncounterAreaService
    {
        protected override IEncounterAreaService Service => this;

        public event Action<GameObject, EncounterAreaData> PlayerEnteredCombatArea;
        public event Action<GameObject, EncounterAreaData> PlayerExitedCombatArea;

        private IEnemySpawnService _enemySpawnService;
        
        Dictionary<string, EncounterAreaData> _encounterAreaData = new Dictionary<string, EncounterAreaData>();

        protected override UniTask InitializeServiceAsync(CancellationToken cancellationToken)
        {
            _enemySpawnService = Context.Get<IEnemySpawnService>();
            return UniTask.CompletedTask;
        }

        public void SpawnEnemiesForEncounterArea(EncounterAreaData data)
        {
            //_enemySpawnService.SpawnEnemiesInRange(data.GetCurrentWaveCount(), data.SpawnPoint);
        }

        public void RaisePlayerEnteredCombatArea(GameObject player, EncounterAreaData data)
        {
            PlayerEnteredCombatArea?.Invoke(player, data);
        }

        public void RaisePlayerExitedCombatArea(GameObject player, EncounterAreaData data)
        {
            PlayerExitedCombatArea?.Invoke(player, data);
        }
    }

    public interface IEncounterAreaService
    {
        event Action<GameObject, EncounterAreaData> PlayerEnteredCombatArea;
        event Action<GameObject, EncounterAreaData> PlayerExitedCombatArea;

        void RaisePlayerEnteredCombatArea(GameObject player, EncounterAreaData data);
        void RaisePlayerExitedCombatArea(GameObject player, EncounterAreaData data);
    }
}