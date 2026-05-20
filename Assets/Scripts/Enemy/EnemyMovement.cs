/**
 * @file EnemyMovement.cs
 * @purpose NavMesh를 활용한 지형 인식 이동 및 적들 간의 충돌 방지 기능을 제공합니다.
 * @responsibility
 * - NavMeshAgent를 활용하여 장애물을 피하는 경로 계산 (하이브리드 방식)
 * - 적들끼리 겹치지 않게 분리 로직 적용
 * - 중앙 업데이트 시스템(UpdateManager)에 의한 수동 위치 업데이트
 */

using UnityEngine;
using UnityEngine.AI;
using ProjectCap.Actors;

namespace ProjectCap.Actors.Enemy
{
    [RequireComponent(typeof(NavMeshAgent))]
    public class EnemyMovement : MonoBehaviour
    {
        [Header("이동 설정")]
        private float _moveSpeed = 3f;
        private NavMeshAgent _agent;
        
        [Header("중력 및 지면 설정")]
        [SerializeField] private float _gravity = -9.81f;
        [SerializeField] private float _groundCheckDistance = 0.2f;
        [SerializeField] private float _yOffset = 1.0f; // 중심점에서 발바닥까지의 거리
        public float YOffset { get { return _yOffset; } set { _yOffset = value; } }
        [SerializeField] private LayerMask _groundLayer;
        private float _verticalVelocity;
        private bool _isGrounded;

        [Header("분리(Separation) 설정")]
        [SerializeField] private float separationRadius = 1.2f;
        [SerializeField] private float separationStrength = 2.0f;

        [Header("넉백(Knockback) 설정")]
        private Vector3 _knockbackVelocity;
        private float _knockbackDecay = 10f;
        private float _attackRange = 1.5f; 

        [Header("가속도 설정")]
        [SerializeField] private float _acceleration = 15f; // 가속도 값
        private Vector3 _currentHorizontalVelocity;

        [Header("정지 감지 (Stuck Detection)")]
        private Vector3 _lastPosition;
        private float _stuckTimer;
        private const float STUCK_THRESHOLD = 0.5f; // 0.5초 이상 멈추면 작동

        // 애니메이터가 실제 이동 속도를 읽을 수 있도록 제공
        public float CurrentSpeed => _currentHorizontalVelocity.magnitude;

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            
            if (_agent != null)
            {
                _agent.enabled = false; // 생성 시 에러 방지를 위해 일단 끕니다.
                _agent.updatePosition = false;
                _agent.updateRotation = false;
                _agent.acceleration = 60f;
                // --- 추가: 수동 분리 로직을 사용하므로 자체 회피는 끔 ---
                _agent.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;
            }

            if (_groundLayer == 0) _groundLayer = LayerMask.GetMask("Default", "Ground");
        }
        
        private void OnDisable()
        {
            _knockbackVelocity = Vector3.zero;
            _currentHorizontalVelocity = Vector3.zero;
            _verticalVelocity = 0f;
            if (_agent != null && _agent.isOnNavMesh)
            {
                _agent.isStopped = true;
                _agent.ResetPath();
            }
            if (_agent != null) _agent.enabled = false;
        }

        public void Initialize(float speed, float attackRange)
        {
            _moveSpeed = speed;
            _attackRange = attackRange;
            if (_agent != null)
            {
                _agent.enabled = true; // 위치가 잡힌 후 활성화
                _agent.Warp(transform.position);
                _agent.speed = _moveSpeed;
            }
            _knockbackVelocity = Vector3.zero;
            _currentHorizontalVelocity = Vector3.zero;
            _verticalVelocity = 0f;
        }

