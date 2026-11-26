#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using KnightTower.Core;
using KnightTower.Data;
using KnightTower.Enemies;
using KnightTower.Players;
using KnightTower.Towers;
using KnightTower.UI;
using KnightTower.UI.InGame;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace KnightTower.EditorTools
{
    // 현재 씬에 GameManager·UpgradeManager·강화 테스트 드라이버를 배치하고, HUD·강화 카드 팝업·보스 체력바 프리팹을 꺼내고 결과 화면(런타임 생성)을 두어 참조를 연결한다. 프리팹이 없으면 기본 배치로 만든다
    public static class InGameUISetup
    {
        private const string GameSystemsName = "GameSystems";
        private const string HudFolder = "Assets/KnightTower/Prefabs/UI";
        private const string HudPrefabPath = HudFolder + "/InGameUI.prefab";
        private const string CardPopupPrefabPath = HudFolder + "/UpgradeCardPopup.prefab";
        private const string BossBarPrefabPath = HudFolder + "/BossHealthBar.prefab";
        private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        private static readonly Color PanelColor = new Color(0f, 0f, 0f, 0.45f);
        private static readonly Color GaugeBackColor = new Color(0f, 0f, 0f, 0.7f);
        private const int GaugeFontSize = 22;

        private static Font _font;
        private static Sprite _sprite;

        [MenuItem("Tools/Knight and Tower/6. 인게임 매니저·HUD 배치 (현재 씬)")]
        private static void SetupFromMenu()
        {
            if (Setup(null, null))
            {
                Debug.Log("[KnightTower] 인게임 매니저·HUD 배치 완료. 강화 카드는 마우스로 클릭해 고릅니다.");
            }
        }

        [MenuItem("Tools/Knight and Tower/6-1. 인게임 HUD 프리팹 기본 배치로 다시 만들기")]
        private static void RebuildHudPrefabFromMenu()
        {
            if (!EditorUtility.DisplayDialog("HUD 프리팹 다시 만들기", $"{HudPrefabPath}을 기본 배치로 덮어씁니다. 프리팹에서 직접 바꾼 배치는 사라집니다.", "덮어쓰기", "취소"))
            {
                return;
            }

            LoadOrCreatePrefab(HudPrefabPath, BuildDefaultHud, true);
            Debug.Log($"[KnightTower] HUD 프리팹을 기본 배치로 다시 만들었습니다: {HudPrefabPath}");
        }

        [MenuItem("Tools/Knight and Tower/6-2. 강화 카드 팝업 프리팹 기본 배치로 다시 만들기")]
        private static void RebuildCardPopupPrefabFromMenu()
        {
            if (!EditorUtility.DisplayDialog("강화 카드 팝업 다시 만들기", $"{CardPopupPrefabPath}을 기본 배치로 덮어씁니다. 프리팹에서 직접 바꾼 배치는 사라집니다.", "덮어쓰기", "취소"))
            {
                return;
            }

            LoadOrCreatePrefab(CardPopupPrefabPath, BuildDefaultCardPopup, true);
            Debug.Log($"[KnightTower] 강화 카드 팝업 프리팹을 기본 배치로 다시 만들었습니다: {CardPopupPrefabPath}");
        }

        [MenuItem("Tools/Knight and Tower/6-3. 보스 체력바 프리팹 기본 배치로 다시 만들기")]
        private static void RebuildBossBarPrefabFromMenu()
        {
            if (!EditorUtility.DisplayDialog("보스 체력바 다시 만들기", $"{BossBarPrefabPath}을 기본 배치로 덮어씁니다. 프리팹에서 직접 바꾼 배치는 사라집니다.", "덮어쓰기", "취소"))
            {
                return;
            }

            LoadOrCreatePrefab(BossBarPrefabPath, BuildDefaultBossBar, true);
            Debug.Log($"[KnightTower] 보스 체력바 프리팹을 기본 배치로 다시 만들었습니다: {BossBarPrefabPath}");
        }

        // 카드 배열을 넘기지 않으면 프로젝트의 강화 카드 에셋을 대상별로 모아 쓴다
        public static bool Setup(UpgradeData[] playerCards, UpgradeData[] towerCards)
        {
            PlayerController player = Object.FindObjectOfType<PlayerController>();
            TowerController tower = Object.FindObjectOfType<TowerController>();
            WaveManager waveManager = Object.FindObjectOfType<WaveManager>();

            if (player == null || tower == null || waveManager == null)
            {
                Debug.LogError("[KnightTower] 씬에 PlayerController·TowerController·WaveManager가 모두 있어야 합니다. 2번 메뉴로 테스트 환경을 먼저 배치하세요.");
                return false;
            }

            RemoveExisting();
            ConfigureWaveManager(waveManager);

            GameObject systems = new GameObject(GameSystemsName);
            Undo.RegisterCreatedObjectUndo(systems, "Create Game Systems");

            UpgradeManager upgradeManager = systems.AddComponent<UpgradeManager>();
            SerializedObject upgradeObject = new SerializedObject(upgradeManager);
            upgradeObject.FindProperty("_player").objectReferenceValue = player;
            upgradeObject.FindProperty("_tower").objectReferenceValue = tower;
            SetArray(upgradeObject.FindProperty("_playerCards"), playerCards ?? FindCards(UpgradeTarget.Player));
            SetArray(upgradeObject.FindProperty("_towerCards"), towerCards ?? FindCards(UpgradeTarget.Tower));
            upgradeObject.ApplyModifiedPropertiesWithoutUndo();

            GameManager gameManager = systems.AddComponent<GameManager>();
            SetReferences(gameManager, ("_waveManager", waveManager), ("_upgradeManager", upgradeManager), ("_player", player), ("_tower", tower));

            UpgradeTestDriver driver = systems.AddComponent<UpgradeTestDriver>();
            SetReferences(driver, ("_upgradeManager", upgradeManager), ("_player", player), ("_tower", tower));

            BuildHud(gameManager);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            return true;
        }

        private static void RemoveExisting()
        {
            UIManager[] uiManagers = Object.FindObjectsOfType<UIManager>();

            for (int i = 0; i < uiManagers.Length; i++)
            {
                Undo.DestroyObjectImmediate(uiManagers[i].gameObject);
            }

            ResultUI[] results = Object.FindObjectsOfType<ResultUI>();

            for (int i = 0; i < results.Length; i++)
            {
                Undo.DestroyObjectImmediate(results[i].gameObject);
            }

            BossStatusUI[] bossBars = Object.FindObjectsOfType<BossStatusUI>();

            for (int i = 0; i < bossBars.Length; i++)
            {
                Undo.DestroyObjectImmediate(bossBars[i].gameObject);
            }

            UpgradeCardUI[] cardPopups = Object.FindObjectsOfType<UpgradeCardUI>();

            for (int i = 0; i < cardPopups.Length; i++)
            {
                Undo.DestroyObjectImmediate(cardPopups[i].gameObject);
            }

            RemoveComponents<UpgradeTestDriver>();
            RemoveComponents<GameManager>();
            RemoveComponents<UpgradeManager>();
        }

        // 우리가 만든 GameSystems 오브젝트면 통째로, 아니면 컴포넌트만 지운다
        private static void RemoveComponents<T>() where T : Component
        {
            T[] components = Object.FindObjectsOfType<T>();

            for (int i = 0; i < components.Length; i++)
            {
                if (components[i] == null)
                {
                    continue;
                }

                if (components[i].gameObject.name == GameSystemsName)
                {
                    Undo.DestroyObjectImmediate(components[i].gameObject);
                }
                else
                {
                    Undo.DestroyObjectImmediate(components[i]);
                }
            }
        }

        // 웨이브 시작과 다음 웨이브 진행은 GameManager가 맡으므로 자동 진행을 끈다
        private static void ConfigureWaveManager(WaveManager waveManager)
        {
            SerializedObject waveObject = new SerializedObject(waveManager);
            waveObject.FindProperty("startOnPlay").boolValue = false;
            waveObject.FindProperty("autoAdvance").boolValue = false;
            waveObject.ApplyModifiedPropertiesWithoutUndo();
        }

        private static UpgradeData[] FindCards(UpgradeTarget target)
        {
            List<UpgradeData> cards = new List<UpgradeData>();
            string[] guids = AssetDatabase.FindAssets("t:UpgradeData");

            for (int i = 0; i < guids.Length; i++)
            {
                UpgradeData card = AssetDatabase.LoadAssetAtPath<UpgradeData>(AssetDatabase.GUIDToAssetPath(guids[i]));

                if (card != null && card.Target == target)
                {
                    cards.Add(card);
                }
            }

            return cards.ToArray();
        }

        // HUD 프리팹을 씬에 꺼내고 씬의 GameManager를 연결한다. 배치는 프리팹에서 고친다
        private static void BuildHud(GameManager gameManager)
        {
            GameObject hud = InstantiatePrefab(LoadOrCreatePrefab(HudPrefabPath, BuildDefaultHud, false));
            GameObject cardPopup = InstantiatePrefab(LoadOrCreatePrefab(CardPopupPrefabPath, BuildDefaultCardPopup, false));
            GameObject bossBar = InstantiatePrefab(LoadOrCreatePrefab(BossBarPrefabPath, BuildDefaultBossBar, false));
            GameObject result = new GameObject("ResultPanel");
            Undo.RegisterCreatedObjectUndo(result, "Create Result Panel");
            ResultUI resultUI = result.AddComponent<ResultUI>();
            SetReferences(hud.GetComponent<UIManager>(), ("_gameManager", gameManager), ("_upgradeCards", cardPopup.GetComponent<UpgradeCardUI>()), ("_result", resultUI), ("_bossStatus", bossBar.GetComponent<BossStatusUI>()));
            EnsureEventSystem();
        }

        private static GameObject InstantiatePrefab(GameObject prefab)
        {
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            Undo.RegisterCreatedObjectUndo(instance, "Create " + prefab.name);
            return instance;
        }

        private static GameObject LoadOrCreatePrefab(string path, Func<GameObject> buildDefault, bool rebuild)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);

            if (prefab != null && !rebuild)
            {
                return prefab;
            }

            EnsureFolder(HudFolder);
            GameObject temporary = buildDefault();
            prefab = PrefabUtility.SaveAsPrefabAsset(temporary, path);
            Object.DestroyImmediate(temporary);
            return prefab;
        }

        // 카드 클릭에 필요하다. 입력은 Input System 패키지를 쓰므로 InputSystemUIInputModule을 붙인다
        private static void EnsureEventSystem()
        {
            if (Object.FindObjectOfType<EventSystem>() != null)
            {
                return;
            }

            GameObject eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            Undo.RegisterCreatedObjectUndo(eventSystem, "Create EventSystem");
        }

        // 기본 배치 강화 카드 팝업. 화면을 어둡게 덮고 가운데에 카드 3장을 둔다. 자체 Canvas로 HUD 위에 그린다
        // 기본 배치 보스 체력바. 화면 위쪽 가운데(타워 패널 아래), 보스 이름은 막대 위 라벨, 자체 Canvas로 HUD 바로 위에 그린다
        private static GameObject BuildDefaultBossBar()
        {
            LoadDefaultAssets();
            GameObject canvasObject = CreateCanvasObject("BossHealthBar", 11);
            Vector2 topCenter = new Vector2(0.5f, 1f);

            GameObject frameObject = new GameObject("Frame", typeof(RectTransform));
            frameObject.transform.SetParent(canvasObject.transform, false);
            RectTransform frame = frameObject.GetComponent<RectTransform>();
            frame.anchorMin = topCenter;
            frame.anchorMax = topCenter;
            frame.pivot = topCenter;
            frame.anchoredPosition = new Vector2(0f, -205f);
            frame.sizeDelta = new Vector2(900f, 60f);

            GaugeUI gauge = CreateGauge(frame, "HealthGauge", "보스", new Vector2(0f, -32f), new Vector2(900f, 24f), new Color(0.85f, 0.2f, 0.2f), true);
            Text nameText = gauge.transform.Find("Label").GetComponent<Text>();

            BossStatusUI view = canvasObject.AddComponent<BossStatusUI>();
            SetReferences(view, ("_root", frameObject), ("_nameText", nameText), ("_healthGauge", gauge));
            return canvasObject;
        }

        private static GameObject BuildDefaultCardPopup()
        {
            LoadDefaultAssets();
            GameObject popupObject = CreateCanvasObject("UpgradeCardPopup", 20);
            Transform root = popupObject.transform;

            Image overlay = CreateImage(root, "Overlay", new Color(0f, 0f, 0f, 0.65f), TopLeft, TopLeft, Vector2.zero, Vector2.zero);
            Stretch(overlay.rectTransform);
            overlay.sprite = null;
            overlay.raycastTarget = true;

            Vector2 topCenter = new Vector2(0.5f, 1f);
            Text title = CreateText(overlay.transform, "Title", "레벨 업! 강화를 하나 고르세요", 44, Vector2.zero, new Vector2(1200f, 60f), TextAnchor.MiddleCenter, Color.white);
            RectTransform titleRect = title.rectTransform;
            titleRect.anchorMin = topCenter;
            titleRect.anchorMax = topCenter;
            titleRect.pivot = topCenter;
            titleRect.anchoredPosition = new Vector2(0f, -170f);
            title.fontStyle = FontStyle.Bold;

            UpgradeCardSlotUI[] slots = new UpgradeCardSlotUI[3];

            for (int i = 0; i < slots.Length; i++)
            {
                slots[i] = CreateCardSlot(overlay.transform, $"Card{i + 1}", new Vector2((i - 1) * 420f, -30f));
            }

            UpgradeCardUI popup = popupObject.AddComponent<UpgradeCardUI>();
            SerializedObject popupObjectData = new SerializedObject(popup);
            popupObjectData.FindProperty("_root").objectReferenceValue = overlay.gameObject;
            popupObjectData.FindProperty("_titleText").objectReferenceValue = title;
            SerializedProperty slotList = popupObjectData.FindProperty("_slots");
            slotList.arraySize = slots.Length;

            for (int i = 0; i < slots.Length; i++)
            {
                slotList.GetArrayElementAtIndex(i).objectReferenceValue = slots[i];
            }

            popupObjectData.ApplyModifiedPropertiesWithoutUndo();
            return popupObject;
        }

        // 카드 한 장: 배경(버튼), 대상·종류, 이름, 설명
        private static UpgradeCardSlotUI CreateCardSlot(Transform parent, string name, Vector2 position)
        {
            Vector2 center = new Vector2(0.5f, 0.5f);
            Image background = CreateImage(parent, name, new Color(0.2f, 0.32f, 0.5f, 0.95f), center, center, position, new Vector2(360f, 460f));
            background.raycastTarget = true;
            Button button = background.gameObject.AddComponent<Button>();
            button.targetGraphic = background;

            Text category = CreateText(background.transform, "CategoryText", "기사 · 능력치 강화", 24, new Vector2(24f, -28f), new Vector2(312f, 34f), TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.35f));
            Text title = CreateText(background.transform, "NameText", "체력 강화", 40, new Vector2(24f, -90f), new Vector2(312f, 60f), TextAnchor.MiddleCenter, Color.white);
            title.fontStyle = FontStyle.Bold;
            Text description = CreateText(background.transform, "DescriptionText", "최대 체력 +20%", 28, new Vector2(24f, -180f), new Vector2(312f, 250f), TextAnchor.UpperCenter, new Color(0.9f, 0.9f, 0.9f));
            description.horizontalOverflow = HorizontalWrapMode.Wrap;

            UpgradeCardSlotUI slot = background.gameObject.AddComponent<UpgradeCardSlotUI>();
            SetReferences(slot, ("_categoryText", category), ("_nameText", title), ("_descriptionText", description), ("_background", background));
            return slot;
        }

        private static void LoadDefaultAssets()
        {
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        }

        private static GameObject CreateCanvasObject(string name, int sortingOrder)
        {
            GameObject canvasObject = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            return canvasObject;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            int slash = path.LastIndexOf('/');
            string parent = path.Substring(0, slash);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(slash + 1));
        }

        // 기본 배치 HUD. 프리팹 저장용으로 만든 뒤 지운다
        private static GameObject BuildDefaultHud()
        {
            LoadDefaultAssets();
            GameObject canvasObject = CreateCanvasObject("InGameUI", 10);
            Transform root = canvasObject.transform;

            WaveStatusUI waveStatus = BuildWavePanel(root);
            TowerStatusUI towerStatus = BuildTowerPanel(root);
            PlayerStatusUI playerStatus = BuildPlayerPanel(root);

            UIManager uiManager = canvasObject.AddComponent<UIManager>();
            SetReferences(uiManager, ("_font", _font), ("_playerStatus", playerStatus), ("_towerStatus", towerStatus), ("_waveStatus", waveStatus));
            return canvasObject;
        }

        // 좌상단: 웨이브, 남은 적, 준비 카운트다운
        private static WaveStatusUI BuildWavePanel(Transform root)
        {
            RectTransform panel = CreateImage(root, "WavePanel", PanelColor, TopLeft, TopLeft, new Vector2(30f, -30f), new Vector2(420f, 140f)).rectTransform;
            Text wave = CreateText(panel, "WaveText", "WAVE 1 / 10", 36, new Vector2(16f, -10f), new Vector2(388f, 46f), TextAnchor.MiddleLeft, Color.white);
            Text remaining = CreateText(panel, "RemainingText", "남은 적 0", 26, new Vector2(16f, -58f), new Vector2(388f, 34f), TextAnchor.MiddleLeft, Color.white);
            Text ready = CreateText(panel, "ReadyText", "다음 웨이브까지 5", 26, new Vector2(16f, -96f), new Vector2(388f, 34f), TextAnchor.MiddleLeft, new Color(1f, 0.85f, 0.35f));

            WaveStatusUI view = panel.gameObject.AddComponent<WaveStatusUI>();
            SetReferences(view, ("_waveText", wave), ("_remainingText", remaining), ("_readyText", ready));
            return view;
        }

        // 중앙 상단: 타워 체력, 특수능력·쿨타임, 능력치 레벨
        private static TowerStatusUI BuildTowerPanel(Transform root)
        {
            Vector2 topCenter = new Vector2(0.5f, 1f);
            RectTransform panel = CreateImage(root, "TowerPanel", PanelColor, topCenter, topCenter, new Vector2(0f, -20f), new Vector2(760f, 170f)).rectTransform;
            GaugeUI health = CreateGauge(panel, "HealthGauge", "타워", new Vector2(20f, -44f), new Vector2(620f, 28f), new Color(0.95f, 0.75f, 0.25f), true);
            Text skill = CreateText(panel, "SkillText", "특수능력 없음", 24, new Vector2(20f, -90f), new Vector2(620f, 32f), TextAnchor.MiddleLeft, Color.white);
            Text stats = CreateText(panel, "StatText", "체력 Lv0  공격력 Lv0  공격 속도 Lv0", 22, new Vector2(20f, -128f), new Vector2(620f, 30f), TextAnchor.MiddleLeft, new Color(0.85f, 0.85f, 0.85f));
            CooldownSlotUI slot = CreateSlot(panel, "SkillSlot", "Q", "특수능력", new Vector2(656f, -46f), 88f);

            TowerStatusUI view = panel.gameObject.AddComponent<TowerStatusUI>();
            SetReferences(view, ("_healthGauge", health), ("_skillText", skill), ("_skillSlot", slot), ("_statText", stats));
            return view;
        }

        // 좌하단: 레벨·경험치, 체력, 특수능력, 능력치 레벨 / 하단 중앙: 스킬 쿨타임 4칸
        private static PlayerStatusUI BuildPlayerPanel(Transform root)
        {
            Vector2 bottomLeft = Vector2.zero;
            RectTransform panel = CreateImage(root, "PlayerPanel", PanelColor, bottomLeft, bottomLeft, new Vector2(30f, 30f), new Vector2(600f, 230f)).rectTransform;
            Text level = CreateText(panel, "LevelText", "Lv 1", 32, new Vector2(20f, -10f), new Vector2(140f, 40f), TextAnchor.MiddleLeft, Color.white);
            GaugeUI experience = CreateGauge(panel, "ExperienceGauge", "경험치", new Vector2(160f, -40f), new Vector2(420f, 18f), new Color(0.35f, 0.6f, 1f), false);
            GaugeUI health = CreateGauge(panel, "HealthGauge", "기사", new Vector2(20f, -100f), new Vector2(560f, 24f), new Color(0.3f, 0.8f, 0.4f), true);
            Text boon = CreateText(panel, "BoonText", "특수능력 없음", 26, new Vector2(20f, -136f), new Vector2(560f, 36f), TextAnchor.MiddleLeft, new Color(1f, 0.85f, 0.35f));
            Text stats = CreateText(panel, "StatText", "체력 Lv0  이동 Lv0  어그로 Lv0  공격력 Lv0", 22, new Vector2(20f, -180f), new Vector2(560f, 32f), TextAnchor.MiddleLeft, new Color(0.85f, 0.85f, 0.85f));

            Vector2 bottomCenter = new Vector2(0.5f, 0f);
            RectTransform skillBar = CreateImage(root, "SkillBar", PanelColor, bottomCenter, bottomCenter, new Vector2(0f, 30f), new Vector2(488f, 132f)).rectTransform;
            CooldownSlotUI basicAttack = CreateSlot(skillBar, "BasicAttackSlot", "좌클릭", "기본 공격", new Vector2(16f, -16f), 100f);
            CooldownSlotUI shield = CreateSlot(skillBar, "ShieldSlot", "우클릭", "방패", new Vector2(132f, -16f), 100f);
            CooldownSlotUI slam = CreateSlot(skillBar, "SlamSlot", "E", "찍기", new Vector2(248f, -16f), 100f);
            CooldownSlotUI lance = CreateSlot(skillBar, "LanceSlot", "Shift", "랜스", new Vector2(364f, -16f), 100f);

            PlayerStatusUI view = panel.gameObject.AddComponent<PlayerStatusUI>();
            SetReferences(view, ("_levelText", level), ("_experienceGauge", experience), ("_healthGauge", health),
                ("_basicAttackSlot", basicAttack), ("_shieldSlot", shield), ("_slamSlot", slam), ("_lanceSlot", lance),
                ("_boonText", boon), ("_statText", stats));
            return view;
        }

        // BattleHUD와 같은 막대: 테두리 배경, 흰 잔상, 채움(앵커로 길이 조절), 막대 위 좌측 라벨·우측 값
        private static GaugeUI CreateGauge(Transform parent, string name, string label, Vector2 position, Vector2 size, Color fillColor, bool useTrail)
        {
            RectTransform root = CreateRect(parent, name, position, size);
            RectTransform back = CreateBarPart(root, "Back", GaugeBackColor, new Vector2(-3f, -3f), new Vector2(3f, 3f));
            RectTransform trail = CreateBarPart(root, "Trail", new Color(1f, 1f, 1f, 0.8f), Vector2.zero, Vector2.zero);
            RectTransform fill = CreateBarPart(root, "Fill", fillColor, Vector2.zero, Vector2.zero);
            back.SetAsFirstSibling();

            Text labelText = CreateText(root, "Label", label, GaugeFontSize, new Vector2(0f, 30f), new Vector2(size.x, 28f), TextAnchor.LowerLeft, Color.white);
            Text value = CreateText(root, "Value", "0 / 0", GaugeFontSize, new Vector2(0f, 30f), new Vector2(size.x, 28f), TextAnchor.LowerRight, Color.white);
            labelText.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.8f);
            value.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.8f);

            GaugeUI gauge = root.gameObject.AddComponent<GaugeUI>();
            SetReferences(gauge, ("_fill", fill), ("_trail", trail), ("_valueText", value));
            SerializedObject gaugeObject = new SerializedObject(gauge);
            gaugeObject.FindProperty("_useTrail").boolValue = useTrail;
            gaugeObject.ApplyModifiedPropertiesWithoutUndo();
            return gauge;
        }

        private static RectTransform CreateRect(Transform parent, string name, Vector2 position, Vector2 size)
        {
            GameObject rectObject = new GameObject(name, typeof(RectTransform));
            rectObject.transform.SetParent(parent, false);
            RectTransform rect = rectObject.GetComponent<RectTransform>();
            rect.anchorMin = TopLeft;
            rect.anchorMax = TopLeft;
            rect.pivot = TopLeft;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        // 부모를 채우는 단색 이미지. 왼쪽 기준이라 anchorMax.x로 길이를 조절한다
        private static RectTransform CreateBarPart(RectTransform parent, string name, Color color, Vector2 offsetMin, Vector2 offsetMax)
        {
            GameObject partObject = new GameObject(name, typeof(RectTransform), typeof(Image));
            partObject.transform.SetParent(parent, false);
            RectTransform rect = partObject.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            Image image = partObject.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return rect;
        }

        private static CooldownSlotUI CreateSlot(Transform parent, string name, string keyLabel, string skillName, Vector2 position, float size)
        {
            Image back = CreateImage(parent, name, new Color(0.22f, 0.24f, 0.3f, 0.95f), TopLeft, TopLeft, position, new Vector2(size, size));
            CreateText(back.transform, "SkillName", skillName, Mathf.RoundToInt(size * 0.2f), new Vector2(0f, -size * 0.3f), new Vector2(size, size * 0.3f), TextAnchor.MiddleCenter, Color.white);
            Image cover = CreateImage(back.transform, "CooldownCover", new Color(0f, 0f, 0f, 0.65f), TopLeft, TopLeft, Vector2.zero, Vector2.zero);
            Stretch(cover.rectTransform);
            cover.type = Image.Type.Filled;
            cover.fillMethod = Image.FillMethod.Radial360;
            cover.fillOrigin = (int)Image.Origin360.Top;
            cover.fillClockwise = false;
            cover.fillAmount = 0f;
            Text remaining = CreateText(back.transform, "RemainingText", string.Empty, Mathf.RoundToInt(size * 0.4f), new Vector2(0f, -size * 0.2f), new Vector2(size, size * 0.5f), TextAnchor.MiddleCenter, Color.white);
            Text key = CreateText(back.transform, "KeyText", keyLabel, Mathf.RoundToInt(size * 0.16f), new Vector2(6f, -2f), new Vector2(size - 12f, size * 0.22f), TextAnchor.UpperLeft, new Color(1f, 0.85f, 0.35f));
            Text max = CreateText(back.transform, "MaxText", string.Empty, Mathf.RoundToInt(size * 0.16f), new Vector2(6f, -size * 0.76f), new Vector2(size - 12f, size * 0.22f), TextAnchor.LowerRight, new Color(0.8f, 0.8f, 0.8f));
            key.raycastTarget = false;

            CooldownSlotUI slot = back.gameObject.AddComponent<CooldownSlotUI>();
            SetReferences(slot, ("_cooldownFill", cover), ("_remainingText", remaining), ("_maxText", max));
            return slot;
        }

        private static Image CreateImage(Transform parent, string name, Color color, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            GameObject imageObject = new GameObject(name, typeof(RectTransform), typeof(Image));
            imageObject.transform.SetParent(parent, false);
            RectTransform rect = imageObject.GetComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            Image image = imageObject.GetComponent<Image>();
            image.sprite = _sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static Text CreateText(Transform parent, string name, string content, int fontSize, Vector2 position, Vector2 size, TextAnchor alignment, Color color)
        {
            GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(Text));
            textObject.transform.SetParent(parent, false);
            RectTransform rect = textObject.GetComponent<RectTransform>();
            rect.anchorMin = TopLeft;
            rect.anchorMax = TopLeft;
            rect.pivot = TopLeft;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            Text text = textObject.GetComponent<Text>();
            text.font = _font;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = color;
            text.text = content;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void SetArray(SerializedProperty property, UpgradeData[] values)
        {
            property.arraySize = values.Length;

            for (int i = 0; i < values.Length; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
        }

        private static void SetReferences(Object target, params (string Name, Object Value)[] references)
        {
            SerializedObject serializedObject = new SerializedObject(target);

            for (int i = 0; i < references.Length; i++)
            {
                serializedObject.FindProperty(references[i].Name).objectReferenceValue = references[i].Value;
            }

            serializedObject.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
#endif