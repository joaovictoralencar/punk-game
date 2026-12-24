using System;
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
    }

    public interface IEncounterAreaService
    {
        public event Action<GameObject, EncounterAreaData> PlayerEnteredCombatArea;
        public event Action<GameObject, EncounterAreaData> PlayerExitedCombatArea;
    }
}