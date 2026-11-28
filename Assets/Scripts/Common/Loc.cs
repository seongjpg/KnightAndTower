using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace KnightTower
{
    /// <summary>
    /// 다국어(언어팩). 번역표 하나(Resources/Localization/strings.txt, 탭으로 구분)를 읽는다.
    ///   첫 줄: key  ko  en  (언어 코드 열. 언어를 추가하려면 열을 하나 더 붙이면 된다)
    ///   이후 : 키  한국어  English    ('#'으로 시작하는 줄은 주석, 칸 안의 \n은 줄바꿈)
    /// - Get("키"): 현재 언어 → 없으면 첫 번째 언어(ko) → 그래도 없으면 fallback(또는 키 자체)
    /// - Format("키", 값…): {0} 자리에 값을 넣는다
    /// - Data(키, 에셋 값): 데이터 에셋(카드·특수능력·적 이름)용. 첫 번째 언어는 항상 에셋에 적힌 값을 쓴다
    /// - 언어를 바꾸면 Changed 이벤트가 나가고 Version이 올라간다(UI가 다시 그릴 때 쓴다)
    /// 고른 언어는 PlayerPrefs(kt.settings.language)에 저장된다. 처음에는 시스템 언어(한국어가 아니면 영어).
    /// </summary>
    public static class Loc
    {
        const string TablePath = "Localization/strings";
        const string PrefKey = "kt.settings.language";

        static bool loaded;
        static readonly List<string> languages = new List<string>();
        static readonly Dictionary<string, string[]> table = new Dictionary<string, string[]>();
        static int current;

        /// <summary>언어가 바뀔 때마다 1씩 오른다. 글자를 캐시하는 UI는 이 값이 바뀌면 다시 만든다.</summary>
        public static int Version { get; private set; }

        public static event Action Changed;

        /// <summary>번역표에 있는 언어 코드(ko, en …). 순서 = 번역표 열 순서</summary>
        public static IReadOnlyList<string> Languages { get { Load(); return languages; } }

        public static string Language { get { Load(); return languages.Count > 0 ? languages[current] : "ko"; } }

        /// <summary>첫 번째 언어(원본). 데이터 에셋에 적힌 글자가 이 언어다.</summary>
        public static bool IsSourceLanguage { get { Load(); return current == 0; } }

        public static void SetLanguage(string code)
        {
            Load();
            int index = languages.IndexOf(code);
            if (index < 0 || index == current) return;
            current = index;
            PlayerPrefs.SetString(PrefKey, code);
            PlayerPrefs.Save();
            Version++;
            Changed?.Invoke();
        }

        /// <summary>언어 이름(해당 언어로 쓴 이름. 예: 한국어, English) — 번역표의 lang.name 줄</summary>
        public static string LanguageName(string code)
        {
            Load();
            int index = languages.IndexOf(code);
            if (index >= 0 && table.TryGetValue("lang.name", out var row) && index < row.Length && !string.IsNullOrEmpty(row[index]))
                return row[index];
            return code;
        }

        public static string Get(string key, string fallback = null)
        {
            Load();
            if (!string.IsNullOrEmpty(key) && table.TryGetValue(key, out var row))
            {
                if (current < row.Length && !string.IsNullOrEmpty(row[current])) return row[current];
                if (row.Length > 0 && !string.IsNullOrEmpty(row[0])) return row[0];
            }
            return fallback ?? key;
        }

        public static string Format(string key, params object[] args)
        {
            string format = Get(key);
            try { return string.Format(CultureInfo.InvariantCulture, format, args); }
            catch (FormatException)
            {
                Debug.LogWarning($"[Loc] '{key}' 번역의 {{0}} 자리 표시가 잘못됐습니다: {format}");
                return format;
            }
        }

        /// <summary>
        /// 데이터 에셋 글자. 원본 언어(ko)면 에셋 값 그대로, 다른 언어면 번역표의 키 → 없으면 에셋 값.
        /// 그래서 기획자가 에셋에서 한글을 고치면 한국어 화면에 바로 반영된다.
        /// </summary>
        public static string Data(string key, string sourceValue)
        {
            Load();
            if (current == 0) return sourceValue;
            if (table.TryGetValue(key, out var row) && current < row.Length && !string.IsNullOrEmpty(row[current])) return row[current];
            return sourceValue;
        }

        public static bool Has(string key) { Load(); return table.ContainsKey(key); }

        /// <summary>원본 언어(ko) 글자가 text와 같은 키를 찾는다(prefix로 시작하는 키만). 에디터 도구가 프리팹 글자에 키를 붙일 때 쓴다.</summary>
        public static string FindKeyBySource(string text, params string[] prefixes)
        {
            Load();
            if (string.IsNullOrEmpty(text)) return null;
            foreach (var pair in table)
            {
                if (pair.Value.Length == 0 || pair.Value[0] != text) continue;
                if (prefixes == null || prefixes.Length == 0) return pair.Key;
                foreach (string p in prefixes)
                    if (pair.Key.StartsWith(p, StringComparison.Ordinal)) return pair.Key;
            }
            return null;
        }

        /// <summary>번역표를 다시 읽는다(에디터에서 표를 고친 뒤 플레이 중에 반영할 때).</summary>
        public static void Reload()
        {
            string lang = loaded ? Language : null;
            loaded = false;
            Load();
            if (lang != null) current = Mathf.Max(0, languages.IndexOf(lang));
            Version++;
            Changed?.Invoke();
        }

        static void Load()
        {
            if (loaded) return;
            loaded = true;
            languages.Clear();
            table.Clear();
            current = 0;

            var asset = Resources.Load<TextAsset>(TablePath);
            if (asset == null)
            {
                Debug.LogWarning($"[Loc] 번역표(Resources/{TablePath}.txt)가 없어 한국어 원문만 표시합니다.");
                languages.Add("ko");
                return;
            }

            Parse(asset.text);
            if (languages.Count == 0) languages.Add("ko");

            string saved = PlayerPrefs.GetString(PrefKey, string.Empty);
            int index = languages.IndexOf(saved);
            if (index < 0) index = languages.IndexOf(Application.systemLanguage == SystemLanguage.Korean ? "ko" : "en");
            current = Mathf.Max(0, index);
        }

        static void Parse(string text)
        {
            string[] lines = text.Replace("\r\n", "\n").Split('\n');
            bool header = true;
            foreach (string raw in lines)
            {
                if (string.IsNullOrWhiteSpace(raw) || raw.StartsWith("#")) continue;
                string[] cells = raw.Split('\t');
                if (header)
                {
                    header = false;
                    for (int i = 1; i < cells.Length; i++)
                    {
                        string code = cells[i].Trim();
                        if (code.Length > 0) languages.Add(code);
                    }
                    continue;
                }

                string key = cells[0].Trim();
                if (key.Length == 0) continue;
                var row = new string[languages.Count];
                for (int i = 0; i < row.Length; i++)
                    row[i] = i + 1 < cells.Length ? cells[i + 1].Replace("\\n", "\n") : string.Empty;
                if (table.ContainsKey(key)) Debug.LogWarning($"[Loc] 번역표에 같은 키가 두 번 있습니다: {key}");
                table[key] = row;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            loaded = false;
            Changed = null;
        }
    }
}
