/**
 * @file EnemyHealth.cs
 * @purpose 적 캐릭터의 체력 상태와 데미지 처리를 전담하는 컴포넌트입니다.
 * @responsibility
 * - IDamageable 구현을 통한 피격 처리
 * - 체력 0 도달 시 사망 이벤트 전달
 */

using UnityEngine;
using ProjectCap.Utils;

namespace ProjectCap.Actors.Enemy
{
    public class EnemyHealth : MonoBehaviour, IDamageable
    {
        private float _maxHealth = 100f;
        private float _currentHealth;
        private EnemyBase _owner;

        private void Awake()
        {
            _owner = GetComponent<EnemyBase>();
        }

        public void Initialize(float maxHealth)
        {
            _maxHealth = maxHealth;
            _currentHealth = _maxHealth;
        }

        public void TakeDamage(float amount)
        {
            if (_currentHealth <= 0) return;

            _currentHealth -= amount;

            // 넉백 적용: 플레이어 반대 방향으로 밀려남
            if (_owner != null && TestPlayerMovement.Instance != null)
            {
                Vector3 knockbackDir = (transform.position - TestPlayerMovement.Instance.transform.position).normalized;
                knockbackDir.y = 0;
                _owner.ApplyKnockback(knockbackDir, 5f); // 넉백 힘 기본값 5f
            }

            if (_currentHealth <= 0)
            {
                Die();
            }
        }

        private void Die()
        {
            if (_owner != null)
            {
                _owner.ChangeState(EnemyState.Dead);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }
    }
}
