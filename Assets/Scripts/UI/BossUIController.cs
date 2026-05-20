/**
 * @file BossUIController.cs
 * @purpose 보스 전용 체력바 UI를 관리합니다.
 */

using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ProjectCap.Actors.Enemy;

namespace ProjectCap.UI
{
    public class BossUIController : MonoBehaviour
    {
        public static BossUIController Instance { get; private set; }

        [Header("UI Components")]
        [SerializeField] private GameObject uiPanel;
        [SerializeField] private Slider healthSlider;
        [SerializeField] private TextMeshProUGUI bossNameText;
        [SerializeField] private CanvasGroup canvasGroup; // [추가] 페이드 효과를 위한 컴포넌트

        [Header("Fade Settings")]
        [SerializeField] private float fadeDuration = 1.0f; // 페이드에 걸리는 시간

        private EnemyHealth _targetHealth;
        private Coroutine _fadeCoroutine;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else Destroy(gameObject);

            if (uiPanel != null) uiPanel.SetActive(false);
            if (canvasGroup != null) canvasGroup.alpha = 0; // 처음에 투명하게 시작
        }

        public void Show(EnemyHealth health, string bossName)
        {
            _targetHealth = health;
            
            if (uiPanel != null) uiPanel.SetActive(true);
            if (bossNameText != null) bossNameText.text = bossName;
            
            if (_targetHealth != null)
            {
                _targetHealth.OnHealthChanged += UpdateHealthUI;
                UpdateHealthUI(_targetHealth.CurrentHealth, _targetHealth.MaxHealth);
            }

            // 페이드 인 시작
            StartFade(1.0f);
        }

        public void Hide()
        {
            if (_targetHealth != null)
            {
                _targetHealth.OnHealthChanged -= UpdateHealthUI;
            }
            
            // 페이드 아웃 시작 (사라진 후 패널 끄기)
            StartFade(0.0f, () => {
                if (uiPanel != null) uiPanel.SetActive(false);
            });
        }

        private void StartFade(float targetAlpha, System.Action onComplete = null)
        {
            if (_fadeCoroutine != null) StopCoroutine(_fadeCoroutine);
            _fadeCoroutine = StartCoroutine(FadeRoutine(targetAlpha, onComplete));
        }

        private System.Collections.IEnumerator FadeRoutine(float targetAlpha, System.Action onComplete)
        {
            if (canvasGroup == null)
            {
                onComplete?.Invoke();
                yield break;
            }

            float startAlpha = canvasGroup.alpha;
            float elapsed = 0f;

            while (elapsed < fadeDuration)
            {
                elapsed += Time.deltaTime;
                canvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, elapsed / fadeDuration);
                yield return null;
            }

            canvasGroup.alpha = targetAlpha;
            onComplete?.Invoke();
        }

        private void UpdateHealthUI(float current, float max)
        {
            if (healthSlider != null)
            {
                healthSlider.maxValue = max;
                healthSlider.value = current;
            }
        }
    }
}
