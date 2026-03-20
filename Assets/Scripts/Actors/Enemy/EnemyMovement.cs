/**
 * @file EnemyMovement.cs
 * @purpose 적 캐릭터가 플레이어를 끈질기게 쫓아가는 기초 이동 기능을 제공합니다.
 */

using UnityEngine;

namespace ProjectCap.Actors.Enemy
{
    public class EnemyMovement : MonoBehaviour
    {
        [Header("이동 설정")]
        public float moveSpeed = 3f; // 쫓아오는 속도 (플레이어보다 느려야 도망갈 수 있어요!)

        private void Update()
        {
            // 1. 플레이어(나의 타겟)가 있는지 확인합니다. (PlayerController에 만든 Instance를 사용!)
            if (PlayerController.Instance == null) return;

            // 2. 플레이어가 있는 위치(좌표)를 알아냅니다.
            Vector3 targetPosition = PlayerController.Instance.transform.position;

            // 3. 현재 내 위치에서 플레이어 쪽으로 조금씩 이동합니다.
            // MoveTowards(시작점, 목적지, 이동거리)
            transform.position = Vector3.MoveTowards(
                transform.position, 
                targetPosition, 
                moveSpeed * Time.deltaTime
            );

            // 4. 플레이어를 쳐다보게 만듭니다. (공포 효과!)
            // Y축(높이)은 고정해서 적이 공중을 보거나 땅을 보지 않게 할 수도 있지만, 우선은 단순하게 가볼게요.
            transform.LookAt(targetPosition);
        }
    }
}
