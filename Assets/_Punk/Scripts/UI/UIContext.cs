using Unity.Cinemachine;
using UnityEngine;

namespace PunkGame.UI
{
    [DisallowMultipleComponent]
    public sealed class UIContext : MonoBehaviour
    {
        [SerializeField] private CinemachineBrain _cameraBrain;
        [SerializeField] private RectTransform _screenSpaceRoot;

        public Camera OutputCamera => _cameraBrain != null ? _cameraBrain.OutputCamera : null;
        public RectTransform ScreenSpaceRoot => _screenSpaceRoot;
    }
}
