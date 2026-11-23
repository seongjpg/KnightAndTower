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
| 6. 사운드 설정 | 임시 효과음 19개 합성, 효과음별 SoundCue 생성, 적·보스·타워·기사에 연결, 프로젝트의 오디오 믹서를 그룹 이름으로 자동 연결 | 처음 1회, 믹서를 만든 뒤 1회 더 |
| 7. 설정창 추가 | 지금 열린 씬에 설정·일시정지 창을 놓는다(2·3번으로 새로 배치한 씬에는 자동으로 들어감) | 기존 씬에 1회 |
| 8. 한글 폰트(TextMeshPro) 설정 | TMP 기본 리소스(셰이더·설정)를 가져오고 한글 폰트가 있는지 확인 | 처음 1회 |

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
| Shift+0 | (디버그) 0번 웨이브로: 필드의 적을 치우고 자동 스폰 없이 대기. WaveManager의 Start From Wave를 0으로 두면 처음부터 0번 웨이브 |
| Shift+1~4 | (디버그, 0번 웨이브에서만) 마우스 위치에 고블린 / 늑대 / 해골 궁수 / 오크 방패병 소환. 슬롯은 DebugMonsterSpawner에서 변경 |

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

## 설정창 (일시정지)

플레이 중 **우측 상단 "설정" 버튼** 또는 **ESC**로 엽니다. 열려 있는 동안 게임이 멈추고, 바꾼 값은 바로 반영되며 창을 닫을 때 저장됩니다(다음 실행에도 유지).

| 묶음 | 항목 | 내용 |
| --- | --- | --- |
| 사운드 | 전체 볼륨 / 효과음 / 배경음 | 믹서의 `MasterVolume`·`SfxVolume`·`BgmVolume`. 믹서에 파라미터가 없으면 코드 볼륨으로 대신 조절 |
| 사운드 | 음소거 | 모든 소리 끔 |
| 전투 표시 | 몬스터 공격 예고 | 기본(몬스터별) / 진하게 / 옅게 / 끔. 보스 예고는 항상 표시 |
| 전투 표시 | 머리 위 체력바 | 기본(기사·타워 항상, 몬스터 피해 시) / 항상 / 피해 시 / 끔 |
| 전투 표시 | 어그로 표시 | 적 머리 위 어그로 게이지와 도발(!) 아이콘 |
| 진행 | 기본값 / 재시작 / 게임 종료 / 계속하기 | 재시작은 현재 씬을 처음부터 |

- **일시정지는 `GamePause` 하나로 관리:** 여러 곳이 동시에 멈출 수 있습니다. 레벨업 카드 선택을 만들 때 `GamePause.Push(this)` / `GamePause.Pop(this)`만 쓰면 설정창과 겹쳐도 꼬이지 않습니다(둘 다 닫혀야 재개).
- 멈춘 동안에는 기사 입력을 받지 않고, 효과음도 일시정지됩니다. 설정 버튼 클릭이 기본 공격으로 새지 않게 막아 두었습니다.
- 다른 창이 ESC를 써야 하면 `SettingsMenu.EscapeBlocked = true`로 잠시 막습니다.
- 설정 값은 코드에서 `GameSettings.MasterVolume`, `GameSettings.MobTelegraph` 등으로 읽고 쓸 수 있고, 바뀌면 `GameSettings.Changed` 이벤트가 나갑니다.
- UI는 코드로 만들어집니다(`UiFactory`). 나중에 디자인된 UI로 바꿔도 `GameSettings`·`GamePause`는 그대로 씁니다.

### 글꼴 (TextMeshPro)

HUD와 설정창의 글자는 TextMeshPro로 그려서 크기를 키워도 선명합니다.

