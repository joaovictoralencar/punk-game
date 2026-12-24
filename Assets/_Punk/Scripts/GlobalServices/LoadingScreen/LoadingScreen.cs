using HelloDev.Loader;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace PunkGame.GlobalServices
{
    /// <summary>
    /// Loading screen view that displays live ISceneLoader.GlobalProgress blended with
    /// explicit milestone progress reported by the startup/level orchestration pipeline.
    /// </summary>
    public sealed class LoadingScreen : MonoBehaviour
    {
        [Header("Optional Visuals")]
        [SerializeField] private Camera _fallbackCamera;
        [SerializeField] private Slider _progressSlider;
        [SerializeField] private Image _progressFillImage;
        [SerializeField] private Text _statusText;
        [SerializeField] private UnityEvent<float> _onProgressChanged;

        [Header("Smoothing")]
        [SerializeField, Min(0.1f)] private float _smoothSpeed = 5f;

        private ISceneLoader _sceneLoader;
        private float _milestoneProgress;
        private float _displayedProgress;

        public float DisplayedProgress => _displayedProgress;

        public void Bind(ISceneLoader sceneLoader)
        {
            _sceneLoader = sceneLoader;
            _milestoneProgress = 0f;
            _displayedProgress = 0f;
            ApplyProgress(0f);
        }

        public void Unbind()
        {
            _sceneLoader = null;
        }

        public void SetProgress(float normalizedProgress, string status = null)
        {
            _milestoneProgress = Mathf.Clamp01(Mathf.Max(_milestoneProgress, normalizedProgress));

            if (_statusText != null && status != null)
            {
                _statusText.text = status;
            }
        }

        public void SetFallbackCameraActive(bool active)
        {
            if (_fallbackCamera != null)
            {
                _fallbackCamera.gameObject.SetActive(active);
            }
        }

        private void Update()
        {
            float loaderProgress = _sceneLoader != null ? Mathf.Clamp01(_sceneLoader.GlobalProgress) : 0f;
            float targetProgress = Mathf.Max(loaderProgress, _milestoneProgress);

            if (!Mathf.Approximately(_displayedProgress, targetProgress))
            {
                _displayedProgress = Mathf.MoveTowards(
                    _displayedProgress,
                    targetProgress,
                    _smoothSpeed * Time.unscaledDeltaTime);
                ApplyProgress(_displayedProgress);
            }
        }

        private void ApplyProgress(float value)
        {
            if (_progressSlider != null) _progressSlider.value = value;
            if (_progressFillImage != null) _progressFillImage.fillAmount = value;
            _onProgressChanged?.Invoke(value);
        }
    }
}
