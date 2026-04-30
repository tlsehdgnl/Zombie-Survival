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
    public enum EnemyState
    {
        None,
        Chasing,
        Attacking,
        Knockback,
        Dead
    }

    public class EnemyBase : MonoBehaviour, IUpdatable
    {
        [Header("데이터 설정")]
        [SerializeField] protected EnemyData enemyData;
        public EnemyData EnemyData => enemyData;
        
        [Header("현재 상태")]
        [SerializeField] private EnemyState currentState = EnemyState.None;

        protected EnemyMovement movement;
        protected EnemyHealth health;
        protected Animator animator;
        private float _lastAttackTime;
        protected float _currentDamage;
        protected int _currentExp;

        protected virtual void Awake()
        {
            movement = GetComponent<EnemyMovement>();
            health = GetComponent<EnemyHealth>();
            animator = GetComponentInChildren<Animator>(); 

            if (animator != null)
            {
                animator.transform.localPosition = Vector3.zero;
                animator.transform.localRotation = Quaternion.identity;
                animator.applyRootMotion = false;
            }
        }

        public void SetData(EnemyData data)
        {
            enemyData = data;
        }

        protected virtual void OnEnable()
        {
            Initialize();
            if (UpdateManager.Instance != null) UpdateManager.Instance.Register(this);
        }

        protected virtual void OnDisable()
        {
            if (UpdateManager.Instance != null) UpdateManager.Instance.Unregister(this);
            currentState = EnemyState.None;
        }

        public virtual void Initialize(float healthMultiplier = 1.0f, float speedMultiplier = 1.0f, float damageMultiplier = 1.0f, float expMultiplier = 1.0f)
        {
            if (enemyData == null) return;
            
            if (health != null) health.Initialize(enemyData.maxHealth * healthMultiplier);
            if (movement != null) movement.Initialize(enemyData.moveSpeed * speedMultiplier, enemyData.attackRange);
            
            _currentDamage = enemyData.attackDamage * damageMultiplier;
            _currentExp = Mathf.RoundToInt(enemyData.expReward * expMultiplier);
            _lastAttackTime = 0f;

            ChangeState(EnemyState.Chasing);

            if (animator != null && !animator.gameObject.activeSelf)
            {
                animator.gameObject.SetActive(true);
            }
        }

        public void ChangeState(EnemyState newState)
        {
            if (currentState == newState) return;
            currentState = newState;

            if (animator != null)
            {
                switch (currentState)
                {
                    case EnemyState.Chasing:
                        animator.SetBool("IsInAttackRange", false);
                        break;
                    case EnemyState.Attacking:
                        animator.SetBool("IsInAttackRange", true);
                        // 첫 공격 시점을 현재 시간으로 기록하여 UpdateAttacking에서의 중복 실행 방지
                        _lastAttackTime = Time.time;
                        Attack();
                        break;
                    case EnemyState.Dead:
                        animator.SetTrigger("Die");
                        break;
                }
            }

            if (currentState == EnemyState.Dead) OnDeath();
        }

        public virtual void OnUpdate(float deltaTime)
        {
            if (TestPlayerMovement.Instance == null || enemyData == null || currentState == EnemyState.Dead) return;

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

            // 애니메이션 속도 파라미터는 항상 물리적 속도와 동기화
            if (animator != null)
            {
                float physicalSpeed = (movement != null) ? movement.CurrentSpeed : 0f;
                animator.SetFloat("Speed", physicalSpeed);
            }
        }

        protected virtual void UpdateChasing(float deltaTime)
        {
            if (movement == null) return;

            // 핵심: 추적 상태여도 "공격 애니메이션"이 완전히 끝나지 않았다면 이동을 시작하지 않음 (동시 출발 보장)
            if (animator != null)
            {
                var stateInfo = animator.GetCurrentAnimatorStateInfo(0);
                if (stateInfo.IsTag("Attack") || stateInfo.IsName("Attack") || stateInfo.IsName("AttackState"))
                {
                    // 애니메이션이 끝나고 다음 상태로 넘어가는 중(Transition)이 아닐 때까지 대기
                    movement.ApplyGravityOnly(deltaTime);
                    return;
                }
            }

            // 걷기 애니메이션이 확실히 시작된 시점에만 실제 이동 수행
            movement.OnUpdate(deltaTime);

            float distanceToPlayer = Vector3.Distance(transform.position, TestPlayerMovement.Instance.transform.position);
            if (distanceToPlayer <= enemyData.attackRange)
            {
                ChangeState(EnemyState.Attacking);
            }
        }

        protected virtual void UpdateAttacking(float deltaTime)
        {
            if (movement != null) movement.ApplyGravityOnly(deltaTime);

            if (animator != null)
            {
                var stateInfo = animator.GetCurrentAnimatorStateInfo(0);
                // 수정: 1.0f(100%) 대신 0.8f(80%)만 재생되어도 탈출 가능하게 변경
                if (stateInfo.IsTag("Attack") || stateInfo.IsName("Attack") || stateInfo.IsName("AttackState"))
                {
                    if (stateInfo.normalizedTime < 0.8f) return;
                }
            }

            float distanceToPlayer = Vector3.Distance(transform.position, TestPlayerMovement.Instance.transform.position);
            
            // 공격이 어느 정도 끝났고, 범위를 벗어났을 때 즉시 추적으로 전환
            if (distanceToPlayer > enemyData.attackRange)
            {
                ChangeState(EnemyState.Chasing);
                return;
            }

            if (Time.time >= _lastAttackTime + enemyData.attackCooldown)
            {
                Attack();
                _lastAttackTime = Time.time;
            }
        }

        protected virtual void UpdateKnockback(float deltaTime)
        {
            if (movement == null) return;
            movement.OnUpdate(deltaTime);
            if (!movement.IsKnockbackActive()) ChangeState(EnemyState.Chasing);
        }

        protected virtual void Attack()
        {
            if (TestPlayerMovement.Instance != null)
            {
                TestPlayerMovement.Instance.TakeDamage(_currentDamage);
                if (animator != null) animator.SetTrigger("Attack");
            }
        }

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

        [Header("사망 연출 설정")]
        [SerializeField] private string dissolvePropertyName = "_Dissolve"; // 쉐이더에 따라 _DissolveAmount 등으로 바뀔 수 있음
        [SerializeField] private float dissolveDuration = 1.0f;

        public virtual void OnDeath()
        {
            // 죽는 순간 충돌 판정 제거 (플레이어 이동 방해 금지)
            var colliders = GetComponentsInChildren<Collider>();
            foreach (var col in colliders) col.enabled = false;

            // 이동 멈춤 (NavMeshAgent 정지 및 속도 초기화)
            if (movement != null) movement.ApplyGravityOnly(0f);

            // 사망 연출(Dissolve) 시작
            StartCoroutine(StartDissolve());
        }

        private System.Collections.IEnumerator StartDissolve()
        {
            Renderer[] renderers = GetComponentsInChildren<Renderer>();
            float elapsed = 0f;

            // 1초 동안 서서히 사라짐
            while (elapsed < dissolveDuration)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / dissolveDuration);

                foreach (var renderer in renderers)
                {
                    if (renderer == null) continue;

                    // 중요: 모든 머티리얼(배열)을 가져와서 각각 적용해야 함
                    Material[] mats = renderer.materials;
                    foreach (var mat in mats)
                    {
                        if (mat != null && mat.HasProperty(dissolvePropertyName))
                        {
                            mat.SetFloat(dissolvePropertyName, progress);
                        }
                    }
                }
                yield return null;
            }

            // 연출이 끝난 후 전리품 생성 및 풀링 회수
            if (expGemPrefab != null)
            {
                GameObject gemGo = PoolManager.Instance.Get(expGemPrefab);
                gemGo.transform.position = transform.position;
                ExpGem gem = gemGo.GetComponent<ExpGem>();
                if (gem != null) gem.Initialize(_currentExp, expGemPrefab);
            }

            // 최종 회수
            PoolManager.Instance.Release(enemyData.prefab, gameObject);
        }

        public void Clear()
        {
            if (UpdateManager.Instance != null) UpdateManager.Instance.Unregister(this);
            PoolManager.Instance.Release(enemyData.prefab, gameObject);
        }
    }
}
