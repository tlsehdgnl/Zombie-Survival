using UnityEngine;
using ProjectCap.Utils;

namespace ProjectCap.Actors
{
    public class TestPlayerMovement : MonoBehaviour, IDamageable
    {
        public static TestPlayerMovement Instance { get; private set; }

        [Header("이동 설정")]
        [SerializeField] private float moveSpeed = 7f;
        [SerializeField] private float sprintSpeed = 15f;   // 달리기 속도
        
        [Header("점프 설정")]
        [SerializeField] private float jumpForce = 5f;
        [SerializeField] private float gravity = -9.81f;

        [Header("시점 설정")]
        [SerializeField] private float mouseSensitivity = 1600f;
        [SerializeField] private Transform cameraTransform;
        
        [Header("체력 설정")]
        [SerializeField] private float maxHealth = 100f;
        private float _currentHealth;

        private float _xRotation = 0f;
        private CharacterController _characterController;

        private float _verticalVelocity;   // 점프 + 중력 속도

        private void Awake()
        {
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

            // Shift 달리기
            float currentSpeed = Input.GetKey(KeyCode.LeftShift) ? sprintSpeed : moveSpeed;

            Vector3 move = transform.right * x + transform.forward * z;

            if (_characterController != null)
            {
                // 바닥 체크
                if (_characterController.isGrounded && _verticalVelocity < 0)
                {
                    _verticalVelocity = -2f; // 바닥에 붙게 하는 작은 값
                }

                // Space 점프
                if (Input.GetKeyDown(KeyCode.Space) && _characterController.isGrounded)
                {
                    _verticalVelocity = Mathf.Sqrt(jumpForce * -2f * gravity);
                }

                // 중력 적용
                _verticalVelocity += gravity * Time.deltaTime;

                Vector3 velocity = move * currentSpeed;
                velocity.y = _verticalVelocity;

                _characterController.Move(velocity * Time.deltaTime);
            }
            else
            {
                transform.position += move * currentSpeed * Time.deltaTime;
            }
        }

        public void TakeDamage(float amount)
        {
            if (_currentHealth <= 0) return;

            _currentHealth -= amount;

            if (_currentHealth <= 0)
            {
                Die();
            }
        }

        private void Die()
        {
            // 사망 처리
        }
    }
}