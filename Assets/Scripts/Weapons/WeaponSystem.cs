/**
 * @file WeaponSystem.cs
 * @purpose 플레이어가 장착한 모든 무기의 공격 주기를 관리하는 메인 시스템입니다.
 * @responsibility
 * - 장착된 무기들의 개별 쿨타임 추적
 * - 타겟팅 시스템을 통해 최적의 공격 대상 선별
 * - 공격 시점에 맞춰 투사체 또는 공격 범위 생성 요청
 */

using UnityEngine;

namespace ProjectCap.Weapons
{
    public class WeaponSystem : MonoBehaviour
    {
        // TODO: 장착된 무기 목록 관리
        // TODO: 무기별 공격 타이머 로직 (UpdateManager 연동 고려)
    }
}
