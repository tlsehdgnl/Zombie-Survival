/**
 * @file EnemySpawner.cs
 * @purpose 플레이어 주변에서 적을 생성하고 대규모 물량을 관리하는 시스템입니다.
 * @responsibility
 * - 주기적인 적 스폰 (PoolManager 연동)
 * - 플레이어 위치를 기반으로 화면 밖 스폰 좌표 계산
 * - 시간에 따른 난이도 조절 기초 제공
 */

using System.Collections.Generic;
using UnityEngine;
using ProjectCap.Actors;
using ProjectCap.Actors.Enemy;

namespace ProjectCap.Core
{
    public class EnemySpawner : MonoBehaviour
    {
        [Header("스폰 설정")]
        [SerializeField] private List<EnemyData> enemyDataList;
        [SerializeField] private float spawnInterval = 1.0f;
        [SerializeField] private float spawnRadius = 20.0f; // 플레이어로부터 떨어진 거리
        
        private float _timer;
        private Transform _playerTransform;

        [Header("난이도 조절")]
        [SerializeField] private float minSpawnInterval = 0.2f;
        [SerializeField] private float difficultyIncreaseInterval = 30f; // 30초마다 난이도 상승
        
        private float _initialSpawnInterval;
        private int _spawnCount = 1;
        private float _elapsedTime;

        private void Start()
        {
            _initialSpawnInterval = spawnInterval;
            _timer = spawnInterval;
        }

        private void Update()
        {
            if (PlayerController.Instance == null) return;

            _elapsedTime += Time.deltaTime;
            
            // 30초마다 스폰 간격 줄이기 및 스폰 마릿수 늘리기
            if (_elapsedTime >= difficultyIncreaseInterval)
            {
                spawnInterval = Mathf.Max(minSpawnInterval, spawnInterval - 0.1f);
                _spawnCount++; // 한 번에 스폰되는 마릿수 증가
                _elapsedTime = 0f;
                // Debug.Log($"[Spawner] 난이도 상승! 간격: {spawnInterval}, 마릿수: {_spawnCount}");
            }

            _timer -= Time.deltaTime;

            if (_timer <= 0)
            {
                for (int i = 0; i < _spawnCount; i++)
                {
                    SpawnEnemy();
                }
                _timer = spawnInterval;
            }
        }

        private void SpawnEnemy()
        {
            if (enemyDataList == null || enemyDataList.Count == 0) return;

            // 1. 랜덤하게 적 데이터 선택
            EnemyData data = enemyDataList[Random.Range(0, enemyDataList.Count)];
            if (data.prefab == null) return;

            // 2. 플레이어 주변 화면 밖 랜덤 위치 계산
            Vector2 randomPos = Random.insideUnitCircle.normalized * spawnRadius;
            Vector3 spawnPos = new Vector3(
                PlayerController.Instance.transform.position.x + randomPos.x,
                0, // 3D 평면 게임 기준 (Y축 고정)
                PlayerController.Instance.transform.position.z + randomPos.y
            );

            // 3. PoolManager에서 객체 대여
            GameObject enemyGo = PoolManager.Instance.Get(data.prefab);
            enemyGo.transform.position = spawnPos;
            
            // Note: EnemyBase의 OnEnable()이 자동으로 데이터 초기화와 UpdateManager 등록을 수행합니다.
        }
    }
}
