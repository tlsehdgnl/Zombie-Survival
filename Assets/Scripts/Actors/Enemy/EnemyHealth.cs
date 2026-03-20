/**
 * @file EnemyHealth.cs
 * @purpose 적 캐릭터의 체력 상태와 데미지 처리를 전담하는 컴포넌트입니다.
 */

using UnityEngine;
using ProjectCap.Utils; // IDamageable 인터페이스를 쓰기 위해 필요해요!

namespace ProjectCap.Actors.Enemy
{
    public class EnemyHealth : MonoBehaviour, IDamageable
    {
        [Header("체력 설정")]
        public float maxHealth = 100f;
        public float currentHealth;

        private void Awake()
        {
            // 게임 시작할 때 체력을 꽉 채웁니다.
            currentHealth = maxHealth;
        }

        // 유니티가 찾던 바로 그 "대미지 입기" 기능입니다!
        public void TakeDamage(float amount)
        {
            currentHealth -= amount;
            Debug.Log($"[Enemy] 대미지 {amount} 입음! 남은 체력: {currentHealth}");

            if (currentHealth <= 0)
            {
                Die();
            }
        }

        private void Die()
        {
            Debug.Log("[Enemy] 적이 죽었습니다!");
            gameObject.SetActive(false); // 화면에서 사라지게 합니다.
        }
    }
}
