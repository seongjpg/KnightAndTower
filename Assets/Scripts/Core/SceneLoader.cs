using KnightTower.Audio;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace KnightTower.Core
{
    // 씬 전환 공용 처리. 설정 저장·일시정지 해제·소리 정지 뒤 씬을 불러온다. 빌드 설정에 없는 씬도 에디터에서는 경로로 불러온다
    public static class SceneLoader
    {
        public static void ReloadActiveScene()
        {
            Scene scene = SceneManager.GetActiveScene();
            PrepareLeave();
#if UNITY_EDITOR
            if (scene.buildIndex < 0)
            {
                UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(scene.path, new LoadSceneParameters(LoadSceneMode.Single));
                return;
            }
#endif
            SceneManager.LoadScene(scene.buildIndex);
        }

        public static void LoadTitle()
        {
            Load(GameConstants.TitleSceneName);
        }

        public static void LoadInGame()
        {
            Load(GameConstants.InGameSceneName);
        }

        public static void Load(string sceneName)
        {
            if (Application.CanStreamedLevelBeLoaded(sceneName))
            {
                PrepareLeave();
                SceneManager.LoadScene(sceneName);
                return;
            }
#if UNITY_EDITOR
            string path = FindScenePathInEditor(sceneName);

            if (path != null)
            {
                PrepareLeave();
                UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Single));
                return;
            }
#endif
            Debug.LogError($"[SceneLoader] '{sceneName}' 씬을 찾을 수 없습니다. 씬 파일 이름을 확인하고 빌드 설정(File > Build Settings)에 등록하세요.");
        }

        public static void Quit()
        {
            GameSettings.Flush();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private static void PrepareLeave()
        {
            GameSettings.Flush();
            GamePause.Clear();
            SoundPlayer.StopAll();
        }

#if UNITY_EDITOR
        private static string FindScenePathInEditor(string sceneName)
        {
            string[] guids = UnityEditor.AssetDatabase.FindAssets(sceneName + " t:Scene");

            for (int i = 0; i < guids.Length; i++)
            {
                string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[i]);

                if (System.IO.Path.GetFileNameWithoutExtension(path) == sceneName)
                {
                    return path;
                }
            }

            return null;
        }
#endif
    }
}