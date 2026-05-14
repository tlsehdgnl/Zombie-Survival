/**
 * @file WaveData.cs
 * @purpose 특정 웨이브의 구성 정보를 담는 데이터 파일입니다.
 * @responsibility
 * - 웨이브 지속 시간 정의
 * - 등장할 적 종류 및 스폰 간격 설정
 * - 웨이브 종료 시 보상 또는 이벤트 데이터 포함 가능
 */

using System.Collections.Generic;
using UnityEngine;

namespace ProjectCap.Actors.Enemy
{
    [System.Serializable]
    public class EnemySpawnInfo
    {
        public EnemyData enemyData;
        [Range(0f, 1f)] public float spawnProbability = 1f; // 해당 적이 선택될 확률
    }

    [CreateAssetMenu(fileName = "NewWaveData", menuName = "ProjectCap/WaveData")]
    public class WaveData : ScriptableObject
    {
        [Header("웨이브 기본 설정")]
        public int waveIndex;
        public float duration = 60f; // 웨이브 지속 시간 (초)
        
        [Header("스폰 설정")]
        public List<EnemySpawnInfo> spawnableEnemies;
        public float spawnInterval = 1.0f;
        public int spawnCountAtOnce = 1; // 한 번에 생성되는 수
        
        [Header("난이도 보너스")]
        public float healthMultiplier = 1.0f;
        public float damageMultiplier = 1.0f;
        public float expMultiplier = 1.0f;
        public float speedMultiplier = 1.0f;
        public float expMultiplier = 1.0f; 
        public float damageMultiplier = 1.0f; // 공격력 배율 추가
    }
}
