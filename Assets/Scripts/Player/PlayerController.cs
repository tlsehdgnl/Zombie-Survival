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

namespace ProjectCap.Actors
{
    public class PlayerController : MonoBehaviour, IDamageable
    {
        public static PlayerController Instance { get; private set; }

        [Header("이동 설정")]
        public float moveSpeed = 5f; // 기본 이동 속도
        public float sprintSpeedMultiplier = 1.5f; // 달리기 속도 배율

        [Header("점프 설정")]
        public float jumpForce = 5f;
        public float gravity = -9.81f;

        [Header("체력 설정")]
        public float maxHealth = 100f;
        private float _currentHealth;
        public float CurrentHealth => _currentHealth; // UI에서 현재 체력을 읽기 위한 프로퍼티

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

        [Header("레벨 시스템")]
        public int level = 1;
        public int currentExp = 0;
        public int expToNextLevel = 100;
        public int statPoints = 0; // 사용할 수 있는 스탯 포인트

        [Header("UI 연동")]
        public Slider hpSlider;
        public Slider spSlider;
        public Slider expSlider;
        
        [Header("체력 UI (TestPlayerMovement 연동형)")]
        public Image hpFillImage;
        public TMP_Text hpText;

        private Animator _animator;

        private void Awake()
        {
            Instance = this;
            _currentHealth = maxHealth;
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
            UpdateUI();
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
                HandleBodyRotation(); // 몸체 회전(좌우)만 Update에서 처리
                HandleMouseInput();
            }

            // 입력이 잠겨 있어도 중력(떨어짐), 스태미나 회복, 반동 복구, UI 갱신은 계속 실행되어야 합니다.
            HandleMovement(h, v);
            HandleStamina(h, v);
            HandleFPSRecoil();
            UpdateUI(); 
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
            float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
            // 좌우 회전 (플레이어 몸체 회전) - 물리 이동에 영향을 주므로 Update에서 수행
            transform.Rotate(Vector3.up * mouseX);
        }

        private void HandleCameraRotation()
        {
            if (playerCamera == null) return;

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

                _verticalVelocity += gravity * Time.deltaTime; // 중력 적용

                Vector3 velocity = moveDirection * currentSpeed + Vector3.up * _verticalVelocity;
                _characterController.Move(velocity * Time.deltaTime);
            }
            else
            {
                // 만약 CharacterController가 없다면 기존 방식 사용
                transform.Translate(moveDirection * currentSpeed * Time.deltaTime, Space.World);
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
        }

        private void HandleMouseInput()
        {
            bool isFiring = Input.GetMouseButton(0);

            if (_animator != null)
            {
                _animator.SetBool("IsFiring", isFiring); // 마우스를 누르고 있는 동안 계속 True를 전달
            }

            // 좌클릭 유지 시 연속 발사
            if (isFiring && Time.time >= _nextFireTime)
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
                Debug.LogWarning("총알 프리팹 또는 발사 위치가 설정되지 않았습니다. (무기 프리팹 내부에 'FirePoint' 오브젝트가 있는지 확인해주세요.)");
                return;
            }

            Vector3 targetPoint;
            if (playerCamera != null)
            {
                // 화면 중앙(에임 위치)으로 레이캐스트를 쏴서 목표 지점을 찾습니다.
                Ray ray = new Ray(playerCamera.position, playerCamera.forward);
                // aimLayerMask를 사용하여 플레이어 자신(콜라이더)은 무시하고 에임을 잡습니다.
                if (Physics.Raycast(ray, out RaycastHit hit, 1000f, aimLayerMask))
                {
                    targetPoint = hit.point;
                }
                else
                {
                    // 부딪힌 곳이 없다면 카메라 정면의 아주 먼 곳을 목표로 잡습니다.
                    targetPoint = playerCamera.position + playerCamera.forward * 1000f;
                }
            }
            else
            {
                targetPoint = firePoint.position + firePoint.forward * 1000f;
            }

            // 총구에서 화면 중앙 목표 지점을 향하는 방향을 계산합니다.
            Vector3 fireDirection = (targetPoint - firePoint.position).normalized;
            Quaternion fireRotation = Quaternion.LookRotation(fireDirection);

            GameObject bulletObj = Instantiate(bulletPrefab, firePoint.position, fireRotation);
            
            ApplyRecoil();
            
            if (gunAudioSource != null && shootSound != null)
            {
                gunAudioSource.PlayOneShot(shootSound);
            }

            // 생성된 총알 컴포넌트를 가져와서 현재 플레이어의 공격력을 덮어씌워줍니다.
            if (bulletObj.TryGetComponent(out Bullet bullet))
            {
                bullet.damage = playerDamage;
            }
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

        // --- 레벨업 및 경험치 시스템 ---
        
        // 경험치 보석을 먹었을 때 호출될 함수입니다.
        public void AddExp(int amount)
        {
            currentExp += amount;
            Debug.Log($"[Player] 경험치 획득: {amount} (현재: {currentExp}/{expToNextLevel})");
            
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

            _currentHealth = maxHealth; // 레벨업 시 체력 100% 회복 보너스
            Debug.Log($"[Player] 레벨업! Level {level}, 사용 가능한 스탯 포인트: {statPoints}");
        }

        // --- 스탯 강화 함수들 (나중에 UI 버튼의 OnClick 이벤트에 연결하면 됩니다) ---

        public void UpgradeDamage()
        {
            if (statPoints <= 0) return;
            playerDamage += 10f; // 공격력 10 증가
            statPoints--;
            Debug.Log($"[Player] 공격력 강화 완료! 현재 공격력: {playerDamage}");
        }

        public void UpgradeHealth()
        {
            if (statPoints <= 0) return;
            maxHealth += 20f; // 최대 체력 20 증가
            _currentHealth += 20f; // 늘어난 최대치만큼 현재 체력도 증가
            statPoints--;
            Debug.Log($"[Player] 체력 강화 완료! 최대 체력: {maxHealth}");
        }

        public void UpgradeFireRate()
        {
            if (statPoints <= 0) return;
            fireRate = Mathf.Max(0.1f, fireRate - 0.1f); // 쿨타임 0.1초 감소 (최소 0.1초 제한)
            statPoints--;
            Debug.Log($"[Player] 공격 속도 강화 완료! 현재 발사 간격: {fireRate}초");
        }
        
        public void UpgradeMoveSpeed()
        {
            if (statPoints <= 0) return;
            moveSpeed += 0.5f; // 기본 이동 속도 증가
            statPoints--;
            Debug.Log($"[Player] 이동 속도 강화 완료! 현재 속도: {moveSpeed}");
        }

        // UI 슬라이더 값 동기화 함수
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
                spSlider.value = currentStamina;
            }
            if (expSlider != null)
            {
                expSlider.maxValue = expToNextLevel;
                expSlider.value = currentExp;
            }
            if (hpFillImage != null)
            {
                float hpPercent = _currentHealth / maxHealth;
                hpFillImage.fillAmount = hpPercent;
                hpFillImage.color = Color.Lerp(Color.red, Color.green, hpPercent);
            }
            if (hpText != null)
            {
                hpText.text = $"{Mathf.CeilToInt(_currentHealth)} / {Mathf.CeilToInt(maxHealth)}";
            }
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
            _targetRotation += new Vector3(-recoilRotation, Random.Range(-recoilYRandom, recoilYRandom), Random.Range(-recoilYRandom * 0.5f, recoilYRandom * 0.5f));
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