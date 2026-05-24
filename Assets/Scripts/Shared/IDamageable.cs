/**
 * @file IDamageable.cs
 * @purpose 공격을 받을 수 있는 대상(플레이어, 적 등)의 공통 규격을 정의합니다.
 * @responsibility
 * - 공격 시스템이 타겟을 식별하고 피해를 입힐 수 있는 단일 통로 제공
 */

namespace ProjectCap.Utils
{
    public interface IDamageable
    {
        // TODO: 데미지 수치를 전달받는 TakeDamage 메서드 정의
        void TakeDamage(float amount, bool isCritical = false);
    }
}
