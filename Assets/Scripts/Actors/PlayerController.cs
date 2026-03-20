/**
 * @file PlayerController.cs
 * @purpose 플레이어 캐릭터의 물리적 이동 및 위치 정보를 제공합니다.
 */

using UnityEngine;

namespace ProjectCap.Actors
{
    public class PlayerController : MonoBehaviour
    {
        // "나(플레이어)는 게임에 하나뿐이야!" 라고 등록하는 곳 (다른 애들이 나를 찾기 쉽게)
        public static PlayerController Instance { get; private set; }

        [Header("이동 설정")]
        public float moveSpeed = 5f; // 움직이는 속도

        private void Awake()
        {
            // 게임이 시작되자마자 나를 등록함
            Instance = this;
        }

        private void Update()
        {
            // 나중에 여기에 우리가 직접 조작하는 코드를 넣을 거예요!
        }
    }
}
