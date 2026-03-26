/**
 * @file EnemySpawner.cs
 * @purpose 웨이브 시스템과 데이터 기반 스폰 로직을 관리하는 시스템입니다.
 * @responsibility
 * - WaveData 리스트를 순회하며 웨이브 진행 (시간 기반)
 * - 각 웨이브에 정의된 배율(Multiplier)을 적에게 적용
 * - IUpdatable을 통한 중앙 집중식 업데이트 제어
 */

using System.Collections.Generic;
using UnityEngine;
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
        [SerializeField] private float spawnHeight = 0f; // 스폰될 Y축 높이 설정 추가
        
        private int _currentWaveIndex = 0;
        private float _waveTimer;
        private float _spawnTimer;
        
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
                // Debug.Log("[EnemySpawner] UpdateManager 등록 성공!");
            }
        }

        private void ResetSpawner()
        {
            _currentWaveIndex = 0;
            _waveTimer = 0f;
            
            if (CurrentWave != null)
            {
                _spawnTimer = CurrentWave.spawnInterval;
                // Debug.Log($"[EnemySpawner] 스패너 초기화 완료. 첫 번째 웨이브 간격: {CurrentWave.spawnInterval}");
            }
        }

        public void OnUpdate(float deltaTime)
        {
            // 만약 어떤 이유로든 등록이 안 된 상태라면 무시
            if (!_isRegistered) return;

            if (TestPlayerMovement.Instance == null) return;
            if (CurrentWave == null) return;

            // 1. 웨이브 시간 관리
            _waveTimer += deltaTime;
            if (_waveTimer >= CurrentWave.duration)
            {
                TransitionToNextWave();
            }

            // 2. 적 스폰 타이머 관리
            _spawnTimer -= deltaTime;
            if (_spawnTimer <= 0)
            {
                for (int i = 0; i < CurrentWave.spawnCountAtOnce; i++)
                {
                    SpawnEnemy();
                }
                // 스폰 간격 재설정 (최소 0.1초 보장)
                _spawnTimer = Mathf.Max(0.1f, CurrentWave.spawnInterval);
            }
        }

        private void TransitionToNextWave()
        {
            _currentWaveIndex++;
            _waveTimer = 0f;
            
            if (CurrentWave != null)
            {
                _spawnTimer = CurrentWave.spawnInterval;
                Debug.Log($"[EnemySpawner] 다음 웨이브 시작! (Wave Index: {_currentWaveIndex + 1})");
            }
            else
            {
                Debug.Log("[EnemySpawner] 모든 웨이브가 완료되었습니다.");
            }
        }

        private void SpawnEnemy()
        {
            if (CurrentWave == null || CurrentWave.spawnableEnemies == null || CurrentWave.spawnableEnemies.Count == 0) return;

            // 1. 확률 기반 적 데이터 선택
            EnemyData data = SelectRandomEnemy(CurrentWave.spawnableEnemies);
            if (data == null || data.prefab == null)
            {
                Debug.LogWarning("[EnemySpawner] 스폰할 적 데이터나 프리팹이 설정되지 않았습니다.");
                return;
            }

            // 2. 플레이어 주변 랜덤 위치 계산 (화면 밖)
            Vector2 randomPos = Random.insideUnitCircle.normalized * spawnRadius;
            Vector3 spawnPos = new Vector3(
                TestPlayerMovement.Instance.transform.position.x + randomPos.x,
                spawnHeight, // 인스펙터에서 설정한 높이 사용
                TestPlayerMovement.Instance.transform.position.z + randomPos.y
            );

            // 3. PoolManager에서 객체 대여 및 초기화
            if (PoolManager.Instance == null)
            {
                Debug.LogError("[EnemySpawner] PoolManager를 찾을 수 없습니다!");
                return;
            }

            GameObject enemyGo = PoolManager.Instance.Get(data.prefab);
            enemyGo.transform.SetParent(null);
            enemyGo.transform.position = spawnPos;
            
            EnemyBase enemyBase = enemyGo.GetComponent<EnemyBase>();
            if (enemyBase != null)
            {
                // 소환 시 명시적으로 데이터를 주입하여 Null 에러 원천 차단
                enemyBase.SetData(data);
                // 웨이브 데이터의 능력치 배율 적용
                enemyBase.Initialize(CurrentWave.healthMultiplier, CurrentWave.speedMultiplier);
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
                if (randomValue <= cumulativeProbability)
                {
                    return info.enemyData;
                }
            }

            return spawnInfos[0].enemyData;
        }
    }
}
