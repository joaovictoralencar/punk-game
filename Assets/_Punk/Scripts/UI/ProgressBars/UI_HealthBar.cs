using INab.UI;
using PunkGame.Core.Combat;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace PunkGame.UI
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class UI_HealthBar : MonoBehaviour
    {
        [SerializeField] private Health _owner;
        [SerializeField] private Image _barImage;
        [SerializeField] private ProceduralProgressBar _progressBar;

        [SerializeField] private CanvasGroup _canvasGroup;

        [SerializeField] private float _barAnimationTime = .15f;

        [SerializeField] private bool _destroyOnDeath;

        public Health Owner => _owner;
        private bool _isSubscribed;

        private void Reset()
        {
            CacheReferences();
        }

        private void Awake()
        {
            CacheReferences();
        }

        private void OnEnable()
        {
            Subscribe();
        }

        private void Start()
        {
            if (_owner != null) Refresh();
            if (_barImage)
            {
                _progressBar.progressBarMaterial = Instantiate(_progressBar.progressBarMaterial);
                _barImage.material = _progressBar.progressBarMaterial;
            }
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        public void Bind(Health owner)
        {
            CacheReferences();

            if (_owner != owner)
            {
                Unsubscribe();
                _owner = owner;
            }

            if (!isActiveAndEnabled)
            {
                SetVisible(_owner != null && _owner.IsAlive);
                return;
            }

            Subscribe();
        }

        private void Subscribe()
        {
            if (_owner == null)
            {
                //SetVisible(false);
                return;
            }

            if (!_isSubscribed)
            {
                _owner.HealthChanged += OnHealthChanged;
                _owner.Died += OnOwnerDied;
                _isSubscribed = true;
            }

            Refresh();
        }

        private void Unsubscribe()
        {
            if (!_isSubscribed) return;

            if (_owner != null)
            {
                _owner.HealthChanged -= OnHealthChanged;
                _owner.Died -= OnOwnerDied;
            }

            _isSubscribed = false;
        }

        private void OnHealthChanged(float currentHealth, float delta)
        {
            if (_owner == null) return;

            if (delta < 0) _progressBar.BarLoss(Mathf.Abs(delta / _owner.Max), _barAnimationTime);
            else _progressBar.BarFill(delta / _owner.Max, _barAnimationTime);
            SetVisible(_owner.IsAlive);
        }

        private void OnOwnerDied()
        {
            if (_destroyOnDeath)
            {
                Destroy(gameObject);
                return;
            }

            SetVisible(false);
        }

        private void Refresh()
        {
            _progressBar.UpdateBarFillAmount(_owner.Normalized);
            SetVisible(_owner.IsAlive);
        }

        private void SetVisible(bool visible)
        {
            if (_canvasGroup == null) return;

            _canvasGroup.alpha = visible ? 1f : 0f;
            _canvasGroup.interactable = visible;
            _canvasGroup.blocksRaycasts = visible;
        }

        private void CacheReferences()
        {
            if (_progressBar == null) _progressBar = GetComponentInChildren<ProceduralProgressBar>();
            if (_canvasGroup == null) _canvasGroup = GetComponent<CanvasGroup>();
        }
    }
}