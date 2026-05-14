/**
 * @file HUDController.cs
 * @purpose 인게임에서 실시간으로 변하는 정보(HP, 경험치, 시간)를 화면에 표시합니다.
 * @responsibility
 * - 플레이어 상태 변화 이벤트 수신 및 UI 반영
 * - 슬라이더(HP/XP) 및 텍스트 데이터 실시간 갱신
 */

using UnityEngine;
using UnityEngine.UI;
using TMPro; // TextMeshPro 사용을 위한 네임스페이스
using ProjectCap.Actors;

namespace ProjectCap.UI
{
    public class HUDController : MonoBehaviour
    {
        [Header("체력 UI")]
        public Slider hpSlider;
        public TextMeshProUGUI hpText;

        [Header("스태미나 UI")]
        public Slider staminaSlider;
        public TextMeshProUGUI staminaText;

        [Header("경험치 및 레벨 UI")]
        public Slider expSlider;
        public TextMeshProUGUI levelText;
        public TextMeshProUGUI expText;

        private void Update()
        {
            // 플레이어가 씬에 존재할 때만 UI를 업데이트합니다.
            if (PlayerController.Instance == null) return;

            UpdateHPUI();
            UpdateStaminaUI();
            UpdateExpUI();
        }

        private void UpdateHPUI()
        {
            float currentHp = PlayerController.Instance.CurrentHealth;
            float maxHp = PlayerController.Instance.maxHealth;
            
            if (hpSlider != null)
            {
                hpSlider.maxValue = maxHp;
                hpSlider.value = currentHp;
            }
            if (hpText != null) hpText.text = $"HP: {Mathf.CeilToInt(currentHp)} / {Mathf.CeilToInt(maxHp)}";
        }

        private void UpdateStaminaUI()
        {
            float currentStamina = PlayerController.Instance.currentStamina;
            float maxStamina = PlayerController.Instance.maxStamina;

            if (staminaSlider != null)
            {
                staminaSlider.maxValue = maxStamina;
                staminaSlider.value = currentStamina;
            }
            if (staminaText != null) staminaText.text = $"SP: {Mathf.CeilToInt(currentStamina)} / {Mathf.CeilToInt(maxStamina)}";
        }

        private void UpdateExpUI()
        {
            int currentExp = PlayerController.Instance.currentExp;
            int maxExp = PlayerController.Instance.expToNextLevel;
            int level = PlayerController.Instance.level;

            if (expSlider != null)
            {
                expSlider.maxValue = maxExp;
                expSlider.value = currentExp;
            }
            if (levelText != null) levelText.text = $"Lv. {level}";
            if (expText != null) expText.text = $"{currentExp} / {maxExp}";
        }
    }
}
