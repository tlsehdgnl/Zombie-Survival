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
            // Debug.Log($"[Enemy] 대미지 {amount} 입음! 남은 체력: {_currentHealth}");

            if (_currentHealth <= 0)
            {
                Die();
            }
        }

        private void Die()
        {
            // Debug.Log("[Enemy] 적이 죽었습니다!");
            if (_owner != null)
            {
                _owner.OnDeath();
            }
            else
            {
                gameObject.SetActive(false);
            }
        }
    }
}
