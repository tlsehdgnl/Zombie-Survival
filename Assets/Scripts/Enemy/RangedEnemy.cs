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
            if (movement == null || PlayerController.Instance == null) return;
            float distanceToPlayer = Vector3.Distance(transform.position, PlayerController.Instance.transform.position);
            if (distanceToPlayer <= enemyData.attackRange)
            {
                ChangeState(EnemyState.Attacking);
                return;
            }
            movement.OnUpdate(deltaTime);
        }

        protected override void UpdateAttacking(float deltaTime)
        {
            if (PlayerController.Instance == null) return;
            float distanceToPlayer = Vector3.Distance(transform.position, PlayerController.Instance.transform.position);
            
            // 사거리 밖이거나 시야가 가려지면 추격 상태로 전환
            if (distanceToPlayer > enemyData.attackRange || !CanSeePlayer())
            {
                ChangeState(EnemyState.Chasing);
                return;
            }

            Vector3 targetDir = (PlayerController.Instance.transform.position - transform.position).normalized;
            targetDir.y = 0; 
            if (targetDir != Vector3.zero)
            {
                transform.forward = Vector3.Slerp(transform.forward, targetDir, deltaTime * 5f);
            }
            base.UpdateAttacking(deltaTime);
        }

        private bool CanSeePlayer()
        {
            if (PlayerController.Instance == null) return false;

            Vector3 eyePos = transform.position + Vector3.up * 1.5f; // 적의 눈높이
            Vector3 targetPos = PlayerController.Instance.transform.position + Vector3.up * 1.0f; // 플레이어의 몸통 높이
            Vector3 dir = (targetPos - eyePos).normalized;
            float dist = Vector3.Distance(eyePos, targetPos);

            // 장애물 레이어(Ground, Default 등)를 체크. Player 레이어는 무시해야 함.
            int mask = LayerMask.GetMask("Ground", "Default");
            
            // 만약 장애물에 부딪혔다면 시야가 가려진 것
            if (Physics.Raycast(eyePos, dir, out RaycastHit hit, dist, mask))
            {
                return false;
            }

            return true;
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
            if (PlayerController.Instance == null) return;

            Vector3 spawnPos = projectileFirePoint != null ? projectileFirePoint.position : transform.position + Vector3.up * 1.5f;
            Vector3 fireDir = (PlayerController.Instance.transform.position - spawnPos).normalized;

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