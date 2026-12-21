using System;
using System.Threading;
using System.Threading.Tasks;
using HelloDev.Bootstrap;
using HelloDev.Loader;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace PunkGame
{
    /// <summary>Loads the essential scenes. Must run after the scene loader system.</summary>
    public sealed class AppStartSystem : BootstrapSystemBehaviour
    {
        [SerializeField] private AssetReference[] _essentialScenes = Array.Empty<AssetReference>();

        protected override async Task OnInitializeAsync(CancellationToken cancellationToken)
        {
            if (_essentialScenes.Length == 0 ||
                Array.Exists(_essentialScenes, scene => scene == null || !scene.RuntimeKeyIsValid()))
                throw new InvalidOperationException("Assign valid Addressable essential scene references.");

            await Context.Get<ISceneLoader>().LoadScenesAsync(
                _essentialScenes,
                showLoadingScreen: true,
                unloadAll: true,
                useMinLoadingTime: true,
                token: cancellationToken);
        }
    }
}