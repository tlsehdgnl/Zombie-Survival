/**
 * @file PlayerController.cs
 * @purpose 플레이어 캐릭터의 물리적 이동 및 체력 정보를 관리합니다.
 * @responsibility
 * - 플레이어의 이동 및 위치 정보 제공
 * - IDamageable 구현을 통한 피격 처리
 */

using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ProjectCap.Utils;
using System;
using UnityEngine.SceneManagement;

namespace ProjectCap.Actors
{
    public class PlayerController : MonoBehaviour, IDamageable
    {
        public static PlayerController Instance { get; private set; }

        // --- 이벤트 시스템 ---
        public event Action<float, float> OnHealthChanged;      // (현재 체력, 최대 체력)
        public event Action<float, float> OnStaminaChanged;     // (현재 스태미나, 최대 스태미나)
        public event Action<int, int> OnExpChanged;             // (현재 경험치, 요구 경험치)
        public event Action<int> OnLevelUp;                    // (현재 레벨)

        [Header("이동 설정")]
        public float moveSpeed = 5f; // 기본 이동 속도 복구
        public float sprintSpeedMultiplier = 1.5f; // 달리기 속도 배율 복구

        [Header("점프 설정")]
        public float jumpForce = 5f;
        public float gravity = -9.81f;

        [Header("체력 설정")]
        public float maxHealth = 100f;
        private float _currentHealth;
        public float CurrentHealth => _currentHealth;

        [Header("쉴드 설정")]
        public float maxShield = 0f;
        private float _currentShield;
        public float CurrentShield => _currentShield;
        public event Action<float, float> OnShieldChanged; // (현재 쉴드, 최대 쉴드)

        [Header("스태미나 설정")]
        public float maxStamina = 100f;
        public float currentStamina;
        public float staminaDrainRate = 30f; // 달릴 때 1초당 닳는 양
        public float staminaRegenRate = 15f; // 쉴 때 1초당 차오르는 양

        [Header("탈진 설정")]
        public float exhaustionDuration = 2.0f; // 스태미나가 0이 되었을 때 달리지 못하는 시간 (초)
        public float exhaustedSpeedMultiplier = 0.5f; // 탈진 상태일 때 걸음 속도 배율 (0.5 = 절반 속도)
        private bool _isExhausted = false;
        private float _exhaustionTimer = 0f;

        [Header("공격 설정")]
        public GameObject bulletPrefab;
        public Transform firePoint;
        public float fireRate = 1f; // 초당 1발
        public LayerMask aimLayerMask = ~0; // 에임 레이캐스트 충돌 마스크 (Player 레이어 제외 권장)

        [Header("오디오 설정")]
        public AudioSource gunAudioSource;
        public AudioClip shootSound;

        [Header("FPS 반동 설정")]
        public Transform weaponHolder; // 무기가 흔들리는 효과를 줄 부모 객체
        public float recoilKickback = 0.08f;
        public float recoilRotation = 2.5f;
        public float recoilReturnSpeed = 10f;
        public float recoilSnappiness = 18f;
        public float recoilYRandom = 0.8f;

        private Vector3 _currentRotation;
        private Vector3 _targetRotation;
        private Vector3 _currentPosition;
        private Vector3 _targetPosition;
        private Vector3 _weaponOriginalPos;

        [Header("1인칭 시점 설정")]
        public Transform playerCamera; // 메인 카메라 할당
        public float mouseSensitivity = 2f;
        private float _cameraPitch = 0f;
        private Vector3 _initialCameraRot; // [추가] 에디터에서 설정한 카메라의 Y, Z 각도 보존용
        
        [Header("카메라 흔들림 (Headbob)")]
        public float bobFrequency = 12f;
        public float bobAmplitude = 0.015f; // 카메라가 위아래로 흔들리는 진폭을 기존 대비 10분의 1로 감소
        private float _bobTimer = 0f;
        private Vector3 _originalCameraLocalPos;

        private CharacterController _characterController;
        private float _verticalVelocity;

        private float _nextFireTime = 0f;
        private bool _isInputLocked = false; // [추가] 조작 잠금 상태

        [Header("전리품 스탯")]
        public float playerDamage = 30f; // 기본 데미지
        public float criticalChance = 0.05f; // 치명타 확률 (5%)
        public float criticalMultiplier = 1.5f; // 치명타 배수 (1.5배)
        public int pierceCount = 0; // 탄환 관통 횟수
        public float armor = 0f; // 방어력 (피해 감쇄)

