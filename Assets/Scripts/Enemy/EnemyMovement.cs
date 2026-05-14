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

        public void OnUpdate(float deltaTime)
        {
            if (TestPlayerMovement.Instance == null || _agent == null || !_agent.enabled) return;

            if (_agent.isOnNavMesh && _agent.isStopped)
            {
                _agent.isStopped = false;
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
                float stopDist = _attackRange * 0.9f;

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

                Vector3 targetPos = playerPos + (directionToEnemy * stopDist);
                if (_agent.isActiveAndEnabled && _agent.isOnNavMesh)
                {
                    _agent.SetDestination(targetPos);
                }
                
                Vector3 moveDirection = _agent.desiredVelocity.normalized;
                targetVelocity = moveDirection * _moveSpeed;

                Vector3 separationForce = CalculateSeparationForce();
                targetVelocity += Vector3.ClampMagnitude(separationForce * separationStrength, _moveSpeed);

                Vector3 lookDir = playerPos - transform.position;
                lookDir.y = 0;

                if (lookDir != Vector3.zero)
                {
                    Quaternion targetRotation = Quaternion.LookRotation(lookDir);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, 10f * deltaTime);
                }
            }

            // 가속도 적용 (MoveTowards로 부드럽게 속도 증가)
            _currentHorizontalVelocity = Vector3.MoveTowards(_currentHorizontalVelocity, targetVelocity, _acceleration * deltaTime);

            ApplyGravity(deltaTime);

            // --- 수정: 슬라이딩 방지 임계값 적용 ---
            // 실제 속도가 아주 낮을 때(발을 떼는 중일 때)는 몸을 움직이지 않음
            Vector3 moveAmount = Vector3.zero;
            if (_currentHorizontalVelocity.magnitude > 0.3f)
            {
                moveAmount = _currentHorizontalVelocity * deltaTime;
                
                if (_isGrounded)
                {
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
                nextPosition.y = Mathf.Lerp(transform.position.y, targetY, deltaTime * 20f);
            }

            transform.position = nextPosition;
            _agent.nextPosition = transform.position;
        }

        private void CheckGrounded(out RaycastHit hit)
        {
            Vector3 rayStart = transform.position + Vector3.up * 0.1f;
            float rayDistance = _yOffset + _groundCheckDistance + 0.1f;
            // QueryTriggerInteraction.Ignore를 추가하여 화살 같은 트리거 콜라이더를 지면으로 인식하지 않게 함
            _isGrounded = Physics.Raycast(rayStart, Vector3.down, out hit, rayDistance, _groundLayer, QueryTriggerInteraction.Ignore);
            Debug.DrawRay(rayStart, Vector3.down * rayDistance, _isGrounded ? Color.green : Color.red);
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
