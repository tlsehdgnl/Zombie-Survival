/**
 * @file EnemyBase.cs
 * @purpose 모든 적 유닛의 공통적인 동작(이동, 체력 관리, 사망 로직)을 정의하는 베이스 클래스입니다.
 * @responsibility
 * - IUpdatable을 구현하여 UpdateManager로부터 틱을 전달받음
 * - EnemyData를 기반으로 스탯 초기화
 * - 하위 컴포넌트(EnemyMovement, EnemyHealth)의 실행 제어
 */

using UnityEngine;
using ProjectCap.Core;
using ProjectCap.Actors.Enemy;
using ProjectCap.Utils;

namespace ProjectCap.Actors
{
    public class EnemyBase : MonoBehaviour, IUpdatable
    {
        [Header("데이터 설정")]
        [SerializeField] protected EnemyData enemyData;
        
        protected EnemyMovement movement;
        protected EnemyHealth health;
        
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
            // UpdateManager에 자신을 등록 (No Mono-Update 원칙)
            if (UpdateManager.Instance != null)
            {
                UpdateManager.Instance.Register(this);
            }
        }

        protected virtual void OnDisable()
        {
            // UpdateManager에서 자신을 해제
            if (UpdateManager.Instance != null)
            {
                UpdateManager.Instance.Unregister(this);
            }
        }

        public virtual void Initialize(float healthMultiplier = 1.0f, float speedMultiplier = 1.0f)
        {
            if (enemyData == null) return;
            
            // 데이터 기반 초기화 (배율 적용)
            if (health != null) health.Initialize(enemyData.maxHealth * healthMultiplier);
            if (movement != null) movement.Initialize(enemyData.moveSpeed * speedMultiplier);
        }

        private float _lastAttackTime;

        public virtual void OnUpdate(float deltaTime)
        {
            if (TestPlayerMovement.Instance == null || enemyData == null) return;

            // 1. 이동 로직 수행
            if (movement != null)
            {
                movement.OnUpdate(deltaTime);
            }
            
            // 2. 공격 로직 (플레이어와의 거리 체크)
            float distanceToPlayer = Vector3.Distance(transform.position, TestPlayerMovement.Instance.transform.position);
            
            if (distanceToPlayer <= enemyData.attackRange)
            {
                // 공격 쿨타임 확인
                if (Time.time >= _lastAttackTime + enemyData.attackCooldown)
                {
                    Attack();
                    _lastAttackTime = Time.time;
                }
            }
        }

        protected virtual void Attack()
        {
            if (TestPlayerMovement.Instance != null)
            {
                TestPlayerMovement.Instance.TakeDamage(enemyData.attackDamage);
                // Debug.Log($"[Enemy] {enemyData.enemyName}이 플레이어를 공격했습니다!");
            }
        }
        
        [Header("전리품 설정")]
        [SerializeField] protected GameObject expGemPrefab;

        public virtual void OnDeath()
        {
            // 1. 경험치 보석 생성
            if (expGemPrefab != null)
            {
                GameObject gemGo = PoolManager.Instance.Get(expGemPrefab);
                gemGo.transform.position = transform.position;
                
                // 보석 초기화
                ExpGem gem = gemGo.GetComponent<ExpGem>();
                if (gem != null)
                {
                    gem.Initialize(enemyData.expReward, expGemPrefab);
                }
            }

            // 2. 사망 시 처리 (풀링 반환)
            PoolManager.Instance.Release(enemyData.prefab, gameObject);
        }
    }
}
