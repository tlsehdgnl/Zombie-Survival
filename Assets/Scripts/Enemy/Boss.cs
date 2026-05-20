/**
 * @file Boss.cs
 * @purpose 하늘에서 떨어지며 등장하는 연출 및 전략적 공격 패턴
 */

using UnityEngine;
using System.Collections;
using ProjectCap.Actors;

namespace ProjectCap.Actors.Enemy
{
    public class Boss : EnemyBase
    {
        [Header("Intro Settings")]
        [SerializeField] private float dropHeight = 20.0f; // 얼마나 높은 곳에서 떨어질지
        [SerializeField] private float roarDuration = 2.5f;
        [SerializeField] private float dropDuration = 1.0f; // 추락 시간 (원래 속도로 원복)
        [SerializeField] private float groundOffset = 3.0f; // EnemyMovement의 _yOffset(3.0)과 일치시킴
        private bool _isIntroPlaying = true;

        public override void Initialize(float healthMultiplier = 1, float speedMultiplier = 1, float expMultiplier = 1, float damageMultiplier = 1)
        {
            base.Initialize(healthMultiplier, speedMultiplier, expMultiplier, damageMultiplier);
            
            // 낙하 연출은 생략하고, 포효 시퀀스 코루틴 시작
            StartCoroutine(BossSkyDropSequence());
        }

        private IEnumerator BossSkyDropSequence()
        {
            _isIntroPlaying = true;

            // 1. 소환된 위치에서 지면 높이 최종 보정
            Vector3 spawnedPos = transform.position;
            float groundY = spawnedPos.y;
            if (Physics.Raycast(spawnedPos + Vector3.up * 10f, Vector3.down, out RaycastHit hit, 20f))
            {
                groundY = hit.point.y;
            }
            transform.position = new Vector3(spawnedPos.x, groundY + groundOffset, spawnedPos.z);

            // 2. 즉시 플레이어를 바라보게 함
            if (TestPlayerMovement.Instance != null)
            {
                Vector3 lookDir = TestPlayerMovement.Instance.transform.position - transform.position;
                lookDir.y = 0; 
                if (lookDir != Vector3.zero)
                {
                    transform.rotation = Quaternion.LookRotation(lookDir);
                }
            }

            // 3. 포효 애니메이션 실행
            if (animator != null)
            {
                animator.SetTrigger("Roar");
                Debug.Log($"[Boss] 등장! 포효를 시작합니다.");
            }

            // 4. 포효 시간 동안 대기
            yield return new WaitForSeconds(roarDuration);

            _isIntroPlaying = false;

            // 5. 모든 연출 종료 후 NavMeshAgent 활성화 및 추격 시작
            UnityEngine.AI.NavMeshAgent agent = GetComponent<UnityEngine.AI.NavMeshAgent>();
            if (agent != null)
            {
                agent.enabled = true;
                agent.Warp(transform.position); 
            }
        }

        public override void OnUpdate(float deltaTime)
        {
            if (_isIntroPlaying) return;
            base.OnUpdate(deltaTime);
        }

        protected override void Attack()
        {
            if (TestPlayerMovement.Instance == null || animator == null) return;

            float distance = Vector3.Distance(transform.position, TestPlayerMovement.Instance.transform.position);

            // 모델 크기(6배)를 고려하여 공격 패턴 거리 조정
            // 근접 공격 범위를 10f 정도로 넓게 잡음
            if (distance > 10.0f)
            {
                animator.SetTrigger("Attack_Jump");
            }
            else
            {
                if (Random.value < 0.3f) animator.SetTrigger("Attack_Charge");
                else animator.SetTrigger("Attack_Quick");
            }

            TestPlayerMovement.Instance.TakeDamage(enemyData.attackDamage * currentDamageMultiplier);
        }

        public override void OnDeath()
        {
            if (animator != null) animator.SetTrigger("Die");
            base.OnDeath();
        }
    }
}