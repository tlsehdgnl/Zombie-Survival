/**
 * @file ExpGem.cs
 * @purpose 플레이어가 먹으면 경험치를 올려주는 아이템입니다.
 * @responsibility
 * - 충돌 시 플레이어에게 경험치 전달 및 PoolManager로 반환 (O(1) 최적화)
 * - 자기 자신을 생성한 프리팹 정보를 기억하여 올바른 풀에 반납
 */

using UnityEngine;
using ProjectCap.Core;
using ProjectCap.Actors;

namespace ProjectCap.Utils
{
    public class ExpGem : MonoBehaviour
    {
        [SerializeField] private int expAmount = 10;
        private GameObject _originPrefab;

        public void Initialize(int amount, GameObject originPrefab = null)
        {
            expAmount = amount;
            _originPrefab = originPrefab;   
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player"))
            {
                // TODO: 플레이어의 경험치 매니저에게 expAmount 전달 예정 (김종헌 님 파트 연동 필요)
                // if (TestPlayerMovement.Instance != null) TestPlayerMovement.Instance.AddExp(expAmount);
                
                // Debug.Log($"[Gem] 경험치 {expAmount} 획득!");
                
                // 최적화된 풀 반납
                if (_originPrefab != null)
                {
                    PoolManager.Instance.Release(_originPrefab, gameObject);
                }
                else
                {
                    // 예외 처리: 프리팹 정보가 없으면 그냥 비활성화
                    gameObject.SetActive(false);
                }
            }
        }
    }
}
