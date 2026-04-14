/**
 * @file PlayerController.cs
 * @purpose 플레이어 캐릭터의 물리적 이동 및 체력 정보를 관리합니다.
 * @responsibility
 * - 플레이어의 이동 및 위치 정보 제공
 * - IDamageable 구현을 통한 피격 처리
 */

using UnityEngine;
using ProjectCap.Core;
using ProjectCap.Utils;

namespace ProjectCap.Actors
{
    [RequireComponent(typeof(Rigidbody))]
    public class PlayerController : MonoBehaviour, IDamageable, IUpdatable
    {
        public static PlayerController Instance { get; private set; }

        [Header("이동 및 시선 설정")]
        public float walkSpeed = 5f;
        public float sprintSpeed = 8f;
        public float mouseSensitivity = 2f; // 마우스 민감도
        public Transform cameraTransform;    // 인스펙터에서 메인 카메라를 연결하세요!

        [Header("카메라 흔들림 (Head Bobbing)")]
        public float walkBobbingSpeed = 14f;     // 걷기 흔들림 속도
        public float walkBobbingAmount = 0.05f;  // 걷기 흔들림 폭
        public float sprintBobbingSpeed = 18f;   // 뛰기 흔들림 속도
        public float sprintBobbingAmount = 0.08f; // 뛰기 흔들림 폭
        private float _defaultCameraY = 0f;
        private float _bobbingTimer = 0f;

        [Header("점프 설정")]
        public float jumpForce = 5f;             // 점프 뛰는 힘
        public float groundCheckDistance = 1.1f; // 바닥을 감지하는 거리 (캐릭터 키에 맞춰 조절)
        public LayerMask groundLayer = ~0;       // 바닥으로 인식할 레이어
        private bool _isGrounded;
        private bool _jumpRequested;

        [Header("체력 설정")]
        public float maxHealth = 100f;
        private float _currentHealth;

        [Header("컴포넌트 및 내부 변수")]
        private Animator _animator;
        private Camera _mainCamera; // 기존 변수 유지
        private Rigidbody _rb;
        private Vector2 _input;
        private float _cameraRotationX = 0f; // 위아래 회전값 저장용
        private float _characterRotationY = 0f; // 좌우 회전값 저장용
        
        private float _currentSpeed;
        private float _currentBobbingSpeed;
        private float _currentBobbingAmount;

        public float CurrentHealth => _currentHealth;

        private void Awake()
        {
            Instance = this;
            _currentHealth = maxHealth;
            _characterRotationY = transform.eulerAngles.y;
            _currentSpeed = walkSpeed;
            _currentBobbingSpeed = walkBobbingSpeed;
            _currentBobbingAmount = walkBobbingAmount;

            // 1. Rigidbody 초기화
            _rb = GetComponent<Rigidbody>();
            if (_rb == null) 
            {
                _rb = gameObject.AddComponent<Rigidbody>();
                Debug.LogWarning($"[PlayerController] {gameObject.name}에 Rigidbody가 없어 강제로 추가했습니다.");
            }
            
            // 메인 카메라 캐싱
            _mainCamera = Camera.main;

            // 마우스 커서를 마인크래프트처럼 중앙 고정 및 숨김
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            
            _animator = GetComponentInChildren<Animator>();
            if (_animator != null)
            {
                // [핵심 해결] 애니메이션이 스크립트의 회전/이동을 강제로 덮어쓰는(Root Motion) 현상 방지
                _animator.applyRootMotion = false;
            }
            
            if (cameraTransform != null)
            {
                _defaultCameraY = cameraTransform.localPosition.y;
            }
            
            ConfigureRigidbody();
            FixEnvironment();
        }

        private void Start()
        {
            if (UpdateManager.Instance != null)
                UpdateManager.Instance.Register(this);
        }

        private void ConfigureRigidbody()
        {
            if (_rb == null) return;
            // 마인크래프트 방식: 모든 물리 회전을 잠그고 코드로 제어합니다.
            _rb.constraints = RigidbodyConstraints.FreezeRotation;
            _rb.useGravity = true;
            _rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            _rb.interpolation = RigidbodyInterpolation.Interpolate; 
        }

        private void FixEnvironment()
        {
            // 씬 내의 모든 Plane을 찾아 물리 설정을 강제 수정 (기존 로직 유지)
            MeshCollider[] floorColliders = FindObjectsByType<MeshCollider>(FindObjectsSortMode.None);
            foreach (var col in floorColliders)
            {
                if (col.gameObject.name.Contains("Plane") || col.gameObject.name.Contains("Floor"))
                {
                    Rigidbody rb = col.GetComponent<Rigidbody>();
                    if (rb != null)
                    {
                        Debug.LogError($"[환경 오류 수정] 바닥 '{col.gameObject.name}'의 Rigidbody를 강제 제거합니다.");
                        Destroy(rb);
                    }
                    col.gameObject.isStatic = true;
                }
            }
        }

