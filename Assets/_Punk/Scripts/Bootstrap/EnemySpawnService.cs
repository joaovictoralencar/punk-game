using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using HelloDev.Bootstrap;
using PunkGame.Core.Combat;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.AI;

namespace PunkGame.Bootstrap
{
    [DisallowMultipleComponent]
    public sealed class EnemySpawnService : BootstrapServiceBehaviour<IEnemySpawnService>, IEnemySpawnService
    {
        private const int SpawnPositionAttempts = 20;
        private const int GizmoCircleSegments = 48;

        [SerializeField] private List<Health> _placedEnemies = new List<Health>();

        [FoldoutGroup("Spawn")] [Required, SerializeField]
        private GameObject _enemyPrefab;

        [FoldoutGroup("Spawn")] [SerializeField, MinValue(0f)]
        private float _spawnRadius = 8f;

        [FoldoutGroup("Spawn")] [SerializeField, MinValue(1)]
        private int _spawnCount = 5;

        [FoldoutGroup("Spawn")] [SerializeField, MinValue(0.1f)]
        private float _navMeshSampleDistance = 2f;

        [FoldoutGroup("Spawn")] [SerializeField]
        private bool _spawnBatchOnInitialize;

        private readonly HashSet<Health> _aliveEnemies = new HashSet<Health>();
        private readonly HashSet<Health> _runtimeSpawnedEnemies = new HashSet<Health>();
        private readonly Dictionary<Health, Action> _deathHandlers = new Dictionary<Health, Action>();
        private GameplayContextService _gameplayContext;

        protected override IEnemySpawnService Service => this;

        public int AliveEnemyCount => _aliveEnemies.Count;
        public IReadOnlyCollection<Health> AliveEnemies => _aliveEnemies;

        public event Action<Health> EnemyRegistered;
        public event Action<Health> EnemyUnregistered;

        protected override Task InitializeServiceAsync(CancellationToken cancellationToken)
        {
            _gameplayContext = Context.Get<GameplayContextService>();
            if (_gameplayContext == null || _gameplayContext.OutputCamera == null)
            {
                throw new InvalidOperationException(
                    $"[{nameof(EnemySpawnService)}] A valid IGameplayContext with an OutputCamera is required.");
            }

            NavMesh.avoidancePredictionTime = 0.5f;

            for (int i = 0; i < _placedEnemies.Count; i++)
            {
                Health enemy = _placedEnemies[i];
                if (enemy != null) RegisterEnemy(enemy);
            }

            if (_spawnBatchOnInitialize)
            {
                SpawnEnemiesInRange(_spawnCount);
            }

            return Task.CompletedTask;
        }

        protected override void ShutdownService()
        {
            foreach (KeyValuePair<Health, Action> entry in _deathHandlers)
            {
                if (entry.Key != null) entry.Key.Died -= entry.Value;
            }

            _deathHandlers.Clear();
            _aliveEnemies.Clear();

            foreach (Health spawned in _runtimeSpawnedEnemies)
            {
                if (spawned != null) Destroy(spawned.gameObject);
            }

            _runtimeSpawnedEnemies.Clear();
            _gameplayContext = null;
        }

        public Health SpawnEnemy(GameObject prefab, Vector3 position, Quaternion rotation)
        {
            if (prefab == null) throw new ArgumentNullException(nameof(prefab));
            EnsureInitialized();

            GameObject instance = Instantiate(prefab, position, rotation, transform);
            Health enemy = instance.GetComponent<Health>();
            if (enemy == null || enemy.Team != Team.Enemy)
            {
                Destroy(instance);
                throw new InvalidOperationException(
                    $"[{nameof(EnemySpawnService)}] Spawned prefab '{prefab.name}' must have an enemy Health component on its root.");
            }

            if (!RegisterEnemy(enemy))
            {
                Destroy(instance);
                throw new InvalidOperationException(
                    $"[{nameof(EnemySpawnService)}] Failed to register spawned enemy '{instance.name}'.");
            }

            _runtimeSpawnedEnemies.Add(enemy);
            return enemy;
        }

        public int SpawnEnemiesInRange(int count) => SpawnEnemiesInRange(count, transform.position);

        public int SpawnEnemiesInRange(int count, Vector3 center)
        {
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count));
            if (count == 0) return 0;
            if (_enemyPrefab == null)
                throw new InvalidOperationException($"[{nameof(EnemySpawnService)}] Assign an enemy prefab.");
            if (_spawnRadius < 0f)
                throw new InvalidOperationException($"[{nameof(EnemySpawnService)}] Spawn radius cannot be negative.");
            if (_navMeshSampleDistance <= 0f)
                throw new InvalidOperationException(
                    $"[{nameof(EnemySpawnService)}] NavMesh sample distance must be greater than zero.");
            if (!Application.isPlaying)
            {
                Debug.LogWarning($"[{nameof(EnemySpawnService)}] Enemies can only be spawned in Play Mode.", this);
                return 0;
            }

