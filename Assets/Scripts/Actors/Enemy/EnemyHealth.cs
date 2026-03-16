/**
 * @file EnemyHealth.cs
 * @purpose 적 캐릭터의 체력 상태와 데미지 처리를 전담하는 컴포넌트입니다.
 * @responsibility
 * - 데미지 수치 계산 및 사망 판정
 * - 체력 소진 시 PoolManager로 개체 반환 요청
 */

using UnityEngine;
using ProjectCap.Utils;

namespace ProjectCap.Actors.Enemy
{
    public class EnemyHealth : MonoBehaviour, IDamageable
    {
        // TODO: 현재 체력(CurrentHealth) 및 최대 체력 관리
        // TODO: TakeDamage 인터페이스 구현부
    }
}
