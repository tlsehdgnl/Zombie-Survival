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
        private bool _isIntroPlaying = true;

        public override void Initialize(float healthMultiplier = 1, float speedMultiplier = 1, float expMultiplier = 1, float damageMultiplier = 1)
        {
            base.Initialize(healthMultiplier, speedMultiplier, expMultiplier, damageMultiplier);
            StartCoroutine(BossSkyDropSequence());
        }

        private IEnumerator BossSkyDropSequence()
        {
            _isIntroPlaying = true;

            // 1. 하늘 위로 위치 이동
            Vector3 startPos = transform.position;
            startPos.y += dropHeight;
            transform.position = startPos;

            // 2. 떨어지는 애니메이션 실행 (Jumping FBX)
            if (animator != null) animator.SetTrigger("Appear"); 

            // 3. 바닥에 닿을 때까지 대기 (단순히 y좌표가 원래 위치로 돌아올 때까지)
            float elapsed = 0f;
            float dropDuration = 1.0f; // 1초 동안 추락
            Vector3 targetPos = new Vector3(startPos.x, startPos.y - dropHeight, startPos.z);

            while (elapsed < dropDuration)
            {
                elapsed += Time.deltaTime;
                transform.position = Vector3.Lerp(startPos, targetPos, elapsed / dropDuration);
                yield return null;
            }

            // 4. 착지 및 포효 실행
            transform.position = targetPos;
            if (animator != null) animator.SetTrigger("Roar");
            Debug.Log("[Boss] 쾅! 보스 착지 및 포효!");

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