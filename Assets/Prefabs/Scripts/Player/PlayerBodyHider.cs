using UnityEngine;

namespace ProjectCap.Actors
{
    /**
     * @file PlayerBodyHider.cs
     * @purpose 1인칭 시점에서 플레이어 자신의 머리 등 신체 부위가 카메라를 가리는 현상을 방지합니다.
     * @responsibility
     * - 지정된 신체 부위의 레이어를 카메라가 렌더링하지 않는 레이어로 변경
     * - Renderer.shadowCastingMode를 ShadowsOnly로 설정하여 그림자는 유지
     */
    public class PlayerBodyHider : MonoBehaviour
    {
        [Header("설정")]
        [Tooltip("숨길 레이어 이름 (카메라 Culling Mask에서 해제된 레이어여야 합니다)")]
        [SerializeField] private string hiddenLayerName = "Invisible";
        
        [Header("숨길 신체 부위")]
        [Tooltip("카메라에 보이지 않게 할 머리나 상체 메시들을 여기에 드래그하세요.")]
        [SerializeField] private Renderer[] bodyPartsToHide;

        private void Start()
        {
            int hiddenLayer = LayerMask.NameToLayer(hiddenLayerName);

            if (hiddenLayer == -1)
            {
                Debug.LogWarning($"[PlayerBodyHider] '{hiddenLayerName}' 레이어가 존재하지 않습니다. 레이어를 먼저 생성해주세요.");
                return;
            }

            foreach (var renderer in bodyPartsToHide)
            {
                if (renderer == null) continue;

                // 1. 해당 물체의 레이어를 변경 (카메라 시야에서 사라짐)
                renderer.gameObject.layer = hiddenLayer;

                // 2. 중요: 그림자는 계속 보이게 설정 (바닥에 머리 없는 그림자가 생기는 것 방지)
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
            }
            
            Debug.Log($"[PlayerBodyHider] {bodyPartsToHide.Length}개의 신체 부위를 숨겼습니다. (그림자 유지)");
        }
    }
}