        [Header("대쉬 설정")]
        public float dashSpeed = 40f; // 상향: 20 -> 40
        public float dashDuration = 0.3f; // 상향: 0.2 -> 0.3
        public float dashCooldown = 10.0f; // [수정] 3.0 -> 10.0 (전략적 사용 유도)
        private float _dashTimer = 0f;
        private bool _isDashing = false;
        public event Action<float, float> OnDashCooldownChanged; // (현재 쿨타임, 최대 쿨타임)

        [Header("레벨 시스템")]
        public int level = 1;
        public int currentExp = 0;
        public int expToNextLevel = 100;
        public int statPoints = 0; // 사용할 수 있는 스탯 포인트

        private Animator _animator;

        private void Awake()
        {
            Instance = this;
            _currentHealth = maxHealth;
            _currentShield = maxShield; // [추가] 시작 시 쉴드 가득 채우기
            currentStamina = maxStamina;

            if (playerCamera != null)
            {
                _originalCameraLocalPos = playerCamera.localPosition;
                
                // [수정] 에디터에서 설정한 초기 각도를 가져와서 마우스 회전의 시작점으로 삼습니다.
                _initialCameraRot = playerCamera.localEulerAngles;
                float initialPitch = _initialCameraRot.x;
                
                // 유니티는 각도를 0~360으로 표현하므로, -180~180 범위로 변환해줍니다.
                if (initialPitch > 180) initialPitch -= 360;
                _cameraPitch = initialPitch;
            }
            
            if (weaponHolder != null)
            {
                _weaponOriginalPos = weaponHolder.localPosition;
            }
            
            // 1인칭이므로 마우스 커서를 숨기고 화면 중앙에 고정합니다.
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;

            _animator = GetComponentInChildren<Animator>();
            _characterController = GetComponent<CharacterController>();
        }

        private void Start()
        {
            // 초기 상태 알림
            OnHealthChanged?.Invoke(_currentHealth, maxHealth);
            OnStaminaChanged?.Invoke(currentStamina, maxStamina);
            OnExpChanged?.Invoke(currentExp, expToNextLevel);
            OnLevelUp?.Invoke(level);
        }

        private void Update()
        {
            float h = 0f;
            float v = 0f;

            // 조작이 잠기지 않았을 때만 마우스/키보드 입력을 받습니다.
            if (!_isInputLocked)
            {
                h = Input.GetAxis("Horizontal");
                v = Input.GetAxis("Vertical");
                HandleBodyRotation(); 
                HandleMouseInput();

                // [통합] 대쉬 및 달리기 입력 제어
                // 조건: 쉬프트 누름 && 쿨타임 아님 && 탈진 아님 && 대쉬 중 아님
                if (Input.GetKeyDown(KeyCode.LeftShift) && _dashTimer <= 0 && !_isExhausted && !_isDashing)
                {
                    Debug.Log("[Player] 대쉬 발동!");
                    StartCoroutine(Dash(h, v));
                }

                // 스탯 창 토글 (Tab 키)
                if (Input.GetKeyDown(KeyCode.Tab))
                {
                    if (ProjectCap.UI.StatUIController.Instance != null)
                    {
                        ProjectCap.UI.StatUIController.Instance.Toggle();
                    }
                }
            }

            // 대쉬 쿨타임 업데이트 로직 수정
            // [조건] 대쉬 중이 아니고 && (쉬프트를 떼었거나 || 탈진 상태이거나 || 스태미나가 없거나)
            bool isHoldingSprint = Input.GetKey(KeyCode.LeftShift);
            bool shouldRecoverDash = !isHoldingSprint || _isExhausted || currentStamina <= 0;

            if (_dashTimer > 0 && !_isDashing && shouldRecoverDash)
            {
                _dashTimer -= Time.deltaTime;
                OnDashCooldownChanged?.Invoke(_dashTimer, dashCooldown);
            }
            else if (_dashTimer > 0)
            {
                // 쿨타임 대기 중일 때도 UI 갱신 (게이지가 멈춰있게 함)
                OnDashCooldownChanged?.Invoke(_dashTimer, dashCooldown);
            }

            // 대쉬 중이 아닐 때만 일반 이동 처리
            if (!_isDashing)
            {
                HandleMovement(h, v);
                HandleStamina(h, v);
            }
            
            HandleFPSRecoil();
        }

