using System;
using System.Collections.Generic;
using PunkGame.Data;
using Sirenix.OdinInspector;
using UnityEngine;

namespace PunkGame.VFX
{
    /// <summary>
    /// Per-weapon hit feedback defaults and optional overrides for specific surfaces.
    /// </summary>
    [CreateAssetMenu(fileName = "HitFeedbackProfile", menuName = "PunkGame/Feedback/Hit Feedback Profile")]
    public sealed class HitFeedbackProfile : ScriptableObject
    {
        [Serializable]
        public sealed class SurfaceHitOverride
        {
            [Tooltip("Target surface that triggers this weapon-and-surface override.")]
            [Required]
            public SurfaceDefinition Surface;

            [Tooltip("Optional impact VFX override for this weapon hitting the surface.")]
            public GameObject ImpactPrefab;

            [Tooltip("Optional text VFX overrides for this weapon hitting the surface.")]
            public GameObject[] TextPrefabs;
        }

        [FoldoutGroup("Default Hit Feedback")]
        [Tooltip("Optional impact effect used when neither weapon-surface override nor surface defines one.")]
        [SerializeField]
        private GameObject _impactPrefab;

        [FoldoutGroup("Default Hit Feedback")]
        [Tooltip("Optional text effects. One is chosen randomly for each hit.")]
        [SerializeField]
        private GameObject[] _textPrefabs;

        [FoldoutGroup("Timing & Placement")]
        [Tooltip("Lifetime for the impact effect. Set to 0 to let the prefab manage its own lifetime.")]
        [SerializeField, MinValue(0f)]
        private float _impactLifetime = 1f;

        [FoldoutGroup("Timing & Placement")]
        [Tooltip("Lifetime for the text effect. Set to 0 to let the prefab manage its own lifetime.")]
        [SerializeField, MinValue(0f)]
        private float _textLifetime = 3f;

        [FoldoutGroup("Timing & Placement")]
        [Tooltip("Uniform multiplier applied to the text prefab's authored scale.")]
        [SerializeField, MinValue(0f)]
        private float _textScale = 0.5f;

        [FoldoutGroup("Timing & Placement")]
        [Tooltip("World-space offset applied to both effects.")]
        [SerializeField]
        private Vector3 _spawnOffset;

        [FoldoutGroup("Timing & Placement")]
        [Tooltip("Additional world-space offset applied only to the text effect.")]
        [SerializeField]
        private Vector3 _textSpawnOffset;

        [FoldoutGroup("Timing & Placement")]
        [Tooltip("Maximum random world-space offset on each axis.")]
        [SerializeField]
        private Vector3 _randomPositionOffset;

        [FoldoutGroup("Surface Overrides")]
        [Tooltip("Optional overrides applied only when this weapon strikes a matching SurfaceDefinition.")]
        [SerializeField]
        private List<SurfaceHitOverride> _surfaceOverrides = new List<SurfaceHitOverride>();

        public GameObject ImpactPrefab => _impactPrefab;
        public GameObject[] TextPrefabs => _textPrefabs;
        public float ImpactLifetime => _impactLifetime;
        public float TextLifetime => _textLifetime;
        public float TextScale => _textScale;
        public Vector3 SpawnOffset => _spawnOffset;
        public Vector3 TextSpawnOffset => _textSpawnOffset;
        public Vector3 RandomPositionOffset => _randomPositionOffset;

        /// <summary>
        /// Finds the first configured override matching <paramref name="surface"/>.
        /// </summary>
        public bool TryGetOverride(SurfaceDefinition surface, out SurfaceHitOverride match)
        {
            if (surface != null && _surfaceOverrides != null)
            {
                for (int i = 0; i < _surfaceOverrides.Count; i++)
                {
                    SurfaceHitOverride entry = _surfaceOverrides[i];
                    if (entry != null && entry.Surface == surface)
                    {
                        match = entry;
                        return true;
                    }
                }
            }

            match = null;
            return false;
        }
    }
}
