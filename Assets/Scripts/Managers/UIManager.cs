/**
 * @file UIManager.cs
 * @purpose 게임의 전체 UI 창(HUD, 레벨업, 결과)들의 노출 상태를 관리하는 메인 컨트롤러입니다.
 * @responsibility
 * - 게임 상태 변경 시 해당 UI 창들을 활성화/비활성화
 * - UI 레이어 관리 및 팝업 중첩 처리
 */

using UnityEngine;

namespace ProjectCap.UI
{
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }

        [Header("Prefabs")]
        [SerializeField] private GameObject damageTextPrefab;
        [SerializeField] private Transform damageTextParent;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else Destroy(gameObject);
        }

        public void ShowDamageText(Vector3 worldPos, float damage, bool isCritical)
        {
            if (damageTextPrefab == null) return;

            GameObject go = Instantiate(damageTextPrefab, damageTextParent != null ? damageTextParent : transform);
            
            if (go.TryGetComponent(out DamageText dt))
            {
                dt.Setup(damage, isCritical, worldPos);
            }
        }
    }
}