        private System.Collections.IEnumerator Dash(float h, float v)
        {
            _isDashing = true;
            _dashTimer = dashCooldown;
            
            // 입력 방향으로 대쉬, 입력이 없으면 전방으로 대쉬
            Vector3 dashDir = transform.right * h + transform.forward * v;
            if (dashDir.sqrMagnitude < 0.1f) dashDir = transform.forward;
            dashDir.Normalize();

            float startTime = Time.time;
            while (Time.time < startTime + dashDuration)
            {
                // [렉 방어] 프레임 드랍 시 바닥 관통을 막기 위해 1회 최대 이동 시간을 0.05초로 제한
                float safeDelta = Mathf.Min(Time.deltaTime, 0.05f);

                // [개선] 대쉬 중에도 중력과 수직 속도를 계산하여 지면 관통 방지
                if (_characterController.isGrounded && _verticalVelocity < 0)
                {
                    _verticalVelocity = -2f;
                }
                _verticalVelocity += gravity * safeDelta;

                Vector3 dashVelocity = dashDir * dashSpeed + Vector3.up * _verticalVelocity;
                _characterController.Move(dashVelocity * safeDelta);
                yield return null;
            }

            _isDashing = false;
        }

        public void UpgradeShield()
        {
            if (statPoints <= 0) return;
            maxShield += 20f;
            _currentShield = maxShield; // 강화 시 즉시 풀충전
            statPoints--;
            OnShieldChanged?.Invoke(_currentShield, maxShield);
            Debug.Log($"[Player] 쉴드 강화 완료! 최대 쉴드: {maxShield}");
        }

        private void LateUpdate()
        {
            // 애니메이션이 끝난 후 최종적으로 카메라 각도를 우리가 원하는 대로 덮어씌웁니다.
            if (!_isInputLocked)
            {
                HandleCameraRotation();
            }
        }

        private void HandleBodyRotation()
        {
            if (Time.timeScale == 0f) return; // [추가] 일시정지 중 회전 방지
            
            float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
            // 좌우 회전 (플레이어 몸체 회전) - 물리 이동에 영향을 주므로 Update에서 수행
            transform.Rotate(Vector3.up * mouseX);
        }

        private void HandleCameraRotation()
        {
            if (playerCamera == null || Time.timeScale == 0f) return; // [추가] 일시정지 중 회전 방지

            float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

            // 상하 회전 값 계산
            _cameraPitch -= mouseY;
            _cameraPitch = Mathf.Clamp(_cameraPitch, -70f, 70f);

            // [최종 각도 적용] 에디터 초기값 + 마우스 입력값 + 반동값
            // LateUpdate에서 실행되므로 애니메이터가 어떤 짓을 해도 우리가 이깁니다.
            playerCamera.localRotation = Quaternion.Euler(
                _cameraPitch + _currentRotation.x, 
                _initialCameraRot.y + _currentRotation.y, 
                _initialCameraRot.z + _currentRotation.z
            );
        }

        public void SetInputLock(bool isLocked)
        {
            _isInputLocked = isLocked;
            
            // 입력이 잠길 때 강제로 멈추는 처리
            if (isLocked)
            {
                if (_animator != null) 
                {
                    _animator.SetFloat("Speed", 0f);
                    _animator.SetBool("IsFiring", false); // 마우스를 누른 채로 잠길 경우 발사 모션에 갇히는 버그 방지
                }
            }
        }

