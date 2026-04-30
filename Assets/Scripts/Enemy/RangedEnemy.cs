/**
 * @file RangedEnemy.cs
 * @purpose 플레이어와 거리를 유지하며 투사체 공격을 수행하는 적입니다.
 * @responsibility
 * - 사거리 내에서 공격 시 애니메이션 실행 및 이벤트 수신
 * - 애니메이션 이벤트(OnRangedAttack)를 통한 투사체 생성 및 발사
 * - RangedEnemyData 기반의 투사체 속성 관리
 */

using UnityEngine;
using ProjectCap.Core;
using ProjectCap.Actors;
using ProjectCap.Utils;

namespace ProjectCap.Actors.Enemy
{
    public class RangedEnemy : EnemyBase
    {
        private RangedEnemyData _rangedData;
        
        // 투사체 발사 위치 (에디터에서 지정 가능, 없을 경우 본체 위치 사용)
        [SerializeField] private Transform projectileFirePoint;

        protected override void Awake()
        {
            base.Awake();
            
            // 데이터 타입 검증 및 캐싱
            if (enemyData is RangedEnemyData rd)
            {
                _rangedData = rd;
            }
        }

        public override void Initialize(float healthMultiplier = 1, float speedMultiplier = 1, float damageMultiplier = 1, float expMultiplier = 1)
        {
            base.Initialize(healthMultiplier, speedMultiplier, damageMultiplier, expMultiplier);
            
            if (enemyData is RangedEnemyData rd)
            {
                _rangedData = rd;
            }
        }

        protected override void UpdateChasing(float deltaTime)
        {
            if (movement == null || TestPlayerMovement.Instance == null) return;

            float distanceToPlayer = Vector3.Distance(transform.position, TestPlayerMovement.Instance.transform.position);

            if (distanceToPlayer <= enemyData.attackRange)
            {
                ChangeState(EnemyState.Attacking);
                return;
            }

            movement.OnUpdate(deltaTime);
        }

        protected override void UpdateAttacking(float deltaTime)
        {
            if (TestPlayerMovement.Instance == null) return;

            float distanceToPlayer = Vector3.Distance(transform.position, TestPlayerMovement.Instance.transform.position);

            if (distanceToPlayer > enemyData.attackRange)
            {
                ChangeState(EnemyState.Chasing);
                return;
            }

            Vector3 targetDir = (TestPlayerMovement.Instance.transform.position - transform.position).normalized;
            targetDir.y = 0; 
            if (targetDir != Vector3.zero)
            {
                transform.forward = Vector3.Slerp(transform.forward, targetDir, deltaTime * 5f);
            }

            base.UpdateAttacking(deltaTime);
        }

        protected override void Attack()
        {
            // 1. 이제 Attack()에서는 애니메이션만 실행합니다.
            if (animator != null)
            {
                animator.SetTrigger("Attack");
            }
        }

        /// <summary>
        /// 애니메이션 이벤트에 의해 호출되는 실제 발사 로직입니다.
        /// 활시위를 놓는 정확한 프레임에 이벤트를 추가하고 Function 이름을 "OnRangedAttack"으로 설정하세요.
        /// </summary>
        public void OnRangedAttack()
        {
            if (_rangedData == null || _rangedData.projectilePrefab == null)
            {
                // 데이터가 없을 경우 배율이 적용된 대미지 처리 (폴백)
                if (TestPlayerMovement.Instance != null)
                {
                    TestPlayerMovement.Instance.TakeDamage(_currentDamage);
                }
                return;
            }

            if (TestPlayerMovement.Instance == null) return;

            // 1. 투사체 발사 위치 결정 (projectileFirePoint가 없으면 캐릭터 약간 위에서 발사)
            Vector3 spawnPos = projectileFirePoint != null ? projectileFirePoint.position : transform.position + Vector3.up * 1.5f;
            
            // 2. 발사 방향 계산
            Vector3 fireDir = (TestPlayerMovement.Instance.transform.position - spawnPos).normalized;

            // 3. 풀에서 투사체 가져오기
            GameObject projGo = PoolManager.Instance.Get(_rangedData.projectilePrefab);
            projGo.transform.position = spawnPos;

            // 4. 투사체 초기화
            EnemyProjectile projectile = projGo.GetComponent<EnemyProjectile>();
            if (projectile != null)
            {
                projectile.Initialize(
                    fireDir, 
                    _rangedData.projectileSpeed, 
                    _currentDamage, 
                    _rangedData.projectileLifeTime, 
                    _rangedData.projectilePrefab
                );
            }
        }
    }
}
