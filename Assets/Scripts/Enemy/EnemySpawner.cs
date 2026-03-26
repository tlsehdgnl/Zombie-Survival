/**
 * @file EnemySpawner.cs
 * @purpose 웨이브 시스템과 데이터 기반 스폰 로직을 관리하는 시스템입니다.
 * @responsibility
 * - 플레이어와 일정 거리(Trigger Distance) 이내일 때만 활성화되어 스폰 시작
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
        [SerializeField] private float spawnHeight = 0f; 
        
        [Header("활성화 설정")]
        [SerializeField] private float triggerDistance = 20.0f; // 이 거리 안에 플레이어가 들어와야 스폰 시작
        [SerializeField] private bool showGizmos = true;      // 에디터에서 범위를 보기 위한 옵션
        
        private int _currentWaveIndex = 0;
        private float _waveTimer;
        private float _spawnTimer;
        private bool _isActivated = false; // 스패너 활성화 여부
        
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
                _spawnTimer = CurrentWave.spawnInterval;
            }
        }

        public void OnUpdate(float deltaTime)
        {
            if (!_isRegistered) return;
            if (TestPlayerMovement.Instance == null) return;

            // 1. 활성화 거리 체크
            if (!_isActivated)
            {
                float distanceToPlayer = Vector3.Distance(transform.position, TestPlayerMovement.Instance.transform.position);
                if (distanceToPlayer <= triggerDistance)
                {
                    _isActivated = true;
                    Debug.Log($"[EnemySpawner] 플레이어 감지! 스폰을 시작합니다: {name}");
                }
                else
                {
                    return; // 범위 밖이면 아무것도 하지 않음
                }
            }

            if (CurrentWave == null) return;

            // 2. 웨이브 시간 관리
            _waveTimer += deltaTime;
            if (_waveTimer >= CurrentWave.duration)
            {
                TransitionToNextWave();
            }

            // 3. 적 스폰 타이머 관리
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
            _currentWaveIndex++;
            _waveTimer = 0f;
            
            if (CurrentWave != null)
            {
                _spawnTimer = CurrentWave.spawnInterval;
                Debug.Log($"[EnemySpawner] 다음 웨이브 시작! (Wave Index: {_currentWaveIndex + 1})");
            }
        }

        private void SpawnEnemy()
        {
            if (CurrentWave == null || CurrentWave.spawnableEnemies == null || CurrentWave.spawnableEnemies.Count == 0) return;

            EnemyData data = SelectRandomEnemy(CurrentWave.spawnableEnemies);
            if (data == null || data.prefab == null) return;

            // 핵심 수정: 플레이어 위치 대신 '스패너 자신의 위치'를 기준으로 랜덤 좌표 계산
            Vector2 randomOffset = Random.insideUnitCircle * spawnRadius;
            Vector3 spawnPos = new Vector3(
                transform.position.x + randomOffset.x,
                spawnHeight, 
                transform.position.z + randomOffset.y
            );

            if (PoolManager.Instance == null) return;

            GameObject enemyGo = PoolManager.Instance.Get(data.prefab);
            enemyGo.transform.SetParent(null); 
            enemyGo.transform.position = spawnPos;
            
            EnemyBase enemyBase = enemyGo.GetComponent<EnemyBase>();
            if (enemyBase != null)
            {
                enemyBase.SetData(data);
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
                if (randomValue <= cumulativeProbability) return info.enemyData;
            }

            return spawnInfos[0].enemyData;
        }

        // 에디터 화면(Scene 뷰)에서 범위를 눈으로 확인할 수 있게 그려줍니다.
        private void OnDrawGizmos()
        {
            if (!showGizmos) return;

            // 작동 범위 (노란색/빨간색)
            Gizmos.color = _isActivated ? Color.red : Color.yellow;
            Gizmos.DrawWireSphere(transform.position, triggerDistance);

            // 소환되는 적들의 반경 (하늘색)
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, spawnRadius);
        }
    }
}
