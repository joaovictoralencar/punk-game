using System;
using UnityEngine;

namespace PunkGame.Data
{
    [Serializable]
    public struct EncounterAreaData
    {
        public string id;

        [Min(0f)]
        public float countdownDuration;
    }
}