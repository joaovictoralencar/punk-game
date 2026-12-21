using System;
using System.Threading;
using System.Threading.Tasks;
using HelloDev.Bootstrap;
using UnityEngine;

namespace PunkGame.UI
{
    public interface IUIContext
    {
        Camera OutputCamera { get; }
        RectTransform ScreenSpaceRoot { get; }
        void SetOutputCamera(Camera outputCamera);
    }

    [DisallowMultipleComponent]
    public sealed class UIContextService : BootstrapServiceBehaviour<IUIContext>, IUIContext
    {
        [SerializeField] private RectTransform _screenSpaceRoot;

        private Camera _outputCamera;

        protected override IUIContext Service => this;

        public Camera OutputCamera => _outputCamera;
        public RectTransform ScreenSpaceRoot => _screenSpaceRoot;

        public void SetOutputCamera(Camera outputCamera)
        {
            _outputCamera = outputCamera;
        }

        protected override Task InitializeServiceAsync(CancellationToken cancellationToken)
        {
            if (_screenSpaceRoot == null)
            {
                throw new InvalidOperationException(
                    $"[{nameof(UIContextService)}] Assign a valid ScreenSpaceRoot RectTransform in the UI scene.");
            }

            return Task.CompletedTask;
        }

        protected override void ShutdownService()
        {
            _outputCamera = null;
        }
    }
}
