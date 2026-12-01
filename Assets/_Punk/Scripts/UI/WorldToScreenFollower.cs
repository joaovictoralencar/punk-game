using Unity.Cinemachine;
using UnityEngine;

namespace PunkGame.UI
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class WorldToScreenFollower : MonoBehaviour
    {
        [SerializeField]
        private RectTransform _rectTransform;

        [SerializeField]
        private Canvas _canvas;

        [SerializeField]
        private Transform _target;

        [SerializeField]
        private Vector3 _worldOffset = new Vector3(0f, 2f, 0f);

        private void Reset()
        {
            CacheReferences();
        }

        private void Awake()
        {
            CacheReferences();

            if (_canvas == null)
            {
                Debug.LogError($"[{nameof(WorldToScreenFollower)}] A parent Canvas is required.", this);
            }

            if (_rectTransform == null || _rectTransform.parent is not RectTransform)
            {
                Debug.LogError($"[{nameof(WorldToScreenFollower)}] The UI element must be parented under a RectTransform.", this);
            }
        }

        private void OnEnable()
        {
            CinemachineCore.CameraUpdatedEvent.AddListener(OnCameraUpdated);
        }

        private void OnDisable()
        {
            CinemachineCore.CameraUpdatedEvent.RemoveListener(OnCameraUpdated);
        }

        public void SetTarget(Transform target)
        {
            _target = target;
            if (_target == null) MoveOffScreen();
        }

        private void OnCameraUpdated(CinemachineBrain brain)
        {
            if (brain == null || brain.OutputCamera == null || _target == null ||
                _canvas == null || _rectTransform == null)
            {
                MoveOffScreen();
                return;
            }

            Vector3 screenPosition = brain.OutputCamera.WorldToScreenPoint(_target.position + _worldOffset);
            if (screenPosition.z <= 0f)
            {
                MoveOffScreen();
                return;
            }

            RectTransform parentRect = _rectTransform.parent as RectTransform;
            if (parentRect == null)
            {
                MoveOffScreen();
                return;
            }

            Camera canvasCamera = _canvas.renderMode == RenderMode.ScreenSpaceOverlay
                ? null
                : _canvas.worldCamera != null ? _canvas.worldCamera : brain.OutputCamera;

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    parentRect,
                    screenPosition,
                    canvasCamera,
                    out Vector2 localPosition))
            {
                MoveOffScreen();
                return;
            }

            Vector3 position = _rectTransform.localPosition;
            position.x = localPosition.x;
            position.y = localPosition.y;
            _rectTransform.localPosition = position;
        }

        private void CacheReferences()
        {
            if (_rectTransform == null) _rectTransform = GetComponent<RectTransform>();
            if (_canvas == null) _canvas = GetComponentInParent<Canvas>();
        }

        private void MoveOffScreen()
        {
            //if (_rectTransform != null) _rectTransform.anchoredPosition = new Vector2(-100000f, -100000f);
        }
    }
}
