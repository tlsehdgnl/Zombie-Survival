/**
 * @file RangedEnemyData.cs
 * @purpose 원거리 공격을 수행하는 적의 특수 데이터를 저장합니다.
 * @responsibility
 * - 투사체 프리팹 및 속도 등 원거리 공격 관련 데이터 정의
 */

using UnityEngine;

namespace ProjectCap.Actors.Enemy
{
    [CreateAssetMenu(fileName = "NewRangedEnemyData", menuName = "ProjectCap/RangedEnemyData")]
    public class RangedEnemyData : EnemyData
    {
        [Header("원거리 공격 설정")]
        public GameObject projectilePrefab;
        public float projectileSpeed = 10.0f;
        public float projectileLifeTime = 5.0f;
    }
}
