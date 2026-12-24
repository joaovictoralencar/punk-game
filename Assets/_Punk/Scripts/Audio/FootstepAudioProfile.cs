using System;
using System.Collections.Generic;
using Ami.BroAudio;
using PunkGame.Data;
using Sirenix.OdinInspector;
using UnityEngine;

namespace PunkGame.Audio
{
    [CreateAssetMenu(fileName = "FootstepAudioProfile", menuName = "PunkGame/Audio/Footstep Audio Profile")]
    public sealed class FootstepAudioProfile : ScriptableObject
    {
        [Serializable]
        private struct SurfaceSound
        {
            [SerializeField, Required]
            private SurfaceDefinition _surface;

            [SerializeField]
            private SoundID _sound;

            public SurfaceDefinition Surface => _surface;
            public SoundID Sound => _sound;
        }

        [FoldoutGroup("Surface Sounds")]
        [SerializeField, Required]
        private SurfaceSound[] _surfaceSounds = Array.Empty<SurfaceSound>();

        [NonSerialized]
        private HashSet<SurfaceDefinition> _warnedSurfaces;

        [NonSerialized]
        private bool _warnedMissingSurface;

        public bool TryGetSound(SurfaceDefinition surface, out SoundID sound)
        {
            sound = default;

            if (surface == null)
            {
                if (!_warnedMissingSurface)
                {
                    Debug.LogWarning($"Footstep profile '{name}' received a footstep without a resolved surface.", this);
                    _warnedMissingSurface = true;
                }

                return false;
            }

            if (_surfaceSounds != null)
            {
                foreach (SurfaceSound surfaceSound in _surfaceSounds)
                {
                    if (surfaceSound.Surface != surface) continue;

                    if (surfaceSound.Sound.IsValid())
                    {
                        sound = surfaceSound.Sound;
                        return true;
                    }

                    WarnMissingSound(surface);
                    return false;
                }
            }

            WarnMissingSound(surface);
            return false;
        }

        private void WarnMissingSound(SurfaceDefinition surface)
        {
            _warnedSurfaces ??= new HashSet<SurfaceDefinition>();
            if (!_warnedSurfaces.Add(surface)) return;

            Debug.LogWarning(
                $"Footstep profile '{name}' has no valid sound configured for surface '{surface.name}'.",
                this);
        }
    }
}
