# Zombie Survival — 1인칭 3D 호드 서바이벌 (캡스톤 디자인)

> 몰려오는 좀비 떼를 소총으로 쓸어내고, 레벨업마다 증강을 골라 매 판 다른 빌드로 살아남아 마지막 보스를 쓰러뜨리는 1인칭 3D 호드 서바이벌

![타이틀](ReadmeMedia/title.jpg)

▶ **[시연 영상 보기 (2분 30초)](ReadmeMedia/demo.mp4)**

| 항목 | 내용 |
| --- | --- |
| 장르 | 1인칭 3D 호드 서바이벌 · 로그라이트 성장 |
| 플랫폼 · 엔진 | PC (Windows) · Unity URP · C# |
| 형태 | 한림대학교 캡스톤 디자인 3인 팀 프로젝트 (팀명: 김신조) |
| 원본 저장소 | HELLOMIN99/Capstone-Design (비공개) — 이 저장소는 커밋 기록을 그대로 옮긴 사본입니다 |
| 담당 (신동휘) | **팀장 · 전 파트 총괄.** 게임 기획과 구조 설계부터 증강·적·보스·플레이어까지 모든 파트를 총괄하고 직접 작업, 매니저 계층과 웨이브·보스 연출, 최종 통합 |

---

## 1. 조작

![조작](ReadmeMedia/controls.jpg)

| 입력 | 동작 |
| --- | --- |
| WASD | 이동 |
| 마우스 · 좌클릭 | 조준 · 기본 공격 |
| 우클릭 | 보조 공격 |
| Space | 회피 (지형 활용) |
| Shift | 대시 · 달리기 |

체력 위에는 실드가 있어 먼저 피해를 받아 줍니다.

## 2. 게임 루프

```mermaid
flowchart LR
    A["이동 · 조준<br/>WASD · 마우스"] --> B["사격<br/>좌클릭 · 우클릭 보조"]
    B --> C["적 처치<br/>경험치 보석 획득"]
    C --> D["레벨업<br/>증강 3장 중 1장 선택"]
    D --> A
    C --> E{"스테이지 진행"}
    E -->|적 수 · 체력 · 속도 · 공격력 상승| A
    E -->|Final Stage| F["밤 전환 · 보스 등장"]
    F -->|처치| G["게임 클리어"]
    A -->|사망| H["게임 오버 · 재시작"]
```

## 3. 스테이지와 적

![Stage 1 기본 좀비군 · Stage 2 원거리 좀비 추가 · Final Stage 보스](ReadmeMedia/stages.jpg)

| 스테이지 | 구성 |
| --- | --- |
| Stage 1 | 기본 좀비군 등장 |
| Stage 2 | 원거리 좀비 추가 |
| 이후 | 빠른 좀비 · 대형 좀비가 섞여 더 많이, 더 강하게 |
| Final Stage | 밤으로 바뀌고 보스 몬스터 출현 |

| 적 | 특징 |
| --- | --- |
| Normal | 기본 좀비. 무리 지어 몰려옴 |
| FastRunner | 빠르게 달려드는 좀비 |
| Tanker | 느리지만 체력이 높은 대형 좀비 |
| RangedEnemy | 거리를 두고 투사체를 쏘는 좀비 |
| Boss | 최종 보스. 등장 포효 연출과 3가지 공격 패턴 |

![몰려오는 좀비 떼](ReadmeMedia/horde.jpg)

스테이지(웨이브)는 ScriptableObject(`WaveData`)로 정의합니다. 웨이브마다 지속 시간, 등장 적과 등장 확률, 생성 간격과 동시 생성 수, 체력·속도·경험치·공격력 배율을 데이터로 조절할 수 있어 코드 수정 없이 난이도를 맞출 수 있습니다.

## 4. 성장: 경험치와 증강

![등급별 경험치 보석](ReadmeMedia/exp-gems.jpg)

적을 처치하면 경험치 보석이 떨어집니다. 보석은 **파랑 < 초록 < 주황 < 빨강** 순으로 경험치가 커서, 강한 적을 잡을수록 빨리 성장합니다.

![증강 3장 중 1장 선택](ReadmeMedia/augment.jpg)

레벨업하면 증강 풀에서 무작위 3장이 나오고 1장을 고릅니다. 증강은 10종입니다.