        private void HandleMovement(float h, float v)
        {
            // 1인칭이므로 카메라(몸체)가 바라보는 방향을 기준으로 이동합니다.
            Vector3 moveDirection = transform.right * h + transform.forward * v;
            bool isMoving = moveDirection.sqrMagnitude > 0;
            if (isMoving) moveDirection.Normalize(); // 대각선 이동이 더 빨라지지 않도록 정규화

            // 탈진 상태이거나 스태미나가 바닥나면 달리기 판정을 엄격하게 차단합니다.
            bool isSprinting = Input.GetKey(KeyCode.LeftShift) && currentStamina > 0f && isMoving && !_isExhausted;
            
            float currentSpeed = moveSpeed;
            if (_isExhausted)
            {
                currentSpeed = moveSpeed * exhaustedSpeedMultiplier; // 탈진 시 기본 속도보다 더 느려짐
            }
            else if (isSprinting)
            {
                currentSpeed = moveSpeed * sprintSpeedMultiplier; // 정상 달리기
            }

            if (_characterController != null)
            {
                // CharacterController를 사용할 경우 중력과 지면 충돌을 계산합니다.
                if (_characterController.isGrounded && _verticalVelocity < 0)
                {
                    _verticalVelocity = -2f; // 땅에 안정적으로 붙어있도록 약간의 아래 방향 힘 유지

                    if (_animator != null)
                    {
                        _animator.ResetTrigger("Jump"); // [버그 픽스] 착지 시 남아있는 찌꺼기 점프 트리거를 강제로 지워 무한 점프를 방지합니다.
                    }
                }
                
                if (!_isInputLocked && Input.GetKeyDown(KeyCode.Space) && _characterController.isGrounded)
                {
                    _verticalVelocity = Mathf.Sqrt(jumpForce * -2f * gravity);
                    if (_animator != null)
                    {
                        _animator.SetTrigger("Jump"); // 점프할 때 Jump 트리거 발동
                    }
                }

                // [렉 방어] 시작 직후 프레임 드랍 시 바닥을 뚫지 않도록 1회 이동 시간을 0.05초로 제한
                float safeDelta = Mathf.Min(Time.deltaTime, 0.05f);
                
                _verticalVelocity += gravity * safeDelta; // 중력 적용

                Vector3 velocity = moveDirection * currentSpeed + Vector3.up * _verticalVelocity;
                _characterController.Move(velocity * safeDelta);
            }
            else
            {
                // 만약 CharacterController가 없다면 기존 방식 사용
                float safeDelta = Mathf.Min(Time.deltaTime, 0.05f);
                transform.Translate(moveDirection * currentSpeed * safeDelta, Space.World);
            }

            // 카메라 흔들림 (Headbob) 처리 - 걷거나 뛸 때 카메라가 들썩거림
            if (playerCamera != null)
            {
                if (isMoving)
                {
                    float speedMultiplier = isSprinting ? 1.5f : 1f;
                    _bobTimer += Time.deltaTime * bobFrequency * speedMultiplier;
                    
                    float bobOffset = Mathf.Sin(_bobTimer) * bobAmplitude;
                    playerCamera.localPosition = _originalCameraLocalPos + new Vector3(0f, bobOffset, 0f);
                }
                else
                {
                    _bobTimer = 0f;
                    // 정지 시 부드럽게 원래 위치로 복귀
                    playerCamera.localPosition = Vector3.Lerp(playerCamera.localPosition, _originalCameraLocalPos, Time.deltaTime * 10f);
                }
            }

            // 애니메이션 파라미터 업데이트
            if (_animator != null)
            {
                // 대기: 0, 걷기: 1, 달리기: 2 수준의 값으로 설정하여 애니메이터에 전달
                float animSpeed = 0f;
                if (isMoving)
                {
                    animSpeed = isSprinting ? 2f : 1f;
                }
                _animator.SetFloat("Speed", animSpeed);
                _animator.SetFloat("X", h);
                _animator.SetFloat("Y", v);
                _animator.SetBool("Grounded", _characterController != null ? _characterController.isGrounded : true); // 매 프레임 땅에 닿아있는지 전달

                // [디버그] 값이 잘 넘어가고 있는지, 대상 애니메이터가 올바른지 확인합니다. (확인 후 삭제하세요)
                Debug.Log($"[PlayerController] 애니메이터 대상: {_animator.gameObject.name} | X값: {h:F2} | Y값: {v:F2}");
            }
        }

