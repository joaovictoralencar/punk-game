using Unity.Cinemachine;
using UnityEngine;

namespace PunkGame
{
    [DisallowMultipleComponent]
    public sealed class GameplayContext : MonoBehaviour
    {
        [SerializeField] private CinemachineBrain _cameraBrain;

        public CinemachineBrain CameraBrain => _cameraBrain;
        public Camera OutputCamera => _cameraBrain != null ? _cameraBrain.OutputCamera : null;
    }
}
