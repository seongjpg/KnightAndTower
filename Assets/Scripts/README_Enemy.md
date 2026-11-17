# 나이트 앤 타워 — 적·전투 시스템

적, 보스, 웨이브, 공격 범위 예고·모션, 체력 UI까지 들어 있는 스크립트입니다. 기준은 Unity 2021.3 이상(2D)이고, 구/신 입력 시스템 둘 다 동작합니다. Unity UI 패키지(com.unity.ugui)가 필요합니다.

- 적 시스템 기획서: https://claude.ai/artifact/MXnZkoLmumRX3oJrmoQgcp
- 공격 범위 예고·모션 기획서: https://claude.ai/artifact/MXMfsfQ8SrH7gKgANckdCu

## 처음 설정

메뉴는 모두 **Tools > Knight and Tower**에 있습니다.

| 메뉴 | 하는 일 | 언제 |
| --- | --- | --- |
| 1. 적 데이터·프리팹·웨이브 생성 | `Assets/KnightTower/` 아래에 적 5종 데이터·프리팹, 보스 패턴 3종, 웨이브 10개, 예고용 프리팹·설정, 플레이스홀더 스프라이트를 만든다. 이미 있는 에셋은 건너뜀 | 맨 처음 1회 |
| 1-1. 기획서 수치로 덮어쓰기 | 1번과 같지만 기존 에셋을 기본값으로 다시 만든다. 직접 바꾼 수치가 사라진다 | 초기화하고 싶을 때 |
| 2. 현재 씬에 테스트 환경 배치 | 카메라, 더미 타워, 디버그 기사, 스포너, 웨이브 매니저, 체력 UI를 배치. 1웨이브부터 시작 | 빈 씬에서 |
| 3. 보스 테스트 환경 배치 | 2번과 같고 10웨이브(보스)부터 시작 | 보스만 볼 때 |
| 4. 공격 예고·모션 적용 | 예고용 프리팹과 `Resources/AttackVisualSettings`를 만들고, 기존 적 데이터에 예고 수치만 넣는다(다른 수치 유지). 보스 내려찍기가 부채꼴로 저장돼 있으면 원형으로 되돌린다 | 1번을 예고 기능 추가 전에 실행했다면 1회 |
| 5. 체력 UI 추가 | 적 프리팹과 지금 열린 씬의 타워·기사에 머리 위 체력바, 씬에 HUD를 붙인다. 4번과 같은 내려찍기 복원도 한다 | 체력 UI 추가 전에 만든 씬이라면 1회 |

새로 시작한다면 **1번 → 2번(또는 3번) → 플레이**면 끝입니다.

## 테스트 조작

`DebugKnight`는 적 시스템 검증용 임시 기사입니다. 진짜 플레이어가 생기면 지웁니다.

| 입력 | 동작 |
| --- | --- |
| WASD | 이동 (4타일/초, 방패 중 절반) |
| 좌클릭 | 기본 공격: 1.7타일 안 가장 가까운 적, 어그로 +30 |
| 우클릭 유지 | 방패: 받는 피해 50%↓, 드는 순간 반경 3 어그로 +100, 최대 5초, 쿨 5초 |
| E | 찍기: 반경 2, 어그로 +50, 기절 1초 |
| Shift | 랜스 어택: 마우스 방향 직선 4타일, 어그로 +50 |
| N | (디버그) 진행 중인 웨이브를 건너뛰고 다음 웨이브 시작. 남은 적은 보상 없이 사라짐 |
| B | (디버그) 보스 웨이브(10)로 바로 이동 |
| J | (디버그) 보스 최대 HP의 10% 피해. 5번 → 50% 포효, 8번 → 25% 포효 |
| T | (디버그) 모든 적 2초 기절 |

디버그 키(N, B, J, T)는 기사가 죽은 뒤에도 동작합니다.

### 화면에서 보이는 것

| 표시 | 뜻 |
| --- | --- |
| 적 머리 위 주황 바 | 어그로 게이지 |
| 노란 `!` | 지금 기사를 노리는 중 |
| 하늘색 점 | 기절 |
| 바닥의 빨간 범위(차오름) | 적 공격 예고. 다 차는 순간 판정 |
| 파란 휘두르기·충격파·찌르기 | 기사 공격 |
| 적 머리 위 노란 점 | 타워가 공격 중인 적 |
| 머리 위 체력바 | 기사·타워는 항상, 잡몹은 피해를 입었을 때만 |
| 화면 상단 | 타워 HP(크게), 보스가 있으면 그 아래 보스 HP |
| 화면 좌하단 / 좌상단 | 기사 HP / 웨이브 번호와 남은 적 |

### 보스 테스트

