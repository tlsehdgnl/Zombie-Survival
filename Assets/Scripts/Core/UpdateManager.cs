/**
 * @file UpdateManager.cs
 * @purpose 수많은 객체가 각각 Update()를 호출할 때 발생하는 오버헤드를 줄이기 위한 중앙 집중식 업데이트 시스템입니다.
 * @responsibility
 * - IUpdatable 인터페이스를 구현한 객체들을 리스트로 관리
 * - 단 하나의 Update() 루프에서 모든 등록된 객체의 로직을 일괄 호출
 */

using UnityEngine;

namespace ProjectCap.Core
{
    public class UpdateManager : MonoBehaviour
    {
        // TODO: 업데이트를 수행할 인터페이스 기반 리스트 관리
        // TODO: 매 프레임 순회하며 등록된 객체들의 업데이트 메서드 실행 예정
    }
}