        public void OnUpdate(float deltaTime)
        {
            // 입력 처리
            _input.x = Input.GetAxisRaw("Horizontal");
            _input.y = Input.GetAxisRaw("Vertical");
            
            // 달리기(Sprint) 상태 체크 (앞으로 이동할 때만 뛰기 허용)
            bool isSprinting = Input.GetKey(KeyCode.LeftShift) && _input.y > 0;
            _currentSpeed = isSprinting ? sprintSpeed : walkSpeed;
            _currentBobbingSpeed = isSprinting ? sprintBobbingSpeed : walkBobbingSpeed;
            _currentBobbingAmount = isSprinting ? sprintBobbingAmount : walkBobbingAmount;

            // 마인크래프트식 시선 처리 함수 호출
            HandleMouseRotation();

            float inputMagnitude = new Vector2(_input.x, _input.y).magnitude;

            // 카메라 흔들림 처리
            HandleHeadBobbing(inputMagnitude);

            if (_animator != null)
            {
                _animator.SetFloat("Speed", inputMagnitude * _currentSpeed);
            }

            // 점프 입력 처리 (바닥에 닿아있을 때만 가능)
            if (Input.GetKeyDown(KeyCode.Space) && _isGrounded)
            {
                _jumpRequested = true;
            }
        }

        private void HandleMouseRotation()
        {
            // 마우스 움직임(Delta) 값 읽기
            float mouseX = Input.GetAxisRaw("Mouse X") * mouseSensitivity;
            float mouseY = Input.GetAxisRaw("Mouse Y") * mouseSensitivity;

            // 1. 몸통 좌우 회전 (Y축): 물리 간섭 없이 부드러운 360도 무한 회전을 위해 변수 누적 사용
            _characterRotationY += mouseX;
            transform.rotation = Quaternion.Euler(0f, _characterRotationY, 0f);

            // 2. 카메라 위아래 회전 (X축): 카메라만 끄덕입니다.
            _cameraRotationX -= mouseY;
            _cameraRotationX = Mathf.Clamp(_cameraRotationX, -90f, 90f); // 90도까지 완벽하게 위아래를 볼 수 있게 확장

            // 인스펙터에서 연결한 카메라에 회전 적용
            if (cameraTransform != null)
            {
                cameraTransform.localRotation = Quaternion.Euler(_cameraRotationX, 0f, 0f);
            }
        }

        private void HandleHeadBobbing(float inputMagnitude)
        {
            if (cameraTransform == null) return;

            // 플레이어가 이동 중일 때 (약간의 여유값 0.1 부여)
            if (inputMagnitude > 0.1f)
            {
                _bobbingTimer += Time.deltaTime * _currentBobbingSpeed;
                
                // Sine 곡선을 이용해 위아래로 흔들리는 계산
                float newY = _defaultCameraY + Mathf.Sin(_bobbingTimer) * _currentBobbingAmount;
                cameraTransform.localPosition = new Vector3(
                    cameraTransform.localPosition.x, 
                    newY, 
                    cameraTransform.localPosition.z);
            }
            else
            {
                // 정지 상태일 때는 카메라가 원래 위치로 부드럽게 복귀하도록 Lerp 사용
                _bobbingTimer = 0f;
                float newY = Mathf.Lerp(cameraTransform.localPosition.y, _defaultCameraY, Time.deltaTime * (_currentBobbingSpeed / 2f));
                cameraTransform.localPosition = new Vector3(
                    cameraTransform.localPosition.x, 
                    newY, 
                    cameraTransform.localPosition.z);
            }
        }

        private void FixedUpdate()
        {
            if (_rb == null) return;

            // 바닥 체크: 캐릭터 중심(transform.position)에서 아래로 레이캐스트를 쏴서 바닥 확인
            _isGrounded = Physics.Raycast(transform.position, Vector3.down, groundCheckDistance, groundLayer);

            // 1. 이동 처리 (캐릭터가 바라보는 방향 기준으로 앞뒤좌우 이동)
            Vector3 moveVec = (transform.right * _input.x + transform.forward * _input.y).normalized;
            Vector3 targetPosition = _rb.position + moveVec * _currentSpeed * Time.fixedDeltaTime;

            // Y축(높이)은 리지드바디의 물리 법칙 유지
            targetPosition.y = _rb.position.y;

            // 추락 방지 안전장치
            if (targetPosition.y < -10f)
            {
                targetPosition = new Vector3(0, 0.5f, 0);
                _rb.linearVelocity = Vector3.zero;
                Debug.LogWarning("[Player] 추락 감지! 좌표를 초기화합니다.");
            }
            _rb.MovePosition(targetPosition);

            // 2. 점프 물리 처리
            if (_jumpRequested)
            {
                // Y축 속도를 0으로 초기화하여, 경사로 등에서 점프할 때 높이가 달라지는 현상 방지
                _rb.linearVelocity = new Vector3(_rb.linearVelocity.x, 0f, _rb.linearVelocity.z); 
                _rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
                _jumpRequested = false;
            }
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
            Debug.Log("[player] 플레이어가 사망했습니다!");
        }
    }
}