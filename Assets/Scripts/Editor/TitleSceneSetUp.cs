#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using KnightTower.Data;
using KnightTower.UI;
using KnightTower.UI.Title;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace KnightTower.EditorTools
{
    // 타이틀 씬(Assets/Scenes/Title.unity)을 만들고 크레딧 데이터를 연결한다. 빌드 설정에 Title(0번)과 InGame을 등록한다
    public static class TitleSceneSetup
    {
        private const string SceneFolder = "Assets/Scenes";
        private const string TitleScenePath = SceneFolder + "/" + GameConstants.TitleSceneName + ".unity";
        private const string CreditDataFolder = "Assets/KnightTower/Data";
        private const string CreditDataPath = CreditDataFolder + "/CreditData.asset";
        private static readonly Color BackgroundColor = new Color(0.06f, 0.07f, 0.09f, 1f);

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

            SettingsMenu settings = new GameObject("SettingsMenu").AddComponent<SettingsMenu>();
            SerializedObject settingsObject = new SerializedObject(settings);
            settingsObject.FindProperty("inGameButtons").boolValue = false;
            settingsObject.FindProperty("cornerButton").boolValue = false;
            settingsObject.ApplyModifiedPropertiesWithoutUndo();

            CreditsWindow creditsWindow = new GameObject("CreditsWindow").AddComponent<CreditsWindow>();
            SetReference(creditsWindow, "_data", credits);

            TitleMenu title = new GameObject("TitleMenu").AddComponent<TitleMenu>();
            SetReference(title, "_settings", settings);
            SetReference(title, "_credits", creditsWindow);

            EnsureFolder(SceneFolder);
            EditorSceneManager.SaveScene(scene, TitleScenePath);
            RegisterBuildScenes();
            Debug.Log($"[KnightTower] 타이틀 씬을 만들었습니다: {TitleScenePath}. 크레딧 내용은 {CreditDataPath}에 적습니다.");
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