        private void HandleStamina(float h, float v)
        {
            float prevStamina = currentStamina;

            // 1. 탈진 상태 처리 (최우선 순위)
            if (_isExhausted)
            {
                _exhaustionTimer -= Time.deltaTime;
                if (_exhaustionTimer <= 0)
                {
                    _isExhausted = false;
                    Debug.Log("[Player] 탈진 회복! 다시 스태미나가 차오릅니다.");
                }
                
                // 핵심: 탈진 상태(페널티) 동안에는 스태미나가 절대로 회복되지 않도록 여기서 함수를 완전히 끝냅니다!
                return;
            }

            // 2. 정상 상태일 때 스태미나 소모 및 회복
            bool isMoving = new Vector3(h, 0, v).sqrMagnitude > 0;
            bool isTryingToSprint = Input.GetKey(KeyCode.LeftShift) && isMoving;

            if (isTryingToSprint && currentStamina > 0)
            {
                currentStamina -= staminaDrainRate * Time.deltaTime;
                
                // 스태미나가 완전히 바닥났을 때 즉시 탈진 상태 돌입
                if (currentStamina <= 0)
                {
                    currentStamina = 0;
                    _isExhausted = true;
                    _exhaustionTimer = exhaustionDuration;
                    Debug.Log($"[Player] 스태미나 고갈! {exhaustionDuration}초 동안 탈진 상태가 됩니다.");
                }
            }
            else if (!isTryingToSprint && currentStamina < maxStamina)
            {
                // 달리지 않고 쉴 때만 스태미나 회복
                currentStamina += staminaRegenRate * Time.deltaTime;
            }

            currentStamina = Mathf.Clamp(currentStamina, 0, maxStamina);

            if (!Mathf.Approximately(prevStamina, currentStamina))
            {
                OnStaminaChanged?.Invoke(currentStamina, maxStamina);
            }
        }

