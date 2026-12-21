using System;
using System.Threading;
using System.Threading.Tasks;
using HelloDev.Bootstrap;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace PunkGame.Bootstrap
{
    /// <summary>
    /// Validates that the world scene's baked NavMesh and player spawn point are ready
    /// before gameplay systems spawn enemies or the future level manager spawns the player.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class IslandReadinessService : BootstrapServiceBehaviour<IWorldReadinessService>, IWorldReadinessService
    {
        [SerializeField] private NavMeshSurface _navMeshSurface;
        [SerializeField] private Transform _playerSpawnPoint;

        private bool _isNavMeshReady;

        protected override IWorldReadinessService Service => this;

        public Transform PlayerSpawnPoint => _playerSpawnPoint;
        public bool IsNavMeshReady => _isNavMeshReady;

        protected override Task InitializeServiceAsync(CancellationToken cancellationToken)
        {
            if (_playerSpawnPoint == null)
            {
                throw new InvalidOperationException(
                    $"[{nameof(IslandReadinessService)}] Assign the player SpawnPoint transform in the world scene.");
            }

            if (_navMeshSurface != null && _navMeshSurface.navMeshData == null)
            {
                throw new InvalidOperationException(
                    $"[{nameof(IslandReadinessService)}] The assigned NavMeshSurface '{_navMeshSurface.name}' has no baked NavMeshData.");
            }

            NavMeshTriangulation triangulation = NavMesh.CalculateTriangulation();
            if (triangulation.vertices == null || triangulation.vertices.Length == 0)
            {
                throw new InvalidOperationException(
                    $"[{nameof(IslandReadinessService)}] No active NavMesh triangulation was found after loading '{gameObject.scene.name}'.");
            }

            _isNavMeshReady = true;
            return Task.CompletedTask;
        }

        protected override void ShutdownService()
        {
            _isNavMeshReady = false;
        }
    }
}
