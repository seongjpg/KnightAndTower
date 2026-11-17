# 나이트 앤 타워 — 적(Enemy) 시스템

적 시스템 기획서를 그대로 구현한 스크립트입니다. Unity 2021.3 이상(2D)을 기준으로 했고, 구/신 입력 시스템 둘 다 동작합니다.

## 바로 해보기 (3분)

1. `Assets/Scripts` 폴더째로 프로젝트의 `Assets/` 아래에 복사합니다.
2. 메뉴 **Tools > Knight and Tower > 1. 적 데이터·프리팹·웨이브 생성**을 실행합니다.
   → `Assets/KnightTower/` 아래에 적 5종 데이터, 프리팹, 보스 패턴 3종, 웨이브 10개, 플레이스홀더 스프라이트가 생깁니다.
3. 빈 씬을 열고 **Tools > Knight and Tower > 2. 현재 씬에 테스트 환경 배치**를 실행한 뒤 플레이합니다.

### 테스트 조작 (DebugKnight — 진짜 플레이어가 생기면 삭제)

| 입력 | 동작 |
| --- | --- |
| WASD | 이동 (4타일/초, 방패 중 절반) |
| 좌클릭 | 기본 공격: 1.7타일 안 가장 가까운 적, 어그로 +30 |
| 우클릭 유지 | 방패: 받는 피해 50%↓, 드는 순간 반경 3 어그로 +100, 최대 5초, 쿨 5초 |
| E | 찍기: 반경 2, 어그로 +50, 기절 1초 |
| Shift | 랜스 어택: 마우스 방향 직선 4타일, 어그로 +50 |
| T | (디버그) 모든 적 2초 기절 |
| N | (디버그) 다음 웨이브 |

적 머리 위 주황 바 = 어그로 게이지, 노란 `!` = 지금 플레이어를 노리는 중, 하늘색 점 = 기절.

## 구조

```
Scripts/
  Common/         ITargetable, IDamageable, DamageInfo, BattleTargets, Health, PrefabPool, PooledObject
  Enemy/
    Core/         EnemyData(SO), EnemyController(상태머신), EnemyRegistry, EnemyEvents, IEnemyModule
    Modules/      AggroModule, MovementModule, StatusModule, EnemyView
    Attacks/      AttackBehaviour(SO), MeleeAttack, RangedAttack, Projectile
    Boss/         BossPatternModule, BossPattern(SO), SlamPattern, ChargePattern, RoarPattern
    Spawn/        WaveData(SO), EnemySpawner, WaveManager
  Test/           DummyTower, TowerContactDamage, DebugKnight, DebugInput   ← 임시
  Editor/         KnightTowerSetup (에셋·씬 자동 생성 메뉴)
```

- **새 일반 몹**: EnemyData 에셋 하나 만들고, 기존 적 프리팹을 복제해 `EnemyController.data`만 바꾸면 끝입니다. 코드 수정은 없습니다.
- **새 공격 방식**: `AttackBehaviour`를 상속한 SO 하나.
- **새 보스 패턴**: `BossPattern`을 상속한 SO 하나 → 보스 프리팹의 `BossPatternModule` 목록에 추가.
- **외부 연결**: `EnemyEvents.Died`(경험치·재화), `EnemyEvents.Spawned`, `EnemyEvents.TauntChanged`, `WaveManager.WaveCleared / Victory`.

## 진짜 타워·플레이어로 바꿀 때

적은 `BattleTargets.Tower / Player`만 봅니다. 진짜 타워와 기사 스크립트가 아래 세 가지를 하면 그대로 붙습니다.

1. `ITargetable` 구현 (Position, Radius, IsAlive, Kind, Damageable)
2. `OnEnable`에서 `BattleTargets.RegisterTower(this)` / `RegisterPlayer(this)`, `OnDisable`에서 `Unregister(this)`
3. `Health` 컴포넌트 사용(방패는 `health.damageTakenMultiplier = 0.5f`)

플레이어 스킬은 `enemy.Health.TakeDamage(DamageInfo.FromPlayer(gameObject, 피해, 어그로 × 어그로배율, 기절초, 넉백))` 하나로 끝납니다. 피해 없는 도발은 `enemy.AddAggro(100 × 배율)`입니다.

## 기획서 대비 결정 사항

| 항목 | 구현 |
| --- | --- |
| 어그로 | 확률식. 0.5초마다(그리고 어그로를 받는 즉시) `게이지/최대치` 확률로 플레이어를 타겟. 최대치면 100%, 0이면 타워. 주기는 `AggroModule.rollInterval` |
| 게이지 감소 | 마지막 획득 2초 후 초당 -10 |
| 오크 방패병 어그로 배율 | 1.0 (기획서 결정) |
| 근접 사거리·간격 | 1타일 / 1초 |
| 궁수 화살 | 직선, 유도 없음. 방패로 막는 기능은 보류 |
| 돌진 | 기절에 끊김 (기획서 결정) |
| 타워 접촉 피해 (추천) | 타워 가장자리 1타일, 0.5초마다 타워 공격력 20% → 공격력 25 기준 초당 10 |
| 보스 (추천) | 공격력 40, 이동 1.2, 기본 공격 있음(1.5타일, 1.5초) |
| 내려찍기 (추천) | 가장자리 2.5타일 안일 때, 전방 1.5 지점 반경 2, 예고 1초, 공격력 200%, 쿨 8초 |
| 돌진 (추천) | 4타일 이상일 때, 예고 0.8초, 10타일/초로 8타일, 공격력 150%, 타워에 부딪히면 멈춤, 쿨 12초 |
| 분노의 포효 | HP 50%/25%, 모든 적 어그로 초기화 + 고블린 8마리 |
| 보스 보상 (추천) | 경험치 300, 재화 100 |

수치는 전부 에셋(인스펙터)에서 바꿀 수 있습니다. 메뉴 **1-1**은 에셋을 기획서 기본값으로 되돌립니다(수정한 값은 사라짐).
