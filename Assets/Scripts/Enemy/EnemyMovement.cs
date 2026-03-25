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
                _agent.acceleration = 60f; // 즉각적인 방향 전환을 위해 높게 설정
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
        }

        public void OnUpdate(float deltaTime)
        {
            if (TestPlayerMovement.Instance == null || _agent == null) return;

            Vector3 moveVelocity = Vector3.zero;

            if (IsKnockbackActive())
            {
                // 넉백 중에는 물리적인 밀려남만 적용
                moveVelocity = _knockbackVelocity;
                _knockbackVelocity = Vector3.Lerp(_knockbackVelocity, Vector3.zero, _knockbackDecay * deltaTime);
                
                // 에이전트 위치 동기화 (넉백으로 밀려난 위치를 길찾기에 반영)
                _agent.nextPosition = transform.position;
            }
            else
            {
                // 1. NavMesh를 이용한 지형 인식 경로 계산
                _agent.SetDestination(TestPlayerMovement.Instance.transform.position);
                
                // agent.desiredVelocity는 장애물을 피해서 가야 할 '최적의 방향'을 알려줍니다.
                Vector3 moveDirection = _agent.desiredVelocity.normalized;
                
                // 2. 기본 이동 속도 적용
                moveVelocity = moveDirection * _moveSpeed;

                // 3. 서로 밀어내기 (Separation) 로직 추가 (적들끼리 겹침 방지)
                Vector3 separationForce = CalculateSeparationForce();
                moveVelocity += separationForce * separationStrength;

                // 4. 플레이어를 자연스럽게 쳐다보기
                Vector3 lookDir = (TestPlayerMovement.Instance.transform.position - transform.position).normalized;
                if (lookDir != Vector3.zero)
                {
                    lookDir.y = 0;
                    Quaternion targetRotation = Quaternion.LookRotation(lookDir);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, 10f * deltaTime);
                }

                // 5. 에이전트의 내부 위치를 실제 Transform과 동기화
                _agent.nextPosition = transform.position;
            }

            // 최종 위치 적용
            transform.position += moveVelocity * deltaTime;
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