- 새 씬은 3번 메뉴, 기존 씬은 WaveManager의 **Start From Wave**를 10으로 바꾸거나 플레이 중 **B**를 누릅니다.
- 콘솔에 `[Boss] 내려찍기 시작 (타겟: 기사, HP 80%)`처럼 패턴 시작과 중단이 찍힙니다. 보스 프리팹의 BossPatternModule에서 Log Patterns로 끌 수 있습니다.
- 기사가 가까이(2.5타일 안) 있으면 내려찍기, 4타일 이상 떨어지면 돌진입니다. 도발 중이면 기사 쪽으로, 아니면 타워 쪽으로 돌진합니다. 돌진 중 E나 T로 기절시키면 끊깁니다.

## 공격 범위 예고·모션

공격은 **예고 → 타격 → 후딜** 3단계입니다. 예고 동안 바닥에 범위가 뜨고 안쪽이 차오르며, 끝나는 순간 그 범위 안에 있는 대상만 맞습니다. 예고 표시와 판정이 같은 `AttackShape`를 써서 보이는 범위와 맞는 범위가 같습니다.

| 대상 | 범위 | 예고 | 표시 |
| --- | --- | --- | --- |
| 고블린 | 전방 부채꼴 90° | 0.4초 | 옅게 |
| 늑대 | 전방 부채꼴 90° | 0.25초 | 옅게 |
| 오크 방패병 | 전방 부채꼴 90° | 0.4초 | 진하게 |
| 스켈레톤 궁수 | 조준선(직선) → 그 방향으로 화살 | 0.5초 | 진하게 |
| 철갑 오우거 기본 공격 | 전방 부채꼴 100° | 0.5초 | 진하게 |
| 보스 내려찍기 | 보스 앞 1.5타일 지점 중심, 반경 2 원 | 1초 | 진하게 |
| 보스 돌진 | 경로 띠 | 0.8초 | 진하게 |
| 기사 기본 공격·E·Shift·방패 | 휘두르기 / 충격파 / 찌르기 / 도발 파동 | 없음(즉시) | 파랑 |
| 타워 | 공격 중인 적 머리 위 노란 표식, 맞을 때 번쩍 | 없음 | 파랑 |

- 범위, 예고 시간, 표시 강도는 각 EnemyData의 **공격 예고·모션** 항목에서 바꿉니다.
- 색, 투명도, 이펙트 시간은 `KnightTower/Resources/AttackVisualSettings`에서 바꿉니다.
- 기절하면 예고 중인 공격은 취소됩니다(나가지 않음).
- 근접 적은 범위 판정이라 타워와 기사가 둘 다 범위 안이면 둘 다 맞습니다.
- 새 공격에 붙일 때는 예고가 있으면 `AttackRunner.Begin(모양, 위치, 방향, 예고, 후딜, 팀, 강도, 이펙트여부, 타격콜백)`, 즉시 공격이면 `AttackFx.PlayStrike(...)`를 씁니다.
- 범위가 안 보이거나 분홍색이면 예고용 셰이더(`Sprites/Default`)가 렌더 파이프라인과 안 맞는 것입니다.

## 체력 UI

| 위치 | 내용 |
| --- | --- |
| 화면 중앙 상단 | 타워 HP (크게, 숫자 포함) |
| 그 아래 | 보스 HP (보스가 있을 때만, 이름 표시) |
| 화면 좌하단 | 기사 HP |
| 화면 좌상단 | 웨이브 번호 / 남은 적 |
| 머리 위 | 기사·타워는 항상, 잡몹은 피해를 입었을 때만. 보스는 상단 바로 대신 |

- 체력이 줄면 줄어든 만큼 흰 잔상이 잠깐 남았다 따라 내려옵니다.
- `WorldHealthBar`(머리 위)는 Health가 있는 어떤 오브젝트에도 붙일 수 있습니다.
- `BattleHUD`는 빈 오브젝트에 붙이면 Canvas를 알아서 만듭니다. 한글은 OS 폰트(윈도우 맑은 고딕)를 씁니다.

## 구조

```
Scripts/
  Common/         ITargetable, IDamageable, DamageInfo, BattleTargets, Health, PrefabPool, PooledObject, RuntimeSprites
    Combat/       AttackShape, AttackRunner, AttackFx, AttackVisual, AttackVisualSettings, ShapeMesh
  Enemy/
    Core/         EnemyData(SO), EnemyController(상태머신), EnemyRegistry, EnemyEvents, IEnemyModule
    Modules/      AggroModule, MovementModule, StatusModule, EnemyView
    Attacks/      AttackBehaviour(SO), MeleeAttack, RangedAttack, Projectile
    Boss/         BossPatternModule, BossPattern(SO), SlamPattern, ChargePattern, RoarPattern
    Spawn/        WaveData(SO), EnemySpawner, WaveManager
  UI/             WorldHealthBar, BattleHUD
  Test/           DummyTower, TowerContactDamage, DebugKnight, DebugInput   ← 임시
  Editor/         KnightTowerSetup (에셋·씬 자동 생성 메뉴)
```

