# Game Design Document: 3D Horde Survival (Project "Cap")

## 1. 개요 (Project Overview)
- **장르:** 3D 액션 로그라이크 / 불렛 헤븐 (Vampire Survivors-like)
- **플랫폼:** PC (Windows)
- **핵심 재미:** 수많은 적을 한 번에 쓸어버리는 '대규모 전투(Massive Combat)'의 쾌감과 매 판 달라지는 전략적인 성장의 재미.

## 2. 핵심 게임플레이 메커니즘 (Core Gameplay Mechanics)
- **조작:** WASD 이동 (공격은 자동 타겟팅/발사), 마우스 클릭(메뉴 선택)
- **공격 시스템:** 플레이어 주변의 적을 자동으로 감지하여 공격하는 무기 시스템.
- **성장 시스템:**
  - 적 처치 시 경험치 보석 획득 -> 레벨업.
  - 레벨업 시 무기/패시브 아이템 3개 중 1개 선택 (로그라이크 요소).
  - 같은 아이템 획득 시 강화 (최대 레벨 도달 시 '진화' 가능).
- **적(Enemy):** 
  - 몰려오는 일반 적 (Horde).
  - 특정 시간마다 등장하는 정예 적 및 보스.

## 3. 기술적 아키텍처 (Technical Architecture)
- **엔진:** Unity (URP - Universal Render Pipeline 추천)
- **주요 기술:**
  - **ScriptableObjects:** 무기 데이터, 적 스탯, 아이템 정보를 데이터 중심(Data-driven)으로 관리하여 확장성 확보.
  - **Object Pooling:** 대규모 적과 발사체를 효율적으로 관리하기 위한 필수 시스템.
  - **Input System:** 유니티의 New Input System을 사용하여 다양한 입력 장치 대응.
  - **(Optional) ECS/DOTS:** 수천 개의 적을 처리하기 위해 필요 시 부분적 도입 검토.
- **폴더 구조:**
  - `Assets/Scripts/`: Core, Actors, Weapons, UI, Managers
  - `Assets/Prefabs/`: Player, Enemies, Projectiles
  - `Assets/Data/`: ScriptableObjects (Stats, Items)

## 4. 구현 단계 (Implementation Phases)
- **Phase 1: MVP (Minimum Viable Product)**
  - 캐릭터 이동 및 기본 공격 구현.
  - 기본적인 적 스폰 시스템.
  - 레벨업 및 아이템 선택 UI 기초.
- **Phase 2: 시스템 확장**
  - 다양한 무기 및 적 타입 추가.
  - 아이템 조합 및 진화 시스템.
  - 게임 루프 완성 (시작 -> 진행 -> 종료/보상).
- **Phase 3: 폴리싱 및 최적화**
  - 대규모 적 처리를 위한 최적화 (Burst Compiler, Job System 등).
  - 시각 효과(VFX) 및 사운드(SFX) 강화.

## 5. 초기 작업 목록 (Action Items)
- [ ] 유니티 프로젝트 생성 (URP 템플릿).
- [ ] `plan/` 폴더 내에 상세 기능 명세서 작성.
- [ ] 플레이어 캐릭터 프로토타입 제작.
