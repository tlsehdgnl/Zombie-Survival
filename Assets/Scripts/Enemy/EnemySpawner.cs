/**
 * @file EnemySpawner.cs
 * @purpose 웨이브 시스템과 데이터 기반 스폰 로직을 관리하는 시스템입니다.
 */

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using ProjectCap.Actors;
using ProjectCap.Actors.Enemy;
using ProjectCap.Utils;

namespace ProjectCap.Core
{
    public class EnemySpawner : MonoBehaviour, IUpdatable
    {
        [Header("웨이브 설정")]
        [SerializeField] private List<WaveData> waveDataList;
        [SerializeField] private float spawnRadius = 25.0f;
        [SerializeField] private float spawnHeight = 0f; 
        
        [Header("활성화 설정")]
        [SerializeField] private float triggerDistance = 20.0f; 
        [SerializeField] private bool showGizmos = true;      
        
        private int _currentWaveIndex = 0;
        private float _waveTimer;
        private float _spawnTimer;
        private bool _isActivated = false; 
        
        private WaveData CurrentWave => (waveDataList != null && _currentWaveIndex < waveDataList.Count) ? waveDataList[_currentWaveIndex] : null;

        private bool _isRegistered = false;

        private void Start()
        {
            RegisterToUpdateManager();
            ResetSpawner();
        }

        private void OnEnable()
        {
            RegisterToUpdateManager();
        }

        private void OnDisable()
        {
            if (UpdateManager.Instance != null)
            {
                UpdateManager.Instance.Unregister(this);
                _isRegistered = false;
            }
        }

        private void RegisterToUpdateManager()
        {
            if (_isRegistered) return;
            if (UpdateManager.Instance != null)
            {
                UpdateManager.Instance.Register(this);
                _isRegistered = true;
            }
        }

        private void ResetSpawner()
        {
            _currentWaveIndex = 0;
            _waveTimer = 0f;
            _isActivated = false;
            
            if (CurrentWave != null)
            {
                _spawnTimer = 0f; 
            }
        }

        public void OnUpdate(float deltaTime)
        {
            if (!_isRegistered) return;
            if (TestPlayerMovement.Instance == null) return;

            if (CurrentWave == null) return;

            _waveTimer += deltaTime;
            if (_waveTimer >= CurrentWave.duration)
            {
                TransitionToNextWave();
            }

            _spawnTimer -= deltaTime;
            if (_spawnTimer <= 0)
            {
                for (int i = 0; i < CurrentWave.spawnCountAtOnce; i++)
                {
                    SpawnEnemy();
                }
                _spawnTimer = Mathf.Max(0.1f, CurrentWave.spawnInterval);
            }
        }

        private void TransitionToNextWave()
        {
            ClearAllEnemies();
            _currentWaveIndex++;
            _waveTimer = 0f;
            
            if (CurrentWave != null)
            {
                _spawnTimer = 0f; 
                Debug.Log($"[EnemySpawner] 다음 웨이브 시작! (Wave Index: {_currentWaveIndex + 1})");
            }
        }

        private void ClearAllEnemies()
        {
            EnemyBase[] remainingEnemies = Object.FindObjectsByType<EnemyBase>(FindObjectsSortMode.None);
            foreach (var enemy in remainingEnemies)
            {
                if (enemy != null && enemy.gameObject.activeSelf)
                {
                    enemy.Clear();
                }
            }
        }

        private void SpawnEnemy()
        {
            if (CurrentWave == null || CurrentWave.spawnableEnemies == null || CurrentWave.spawnableEnemies.Count == 0) return;
            if (TestPlayerMovement.Instance == null) return;

            EnemyData data = SelectRandomEnemy(CurrentWave.spawnableEnemies);
            if (data == null || data.prefab == null) return;

            Vector3 playerPos = TestPlayerMovement.Instance.transform.position;
            Vector3 spawnPos = Vector3.zero;

            // --- 수정: 고정 spawnHeight 대신 플레이어의 Y축을 기본으로 사용 (지형 높이 대응) ---
            float baseHeight = playerPos.y;

            // 핵심: 보스(BossData)라면 플레이어 정면에 소환
            if (data.name.Contains("Boss") || (data.enemyName != null && data.enemyName.Contains("Boss")))
            {
                Vector3 playerForward = TestPlayerMovement.Instance.transform.forward;
                playerForward.y = 0;
                spawnPos = playerPos + (playerForward.normalized * 15f);
                spawnPos.y = baseHeight;
            }
            else
            {
                // 일반 적은 랜덤 원형 위치 계산
                Vector2 randomOffset = Random.insideUnitCircle.normalized * spawnRadius; 
                spawnPos = new Vector3(
                    playerPos.x + randomOffset.x,
                    baseHeight, 
                    playerPos.z + randomOffset.y
                );
            }

            // --- 수정: NavMesh 검사 로직 완화 ---
            // 검색 반경을 10m로 확장하고, 실패하더라도 원래 계산된 spawnPos에서 생성을 진행합니다.
            if (NavMesh.SamplePosition(spawnPos, out NavMeshHit hit, 10.0f, NavMesh.AllAreas))
            {
                spawnPos = hit.position;
            }
            else
            {
                // 실패 시 로그만 남기고 일단 소환 (게임 중단 방지)
                Debug.LogWarning($"[EnemySpawner] Could not find exact NavMesh point for {data.enemyName}, spawning at original pos: {spawnPos}");
            }

            if (PoolManager.Instance == null) return;

            GameObject enemyGo = PoolManager.Instance.Get(data.prefab, spawnPos, Quaternion.identity);
            
            EnemyBase enemyBase = enemyGo.GetComponent<EnemyBase>();
            if (enemyBase != null)
            {
                enemyBase.SetData(data);
                enemyBase.Initialize(
                    CurrentWave.healthMultiplier, 
                    CurrentWave.speedMultiplier, 
                    CurrentWave.expMultiplier,
                    CurrentWave.damageMultiplier
                );
            }
        }

        private EnemyData SelectRandomEnemy(List<EnemySpawnInfo> spawnInfos)
        {
            float totalProbability = 0;
            foreach (var info in spawnInfos) totalProbability += info.spawnProbability;
            if (totalProbability <= 0) return spawnInfos[0].enemyData;

            float randomValue = Random.Range(0, totalProbability);
            float cumulativeProbability = 0;
            foreach (var info in spawnInfos)
            {
                cumulativeProbability += info.spawnProbability;
                if (randomValue <= cumulativeProbability) return info.enemyData;
            }
            return spawnInfos[0].enemyData;
        }

        private void OnDrawGizmos()
        {
            if (!showGizmos) return;
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, triggerDistance);
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, spawnRadius);
        }
    }
}