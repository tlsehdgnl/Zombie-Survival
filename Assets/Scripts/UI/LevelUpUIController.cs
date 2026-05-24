/**
 * @file LevelUpUIController.cs
 * @purpose 레벨업 시 등장하는 아이템 선택 창과 버튼 로직을 전담합니다.
 */

using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ProjectCap.Actors;

using System.Collections.Generic;

using System.Collections.Generic;
using UnityEngine.Events;

namespace ProjectCap.UI
{
    // [추가] 증강 정보를 담는 클래스
    [System.Serializable]
    public class UpgradeData
    {
        public string title;       // 강화 이름 (예: 공격력 강화)
        public string description; // 설명 (예: 공격력이 5 증가합니다.)
        public Sprite icon;        // 아이콘 (선택 사항)
        public UnityAction upgradeAction; // 실행될 함수
    }

    // [추가] 화면에 보이는 카드 UI 틀
    [System.Serializable]
    public class UpgradeCardSlot
    {
        public GameObject root;         // 카드 부모 오브젝트
        public TextMeshProUGUI titleText;
        public TextMeshProUGUI descText;
        public Image iconImage;
        public Button selectButton;
    }

    public class LevelUpUIController : MonoBehaviour
    {
        public static LevelUpUIController Instance { get; private set; }

        [Header("UI Panels")]
        [SerializeField] private GameObject contentPanel; // 전체 레벨업 창 패널

        [Header("Card Slots")]
        [SerializeField] private UpgradeCardSlot[] cardSlots = new UpgradeCardSlot[3]; // 화면에 고정된 3개의 슬롯

        [Header("Upgrade Data Settings")]
        [SerializeField] private List<UpgradeData> allUpgrades = new List<UpgradeData>(); // 인스펙터에서 설정

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else { Destroy(gameObject); return; }

            if (contentPanel != null) contentPanel.SetActive(false);
        }

        public void Show()
        {
            if (contentPanel == null) return;

            contentPanel.SetActive(true);
            Time.timeScale = 0f;
            
            if (PlayerController.Instance != null)
                PlayerController.Instance.SetInputLock(true);

            // 무작위로 3개 데이터 선택
            List<UpgradeData> selected = GetRandomUpgrades(3);
            Debug.Log($"[LevelUp] 창 활성화. 선택된 증강 개수: {selected.Count}");

            // 3개의 슬롯에 데이터 주입
            for (int i = 0; i < 3; i++)
            {
                if (i < selected.Count)
                {
                    UpgradeData data = selected[i];
                    cardSlots[i].root.SetActive(true);
                    
                    if (cardSlots[i].titleText != null) cardSlots[i].titleText.text = data.title;
                    if (cardSlots[i].descText != null) cardSlots[i].descText.text = data.description;
                    
                    if (cardSlots[i].iconImage != null) 
                    {
                        cardSlots[i].iconImage.sprite = data.icon;
                        cardSlots[i].iconImage.gameObject.SetActive(data.icon != null);
                    }

                    // 버튼 이벤트 재설정 (매번 새로 바인딩)
                    cardSlots[i].selectButton.onClick.RemoveAllListeners();
                    cardSlots[i].selectButton.onClick.AddListener(() => {
                        ExecuteUpgrade(data.title); // 제목을 기반으로 실행
                        Hide();
                    });
                }
                else
                {
                    cardSlots[i].root.SetActive(false);
                }
            }

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void ExecuteUpgrade(string title)
        {
            if (PlayerController.Instance == null)
            {
                Debug.LogError("[LevelUp] PlayerController를 찾을 수 없습니다!");
                return;
            }

            var p = PlayerController.Instance;
            string t = title.ToLower();
            bool success = true;

            Debug.Log($"[LevelUp] 증강 시도: {title}");

            if (t.Contains("damage")) p.UpgradeDamage();
            else if (t.Contains("fire rate")) p.UpgradeFireRate();
            else if (t.Contains("crit chance")) p.UpgradeCriticalChance();
            else if (t.Contains("crit damage") || t.Contains("crit mult")) p.UpgradeCriticalMultiplier();
            else if (t.Contains("pierce")) p.UpgradePierce();
            else if (t.Contains("hp") || t.Contains("health")) p.UpgradeHealth();
            else if (t.Contains("shield")) p.UpgradeShield();
            else if (t.Contains("armor") || t.Contains("defense")) p.UpgradeArmor();
            else if (t.Contains("move speed")) p.UpgradeMoveSpeed();
            else if (t.Contains("heal") || t.Contains("restore")) p.RestoreHealth();
            else
            {
                Debug.LogWarning($"[LevelUp] '{title}'에 해당하는 강화 함수를 찾지 못했습니다. 제목 스펠링을 확인하세요!");
                success = false;
            }

            if(success) Debug.Log($"[LevelUp] '{title}' 강화 성공!");
        }

        private List<UpgradeData> GetRandomUpgrades(int count)
        {
            // 실제 데이터가 있는 것만 복사
            List<UpgradeData> result = new List<UpgradeData>();
            foreach(var u in allUpgrades) if(u != null) result.Add(u);

            // 셔플
            for (int i = 0; i < result.Count; i++)
            {
                int rnd = UnityEngine.Random.Range(i, result.Count);
                var temp = result[i];
                result[i] = result[rnd];
                result[rnd] = temp;
            }
            return result.GetRange(0, Mathf.Min(count, result.Count));
        }

        public void Hide()
        {
            if (contentPanel == null) return;
            contentPanel.SetActive(false);
            Time.timeScale = 1f;
            if (PlayerController.Instance != null)
                PlayerController.Instance.SetInputLock(false);

            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }
}
