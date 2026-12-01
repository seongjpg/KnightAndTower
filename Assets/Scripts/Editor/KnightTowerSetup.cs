#if UNITY_EDITOR
using System.IO;
using KnightTower.Data;
using KnightTower.Enemies;
using KnightTower.Items;
using KnightTower.Players;
using KnightTower.Players.Boons;
using KnightTower.Testing;
using KnightTower.Towers;
using KnightTower.Towers.Skills;
using KnightTower.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace KnightTower.EditorTools
{
    /// <summary>
    /// 메뉴: Tools > Knight and Tower
    ///  1. 적 데이터·프리팹·웨이브 생성 — 기획서 수치로 에셋 일괄 생성(이미 있으면 건너뜀)
    ///  1-1. 기획서 수치로 덮어쓰기 — 수치와 프리팹을 기본값으로 다시 생성
    ///  2. 현재 씬에 테스트 환경 배치 — 타워(TowerController)·기사(PlayerController)·스포너·웨이브 매니저·체력 UI·인게임 매니저·HUD(6번)
    ///  3. 보스 테스트 환경 배치 — 2번과 같고 10웨이브부터
    ///  4. 공격 예고·모션 적용 — 예고 프리팹·설정 생성 + 기존 적 데이터에 예고 수치만 기입
    ///  5. 체력 UI 추가 — 적 프리팹·현재 씬의 타워/기사에 머리 위 체력바, 씬에 HUD
    ///  6. 사운드 설정 — KnightTowerSoundSetup.cs (임시 효과음, Cue, 믹서 연결)
    ///  6. 인게임 매니저·HUD 배치 — IngameUISetup.cs (GameManager·UpgradeManager·HUD·강화 카드 팝업)
    ///  7. 설정창 추가 — KnightTowerUiSetup.cs (설정·일시정지 창)
    /// 플레이스홀더 스프라이트(원/사각, 64px = 1타일)도 함께 만든다.
    /// </summary>
    public static class KnightTowerSetup
    {
        const string Root = "Assets/KnightTower";
        const string ArtDir = Root + "/Art/Placeholder";
        const string DataDir = Root + "/Data/Enemies";
        const string AttackDir = Root + "/Data/Attacks";
        const string BossDir = Root + "/Data/Boss";
        const string WaveDir = Root + "/Data/Waves";
        const string PrefabDir = Root + "/Prefabs";
        const string ResourcesDir = Root + "/Resources";

        static Sprite circle, square;
        static Material lineMat;

        // ───────────────────────────── 메뉴 ─────────────────────────────

        [MenuItem("Tools/Knight and Tower/1. 적 데이터·프리팹·웨이브 생성")]
        static void GenerateKeep() => Generate(false);

        [MenuItem("Tools/Knight and Tower/1-1. 기획서 수치로 덮어쓰기")]
        static void GenerateOverwrite()
        {
            if (EditorUtility.DisplayDialog("덮어쓰기",
                    "적 데이터·프리팹·웨이브를 기획서 기본값으로 다시 만듭니다.\n직접 바꾼 수치와 프리팹 수정이 사라집니다.",
                    "덮어쓰기", "취소"))
                Generate(true);
        }

        [MenuItem("Tools/Knight and Tower/2. 현재 씬에 테스트 환경 배치")]
        static void SetupScene() => SetupSceneFrom(1);

        [MenuItem("Tools/Knight and Tower/3. 보스 테스트 환경 배치 (10웨이브부터)")]
        static void SetupBossScene() => SetupSceneFrom(10);

        [MenuItem("Tools/Knight and Tower/4. 공격 예고·모션 적용 (기존 수치 유지)")]
        static void ApplyAttackVisuals()
        {
            EnsureFolder(DataDir);
            LoadArt();
            EnsureVisualAssets();
            int n = 0;
            foreach (var id in new[] { "Goblin", "Wolf", "SkeletonArcher", "OrcShield", "IronOgre" })
            {
                var d = AssetDatabase.LoadAssetAtPath<EnemyData>($"{DataDir}/{id}.asset");
                if (d == null) continue;
                ApplyAttackDefaults(id, d);
                Dirty(d);
                n++;
            }
            RestoreSlamCircle();
            AssetDatabase.SaveAssets();
            Debug.Log($"[KnightTower] 공격 예고 설정 완료 (적 데이터 {n}개 갱신, 다른 수치는 그대로)");
        }

        [MenuItem("Tools/Knight and Tower/5. 체력 UI 추가 (적 프리팹 + 현재 씬)")]
        static void AddHealthUI()
        {
            int prefabs = 0;
            foreach (var id in new[] { "Goblin", "Wolf", "SkeletonArcher", "OrcShield" })
            {
                string path = $"{PrefabDir}/Enemy_{id}.prefab";
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) continue;
                var root = PrefabUtility.LoadPrefabContents(path);
                if (root.GetComponent<WorldHealthBar>() == null)
                {
                    root.AddComponent<WorldHealthBar>();
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    prefabs++;
                }
                PrefabUtility.UnloadPrefabContents(root);
            }

            int sceneBars = 0;
            foreach (var t in FindAll<DummyTower>())
                if (AddSceneBar(t.gameObject, new Color(0.95f, 0.75f, 0.25f))) sceneBars++;
            foreach (var t in FindAll<TowerController>())
                if (AddSceneBar(t.gameObject, new Color(0.95f, 0.75f, 0.25f))) sceneBars++;
            foreach (var k in FindAll<DebugKnight>())
                if (AddSceneBar(k.gameObject, new Color(0.3f, 0.8f, 0.4f))) sceneBars++;
            foreach (var p in FindAll<PlayerController>())
                if (AddSceneBar(p.gameObject, new Color(0.3f, 0.8f, 0.4f))) sceneBars++;

            bool hudAdded = false;
            if (FindAll<BattleHUD>().Length == 0)
            {
                var hud = new GameObject("BattleHUD");
                Undo.RegisterCreatedObjectUndo(hud, "Create HUD");
                hud.AddComponent<BattleHUD>();
                hudAdded = true;
            }

            RestoreSlamCircle();
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log($"[KnightTower] 체력 UI 추가 — 적 프리팹 {prefabs}개, 씬 체력바 {sceneBars}개, HUD {(hudAdded ? "추가" : "이미 있음")}");
        }

        static bool AddSceneBar(GameObject go, Color color)
        {
            if (go.GetComponent<WorldHealthBar>() != null) return false;
            var bar = Undo.AddComponent<WorldHealthBar>(go);
            var so = new SerializedObject(bar);
            so.FindProperty("showWhenFull").boolValue = true;
            so.FindProperty("fillColor").colorValue = color;
            so.ApplyModifiedPropertiesWithoutUndo();
            return true;
        }

        /// <summary>내려찍기를 원래 판정(보스 앞 1.5 지점 중심, 반경 2 원)으로. 직접 바꾼 값은 건드리지 않는다.</summary>
        static void RestoreSlamCircle()
        {
            var slam = AssetDatabase.LoadAssetAtPath<SlamPattern>(BossDir + "/Boss_Slam.asset");
            if (slam == null) return;
            var s = slam.shape;
            bool isTemporarySector = s.type == ShapeType.Sector && Mathf.Approximately(s.radius, 3.5f) && Mathf.Approximately(s.angle, 120f);
            if (!isTemporarySector) return;
            slam.shape = AttackShape.Circle(2f, 1.5f);
            Dirty(slam);
            Debug.Log("[KnightTower] 보스 내려찍기를 원형(반경 2, 앞 1.5)으로 되돌렸습니다.");
        }

        static void SetupSceneFrom(int startWave)
        {
            var waves = LoadWaves();
            if (waves[0] == null)
            {
                if (!EditorUtility.DisplayDialog("에셋 없음", "먼저 1번 메뉴로 에셋을 생성할까요?", "생성", "취소")) return;
                Generate(false);
                waves = LoadWaves();
            }
            BuildTestScene(waves, startWave);
        }

        // ───────────────────────────── 에셋 생성 ─────────────────────────────

        static void Generate(bool overwrite)
        {
            foreach (var d in new[] { ArtDir, DataDir, AttackDir, BossDir, WaveDir, PrefabDir, ResourcesDir }) EnsureFolder(d);
            LoadArt();

            // 공용 프리팹
            var arrow = BuildOrLoad(PrefabDir + "/Arrow.prefab", overwrite, () =>
            {
                var go = new GameObject("Arrow");
                AddSprite(go.transform, "Sprite", square, new Color(0.55f, 0.35f, 0.2f), new Vector3(0.45f, 0.08f, 1f), 5);
                go.AddComponent<Projectile>();
                return go;
            });
            EnsureVisualAssets();

            // 공격
            var melee = LoadOrCreate<MeleeAttack>(AttackDir + "/Melee.asset", overwrite, out bool newMelee);
            if (newMelee) { melee.damageMultiplier = 1f; Dirty(melee); }
            var ranged = LoadOrCreate<RangedAttack>(AttackDir + "/Ranged_Arrow.asset", overwrite, out bool newRanged);
            if (newRanged)
            {
                ranged.damageMultiplier = 1f;
                ranged.projectilePrefab = arrow.GetComponent<Projectile>();
                ranged.projectileSpeed = 8f;
                ranged.maxDistance = 8f;
                Dirty(ranged);
            }

            // 적 데이터 (기획서 6.1 / 6.2 + 미결사항 결정 반영)
            var goblin = Enemy("Goblin", "고블린", overwrite, d => Stats(d, 60, 10, 2, 0.35f, melee, 1f, 1f, 100, 1f, 10, 5));
            var wolf = Enemy("Wolf", "늑대", overwrite, d => Stats(d, 35, 6, 4, 0.3f, melee, 1f, 1f, 100, 1f, 8, 4));
            var archer = Enemy("SkeletonArcher", "스켈레톤 궁수", overwrite, d => Stats(d, 30, 6, 1, 0.3f, ranged, 6f, 1.5f, 100, 1f, 12, 6));
            // 오크 방패병: 어그로 배율은 일단 1.0 (기획서 미결사항 결정)
            var orc = Enemy("OrcShield", "오크 방패병", overwrite, d => Stats(d, 200, 18, 1.5f, 0.45f, melee, 1f, 1f, 100, 1f, 25, 12));
            // 보스: 공격력·속도·기본공격은 추천값
            var ogre = Enemy("IronOgre", "철갑 오우거", overwrite, d =>
            {
                Stats(d, 6000, 40, 1.2f, 0.8f, melee, 1.5f, 1.5f, 200, 1f, 300, 100);
                d.isBoss = true;
                d.immuneKnockback = true;
            });

            // 보스 패턴 (추천값)
            var slam = LoadOrCreate<SlamPattern>(BossDir + "/Boss_Slam.asset", overwrite, out bool newSlam);
            if (newSlam)
            {
                slam.displayName = "내려찍기"; slam.cooldown = 8f; slam.initialDelay = 3f;
                slam.triggerDistance = 2.5f; slam.shape = AttackShape.Circle(2f, 1.5f);
                slam.telegraphTime = 1f; slam.damageMultiplier = 2f; slam.recoverTime = 0.6f;
                Dirty(slam);
            }
            var charge = LoadOrCreate<ChargePattern>(BossDir + "/Boss_Charge.asset", overwrite, out bool newCharge);
            if (newCharge)
            {
                charge.displayName = "돌진"; charge.cooldown = 12f; charge.initialDelay = 5f;
                charge.minDistance = 4f; charge.windup = 0.8f; charge.speed = 10f; charge.maxDistance = 8f;
                charge.width = 1.6f; charge.damageMultiplier = 1.5f; charge.recoverTime = 1f;
                Dirty(charge);
            }
            var roar = LoadOrCreate<RoarPattern>(BossDir + "/Boss_Roar.asset", overwrite, out bool newRoar);
            if (newRoar)
            {
                roar.displayName = "분노의 포효"; roar.cooldown = 0f; roar.initialDelay = 0f;
                roar.summon = goblin; roar.summonCount = 8; roar.summonRadius = 2.5f;
                roar.resetAllEnemies = true; roar.duration = 1.5f;
                Dirty(roar);
            }
            var shakeOff = LoadOrCreate<ShakeOffPattern>(BossDir + "/Boss_ShakeOff.asset", overwrite, out bool newShakeOff);
            if (newShakeOff)
            {
                shakeOff.displayName = "어그로 떨치기"; shakeOff.cooldown = 8f; shakeOff.initialDelay = 0f;
                shakeOff.requiredTauntTime = 5f; shakeOff.telegraphTime = 1f; shakeOff.telegraphRadius = 2.5f;
                shakeOff.recoverTime = 0.5f;
                Dirty(shakeOff);
            }

            // 프리팹
            EnemyPrefab(goblin, new Color(0.40f, 0.75f, 0.30f), overwrite);
            EnemyPrefab(wolf, new Color(0.60f, 0.60f, 0.68f), overwrite);
            EnemyPrefab(archer, new Color(0.92f, 0.90f, 0.80f), overwrite);
            EnemyPrefab(orc, new Color(0.25f, 0.45f, 0.20f), overwrite);
            EnemyPrefab(ogre, new Color(0.45f, 0.45f, 0.55f), overwrite, boss =>
            {
                var module = boss.AddComponent<BossPatternModule>();
                var so = new SerializedObject(module);
                var list = so.FindProperty("patterns");
                list.arraySize = 3;
                list.GetArrayElementAtIndex(0).objectReferenceValue = shakeOff;
                list.GetArrayElementAtIndex(1).objectReferenceValue = slam;
                list.GetArrayElementAtIndex(2).objectReferenceValue = charge;
                var triggers = so.FindProperty("hpTriggers");
                triggers.arraySize = 2;
                SetTrigger(triggers.GetArrayElementAtIndex(0), 0.5f, roar);
                SetTrigger(triggers.GetArrayElementAtIndex(1), 0.25f, roar);
                so.ApplyModifiedPropertiesWithoutUndo();
            });

            // 웨이브 (기획서 6.3 프로토타입 마릿수)
            Wave(1, overwrite, (goblin, 20));
            Wave(2, overwrite, (goblin, 24));
            Wave(3, overwrite, (goblin, 28));
            Wave(4, overwrite, (goblin, 24), (wolf, 12));
            Wave(5, overwrite, (goblin, 24), (wolf, 16), (archer, 4));
            Wave(6, overwrite, (goblin, 28), (wolf, 20), (archer, 6));
            Wave(7, overwrite, (goblin, 24), (wolf, 16), (archer, 6), (orc, 6));
            Wave(8, overwrite, (goblin, 28), (wolf, 20), (archer, 8), (orc, 8));
            Wave(9, overwrite, (goblin, 32), (wolf, 24), (archer, 10), (orc, 12));
            Wave(10, overwrite, (ogre, 1), (goblin, 12));

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[KnightTower] 에셋 생성 완료 → {Root}");
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<Object>(DataDir);
        }

        static void Stats(EnemyData d, float hp, float atk, float speed, float bodyRadius, AttackBehaviour attack,
            float range, float interval, float aggroMax, float aggroMul, int exp, int gold)
        {
            d.maxHp = hp; d.attack = atk; d.moveSpeed = speed; d.bodyRadius = bodyRadius;
            d.attackBehaviour = attack; d.attackRange = range; d.attackInterval = interval;
            d.aggroMax = aggroMax; d.aggroMultiplier = aggroMul;
            d.exp = exp; d.gold = gold;
            d.isBoss = false; d.immuneStun = false; d.immuneKnockback = false;
        }

        static EnemyData Enemy(string id, string displayName, bool overwrite, System.Action<EnemyData> fill)
        {
            var d = LoadOrCreate<EnemyData>($"{DataDir}/{id}.asset", overwrite, out bool fresh);
            if (fresh)
            {
                d.id = id.ToLowerInvariant();
                d.displayName = displayName;
                fill(d);
                ApplyAttackDefaults(id, d);
                Dirty(d);
            }
            return d;
        }

        static void EnemyPrefab(EnemyData data, Color color, bool overwrite, System.Action<GameObject> extra = null)
        {
            string path = $"{PrefabDir}/Enemy_{data.name}.prefab";
            var prefab = BuildOrLoad(path, overwrite, () =>
            {
                var go = new GameObject("Enemy_" + data.name);
                var controller = go.AddComponent<EnemyController>(); // Health/Aggro/Movement/Status 자동 추가
                var view = go.AddComponent<EnemyView>();

                float r = data.bodyRadius;
                var body = AddSprite(go.transform, "Body", circle, color, new Vector3(r * 2f, r * 2f, 1f), 0);

                // 머리 위 어그로 게이지
                var bar = new GameObject("AggroBar").transform;
                bar.SetParent(go.transform, false);
                bar.localPosition = new Vector3(0f, r + 0.3f, 0f);
                float w = Mathf.Max(0.8f, r * 2f);
                AddSprite(bar, "Bg", square, new Color(0f, 0f, 0f, 0.6f), new Vector3(w, 0.1f, 1f), 10);
                var pivot = new GameObject("FillPivot").transform;
                pivot.SetParent(bar, false);
                pivot.localPosition = new Vector3(-w * 0.5f, 0f, 0f);
                var fill = AddSprite(pivot, "Fill", square, new Color(1f, 0.45f, 0.1f), new Vector3(w, 0.1f, 1f), 11);
                fill.transform.localPosition = new Vector3(w * 0.5f, 0f, 0f);

                // 도발(!) / 기절 아이콘
                var taunt = new GameObject("TauntIcon").transform;
                taunt.SetParent(go.transform, false);
                taunt.localPosition = new Vector3(0f, r + 0.7f, 0f);
                AddSprite(taunt, "Bar", square, new Color(1f, 0.85f, 0.1f), new Vector3(0.1f, 0.3f, 1f), 12).transform.localPosition = new Vector3(0f, 0.08f, 0f);
                AddSprite(taunt, "Dot", square, new Color(1f, 0.85f, 0.1f), new Vector3(0.1f, 0.1f, 1f), 12).transform.localPosition = new Vector3(0f, -0.17f, 0f);
                var stun = AddSprite(go.transform, "StunIcon", circle, new Color(0.3f, 0.85f, 1f), new Vector3(0.25f, 0.25f, 1f), 12);
                stun.transform.localPosition = new Vector3(0.3f, r + 0.7f, 0f);

                bar.gameObject.SetActive(false);
                taunt.gameObject.SetActive(false);
                stun.gameObject.SetActive(false);

                var vso = new SerializedObject(view);
                vso.FindProperty("body").objectReferenceValue = body;
                vso.FindProperty("animator").objectReferenceValue = body.gameObject.AddComponent<Animator>(); // 컨트롤러는 EnemyData.animatorController
                vso.FindProperty("aggroBarRoot").objectReferenceValue = bar.gameObject;
                vso.FindProperty("aggroBarFill").objectReferenceValue = pivot;
                vso.FindProperty("tauntIcon").objectReferenceValue = taunt.gameObject;
                vso.FindProperty("stunIcon").objectReferenceValue = stun.gameObject;
                vso.ApplyModifiedPropertiesWithoutUndo();

                var cso = new SerializedObject(controller);
                cso.FindProperty("data").objectReferenceValue = data;
                cso.ApplyModifiedPropertiesWithoutUndo();

                if (!data.isBoss) go.AddComponent<WorldHealthBar>(); // 보스는 HUD 상단 바
                extra?.Invoke(go);
                return go;
            });

            if (data.prefab != prefab)
            {
                data.prefab = prefab;
                Dirty(data);
            }
        }

        /// <summary>
        /// 공격 범위·예고 수치(공격 예고 기획서 3장). 부채꼴 반경 = 몸 반경 + 사거리.
        /// 잡몹(고블린·늑대)은 옅게, 궁수·오크·보스는 진하게.
        /// </summary>
        static void ApplyAttackDefaults(string id, EnemyData d)
        {
            switch (id)
            {
                case "Goblin":
                    Attack(d, AttackShape.Sector(d.bodyRadius + d.attackRange, 90f), 0.4f, 0.2f, TelegraphStyle.Faint); break;
                case "Wolf":
                    Attack(d, AttackShape.Sector(d.bodyRadius + d.attackRange, 90f), 0.25f, 0.15f, TelegraphStyle.Faint); break;
                case "OrcShield":
                    Attack(d, AttackShape.Sector(d.bodyRadius + d.attackRange, 90f), 0.4f, 0.25f, TelegraphStyle.Strong); break;
                case "SkeletonArcher":
                    Attack(d, AttackShape.Line(d.bodyRadius + d.attackRange, 0.3f), 0.5f, 0.2f, TelegraphStyle.Strong); break;
                case "IronOgre":
                    Attack(d, AttackShape.Sector(d.bodyRadius + d.attackRange, 100f), 0.5f, 0.3f, TelegraphStyle.Strong); break;
            }
        }

        static void Attack(EnemyData d, AttackShape shape, float windup, float recover, TelegraphStyle style)
        {
            d.attackShape = shape;
            d.attackWindup = windup;
            d.attackRecover = recover;
            d.telegraphStyle = style;
        }

        /// <summary>예고·모션용 머티리얼, 프리팹, Resources 설정 에셋(이미 있으면 유지).</summary>
        static void EnsureVisualAssets()
        {
            EnsureFolder(PrefabDir);
            EnsureFolder(ResourcesDir);

            string matPath = ArtDir + "/Telegraph.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Sprites/Default"));
                AssetDatabase.CreateAsset(mat, matPath);
            }

            var prefab = BuildOrLoad(PrefabDir + "/AttackVisual.prefab", false, () =>
            {
                var go = new GameObject("AttackVisual");
                var visual = go.AddComponent<AttackVisual>();
                var baseLayer = MeshLayer(go.transform, "Base", mat, -6);
                var fillLayer = MeshLayer(go.transform, "Fill", mat, -5);
                var so = new SerializedObject(visual);
                so.FindProperty("baseFilter").objectReferenceValue = baseLayer.GetComponent<MeshFilter>();
                so.FindProperty("baseRenderer").objectReferenceValue = baseLayer;
                so.FindProperty("fillFilter").objectReferenceValue = fillLayer.GetComponent<MeshFilter>();
                so.FindProperty("fillRenderer").objectReferenceValue = fillLayer;
                so.ApplyModifiedPropertiesWithoutUndo();
                return go;
            });

            var settings = LoadOrCreate<AttackVisualSettings>(ResourcesDir + "/AttackVisualSettings.asset", false, out _);
            if (settings.visualPrefab == null) settings.visualPrefab = prefab.GetComponent<AttackVisual>();
            if (settings.targetMarkerSprite == null) settings.targetMarkerSprite = circle;
            Dirty(settings);
        }

        static MeshRenderer MeshLayer(Transform parent, string name, Material mat, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>();
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.sortingOrder = order;
            return r;
        }

        static void SetTrigger(SerializedProperty element, float ratio, BossPattern pattern)
        {
            element.FindPropertyRelative("hpRatio").floatValue = ratio;
            element.FindPropertyRelative("pattern").objectReferenceValue = pattern;
        }

        static void Wave(int index, bool overwrite, params (EnemyData enemy, int count)[] entries)
        {
            var w = LoadOrCreate<WaveData>($"{WaveDir}/Wave{index:00}.asset", overwrite, out bool fresh);
            if (!fresh) return;
            w.entries.Clear();
            foreach (var e in entries)
                w.entries.Add(new WaveData.Entry { enemy = e.enemy, count = e.count });
            w.spawnInterval = 0.7f;
            w.spawnPerTick = 2;
            w.shuffle = true;
            Dirty(w);
        }

        static WaveData[] LoadWaves()
        {
            var arr = new WaveData[10];
            for (int i = 0; i < 10; i++)
                arr[i] = AssetDatabase.LoadAssetAtPath<WaveData>($"{WaveDir}/Wave{i + 1:00}.asset");
            return arr;
        }

        // ───────────────────────────── 테스트 씬 ─────────────────────────────

        static void BuildTestScene(WaveData[] waves, int startWave)
        {
            LoadArt();

            var cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = camGo.AddComponent<Camera>();
                Undo.RegisterCreatedObjectUndo(camGo, "Create Camera");
            }
            Undo.RecordObject(cam, "Setup Camera");
            Undo.RecordObject(cam.transform, "Setup Camera");
            cam.orthographic = true;
            cam.orthographicSize = 8f;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.36f, 0.55f, 0.32f);

            // 타워
            EnsureFolder(Root + "/Data/Tower");
            EnsureFolder(PrefabDir);
            var towerData = LoadOrCreate<TowerData>(Root + "/Data/Tower/TowerData.asset", false, out _);
            var towerArrow = BuildOrLoad(PrefabDir + "/TowerArrow.prefab", false, () =>
            {
                var go = new GameObject("TowerArrow");
                AddSprite(go.transform, "Sprite", square, new Color(1f, 0.95f, 0.75f), new Vector3(0.5f, 0.1f, 1f), 15);
                go.AddComponent<TowerArrow>();
                return go;
            });
            var tower = new GameObject("Tower");
            Undo.RegisterCreatedObjectUndo(tower, "Create Tower");
            tower.AddComponent<Health>();
            var towerViewRoot = new GameObject("View");
            towerViewRoot.transform.SetParent(tower.transform, false);
            var towerBody = AddSprite(towerViewRoot.transform, "Body", square, new Color(0.62f, 0.6f, 0.55f), new Vector3(2f, 2f, 1f), 0);
            var aimCircle = AddSprite(towerViewRoot.transform, "AimCircle", circle, new Color(1f, 0.85f, 0.4f, 0.25f), Vector3.one, 6);
            var aimLine = AddSprite(towerViewRoot.transform, "AimLine", square, new Color(1f, 0.85f, 0.4f, 0.25f), Vector3.one, 6);
            var impactArea = AddSprite(towerViewRoot.transform, "ImpactArea", circle, new Color(1f, 0.85f, 0.4f, 0.45f), Vector3.one, 7);
            var shotLine = AddSprite(towerViewRoot.transform, "ShotLine", square, new Color(1f, 1f, 1f, 0.9f), Vector3.one, 16);
            var beam = AddSprite(towerViewRoot.transform, "Beam", square, new Color(1f, 0.95f, 0.6f, 0.6f), Vector3.one, 16);
            // 석궁 2개(좌·우): 회전 중심(Crossbow) 아래에 그림(Sprite). 위치·그림·애니메이터는 TowerData에서 실행 때 입힌다
            var crossbows = new TowerCrossbowView[2];
            for (int i = 0; i < crossbows.Length; i++)
            {
                var crossbowRoot = new GameObject(i == 0 ? "Crossbow_L" : "Crossbow_R");
                crossbowRoot.transform.SetParent(towerViewRoot.transform, false);
                crossbowRoot.transform.localPosition = new Vector3(i == 0 ? -0.45f : 0.45f, 0.6f, 0f);
                var crossbowSprite = AddSprite(crossbowRoot.transform, "Sprite", square, new Color(0.45f, 0.3f, 0.18f), new Vector3(0.9f, 0.25f, 1f), 1);
                crossbows[i] = crossbowRoot.AddComponent<TowerCrossbowView>();
                var cbso = new SerializedObject(crossbows[i]);
                cbso.FindProperty("_renderer").objectReferenceValue = crossbowSprite;
                cbso.ApplyModifiedPropertiesWithoutUndo();
            }
            var towerView = towerViewRoot.AddComponent<TowerView>();
            var tvso = new SerializedObject(towerView);
            tvso.FindProperty("_renderer").objectReferenceValue = towerBody;
            tvso.FindProperty("_motion").objectReferenceValue = AddMotion(towerBody.transform, false); // 타워는 피격 찌그러짐만
            tvso.FindProperty("_aimCircle").objectReferenceValue = aimCircle;
            tvso.FindProperty("_aimLine").objectReferenceValue = aimLine;
            tvso.FindProperty("_impactArea").objectReferenceValue = impactArea;
            tvso.FindProperty("_shotLine").objectReferenceValue = shotLine;
            tvso.FindProperty("_beam").objectReferenceValue = beam;
            var crossbowList = tvso.FindProperty("_crossbows");
            crossbowList.arraySize = crossbows.Length;
            for (int i = 0; i < crossbows.Length; i++)
                crossbowList.GetArrayElementAtIndex(i).objectReferenceValue = crossbows[i];
            tvso.ApplyModifiedPropertiesWithoutUndo();
            var towerskills = CreateTowerskills();
            var towerUpgrades = CreateTowerUpgrades(towerskills);
            var towerController = tower.AddComponent<TowerController>();
            var tso = new SerializedObject(towerController);
            tso.FindProperty("_data").objectReferenceValue = towerData;
            tso.FindProperty("_view").objectReferenceValue = towerView;
            tso.FindProperty("_arrowPrefab").objectReferenceValue = towerArrow.GetComponent<TowerArrow>();
            tso.FindProperty("_startingSkill").objectReferenceValue = towerskills[0];
            tso.ApplyModifiedPropertiesWithoutUndo();

            // 기사
            EnsureFolder(Root + "/Data/Player");
            var playerData = LoadOrCreate<PlayerData>(Root + "/Data/Player/PlayerData.asset", false, out _);
            var skillData = LoadOrCreate<PlayerSkillData>(Root + "/Data/Player/PlayerSkillData.asset", false, out _);
            var boons = CreatePlayerBoons();
            var upgrades = CreatePlayerUpgrades(boons);
            var knight = new GameObject("Knight");
            Undo.RegisterCreatedObjectUndo(knight, "Create Knight");
            knight.transform.position = new Vector3(2.5f, 0f, 0f);
            var body = knight.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            knight.AddComponent<Health>();

            var viewRoot = new GameObject("View");
            viewRoot.transform.SetParent(knight.transform, false);
            var knightBody = AddSprite(viewRoot.transform, "Body", circle, new Color(0.25f, 0.45f, 0.95f), new Vector3(0.8f, 0.8f, 1f), 3);
            var shieldVisual = AddSprite(viewRoot.transform, "Shield", circle, new Color(0.95f, 0.75f, 0.3f, 0.45f), new Vector3(1.3f, 1.3f, 1f), 2);
            var chargeVisual = AddSprite(viewRoot.transform, "ChargeAura", circle, new Color(1f, 0.9f, 0.5f, 0.18f), Vector3.one, 1);
            var attackArea = AddSprite(viewRoot.transform, "AttackArea", square, new Color(1f, 1f, 1f, 0.5f), Vector3.one, 4);
            var slamArea = AddSprite(viewRoot.transform, "SlamArea", circle, new Color(0.95f, 0.75f, 0.3f, 0.3f), Vector3.one, 1);
            var slamStunArea = AddSprite(viewRoot.transform, "SlamStunArea", circle, new Color(1f, 1f, 1f, 0.45f), Vector3.one, 4);
            var lanceArea = AddSprite(viewRoot.transform, "LanceArea", square, new Color(0.95f, 0.75f, 0.3f, 0.35f), Vector3.one, 4);

            // 무기(몸과 분리). 랜스 기준점은 손잡이, 스프라이트는 기준점에서 +x로 길이만큼 뻗는다
            var weaponRoot = new GameObject("Weapons");
            weaponRoot.transform.SetParent(viewRoot.transform, false);
            var lance = new GameObject("Lance");
            lance.transform.SetParent(weaponRoot.transform, false);
            const float lanceLength = 1.2f;
            var lanceSprite = AddSprite(lance.transform, "Sprite", square, new Color(0.85f, 0.85f, 0.9f), new Vector3(lanceLength, 0.12f, 1f), 5);
            lanceSprite.transform.localPosition = new Vector3(lanceLength * 0.5f, 0f, 0f);
            var heldShield = AddSprite(weaponRoot.transform, "HeldShield", square, new Color(0.6f, 0.4f, 0.2f), new Vector3(0.22f, 0.6f, 1f), 5);
            var weaponView = weaponRoot.AddComponent<PlayerWeaponView>();
            var wso = new SerializedObject(weaponView);
            wso.FindProperty("_lance").objectReferenceValue = lance.transform;
            wso.FindProperty("_lanceRenderer").objectReferenceValue = lanceSprite;
            wso.FindProperty("_lanceLength").floatValue = lanceLength;
            wso.FindProperty("_shieldRenderer").objectReferenceValue = heldShield;
            wso.ApplyModifiedPropertiesWithoutUndo();
            var playerView = viewRoot.AddComponent<PlayerView>();
            var vso = new SerializedObject(playerView);
            vso.FindProperty("_renderer").objectReferenceValue = knightBody;
            vso.FindProperty("_motion").objectReferenceValue = AddMotion(knightBody.transform, true);
            vso.FindProperty("_shieldVisual").objectReferenceValue = shieldVisual;
            vso.FindProperty("_chargeVisual").objectReferenceValue = chargeVisual;
            vso.FindProperty("_attackArea").objectReferenceValue = attackArea;
            vso.FindProperty("_slamArea").objectReferenceValue = slamArea;
            vso.FindProperty("_slamStunArea").objectReferenceValue = slamStunArea;
            vso.FindProperty("_lanceArea").objectReferenceValue = lanceArea;
            vso.FindProperty("_weapon").objectReferenceValue = weaponView;
            vso.ApplyModifiedPropertiesWithoutUndo();

            var player = knight.AddComponent<PlayerController>();
            var pso = new SerializedObject(player);
            pso.FindProperty("_data").objectReferenceValue = playerData;
            pso.FindProperty("_skillData").objectReferenceValue = skillData;
            pso.FindProperty("_startingBoon").objectReferenceValue = boons[0];
            pso.FindProperty("_view").objectReferenceValue = playerView;
            pso.FindProperty("_camera").objectReferenceValue = cam;
            pso.FindProperty("_tower").objectReferenceValue = towerController;
            pso.ApplyModifiedPropertiesWithoutUndo();
            //var tester = knight.AddComponent<PlayerDebugTester>();

            // 체력 UI
            AddSceneBar(tower, new Color(0.95f, 0.75f, 0.25f));
            AddSceneBar(knight, new Color(0.3f, 0.8f, 0.4f));

            // 시스템
            var systems = new GameObject("EnemySystems");
            Undo.RegisterCreatedObjectUndo(systems, "Create Enemy Systems");
            var spawner = systems.AddComponent<EnemySpawner>();
            var manager = systems.AddComponent<WaveManager>();
            var mso = new SerializedObject(manager);
            mso.FindProperty("spawner").objectReferenceValue = spawner;
            var list = mso.FindProperty("waves");
            list.arraySize = waves.Length;
            for (int i = 0; i < waves.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = waves[i];
            mso.FindProperty("startFromWave").intValue = startWave;
            mso.ApplyModifiedPropertiesWithoutUndo();

            // 체력 회복 아이템
            var healthPickup = BuildOrLoad(PrefabDir + "/HealthPickup.prefab", false, () =>
            {
                var go = new GameObject("HealthPickup");
                var pickupSprite = AddSprite(go.transform, "Sprite", circle, new Color(0.35f, 0.95f, 0.45f), new Vector3(0.4f, 0.4f, 1f), 2);
                var pickup = go.AddComponent<HealthPickup>();
                var pso = new SerializedObject(pickup);
                pso.FindProperty("_renderer").objectReferenceValue = pickupSprite;
                pso.ApplyModifiedPropertiesWithoutUndo();
                return go;
            });
            var items = new GameObject("Items");
            Undo.RegisterCreatedObjectUndo(items, "Create Items");
            var dropper = items.AddComponent<HealthPickupDropper>();
            var ison = new SerializedObject(dropper);
            ison.FindProperty("_player").objectReferenceValue = player;
            ison.FindProperty("_pickupPrefab").objectReferenceValue = healthPickup.GetComponent<HealthPickup>();
            ison.ApplyModifiedPropertiesWithoutUndo();

            //var dso = new SerializedObject(tester);
            //dso.FindProperty("_player").objectReferenceValue = player;
            //dso.FindProperty("_waves").objectReferenceValue = manager;
            //dso.ApplyModifiedPropertiesWithoutUndo();

            KnightTowerSoundSetup.ApplyToScene(); // 사운드 에셋이 있으면 기사·타워에 연결(6번 메뉴)
            KnightTowerUiSetup.AddSettingsMenu(); // 설정·일시정지 창(7번 메뉴)

            // 인게임 매니저·HUD (GameManager가 웨이브 시작·진행을 맡는다)
            InGameUISetup.Setup(upgrades, towerUpgrades);

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Selection.activeGameObject = systems;
            Debug.Log($"[KnightTower] 테스트 환경 배치 완료. 플레이하면 준비 5초 뒤 {startWave}웨이브부터 시작합니다. (강화 카드는 마우스 클릭, 1 피해, 2 회복, 3 경험치, 4 주변 도발, F1~F9 플레이어 카드, 키패드 1~8 타워 카드, 키패드 0 타워 웨이브 클리어 회복, Q 타워 특수능력, T 전체 기절, N 다음 웨이브, B 보스 웨이브, J 보스 HP -10%)");
        }

        /// <summary>플레이어 특수능력 4종(기획서 3.5). 이미 있으면 그대로 쓴다.</summary>
        static PlayerBoon[] CreatePlayerBoons()
        {
            string dir = Root + "/Data/Boons";
            EnsureFolder(dir);
            return new PlayerBoon[]
            {
                CreateBoon<ThornsBoon>(dir, "Boon_Thorns", "가시 갑옷", "받은 근접 피해의 일부를 반사"),
                CreateBoon<IronWallBoon>(dir, "Boon_IronWall", "철벽", "도발 상태 적에게 받는 피해 감소"),
                CreateBoon<ButterflyBoon>(dir, "Boon_Butterfly", "나비처럼 날아서", "찍기 기절 시간·피해 증가"),
                CreateBoon<MarkBoon>(dir, "Boon_Mark", "표식 강화", "랜스 어택 쿨타임 감소"),
            };
        }

        static T CreateBoon<T>(string dir, string file, string displayName, string description) where T : PlayerBoon
        {
            var boon = LoadOrCreate<T>($"{dir}/{file}.asset", false, out bool fresh);
            if (!fresh) return boon;
            var so = new SerializedObject(boon);
            so.FindProperty("_displayName").stringValue = displayName;
            so.FindProperty("_description").stringValue = description;
            so.ApplyModifiedPropertiesWithoutUndo();
            Dirty(boon);
            AssetDatabase.SaveAssets();
            return boon;
        }

        /// <summary>
        /// 플레이어 강화 카드. F1~F4 능력치(기획서 3.4), F5~F8 특수능력 교체, F9 특수능력 업그레이드. 이미 있으면 그대로 쓴다.
        /// </summary>
        static UpgradeData[] CreatePlayerUpgrades(PlayerBoon[] boons)
        {
            string dir = Root + "/Data/Upgrades";
            EnsureFolder(dir);
            return new[]
            {
                CreateUpgrade(dir, "Player_MaxHealth", "체력 강화", "최대 체력 +20%", UpgradeKind.Stat, StatType.MaxHealth, 0.2f, null),
                CreateUpgrade(dir, "Player_MoveSpeed", "이동 속도 강화", "이동 속도 +10%", UpgradeKind.Stat, StatType.MoveSpeed, 0.1f, null),
                CreateUpgrade(dir, "Player_AggroGain", "어그로 획득량 강화", "어그로 획득량 +25%", UpgradeKind.Stat, StatType.AggroGain, 0.25f, null),
                CreateUpgrade(dir, "Player_AttackPower", "공격력 강화", "공격력 +15%", UpgradeKind.Stat, StatType.AttackPower, 0.15f, null),
                CreateUpgrade(dir, "Player_Swap_Thorns", "가시 갑옷으로 교체", "특수능력 교체, 레벨 유지", UpgradeKind.BoonSwap, StatType.MaxHealth, 0f, boons[0]),
                CreateUpgrade(dir, "Player_Swap_IronWall", "철벽으로 교체", "특수능력 교체, 레벨 유지", UpgradeKind.BoonSwap, StatType.MaxHealth, 0f, boons[1]),
                CreateUpgrade(dir, "Player_Swap_Butterfly", "나비처럼 날아서로 교체", "특수능력 교체, 레벨 유지", UpgradeKind.BoonSwap, StatType.MaxHealth, 0f, boons[2]),
                CreateUpgrade(dir, "Player_Swap_Mark", "표식 강화로 교체", "특수능력 교체, 레벨 유지", UpgradeKind.BoonSwap, StatType.MaxHealth, 0f, boons[3]),
                CreateUpgrade(dir, "Player_BoonUpgrade", "특수능력 업그레이드", "보유 특수능력 레벨 +1", UpgradeKind.BoonUpgrade, StatType.MaxHealth, 0f, null),
            };
        }

        /// <summary>타워 특수능력 4종(기획서 4.3). 이미 있으면 그대로 쓴다.</summary>
        static TowerSkill[] CreateTowerskills()
        {
            string dir = Root + "/Data/Towerskills";
            EnsureFolder(dir);
            return new TowerSkill[]
            {
                CreateTowerSkill<SelectedSpotSkill>(dir, "TowerSkill_SelectedSpot", "원거리 광역", "마우스 위치 주변 광역 피해"),
                CreateTowerSkill<LaserSkill>(dir, "TowerSkill_Laser", "레이저", "마우스 방향 직선 지속 피해"),
                CreateTowerSkill<PointShotSkill>(dir, "TowerSkill_PointShot", "단일 고출력", "공격 중인 적에게 강한 한 발"),
                CreateTowerSkill<AroundTowerSkill>(dir, "TowerSkill_AroundTower", "범위 (주변 반경)", "타워 주변 피해 + 넉백"),
            };
        }

        static T CreateTowerSkill<T>(string dir, string file, string displayName, string description) where T : TowerSkill
        {
            var Skill = LoadOrCreate<T>($"{dir}/{file}.asset", false, out bool fresh);
            if (!fresh) return Skill;
            var so = new SerializedObject(Skill);
            so.FindProperty("_displayName").stringValue = displayName;
            so.FindProperty("_description").stringValue = description;
            so.ApplyModifiedPropertiesWithoutUndo();
            Dirty(Skill);
            AssetDatabase.SaveAssets();
            return Skill;
        }

        /// <summary>
        /// 타워 강화 카드. 키패드 1~3 능력치(기획서 4.2), 4~7 특수능력 교체, 8 특수능력 업그레이드. 이미 있으면 그대로 쓴다.
        /// </summary>
        static UpgradeData[] CreateTowerUpgrades(TowerSkill[] skills)
        {
            string dir = Root + "/Data/Upgrades";
            EnsureFolder(dir);
            const UpgradeTarget t = UpgradeTarget.Tower;
            return new[]
            {
                CreateUpgrade(dir, "Tower_MaxHealth", "타워 체력 강화", "최대 HP +25%", UpgradeKind.Stat, StatType.MaxHealth, 0.25f, null, t),
                CreateUpgrade(dir, "Tower_AttackPower", "타워 공격력 강화", "공격력 +20%", UpgradeKind.Stat, StatType.AttackPower, 0.2f, null, t),
                CreateUpgrade(dir, "Tower_AttackSpeed", "타워 공격 속도 강화", "공격 속도 +15%", UpgradeKind.Stat, StatType.AttackSpeed, 0.15f, null, t),
                CreateUpgrade(dir, "Tower_Swap_SelectedSpotShot", "원거리 광역으로 교체", "특수능력 교체, 레벨 유지", UpgradeKind.BoonSwap, StatType.MaxHealth, 0f, skills[0], t),
                CreateUpgrade(dir, "Tower_Swap_Laser", "레이저로 교체", "특수능력 교체, 레벨 유지", UpgradeKind.BoonSwap, StatType.MaxHealth, 0f, skills[1], t),
                CreateUpgrade(dir, "Tower_Swap_PointShot", "단일 고출력으로 교체", "특수능력 교체, 레벨 유지", UpgradeKind.BoonSwap, StatType.MaxHealth, 0f, skills[2], t),
                CreateUpgrade(dir, "Tower_Swap_AroundTower", "범위로 교체", "특수능력 교체, 레벨 유지", UpgradeKind.BoonSwap, StatType.MaxHealth, 0f, skills[3], t),
                CreateUpgrade(dir, "Tower_SkillUpgrade", "타워 특수능력 업그레이드", "보유 특수능력 레벨 +1", UpgradeKind.BoonUpgrade, StatType.MaxHealth, 0f, null, t),
            };
        }

        static UpgradeData CreateUpgrade(string dir, string file, string displayName, string description,
            UpgradeKind kind, StatType stat, float rate, BoonData boon,
            UpgradeTarget target = UpgradeTarget.Player)
        {
            var upgrade = LoadOrCreate<UpgradeData>($"{dir}/{file}.asset", false, out bool fresh);
            if (!fresh) return upgrade;
            var so = new SerializedObject(upgrade);
            so.FindProperty("_displayName").stringValue = displayName;
            so.FindProperty("_description").stringValue = description;
            so.FindProperty("_target").enumValueIndex = (int)target;
            so.FindProperty("_kind").enumValueIndex = (int)kind;
            so.FindProperty("_statType").enumValueIndex = (int)stat;
            so.FindProperty("_bonusRate").floatValue = rate;
            so.FindProperty("_boon").objectReferenceValue = boon;
            so.ApplyModifiedPropertiesWithoutUndo();
            Dirty(upgrade);
            AssetDatabase.SaveAssets();
            return upgrade;
        }

        static void SetHp(Health h, float hp)
        {
            var so = new SerializedObject(h);
            so.FindProperty("maxHp").floatValue = hp;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ───────────────────────────── 유틸 ─────────────────────────────

        // 몸 그림에 코드 움직임을 붙인다. 움직이지 않는 것(타워)은 숨쉬기를 끄고 피격 찌그러짐만 약하게
        static SpriteMotion AddMotion(Transform body, bool isCharacter)
        {
            var motion = body.gameObject.AddComponent<SpriteMotion>();
            if (!isCharacter)
            {
                var mso = new SerializedObject(motion);
                mso.FindProperty("_breathAmount").floatValue = 0f;
                mso.FindProperty("_hitSquash").floatValue = 0.05f;
                mso.ApplyModifiedPropertiesWithoutUndo();
            }
            return motion;
        }

        static SpriteRenderer AddSprite(Transform parent, string name, Sprite sprite, Color color, Vector3 scale,
            int order, GameObject onRoot = null)
        {
            GameObject go;
            if (onRoot != null) go = onRoot;
            else
            {
                go = new GameObject(name);
                go.transform.SetParent(parent, false);
            }
            go.transform.localScale = scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
            return sr;
        }

        static GameObject BuildOrLoad(string path, bool overwrite, System.Func<GameObject> build)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null && !overwrite) return existing;
            var temp = build();
            var prefab = PrefabUtility.SaveAsPrefabAsset(temp, path);
            Object.DestroyImmediate(temp);
            return prefab;
        }

        static T LoadOrCreate<T>(string path, bool overwrite, out bool fresh) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
            {
                fresh = overwrite;
                return asset;
            }
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            fresh = true;
            return asset;
        }

        static void Dirty(Object o) => EditorUtility.SetDirty(o);

        static T[] FindAll<T>() where T : Object
        {
#if UNITY_2023_1_OR_NEWER
            return Object.FindObjectsByType<T>(FindObjectsSortMode.None);
#else
            return Object.FindObjectsOfType<T>();
#endif
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        static void LoadArt()
        {
            EnsureFolder(ArtDir);
            circle = MakeSprite(ArtDir + "/Circle.png", (x, y, s) =>
            {
                float c = (s - 1) * 0.5f;
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                return Mathf.Clamp01(c + 0.5f - d);
            });
            square = MakeSprite(ArtDir + "/Square.png", (x, y, s) => 1f);

            string matPath = ArtDir + "/Line.mat";
            lineMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (lineMat == null)
            {
                lineMat = new Material(Shader.Find("Sprites/Default"));
                AssetDatabase.CreateAsset(lineMat, matPath);
            }
        }

        /// <summary>64x64 흰색 플레이스홀더 스프라이트(64 PPU = 1타일). alpha(x, y, size)로 모양 지정.</summary>
        static Sprite MakeSprite(string path, System.Func<int, int, int, float> alpha)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (existing != null) return existing;

            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha(x, y, size)));
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = size;
            importer.filterMode = FilterMode.Point;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
#endif