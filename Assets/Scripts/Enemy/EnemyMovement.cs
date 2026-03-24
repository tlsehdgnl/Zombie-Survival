/**
 * @file EnemyMovement.cs
 * @purpose 적 캐릭터가 플레이어를 끈질기게 쫓아가는 기초 이동 기능을 제공합니다.
 * @responsibility
 * - EnemyBase로부터 전달받은 deltaTime을 사용하여 이동 연산 수행 (No Mono-Update)
 * - 플레이어 위치 추적 및 회전 처리
 */

using UnityEngine;
using ProjectCap.Actors;

namespace ProjectCap.Actors.Enemy
{
    public class EnemyMovement : MonoBehaviour
    {
        private float _moveSpeed = 3f;

        public void Initialize(float speed)
        {
            _moveSpeed = speed;
        }

        public void OnUpdate(float deltaTime)
        {
            // 1. 플레이어가 있는지 확인합니다.
            if (PlayerController.Instance == null) return;

            // 2. 플레이어가 있는 위치(좌표)를 알아냅니다.
            Vector3 targetPosition = PlayerController.Instance.transform.position;
            
            // 3. 현재 내 위치에서 플레이어 쪽으로 조금씩 이동합니다.
            // (Time.deltaTime 대신 전달받은 deltaTime을 사용합니다)
            transform.position = Vector3.MoveTowards(
                transform.position, 
                targetPosition, 
                _moveSpeed * deltaTime
            );

            // 4. 플레이어를 쳐다보게 만듭니다. (성능을 위해 매 프레임 LookAt 대신 서서히 회전하도록 개선 가능)
            transform.LookAt(targetPosition);
        }
    }
}
