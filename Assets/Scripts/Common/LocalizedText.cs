using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KnightTower
{
    /// <summary>
    /// 고정 글자(버튼 이름, 슬롯 이름 등)를 번역 키로 표시한다. 같은 오브젝트의 TextMeshPro 또는 UI Text에 쓴다.
    /// 언어가 바뀌면 자동으로 다시 쓴다. 코드에서 만든 글자는 LocalizedText.Bind(글자, "키")로 붙인다.
    /// 숫자 등 실행 중에 바뀌는 글자에는 붙이지 말고, 그 글자를 쓰는 코드에서 Loc.Format을 쓴다.
    /// </summary>
    [DisallowMultipleComponent]
    public class LocalizedText : MonoBehaviour
    {
        [SerializeField] string key;
        [Tooltip("번역표에 키가 없을 때 보일 글자(비워 두면 키 이름)")]
        [SerializeField] string fallback;

        TMP_Text tmp;
        Text legacy;

        public string Key
        {
            get => key;
            set { key = value; Apply(); }
        }

        public static LocalizedText Bind(Component text, string key, string fallback = null)
        {
            if (text == null) return null;
            var loc = text.GetComponent<LocalizedText>();
            if (loc == null) loc = text.gameObject.AddComponent<LocalizedText>();
            loc.fallback = fallback;
            loc.Key = key;
            return loc;
        }

        /// <summary>
        /// 프리팹에 고정으로 적힌 글자를 한꺼번에 연결한다. root 아래 글자 중 내용이 번역표 원본(ko)과 똑같고,
        /// 키가 prefixes 중 하나로 시작하는 것에 LocalizedText를 붙인다. 이미 붙은 글자는 건너뛴다.
        /// 프리팹을 다시 만들어도 실행할 때 다시 연결되므로 프리팹을 따로 고칠 필요가 없다.
        /// 코드가 실행 중에 바꾸는 글자(제목 "일시정지/설정" 등)는 이 함수보다 먼저 Bind로 직접 연결할 것.
        /// </summary>
        public static int BindChildren(Transform root, params string[] prefixes)
        {
            if (root == null) return 0;
            int count = 0;
            foreach (var t in root.GetComponentsInChildren<TMP_Text>(true))
                if (TryBindByText(t, t.text, prefixes)) count++;
            foreach (var t in root.GetComponentsInChildren<Text>(true))
                if (TryBindByText(t, t.text, prefixes)) count++;
            return count;
        }

        static bool TryBindByText(Component text, string content, string[] prefixes)
        {
            if (text.GetComponent<LocalizedText>() != null || string.IsNullOrEmpty(content)) return false;
            string key = Loc.FindKeyBySource(content.Trim(), prefixes);
            if (key == null) return false;
            Bind(text, key);
            return true;
        }

        /// <summary>버튼 라벨(자식 글자)에 붙인다.</summary>
        public static LocalizedText BindButton(Button button, string key, string fallback = null)
        {
            if (button == null) return null;
            Component text = button.GetComponentInChildren<TMP_Text>(true);
            if (text == null) text = button.GetComponentInChildren<Text>(true);
            return Bind(text, key, fallback);
        }

        void OnEnable()
        {
            Loc.Changed += Apply;
            Apply();
        }

        void OnDisable() => Loc.Changed -= Apply;

        public void Apply()
        {
            if (string.IsNullOrEmpty(key)) return;
            if (tmp == null && legacy == null)
            {
                tmp = GetComponent<TMP_Text>();
                if (tmp == null) legacy = GetComponent<Text>();
            }

            string value = Loc.Get(key, string.IsNullOrEmpty(fallback) ? null : fallback);
            if (tmp != null) tmp.text = value;
            else if (legacy != null) legacy.text = value;
        }
    }
}
