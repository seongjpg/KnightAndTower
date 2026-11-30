#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace KnightTower.EditorTools
{
    // 함수 이름이 빈 애니메이션 이벤트를 찾아 콘솔에 알리고, 원하면 지운다
    public static class AnimationEventChecker
    {
        private const string FindMenu = "Tools/Knight and Tower/10. 빈 애니메이션 이벤트 찾기";
        private const string RemoveMenu = "Tools/Knight and Tower/10-1. 빈 애니메이션 이벤트 지우기";

        [MenuItem(FindMenu)]
        private static void Find()
        {
            Scan(false);
        }

        [MenuItem(RemoveMenu)]
        private static void Remove()
        {
            if (EditorUtility.DisplayDialog("빈 애니메이션 이벤트 지우기", "선택한 폴더(없으면 Assets 전체)의 .anim 클립에서 함수 이름이 빈 이벤트를 지웁니다. Ctrl+Z로 되돌릴 수 있습니다.", "지우기", "취소"))
            {
                Scan(true);
            }
        }

        // Project 창에서 고른 폴더(없으면 Assets 전체)의 클립을 검사한다
        private static void Scan(bool remove)
        {
            string[] guids = AssetDatabase.FindAssets("t:AnimationClip", GetSearchFolders());
            HashSet<string> paths = new HashSet<string>();
            int foundCount = 0;
            int removedCount = 0;

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!paths.Add(path))
                {
                    continue;
                }

                bool editable = path.EndsWith(".anim");

                foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (asset is not AnimationClip clip || clip.name.StartsWith("__preview__"))
                    {
                        continue;
                    }

                    AnimationEvent[] events = AnimationUtility.GetAnimationEvents(clip);
                    List<AnimationEvent> kept = new List<AnimationEvent>(events.Length);

                    foreach (AnimationEvent animationEvent in events)
                    {
                        if (!string.IsNullOrWhiteSpace(animationEvent.functionName))
                        {
                            kept.Add(animationEvent);
                            continue;
                        }

                        foundCount++;
                        string note = editable ? string.Empty : " (모델 파일 안의 클립이라 직접 수정 불가. 복제해서 쓰세요)";
                        Debug.LogWarning($"[빈 이벤트] {path} / {clip.name} / {animationEvent.time:0.###}초{note}", clip);
                    }

                    if (remove && editable && kept.Count < events.Length)
                    {
                        Undo.RecordObject(clip, "빈 애니메이션 이벤트 지우기");
                        AnimationUtility.SetAnimationEvents(clip, kept.ToArray());
                        EditorUtility.SetDirty(clip);
                        removedCount += events.Length - kept.Count;
                    }
                }
            }

            if (remove)
            {
                AssetDatabase.SaveAssets();
            }

            string summary = remove ? $"빈 이벤트 {foundCount}개 발견, {removedCount}개 삭제" : $"빈 이벤트 {foundCount}개 발견 (콘솔 경고를 클릭하면 클립이 선택됩니다)";
            Debug.Log($"[빈 이벤트] 클립 {paths.Count}개 파일 검사. {summary}");
        }

        // 선택한 폴더가 있으면 그 폴더들, 없으면 Assets 전체
        private static string[] GetSearchFolders()
        {
            List<string> folders = new List<string>();

            foreach (Object selected in Selection.GetFiltered<Object>(SelectionMode.Assets))
            {
                string path = AssetDatabase.GetAssetPath(selected);
                if (AssetDatabase.IsValidFolder(path))
                {
                    folders.Add(path);
                }
            }

            if (folders.Count == 0)
            {
                folders.Add("Assets");
            }

            return folders.ToArray();
        }
    }
}
#endif