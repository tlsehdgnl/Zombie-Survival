/**
 * @file PlayerController.cs
 * @purpose 플레이어 캐릭터의 물리적 이동 및 체력 정보를 관리합니다.
 * @responsibility
 * - 플레이어의 이동 및 위치 정보 제공
 * - IDamageable 구현을 통한 피격 처리
 */

using UnityEngine;
using ProjectCap.Utils;

namespace ProjectCap.Actors
{
    public class PlayerController : MonoBehaviour, IDamageable
    {
        public static PlayerController Instance { get; private set; }

        [Header("이동 설정")]
        public float moveSpeed = 5f;

        [Header("체력 설정")]
        public float maxHealth = 100f;
        private float _currentHealth;

        private void Awake()
        {
            Instance = this;
            _currentHealth = maxHealth;
        }

        public void TakeDamage(float amount)
        {
            if (_currentHealth <= 0) return;

            _currentHealth -= amount;
            Debug.Log($"[Player] 대미지 입음! 남은 체력: {_currentHealth}");

            if (_currentHealth <= 0)
            {
                Die();
            }
        }

        private void Die()
        {
            Debug.Log("[Player] 플레이어가 사망했습니다!");
            // TODO: 게임 오버 UI 띄우기 등 추가 예정
        }
    }
}
