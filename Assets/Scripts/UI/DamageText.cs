using UnityEngine;
using TMPro;

namespace ProjectCap.UI
{
    public class DamageText : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI textMesh;
        [SerializeField] private float floatingUpSpeed = 1f; // 월드 기준 위로 올라가는 속도
        [SerializeField] private float fadeDuration = 1f;
        
        private Color _originalColor;
        private float _timer;
        private Vector3 _targetWorldPos; // 따라갈 월드 위치

        public void Setup(float damage, bool isCritical, Vector3 worldPos)
        {
            if (textMesh == null) textMesh = GetComponentInChildren<TextMeshProUGUI>();
            
            _targetWorldPos = worldPos;
            textMesh.text = Mathf.CeilToInt(damage).ToString();
            
            if (isCritical)
            {
                // 치명타: 진한 빨강 (R: 64/255)
                textMesh.color = new Color(64f / 255f, 0f, 0f); 
                textMesh.fontSize = 55; 
                textMesh.text += "!";
            }
            else
            {
                // 일반: 흰색
                textMesh.color = Color.white; 
                textMesh.fontSize = 35;
            }

            _originalColor = textMesh.color;
            _timer = 0f;

            // 즉시 초기 위치 설정
            UpdatePosition();
        }

        private void Update()
        {
            _timer += Time.deltaTime;
            
            // 1. 월드 좌표상에서 위로 이동시킴
            _targetWorldPos += Vector3.up * (floatingUpSpeed * Time.deltaTime);

            // 2. 바뀐 월드 좌표를 화면 좌표로 변환해서 적용
            UpdatePosition();
            
            // 서서히 사라짐
            float alpha = 1f - (_timer / fadeDuration);
            textMesh.color = new Color(_originalColor.r, _originalColor.g, _originalColor.b, alpha);

            if (_timer >= fadeDuration)
            {
                Destroy(gameObject); // 일단은 간단하게 Destroy 처리
            }
        }

        private void UpdatePosition()
        {
            if (Camera.main == null) return;

            // 월드 좌표를 스크린 좌표로 변환
            Vector3 screenPos = Camera.main.WorldToScreenPoint(_targetWorldPos);

            // 카메라 뒤에 있는 경우 텍스트 숨기기
            if (screenPos.z < 0)
            {
                textMesh.enabled = false;
            }
            else
            {
                textMesh.enabled = true;
                transform.position = screenPos;
            }
        }
    }
}
