#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using KnightTower.Data;
using KnightTower.UI;
using KnightTower.UI.Title;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace KnightTower.EditorTools
{
    // 타이틀 씬(Assets/Scenes/Title.unity)을 만들고 타이틀 UI 프리팹·크레딧 데이터를 연결한다. 빌드 설정에 Title(0번)과 InGame을 등록한다
    public static class TitleSceneSetup
    {
        private const string SceneFolder = "Assets/Scenes";
        private const string TitleScenePath = SceneFolder + "/" + GameConstants.TitleSceneName + ".unity";
        private const string CreditDataFolder = "Assets/KnightTower/Data";
        private const string CreditDataPath = CreditDataFolder + "/CreditData.asset";
        private const string TitlePrefabFolder = "Assets/KnightTower/Prefabs/UI";
        private const string TitlePrefabPath = TitlePrefabFolder + "/TitleUI.prefab";
        private const string CreditsPrefabPath = TitlePrefabFolder + "/CreditsWindow.prefab";
        private static readonly Color BackgroundColor = new Color(0.06f, 0.07f, 0.09f, 1f);
        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

        [MenuItem("Tools/Knight and Tower/9. 타이틀 씬 만들기")]
        private static void CreateTitleScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(TitleScenePath) != null
                && !EditorUtility.DisplayDialog("타이틀 씬 다시 만들기", $"{TitleScenePath}을 새로 만들어 덮어씁니다.", "덮어쓰기", "취소"))
            {
                return;
            }

            CreditData credits = LoadOrCreateCreditData();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateCamera();

            GameObject settingsPrefab = KnightTowerUiSetup.LoadOrCreateSettingsPrefab(false);
            SettingsMenu settings = ((GameObject)PrefabUtility.InstantiatePrefab(settingsPrefab)).GetComponent<SettingsMenu>();
            SerializedObject settingsObject = new SerializedObject(settings);
            settingsObject.FindProperty("inGameButtons").boolValue = false;
            settingsObject.FindProperty("cornerButton").boolValue = false;
            settingsObject.ApplyModifiedPropertiesWithoutUndo();

            GameObject creditsPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CreditsPrefabPath);

            if (creditsPrefab == null)
            {
                creditsPrefab = BuildCreditsPrefab(credits);
            }

            CreditsWindow creditsWindow = ((GameObject)PrefabUtility.InstantiatePrefab(creditsPrefab)).GetComponent<CreditsWindow>();
            SetReference(creditsWindow, "_data", credits);

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(TitlePrefabPath);

            if (prefab == null)
            {
                prefab = BuildTitlePrefab();
            }

            TitleMenu title = ((GameObject)PrefabUtility.InstantiatePrefab(prefab)).GetComponent<TitleMenu>();
            SetReference(title, "_settings", settings);
            SetReference(title, "_credits", creditsWindow);

            EnsureFolder(SceneFolder);
            EditorSceneManager.SaveScene(scene, TitleScenePath);
            RegisterBuildScenes();
            Debug.Log($"[KnightTower] 타이틀 씬을 만들었습니다: {TitleScenePath}. 크레딧 내용은 {CreditDataPath}에 적습니다.");
        }

        [MenuItem("Tools/Knight and Tower/9-2. 타이틀 UI 프리팹 기본 배치로 다시 만들기")]
        private static void RebuildTitlePrefab()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(TitlePrefabPath) != null
                && !EditorUtility.DisplayDialog("타이틀 UI 다시 만들기", $"{TitlePrefabPath}을 기본 배치로 덮어씁니다. 프리팹에서 직접 바꾼 배치는 사라집니다.", "덮어쓰기", "취소"))
            {
                return;
            }

            BuildTitlePrefab();
            Debug.Log($"[KnightTower] 타이틀 UI 프리팹을 기본 배치로 만들었습니다: {TitlePrefabPath}. 씬의 TitleUI가 이 프리팹 인스턴스면 바로 반영됩니다.");
        }

        // 기본 배치(1920×1080 기준): 가운데 제목·부제, 그 아래 세로 버튼 4개. 글자만 있는 버튼(UiFactory.Button)
        private static GameObject BuildTitlePrefab()
        {
            GameObject root = new GameObject("TitleUI");
            TitleMenu menu = root.AddComponent<TitleMenu>();
            RectTransform canvas = UiFactory.Canvas(root.transform, "TitleCanvas", 100);
            Image background = UiFactory.Fill(canvas, "Background", BackgroundColor, 0f, true);

            TextMeshProUGUI title = UiFactory.Label(canvas, "Title", "나이트 앤 타워", 96, TextAlignmentOptions.Center, UiFactory.TextColor,
                Center, Center, new Vector2(0f, 230f), new Vector2(1400f, 130f));
            title.fontStyle = FontStyles.Bold;
            UiFactory.Label(canvas, "Subtitle", "Knight & Tower", 30, TextAlignmentOptions.Center, UiFactory.SelectedColor,
                Center, Center, new Vector2(0f, 140f), new Vector2(1000f, 44f));

            Vector2 buttonSize = new Vector2(340f, 64f);
            float step = 84f;
            Button start = UiFactory.Button(canvas, "Start", "게임 시작", Center, Center, new Vector2(0f, 10f), buttonSize, null, 26f);
            UiFactory.MarkPrimary(start);
            Button settings = UiFactory.Button(canvas, "Settings", "설정", Center, Center, new Vector2(0f, 10f - step), buttonSize, null, 26f);
            Button credits = UiFactory.Button(canvas, "Credits", "크레딧", Center, Center, new Vector2(0f, 10f - step * 2f), buttonSize, null, 26f);
            Button quit = UiFactory.Button(canvas, "Quit", "게임 종료", Center, Center, new Vector2(0f, 10f - step * 3f), buttonSize, null, 26f);

            SerializedObject menuObject = new SerializedObject(menu);
            menuObject.FindProperty("_startButton").objectReferenceValue = start;
            menuObject.FindProperty("_settingsButton").objectReferenceValue = settings;
            menuObject.FindProperty("_creditsButton").objectReferenceValue = credits;
            menuObject.FindProperty("_quitButton").objectReferenceValue = quit;
            menuObject.FindProperty("_background").objectReferenceValue = background;
            menuObject.ApplyModifiedPropertiesWithoutUndo();

            EnsureFolder(TitlePrefabFolder);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, TitlePrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        [MenuItem("Tools/Knight and Tower/9-3. 크레딧 창 프리팹 기본 배치로 다시 만들기")]
        private static void RebuildCreditsPrefab()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(CreditsPrefabPath) != null
                && !EditorUtility.DisplayDialog("크레딧 창 다시 만들기", $"{CreditsPrefabPath}을 기본 배치로 덮어씁니다. 프리팹에서 직접 바꾼 배치는 사라집니다.", "덮어쓰기", "취소"))
            {
                return;
            }

            BuildCreditsPrefab(LoadOrCreateCreditData());
            Debug.Log($"[KnightTower] 크레딧 창 프리팹을 기본 배치로 만들었습니다: {CreditsPrefabPath}. 씬의 크레딧 창이 이 프리팹 인스턴스면 바로 반영됩니다.");
        }

        // 창·제목·스크롤 목록(Content)·닫기 버튼. 목록 항목은 실행 때 CreditData로 채운다
        private static GameObject BuildCreditsPrefab(CreditData credits)
        {
            GameObject root = new GameObject("CreditsWindow");
            CreditsWindow window = root.AddComponent<CreditsWindow>();
            window.BuildDefaultLayout();
            SetReference(window, "_data", credits);
            EnsureFolder(TitlePrefabFolder);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, CreditsPrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        [MenuItem("Tools/Knight and Tower/9-1. 빌드 설정에 Title·InGame 등록")]
        private static void RegisterBuildScenesFromMenu()
        {
            RegisterBuildScenes();
        }

        // Title을 0번(첫 실행 씬), InGame을 1번으로 두고 나머지 등록 씬은 뒤에 그대로 둔다
        private static void RegisterBuildScenes()
        {
            string titlePath = FindScenePath(GameConstants.TitleSceneName);
            string inGamePath = FindScenePath(GameConstants.InGameSceneName);
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>();

            if (titlePath != null)
            {
                scenes.Add(new EditorBuildSettingsScene(titlePath, true));
            }

            if (inGamePath != null)
            {
                scenes.Add(new EditorBuildSettingsScene(inGamePath, true));
            }

            EditorBuildSettingsScene[] existing = EditorBuildSettings.scenes;

            for (int i = 0; i < existing.Length; i++)
            {
                if (existing[i].path != titlePath && existing[i].path != inGamePath)
                {
                    scenes.Add(existing[i]);
                }
            }

            EditorBuildSettings.scenes = scenes.ToArray();

            if (inGamePath == null)
            {
                Debug.LogWarning($"[KnightTower] '{GameConstants.InGameSceneName}' 씬을 찾지 못했습니다. 인게임 씬을 {GameConstants.InGameSceneName}.unity 이름으로 저장한 뒤 9-1번 메뉴를 실행하세요.");
                return;
            }

            Debug.Log($"[KnightTower] 빌드 설정 등록: 0 {titlePath}, 1 {inGamePath}");
        }

        private static void CreateCamera()
        {
            GameObject cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = BackgroundColor;
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
        }

        private static CreditData LoadOrCreateCreditData()
        {
            CreditData data = AssetDatabase.LoadAssetAtPath<CreditData>(CreditDataPath);

            if (data != null)
            {
                return data;
            }

            EnsureFolder(CreditDataFolder);
            data = ScriptableObject.CreateInstance<CreditData>();
            AssetDatabase.CreateAsset(data, CreditDataPath);
            AssetDatabase.SaveAssets();
            return data;
        }

        private static string FindScenePath(string sceneName)
        {
            string[] guids = AssetDatabase.FindAssets(sceneName + " t:Scene");

            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);

                if (Path.GetFileNameWithoutExtension(path) == sceneName)
                {
                    return path;
                }
            }

            return null;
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

        private static void SetReference(Object target, string propertyName, Object value)
        {
            SerializedObject serializedObject = new SerializedObject(target);
            serializedObject.FindProperty(propertyName).objectReferenceValue = value;
            serializedObject.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
#endif