- 폰트: `KnightTower/Resources/Fonts/NanumGothic.ttf`(나눔고딕, SIL 오픈 폰트 라이선스 1.1, 같은 폴더의 `NanumGothic_OFL.txt`). 게임에 포함해 배포할 수 있습니다.
- 실행 중 이 TTF로 TextMeshPro 동적 폰트를 만들어, 화면에 나오는 글자만 그때그때 생성합니다(한글 전체를 미리 굽지 않음).
- **다른 폰트로 바꾸기:** 같은 경로의 TTF를 교체하거나, 직접 만든 TMP 폰트 에셋을 `Resources/Fonts/UIFont`라는 이름으로 넣으면 그게 우선 쓰입니다. 코드는 그대로입니다. 픽셀 아트 분위기를 맞추려면 도트 한글 폰트(OFL 라이선스인 갈무리 등)도 고려할 만합니다.
- 처음 한 번 **8번 메뉴**로 TMP 기본 리소스를 가져와야 글자가 보입니다.
- 배경음(BGM) 그룹은 아직 믹서에 없어서, 배경음 슬라이더는 BGM이 생기면 동작합니다.

## 사운드

공격할 때 소리가 나고, 오디오 믹서에서 그룹별로 나눠 조절합니다.

### 설정 순서

1. **6번 메뉴**를 실행합니다. `Assets/KnightTower/Audio/`에 임시 효과음(`Placeholder/*.wav`)과 효과음별 SoundCue(`Cues/Sfx_*.asset`)가 생기고, 적 데이터·보스 패턴·타워·씬의 기사에 연결됩니다. 이 상태로도 소리는 바로 납니다(믹서 없이 출력).
2. 오디오 믹서를 만듭니다. 유니티는 코드로 믹서를 만들 수 없어서 이것만 직접 합니다.
   - Project 창에서 우클릭 > Create > **Audio Mixer**, 이름은 자유(예: `GameMixer`)
   - 현재 구성:

     ```
     Master
     ├─ Sfx
     │  ├─ Knight    ← 기사 스킬 6종
     │  ├─ Monster   ← 고블린·늑대·궁수·오크
     │  └─ Boss      ← 철갑 오우거 공격, 내려찍기·돌진·포효
     └─ Setting      ← 설정·UI 소리
     ```

   - 그룹은 이름으로 찾습니다(대소문자 무관, 한글 몬스터/기사/보스/설정도 인식). 전용 그룹이 없는 소리는 **Sfx**로 갑니다. 지금은 Tower 그룹이 없어서 타워 소리가 Sfx로 나갑니다. 타워만 따로 조절하고 싶으면 Sfx 아래에 Tower 그룹을 추가하고 6번 메뉴를 다시 실행하면 됩니다.
   - 볼륨 슬라이더를 쓸 거라면 각 그룹 Inspector의 Volume을 우클릭 > Expose하고, Exposed Parameters에서 이름을 `MasterVolume`, `SfxVolume`, `KnightVolume`, `MonsterVolume`, `BossVolume`, `SettingVolume`으로 바꿉니다.
3. **6번 메뉴를 한 번 더** 실행하면 믹서와 그룹이 `KnightTower/Resources/SoundSettings`에 자동 연결됩니다.

### 효과음 목록

| 구분 | 항목 | 연결 위치 | 재생 시점 |
| --- | --- | --- | --- |
| 몬스터 | 고블린 / 늑대 / 오크 방패병 | 각 EnemyData의 Attack Sound | 예고가 끝나고 타격하는 순간 |
| 보스 | 철갑 오우거 기본 공격 | EnemyData의 Attack Sound | 예고가 끝나고 타격하는 순간 |
| 몬스터 | 스켈레톤 궁수 | EnemyData의 Attack Sound | 화살을 쏘는 순간 |
| 보스 | 내려찍기 / 돌진 / 분노의 포효 | 보스 패턴 에셋의 Impact Sound | 내려찍는 순간 / 돌진 출발 / 포효 |
| 기사 | 기본 공격, 방패 들기, 찍기, 강화 찍기, 랜스 어택, 강화 랜스 어택 | 기사의 PlayerAudio 컴포넌트 | 각 스킬을 쓰는 순간 |
| 타워 | 타워 공격 | `Audio/TowerSounds`의 Attack | 화살 발사 |
| 타워 | 원거리 광역 / 레이저 / 단일 고출력 / 범위(주변 반경) | `Audio/TowerSounds`의 특수능력 칸 | 타워 특수능력(Q) 구현 시 연결 필요 |

