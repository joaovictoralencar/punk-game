using Sirenix.OdinInspector;
using UnityEngine;
using PunkGame.Core.Combat;

namespace PunkGame.VFX
{
    [DisallowMultipleComponent]
    public class MaterialHitFlash : MonoBehaviour
    {
        private sealed class RendererMaterialSlot
        {
            public Renderer Renderer;
            public int MaterialIndex;
            public bool HasBaseColor;
            public bool HasColor;
            public bool HasOriginalOverride;
            public MaterialPropertyBlock OriginalBlock;
            public MaterialPropertyBlock FlashBlock;
        }

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        [FoldoutGroup("Configuration")]
        [Tooltip("Health component whose Damaged event triggers the flash.")]
        [SerializeField]
        private Health _health;

        [FoldoutGroup("Configuration")]
        [Tooltip("Duration of the hit flash in seconds.")]
        [SerializeField, MinValue(0.01f)]
        private float _duration = 0.12f;

        [FoldoutGroup("Configuration")]
        [Tooltip("Color applied to materials when taking damage.")]
        [SerializeField]
        private Color _color = Color.white;

        [FoldoutGroup("Configuration")]
        [Tooltip("Brightness multiplier for the hit flash. Values above 1 make the flash visible on textured materials.")]
        [SerializeField, MinValue(1f)]
        private float _intensity = 3f;

        private Renderer[] _renderers;
        private RendererMaterialSlot[] _materialSlots;
        private float _timer;
        private bool _isFlashing;

        private void Awake()
        {
            if (_health == null) _health = GetComponent<Health>();

            _renderers = GetComponentsInChildren<Renderer>(true);
            int slotCount = 0;
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] != null && _renderers[i].sharedMaterials != null)
                {
                    slotCount += _renderers[i].sharedMaterials.Length;
                }
            }

            _materialSlots = new RendererMaterialSlot[slotCount];

            int slot = 0;
            for (int i = 0; i < _renderers.Length; i++)
            {
                Renderer renderer = _renderers[i];
                if (renderer == null) continue;

                Material[] materials = renderer.sharedMaterials;
                for (int materialIndex = 0; materialIndex < materials.Length; materialIndex++)
                {
                    Material material = materials[materialIndex];
                    _materialSlots[slot++] = new RendererMaterialSlot
                    {
                        Renderer = renderer,
                        MaterialIndex = materialIndex,
                        HasBaseColor = material != null && material.HasProperty(BaseColorId),
                        HasColor = material != null && material.HasProperty(ColorId),
                        OriginalBlock = new MaterialPropertyBlock(),
                        FlashBlock = new MaterialPropertyBlock()
                    };
                }
            }
        }

        private void OnEnable()
        {
            if (_health == null) _health = GetComponent<Health>();
            if (_health != null) _health.Damaged += OnDamaged;
            if (_health != null) _health.Died += OnDied;
        }

        private void OnDisable()
        {
            if (_health != null) _health.Damaged -= OnDamaged;
            if (_health != null) _health.Died -= OnDied;
            ResetFlash();
        }

        private void OnDestroy()
        {
            ResetFlash();
        }

        private void Update()
        {
            if (!_isFlashing) return;

            _timer -= Time.deltaTime;
            if (_timer <= 0f) ResetFlash();
        }

        public void PlayFlash()
        {
            if (!_isFlashing)
            {
                ApplyFlash();
            }

            _timer = _duration;
            _isFlashing = true;
        }

        private void OnDamaged(DamageInfo info)
        {
            PlayFlash();
        }

        private void OnDied()
        {
            ResetFlash();
        }

        private void ApplyFlash()
        {
            Color flashColor = _color * _intensity;
            for (int i = 0; i < _materialSlots.Length; i++)
            {
                RendererMaterialSlot slot = _materialSlots[i];
                Renderer renderer = slot.Renderer;
                if (renderer == null) continue;

                renderer.GetPropertyBlock(slot.OriginalBlock, slot.MaterialIndex);
                slot.HasOriginalOverride = !slot.OriginalBlock.isEmpty;

                MaterialPropertyBlock flash = slot.FlashBlock;
                renderer.GetPropertyBlock(flash, slot.MaterialIndex);
                if (slot.HasBaseColor) flash.SetColor(BaseColorId, flashColor);
                if (slot.HasColor) flash.SetColor(ColorId, flashColor);
                renderer.SetPropertyBlock(flash, slot.MaterialIndex);
            }
        }

        private void ResetFlash()
        {
            if (!_isFlashing) return;

            _isFlashing = false;
            _timer = 0f;
            for (int i = 0; i < _materialSlots.Length; i++)
            {
                RendererMaterialSlot slot = _materialSlots[i];
                if (slot.Renderer != null)
                {
                    slot.Renderer.SetPropertyBlock(
                        slot.HasOriginalOverride ? slot.OriginalBlock : null,
                        slot.MaterialIndex);
                }
            }
        }
    }
}
