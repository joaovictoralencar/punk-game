using UnityEngine;

namespace PunkGame.VFX
{
    [DisallowMultipleComponent]
    public sealed class HitVFXSurface : MonoBehaviour
    {
        [Tooltip("Optional impact prefab used instead of the attacking weapon's default.")]
        [SerializeField]
        private GameObject _impactPrefabOverride;

        [Tooltip("Optional text prefab variants used instead of the attacking weapon's defaults.")]
        [SerializeField]
        private GameObject[] _textPrefabOverrides;

        public GameObject ImpactPrefabOverride => _impactPrefabOverride;
        public GameObject[] TextPrefabOverrides => _textPrefabOverrides;
    }
}
