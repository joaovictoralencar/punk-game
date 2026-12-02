using Ami.BroAudio;
using Ami.BroAudio.Data;
using UnityEngine;

namespace PunkGame.Audio
{
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SoundSource))]
    public sealed class SoundSourceSpatialGizmo : MonoBehaviour
    {
        private const string SoundPropertyName = "_sound";
        private const string EntityPropertyName = "_entity";
        private const string PlaybackGroupPropertyName = "_overrideGroup";

        [SerializeField]
        private SoundSource _soundSource;

        [SerializeField]
        private bool _drawSettingsLabel = true;

        [SerializeField]
        private Color _maxDistanceColor = new Color(0.1f, 0.75f, 1f, 0.8f);

        [SerializeField]
        private Color _minDistanceColor = new Color(1f, 0.75f, 0.1f, 0.9f);

        private void Reset()
        {
            _soundSource = GetComponent<SoundSource>();
        }

        private void OnValidate()
        {
            if (_soundSource == null)
            {
                _soundSource = GetComponent<SoundSource>();
            }
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (_soundSource == null)
            {
                return;
            }

            if (!TryResolveSettings(out AudioEntity entity, out SpatialSetting spatialSetting, out PlaybackGroup overrideGroup))
            {
                if (_drawSettingsLabel)
                {
                    UnityEditor.Handles.Label(transform.position, "SoundSource: assign a SoundID with Spatial Settings");
                }

                return;
            }

            Vector3 center = _soundSource.transform.position;

            Gizmos.color = _maxDistanceColor;
            Gizmos.DrawWireSphere(center, spatialSetting.MaxDistance);

            if (spatialSetting.MinDistance > 0f)
            {
                Gizmos.color = _minDistanceColor;
                Gizmos.DrawWireSphere(center, spatialSetting.MinDistance);
            }

            if (_drawSettingsLabel)
            {
                PlaybackGroup effectiveGroup = overrideGroup != null ? overrideGroup : entity.PlaybackGroup;
                string groupName = effectiveGroup != null ? effectiveGroup.name : "None";
                string label =
                    $"{entity.Name}\n" +
                    $"Min / Max: {spatialSetting.MinDistance:0.##} / {spatialSetting.MaxDistance:0.##} m\n" +
                    $"Rolloff: {spatialSetting.RolloffMode} | Spatial blend: {FormatBlend(spatialSetting.SpatialBlend)}\n" +
                    $"Type: {entity.AudioType} | Volume: {entity.MasterVolume:0.##} | Group: {groupName}";

                UnityEditor.Handles.Label(center + Vector3.up * (spatialSetting.MaxDistance + 0.25f), label);
            }
        }

        private bool TryResolveSettings(
            out AudioEntity entity,
            out SpatialSetting spatialSetting,
            out PlaybackGroup overrideGroup)
        {
            entity = null;
            spatialSetting = null;
            overrideGroup = null;

            var sourceObject = new UnityEditor.SerializedObject(_soundSource);
            sourceObject.UpdateIfRequiredOrScript();

            UnityEditor.SerializedProperty soundProperty = sourceObject.FindProperty(SoundPropertyName);
            UnityEditor.SerializedProperty entityProperty = soundProperty?.FindPropertyRelative(EntityPropertyName);
            entity = entityProperty != null ? entityProperty.objectReferenceValue as AudioEntity : null;

            UnityEditor.SerializedProperty groupProperty = sourceObject.FindProperty(PlaybackGroupPropertyName);
            overrideGroup = groupProperty != null ? groupProperty.objectReferenceValue as PlaybackGroup : null;

            if (entity == null)
            {
                return false;
            }

            spatialSetting = entity.SpatialSetting;
            return spatialSetting != null;
        }

        private static string FormatBlend(AnimationCurve blendCurve)
        {
            if (blendCurve == null || blendCurve.length == 0)
            {
                return "default";
            }

            return $"{blendCurve.Evaluate(0f):0.##}–{blendCurve.Evaluate(1f):0.##}";
        }
#endif
    }
}
