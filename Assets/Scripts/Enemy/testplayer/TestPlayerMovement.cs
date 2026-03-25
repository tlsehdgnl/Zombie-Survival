/**
 * @file TestPlayerMovement.cs
 * @purpose 테스트용 플레이어 이동 및 체력/피격을 관리하는 통합 컨트롤러입니다.
 * @responsibility
 * - WASD 이동 및 마우스 시점 변환
 * - IDamageable 인터페이스 구현 (적의 공격을 받음)
 * - 싱글톤(Instance)을 통한 적 시스템의 추적 대상 제공
 */

using UnityEngine;
using ProjectCap.Utils;

namespace ProjectCap.Actors
{
    public class TestPlayerMovement : MonoBehaviour, IDamageable
    {
        public static TestPlayerMovement Instance { get; private set; }

        [Header("이동 설정")]
        [SerializeField] private float moveSpeed = 5f;
        
        [Header("시점 설정")]
        [SerializeField] private float mouseSensitivity = 100f;
        [SerializeField] private Transform cameraTransform;
        
        [Header("체력 설정")]
        [SerializeField] private float maxHealth = 100f;
        private float _currentHealth;

        private float _xRotation = 0f;
        private CharacterController _characterController;

        private void Awake()
        {
            // 싱글톤 인스턴스 설정
            if (Instance == null) Instance = this;
            _currentHealth = maxHealth;
            _characterController = GetComponent<CharacterController>();
        }

        private void Start()
        {
            Cursor.lockState = CursorLockMode.Locked;
            
            if (cameraTransform == null)
            {
                cameraTransform = GetComponentInChildren<Camera>()?.transform;
            }
        }

        private void Update()
        {
            HandleRotation();
            HandleMovement();
        }

        private void HandleRotation()
        {
            float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity * Time.deltaTime;
            float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity * Time.deltaTime;

            _xRotation -= mouseY;
            _xRotation = Mathf.Clamp(_xRotation, -90f, 90f);

            if (cameraTransform != null)
            {
                cameraTransform.localRotation = Quaternion.Euler(_xRotation, 0f, 0f);
            }

            transform.Rotate(Vector3.up * mouseX);
        }

        private void HandleMovement()
        {
            float x = Input.GetAxis("Horizontal");
            float z = Input.GetAxis("Vertical");

            Vector3 move = transform.right * x + transform.forward * z;

            if (_characterController != null)
            {
                _characterController.Move(move * moveSpeed * Time.deltaTime);
            }
            else
            {
                transform.position += move * moveSpeed * Time.deltaTime;
            }
        }

        // IDamageable 구현: 적의 공격을 받았을 때 호출됨
        public void TakeDamage(float amount)
        {
            if (_currentHealth <= 0) return;

            _currentHealth -= amount;
            // Debug.Log($"[Player] 대미지! 현재 체력: {_currentHealth}");

            if (_currentHealth <= 0)
            {
                Die();
            }
        }

        private void Die()
        {
            // Debug.Log("[Player] 사망했습니다.");
            // 사망 시 처리 로직 추가 가능
        }
    }
}
