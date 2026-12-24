using Sirenix.OdinInspector;
using UnityEngine;

namespace PunkGame.Data
{
    /// <summary>
    /// Identifies the <see cref="SurfaceDefinition"/> of a collider or character hierarchy.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SurfaceIdentifier : MonoBehaviour
    {
        [Tooltip("Surface definition used for footsteps and weapon hits against this object.")]
        [SerializeField]
        private SurfaceDefinition _surface;

        public SurfaceDefinition Surface => _surface;

        /// <summary>
        /// Resolves a <see cref="SurfaceDefinition"/> from <paramref name="collider"/> or its parent hierarchy,
        /// optionally falling back to <paramref name="fallbackComponent"/>.
        /// </summary>
        public static SurfaceDefinition Resolve(Collider collider, Component fallbackComponent = null)
        {
            SurfaceIdentifier identifier = null;
            if (collider != null)
            {
                identifier = collider.GetComponentInParent<SurfaceIdentifier>();
            }

            if (identifier == null && fallbackComponent != null)
            {
                identifier = fallbackComponent.GetComponentInParent<SurfaceIdentifier>();
            }

            return identifier != null ? identifier.Surface : null;
        }
    }
}
