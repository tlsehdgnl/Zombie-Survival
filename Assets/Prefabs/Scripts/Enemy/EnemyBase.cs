/**
 * @file EnemyBase.cs
 * @purpose 모든 적 유닛의 공통적인 동작(이동, 공격, 넉백, 사망)을 상태 머신(FSM)으로 관리하는 베이스 클래스입니다.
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

        // 외부에서 읽기 가능하도록 추가
        public EnemyData EnemyData => enemyData;
        
        [Header("현재 상태")]
        [SerializeField] protected EnemyState currentState = EnemyState.None;

        protected EnemyMovement movement;
        protected EnemyHealth health;
        [SerializeField] protected Animator animator;

        protected float _lastAttackTime;
        private float _currentExpMultiplier = 1.0f; 
        protected float currentDamageMultiplier = 1.0f; 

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

                // [자동화] 애니메이터가 있는 오브젝트에 수신용 스크립트가 없다면 자동으로 붙여줌
                if (animator.gameObject.GetComponent<EnemyAnimationEventReceiver>() == null)
                {
                    animator.gameObject.AddComponent<EnemyAnimationEventReceiver>();
                }
            }
        }

        public void SetData(EnemyData data)
        {
            enemyData = data;
        }

        protected virtual void OnEnable()
        {
            Initialize();

            // [추가] 투명도(Dissolve) 강제 초기화
            ResetDissolve();

            if (UpdateManager.Instance != null)
                UpdateManager.Instance.Register(this);
        }

        private void ResetDissolve()
        {
            Renderer[] renderers = GetComponentsInChildren<Renderer>();
            foreach (var r in renderers)
            {
                if (r != null && r.materials != null)
                {
                    // 모든 재질(Materials)을 순회하며 초기화 (다중 재질 대응)
                    foreach (var mat in r.materials)
                    {
                        if (mat == null) continue;

                        // 프로젝트에 쓰이는 다양한 디졸브 변수명들을 모두 0(불투명)으로 초기화
                        if (mat.HasProperty("_Amount")) mat.SetFloat("_Amount", 0f);
                        if (mat.HasProperty("_DissolveAmount")) mat.SetFloat("_DissolveAmount", 0f);
                        if (mat.HasProperty("_Cutoff")) mat.SetFloat("_Cutoff", 0f);
                    }
                }
            }
        }

        protected virtual void OnDisable()
        {
            if (UpdateManager.Instance != null)
                UpdateManager.Instance.Unregister(this);

            currentState = EnemyState.None;
        }

        public virtual void Initialize(
            float healthMultiplier = 1.0f,
            float speedMultiplier = 1.0f,
            float expMultiplier = 1.0f,
            float damageMultiplier = 1.0f)
        {
            if (enemyData == null) return;
            
            // [추가] 풀에서 재사용될 때 꺼져있던 콜라이더들을 다시 켬 (피격 판정 복구)
            var colliders = GetComponentsInChildren<Collider>();
            foreach (var col in colliders)
                col.enabled = true;

            _currentExpMultiplier = expMultiplier;
            currentDamageMultiplier = damageMultiplier;

            if (health != null)
                health.Initialize(enemyData.maxHealth * healthMultiplier);

            if (movement != null)
                movement.Initialize(
                    enemyData.moveSpeed * speedMultiplier,
                    enemyData.attackRange);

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
                        _lastAttackTime = Time.time;
                        Attack();
                        break;

                    case EnemyState.Dead:
                        animator.SetTrigger("Die");
                        break;
                }
            }

            if (currentState == EnemyState.Dead)
                OnDeath();
        }

        public virtual void OnUpdate(float deltaTime)
        {
#if UNITY_EDITOR
            if (Input.GetKeyDown(KeyCode.K))
            {
                ChangeState(EnemyState.Dead);
                return;
            }
#endif

            if (PlayerController.Instance == null ||
                enemyData == null ||
                currentState == EnemyState.Dead)
                return;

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

            if (animator != null)
            {
                float physicalSpeed = 0f;

                // --- 수정: 끼었을 때 걷기 모션이 멈추는(Idle) 현상 방지 ---
                if (currentState == EnemyState.Chasing)
                {
                    // Chasing 상태라면 실제 물리 속도(CurrentSpeed)가 0에 가깝더라도
                    // 걷는 모션이 유지되도록 최소값(예: moveSpeed)을 강제로 줌
                    physicalSpeed = (enemyData != null) ? enemyData.moveSpeed : 1f;
                }
                else if (currentState == EnemyState.Attacking)
                {
                    // 공격 상태 및 쿨타임(공격 텀) 중에는 확실하게 멈춰있도록 0 처리
                    physicalSpeed = 0f;
                }
                else
                {
                    physicalSpeed = (movement != null) ? movement.CurrentSpeed : 0f;
                }

                animator.SetFloat("Speed", physicalSpeed);
            }
        }

        protected virtual void UpdateChasing(float deltaTime)
        {
            if (movement == null) return;

            if (animator != null)
            {
                var stateInfo = animator.GetCurrentAnimatorStateInfo(0);

                // 1. 공격 중일 때 이동 차단
                if (stateInfo.IsTag("Attack") || 
                    stateInfo.IsName("Attack") || 
                    stateInfo.IsName("AttackState") ||
                    animator.IsInTransition(0))
                {
                    movement.ApplyGravityOnly(deltaTime);
                    return;
                }

                // 2. [추가] Idle 상태이거나 Walk로 넘어가는 전환 중일 때 이동 차단
                // "Idle"이라는 이름이 포함된 모든 상태에서 이동을 막습니다.
                if (stateInfo.IsName("Idle") || 
                    stateInfo.IsName("Idle_Normal") || 
                    stateInfo.IsName("Idle_Combat") || 
                    stateInfo.IsName("Intro_Idle"))
                {
                    movement.ApplyGravityOnly(deltaTime);
                    return;
                }
            }

            // 위 조건들을 모두 통과해야(즉, 실제로 걷는 애니메이션 상태여야) 이동을 시작함
            movement.OnUpdate(deltaTime);

            float distanceToPlayer =
                Vector3.Distance(
                    transform.position,
                    PlayerController.Instance.transform.position);

            if (distanceToPlayer <= enemyData.attackRange)
            {
                ChangeState(EnemyState.Attacking);
            }
        }

        protected virtual void UpdateAttacking(float deltaTime)
        {
            if (movement != null)
                movement.ApplyGravityOnly(deltaTime);

            bool isActuallyAttacking = false;
            if (animator != null)
            {
                var stateInfo = animator.GetCurrentAnimatorStateInfo(0);

                if (stateInfo.IsTag("Attack") ||
                    stateInfo.IsName("Attack") ||
                    stateInfo.IsName("AttackState"))
                {
                    isActuallyAttacking = true;
                    // 공격 애니메이션이 거의 끝났다면 추적 가능하게 함
                    if (stateInfo.normalizedTime >= 0.8f)
                        isActuallyAttacking = false;
                }
            }

            // 공격 애니메이션은 끝났지만 쿨타임이 아직 남아있는 경우 (대기/Idle 상태)
            if (!isActuallyAttacking && Time.time < _lastAttackTime + enemyData.attackCooldown)
            {
                // 제자리에 멈춰서 대기하도록 물리적 이동을 막고 함수 종료
                if (movement != null) movement.ApplyGravityOnly(deltaTime);
                return;
            }

            float distanceToPlayer =
                Vector3.Distance(
                    transform.position,
                    PlayerController.Instance.transform.position);

            // 공격 중이 아니면서 사거리를 벗어났다면 즉시 추적 (쿨타임도 끝난 상태)
            if (!isActuallyAttacking && distanceToPlayer > enemyData.attackRange * 1.1f)
            {
                ChangeState(EnemyState.Chasing);
                return;
            }

            // 공격 중이 아니고 사거리 안에 있으며 쿨타임도 끝났을 때 다시 공격
            if (!isActuallyAttacking && Time.time >= _lastAttackTime + enemyData.attackCooldown)
            {
                Attack();
                _lastAttackTime = Time.time;
            }
        }

        protected virtual void UpdateKnockback(float deltaTime)
        {
            if (movement == null) return;

            movement.OnUpdate(deltaTime);

            if (!movement.IsKnockbackActive())
            {
                ChangeState(EnemyState.Chasing);
            }
        }

        protected virtual void Attack()
        {
            if (PlayerController.Instance != null)
            {
                // [수정] 이제 여기서 데미지를 바로 입히지 않고, 애니메이션만 실행합니다.
                // 실제 데미지는 애니메이션 이벤트(OnMeleeAttack)를 통해 ApplyMeleeDamage에서 처리됩니다.
                if (animator != null)
                    animator.SetTrigger("Attack");
            }
        }

        // [추가] 애니메이션 이벤트를 통해 호출될 실제 데미지 처리 함수
        public virtual void ApplyMeleeDamage()
        {
            if (PlayerController.Instance == null || currentState == EnemyState.Dead) return;

            // 공격 순간 플레이어와의 거리를 다시 한 번 체크 (피하기 가능하게 함)
            float dist = Vector3.Distance(transform.position, PlayerController.Instance.transform.position);
            
            // 판정을 위해 사거리보다 살짝 넉넉하게 체크
            if (dist <= enemyData.attackRange * 1.5f) 
            {
                PlayerController.Instance.TakeDamage(enemyData.attackDamage * currentDamageMultiplier);
            }
        }

        // [추가] 유니티 애니메이션 이벤트가 직접 이 이름을 찾을 수도 있으므로 연결 고리 생성
        public void OnMeleeAttack()
        {
            ApplyMeleeDamage();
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

        [SerializeField]
        protected Vector3 expGemOffset =
            new Vector3(0, 1.0f, 0);

        [Header("사망 연출 설정")]
        [SerializeField] private string dissolvePropertyName = "_DissolveAmount";

        [SerializeField] private float dissolveDuration = 1.0f;

        public virtual void OnDeath()
        {
            var colliders = GetComponentsInChildren<Collider>();

            foreach (var col in colliders)
                col.enabled = false;

            if (movement != null)
                movement.ApplyGravityOnly(0.1f); // 아주 짧은 시간 동안 중력을 적용해 바닥에 안착 유도

            StartCoroutine(StartDissolve());
        }

        private System.Collections.IEnumerator StartDissolve()
        {
            Renderer[] renderers = GetComponentsInChildren<Renderer>();
            System.Collections.Generic.List<Material> targetMaterials = new System.Collections.Generic.List<Material>();

            foreach (var renderer in renderers)
            {
                if (renderer != null)
                    targetMaterials.AddRange(renderer.materials);
            }

            float elapsed = 0f;

            // 디졸브 연출 진행
            if (dissolveDuration > 0)
            {
                while (elapsed < dissolveDuration)
                {
                    elapsed += Time.deltaTime;
                    float progress = Mathf.Clamp01(elapsed / dissolveDuration);

                    foreach (var mat in targetMaterials)
                    {
                        if (mat != null && mat.HasProperty(dissolvePropertyName))
                        {
                            mat.SetFloat(dissolvePropertyName, progress);
                        }
                    }
                    yield return null;
                }
            }

            // 경험치 보석 스폰
            if (expGemPrefab != null && enemyData != null)
            {
                Vector3 spawnPos = transform.position + expGemOffset;
                GameObject gemGo = PoolManager.Instance.Get(expGemPrefab, spawnPos, Quaternion.identity);

                ExpGem gem = gemGo.GetComponent<ExpGem>();
                if (gem != null)
                {
                    int finalExp = Mathf.RoundToInt(enemyData.expReward * _currentExpMultiplier);
                    gem.Initialize(finalExp, expGemPrefab);
                }
            }

            // 최종 오브젝트 회수
            if (enemyData != null && enemyData.prefab != null)
            {
                PoolManager.Instance.Release(enemyData.prefab, gameObject);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }

        public void Clear()
        {
            if (UpdateManager.Instance != null)
                UpdateManager.Instance.Unregister(this);

            if (enemyData != null && enemyData.prefab != null)
            {
                PoolManager.Instance.Release(enemyData.prefab, gameObject);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }
    }
}