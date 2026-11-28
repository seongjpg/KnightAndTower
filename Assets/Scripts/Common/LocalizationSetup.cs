#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using KnightTower.Data;
using KnightTower.Enemies;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace KnightTower.EditorTools
{
    /// <summary>
    /// 다국어(언어팩) 에디터 도구.
    ///  9.   프리팹(Assets/KnightTower/Prefabs/UI)의 고정 글자에 번역 키(LocalizedText)를 붙인다.
    ///       슬롯 이름·조작 키·보스 라벨처럼 실행 중에 바뀌지 않는 글자만 대상. HUD 프리팹을 다시 만든 뒤에도 자동으로 붙는다.
    ///  9-1. 데이터 에셋(강화 카드·특수능력·적)의 이름·설명 키가 번역표에 없으면 한국어 원문과 함께 줄을 추가한다.
    ///       영어 칸은 비워 두므로 번역표를 열어 채우면 된다(비어 있으면 한국어로 보인다).
    /// 번역표: Assets/KnightTower/Resources/Localization/strings.txt (탭 구분, 구글 시트에 그대로 붙여 넣기 가능)
    /// Editor 폴더가 아닌 곳에 둔 이유: 런타임 어셈블리의 IngameUISetup(#if UNITY_EDITOR)이 이 클래스를 부르기 때문
    /// </summary>
    public static class LocalizationSetup
    {
        public const string TablePath = "Assets/KnightTower/Resources/Localization/strings.txt";
        const string PrefabFolder = "Assets/KnightTower/Prefabs/UI";

        /// <summary>고정 글자로 취급하는 키. 실행 중에 코드가 덮어쓰는 글자(남은 적, 특수능력 없음 등)는 넣지 않는다.</summary>
        static readonly string[] StaticPrefixes = { "hud.slot.", "hud.key.", "hud.label." };

        /// <summary>프리팹을 만드는 코드(IngameUISetup)에서 글자를 만들 때 부른다. 고정 글자면 LocalizedText를 붙인다.</summary>
        public static bool BindIfStatic(Component text, string content)
        {
            if (text == null) return false;
            string key = Loc.FindKeyBySource(content, StaticPrefixes);
            if (key == null) return false;

            var loc = text.GetComponent<LocalizedText>();
            if (loc == null) loc = text.gameObject.AddComponent<LocalizedText>();
            var so = new SerializedObject(loc);
            so.FindProperty("key").stringValue = key;
            so.ApplyModifiedPropertiesWithoutUndo(); // 에디터에서는 글자를 바꾸지 않고 키만 저장(실행하면 언어에 맞게 바뀐다)
            return true;
        }

        [MenuItem("Tools/Knight and Tower/9. 다국어: UI 프리팹 고정 글자에 번역 키 붙이기")]
        static void BindPrefabs()
        {
            Loc.Reload();
            int bound = 0, prefabs = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { PrefabFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                int before = bound;
                foreach (var t in root.GetComponentsInChildren<Text>(true))
                    if (t.GetComponent<LocalizedText>() == null && BindIfStatic(t, t.text)) bound++;
                foreach (var t in root.GetComponentsInChildren<TMP_Text>(true))
                    if (t.GetComponent<LocalizedText>() == null && BindIfStatic(t, t.text)) bound++;
                if (bound > before)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    prefabs++;
                }
                PrefabUtility.UnloadPrefabContents(root);
            }
            Debug.Log($"[Loc] 프리팹 {prefabs}개, 글자 {bound}개에 번역 키를 붙였습니다.");
        }

        [MenuItem("Tools/Knight and Tower/9-1. 다국어: 번역표에 데이터 에셋 키 추가")]
        static void AddDataKeys()
        {
            if (!File.Exists(TablePath))
            {
                Debug.LogError($"[Loc] 번역표가 없습니다: {TablePath}");
                return;
            }

            Loc.Reload();
            int columns = Loc.Languages.Count;
            var lines = new List<string>();

            foreach (var a in LoadAll<UpgradeData>().OrderBy(x => x.name))
            {
                var so = new SerializedObject(a);
                AddRow(lines, columns, $"upgrade.{a.name}.name", so.FindProperty("_displayName").stringValue);
                AddRow(lines, columns, $"upgrade.{a.name}.desc", so.FindProperty("_description").stringValue);
            }
            foreach (var a in LoadAll<BoonData>().OrderBy(x => x.name))
            {
                var so = new SerializedObject(a);
                AddRow(lines, columns, $"boon.{a.name}.name", so.FindProperty("_displayName").stringValue);
                AddRow(lines, columns, $"boon.{a.name}.desc", so.FindProperty("_description").stringValue);
            }
            foreach (var a in LoadAll<EnemyData>().OrderBy(x => x.name))
                AddRow(lines, columns, $"enemy.{a.name}.name", a.displayName);

            if (lines.Count == 0)
            {
                Debug.Log("[Loc] 추가할 데이터 키가 없습니다(모두 번역표에 있음).");
                return;
            }

            string text = File.ReadAllText(TablePath);
            string newline = text.Contains("\r\n") ? "\r\n" : "\n";
            if (!text.EndsWith("\n")) text += newline;
            text += $"# 9-1 메뉴로 추가 ({System.DateTime.Now:yyyy-MM-dd}) — 영어 칸을 채워 주세요{newline}" + string.Join(newline, lines) + newline;
            File.WriteAllText(TablePath, text, new UTF8Encoding(false));
            AssetDatabase.ImportAsset(TablePath);
            Loc.Reload();
            Debug.Log($"[Loc] 번역표에 데이터 키 {lines.Count}줄을 추가했습니다. 영어 칸을 채워 주세요: {TablePath}");
        }

        // 번역표에 없는 키면 "키 <탭> 한국어 <탭>(빈 칸…)" 줄을 만든다
        static void AddRow(List<string> lines, int columns, string key, string source)
        {
            if (string.IsNullOrEmpty(source) || Loc.Has(key)) return;
            var row = new StringBuilder(key).Append('\t').Append(source.Replace("\n", "\\n"));
            for (int i = 1; i < columns; i++) row.Append('\t');
            lines.Add(row.ToString());
        }

        static IEnumerable<T> LoadAll<T>() where T : Object
        {
            foreach (string guid in AssetDatabase.FindAssets("t:" + typeof(T).Name))
            {
                var a = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
                if (a != null) yield return a;
            }
        }
    }
}
#endif