        private void CheckGrounded(out RaycastHit hit)
        {
            // --- 수정: 유닛의 크기(_yOffset)에 비례하여 레이 시작점을 더 높이고 길게 설정 ---
            // 피벗이 높이 있을수록 더 위에서 아래로 넓게 훑습니다.
            float rayStartOffset = Mathf.Max(1.0f, _yOffset); 
            Vector3 rayStart = transform.position + Vector3.up * rayStartOffset;
            
            // 레이 길이를 충분히 길게(시작점 + 오프셋 + 여유분 2m) 주어 공중 부양 시에도 바닥을 찾게 함
            float rayDistance = rayStartOffset + _yOffset + _groundCheckDistance + 2.0f;
            
            _isGrounded = Physics.Raycast(rayStart, Vector3.down, out hit, rayDistance, _groundLayer, QueryTriggerInteraction.Ignore);
            
            // 디버그 레이 (빨간색이면 바닥 인식 못 함)
            Debug.DrawRay(rayStart, Vector3.down * rayDistance, _isGrounded ? Color.green : Color.red);
        }

        public void OnUpdate(float deltaTime)
        {
            if (TestPlayerMovement.Instance == null || _agent == null || !_agent.enabled) return;

            // NavMesh 기반 위치 보정 및 탈출 방지
            if (_agent.isOnNavMesh)
            {
                if (_agent.isStopped) _agent.isStopped = false;
            }
            else
            {
                if (NavMesh.SamplePosition(transform.position, out NavMeshHit navHit, 3.0f, NavMesh.AllAreas))
                {
                    _agent.Warp(navHit.position);
                }
            }

            Vector3 targetVelocity = Vector3.zero;

            RaycastHit groundHit;
            CheckGrounded(out groundHit);

            if (IsKnockbackActive())
            {
                targetVelocity = _knockbackVelocity;
                _knockbackVelocity = Vector3.Lerp(_knockbackVelocity, Vector3.zero, _knockbackDecay * deltaTime);
            }
            else
            {
                Vector3 playerPos = TestPlayerMovement.Instance.transform.position;
                float stopDist = _attackRange * 0.85f;

                Vector3 directionToEnemy = transform.position - playerPos;
                directionToEnemy.y = 0;

                if (directionToEnemy.sqrMagnitude > 0.001f)
                {
                    directionToEnemy.Normalize();
                }
                else
                {
                    directionToEnemy = Vector3.forward;
                }

                float angleOffset = (gameObject.GetInstanceID() % 10 - 5) * 5f; 
                Vector3 spreadDir = Quaternion.Euler(0, angleOffset, 0) * directionToEnemy;
                Vector3 targetPos = playerPos + (spreadDir * stopDist);
                
                if (_agent.isOnNavMesh)
                {
                    _agent.SetDestination(targetPos);
                }
                
                Vector3 moveDirection = _agent.desiredVelocity.normalized;
                
                if (moveDirection.sqrMagnitude < 0.01f || _agent.pathStatus == NavMeshPathStatus.PathPartial)
                {
                    moveDirection = (playerPos - transform.position).normalized;
                }

                targetVelocity = moveDirection * _moveSpeed;

                Vector3 separationForce = CalculateSeparationForce();
                if (Vector3.Dot(separationForce, moveDirection) < 0)
                {
                    separationForce *= 0.5f;
                }
                targetVelocity += Vector3.ClampMagnitude(separationForce * separationStrength, _moveSpeed * 0.7f);

                float distMoved = Vector3.Distance(transform.position, _lastPosition);
                if (distMoved < 0.01f && targetVelocity.sqrMagnitude > 0.1f)
                {
                    _stuckTimer += deltaTime;
                    if (_stuckTimer >= STUCK_THRESHOLD)
                    {
                        Vector3 nudge = Random.insideUnitSphere;
                        nudge.y = 0;
                        targetVelocity += nudge.normalized * _moveSpeed * 0.5f;
                    }
                }
                else
                {
                    _stuckTimer = 0f;
                }
                _lastPosition = transform.position;

                Vector3 lookDir = playerPos - transform.position;
                lookDir.y = 0;

                if (lookDir != Vector3.zero)
                {
                    Quaternion targetRotation = Quaternion.LookRotation(lookDir);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, 8f * deltaTime);
                }
            }

