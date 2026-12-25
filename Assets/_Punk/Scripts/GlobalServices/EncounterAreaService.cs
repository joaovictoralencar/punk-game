using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using HelloDev.Bootstrap;
using PunkGame.Data;
using UnityEngine;

namespace PunkGame
{
    public class EncounterAreaService : BootstrapServiceBehaviour<IEncounterAreaService>, IEncounterAreaService
    {
        protected override IEncounterAreaService Service => this;

        public event Action<GameObject, EncounterAreaData> PlayerEnteredCombatArea;
        public event Action<GameObject, EncounterAreaData> PlayerExitedCombatArea;

        protected override UniTask InitializeServiceAsync(CancellationToken cancellationToken)
        {
            return UniTask.CompletedTask;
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