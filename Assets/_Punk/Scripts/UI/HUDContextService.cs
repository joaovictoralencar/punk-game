using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using HelloDev.Bootstrap;
using PunkGame.Core.Combat;
using UnityEngine;

namespace PunkGame.UI
{
    public interface IHUDContext
    {
        Camera OutputCamera { get; }
        RectTransform ScreenSpaceRoot { get; }
        void SetOutputCamera(Camera outputCamera);
        void BindPlayer(Health player);
    }

    [DisallowMultipleComponent]
    public sealed class HUDContextService : BootstrapServiceBehaviour<IHUDContext>, IHUDContext
    {
        [SerializeField] private RectTransform _screenSpaceRoot;

        [Tooltip("Optional HUD health bar bound to the player after it spawns.")]
        [SerializeField] private HealthBar _playerHealthBar;

        private Camera _outputCamera;

        protected override IHUDContext Service => this;

        public Camera OutputCamera => _outputCamera;
        public RectTransform ScreenSpaceRoot => _screenSpaceRoot;

        public void SetOutputCamera(Camera outputCamera)
        {
            _outputCamera = outputCamera;
        }

        public void BindPlayer(Health player)
        {
            if (_playerHealthBar != null) _playerHealthBar.Bind(player);
        }

        protected override UniTask InitializeServiceAsync(CancellationToken cancellationToken)
        {
            if (_screenSpaceRoot == null)
            {
                throw new InvalidOperationException($"[{nameof(HUDContextService)}] Assign a valid ScreenSpaceRoot RectTransform in the UI scene.");
            }

            return UniTask.CompletedTask;
        }

        protected override void ShutdownService()
        {
            _outputCamera = null;
        }
    }
}