using System.Text;
using KnightTower.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace KnightTower.UI.Title
{
    // 크레딧 창. 설정창과 같은 톤(UIFactory)으로 런타임에 만들고, CreditData의 저작자 표시 목록을 스크롤로 보여 준다. 닫기 버튼이나 ESC로 닫는다
    public class CreditsWindow : MonoBehaviour
    {
        private const float PanelWidth = 900f;
        private const float PanelHeight = 760f;
        private const float MarginX = 56f;
        private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        private static readonly Vector2 MiddleLeft = new Vector2(0f, 0.5f);
        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

        [SerializeField] private CreditData _data;
        [SerializeField] private int _sortingOrder = 150;

        private GameObject _window;
        private RectTransform _content;
        private readonly StringBuilder _builder = new StringBuilder();
        private bool _releaseEscape;

        public bool IsOpen => _window != null && _window.activeSelf;

        private void Awake()
        {
            UIFactory.EnsureEventSystem();
            Build();
            _window.SetActive(false);
        }

        private void Update()
        {
            if (IsOpen && EscapePressed())
            {
                Close();
            }
        }

        // 같은 프레임에 설정창이 ESC를 받지 않도록 차단 해제는 모든 Update가 끝난 뒤에 한다
        private void LateUpdate()
        {
            if (_releaseEscape)
            {
                _releaseEscape = false;
                SettingsMenu.EscapeBlocked = false;
            }
        }

        private void OnDestroy()
        {
            SettingsMenu.EscapeBlocked = false;
        }

        // 열려 있는 동안에는 ESC가 설정창을 열지 않고 이 창을 닫는다
        public void Open()
        {
            RefillEntries(); // 설정에서 언어를 바꿨을 수 있으므로 열 때마다 다시 쓴다
            _window.SetActive(true);
            SettingsMenu.EscapeBlocked = true;
        }

        public void Close()
        {
            _window.SetActive(false);
            _releaseEscape = true;
        }

        private void Build()
        {
            RectTransform canvas = UIFactory.Canvas(transform, "CreditsCanvas", _sortingOrder);
            Image overlay = UIFactory.Fill(canvas, "Window", new Color(0f, 0f, 0f, 0.55f), 0f, true);
            _window = overlay.gameObject;

            RectTransform panel = UIFactory.Rect(overlay.transform, "Panel", Center, Center, Vector2.zero, new Vector2(PanelWidth, PanelHeight));
            UIFactory.Fill(panel, "Background", UIFactory.PanelColor, 0f, true);
            LocalizedText.Bind(UIFactory.Label(panel, "Title", string.Empty, 34, TextAlignmentOptions.Center, UIFactory.TextColor,
                new Vector2(0.5f, 1f), Center, new Vector2(0f, -44f), new Vector2(PanelWidth, 50f)), "title.credits");

            float y = 96f;
            LocalizedText.Bind(UIFactory.Label(panel, "Header", string.Empty, 24, TextAlignmentOptions.Left, UIFactory.SelectedColor,
                TopLeft, MiddleLeft, new Vector2(MarginX - 8f, -y), new Vector2(300f, 36f)), "credits.attribution");
            RectTransform line = UIFactory.Rect(panel, "Line", TopLeft, MiddleLeft, new Vector2(MarginX - 8f, -(y + 22f)),
                new Vector2(PanelWidth - 2f * (MarginX - 8f), 2f));
            line.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.12f);

            float listTop = y + 40f;
            float listHeight = PanelHeight - listTop - 100f;
            _content = BuildScrollList(panel, new Vector2(MarginX, -listTop), new Vector2(PanelWidth - 2f * MarginX, listHeight));
            FillEntries();

            Button close = UIFactory.Button(panel, "Close", string.Empty, new Vector2(0.5f, 0f), Center, new Vector2(0f, 50f), new Vector2(200f, 52f), Close);
            LocalizedText.BindButton(close, "ui.close");
            close.targetGraphic.color = UIFactory.SelectedColor;
            close.GetComponentInChildren<TMP_Text>().color = UIFactory.DarkTextColor;
        }

        // 마우스 휠·드래그로 세로 스크롤되는 목록. 항목 높이는 글자 양에 맞춰 자동으로 정해진다
        private static RectTransform BuildScrollList(RectTransform panel, Vector2 position, Vector2 size)
        {
            RectTransform area = UIFactory.Rect(panel, "List", TopLeft, TopLeft, position, size);
            Image viewportImage = UIFactory.Fill(area, "Viewport", new Color(0f, 0f, 0f, 0.2f), 0f, true);
            RectTransform viewport = viewportImage.rectTransform;
            viewport.gameObject.AddComponent<RectMask2D>();

            RectTransform content = UIFactory.Rect(viewport, "Content", TopLeft, TopLeft, Vector2.zero, new Vector2(0f, 0f));
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = Vector2.zero;

            VerticalLayoutGroup layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(20, 20, 16, 16);
            layout.spacing = 18f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            ScrollRect scroll = area.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;
            return content;
        }

        private void RefillEntries()
        {
            for (int i = _content.childCount - 1; i >= 0; i--)
            {
                Destroy(_content.GetChild(i).gameObject);
            }
            FillEntries();
        }

        private void FillEntries()
        {
            if (_data != null && !string.IsNullOrEmpty(_data.Note))
            {
                AddParagraph(Loc.Data("credits.note", _data.Note), 19, UIFactory.DimTextColor);
            }

            if (_data == null || _data.Entries.Count == 0)
            {
                AddParagraph(Loc.Get("credits.empty"), 21, UIFactory.DimTextColor);
                return;
            }

            for (int i = 0; i < _data.Entries.Count; i++)
            {
                AddParagraph(FormatEntry(_data.Entries[i]), 21, UIFactory.TextColor);
            }
        }

        // 1행: 작품명 — 저작자 / 2행: 라이선스 · 쓰인 곳 / 3행: 출처 주소
        private string FormatEntry(CreditEntry entry)
        {
            _builder.Clear();
            _builder.Append("<b>").Append(entry.WorkName).Append("</b>");

            if (!string.IsNullOrEmpty(entry.Author))
            {
                _builder.Append("  —  ").Append(entry.Author);
            }

            _builder.Append("\n<color=#").Append(ColorUtility.ToHtmlStringRGB(UIFactory.SelectedColor)).Append('>').Append(entry.License).Append("</color>");

            if (!string.IsNullOrEmpty(entry.Usage))
            {
                _builder.Append("  ·  ").Append(entry.Usage);
            }

            if (!string.IsNullOrEmpty(entry.SourceUrl))
            {
                _builder.Append("\n<size=85%><color=#").Append(ColorUtility.ToHtmlStringRGB(UIFactory.DimTextColor)).Append('>').Append(entry.SourceUrl).Append("</color></size>");
            }

            return _builder.ToString();
        }

        private void AddParagraph(string text, float size, Color color)
        {
            TextMeshProUGUI label = UIFactory.Label(_content, "Entry", text, size, TextAlignmentOptions.TopLeft, color,
                TopLeft, TopLeft, Vector2.zero, new Vector2(0f, 0f));
            label.enableWordWrapping = true;
            label.richText = true;
        }

        private static bool EscapePressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Escape);
#endif
        }
    }
}