        private void HandleMouseInput()
        {
            if (Time.timeScale == 0f) return;

            bool isFiring = Input.GetMouseButton(0);

            if (_animator != null)
            {
                _animator.SetBool("IsFiring", isFiring); 
            }

            // 좌클릭 유지 시 연속 발사 (프레임 드랍 시에도 속도 유지하도록 while 적용)
            while (isFiring && Time.time >= _nextFireTime)
            {
                // 다음 발사 시간을 정확한 간격으로 더해줌 (Time.time + fireRate 대신 누적 방식)
                if (_nextFireTime < Time.time - fireRate) _nextFireTime = Time.time;
                _nextFireTime += fireRate;
                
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

            Vector3 targetPoint;
            if (playerCamera != null)
            {
                // [버그 픽스] SphereCast 두께를 0.1f로 줄이고, 투명 트리거를 무시하여 자기 자신이나 구역 트리거에 걸리는 현상 방지
                Ray ray = new Ray(playerCamera.position, playerCamera.forward);
                if (Physics.SphereCast(ray, 0.1f, out RaycastHit hit, 1000f, aimLayerMask, QueryTriggerInteraction.Ignore))
                {
                    // 만약 플레이어 자신을 맞췄다면 무시하고 정면 멀리 조준
                    if (hit.collider.CompareTag("Player"))
                    {
                        targetPoint = playerCamera.position + playerCamera.forward * 1000f;
                    }
                    else
                    {
                        targetPoint = hit.point;
                    }
                }
                else
                {
                    targetPoint = playerCamera.position + playerCamera.forward * 1000f;
                }
            }
            else
            {
                targetPoint = firePoint.position + firePoint.forward * 1000f;
            }

            Vector3 fireDirection = (targetPoint - firePoint.position).normalized;
            
            // 방향 벡터가 0인 경우(에러 방지) 정면 기본값 사용
            if (fireDirection == Vector3.zero) fireDirection = firePoint.forward;
            
            Quaternion fireRotation = Quaternion.LookRotation(fireDirection);

            // [수정] Instantiate 대신 PoolManager 사용
            GameObject bulletObj = ProjectCap.Core.PoolManager.Instance.Get(bulletPrefab, firePoint.position, fireRotation);
            
            ApplyRecoil();
            
            if (gunAudioSource != null && shootSound != null)
            {
                // 연사가 빠를 때 소리가 씹히지 않도록 PlayOneShot 유지
                gunAudioSource.PlayOneShot(shootSound);
            }

            if (bulletObj.TryGetComponent(out Bullet bullet))
            {
                bool isCrit = UnityEngine.Random.value <= criticalChance;
                float finalDamage = playerDamage;
                if (isCrit) finalDamage *= criticalMultiplier;

                // [수정] 새롭게 정의된 Initialize 함수 사용 (원본 프리팹 전달 필수)
                bullet.Initialize(finalDamage, isCrit, pierceCount, bulletPrefab);
            }
        }

        private void SecondaryAttack()
        {
            Debug.Log("[Player] 보조 공격 또는 조준!");
        }

        public void TakeDamage(float amount, bool isCritical = false, float shieldDamage = 1.0f)
        {
            if (_currentHealth <= 0 && amount > 0) return;

            // 1. 쉴드가 남아있다면 전달받은 shieldDamage 만큼 차감 (기본 1, 보스는 5)
            if (_currentShield > 0)
            {
                _currentShield -= shieldDamage;
                if (_currentShield < 0) _currentShield = 0;
                
                OnShieldChanged?.Invoke(_currentShield, maxShield);
                Debug.Log($"[Player] 쉴드로 방어! 남은 쉴드 횟수: {_currentShield} (차감량: {shieldDamage})");
                return; // 쉴드가 막아줬으므로 체력 대미지는 무시하고 종료
            }

            // 2. 쉴드가 없다면 원래대로 체력 차감 (방어력 적용)
            float finalDamage = Mathf.Max(1f, amount - armor);
            _currentHealth -= finalDamage;
            OnHealthChanged?.Invoke(_currentHealth, maxHealth);

            Debug.Log($"[Player] 체력 피격! 남은 체력: {_currentHealth}");

            if (_currentHealth <= 0)
            {
                _currentHealth = 0;
                Die();
            }
            
        }

        private void Die()
        {
            Debug.Log("[Player] 플레이어가 사망했습니다!");
            // TODO: 게임 오버 UI 띄우기 등 추가 예정

            // 마우스 커서 복구
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            // 게임 오버 씬 이동
            SceneManager.LoadScene("OverScene");
        }

        // --- 레벨업 및 경험치 시스템 ---
        
        // 경험치 보석을 먹었을 때 호출될 함수입니다.
        public void AddExp(int amount)
        {
            currentExp += amount;
            Debug.Log($"[Player] 경험치 획득: {amount} (현재: {currentExp}/{expToNextLevel})");
            OnExpChanged?.Invoke(currentExp, expToNextLevel);
            
            // 경험치가 요구치를 넘으면 레벨업 처리 (한 번에 여러 레벨이 오를 수도 있으니 while문 사용)
            while (currentExp >= expToNextLevel)
            {
                LevelUp();
            }
        }

        private void LevelUp()
        {
            level++;
            currentExp -= expToNextLevel;
            expToNextLevel = Mathf.RoundToInt(expToNextLevel * 1.2f); // 다음 레벨업 요구 경험치 20% 증가
            statPoints++; // 스탯 포인트 1 지급

            // [수정] 레벨업 시 체력 100% 회복 대신 최대 체력의 30%만 회복
            float healAmount = maxHealth * 0.3f;
            _currentHealth = Mathf.Min(_currentHealth + healAmount, maxHealth);
            
            Debug.Log($"[Player] 레벨업! Level {level}, 체력 {healAmount} 회복 (현재: {_currentHealth}/{maxHealth})");

            // 이벤트 발생
            OnLevelUp?.Invoke(level);
            OnExpChanged?.Invoke(currentExp, expToNextLevel);
            OnHealthChanged?.Invoke(_currentHealth, maxHealth);

            // 레벨업 UI 띄우기
            if (ProjectCap.UI.LevelUpUIController.Instance != null)
            {
                ProjectCap.UI.LevelUpUIController.Instance.Show();
            }
        }

        // --- 스탯 강화 함수들 ---

        public void UpgradeDamage()
        {
            if (statPoints <= 0) return;
            playerDamage += 5f; 
            statPoints--;
            Debug.Log($"[Player] 공격력 강화 완료! 현재 공격력: {playerDamage}");
        }

        public void UpgradeHealth()
        {
            if (statPoints <= 0) return;
            maxHealth += 20f;
            _currentHealth += 20f;
            statPoints--;
            OnHealthChanged?.Invoke(_currentHealth, maxHealth);
            Debug.Log($"[Player] 체력 강화 완료! 최대 체력: {maxHealth}");
        }

        public void UpgradeFireRate()
        {
            if (statPoints <= 0) return;
            float reduction = fireRate * 0.1f; 
            fireRate = Mathf.Max(0.05f, fireRate - reduction); 
            statPoints--;
            Debug.Log($"[Player] 공격 속도 강화 완료! 현재 발사 간격: {fireRate:F3}초");
        }
        
        public void UpgradeMoveSpeed()
        {
            if (statPoints <= 0) return;
            moveSpeed += 0.5f;
            statPoints--;
            Debug.Log($"[Player] 이동 속도 강화 완료! 현재 속도: {moveSpeed}");
        }

        public void UpgradeCriticalChance()
        {
            if (statPoints <= 0) return;
            criticalChance = Mathf.Min(1.0f, criticalChance + 0.05f); // 5%씩 증가
            statPoints--;
            Debug.Log($"[Player] 치명타 확률 강화 완료! 현재 확률: {criticalChance * 100}%");
        }

        public void UpgradeCriticalMultiplier()
        {
            if (statPoints <= 0) return;
            criticalMultiplier += 0.2f; // 0.2배씩 증가
            statPoints--;
            Debug.Log($"[Player] 치명타 배수 강화 완료! 현재 배수: {criticalMultiplier}배");
        }

        public void UpgradePierce()
        {
            if (statPoints <= 0) return;
            pierceCount += 1;
            statPoints--;
            Debug.Log($"[Player] 관통 횟수 강화 완료! 현재 관통: {pierceCount}회");
        }

        public void UpgradeArmor()
        {
            if (statPoints <= 0) return;
            armor += 2f; // 피해 2 감소
            statPoints--;
            Debug.Log($"[Player] 방어력 강화 완료! 현재 방어력: {armor}");
        }

        public void UpgradeDashCooldown()
        {
            if (statPoints <= 0) return;
            dashCooldown = Mathf.Max(0.5f, dashCooldown - 0.3f); 
            statPoints--;
            Debug.Log($"[Player] 대쉬 쿨타임 강화 완료! 현재 쿨타임: {dashCooldown:F2}초");
        }

        public void RestoreHealth()
        {
            if (statPoints <= 0) return;
            float healAmount = maxHealth * 0.5f; 
            _currentHealth = Mathf.Min(_currentHealth + healAmount, maxHealth);
            statPoints--;
            OnHealthChanged?.Invoke(_currentHealth, maxHealth);
            Debug.Log($"[Player] 체력 즉시 회복 완료! 현재 체력: {_currentHealth}");
        }

        private void OnGUI()
        {
            if (_isInputLocked) return;

            // 별도의 UI Canvas 설정 없이 화면 정중앙에 즉시 십자선(에임)을 그립니다.
            float size = 16f;
            float thickness = 2f;

            Rect horizontalRect = new Rect((Screen.width - size) / 2f, (Screen.height - thickness) / 2f, size, thickness);
            Rect verticalRect = new Rect((Screen.width - thickness) / 2f, (Screen.height - size) / 2f, thickness, size);

            GUI.color = new Color(0f, 1f, 0f, 0.8f); // 반투명 초록색
            GUI.DrawTexture(horizontalRect, Texture2D.whiteTexture);
            GUI.DrawTexture(verticalRect, Texture2D.whiteTexture);
        }

        // 보스전 등 강제 이동이 필요할 때 호출할 텔레포트 기능
        public void Teleport(Vector3 position, Quaternion rotation)
        {
            if (_characterController != null)
            {
                _characterController.enabled = false;
                transform.position = position;
                transform.rotation = rotation;
                _characterController.enabled = true;
            }
            else
            {
                transform.position = position;
                transform.rotation = rotation;
            }

            // 보스 등장 연출을 더 잘 볼 수 있도록 시야각을 위로 15도 조절
            _cameraPitch = -15f; 
            if (playerCamera != null)
            {
                playerCamera.localRotation = Quaternion.Euler(_cameraPitch, 0f, 0f);
            }
            _verticalVelocity = 0f;
        }

        // =========================
        // FPS 반동 (Recoil)
        // =========================
        private void ApplyRecoil()
        {
            _targetRotation += new Vector3(-recoilRotation, UnityEngine.Random.Range(-recoilYRandom, recoilYRandom), UnityEngine.Random.Range(-recoilYRandom * 0.5f, recoilYRandom * 0.5f));
            _targetPosition += new Vector3(0f, 0f, -recoilKickback);
        }

        private void HandleFPSRecoil()
        {
            _targetRotation = Vector3.Lerp(_targetRotation, Vector3.zero, recoilReturnSpeed * Time.deltaTime);
            _currentRotation = Vector3.Slerp(_currentRotation, _targetRotation, recoilSnappiness * Time.deltaTime);

            _targetPosition = Vector3.Lerp(_targetPosition, Vector3.zero, recoilReturnSpeed * Time.deltaTime);
            _currentPosition = Vector3.Lerp(_currentPosition, _targetPosition, recoilSnappiness * Time.deltaTime);

            if (weaponHolder != null)
            {
                weaponHolder.localPosition = _weaponOriginalPos + _currentPosition;
            }
        }
    }
}