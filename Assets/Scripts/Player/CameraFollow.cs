using UnityEngine;

namespace ProjectCap.Actors
{
    /**
     * @file CameraFollow.cs
     * @purpose 플레이어를 부드럽게 추적하는 카메라 로직입니다.
     * @responsibility
     * - 설정된 타겟(플레이어)을 일정한 거리(Offset)를 유지하며 추적
     * - Lerp를 이용한 부드러운 카메라 이동 구현
     */
    public class CameraFollow : MonoBehaviour
    {
        [Header("추적 대상")]
        [SerializeField] private Transform target;

        [Header("설정")]
        [SerializeField] private Vector3 offset = new Vector3(0f, 12f, -7f); // 플레이어를 내려다보는 적절한 각도
        [SerializeField] private float smoothSpeed = 5f;

        private void Start()
        {
            FindTarget();
        }

        // 모든 이동 처리가 끝난 뒤 카메라도 이동해야 떨림(Jittering)이 없습니다.
        private void LateUpdate()
        {
            // 타겟이 지정되지 않았다면 PlayerController를 통해 플레이어 위치를 가져옵니다.
            if (target == null || !target.gameObject.activeInHierarchy)
            {
                FindTarget();
                return;
            }

            // 부드러운 이동 계산
            Vector3 desiredPosition = target.position + offset;
            Vector3 smoothedPosition = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);
            transform.position = smoothedPosition;
        }

        private void FindTarget()
        {
            if (PlayerController.Instance != null)
            {
                target = PlayerController.Instance.transform;
            }
        }
    }
}