            // 가속도 적용 (물리 수동 이동 방식 롤백)
            _currentHorizontalVelocity = Vector3.MoveTowards(_currentHorizontalVelocity, targetVelocity, _acceleration * deltaTime);

            ApplyGravity(deltaTime);

            Vector3 moveAmount = Vector3.zero;
            if (_currentHorizontalVelocity.magnitude > 0.01f)
            {
                moveAmount = _currentHorizontalVelocity * deltaTime;
                
                if (_isGrounded)
                {
                    // 경사면을 따라 미끄러지도록 보정
                    moveAmount = Vector3.ProjectOnPlane(moveAmount, groundHit.normal);
                }
            }
            
            if (!_isGrounded)
            {
                moveAmount.y = _verticalVelocity * deltaTime;
            }

            Vector3 nextPosition = transform.position + moveAmount;

            if (_isGrounded)
            {
                float targetY = groundHit.point.y + _yOffset;
                // 이전보다 Lerp를 부드럽게 조정하여 요동침 방지 (15f -> 10f 고정)
                nextPosition.y = Mathf.Lerp(transform.position.y, targetY, deltaTime * 10f);
                
                if (nextPosition.y < groundHit.point.y + _yOffset - 0.2f)
                {
                    nextPosition.y = groundHit.point.y + _yOffset;
                }
            }
            else
            {
                if (_agent.isOnNavMesh)
                {
                    float navY = _agent.nextPosition.y;
                    if (nextPosition.y < navY - 2.0f) 
                    {
                        nextPosition.y = navY;
                        _verticalVelocity = 0f;
                    }
                }
            }

            transform.position = nextPosition;
            _agent.nextPosition = transform.position;
        }

        private void ApplyGravity(float deltaTime)
        {
            if (_isGrounded && _verticalVelocity <= 0)
            {
                _verticalVelocity = 0f;
            }
            else
            {
                _verticalVelocity += _gravity * deltaTime;
            }
        }

        public bool IsKnockbackActive()
        {
            return _knockbackVelocity.magnitude > 0.1f;
        }

        private Vector3 CalculateSeparationForce()
        {
            Vector3 force = Vector3.zero;
            Collider[] neighbors = Physics.OverlapSphere(transform.position, separationRadius);

            int count = 0;
            foreach (var neighbor in neighbors)
            {
                if (neighbor.gameObject != gameObject && neighbor.CompareTag("Enemy"))
                {
                    Vector3 diff = transform.position - neighbor.transform.position;
                    diff.y = 0;
                    float distance = diff.magnitude;
                    
                    if (distance < separationRadius)
                    {
                        force += diff.normalized / Mathf.Max(distance, 0.1f);
                        count++;
                    }
                }
            }

            return count > 0 ? force / count : Vector3.zero;
        }

        public void ApplyKnockback(Vector3 forceDirection, float forceMagnitude)
        {
            _knockbackVelocity = forceDirection.normalized * forceMagnitude;
        }

        public void ApplyGravityOnly(float deltaTime)
        {
            if (_agent == null) return;

            _agent.velocity = Vector3.zero;
            _currentHorizontalVelocity = Vector3.zero; // 정지 시 속도 초기화
            if (_agent.isOnNavMesh) _agent.isStopped = true;

            RaycastHit hit;
            CheckGrounded(out hit);
            ApplyGravity(deltaTime);

            Vector3 moveAmount = Vector3.up * _verticalVelocity * deltaTime;
            if (_isGrounded)
            {
                float targetY = hit.point.y + _yOffset;
                Vector3 nextPos = transform.position;
                nextPos.y = Mathf.Lerp(transform.position.y, targetY, deltaTime * 20f);
                transform.position = nextPos;
            }
            else
            {
                transform.position += moveAmount;
            }

            _agent.nextPosition = transform.position;
        }
    }
}
