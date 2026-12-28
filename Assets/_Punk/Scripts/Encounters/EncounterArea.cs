using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using HelloDev.Bootstrap;
using PunkGame.Core.Combat;
using PunkGame.Data;
using PunkGame.GlobalServices;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.AI;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace PunkGame
{
    public class EncounterArea : BootstrapSystemBehaviour
    {
        [Serializable]
        private class EnemyGroup
        {
            [Tooltip("Enemy prefab. The root object must contain an enemy Health component.")]
            public GameObject prefab;

            [Min(0)] public int count = 1;
            [Min(0f)] public float spawnRadius = 3f;
        }

        [Serializable]
        private class EncounterWave
        {
            [ListDrawerSettings(Expanded = true)]
            public List<EnemyGroup> enemyGroups = new List<EnemyGroup>();
        }

        [TabGroup("Encounter", "Area")]
        [SerializeField] private TriggerCollider _trigger;

        [TabGroup("Encounter", "Area")]
        [SerializeField] private EncounterAreaData _data;

        [TabGroup("Encounter", "Spawn Points")]
        [Tooltip("If empty, the area transform is used as the spawn point.")]
        [ListDrawerSettings(Expanded = true)]
        [SerializeField] private List<Transform> _spawnPoints = new List<Transform>();

        [TabGroup("Encounter", "Spawn Points")]
        [SerializeField, Min(0.1f)]
        private float _navMeshSampleDistance = 3f;

        [TabGroup("Encounter", "Spawn Points")]
        [SerializeField, Min(1)]
        private int _maxSpawnPositionAttempts = 8;

        [TabGroup("Encounter", "Spawn Points")]
        [SerializeField]
        private int _navMeshAreaMask = NavMesh.AllAreas;

        [TabGroup("Encounter", "Waves")]
        [ListDrawerSettings(Expanded = true, DraggableItems = true)]
        [SerializeField] private List<EncounterWave> _waves = new List<EncounterWave>();

        [TabGroup("Encounter", "Debug")]
        [SerializeField] private bool _showGizmos = true;

        [TabGroup("Encounter", "Debug")]
        [SerializeField] private bool _showGizmosWhenUnselected = true;

        [TabGroup("Encounter", "Debug")]
        [SerializeField, Min(0.1f)] private float _gizmoSpawnPointSize = 0.35f;

        [TabGroup("Encounter", "Debug")]
        [SerializeField, Min(0.1f)] private float _gizmoAreaHeight = 0.25f;

        [TabGroup("Encounter", "Debug")]
        [SerializeField] private Color _areaGizmoColor = new Color(0.2f, 0.8f, 1f, 0.8f);

        [TabGroup("Encounter", "Debug")]
        [SerializeField] private Color _spawnPointGizmoColor = new Color(0.2f, 1f, 0.3f, 1f);

        [TabGroup("Encounter", "Debug")]
        [SerializeField] private Color _spawnRadiusGizmoColor = new Color(1f, 0.7f, 0.1f, 0.8f);

        private IEncounterAreaService _service;
        private IEnemySpawnService _enemySpawnService;

        private readonly List<Health> _spawnedEnemies = new List<Health>();

        private Health _playerHealth;
        private GameObject _activePlayer;

        private int _currentWaveIndex;
        private bool _encounterStarted;
        private bool _waveSpawned;
        private bool _completed;

        private void OnEnable()
        {
            if (_trigger == null) return;

            _trigger.AgentEntered.AddListener(OnAgentEntered);
            _trigger.AgentExited.AddListener(OnAgentExited);
        }

        private void OnDisable()
        {
            if (_trigger != null)
            {
                _trigger.AgentEntered.RemoveListener(OnAgentEntered);
                _trigger.AgentExited.RemoveListener(OnAgentExited);
            }

            if (_encounterStarted && !_completed && _service != null && _activePlayer != null)
                _service.AbortEncounter(_activePlayer, _data);

            UnsubscribeFromService();
            ResetLocalEncounter();
        }

        protected override async UniTask OnInitializeAsync(CancellationToken cancellationToken)
        {
            _service = await Context.WaitForAsync<IEncounterAreaService>(cancellationToken);
            _enemySpawnService = Context.Get<IEnemySpawnService>();

            _service.CountdownCompleted += OnCountdownCompleted;
            _service.PlayerExitedCombatArea += OnPlayerExitedCombatArea;
        }

        private void Update()
        {
            if (!_encounterStarted || _completed || !_waveSpawned) return;
            if (AreCurrentWaveEnemiesAlive()) return;

            SpawnNextWave();
        }

        private void OnAgentEntered(GameObject player)
        {
            if (player == null || _service == null || _encounterStarted) return;

            _completed = false;
            _spawnedEnemies.Clear();
            _activePlayer = player;
            _encounterStarted = true;
            _currentWaveIndex = 0;
            _waveSpawned = false;

            SubscribeToPlayerDeath(player);
            _service.RaisePlayerEnteredCombatArea(player, _data);
        }

        private void OnAgentExited(GameObject player)
        {
            if (player == null || _service == null || player != _activePlayer) return;

            _service.RaisePlayerExitedCombatArea(player, _data);
        }

        private void OnPlayerExitedCombatArea(GameObject player, EncounterAreaData data)
        {
            if (player != _activePlayer || data.id != _data.id || _completed) return;

            ResetLocalEncounter();
        }

        private void OnCountdownCompleted(EncounterAreaData data)
        {
            if (data.id != _data.id || !_encounterStarted || _completed) return;

            SpawnNextWave();
        }

        private void SpawnNextWave()
        {
            if (_enemySpawnService == null) return;

            while (_currentWaveIndex < _waves.Count)
            {
                EncounterWave wave = _waves[_currentWaveIndex];
                _currentWaveIndex++;
                _waveSpawned = true;

                if (wave != null && wave.enemyGroups != null)
                {
                    foreach (EnemyGroup group in wave.enemyGroups)
                    {
                        if (group == null || group.prefab == null || group.count <= 0)
                            continue;

                        for (int i = 0; i < group.count; i++)
                        {
                            Transform spawnPoint = GetSpawnPoint();

                            if (!TryGetNavMeshSpawnPosition(spawnPoint, group.spawnRadius, out Vector3 position))
                            {
                                Debug.LogWarning($"[{nameof(EncounterArea)}] Could not find a valid NavMesh position for {group.prefab.name}.", this);
                                continue;
                            }

                            Health enemy = _enemySpawnService.SpawnEnemy(group.prefab, position, spawnPoint.rotation);
                            if (enemy != null)
                                _spawnedEnemies.Add(enemy);
                        }
                    }
                }

                if (AreCurrentWaveEnemiesAlive())
                    return;
            }

            CompleteEncounter();
        }

        private Transform GetSpawnPoint()
        {
            if (_spawnPoints == null || _spawnPoints.Count == 0)
                return transform;

            List<Transform> validPoints = GetValidSpawnPoints();
            if (validPoints.Count == 0)
                return transform;

            return validPoints[UnityEngine.Random.Range(0, validPoints.Count)];
        }

        private bool TryGetNavMeshSpawnPosition(Transform spawnPoint, float radius, out Vector3 result)
        {
            result = default;

            if (spawnPoint == null)
                return false;

            for (int attempt = 0; attempt < _maxSpawnPositionAttempts; attempt++)
            {
                Vector2 offset = UnityEngine.Random.insideUnitCircle * Mathf.Max(0f, radius);
                Vector3 candidate = spawnPoint.position + new Vector3(offset.x, 0f, offset.y);

                if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, _navMeshSampleDistance, _navMeshAreaMask))
                    continue;

                result = hit.position;
                return true;
            }

            return false;
        }

        private List<Transform> GetValidSpawnPoints()
        {
            List<Transform> points = new List<Transform>();
            if (_spawnPoints == null) return points;

            foreach (Transform point in _spawnPoints)
            {
                if (point != null)
                    points.Add(point);
            }

            return points;
        }

        private bool AreCurrentWaveEnemiesAlive()
        {
            foreach (Health enemy in _spawnedEnemies)
            {
                if (enemy != null && enemy.IsAlive)
                    return true;
            }

            return false;
        }

        private void CompleteEncounter()
        {
            if (_completed) return;

            _completed = true;
            _encounterStarted = false;
            _waveSpawned = false;

            UnsubscribeFromPlayerDeath();

            if (_service != null && _activePlayer != null)
                _service.CompleteEncounter(_activePlayer, _data);

            _activePlayer = null;
            _spawnedEnemies.Clear();
        }

        private void SubscribeToPlayerDeath(GameObject player)
        {
            UnsubscribeFromPlayerDeath();

            _playerHealth = player.GetComponentInParent<Health>();
            if (_playerHealth != null)
                _playerHealth.Died += OnPlayerDied;
        }

        private void UnsubscribeFromPlayerDeath()
        {
            if (_playerHealth != null)
                _playerHealth.Died -= OnPlayerDied;

            _playerHealth = null;
        }

        private void OnPlayerDied()
        {
            if (_service != null && _activePlayer != null)
                _service.AbortEncounter(_activePlayer, _data);

            ResetLocalEncounter();
        }

        private void ResetLocalEncounter()
        {
            UnsubscribeFromPlayerDeath();

            foreach (Health enemy in _spawnedEnemies)
            {
                if (enemy != null)
                    _enemySpawnService?.DespawnEnemy(enemy);
            }

            _spawnedEnemies.Clear();
            _currentWaveIndex = 0;
            _waveSpawned = false;
            _encounterStarted = false;
            _activePlayer = null;
        }

        private void UnsubscribeFromService()
        {
            if (_service == null) return;

            _service.CountdownCompleted -= OnCountdownCompleted;
            _service.PlayerExitedCombatArea -= OnPlayerExitedCombatArea;
            _service = null;
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            if (!_showGizmos) return;

            bool areaSelected = Selection.activeTransform == transform;
            bool spawnPointSelected = IsSpawnPointSelected();

            if (_showGizmosWhenUnselected || areaSelected || spawnPointSelected)
            {
                DrawAreaGizmo();
                DrawSpawnPointsGizmos();
            }

            if (areaSelected || spawnPointSelected)
                DrawSpawnRadiusGizmos();
        }

        private bool IsSpawnPointSelected()
        {
            Transform selectedTransform = Selection.activeTransform;
            if (selectedTransform == null || _spawnPoints == null)
                return false;

            foreach (Transform point in _spawnPoints)
            {
                if (point == selectedTransform)
                    return true;
            }

            return false;
        }

        private void DrawAreaGizmo()
        {
            if (_trigger == null) return;

            Collider triggerCollider = _trigger.GetComponent<Collider>();
            if (triggerCollider == null) return;

            Bounds bounds = triggerCollider.bounds;

            Gizmos.color = _areaGizmoColor;
            Gizmos.DrawWireCube(bounds.center, bounds.size);

            Vector3 floorCenter = new Vector3(bounds.center.x, bounds.min.y + _gizmoAreaHeight, bounds.center.z);
            Gizmos.DrawWireSphere(floorCenter, 0.25f);
        }

        private void DrawSpawnPointsGizmos()
        {
            List<Transform> points = GetValidSpawnPoints();
            if (points.Count == 0)
                points.Add(transform);

            foreach (Transform point in points)
            {
                if (point == null) continue;

                Gizmos.color = _spawnPointGizmoColor;
                Gizmos.DrawSphere(point.position, _gizmoSpawnPointSize);
                Gizmos.DrawLine(point.position, point.position + Vector3.up * 1.5f);
                Gizmos.DrawRay(point.position, point.forward * 1.25f);
            }
        }

        private void DrawSpawnRadiusGizmos()
        {
            List<Transform> points = GetValidSpawnPoints();
            if (points.Count == 0)
                points.Add(transform);

            List<float> radii = GetUniqueSpawnRadii();

            Gizmos.color = _spawnRadiusGizmoColor;

            foreach (Transform point in points)
            {
                if (point == null) continue;

                foreach (float radius in radii)
                    DrawHorizontalCircle(point.position, radius);
            }
        }

        private List<float> GetUniqueSpawnRadii()
        {
            List<float> radii = new List<float>();

            foreach (EncounterWave wave in _waves)
            {
                if (wave == null || wave.enemyGroups == null) continue;

                foreach (EnemyGroup group in wave.enemyGroups)
                {
                    if (group == null) continue;

                    float radius = Mathf.Max(0f, group.spawnRadius);
                    bool alreadyAdded = false;

                    foreach (float existingRadius in radii)
                    {
                        if (Mathf.Approximately(existingRadius, radius))
                        {
                            alreadyAdded = true;
                            break;
                        }
                    }

                    if (!alreadyAdded && radius > 0f)
                        radii.Add(radius);
                }
            }

            return radii;
        }

        private void DrawHorizontalCircle(Vector3 center, float radius)
        {
            if (radius <= 0f) return;

            const int segments = 48;
            Vector3 previousPoint = center + Vector3.right * radius;

            for (int i = 1; i <= segments; i++)
            {
                float angle = i * Mathf.PI * 2f / segments;
                Vector3 nextPoint = center + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);

                Gizmos.DrawLine(previousPoint, nextPoint);
                previousPoint = nextPoint;
            }
        }
#endif
    }
}