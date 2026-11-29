#if UNITY_EDITOR
using System.IO;
using KnightTower.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace KnightTower.EditorTools
{
    /// <summary>
    /// 메뉴: Tools > Knight and Tower
    ///  7. 설정창 추가 (현재 씬) — 설정·일시정지 창(SettingsMenu 프리팹). 테스트 씬 배치(2·3번)에는 자동으로 들어간다
    ///  7-1. 설정창 프리팹 기본 배치로 다시 만들기 — Prefabs/UI/SettingsMenu.prefab (배치는 이 프리팹에서 고친다)
    ///  8. 한글 폰트(TextMeshPro) 설정 — TMP 기본 리소스를 가져오고 한글 폰트가 있는지 확인
    /// </summary>
    public static class KnightTowerUiSetup
    {
        [MenuItem("Tools/Knight and Tower/7. 설정창 추가 (현재 씬)")]
        static void Menu()
        {
            bool added = AddSettingsMenu();
            Debug.Log(added ? "[KnightTower] 설정창을 추가했습니다. 플레이 중 우측 상단 '설정' 버튼 또는 ESC로 엽니다."
                            : "[KnightTower] 이 씬에는 이미 설정창이 있습니다.");
        }

        [MenuItem("Tools/Knight and Tower/7-1. 설정창 프리팹 기본 배치로 다시 만들기")]
        static void RebuildSettingsPrefab()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(SettingsPrefabPath) != null
                && !EditorUtility.DisplayDialog("설정창 프리팹 다시 만들기", $"{SettingsPrefabPath}을 기본 배치로 덮어씁니다. 프리팹에서 직접 바꾼 배치는 사라집니다.", "덮어쓰기", "취소"))
                return;
            LoadOrCreateSettingsPrefab(true);
            Debug.Log($"[KnightTower] 설정창 프리팹을 기본 배치로 만들었습니다: {SettingsPrefabPath}. 씬의 설정창이 이 프리팹 인스턴스면 바로 반영됩니다.");
        }

        public const string SettingsPrefabPath = "Assets/KnightTower/Prefabs/UI/SettingsMenu.prefab";

        /// <summary>설정창 프리팹을 불러온다. 없거나 rebuild면 기본 배치로 새로 만든다.</summary>
        public static GameObject LoadOrCreateSettingsPrefab(bool rebuild)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SettingsPrefabPath);
            if (prefab != null && !rebuild) return prefab;

            var root = new GameObject("SettingsMenu");
            root.AddComponent<SettingsMenu>().BuildDefaultLayout();
            EnsureFolder(Path.GetDirectoryName(SettingsPrefabPath).Replace('\\', '/'));
            prefab = PrefabUtility.SaveAsPrefabAsset(root, SettingsPrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            string parent = path.Substring(0, slash);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(slash + 1));
        }

        const string FontPath = "Assets/KnightTower/Resources/Fonts/NanumGothic.ttf";

        [MenuItem("Tools/Knight and Tower/8. 한글 폰트(TextMeshPro) 설정")]
        static void SetupFont()
        {
            // 1) TMP 기본 리소스(셰이더·설정). 없으면 글자가 안 보이거나 분홍색으로 나온다
            if (AssetDatabase.FindAssets("t:TMP_Settings").Length == 0)
            {
                string pkg = Path.Combine(Path.GetFullPath("Packages/com.unity.textmeshpro"), "Package Resources", "TMP Essential Resources.unitypackage");
                if (File.Exists(pkg))
                {
                    AssetDatabase.ImportPackage(pkg, false);
                    Debug.Log("[KnightTower] TMP 기본 리소스(TMP Essential Resources)를 가져왔습니다.");
                }
                else if (!EditorApplication.ExecuteMenuItem("Window/TextMeshPro/Import TMP Essential Resources"))
                {
                    Debug.LogWarning("[KnightTower] TMP 기본 리소스를 자동으로 가져오지 못했습니다. Window > TextMeshPro > Import TMP Essential Resources를 눌러 주세요.");
                }
            }
            else
            {
                Debug.Log("[KnightTower] TMP 기본 리소스는 이미 있습니다.");
            }

            // 2) 한글 폰트
            var ttf = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            if (ttf != null)
                Debug.Log($"[KnightTower] 한글 폰트 확인: {FontPath}. 실행 중 TextMeshPro 동적 폰트로 바뀌어 쓰입니다. 다른 폰트로 바꾸려면 이 파일을 교체하거나 Resources/Fonts/UIFont(TMP 폰트 에셋)를 넣으세요.");
            else
                Debug.LogWarning($"[KnightTower] {FontPath}가 없습니다. 한글 TTF를 이 경로(Resources/Fonts/NanumGothic.ttf)에 넣어 주세요.");
        }

        /// <summary>씬에 SettingsMenu가 없으면 추가. 추가했으면 true.</summary>
        public static bool AddSettingsMenu()
        {
#if UNITY_2023_1_OR_NEWER
            if (Object.FindFirstObjectByType<SettingsMenu>() != null) return false;
#else
            if (Object.FindObjectOfType<SettingsMenu>() != null) return false;
#endif
            var go = (GameObject)PrefabUtility.InstantiatePrefab(LoadOrCreateSettingsPrefab(false));
            Undo.RegisterCreatedObjectUndo(go, "Create Settings Menu");
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            return true;
        }
    }
}
#endif