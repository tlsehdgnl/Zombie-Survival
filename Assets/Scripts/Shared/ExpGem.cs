/**
 * @file ExpGem.cs
 * @purpose 플레이어가 가까이 오면 자석처럼 끌려가 경험치를 전달하는 아이템입니다.
 */

using UnityEngine;
using ProjectCap.Core;
using ProjectCap.Actors;

namespace ProjectCap.Utils
{
    public class ExpGem : MonoBehaviour
    {
        [Header("Experience Settings")]
        [SerializeField] private int expAmount = 10;
        
        [Header("Magnet Settings")]
        [SerializeField] private float magnetDistance = 5.0f; // 이 거리 안에 들어오면 빨려 들어감
        [SerializeField] private float moveSpeed = 10.0f;     // 빨려 들어가는 속도
        
        [Header("Visual Settings")]
        [SerializeField] private float gemScale = 3.0f;
        [SerializeField] private float rotationSpeed = 100f;
        
        [Header("Rotation Root")]
        [SerializeField] private Transform visualRoot;

        [Header("Gem Objects")]
        [SerializeField] private GameObject blueGem;
        [SerializeField] private GameObject greenGem;
        [SerializeField] private GameObject yellowGem;
        [SerializeField] private GameObject redGem;

        private GameObject _originPrefab;
        private bool _isFollowing = false; // 플레이어를 추적 중인지 여부

        public void Initialize(int amount, GameObject originPrefab = null)
        {
            expAmount = amount;
            _originPrefab = originPrefab;
            _isFollowing = false; // 초기화 시 추적 중단
            UpdateVisual(amount);
        }

        private void UpdateVisual(int amount)
        {
            if (blueGem) blueGem.SetActive(false);
            if (greenGem) greenGem.SetActive(false);
            if (yellowGem) yellowGem.SetActive(false);
            if (redGem) redGem.SetActive(false);

            GameObject target = null;
            if (amount < 20) target = blueGem;
            else if (amount < 50) target = greenGem;
            else if (amount < 100) target = yellowGem;
            else target = redGem;

            if (target != null)
            {
                target.SetActive(true);
                target.transform.localScale = Vector3.one * gemScale;
            }
        }

        private void Update()
        {
            // 1. 회전 로직
            if (visualRoot != null)
            {
                visualRoot.Rotate(Vector3.up * (rotationSpeed * Time.deltaTime), Space.World);
            }

            // 2. 자석 로직 (신규 PlayerController 참조)
            if (PlayerController.Instance == null) return;

            float distanceToPlayer = Vector3.Distance(transform.position, PlayerController.Instance.transform.position);

            // 한 번 범위 안에 들어오거나, 이미 추적 중이라면 플레이어에게 이동
            if (distanceToPlayer <= magnetDistance)
            {
                _isFollowing = true;
            }

            if (_isFollowing)
            {
                // 플레이어의 위치(발판 기준 높이 수정: 1.0f -> 0.2f)로 이동
                Vector3 targetPos = PlayerController.Instance.transform.position + Vector3.up * 0.2f;
                transform.position = Vector3.MoveTowards(transform.position, targetPos, moveSpeed * Time.deltaTime);
                
                // 추적 중에는 속도가 점점 빨라지게 함 (가속도 효과)
                moveSpeed += Time.deltaTime * 15f;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player"))
            {
                // 플레이어의 경험치를 실제로 올려줍니다.
                if (PlayerController.Instance != null)
                {
                    PlayerController.Instance.AddExp(expAmount);
                }

                // 풀로 반납
                if (_originPrefab != null)
                    PoolManager.Instance.Release(_originPrefab, gameObject);
                else
                    gameObject.SetActive(false);
            }
        }
    }
}