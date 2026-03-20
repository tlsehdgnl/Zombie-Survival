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
        public float moveSpeed = 3f; // 쫓아오는 속도

        private void Update()
        {
            // 1. 플레이어가 있는지 확인합니다.
            if (PlayerController.Instance == null) return;

            // 2. 플레이어가 있는 위치(좌표)를 알아냅니다.
            Vector3 targetPosition = PlayerController.Instance.transform.position;

            // 3. 현재 내 위치에서 플레이어 쪽으로 조금씩 이동합니다.
            transform.position = Vector3.MoveTowards(
                transform.position, 
                targetPosition, 
                moveSpeed * Time.deltaTime
            );

            // 4. 플레이어를 쳐다보게 만듭니다.
            transform.LookAt(targetPosition);
        }
    }
}
