using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using HelloDev.Bootstrap;
using PunkGame.Core.Combat;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace PunkGame.GlobalServices
{
    public interface IWorldReadinessService
    {
        Transform PlayerSpawnPoint { get; }
        Transform EnemySpawnCenter { get; }
        int InitialEnemyCount { get; }
        IReadOnlyList<Health> PlacedEnemies { get; }
        bool IsNavMeshReady { get; }
    }

    /// <summary>
    /// Passive level description: validates the baked NavMesh and exposes spawn data.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class IslandReadinessService : BootstrapServiceBehaviour<IWorldReadinessService>, IWorldReadinessService
    {
        [SerializeField] private NavMeshSurface _navMeshSurface;
        [SerializeField] private Transform _playerSpawnPoint;

        [Tooltip("Center of the initial enemy batch. Required when Initial Enemy Count is above zero.")] [SerializeField]
        private Transform _enemySpawnCenter;

        [Tooltip("Number of enemies spawned when the level is entered.")] [SerializeField, Min(0)]
        private int _initialEnemyCount;

        [Tooltip("Enemies already placed in this scene.")] [SerializeField]
        private List<Health> _placedEnemies = new List<Health>();

        private bool _isNavMeshReady;

        protected override IWorldReadinessService Service => this;

        public Transform PlayerSpawnPoint => _playerSpawnPoint;
        public Transform EnemySpawnCenter => _enemySpawnCenter;
        public int InitialEnemyCount => _initialEnemyCount;
        public IReadOnlyList<Health> PlacedEnemies => _placedEnemies;
        public bool IsNavMeshReady => _isNavMeshReady;

        protected override UniTask InitializeServiceAsync(CancellationToken cancellationToken)
        {
            if (_playerSpawnPoint == null)
            {
                throw new InvalidOperationException($"[{nameof(IslandReadinessService)}] Assign the player SpawnPoint transform in the world scene.");
            }

            if (_initialEnemyCount > 0 && _enemySpawnCenter == null)
            {
                throw new InvalidOperationException($"[{nameof(IslandReadinessService)}] Assign the Enemy Spawn Center transform.");
            }

            if (_navMeshSurface != null && _navMeshSurface.navMeshData == null)
            {
                throw new InvalidOperationException($"[{nameof(IslandReadinessService)}] The assigned NavMeshSurface '{_navMeshSurface.name}' has no baked NavMeshData.");
            }

            NavMeshTriangulation triangulation = NavMesh.CalculateTriangulation();
            if (triangulation.vertices == null || triangulation.vertices.Length == 0)
            {
                throw new InvalidOperationException($"[{nameof(IslandReadinessService)}] No active NavMesh triangulation was found after loading '{gameObject.scene.name}'.");
            }

            _isNavMeshReady = true;
            return UniTask.CompletedTask;
        }

        protected override void ShutdownService()
        {
            _isNavMeshReady = false;
        }
    }
}