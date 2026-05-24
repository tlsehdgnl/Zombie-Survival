using UnityEngine;

namespace ProjectCap.Actors
{
    /**
     * @file PlayerHeadScaler.cs
     * @purpose 특정 본(Bone)의 크기를 강제로 0으로 만들어 1인칭 시야 방해를 제거합니다.
     * @responsibility
     * - LateUpdate에서 지정된 본의 로컬 스케일을 (0,0,0)으로 고정
     */
    public class PlayerHeadScaler : MonoBehaviour
    {
        [Header("설정")]
        [Tooltip("머리 본(Head Bone). 비워두면 자동으로 찾습니다.")]
        public Transform headBone;

        private void Awake()
        {
            // 만약 인스펙터에서 직접 할당하지 않았다면, 자식들 중에서 이름에 "Head"가 포함된 오브젝트를 찾습니다.
            if (headBone == null)
            {
                headBone = FindHeadRecursive(transform);
                if (headBone != null)
                    Debug.Log($"[PlayerHeadScaler] '{headBone.name}'을(를) 자동으로 찾아서 연결했습니다.");
                else
                    Debug.LogWarning("[PlayerHeadScaler] 이름에 'Head'가 포함된 본을 찾지 못했습니다. 직접 연결해주세요.");
            }
        }

        private void LateUpdate()
        {
            if (headBone != null)
            {
                headBone.localScale = Vector3.zero;
            }
        }

        // 자식들을 뒤져서 이름에 "Head"가 들어가는 첫 번째 오브젝트를 찾는 함수
        private Transform FindHeadRecursive(Transform parent)
        {
            foreach (Transform child in parent)
            {
                if (child.name.ToLower().Contains("head")) return child;
                Transform found = FindHeadRecursive(child);
                if (found != null) return found;
            }
            return null;
        }
    }
}
