using UnityEngine;
using TMPro;
using ProjectCap.Actors;

namespace ProjectCap.UI
{
    public class StatUIController : MonoBehaviour
    {
        public static StatUIController Instance { get; private set; }

        [Header("UI Panels")]
        [SerializeField] private GameObject contentPanel;

        [Header("Stat Texts")]
        [SerializeField] private TextMeshProUGUI damageText;
        [SerializeField] private TextMeshProUGUI critChanceText;
        [SerializeField] private TextMeshProUGUI critMultText;
        [SerializeField] private TextMeshProUGUI armorText;
        [SerializeField] private TextMeshProUGUI moveSpeedText;
        [SerializeField] private TextMeshProUGUI pierceText;
        [SerializeField] private TextMeshProUGUI dashCDText;
        [SerializeField] private TextMeshProUGUI levelText;
        [SerializeField] private TextMeshProUGUI maxHPText;       // [추가]
        [SerializeField] private TextMeshProUGUI maxShieldText;   // [추가]
        [SerializeField] private TextMeshProUGUI fireRateText;    // [추가]

        private bool _isOpen = false;

        private void Awake()
        {
            Instance = this;
            if (contentPanel != null) contentPanel.SetActive(false);
        }

        public void Toggle()
        {
            _isOpen = !_isOpen;
            
            if (_isOpen) Show();
            else Hide();
        }

        public void Show()
        {
            _isOpen = true;
            UpdateStatTexts();
            if (contentPanel != null) contentPanel.SetActive(true);
            
            // 게임 일시정지
            Time.timeScale = 0f;
            
            // 커서 해제
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void Hide()
        {
            _isOpen = false;
            if (contentPanel != null) contentPanel.SetActive(false);
            
            // 게임 재개
            Time.timeScale = 1f;
            
            // 커서 다시 잠금
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        public void UpdateStatTexts()
        {
            if (PlayerController.Instance == null) return;

            var p = PlayerController.Instance;

            if (damageText != null) damageText.text = $"Damage: {p.playerDamage}";
            if (critChanceText != null) critChanceText.text = $"Crit Chance: {p.criticalChance * 100:F1}%";
            if (critMultText != null) critMultText.text = $"Crit Mult: {p.criticalMultiplier:F1}x";
            if (armorText != null) armorText.text = $"Armor: {p.armor}";
            if (moveSpeedText != null) moveSpeedText.text = $"Move Speed: {p.moveSpeed:F1}";
            if (pierceText != null) pierceText.text = $"Pierce: {p.pierceCount}";
            if (dashCDText != null) dashCDText.text = $"Dash CD: {p.dashCooldown:F1}s";
            if (levelText != null) levelText.text = $"Level: {p.level}";
            if (maxHPText != null) maxHPText.text = $"Max HP: {p.maxHealth}";
            if (maxShieldText != null) maxShieldText.text = $"Shield: {p.maxShield}";
            if (fireRateText != null) fireRateText.text = $"Fire Rate: {p.fireRate:F2}s";
        }
    }
}
