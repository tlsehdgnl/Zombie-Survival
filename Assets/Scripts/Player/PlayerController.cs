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

        [Header("공격 설정")]
        public GameObject bulletPrefab;
        public Transform firePoint;
        public float fireRate = 0.2f;

        private float _nextFireTime = 0f;

        private void Awake()
        {
            Instance = this;
            _currentHealth = maxHealth;
        }

        private void Update()
        {
            HandleMovement();
            HandleMouseInput();
        }

        private void HandleMovement()
        {
            float h = Input.GetAxis("Horizontal");
            float v = Input.GetAxis("Vertical");

            Vector3 move = new Vector3(h, 0f, v);
            transform.Translate(move * moveSpeed * Time.deltaTime, Space.World);
        }

        private void HandleMouseInput()
        {
            // 좌클릭 유지 시 연속 발사
            if (Input.GetMouseButton(0) && Time.time >= _nextFireTime)
            {
                _nextFireTime = Time.time + fireRate;
                FireBullet();
            }

            // 우클릭: 조준 또는 보조 공격
            if (Input.GetMouseButtonDown(1))
            {
                SecondaryAttack();
            }
        }

        private void FireBullet()
        {
            if (bulletPrefab == null || firePoint == null)
            {
                Debug.LogWarning("총알 프리팹 또는 발사 위치가 설정되지 않았습니다.");
                return;
            }

            Instantiate(
                bulletPrefab,
                firePoint.position,
                firePoint.rotation
            );
        }

        private void SecondaryAttack()
        {
            Debug.Log("[Player] 보조 공격 또는 조준!");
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