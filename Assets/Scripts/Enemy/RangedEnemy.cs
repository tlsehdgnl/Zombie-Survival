/**
 * @file RangedEnemy.cs
 * @purpose 플레이어와 거리를 유지하며 투사체 공격을 수행하는 적입니다.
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
        [SerializeField] private Transform projectileFirePoint;

        protected override void Awake()
        {
            base.Awake();
            if (enemyData is RangedEnemyData rd) _rangedData = rd;
        }

        public override void Initialize(float healthMultiplier = 1, float speedMultiplier = 1, float expMultiplier = 1, float damageMultiplier = 1)
        {
            base.Initialize(healthMultiplier, speedMultiplier, expMultiplier, damageMultiplier);
            if (enemyData is RangedEnemyData rd) _rangedData = rd;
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
            if (animator != null) animator.SetTrigger("Attack");
        }

        public void OnRangedAttack()
        {
            if (_rangedData == null || _rangedData.projectilePrefab == null)
            {
                base.Attack();
                return;
            }
            if (TestPlayerMovement.Instance == null) return;

            Vector3 spawnPos = projectileFirePoint != null ? projectileFirePoint.position : transform.position + Vector3.up * 1.5f;
            Vector3 fireDir = (TestPlayerMovement.Instance.transform.position - spawnPos).normalized;

            GameObject projGo = PoolManager.Instance.Get(_rangedData.projectilePrefab);
            projGo.transform.position = spawnPos;

            EnemyProjectile projectile = projGo.GetComponent<EnemyProjectile>();
            if (projectile != null)
            {
                // 투사체에도 공격력 배율 적용
                projectile.Initialize(
                    fireDir, 
                    _rangedData.projectileSpeed, 
                    _rangedData.attackDamage * currentDamageMultiplier, 
                    _rangedData.projectileLifeTime, 
                    _rangedData.projectilePrefab
                );
            }
        }
    }
}