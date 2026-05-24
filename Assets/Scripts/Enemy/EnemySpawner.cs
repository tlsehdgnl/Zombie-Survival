/**
 * @file EnemySpawner.cs
 * @purpose 웨이브 시스템과 데이터 기반 스폰 로직을 관리하는 시스템입니다.
 */

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using ProjectCap.Actors;
using ProjectCap.Actors.Enemy;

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
        [SerializeField] private LayerMask groundLayerMask; // [추가] 지면 인식을 위한 레이어 마스크

        [Header("보스 웨이브 설정")]
        [SerializeField] private int bossWaveIndex = 4; // Wave 5 (인덱스 0부터 시작하므로 4)
        [SerializeField] private Vector3 bossTeleportPos = new Vector3(380f, 17f, 400f);
        [SerializeField] private Vector3 bossTeleportRot = new Vector3(0, 0, 0);
        [SerializeField] private bool useBossFixedSpawnPos = false; // 고정 좌표 사용 여부 체크박스
        [SerializeField] private Vector3 bossFixedSpawnPos = new Vector3(385f, 17f, 400f); // 보스 고정 소환 위치
        [SerializeField] private float bossSpawnDistance = 15.0f; // 보스 소환 거리 (고정 좌표 미사용 시)
        
        private int _currentWaveIndex = 0;
        private float _waveTimer;
        private float _spawnTimer;
        private bool _isActivated = false; 
        private bool _isBossTransitioning = false;
        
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
            _isBossTransitioning = false;
            
            if (CurrentWave != null)
            {
                _spawnTimer = 0f; 
            }
        }

        public void OnUpdate(float deltaTime)
        {
            if (!_isRegistered) return;
            if (_isBossTransitioning) return; // 보스 전환 중에는 업데이트 중지
            if (PlayerController.Instance == null) return;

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
            
            if (_currentWaveIndex == bossWaveIndex)
            {
                StartCoroutine(BossTransitionRoutine());
            }
            else if (CurrentWave != null)
            {
                _spawnTimer = 0f; 
                Debug.Log($"[EnemySpawner] 다음 웨이브 시작! (Wave Index: {_currentWaveIndex + 1})");
            }
        }

        private IEnumerator BossTransitionRoutine()
        {
            _isBossTransitioning = true;
            Debug.Log("[EnemySpawner] 보스 웨이브 전환 시작...");

            // [추가] 환경을 밤으로 전환
            if (EnvironmentManager.Instance != null)
            {
                EnvironmentManager.Instance.ChangeToNight();
            }

            if (PlayerController.Instance != null)
            {
                // 플레이어 텔레포트
                PlayerController.Instance.Teleport(bossTeleportPos, Quaternion.Euler(bossTeleportRot));
                
                // [추가] 텔레포트 즉시 조작 잠금
                PlayerController.Instance.SetInputLock(true);

                Debug.Log("[EnemySpawner] 플레이어를 보스 구역으로 이동시키고 조작을 잠갔습니다. 4초 후 보스가 소환됩니다.");
            }

            // 4초 대기 (이 시간 동안 플레이어는 멈춰있음)
            yield return new WaitForSeconds(4f);

            _isBossTransitioning = false;
            _spawnTimer = 0f; 
            Debug.Log($"[EnemySpawner] 보스 웨이브 시작! (Wave Index: {_currentWaveIndex + 1})");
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
            if (PlayerController.Instance == null) return;

            EnemyData data = SelectRandomEnemy(CurrentWave.spawnableEnemies);
            if (data == null || data.prefab == null) return;

            Vector3 playerPos = PlayerController.Instance.transform.position;
            Vector3 spawnPos = Vector3.zero;
            float baseHeight = playerPos.y;

            // 보스 여부 판별 (대소문자 구분 없이 "Boss" 포함 여부 확인)
            bool isBoss = (data.name != null && data.name.IndexOf("Boss", System.StringComparison.OrdinalIgnoreCase) >= 0) || 
                         (data.enemyName != null && data.enemyName.IndexOf("Boss", System.StringComparison.OrdinalIgnoreCase) >= 0);

            if (isBoss)
            {
                // 체크박스가 켜져 있다면 고정 좌표 사용
                if (useBossFixedSpawnPos)
                {
                    spawnPos = bossFixedSpawnPos;
                    Debug.Log($"[EnemySpawner] 보스 고정 좌표 소환 모드: {spawnPos}");
                }
                else
                {
                    Vector3 playerForward = PlayerController.Instance.transform.forward;
                    playerForward.y = 0;
                    spawnPos = playerPos + (playerForward.normalized * bossSpawnDistance);
                    spawnPos.y = baseHeight;
                    Debug.Log($"[EnemySpawner] 보스 상대 좌표 소환 모드: {spawnPos}");
                }
            }
            else
            {
                // 일반 적은 랜덤 원형 위치 계산
                Vector2 randomOffset = Random.insideUnitCircle.normalized * spawnRadius; 
                Vector3 rawSpawnPos = new Vector3(
                    playerPos.x + randomOffset.x,
                    playerPos.y + 20f, // 하늘 위에서 아래로 레이를 쏨
                    playerPos.z + randomOffset.y
                );

                // [개선] 하늘에서 아래로 레이캐스트를 쏴서 실제 지면(Ground)을 찾음
                if (Physics.Raycast(rawSpawnPos, Vector3.down, out RaycastHit hit, 50f, groundLayerMask))
                {
                    spawnPos = hit.point;
                }
                else
                {
                    // 땅을 못 찾았으면 스폰 취소 (낭떠러지 등)
                    return;
                }
            }

            // NavMesh 검사 (고정 좌표 모드인 보스는 검사를 건너뜁니다 - 위치 정확도 보장)
            if (isBoss && useBossFixedSpawnPos)
            {
                // 고정 좌표 사용 시에는 NavMesh 보정을 하지 않고 그 자리에 바로 생성
            }
            else
            {
                // [수정] 반경을 10.0f -> 2.0f로 대폭 축소하여 옥상으로 튀는 것 방지
                float sampleRadius = isBoss ? 1.0f : 2.0f; 
                if (NavMesh.SamplePosition(spawnPos, out NavMeshHit navHit, sampleRadius, NavMesh.AllAreas))
                {
                    spawnPos = navHit.position;
                }
                else if (isBoss)
                {
                    Debug.LogWarning($"[EnemySpawner] 보스 구역 NavMesh 미검출! 계산된 위치({spawnPos})에 강제 소환합니다.");
                }
                else
                {
                    // 일반 좀비인데 근처에 내비메쉬가 없으면 스폰 취소
                    return;
                }
            }

            if (PoolManager.Instance == null) return;

            GameObject enemyGo = PoolManager.Instance.Get(data.prefab, spawnPos, Quaternion.identity);
            
            // 보스의 경우 에이전트 간섭 방지를 위해 위치 재설정
            if (isBoss)
            {
                UnityEngine.AI.NavMeshAgent agent = enemyGo.GetComponent<UnityEngine.AI.NavMeshAgent>();
                if (agent != null) agent.enabled = false;
                enemyGo.transform.position = spawnPos;
                Debug.Log($"[EnemySpawner] 보스 최종 소환 위치 강제 설정: {spawnPos}");
            }
            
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