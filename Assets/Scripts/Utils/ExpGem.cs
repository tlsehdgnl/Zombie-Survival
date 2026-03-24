/**
 * @file ExpGem.cs
 * @purpose 플레이어가 먹으면 경험치를 올려주는 아이템입니다.
 * @responsibility
 * - 플레이어가 근처에 오면 자석처럼 끌려오기 (추후 구현)
 * - 충돌 시 플레이어에게 경험치 전달 및 풀로 반환
 */

using UnityEngine;
using ProjectCap.Core;

namespace ProjectCap.Utils
{
    public class ExpGem : MonoBehaviour
    {
        [SerializeField] private int expAmount = 10;

        public void Initialize(int amount)
        {
            expAmount = amount;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player"))
            {
                // TODO: 플레이어의 경험치 매니저에게 expAmount 전달 예정
                Debug.Log($"[Gem] 경험치 {expAmount} 획득!");
                
                // 보석은 사라짐 (재사용을 위해 비활성화)
                gameObject.SetActive(false);
            }
        }
    }
}
