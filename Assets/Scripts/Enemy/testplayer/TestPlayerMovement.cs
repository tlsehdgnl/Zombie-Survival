using UnityEngine;
using ProjectCap.Utils;

namespace ProjectCap.Actors
{
    public class TestPlayerMovement : MonoBehaviour, IDamageable
    {
        public static TestPlayerMovement Instance { get; private set; }

        [Header("이동 설정")]
        [SerializeField] private float moveSpeed = 7f;
        [SerializeField] private float sprintSpeed = 15f;

        [Header("점프 설정")]
        [SerializeField] private float jumpForce = 5f;
        [SerializeField] private float gravity = -9.81f;

        [Header("시점 설정")]
        [SerializeField] private float mouseSensitivity = 1600f;
        [SerializeField] private Transform cameraTransform;

        [Header("체력 설정")]
        [SerializeField] private float maxHealth = 100f;
        private float _currentHealth;

        [Header("공격 설정")]
        [SerializeField] private GameObject bulletPrefab;
        [SerializeField] private float fireRate = 0.15f;

        private float _nextFireTime = 0f;

        private float _xRotation = 0f;
        private CharacterController _characterController;
        private float _verticalVelocity;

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
            HandleAttack();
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

            float currentSpeed = Input.GetKey(KeyCode.LeftShift) ? sprintSpeed : moveSpeed;

            Vector3 move = transform.right * x + transform.forward * z;

            if (_characterController != null)
            {
                if (_characterController.isGrounded && _verticalVelocity < 0)
                {
                    _verticalVelocity = -2f;
                }

                if (Input.GetKeyDown(KeyCode.Space) && _characterController.isGrounded)
                {
                    _verticalVelocity = Mathf.Sqrt(jumpForce * -2f * gravity);
                }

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

        private void HandleAttack()
        {
            if (Input.GetMouseButton(0) && Time.time >= _nextFireTime)
            {
                _nextFireTime = Time.time + fireRate;
                FireBullet();
            }
        }

        private void FireBullet()
        {
            if (bulletPrefab == null || cameraTransform == null) return;

            Vector3 spawnPos = cameraTransform.position + cameraTransform.forward * 0.5f;

            GameObject bullet = Instantiate(
                bulletPrefab,
                spawnPos,
                cameraTransform.rotation
            );

            Collider playerCol = GetComponent<Collider>();
            Collider bulletCol = bullet.GetComponent<Collider>();

            if (playerCol && bulletCol)
            {
                Physics.IgnoreCollision(playerCol, bulletCol);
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