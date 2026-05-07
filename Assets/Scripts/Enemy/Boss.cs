/**
 * @file Boss.cs
 * @purpose 거리에 따른 전략적 공격 패턴 (점프 공격, 짧은 공격, 차징 공격)
 */

using UnityEngine;
using System.Collections;
using ProjectCap.Actors;

namespace ProjectCap.Actors.Enemy
{
    public class Boss : EnemyBase
    {
        [Header("Boss Settings")]
        [SerializeField] private float roarDuration = 2.0f;
        [SerializeField] private float jumpAttackRange = 8.0f; // 점프 공격을 시작할 거리
        private bool _isIntroPlaying = true;

        public override void Initialize(float healthMultiplier = 1, float speedMultiplier = 1, float expMultiplier = 1, float damageMultiplier = 1)
        {
            base.Initialize(healthMultiplier, speedMultiplier, expMultiplier, damageMultiplier);
            StartCoroutine(BossIntroSequence());
        }

        private IEnumerator BossIntroSequence()
        {
            _isIntroPlaying = true;
            if (animator != null) animator.SetTrigger("Appear");
            yield return new WaitForSeconds(1.5f);
            if (animator != null) animator.SetTrigger("Roar");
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

            // --- [거리 기반 공격 패턴 선택] ---
            
            // 1. 원거리: 점프 공격
            if (distance > 5.0f)
            {
                animator.SetTrigger("Attack_Jump");
                Debug.Log("[Boss] 원거리 점프 공격!");
            }
            // 2. 근거리
            else
            {
                // 30% 확률로 강력한 차징 공격, 70% 확률로 빠른 공격
                if (Random.value < 0.3f)
                {
                    animator.SetTrigger("Attack_Charge");
                    Debug.Log("[Boss] 근거리 강력 차징 공격!");
                }
                else
                {
                    animator.SetTrigger("Attack_Quick");
                    Debug.Log("[Boss] 근거리 빠른 휘두르기!");
                }
            }

            // 데미지는 애니메이션 이벤트에서 주거나 여기서 즉시 처리
            TestPlayerMovement.Instance.TakeDamage(enemyData.attackDamage * currentDamageMultiplier);
        }

        public override void OnDeath()
        {
            if (animator != null) animator.SetTrigger("Die");
            base.OnDeath();
        }
    }
}