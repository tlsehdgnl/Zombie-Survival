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
        private float _lastAttackTime;

        protected virtual void Awake()
        {
            movement = GetComponent<EnemyMovement>();
            health = GetComponent<EnemyHealth>();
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
        }

        /// <summary>
        /// 적의 상태를 안전하게 변경하고 상태 진입 로직을 수행합니다.
        /// </summary>
        public void ChangeState(EnemyState newState)
        {
            if (currentState == newState) return;

            // 이전 상태 종료 시 처리 (필요 시 추가)
            
            currentState = newState;

            // 새로운 상태 진입 시 초기화 로직
            switch (currentState)
            {
                case EnemyState.Attacking:
                    // 공격 시작 시 이동 멈춤 등의 처리가 필요할 경우 여기서 수행
                    break;
                case EnemyState.Dead:
                    OnDeath();
                    break;
            }
        }

        public virtual void OnUpdate(float deltaTime)
        {
            if (TestPlayerMovement.Instance == null || enemyData == null || currentState == EnemyState.Dead) return;

            // 상태별 업데이트 로직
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
