# Gemini CLI Project Instructions: Project "CAPSTONE-DESIGN" (3D Horde Survival)

이 파일은 Gemini CLI가 이 프로젝트를 수행할 때 반드시 준수해야 하는 최상위 지침입니다.

## 1. 핵심 원칙 (Core Principles)
- **단일 책임 원칙 (Single Responsibility Principle)**: 하나의 C# 파일(.cs)은 반드시 하나의 기능 또는 역할만 수행해야 합니다.
- **최적화 우선 (Performance First)**:
  - **No Mono-Update**: 개별 객체(Enemy, Projectile)에서 유니티 기본 `Update()`를 사용하지 않습니다. `UpdateManager`를 통해 중앙에서 일괄 호출합니다.
  - **Interface & Messaging**: 직접적인 참조 대신 인터페이스(`IDamageable` 등)를 사용하여 의존성을 줄이고 성능을 확보합니다.
  - **Data-Driven**: `ScriptableObject`를 적극 활용하여 메모리 낭비를 줄입니다.
- **주석 필수화**: 모든 파일 최상단에 역할 설명 주석을 포함합니다.
- **한국어 우선**: 모든 소통은 한국어로 진행합니다.

## 2. 기술 스택 및 코딩 스타일 (Technical Standards)
- **Engine**: Unity 2022.3 LTS 이상
- **Render Pipeline**: URP (Universal Render Pipeline)
- **Namespace**: `ProjectCap` 네임스페이스를 사용합니다.
- **Naming Convention**:
  - Class/Method: PascalCase
  - Private Variable: _camelCase (with underscore)
  - Public/Serialized Variable: camelCase
- **Structure**: 
  - `Assets/Scripts/Enemy`: 적 로직 및 스패너 (조형민 담당)
  - `Assets/Scripts/Player`: 플레이어 및 무기 시스템 (팀원 김종헌 담당)
  - `Assets/Scripts/Managers`: 게임/오디오/풀링/UI 매니저 (팀원 신동휘 담당)
  - `Assets/Scripts/UI`: UI 화면별 컨트롤러
  - `Assets/Scripts/Shared`: 공용 인터페이스 및 유틸리티
  - `Assets/Prefabs`: 프리팹 (Enemy, Common)
  - `Assets/Data`: ScriptableObject 데이터 (.asset)

## 3. 작업 절차 (Workflow)
1. **계획 우선**: 복잡한 기능을 구현하기 전 반드시 `plan/` 폴더 내에 설계를 업데이트하고 사용자의 승인을 받습니다.
2. **검증 필수**: 코드 변경 후에는 가능한 경우 테스트 케이스를 제안하거나 유니티 에디터에서의 검증 방법을 안내합니다.
3. **단계적 개발**: MVP(최소 기능 제품) 구현을 우선으로 하며, 최적화는 구조가 잡힌 뒤 진행합니다.
