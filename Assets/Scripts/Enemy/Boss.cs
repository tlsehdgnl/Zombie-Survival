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
            StartCoroutine(BossSkyDropSequence());
        }

        private IEnumerator BossSkyDropSequence()
        {
            _isIntroPlaying = true;

            // 1. 정확한 지면 높이 계산 (Raycast)
            float groundY = transform.position.y;
            if (Physics.Raycast(transform.position + Vector3.up * 10f, Vector3.down, out RaycastHit hit, 20f))
            {
                groundY = hit.point.y;
            }

            // 2. 시작 및 목표 위치 설정 (groundOffset 적용)
            Vector3 targetPos = new Vector3(transform.position.x, groundY + groundOffset, transform.position.z);

            Vector3 startPos = targetPos + Vector3.up * dropHeight;
            transform.position = startPos;

            // 3. 애니메이션 실행
            if (animator != null) animator.SetTrigger("Appear"); 

            // 4. 낙하 연출
            float elapsed = 0f;
            while (elapsed < dropDuration)
            {
                elapsed += Time.deltaTime;
                transform.position = Vector3.Lerp(startPos, targetPos, elapsed / dropDuration);
                yield return null;
            }

            // 5. 착지 완료 후 위치 고정
            transform.position = targetPos;

            // 추가: 포효하기 전에 플레이어를 즉시 바라보게 함
            if (TestPlayerMovement.Instance != null)
            {
                Vector3 lookDir = TestPlayerMovement.Instance.transform.position - transform.position;
                lookDir.y = 0; // 수평 회전만 적용
                if (lookDir != Vector3.zero)
                {
                    transform.rotation = Quaternion.LookRotation(lookDir);
                }
            }

            if (animator != null) animator.SetTrigger("Roar");
            Debug.Log($"[Boss] 쾅! 보스 착지 완료. 플레이어를 향해 포효 시작.");

            // 포효 애니메이션이 끝날 때까지 대기 (이 시간 동안 OnUpdate의 이동 로직은 무시됨)
            yield return new WaitForSeconds(roarDuration);

            _isIntroPlaying = false;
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

            if (distance > 5.0f)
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