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

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            
            // 핵심: NavMeshAgent가 스스로 움직이지 못하게 설정 (우리가 직접 제어)
            if (_agent != null)
            {
                _agent.updatePosition = false;
                _agent.updateRotation = false;
                _agent.acceleration = 60f;
            }

            // 기본 레이어 설정
            if (_groundLayer == 0) _groundLayer = LayerMask.GetMask("Default", "Ground");
        }
        
        private void OnDisable()
        {
            // 비활성화 시 모든 속도 초기화 (유령 현상 방지)
            _knockbackVelocity = Vector3.zero;
            _verticalVelocity = 0f;
            if (_agent != null && _agent.isOnNavMesh)
            {
                _agent.isStopped = true;
                _agent.ResetPath();
            }
        }

        public void Initialize(float speed)
        {
            _moveSpeed = speed;
            if (_agent != null)
            {
                _agent.speed = _moveSpeed;
            }
            _knockbackVelocity = Vector3.zero;
            _verticalVelocity = 0f;
        }

        public void OnUpdate(float deltaTime)
        {
            if (TestPlayerMovement.Instance == null || _agent == null) return;

            Vector3 horizontalVelocity = Vector3.zero;

            // 1. 지면 체크 및 경사면 정보 획득
            RaycastHit groundHit;
            CheckGrounded(out groundHit);

            // 2. 수평 이동 계산
            if (IsKnockbackActive())
            {
                horizontalVelocity = _knockbackVelocity;
                _knockbackVelocity = Vector3.Lerp(_knockbackVelocity, Vector3.zero, _knockbackDecay * deltaTime);
            }
            else
            {
                // 플레이어 위치와 나의 현재 위치를 비교하여 실시간으로 가장 가까운 주변 지점을 목적지로 설정
                Vector3 playerPos = TestPlayerMovement.Instance.transform.position;
                float attackDist = 1.5f;

                // 플레이어에서 나(적)를 향하는 방향 벡터 계산
                Vector3 directionToEnemy = transform.position - playerPos;
                directionToEnemy.y = 0; // 높이 차이는 무시

                // 방향 벡터를 정규화(길이를 1로 만듦)
                if (directionToEnemy.sqrMagnitude > 0.001f)
                {
                    directionToEnemy.Normalize();
                }
                else
                {
                    // 너무 가까워서 방향을 잡기 힘들 때는 정면 방향 사용
                    directionToEnemy = Vector3.forward;
                }

                // 플레이어 위치에서 나를 향하는 방향으로 attackDist만큼 떨어진 곳을 최종 목적지로 설정
                Vector3 targetPos = playerPos + (directionToEnemy * attackDist);
                _agent.SetDestination(targetPos);
                
                // 이동 방향 결정
                Vector3 moveDirection = _agent.desiredVelocity.normalized;
                horizontalVelocity = moveDirection * _moveSpeed;

                // 서로 밀어내기 (분리 힘 제한)
                Vector3 separationForce = CalculateSeparationForce();
                horizontalVelocity += Vector3.ClampMagnitude(separationForce * separationStrength, _moveSpeed);

                // 회전 처리 (항상 플레이어를 향해 정면 고정)
                Vector3 lookDir = playerPos - transform.position;
                lookDir.y = 0;

                if (lookDir != Vector3.zero)
                {
                    Quaternion targetRotation = Quaternion.LookRotation(lookDir);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, 10f * deltaTime);
                }
            }

            // 3. 중력 적용 (수직 속도 계산)
            ApplyGravity(deltaTime);

            // 4. 최종 이동량 계산 및 경사면 보정
            Vector3 moveAmount = horizontalVelocity * deltaTime;
            
            if (_isGrounded)
            {
                // 경사면의 기울기(Normal)를 고려하여 이동 방향을 지면을 따라 흐르게 투영합니다.
                // 이렇게 하면 언덕을 오를 때 속도가 줄어들지 않고 부드럽게 이동합니다.
                moveAmount = Vector3.ProjectOnPlane(moveAmount, groundHit.normal);
            }
            else
            {
                // 공중 상태일 때만 수직 속도(중력)를 이동량에 직접 반영
                moveAmount.y = _verticalVelocity * deltaTime;
            }

            Vector3 nextPosition = transform.position + moveAmount;

            // 5. 지면 밀착 및 부드러운 높이 보정 (Lerp)
            if (_isGrounded)
            {
                float targetY = groundHit.point.y + _yOffset;
                // 현재 높이에서 지면 높이로 부드럽게 전이 (20f는 반응성 속도)
                nextPosition.y = Mathf.Lerp(transform.position.y, targetY, deltaTime * 20f);
            }

            transform.position = nextPosition;

            // 6. 에이전트 위치 동기화
            _agent.nextPosition = transform.position;
        }

        private void CheckGrounded(out RaycastHit hit)
        {
            // 시작점: 중심점에서 약간 위 (0.1m)
            Vector3 rayStart = transform.position + Vector3.up * 0.1f;
            
            // 거리: (중심점에서 발바닥까지 거리 _yOffset) + (여유분 _groundCheckDistance) + (시작점 보정 0.1f)
            float rayDistance = _yOffset + _groundCheckDistance + 0.1f;
            
            _isGrounded = Physics.Raycast(rayStart, Vector3.down, out hit, rayDistance, _groundLayer);
            
            // 디버그 레이 (에디터 Scene 뷰에서 흰색 선으로 보임)
            Debug.DrawRay(rayStart, Vector3.down * rayDistance, _isGrounded ? Color.green : Color.red);
        }

        private void ApplyGravity(float deltaTime)
        {
            if (_isGrounded && _verticalVelocity <= 0)
            {
                _verticalVelocity = 0f; // 땅에 닿아있으면 수직 속도 초기화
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
    }
}
