using Sirenix.OdinInspector;
using UnityEngine;

namespace PunkGame.Data
{
    /// <summary>
    /// Reusable surface VFX data shared by footsteps and weapon hits.
    /// </summary>
    [CreateAssetMenu(fileName = "SurfaceDefinition", menuName = "PunkGame/Feedback/Surface Definition")]
    public sealed class SurfaceDefinition : ScriptableObject
    {
        [FoldoutGroup("Footsteps")]
        [Tooltip("Optional VFX prefab spawned at the footstep contact point.")]
        [SerializeField]
        private GameObject _footstepVfxPrefab;

        [FoldoutGroup("Footsteps")]
        [Tooltip("Lifetime for the footstep VFX. Set to 0 to let the prefab manage its own lifetime.")]
        [SerializeField, MinValue(0f)]
        private float _footstepVfxLifetime = 1f;

        [FoldoutGroup("Hit Feedback")]
        [Tooltip("Optional default impact VFX spawned when this surface is struck.")]
        [SerializeField]
        private GameObject _hitImpactPrefab;

        [FoldoutGroup("Hit Feedback")]
        [Tooltip("Lifetime for the surface impact VFX. Set to 0 to let the prefab manage its own lifetime.")]
        [SerializeField, MinValue(0f)]
        private float _hitImpactLifetime = 1f;

        public GameObject FootstepVfxPrefab => _footstepVfxPrefab;
        public float FootstepVfxLifetime => _footstepVfxLifetime;
        public GameObject HitImpactPrefab => _hitImpactPrefab;
        public float HitImpactLifetime => _hitImpactLifetime;
    }
}
