/**
 * @file TestPlayerMovement.cs
 * @purpose 플레이어 이동, 점프, 스태미나, 전투, 레벨 시스템 등을 관리합니다.
 */

using UnityEngine;
using UnityEngine.UI;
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
        public float CurrentHealth => _currentHealth;

        [Header("스태미나 설정")]
        [SerializeField] private float maxStamina = 100f;
        [SerializeField] private float staminaDrainRate = 30f;
        [SerializeField] private float staminaRegenRate = 15f;

        private float _currentStamina;

        [Header("탈진 설정")]
        [SerializeField] private float exhaustionDuration = 2f;
        [SerializeField] private float exhaustedSpeedMultiplier = 0.5f;

        private bool _isExhausted;
        private float _exhaustionTimer;

        [Header("공격 설정")]
        [SerializeField] private GameObject bulletPrefab;
        [SerializeField] private Transform firePoint;
        [SerializeField] private float fireRate = 0.15f;
        [SerializeField] private LayerMask aimLayerMask = ~0;

        [Header("총 사운드")]
        [SerializeField] private AudioSource gunAudioSource;
        [SerializeField] private AudioClip shootSound;

        [Header("카메라 흔들림")]
        [SerializeField] private float bobFrequency = 12f;
        [SerializeField] private float bobAmplitude = 0.015f;

        [Header("FPS 반동")]
        [SerializeField] private Transform weaponHolder;

        [SerializeField] private float recoilKickback = 0.08f;
        [SerializeField] private float recoilRotation = 2.5f;

        [SerializeField] private float recoilReturnSpeed = 10f;
        [SerializeField] private float recoilSnappiness = 18f;

        [SerializeField] private float recoilYRandom = 0.8f;

        private Vector3 currentRotation;
        private Vector3 targetRotation;

        private Vector3 currentPosition;
        private Vector3 targetPosition;

        private Vector3 weaponOriginalPos;

        [Header("전투 스탯")]
        [SerializeField] private float playerDamage = 30f;

        [Header("레벨 시스템")]
        [SerializeField] private int level = 1;
        [SerializeField] private int currentExp = 0;
        [SerializeField] private int expToNextLevel = 100;
        [SerializeField] private int statPoints = 0;

        [Header("UI")]
        [SerializeField] private Slider hpSlider;
        [SerializeField] private Slider spSlider;
        [SerializeField] private Slider expSlider;

        private CharacterController _characterController;
        private Animator _animator;

        private float _verticalVelocity;
        private float _nextFireTime;

        private float _xRotation;
        private float _bobTimer;

        private Vector3 _originalCameraLocalPos;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }

            _currentHealth = maxHealth;
            _currentStamina = maxStamina;

            _characterController = GetComponent<CharacterController>();
            _animator = GetComponentInChildren<Animator>();

            if (cameraTransform == null)
            {
                cameraTransform = GetComponentInChildren<Camera>()?.transform;
            }

            if (cameraTransform != null)
            {
                _originalCameraLocalPos = cameraTransform.localPosition;
            }

            if (weaponHolder != null)
            {
                weaponOriginalPos = weaponHolder.localPosition;
            }
        }

        private void Start()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;

            UpdateUI();
        }

        private void Update()
        {
            HandleRotation();
            HandleMovement();
            HandleStamina();
            HandleAttack();
            HandleFPSRecoil();

            UpdateUI();
        }

        // =========================
        // 회전 처리
        // =========================
        private void HandleRotation()
        {
            float mouseX =
                Input.GetAxis("Mouse X") *
                mouseSensitivity *
                Time.deltaTime;

            float mouseY =
                Input.GetAxis("Mouse Y") *
                mouseSensitivity *
                Time.deltaTime;

            _xRotation -= mouseY;
            _xRotation = Mathf.Clamp(_xRotation, -70f, 70f);

            if (cameraTransform != null)
            {
                cameraTransform.localRotation =
                    Quaternion.Euler(
                        _xRotation + currentRotation.x,
                        currentRotation.y,
                        currentRotation.z
                    );
            }

            transform.Rotate(Vector3.up * mouseX);
        }

        // =========================
        // 이동 처리
        // =========================
        private void HandleMovement()
        {
            float x = Input.GetAxis("Horizontal");
            float z = Input.GetAxis("Vertical");

            Vector3 move =
                transform.right * x +
                transform.forward * z;

            bool isMoving = move.sqrMagnitude > 0f;

            if (isMoving)
            {
                move.Normalize();
            }

            bool isSprinting =
                Input.GetKey(KeyCode.LeftShift) &&
                !_isExhausted &&
                _currentStamina > 0f &&
                isMoving;

            float currentSpeed = moveSpeed;

            if (_isExhausted)
            {
                currentSpeed *= exhaustedSpeedMultiplier;
            }
            else if (isSprinting)
            {
                currentSpeed = sprintSpeed;
            }

            if (_characterController != null)
            {
                if (_characterController.isGrounded &&
                    _verticalVelocity < 0)
                {
                    _verticalVelocity = -2f;
                }

                if (Input.GetKeyDown(KeyCode.Space) &&
                    _characterController.isGrounded)
                {
                    _verticalVelocity =
                        Mathf.Sqrt(jumpForce * -2f * gravity);
                }

                _verticalVelocity += gravity * Time.deltaTime;

                Vector3 velocity = move * currentSpeed;
                velocity.y = _verticalVelocity;

                _characterController.Move(
                    velocity * Time.deltaTime
                );
            }
            else
            {
                transform.position +=
                    move * currentSpeed * Time.deltaTime;
            }

            HandleHeadbob(isMoving, isSprinting);
            UpdateAnimation(isMoving, isSprinting);
        }

        // =========================
        // 스태미나 처리
        // =========================
        private void HandleStamina()
        {
            if (_isExhausted)
            {
                _exhaustionTimer -= Time.deltaTime;

                if (_exhaustionTimer <= 0f)
                {
                    _isExhausted = false;
                }

                return;
            }

            bool isMoving =
                new Vector3(
                    Input.GetAxisRaw("Horizontal"),
                    0,
                    Input.GetAxisRaw("Vertical")
                ).sqrMagnitude > 0;

            bool isTryingSprint =
                Input.GetKey(KeyCode.LeftShift) &&
                isMoving;

            if (isTryingSprint && _currentStamina > 0f)
            {
                _currentStamina -=
                    staminaDrainRate * Time.deltaTime;

                if (_currentStamina <= 0f)
                {
                    _currentStamina = 0f;
                    _isExhausted = true;
                    _exhaustionTimer = exhaustionDuration;
                }
            }
            else
            {
                _currentStamina +=
                    staminaRegenRate * Time.deltaTime;
            }

            _currentStamina =
                Mathf.Clamp(
                    _currentStamina,
                    0f,
                    maxStamina
                );
        }

        // =========================
        // 공격 처리
        // =========================
        private void HandleAttack()
        {
            if (Input.GetMouseButton(0) &&
                Time.time >= _nextFireTime)
            {
                _nextFireTime =
                    Time.time + fireRate;

                FireBullet();
            }

            if (Input.GetMouseButtonDown(1))
            {
                SecondaryAttack();
            }
        }

        private void FireBullet()
        {
            if (bulletPrefab == null ||
                cameraTransform == null)
            {
                return;
            }

            Vector3 spawnPos;

            if (firePoint != null)
            {
                spawnPos = firePoint.position;
            }
            else
            {
                spawnPos =
                    cameraTransform.position +
                    cameraTransform.forward * 0.5f;
            }

            Ray ray = new Ray(
                cameraTransform.position,
                cameraTransform.forward
            );

            Vector3 targetPoint;

            if (Physics.Raycast(
                ray,
                out RaycastHit hit,
                1000f,
                aimLayerMask))
            {
                targetPoint = hit.point;
            }
            else
            {
                targetPoint =
                    cameraTransform.position +
                    cameraTransform.forward * 1000f;
            }

            Vector3 fireDirection =
                (targetPoint - spawnPos).normalized;

            Quaternion fireRotation =
                Quaternion.LookRotation(fireDirection);

            GameObject bulletObj =
                Instantiate(
                    bulletPrefab,
                    spawnPos,
                    fireRotation
                );

            ApplyRecoil();

            if (gunAudioSource != null && shootSound != null)
            {
                gunAudioSource.PlayOneShot(shootSound);
            }

            if (bulletObj.TryGetComponent(out Bullet bullet))
            {
                bullet.damage = playerDamage;
            }

            Collider playerCol =
                GetComponent<Collider>();

            Collider bulletCol =
                bulletObj.GetComponent<Collider>();

            if (playerCol && bulletCol)
            {
                Physics.IgnoreCollision(
                    playerCol,
                    bulletCol
                );
            }
        }

        private void ApplyRecoil()
        {
            targetRotation += new Vector3(
                -recoilRotation,
                Random.Range(-recoilYRandom, recoilYRandom),
                Random.Range(
                    -recoilYRandom * 0.5f,
                    recoilYRandom * 0.5f
                )
            );

            targetPosition += new Vector3(
                0f,
                0f,
                -recoilKickback
            );
        }

        private void HandleFPSRecoil()
        {
            targetRotation = Vector3.Lerp(
                targetRotation,
                Vector3.zero,
                recoilReturnSpeed * Time.deltaTime
            );

            currentRotation = Vector3.Slerp(
                currentRotation,
                targetRotation,
                recoilSnappiness * Time.deltaTime
            );

            targetPosition = Vector3.Lerp(
                targetPosition,
                Vector3.zero,
                recoilReturnSpeed * Time.deltaTime
            );

            currentPosition = Vector3.Lerp(
                currentPosition,
                targetPosition,
                recoilSnappiness * Time.deltaTime
            );

            if (weaponHolder != null)
            {
                weaponHolder.localPosition =
                    weaponOriginalPos + currentPosition;
            }
        }

        private void SecondaryAttack()
        {
            Debug.Log("[Player] 보조 공격!");
        }

        // =========================
        // Headbob
        // =========================
        private void HandleHeadbob(
            bool isMoving,
            bool isSprinting)
        {
            if (cameraTransform == null)
                return;

            if (isMoving)
            {
                float speedMultiplier =
                    isSprinting ? 1.5f : 1f;

                _bobTimer +=
                    Time.deltaTime *
                    bobFrequency *
                    speedMultiplier;

                float bobOffset =
                    Mathf.Sin(_bobTimer) *
                    bobAmplitude;

                cameraTransform.localPosition =
                    _originalCameraLocalPos +
                    new Vector3(0f, bobOffset, 0f);
            }
            else
            {
                _bobTimer = 0f;

                cameraTransform.localPosition =
                    Vector3.Lerp(
                        cameraTransform.localPosition,
                        _originalCameraLocalPos,
                        Time.deltaTime * 10f
                    );
            }
        }

        // =========================
        // 애니메이션
        // =========================
        private void UpdateAnimation(
            bool isMoving,
            bool isSprinting)
        {
            if (_animator == null)
                return;

            float animSpeed = 0f;

            if (isMoving)
            {
                animSpeed =
                    isSprinting ? 2f : 1f;
            }

            _animator.SetFloat(
                "Speed",
                animSpeed
            );
        }

        // =========================
        // 데미지 처리
        // =========================
        public void TakeDamage(float amount)
        {
            if (_currentHealth <= 0)
                return;

            _currentHealth -= amount;

            if (_currentHealth <= 0)
            {
                Die();
            }
        }

        private void Die()
        {
            Debug.Log("[Player] 사망!");
        }

        // =========================
        // 경험치 시스템
        // =========================
        public void AddExp(int amount)
        {
            currentExp += amount;

            while (currentExp >= expToNextLevel)
            {
                LevelUp();
            }
        }

        private void LevelUp()
        {
            level++;

            currentExp -= expToNextLevel;

            expToNextLevel =
                Mathf.RoundToInt(
                    expToNextLevel * 1.2f
                );

            statPoints++;

            _currentHealth = maxHealth;

            Debug.Log($"레벨업! 현재 레벨: {level}");
        }

        // =========================
        // 스탯 업그레이드
        // =========================
        public void UpgradeDamage()
        {
            if (statPoints <= 0) return;

            playerDamage += 10f;
            statPoints--;
        }

        public void UpgradeHealth()
        {
            if (statPoints <= 0) return;

            maxHealth += 20f;
            _currentHealth += 20f;
            statPoints--;
        }

        public void UpgradeFireRate()
        {
            if (statPoints <= 0) return;

            fireRate =
                Mathf.Max(0.05f, fireRate - 0.02f);

            statPoints--;
        }

        public void UpgradeMoveSpeed()
        {
            if (statPoints <= 0) return;

            moveSpeed += 0.5f;
            sprintSpeed += 0.5f;

            statPoints--;
        }

        // =========================
        // UI
        // =========================
        private void UpdateUI()
        {
            if (hpSlider != null)
            {
                hpSlider.maxValue = maxHealth;
                hpSlider.value = _currentHealth;
            }

            if (spSlider != null)
            {
                spSlider.maxValue = maxStamina;
                spSlider.value = _currentStamina;
            }

            if (expSlider != null)
            {
                expSlider.maxValue = expToNextLevel;
                expSlider.value = currentExp;
            }
        }

        // =========================
        // 크로스헤어
        // =========================
        private void OnGUI()
        {
            float size = 16f;
            float thickness = 2f;

            Rect horizontalRect =
                new Rect(
                    (Screen.width - size) / 2f,
                    (Screen.height - thickness) / 2f,
                    size,
                    thickness
                );

            Rect verticalRect =
                new Rect(
                    (Screen.width - thickness) / 2f,
                    (Screen.height - size) / 2f,
                    thickness,
                    size
                );

            GUI.color =
                new Color(0f, 1f, 0f, 0.8f);

            GUI.DrawTexture(
                horizontalRect,
                Texture2D.whiteTexture
            );

            GUI.DrawTexture(
                verticalRect,
                Texture2D.whiteTexture
            );
        }
    }
}