            EnsureInitialized();

            int spawnedCount = 0;
            for (int i = 0; i < count; i++)
            {
                if (!TryGetSpawnPosition(out Vector3 position))
                {
                    Debug.LogWarning(
                        $"[{nameof(EnemySpawnService)}] No NavMesh position found within {_spawnRadius:0.##} units.",
                        this);
                    continue;
                }

                SpawnEnemy(_enemyPrefab, position, transform.rotation);
                spawnedCount++;
            }

            return spawnedCount;
        }

        [ButtonGroup("Spawn/Actions"), Button("Spawn One")]
        private void SpawnOneInRange()
        {
            SpawnEnemiesInRange(1);
        }

        [ButtonGroup("Spawn/Actions"), Button("Spawn Batch")]
        private void SpawnBatchInRange()
        {
            SpawnEnemiesInRange(_spawnCount);
        }

        public void DespawnEnemy(Health enemy)
        {
            if (ReferenceEquals(enemy, null)) return;

            UntrackEnemy(enemy);
            _runtimeSpawnedEnemies.Remove(enemy);
            if (enemy != null) Destroy(enemy.gameObject);
        }

        public void DespawnAllEnemies()
        {
            foreach (Health enemy in new List<Health>(_aliveEnemies)) UntrackEnemy(enemy);

            // Includes dead enemies that were only deactivated.
            foreach (Health spawned in _runtimeSpawnedEnemies)
            {
                if (spawned != null) Destroy(spawned.gameObject);
            }

            _runtimeSpawnedEnemies.Clear();
        }

        public bool RegisterEnemy(Health enemy)
        {
            if (enemy == null) return false;
            EnsureInitialized();

            if (enemy.Team != Team.Enemy)
            {
                Debug.LogError($"[{nameof(EnemySpawnService)}] Only enemy-team Health components can be registered.", enemy);
                return false;
            }

            if (!enemy.IsAlive) return true;

            TrackEnemy(enemy);
            return true;
        }

        private void TrackEnemy(Health enemy)
        {
            if (!_aliveEnemies.Add(enemy)) return;

            Action deathHandler = null;
            deathHandler = () => UntrackEnemy(enemy);

            _deathHandlers.Add(enemy, deathHandler);
            enemy.Died += deathHandler;
            EnemyRegistered?.Invoke(enemy);
        }

        private void UntrackEnemy(Health enemy)
        {
            _aliveEnemies.Remove(enemy);

            if (!_deathHandlers.TryGetValue(enemy, out Action deathHandler)) return;

            if (enemy != null) enemy.Died -= deathHandler;
            _deathHandlers.Remove(enemy);
            EnemyUnregistered?.Invoke(enemy);
        }

        private void EnsureInitialized()
        {
            if (_gameplayContext == null || _gameplayContext.OutputCamera == null)
            {
                throw new InvalidOperationException(
                    $"[{nameof(EnemySpawnService)}] Service is not initialized with a valid IGameplayContext.");
            }
        }

        private bool TryGetSpawnPosition(out Vector3 position)
        {
            float radius = Mathf.Max(0f, _spawnRadius);
            float radiusWithTolerance = radius + 0.05f;
            float radiusWithToleranceSqr = radiusWithTolerance * radiusWithTolerance;

            for (int attempt = 0; attempt < SpawnPositionAttempts; attempt++)
            {
                Vector2 offset = UnityEngine.Random.insideUnitCircle * radius;
                Vector3 candidate = transform.position + new Vector3(offset.x, 0f, offset.y);
                if (!NavMesh.SamplePosition(
                        candidate,
                        out NavMeshHit hit,
                        _navMeshSampleDistance,
                        NavMesh.AllAreas))
                {
                    continue;
                }

                Vector3 horizontalOffset = hit.position - transform.position;
                horizontalOffset.y = 0f;
                if (horizontalOffset.sqrMagnitude > radiusWithToleranceSqr)
                    continue;

                position = hit.position;
                return true;
            }

            position = default;
            return false;
        }

        private void OnDrawGizmosSelected()
        {
            Color previousColor = Gizmos.color;
            Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.9f);

            float radius = Mathf.Max(0f, _spawnRadius);
            Vector3 previousPoint = transform.position + Vector3.right * radius;
            for (int i = 1; i <= GizmoCircleSegments; i++)
            {
                float angle = i * (Mathf.PI * 2f / GizmoCircleSegments);
                Vector3 nextPoint = transform.position + new Vector3(
                    Mathf.Cos(angle) * radius,
                    0f,
                    Mathf.Sin(angle) * radius);
                Gizmos.DrawLine(previousPoint, nextPoint);
                previousPoint = nextPoint;
            }

            Gizmos.color = previousColor;
        }
    }
}