/**
 * @file EnemyHealth.cs
 * @purpose 적 캐릭터의 체력 상태와 데미지 처리를 전담하는 컴포넌트입니다.
 * @responsibility
 * - IDamageable 구현을 통한 피격 처리
 * - 체력 0 도달 시 사망 이벤트 전달
 */

using UnityEngine;
using ProjectCap.Utils;
using ProjectCap.UI;

namespace ProjectCap.Actors.Enemy
{
    public class EnemyHealth : MonoBehaviour, IDamageable
    {
        [Header("Health Settings")]
        [SerializeField] private float _maxHealth = 100f;
        private float _currentHealth;
        private EnemyBase _owner;

        [Header("Sound Effects")]
        [SerializeField] private AudioClip _hitSound;

        public float MaxHealth => _maxHealth;
        public float CurrentHealth => _currentHealth;
        public float HealthRatio => _maxHealth > 0 ? _currentHealth / _maxHealth : 0;

        public event System.Action<float, float> OnHealthChanged;

        private void Awake()
        {
            _owner = GetComponent<EnemyBase>();
        }

        public void Initialize(float maxHealth)
        {
            _maxHealth = maxHealth;
            _currentHealth = _maxHealth;
        }

        public void TakeDamage(float amount, bool isCritical = false, float shieldDamage = 1.0f)
        {
            if (_currentHealth <= 0) return;

            _currentHealth -= amount;

            // 데미지 텍스트 생성 요청
            if (UIManager.Instance != null)
            {
                // 적의 종류에 따라 텍스트 높이 조절
                float textHeight = 2.0f; // 기본값 (탱커 등)

                if (_owner != null && _owner.EnemyData != null)
                {
                    string eName = _owner.EnemyData.enemyName;
                    
                    if (eName.Contains("Normal")) 
                    {
                        textHeight = 1.1f; // 일반 좀비는 1.1m
                    }
                    else if (eName.Contains("Runner") || eName.Contains("Fast")) 
                    {
                        textHeight = 0.9f; // 러너는 0.9m
                    }
                }

                UIManager.Instance.ShowDamageText(transform.position + Vector3.up * textHeight, amount, isCritical);
            }

            // 피격 사운드 재생
            if (_hitSound != null)
            {
                AudioSource.PlayClipAtPoint(_hitSound, transform.position);
            }

            OnHealthChanged?.Invoke(_currentHealth, _maxHealth);

            // 넉백 적용: 플레이어 반대 방향으로 밀려남
            if (_owner != null && PlayerController.Instance != null && _owner.EnemyData != null)
            {
                float resistance = _owner.EnemyData.knockbackResistance;
                if (resistance < 1.0f)
                {
                    Vector3 knockbackDir = (transform.position - PlayerController.Instance.transform.position).normalized;
                    knockbackDir.y = 0;
                    
                    float finalForce = 5f * (1.0f - resistance);
                    if (finalForce > 0.1f)
                    {
                        _owner.ApplyKnockback(knockbackDir, finalForce);
                    }
                }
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
