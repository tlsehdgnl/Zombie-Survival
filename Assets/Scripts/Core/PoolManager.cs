/**
 * @file PoolManager.cs
 * @purpose 대규모 전투에서 발생하는 수천 개의 객체(적, 탄환)를 재사용하여 렉을 방지하는 시스템입니다.
 * @responsibility
 * - Instantiate/Destroy 대신 활성화/비활성화 방식으로 객체 관리
 * - 프리팹별 전용 풀 생성 및 관리
 * - 필요 시 동적 확장 기능 제공
 */

using UnityEngine;

namespace ProjectCap.Core
{
    public class PoolManager : MonoBehaviour
    {
        // TODO: Dictionary를 활용한 프리팹 풀 관리 로직 구현 예정
        // TODO: Get(프리팹), Return(객체) 메서드 정의 예정
    }
}
