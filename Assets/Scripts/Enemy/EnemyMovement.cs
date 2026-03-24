/**
 * @file EnemyMovement.cs
 * @purpose 적 캐릭터의 이동, 서로 밀어내기(Separation), 피격 넉백(Knockback) 기능을 제공합니다.
 * @responsibility
 * - 플레이어 추적 및 회전 처리
 * - 적들끼리 겹치지 않게 분리 로직 적용 (Physics 기반)
 * - 외부 충격에 의한 넉백 상태 관리 및 이동 제어
 */

using UnityEngine;
using ProjectCap.Actors;

namespace ProjectCap.Actors.Enemy
{
    public class EnemyMovement : MonoBehaviour
    {
        [Header("이동 설정")]
        private float _moveSpeed = 3f;
        
        [Header("분리(Separation) 설정")]
        [SerializeField] private float separationRadius = 1.2f; // 적끼리 거리를 유지할 반경
        [SerializeField] private float separationStrength = 2.0f; // 밀어내는 힘의 세기

        [Header("넉백(Knockback) 설정")]
        private Vector3 _knockbackVelocity;
        private float _knockbackDecay = 10f; // 넉백 감쇄 속도
        
        public void Initialize(float speed)
        {
            _moveSpeed = speed;
            _knockbackVelocity = Vector3.zero;
        }

        public void OnUpdate(float deltaTime)
        {
            if (TestPlayerMovement.Instance == null) return;

            // 1. 플레이어 방향 계산
            Vector3 targetPosition = TestPlayerMovement.Instance.transform.position;
            Vector3 directionToPlayer = (targetPosition - transform.position).normalized;
            directionToPlayer.y = 0; // Y축 이동 방지

            // 2. 기본 추적 속도 계산
            Vector3 moveVelocity = directionToPlayer * _moveSpeed;

            // 3. 서로 밀어내기 (Separation) 로직 추가
            Vector3 separationForce = CalculateSeparationForce();
            moveVelocity += separationForce * separationStrength;

            // 4. 넉백(Knockback) 적용 및 감쇄
            if (_knockbackVelocity.magnitude > 0.1f)
            {
                moveVelocity = _knockbackVelocity; // 넉백 중에는 추적 대신 밀려남
                _knockbackVelocity = Vector3.Lerp(_knockbackVelocity, Vector3.zero, _knockbackDecay * deltaTime);
            }

            // 5. 최종 위치 적용 (Transform 기반 이동)
            transform.position += moveVelocity * deltaTime;

            // 6. 플레이어를 서서히 쳐다보기 (자연스러운 회전)
            if (directionToPlayer != Vector3.zero)
            {
                Quaternion targetRotation = Quaternion.LookRotation(directionToPlayer);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, 10f * deltaTime);
            }
        }

        /// <summary>
        /// 주변 적들을 감지하여 서로 겹치지 않게 밀어내는 힘을 계산합니다.
        /// </summary>
        private Vector3 CalculateSeparationForce()
        {
            Vector3 force = Vector3.zero;
            // 적 레이어만 체크하도록 최적화 가능 (현재는 모든 Collider 체크)
            Collider[] neighbors = Physics.OverlapSphere(transform.position, separationRadius);

            int count = 0;
            foreach (var neighbor in neighbors)
            {
                // 자기 자신이 아니고, 적 태그인 경우만 처리
                if (neighbor.gameObject != gameObject && neighbor.CompareTag("Enemy"))
                {
                    Vector3 diff = transform.position - neighbor.transform.position;
                    diff.y = 0;
                    float distance = diff.magnitude;
                    
                    if (distance < separationRadius)
                    {
                        // 거리가 가까울수록 더 강하게 밀어냄 (역수 비례)
                        force += diff.normalized / Mathf.Max(distance, 0.1f);
                        count++;
                    }
                }
            }

            return count > 0 ? force / count : Vector3.zero;
        }

        /// <summary>
        /// 외부에서 넉백을 가할 때 호출합니다.
        /// </summary>
        /// <param name="forceDirection">넉백 방향</param>
        /// <param name="forceMagnitude">넉백 세기</param>
        public void ApplyKnockback(Vector3 forceDirection, float forceMagnitude)
        {
            _knockbackVelocity = forceDirection.normalized * forceMagnitude;
        }
    }
}
