/**
 * @file EnemyBase.cs
 * @purpose 모든 적 유닛의 공통적인 동작(이동, 공격, 넉백, 사망)을 상태 머신(FSM)으로 관리하는 베이스 클래스입니다.
 * @responsibility
 * - 상태(State)에 따른 행동 정의 및 전환 제어
 * - EnemyData 기반 스탯 초기화 및 하위 컴포넌트 관리
 * - IUpdatable 인터페이스를 통한 중앙 집중식 업데이트 수신
 */

using UnityEngine;
using ProjectCap.Core;
using ProjectCap.Actors.Enemy;
using ProjectCap.Utils;

namespace ProjectCap.Actors
{
    /// <summary>
    /// 적의 현재 행동 상태를 정의합니다.
    /// </summary>
    public enum EnemyState
    {
        None,
        Chasing,    // 플레이어 추적 중
        Attacking,  // 공격 중
        Knockback,  // 피격되어 밀려나는 중
        Dead        // 사망 처리 중
    }

    public class EnemyBase : MonoBehaviour, IUpdatable
    {
        [Header("데이터 설정")]
        [SerializeField] protected EnemyData enemyData;
        
        [Header("현재 상태 (디버그용)")]
        [SerializeField] private EnemyState currentState = EnemyState.None;

        protected EnemyMovement movement;
        protected EnemyHealth health;
        protected Animator animator; // 애니메이터 추가
        private float _lastAttackTime;

        protected virtual void Awake()
        {
            movement = GetComponent<EnemyMovement>();
            health = GetComponent<EnemyHealth>();
            animator = GetComponentInChildren<Animator>(); 

            // 중요: 모델(자식)의 위치가 부모와 어긋나지 않도록 강제 초기화
            if (animator != null)
            {
                animator.transform.localPosition = Vector3.zero;
                animator.transform.localRotation = Quaternion.identity;
                animator.applyRootMotion = false; // 루트 모션이 모든 문제의 원인일 확률이 큽니다.
            }
        }

        public void SetData(EnemyData data)
        {
            enemyData = data;
        }

        protected virtual void OnEnable()
        {
            Initialize();
            ChangeState(EnemyState.Chasing);
            
            if (UpdateManager.Instance != null)
            {
                UpdateManager.Instance.Register(this);
            }
        }

        protected virtual void OnDisable()
        {
            if (UpdateManager.Instance != null)
            {
                UpdateManager.Instance.Unregister(this);
            }
            currentState = EnemyState.None;
        }

        public virtual void Initialize(float healthMultiplier = 1.0f, float speedMultiplier = 1.0f)
        {
            if (enemyData == null) return;
            
            if (health != null) health.Initialize(enemyData.maxHealth * healthMultiplier);
            if (movement != null) movement.Initialize(enemyData.moveSpeed * speedMultiplier);
            _lastAttackTime = 0f;

            // 모델이 꺼져있다면 강제로 켬 (유령 현상 방지)
            if (animator != null && !animator.gameObject.activeSelf)
            {
                animator.gameObject.SetActive(true);
            }
        }

        /// <summary>
        /// 적의 상태를 안전하게 변경하고 상태 진입 로직을 수행합니다.
        /// </summary>
        public void ChangeState(EnemyState newState)
        {
            if (currentState == newState) return;

            currentState = newState;

            // 새로운 상태 진입 시 애니메이션 처리
            if (animator != null)
            {
                switch (currentState)
                {
                    case EnemyState.Attacking:
                        animator.SetTrigger("Attack");
                        break;
                    case EnemyState.Dead:
                        animator.SetTrigger("Die");
                        break;
                }
            }

            if (currentState == EnemyState.Dead)
            {
                OnDeath();
            }
        }

        public virtual void OnUpdate(float deltaTime)
        {
            if (TestPlayerMovement.Instance == null || enemyData == null || currentState == EnemyState.Dead) return;

            // 1. 상태별 업데이트 로직
            switch (currentState)
            {
                case EnemyState.Chasing:
                    UpdateChasing(deltaTime);
                    break;
                case EnemyState.Attacking:
                    UpdateAttacking(deltaTime);
                    break;
                case EnemyState.Knockback:
                    UpdateKnockback(deltaTime);
                    break;
            }

            // 2. 애니메이터 속도 파라미터 업데이트
            if (animator != null)
            {
                // 이동 중일 때만 속도 값을 전달 (애니메이터의 Speed 파라미터 이름이 "Speed"여야 함)
                float currentSpeed = (currentState == EnemyState.Chasing) ? enemyData.moveSpeed : 0f;
                animator.SetFloat("Speed", currentSpeed);
            }
        }

        protected virtual void UpdateChasing(float deltaTime)
        {
            if (movement == null) return;

            // 1. 이동 수행
            movement.OnUpdate(deltaTime);

            // 2. 공격 범위 체크 (공격 상태로 전환 조건)
            float distanceToPlayer = Vector3.Distance(transform.position, TestPlayerMovement.Instance.transform.position);
            if (distanceToPlayer <= enemyData.attackRange)
            {
                ChangeState(EnemyState.Attacking);
            }
        }

        protected virtual void UpdateAttacking(float deltaTime)
        {
            // 공격 범위 밖으로 나가면 다시 추적 상태로
            float distanceToPlayer = Vector3.Distance(transform.position, TestPlayerMovement.Instance.transform.position);
            if (distanceToPlayer > enemyData.attackRange)
            {
                ChangeState(EnemyState.Chasing);
                return;
            }

            // 공격 쿨타임 확인 및 실행
            if (Time.time >= _lastAttackTime + enemyData.attackCooldown)
            {
                Attack();
                _lastAttackTime = Time.time;
            }
        }

        protected virtual void UpdateKnockback(float deltaTime)
        {
            if (movement == null) return;

            // 넉백 이동 수행
            movement.OnUpdate(deltaTime);

            // 넉백이 거의 멈추면 다시 추적 상태로 전환
            if (!movement.IsKnockbackActive())
            {
                ChangeState(EnemyState.Chasing);
            }
        }

        protected virtual void Attack()
        {
            if (TestPlayerMovement.Instance != null)
            {
                TestPlayerMovement.Instance.TakeDamage(enemyData.attackDamage);
            }
        }

        /// <summary>
        /// 피격 시 외부(EnemyHealth 등)에서 호출하여 넉백 상태로 전환합니다.
        /// </summary>
        public void ApplyKnockback(Vector3 direction, float force)
        {
            if (currentState == EnemyState.Dead) return;
            
            if (movement != null)
            {
                movement.ApplyKnockback(direction, force);
                ChangeState(EnemyState.Knockback);
            }
        }
        
        [Header("전리품 설정")]
        [SerializeField] protected GameObject expGemPrefab;

        /// <summary>
        /// 웨이브 종료 시 보상 없이 즉시 풀로 되돌립니다.
        /// </summary>
        public void Clear()
        {
            if (UpdateManager.Instance != null)
            {
                UpdateManager.Instance.Unregister(this);
            }
            PoolManager.Instance.Release(enemyData.prefab, gameObject);
        }

        public virtual void OnDeath()
        {
            if (expGemPrefab != null)
            {
                GameObject gemGo = PoolManager.Instance.Get(expGemPrefab);
                gemGo.transform.position = transform.position;
                
                ExpGem gem = gemGo.GetComponent<ExpGem>();
                if (gem != null)
                {
                    gem.Initialize(enemyData.expReward, expGemPrefab);
                }
            }

            PoolManager.Instance.Release(enemyData.prefab, gameObject);
        }
    }
}
