/**
 * @file HUDController.cs
 * @purpose 인게임에서 실시간으로 변하는 정보(HP, 경험치, 시간)를 화면에 표시합니다.
 * @responsibility
 * - 플레이어 상태 변화 이벤트 수신 및 UI 반영
 * - 슬라이더(HP/XP) 및 텍스트 데이터 실시간 갱신
 */

using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ProjectCap.Actors;

namespace ProjectCap.UI
{
    public class HUDController : MonoBehaviour
    {
        [Header("체력 UI")]
        public Slider hpSlider;
        public Image hpImage; // 이미지 방식 체력바 추가
        public TextMeshProUGUI hpText;

        [Header("스태미나 UI")]
        public Slider staminaSlider;
        public TextMeshProUGUI staminaText;

        [Header("경험치 및 레벨 UI")]
        public Slider expSlider;
        public TextMeshProUGUI levelText;
        public TextMeshProUGUI expText;

        [Header("쉴드 UI")]
        public Slider shieldSlider;
        public Image shieldImage;
        public TextMeshProUGUI shieldText; // [추가] 쉴드 수치 텍스트

        [Header("대쉬 UI")]
        public Image dashCooldownImage;
        public TextMeshProUGUI dashText;

        [Header("애니메이션 설정")]
        [SerializeField] private float lerpSpeed = 5f;

        private float _targetExpRatio;
        private float _currentExpDisplayRatio;
        private bool _isLevelingUp = false;

        private void OnEnable()
        {
            if (PlayerController.Instance != null)
            {
                SubscribeEvents();
            }
            else
            {
                // 아직 Instance가 없으면 대기 (보통 Player가 늦게 로드될 경우 대비)
                Invoke(nameof(SubscribeEvents), 0.1f);
            }
        }

        private void OnDisable()
        {
            UnsubscribeEvents();
        }

        private void SubscribeEvents()
        {
            if (PlayerController.Instance == null) return;

            PlayerController.Instance.OnHealthChanged += HandleHealthChanged;
            PlayerController.Instance.OnStaminaChanged += HandleStaminaChanged;
            PlayerController.Instance.OnExpChanged += HandleExpChanged;
            PlayerController.Instance.OnLevelUp += HandleLevelUp;
            PlayerController.Instance.OnShieldChanged += HandleShieldChanged;
            PlayerController.Instance.OnDashCooldownChanged += HandleDashCooldownChanged;

            // 초기 값 설정
            HandleHealthChanged(PlayerController.Instance.CurrentHealth, PlayerController.Instance.maxHealth);
            HandleStaminaChanged(PlayerController.Instance.currentStamina, PlayerController.Instance.maxStamina);
            HandleExpChanged(PlayerController.Instance.currentExp, PlayerController.Instance.expToNextLevel);
            HandleLevelUp(PlayerController.Instance.level);
            HandleShieldChanged(PlayerController.Instance.CurrentShield, PlayerController.Instance.maxShield);
            
            // 초기 애니메이션 값 동기화
            _currentExpDisplayRatio = (float)PlayerController.Instance.currentExp / PlayerController.Instance.expToNextLevel;
            if (expSlider != null) expSlider.value = _currentExpDisplayRatio;
        }

        private void UnsubscribeEvents()
        {
            if (PlayerController.Instance == null) return;

            PlayerController.Instance.OnHealthChanged -= HandleHealthChanged;
            PlayerController.Instance.OnStaminaChanged -= HandleStaminaChanged;
            PlayerController.Instance.OnExpChanged -= HandleExpChanged;
            PlayerController.Instance.OnLevelUp -= HandleLevelUp;
            PlayerController.Instance.OnShieldChanged -= HandleShieldChanged;
            PlayerController.Instance.OnDashCooldownChanged -= HandleDashCooldownChanged;
        }

        private void HandleShieldChanged(float current, float max)
        {
            if (shieldSlider != null)
            {
                shieldSlider.maxValue = max;
                shieldSlider.value = current;
            }
            if (shieldImage != null)
            {
                shieldImage.fillAmount = max > 0 ? current / max : 0;
            }
            if (shieldText != null)
            {
                // 정수형으로 확실하게 변환하여 표시 (예: 1 / 10)
                int curInt = Mathf.RoundToInt(current);
                int maxInt = Mathf.RoundToInt(max);
                shieldText.text = $"Shield: {curInt} / {maxInt}";
            }
        }

        private void HandleDashCooldownChanged(float current, float max)
        {
            if (dashCooldownImage != null)
            {
                // 쿨타임은 이미지가 줄어드는 연출 (남은 시간 / 전체 시간)
                dashCooldownImage.fillAmount = current / max;
            }
            if (dashText != null)
            {
                dashText.text = current > 0 ? $"{current:F1}s" : "READY";
            }
        }

        private void Update()
        {
            UpdateExpSmoothly();
        }

        private void UpdateExpSmoothly()
        {
            if (expSlider == null) return;

            // 레벨업 중일 때는 게이지를 1(100%)까지 꽉 채웁니다.
            if (_isLevelingUp)
            {
                _currentExpDisplayRatio = Mathf.MoveTowards(_currentExpDisplayRatio, 1f, Time.deltaTime * lerpSpeed * 0.5f);
                expSlider.value = _currentExpDisplayRatio;

                if (Mathf.Approximately(_currentExpDisplayRatio, 1f))
                {
                    _isLevelingUp = false;
                    _currentExpDisplayRatio = 0f;
                    expSlider.value = 0f;
                }
            }
            else
            {
                // 일반적인 경험치 획득 시 타겟 비율로 부드럽게 이동
                _currentExpDisplayRatio = Mathf.Lerp(_currentExpDisplayRatio, _targetExpRatio, Time.deltaTime * lerpSpeed);
                expSlider.value = _currentExpDisplayRatio;
            }
        }

        private void HandleHealthChanged(float current, float max)
        {
            if (hpSlider != null)
            {
                hpSlider.maxValue = max;
                hpSlider.value = current;
            }

            if (hpImage != null)
            {
                hpImage.fillAmount = current / max;
            }

            if (hpText != null) hpText.text = $"HP: {Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}";
        }

        private void HandleStaminaChanged(float current, float max)
        {
            if (staminaSlider != null)
            {
                staminaSlider.maxValue = max;
                staminaSlider.value = current;
            }
            if (staminaText != null) staminaText.text = $"SP: {Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}";
        }

        private void HandleExpChanged(int current, int max)
        {
            _targetExpRatio = (float)current / max;
            if (expText != null) expText.text = $"{current} / {max}";
            
            // 슬라이더의 maxValue는 비율로 관리하기 위해 1로 고정하여 사용하거나, 
            // 비율 계산 시에만 사용하도록 로직을 맞춥니다.
            if (expSlider != null) expSlider.maxValue = 1f; 
        }

        private void HandleLevelUp(int level)
        {
            if (levelText != null) levelText.text = $"Lv. {level}";
            
            // 레벨업 시에는 게이지를 끝까지 채우는 연출을 시작합니다.
            if (level > 1) // 초기 로딩 시 호출되는 경우 제외
            {
                _isLevelingUp = true;
            }
        }
    }
}