- 적에게는 예고 시작 때 나는 Windup Sound, 보스 패턴에는 시작 때 나는 Start Sound 칸도 있습니다(비워 두면 안 남).
- **진짜 음원으로 바꿀 때:** `Cues/Sfx_*.asset`의 Clips에 넣기만 하면 됩니다. 여러 개 넣으면 무작위로 골라 재생합니다.
- **볼륨·피치:** Cue마다 볼륨, 볼륨 랜덤, 피치 범위를 조절합니다. 그룹 전체는 믹서에서 조절합니다.
- **몰림 방지:** 고블린 20마리가 동시에 때려도 Cue별 최소 간격(Min Interval)과 최대 동시 재생 수(Max Voices)로 걸러집니다. 전체 동시 재생은 24개(SoundSettings의 Voice Count)입니다.
- 화면 왼쪽에서 난 소리는 왼쪽, 오른쪽은 오른쪽으로 살짝 치우쳐 들립니다(SoundSettings의 Pan Amount).
- **설정 화면 슬라이더:** `SoundVolume.SetMaster(0~1)`, `SoundVolume.SetSfx(0~1)`, `SoundVolume.Set(SoundGroup.Boss, 0~1)` 등.
- **그룹은 Cue의 Group 칸으로 정합니다:** Monster, Boss, Knight, Tower, UI(=Setting), Bgm.
- **타워 특수능력 구현 시:** 발동하는 곳에서 `sounds.PlaySpecial(TowerSpecialType.Laser, 위치)`처럼 부르면 됩니다.
- **새 몬스터·패턴:** 데이터 에셋의 사운드 칸에 Cue만 넣으면 됩니다. 코드 수정은 없습니다.
- **코드에서 직접 재생:** `cue.PlayAt(위치)`(Cue가 비어 있어도 에러 없음).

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
  Audio/          SoundCue, SoundSettings, SoundPlayer·SoundVolume, TowerSoundSet
  Common/         GamePause(일시정지), GameSettings(저장되는 설정), ITargetable, IDamageable, DamageInfo, BattleTargets, Health, PrefabPool, PooledObject, RuntimeSprites
    Combat/       AttackShape, AttackRunner, AttackFx, AttackVisual, AttackVisualSettings, ShapeMesh
  Enemy/
    Core/         EnemyData(SO), EnemyController(상태머신), EnemyRegistry, EnemyEvents, IEnemyModule
    Modules/      AggroModule, MovementModule, StatusModule, EnemyView
    Attacks/      AttackBehaviour(SO), MeleeAttack, RangedAttack, Projectile
    Boss/         BossPatternModule, BossPattern(SO), SlamPattern, ChargePattern, RoarPattern
    Spawn/        WaveData(SO), EnemySpawner, WaveManager
  UI/             WorldHealthBar, BattleHUD, SettingsMenu(설정·일시정지 창), UiFactory, UiFont(TMP 한글 폰트)
  Test/           DummyTower, TowerContactDamage, DebugKnight, DebugInput   ← 임시
  Players/        PlayerController 등 기사(동료 작업) + PlayerAudio(기사 사운드)
  Editor/         KnightTowerSetup (에셋·씬 자동 생성 메뉴 1~5), KnightTowerSoundSetup (6번 사운드 메뉴), KnightTowerUiSetup (7번 설정창, 8번 폰트 메뉴)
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
| 2026-11-18 | 플레이어(동료 작업) 병합. 테스트 키를 PlayerDebugTester로 통합 |
| 2026-11-22 | 사운드: SoundCue·믹서 그룹(몬스터/기사/타워), 공격 사운드 19종 임시 효과음, 6번 메뉴 |
| 2026-11-22 | 믹서 구성 반영: Boss 그룹 추가(오우거·보스 패턴), 전용 그룹이 없으면 Sfx로, Setting 그룹 인식 |
| 2026-11-22 | 설정·일시정지 창(사운드, 전투 표시), 설정 저장, 공용 일시정지(GamePause), 7번 메뉴 |
| 2026-11-22 | UI 글자를 TextMeshPro로 교체(나눔고딕 동적 SDF), 8번 메뉴 |
| 2026-11-23 | 기사 걸음 소리(PlayerAudio, Knight_Footstep). 믹서에 없는 볼륨 파라미터는 한 번만 경고 |
| 2026-11-23 | 디버그 0번 웨이브 + Shift+1~4 몬스터 소환(DebugMonsterSpawner, 에디터·개발 빌드에서 자동 부착) |
