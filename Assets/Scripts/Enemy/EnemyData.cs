/**
 * @file EnemyData.cs
 * @purpose 적의 능력치(체력, 속도, 공격력 등)를 저장하는 데이터 파일 형식입니다.
 * @responsibility
 * - 적의 기본 스탯 정의 (Data-Driven)
 * - ScriptableObject를 통해 에디터에서 쉽게 적의 종류를 생성
 */

using UnityEngine;

namespace ProjectCap.Actors.Enemy
{
    [CreateAssetMenu(fileName = "NewEnemyData", menuName = "ProjectCap/EnemyData")]
    public class EnemyData : ScriptableObject
    {
        [Header("기본 능력치")]
        public string enemyName;
        public float maxHealth = 100f;
        public float moveSpeed = 3f;
        
        [Header("전투 능력치")]
        public float attackDamage = 5f;
        public float attackRange = 1f;
        public float attackCooldown = 1f;
        [Range(0f, 1f)] public float knockbackResistance = 0f; // 넉백 저항력 (0: 그대로 밀림, 1: 안 밀림)
        
        [Header("보상")]
        public int expReward = 10;
        
        [Header("시각 효과")]
        public GameObject prefab;
    }
}
