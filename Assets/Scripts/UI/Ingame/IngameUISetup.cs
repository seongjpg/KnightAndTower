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
using TMPro;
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
        private const float SkillSlotX = 154f;
        private const float SkillSlotY = -86f;
        private const float SkillSlotSize = 64f;
        private const float SkillSlotStep = 74f;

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

            //UpgradeTestDriver driver = systems.AddComponent<UpgradeTestDriver>();
            //SetReferences(driver, ("_upgradeManager", upgradeManager), ("_player", player), ("_tower", tower));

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

            //RemoveComponents<UpgradeTestDriver>();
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
        // 기본 배치 보스 체력바 (2026-11-27 시안): 화면 아래 가운데 빨간 막대, 보스 이름은 막대 위 왼쪽. 자체 Canvas로 HUD 바로 위에 그린다
        private static GameObject BuildDefaultBossBar()
        {
            LoadDefaultAssets();
            GameObject canvasObject = CreateCanvasObject("BossHealthBar", 11);
            Vector2 bottomCenter = new Vector2(0.5f, 0f);

            GameObject frameObject = new GameObject("Frame", typeof(RectTransform));
            frameObject.transform.SetParent(canvasObject.transform, false);
            RectTransform frame = frameObject.GetComponent<RectTransform>();
            frame.anchorMin = bottomCenter;
            frame.anchorMax = bottomCenter;
            frame.pivot = bottomCenter;
            frame.anchoredPosition = new Vector2(0f, 84f);
            frame.sizeDelta = new Vector2(808f, 56f);

            GaugeUI gauge = CreateGauge(frame, "HealthGauge", "보스", new Vector2(0f, -30f), new Vector2(808f, 26f), new Color(0.92f, 0.25f, 0.25f), true, true, false);
            Text nameText = gauge.transform.Find("Label").GetComponent<Text>();

            BossStatusUI view = canvasObject.AddComponent<BossStatusUI>();
            SetReferences(view, ("_root", frameObject), ("_nameText", nameText), ("_healthGauge", gauge));
            return canvasObject;
        }

        // 기본 배치 강화 카드 팝업 (2026-11-27 시안): 가운데 카드 3장, 카드는 테두리 + 배경 이미지 + 이름 칸 + 설명 칸. 자체 Canvas로 HUD 위에 그린다
        private static GameObject BuildDefaultCardPopup()
        {
            LoadDefaultAssets();
            GameObject popupObject = CreateCanvasObject("UpgradeCardPopup", 20);
            Transform root = popupObject.transform;

            Image overlay = CreateImage(root, "Overlay", new Color(0f, 0f, 0f, 0.45f), TopLeft, TopLeft, Vector2.zero, Vector2.zero);
            Stretch(overlay.rectTransform);
            overlay.sprite = null;
            overlay.raycastTarget = true;

            Vector2 topCenter = new Vector2(0.5f, 1f);
            TextMeshProUGUI title = CreateTmpText(overlay.transform, "Title", "레벨 업! 강화를 하나 고르세요", 44, Vector2.zero, new Vector2(1200f, 60f), Color.white);
            RectTransform titleRect = title.rectTransform;
            titleRect.anchorMin = topCenter;
            titleRect.anchorMax = topCenter;
            titleRect.pivot = topCenter;
            titleRect.anchoredPosition = new Vector2(0f, -110f);
            title.fontStyle = FontStyles.Bold;
            AddOutline(title);

            UpgradeCardSlotUI[] slots = new UpgradeCardSlotUI[3];

            for (int i = 0; i < slots.Length; i++)
            {
                slots[i] = CreateCardSlot(overlay.transform, $"Card{i + 1}", new Vector2((i - 1) * 615f, 0f));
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

        // 카드 한 장(세로 3단): 위 이름 칸 92 · 가운데 카드 이미지 260×260(비율 유지) · 아래 설명 칸 172(어두운 반투명, 가운데 정렬). 회색 테두리(버튼) 안에 대상별 색 배경. 글자는 외곽선
        private static UpgradeCardSlotUI CreateCardSlot(Transform parent, string name, Vector2 position)
        {
            Vector2 center = new Vector2(0.5f, 0.5f);
            Vector2 size = new Vector2(455f, 607f);
            Image frame = CreateImage(parent, name, new Color(0.4f, 0.4f, 0.4f, 1f), center, center, position, size);
            frame.type = Image.Type.Sliced;
            frame.raycastTarget = true;
            Button button = frame.gameObject.AddComponent<Button>();
            button.targetGraphic = frame;

            Image background = CreateImage(frame.transform, "Background", Color.white, TopLeft, TopLeft, Vector2.zero, Vector2.zero);
            Inset(background.rectTransform, 9f, 9f, 9f, 9f);

            Image artwork = CreateImage(background.transform, "Artwork", Color.white, TopLeft, TopLeft, Vector2.zero, Vector2.zero);
            artwork.sprite = null;
            artwork.preserveAspect = true;
            artwork.enabled = false;
            // 이름 칸과 설명 칸 사이 가운데에 고정 크기로 둔다(글자와 겹치지 않게)
            RectTransform artworkRect = artwork.rectTransform;
            artworkRect.anchorMin = new Vector2(0.5f, 1f);
            artworkRect.anchorMax = new Vector2(0.5f, 1f);
            artworkRect.pivot = new Vector2(0.5f, 1f);
            artworkRect.anchoredPosition = new Vector2(0f, -124f);
            artworkRect.sizeDelta = new Vector2(260f, 260f);

            Image namePanel = CreateImage(frame.transform, "NamePanel", new Color(1f, 1f, 1f, 0.35f), TopLeft, TopLeft, Vector2.zero, Vector2.zero);
            namePanel.type = Image.Type.Sliced;
            RectTransform nameRect = namePanel.rectTransform;
            nameRect.anchorMin = new Vector2(0f, 1f);
            nameRect.anchorMax = new Vector2(1f, 1f);
            nameRect.pivot = new Vector2(0.5f, 1f);
            nameRect.offsetMin = new Vector2(18f, -110f);
            nameRect.offsetMax = new Vector2(-18f, -18f);

            Image descriptionPanel = CreateImage(frame.transform, "DescriptionPanel", new Color(0f, 0f, 0f, 0.4f), TopLeft, TopLeft, Vector2.zero, Vector2.zero);
            descriptionPanel.type = Image.Type.Sliced;
            RectTransform descriptionRect = descriptionPanel.rectTransform;
            descriptionRect.anchorMin = new Vector2(0f, 0f);
            descriptionRect.anchorMax = new Vector2(1f, 0f);
            descriptionRect.pivot = new Vector2(0.5f, 0f);
            descriptionRect.offsetMin = new Vector2(18f, 18f);
            descriptionRect.offsetMax = new Vector2(-18f, 190f);

            TextMeshProUGUI title = CreateTmpText(namePanel.transform, "NameText", "Card Name", 46, Vector2.zero, Vector2.zero, Color.white);
            Stretch(title.rectTransform);
            title.fontStyle = FontStyles.Bold;
            AddOutline(title);

            TextMeshProUGUI description = CreateTmpText(descriptionPanel.transform, "DescriptionText", "Subscribe card ability", 30, Vector2.zero, Vector2.zero, Color.white);
            Inset(description.rectTransform, 20f, 20f, 16f, 16f);
            description.enableWordWrapping = true;
            description.overflowMode = TextOverflowModes.Truncate;
            AddOutline(description);

            UpgradeCardSlotUI slot = frame.gameObject.AddComponent<UpgradeCardSlotUI>();
            SetReferences(slot, ("_nameText", title), ("_descriptionText", description), ("_background", background), ("_artwork", artwork));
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
        // 기본 배치 HUD (2026-11-27 시안): 좌상단 원형 타워 체력, 그 오른쪽에 기사 체력·경험치 막대, 아래 스킬 슬롯. 웨이브 정보는 위쪽 가운데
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

        // 위쪽 가운데: 웨이브, 남은 적, 준비 카운트다운 (배경 없이 외곽선 글자)
        private static WaveStatusUI BuildWavePanel(Transform root)
        {
            Vector2 topCenter = new Vector2(0.5f, 1f);
            RectTransform panel = CreateRect(root, "WavePanel", Vector2.zero, new Vector2(600f, 130f));
            panel.anchorMin = topCenter;
            panel.anchorMax = topCenter;
            panel.pivot = topCenter;
            panel.anchoredPosition = new Vector2(0f, -14f);

            TextMeshProUGUI wave = CreateTmpText(panel, "WaveText", "WAVE 1 / 10", 34, new Vector2(0f, 0f), new Vector2(600f, 44f), Color.white);
            TextMeshProUGUI remaining = CreateTmpText(panel, "RemainingText", "남은 적 0", 22, new Vector2(0f, -46f), new Vector2(600f, 30f), Color.white);
            TextMeshProUGUI ready = CreateTmpText(panel, "ReadyText", "다음 웨이브까지 5", 24, new Vector2(0f, -80f), new Vector2(600f, 32f), new Color(1f, 0.85f, 0.35f));
            AddOutline(wave);
            AddOutline(remaining);
            AddOutline(ready);

            WaveStatusUI view = panel.gameObject.AddComponent<WaveStatusUI>();
            SetReferences(view, ("_waveText", wave), ("_remainingText", remaining), ("_readyText", ready));
            return view;
        }

        // 좌상단 원형: 노란 바깥 링 = 타워 체력(줄면 링이 줄어듦), 가운데 원 = 타워 특수능력(Q) 슬롯. 체력 숫자는 원 아래. TowerPanel은 화면 전체를 덮는 묶음이라 프리팹에서 통째로 옮길 수 있다
        private static TowerStatusUI BuildTowerPanel(Transform root)
        {
            RectTransform panel = CreateRect(root, "TowerPanel", Vector2.zero, Vector2.zero);
            Stretch(panel);
            Vector2 circlePosition = new Vector2(18f, -18f);
            float diameter = 120f;
            float ringWidth = 10f;

            GaugeUI health = CreateRingGauge(panel, "HealthGauge", circlePosition, diameter, ringWidth, new Color(1f, 0.86f, 0.1f));
            Sprite circle = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            CooldownSlotUI slot = CreateSlot(panel, "TowerSkillSlot", "Q", "타워", circlePosition + new Vector2(ringWidth, -ringWidth), diameter - ringWidth * 2f, circle);
            Image icon = CreateSkillIcon(slot.transform);

            TowerStatusUI view = panel.gameObject.AddComponent<TowerStatusUI>();
            SetReferences(view, ("_healthGauge", health), ("_skillSlot", slot), ("_skillIcon", icon));
            return view;
        }

        // 원형 타워 체력 오른쪽: 기사 체력(초록)·경험치(파랑) 막대와 레벨, 그 아래 스킬 슬롯 5칸(기본 공격·찍기 | 방패·랜스·돌진)과 특수능력 글자. 타워 특수능력(Q)은 원형 타워 체력 가운데
        private static PlayerStatusUI BuildPlayerPanel(Transform root)
        {
            RectTransform panel = CreateRect(root, "PlayerPanel", Vector2.zero, Vector2.zero);
            Stretch(panel);
            GaugeUI health = CreateGauge(panel, "PlayerHealthGauge", null, new Vector2(150f, -36f), new Vector2(540f, 20f), new Color(0.3f, 0.92f, 0.3f), true, true, true);
            GaugeUI experience = CreateGauge(panel, "ExperienceGauge", null, new Vector2(150f, -64f), new Vector2(490f, 12f), new Color(0.12f, 0.5f, 0.95f), false, false, false);
            Text level = CreateText(panel, "LevelText", "Lv 1", 20, new Vector2(650f, -56f), new Vector2(90f, 28f), TextAnchor.MiddleLeft, Color.white);
            AddOutline(level);

            CooldownSlotUI basicAttack = CreateSlot(panel, "BasicAttackSlot", "좌클릭", "기본 공격", new Vector2(SkillSlotX, SkillSlotY), SkillSlotSize);
            CooldownSlotUI slam = CreateSlot(panel, "SlamSlot", "E", "찍기", new Vector2(SkillSlotX + SkillSlotStep, SkillSlotY), SkillSlotSize);
            CooldownSlotUI shield = CreateSlot(panel, "ShieldSlot", "우클릭", "방패", new Vector2(SkillSlotX + SkillSlotStep * 2f + 12f, SkillSlotY), SkillSlotSize);
            CooldownSlotUI lance = CreateSlot(panel, "LanceSlot", "Shift", "랜스", new Vector2(SkillSlotX + SkillSlotStep * 3f + 12f, SkillSlotY), SkillSlotSize);
            CooldownSlotUI charge = CreateSlot(panel, "ChargeSlot", "Space", "돌진", new Vector2(SkillSlotX + SkillSlotStep * 4f + 12f, SkillSlotY), SkillSlotSize);

            Text boon = CreateText(panel, "BoonText", "특수능력 없음", 20, new Vector2(SkillSlotX, SkillSlotY - SkillSlotSize - 8f), new Vector2(520f, 28f), TextAnchor.MiddleLeft, new Color(1f, 0.85f, 0.35f));
            AddOutline(boon);

            PlayerStatusUI view = panel.gameObject.AddComponent<PlayerStatusUI>();
            SetReferences(view, ("_levelText", level), ("_experienceGauge", experience), ("_healthGauge", health),
                ("_basicAttackSlot", basicAttack), ("_shieldSlot", shield), ("_slamSlot", slam), ("_lanceSlot", lance), ("_chargeSlot", charge),
                ("_boonText", boon));
            return view;
        }

        // 링 게이지: 어두운 바탕 원, 흰 잔상, 노란 채움(Image Filled Radial 360)을 겹치고, 가운데는 위에 올리는 Q 슬롯이 가려 링만 보이게 한다. 값은 원 아래 글자
        private static GaugeUI CreateRingGauge(Transform parent, string name, Vector2 position, float diameter, float ringWidth, Color ringColor)
        {
            Sprite circle = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            RectTransform root = CreateRect(parent, name, position, new Vector2(diameter, diameter));

            CreateCirclePart(root, "Back", circle, new Color(0.12f, 0.12f, 0.12f, 0.9f), 0f, false);
            Image trail = CreateCirclePart(root, "Trail", circle, new Color(1f, 1f, 1f, 0.85f), 0f, true);
            Image fill = CreateCirclePart(root, "Fill", circle, ringColor, 0f, true);

            Text value = CreateText(root, "Value", "0 / 0", 18, new Vector2(0f, -diameter - 4f), new Vector2(diameter, 24f), TextAnchor.MiddleCenter, Color.white);
            AddOutline(value);

            GaugeUI gauge = root.gameObject.AddComponent<GaugeUI>();
            SetReferences(gauge, ("_fill", fill.rectTransform), ("_trail", trail.rectTransform), ("_valueText", value));
            SerializedObject gaugeObject = new SerializedObject(gauge);
            gaugeObject.FindProperty("_fillMode").enumValueIndex = (int)GaugeFillMode.ImageFill;
            gaugeObject.ApplyModifiedPropertiesWithoutUndo();
            return gauge;
        }

        private static Image CreateCirclePart(RectTransform parent, string name, Sprite circle, Color color, float inset, bool isFilled)
        {
            Image image = CreateImage(parent, name, color, TopLeft, TopLeft, Vector2.zero, Vector2.zero);
            image.sprite = circle;
            Inset(image.rectTransform, inset, inset, inset, inset);

            if (isFilled)
            {
                image.type = Image.Type.Filled;
                image.fillMethod = Image.FillMethod.Radial360;
                image.fillOrigin = (int)Image.Origin360.Top;
                image.fillClockwise = false;
            }

            return image;
        }

        // BattleHUD와 같은 막대: 테두리 배경, 흰 잔상, 채움(앵커로 길이 조절). label이 있으면 막대 위 왼쪽에, 값은 막대 위 오른쪽 또는 막대 안 가운데에 둔다
        private static GaugeUI CreateGauge(Transform parent, string name, string label, Vector2 position, Vector2 size, Color fillColor, bool useTrail, bool showValue, bool valueInside)
        {
            RectTransform root = CreateRect(parent, name, position, size);
            RectTransform back = CreateBarPart(root, "Back", GaugeBackColor, new Vector2(-2f, -2f), new Vector2(2f, 2f));
            RectTransform trail = CreateBarPart(root, "Trail", new Color(1f, 1f, 1f, 0.8f), Vector2.zero, Vector2.zero);
            RectTransform fill = CreateBarPart(root, "Fill", fillColor, Vector2.zero, Vector2.zero);
            back.SetAsFirstSibling();

            if (label != null)
            {
                Text labelText = CreateText(root, "Label", label, GaugeFontSize, new Vector2(0f, 30f), new Vector2(size.x, 28f), TextAnchor.LowerLeft, Color.white);
                AddOutline(labelText);
            }

            Text value = null;

            if (showValue && valueInside)
            {
                value = CreateText(root, "Value", "0 / 0", Mathf.Max(10, Mathf.RoundToInt(size.y * 0.8f)), Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter, Color.white);
                Stretch(value.rectTransform);
                AddOutline(value);
            }
            else if (showValue)
            {
                value = CreateText(root, "Value", "0 / 0", GaugeFontSize, new Vector2(0f, 30f), new Vector2(size.x, 28f), TextAnchor.LowerRight, Color.white);
                AddOutline(value);
            }

            GaugeUI gauge = root.gameObject.AddComponent<GaugeUI>();
            SetReferences(gauge, ("_fill", fill), ("_trail", trail), ("_valueText", value));
            SerializedObject gaugeObject = new SerializedObject(gauge);
            gaugeObject.FindProperty("_useTrail").boolValue = useTrail;
            gaugeObject.ApplyModifiedPropertiesWithoutUndo();
            return gauge;
        }

        // 크게 쓰는 글자(카드, 웨이브)는 TMP로 만든다. 레거시 Text는 웹 빌드에서 큰 크기의 한글이 그려지지 않는다
        private static TextMeshProUGUI CreateTmpText(Transform parent, string name, string content, int fontSize, Vector2 position, Vector2 size, Color color)
        {
            GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(parent, false);
            RectTransform rect = textObject.GetComponent<RectTransform>();
            rect.anchorMin = TopLeft;
            rect.anchorMax = TopLeft;
            rect.pivot = TopLeft;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
            text.font = UIFont.Font;
            text.fontSize = fontSize;
            text.alignment = TextAlignmentOptions.Center;
            text.color = color;
            text.text = content;
            text.enableWordWrapping = false;
            text.overflowMode = TextOverflowModes.Overflow;
            text.raycastTarget = false;
            return text;
        }

        private static void AddOutline(Graphic text)
        {
            text.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.85f);
        }

        // 부모를 채우되 왼쪽·오른쪽·위·아래를 안쪽으로 띄운다
        private static void Inset(RectTransform rect, float left, float right, float top, float bottom)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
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

        // 특수능력 아이콘. 슬롯 원 모양으로 잘리고, 쿨타임 덮개·글자 아래(맨 앞 자식)에 깔린다. 특수능력에 아이콘이 없으면 숨는다
        private static Image CreateSkillIcon(Transform slot)
        {
            slot.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            Image icon = CreateImage(slot, "SkillIcon", Color.white, TopLeft, TopLeft, Vector2.zero, Vector2.zero);
            Stretch(icon.rectTransform);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            icon.enabled = false;
            icon.transform.SetAsFirstSibling();
            return icon;
        }

        // 스킬 슬롯. shape를 넘기면(원 스프라이트 등) 배경과 쿨타임 덮개를 그 모양으로 만든다
        private static CooldownSlotUI CreateSlot(Transform parent, string name, string keyLabel, string skillName, Vector2 position, float size, Sprite shape = null)
        {
            Image back = CreateImage(parent, name, new Color(0.22f, 0.24f, 0.3f, shape != null ? 1f : 0.95f), TopLeft, TopLeft, position, new Vector2(size, size));

            if (shape != null)
            {
                back.sprite = shape;
            }

            CreateText(back.transform, "SkillName", skillName, Mathf.RoundToInt(size * 0.2f), new Vector2(0f, -size * 0.3f), new Vector2(size, size * 0.3f), TextAnchor.MiddleCenter, Color.white);
            Image cover = CreateImage(back.transform, "CooldownCover", new Color(0f, 0f, 0f, 0.65f), TopLeft, TopLeft, Vector2.zero, Vector2.zero);
            Stretch(cover.rectTransform);
            cover.type = Image.Type.Filled;
            cover.fillMethod = Image.FillMethod.Radial360;
            cover.fillOrigin = (int)Image.Origin360.Top;
            cover.fillClockwise = false;
            cover.fillAmount = 0f;

            if (shape != null)
            {
                cover.sprite = shape;
            }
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
            LocalizationSetup.BindIfStatic(text, content); // 다국어: 고정 글자(슬롯 이름 등)면 번역 키를 붙인다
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