| 분류 | 증강 |
| --- | --- |
| 화력 | 공격력, 연사 속도, 관통 탄환 |
| 치명타 | 치명타 확률, 치명타 배수 |
| 생존 | 최대 체력, 실드, 방어력, 체력 회복 |
| 기동 | 이동 속도 |

같은 판에서도 관통으로 떼를 뚫을지, 치명타로 보스를 녹일지, 실드로 버틸지 선택이 갈립니다.

## 5. 보스전

![낮에서 밤으로 바뀌고 보스가 등장](ReadmeMedia/night-transition.jpg)

![보스 등장 연출](ReadmeMedia/boss-intro.gif)

1. Final Stage에 들어서면 환경이 **낮에서 밤으로** 서서히 바뀝니다.
2. 플레이어를 보스 전장으로 옮기고 잠시 조작을 잠급니다.
3. 보스가 플레이어를 바라보고 포효합니다. 포효는 거리와 상관없이 크게 들리도록 2D 사운드로 재생합니다.
4. 포효가 끝나면 조작이 풀리고 추격이 시작됩니다. 보스 체력바가 화면에 표시됩니다.

![보스 패턴 1 잽 · 패턴 2 점프 공격 · 패턴 3 헤비 어택](ReadmeMedia/boss-patterns.jpg)

| 패턴 | 내용 |
| --- | --- |
| 1. 잽 | 기본 공격 |
| 2. 점프 공격 | 체력 50% 이하에서 10~25m 거리일 때 도약해 광역 피해. 도약 순간의 플레이어 위치로 착지점을 고정해, 움직이면 피할 수 있음 |
| 3. 헤비 어택 | 강공격 |

![게임 오버 · 게임 클리어](ReadmeMedia/result.jpg)

## 6. 기술 설계 — 많은 적을 버티는 구조

| 설계 | 내용 | 이유 |
| --- | --- | --- |
| UpdateManager | 적·발사체가 각자 `Update()`를 쓰지 않고, `IUpdatable`로 등록해 한 루프에서 일괄 호출 | 수백 마리의 개별 Update 호출 오버헤드 제거 |
| PoolManager | 적, 총알, 경험치 보석, 데미지 텍스트를 미리 만들어 재사용 | 대량 생성·파괴로 인한 GC 끊김 방지 |
| ScriptableObject 데이터 | 무기(`WeaponData`), 적(`EnemyData`), 웨이브(`WaveData`) | 수치 조정을 데이터로 분리, 파트별 동시 작업 |
| 인터페이스 | `IDamageable`로 피해 처리 통일 | 파트 간 직접 참조를 줄여 결합도 낮춤 |
| 스폰 위치 보정 | 하늘에서 아래로 레이캐스트로 지면을 찾고, NavMesh 위가 아니면 생성 취소 | 옥상·낭떠러지에 적이 끼는 문제 방지 |

```text
Assets/Prefabs/Scripts
├── Managers   GameManager · UpdateManager · PoolManager · UIManager · AudioManager · BGMManager · EnvironmentManager
├── Player     PlayerController · WeaponSystem · TargetingSystem · Bullet · Projectile · CameraFollow
├── Enemy      EnemyBase · EnemyMovement · EnemyHealth · RangedEnemy · Boss · EnemySpawner · WaveData
├── UI         HUD · 레벨업 증강 카드 · 보스 체력바 · 게임오버 · 데미지 텍스트 · 메인 메뉴
└── Shared     IDamageable · ExpGem
```

## 7. 팀과 역할

| 역할 | 담당 |
| --- | --- |
| **신동휘 (팀장)** | 전 파트 총괄과 직접 작업. 게임 기획과 구조 설계, 증강·적·보스·플레이어 전반, 매니저 계층, 웨이브·보스 연출, 낮/밤 환경 전환, 최종 통합 |
| 팀원 | 적 · 좀비 · 보스 · 성장 증강 파트 작업 |
| 팀원 | 플레이어 파트 작업 |

팀장으로서 하나의 C# 파일이 하나의 역할만 맡는다는 원칙, 네이밍 규칙, 파트별 폴더 구조를 정해 세 사람이 충돌 없이 작업할 수 있게 했습니다.

## 8. 실행

Unity Hub에서 프로젝트 폴더를 열고 메인 씬을 실행합니다. 모델과 텍스처는 Git LFS로 관리되므로 `git lfs install` 후 클론해야 합니다.
