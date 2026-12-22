using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using HelloDev.Bootstrap;
using HelloDev.Loader;
using UnityEngine;

namespace PunkGame
{
    public sealed class SceneLoaderServiceBinding : BootstrapServiceBehaviour<ISceneLoader>
    {
        [SerializeField] private HelloDev.Loaders.SceneLoader _sceneLoader;

        protected override ISceneLoader Service => _sceneLoader;

        protected override UniTask InitializeServiceAsync(CancellationToken token)
        {
            if (_sceneLoader == null)
                throw new InvalidOperationException("Assign the HelloDev SceneLoader.");

            return UniTask.CompletedTask;
        }
    }
}
