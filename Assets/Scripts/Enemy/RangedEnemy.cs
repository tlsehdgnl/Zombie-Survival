/**
 * @file RangedEnemy.cs
 * @purpose 플레이어와 거리를 유지하며 투사체 공격을 수행하는 적입니다.
 * @responsibility
 * - 사거리 내에서 공격 시 투사체 생성 및 발사
 * - 사거리 진입 시 이동 정지 (FSM 상태 전환 활용)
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
            else if (enemyData != null)
            {
                Debug.LogWarning($"[RangedEnemy] {gameObject.name}의 데이터가 RangedEnemyData가 아닙니다.");
            }
        }

        public override void Initialize(float healthMultiplier = 1, float speedMultiplier = 1)
        {
            base.Initialize(healthMultiplier, speedMultiplier);
            
            // 데이터 재검증 (SetData 호출 후 초기화 시점 대응)
            if (enemyData is RangedEnemyData rd)
            {
                _rangedData = rd;
            }
        }

        protected override void UpdateChasing(float deltaTime)
        {
            if (movement == null || TestPlayerMovement.Instance == null) return;

            float distanceToPlayer = Vector3.Distance(transform.position, TestPlayerMovement.Instance.transform.position);

            // 원거리 적은 사거리 안으로 들어오면 이동을 멈추고 공격 상태로 전환
            if (distanceToPlayer <= enemyData.attackRange)
            {
                // 이동 정지 (속도를 0으로 전달하거나 movement의 별도 메서드 활용 가능)
                // 현재 EnemyMovement는 매 프레임 위치를 업데이트하므로, 여기서 공격 상태로 전환하면 EnemyBase의 OnUpdate에서 movement가 호출되지 않음.
                ChangeState(EnemyState.Attacking);
                return;
            }

            // 사거리 밖이라면 계속 추적
            movement.OnUpdate(deltaTime);
        }

        protected override void UpdateAttacking(float deltaTime)
        {
            if (TestPlayerMovement.Instance == null) return;

            float distanceToPlayer = Vector3.Distance(transform.position, TestPlayerMovement.Instance.transform.position);

            // 사거리 밖으로 나가면 다시 추적 상태로
            if (distanceToPlayer > enemyData.attackRange)
            {
                ChangeState(EnemyState.Chasing);
                return;
            }

            // 플레이어를 계속 바라보도록 설정 (회전 로직)
            Vector3 targetDir = (TestPlayerMovement.Instance.transform.position - transform.position).normalized;
            targetDir.y = 0; // 높이 차이 무시
            if (targetDir != Vector3.zero)
            {
                transform.forward = Vector3.Slerp(transform.forward, targetDir, deltaTime * 5f);
            }

            // 베이스 클래스의 쿨타임 로직 수행
            base.UpdateAttacking(deltaTime);
        }

        protected override void Attack()
        {
            if (_rangedData == null || _rangedData.projectilePrefab == null)
            {
                // 기본 공격이라도 수행
                base.Attack();
                return;
            }

            if (TestPlayerMovement.Instance == null) return;

            // 1. 투사체 발사 위치 결정
            Vector3 spawnPos = projectileFirePoint != null ? projectileFirePoint.position : transform.position + Vector3.up * 1.0f;
            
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
                    _rangedData.attackDamage, 
                    _rangedData.projectileLifeTime, 
                    _rangedData.projectilePrefab
                );
            }

            // 5. 공격 애니메이션 트리거 (EnemyBase에서 이미 ChangeState 시점에 한 번 호출되지만, 
            // 쿨타임마다 반복 실행하기 위해 추가 호출이 필요할 수 있음)
            if (animator != null)
            {
                animator.SetTrigger("Attack");
            }
        }
    }
}