- **새 일반 몹:** EnemyData 에셋 하나를 만들고, 기존 적 프리팹을 복제해 `EnemyController.data`만 바꾸면 됩니다. 코드 수정은 없습니다.
- **새 공격 방식:** `AttackBehaviour`를 상속한 SO 하나(`Strike`만 구현).
- **새 보스 패턴:** `BossPattern`을 상속한 SO 하나를 보스 프리팹의 `BossPatternModule` 목록에 추가.
- **외부 연결:** `EnemyEvents.Died`(경험치·재화), `EnemyEvents.Spawned`, `EnemyEvents.TauntChanged`, `WaveManager.WaveStarted / WaveCleared / Victory`.

## 진짜 타워·플레이어로 바꿀 때

적은 `BattleTargets.Tower / Player`만 봅니다. 진짜 타워와 기사 스크립트가 아래 세 가지만 하면 그대로 붙습니다.

1. `ITargetable` 구현 (Position, Radius, IsAlive, Kind, Damageable)
2. `OnEnable`에서 `BattleTargets.RegisterTower(this)` / `RegisterPlayer(this)`, `OnDisable`에서 `Unregister(this)`
3. `Health` 컴포넌트 사용 (방패는 `health.damageTakenMultiplier = 0.5f`)

플레이어 스킬은 `enemy.Health.TakeDamage(DamageInfo.FromPlayer(gameObject, 피해, 어그로 × 어그로배율, 기절초, 넉백))` 하나로 끝납니다. 피해 없는 도발은 `enemy.AddAggro(100 × 배율)`입니다. 체력 UI와 HUD는 `Health`만 보므로 따로 연결할 것이 없습니다.

## 기획서 대비 결정 사항

| 항목 | 구현 |
| --- | --- |
| 어그로 | 확률식. 0.5초마다(그리고 어그로를 받는 즉시) `게이지/최대치` 확률로 기사를 타겟. 최대치면 100%, 0이면 타워. 주기는 `AggroModule.rollInterval` |
| 게이지 감소 | 마지막 획득 2초 후 초당 -10 |
| 오크 방패병 어그로 배율 | 1.0 (기획서 결정) |
| 근접 공격 | 사거리 1타일, 간격 1초(예고 시작부터), 예고 0.4초 |
| 궁수 화살 | 조준 방향 고정, 직선, 유도 없음. 방패로 막는 기능은 보류 |
| 기사 E·Shift | 예고 없이 즉시 발동 (기획서 결정) |
| 타워 타게팅 | 가장 가까운 적을 처치할 때까지 고정 |
| 타워 접촉 피해 (추천) | 타워 가장자리 1타일, 0.5초마다 타워 공격력 20% (공격력 25 기준 초당 10) |
| 보스 (추천) | 공격력 40, 이동 1.2, 기본 공격 있음(1.5타일, 1.5초, 예고 0.5초) |
| 내려찍기 (추천) | 가장자리 2.5타일 안일 때, 보스 앞 1.5 지점 중심 반경 2 원, 예고 1초, 공격력 200%, 쿨 8초 |
| 돌진 (추천) | 4타일 이상일 때, 예고 0.8초, 10타일/초로 8타일, 공격력 150%, 타워에 부딪히면 멈춤, 기절에 끊김, 쿨 12초 |
| 분노의 포효 | HP 50%/25%, 모든 적 어그로 초기화 + 고블린 8마리 |
| 보스 보상 (추천) | 경험치 300, 재화 100 |

수치는 전부 에셋(인스펙터)에서 바꿀 수 있습니다.

## 변경 기록

| 날짜 | 내용 |
| --- | --- |
| 2026-11-17 | 적 시스템 첫 구현(일반 몹 4종, 보스, 웨이브 10개, 자동 생성 메뉴, 테스트 씬) |
| 2026-11-17 | 보스 바로 테스트: 3번 메뉴, B·J 키, Start From Wave, 패턴 로그 |
| 2026-11-18 | 공격 범위 예고·모션(예고 → 타격 → 후딜), 4번 메뉴, 타워 타겟 고정·표식 |
| 2026-11-18 | 보스 내려찍기를 원래 원형 판정으로 복원 |
| 2026-11-18 | 체력 UI(머리 위 체력바, HUD), 5번 메뉴 |
| 2026-11-18 | N 키 수정: 진행 중인 웨이브도 건너뛰도록. 디버그 키가 기사 사망 후에도 동작 |
