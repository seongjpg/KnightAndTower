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
    // 크레딧 창. 배치는 CreditsWindow 프리팹에서 고치고, 실행 때 CreditData의 저작자 표시 목록을 스크롤 목록(Content)에 채운다. 닫기 버튼이나 ESC로 닫는다. 참조가 비어 있으면 기본 배치를 직접 만든다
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
        [SerializeField] private bool _applyUiFont = true;

        [Header("배치 (프리팹에서 연결)")]
        [SerializeField] private GameObject _window;
        [SerializeField] private RectTransform _content;
        [SerializeField] private Button _closeButton;

        private readonly StringBuilder _builder = new StringBuilder();
        private bool _releaseEscape;

        public bool IsOpen => _window != null && _window.activeSelf;

        private void Awake()
        {
            UiFactory.EnsureEventSystem();

            if (_window == null)
            {
                BuildDefaultLayout();
            }

            if (_closeButton != null)
            {
                _closeButton.onClick.AddListener(Close);
                LocalizedText.BindButton(_closeButton, "ui.close"); // 다국어: 닫기 / Close
            }

            // 다국어: 프리팹 고정 글자(크레딧, 저작자 표시)를 번역 키에 연결
            LocalizedText.BindChildren(transform, "title.", "credits.", "ui.");
            FillEntries();

            if (_applyUiFont)
            {
                UiFactory.ApplyFont(transform);
            }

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
            FillEntries(); // 설정에서 언어를 바꿨을 수 있으므로 열 때마다 다시 채운다
            _window.SetActive(true);
            SettingsMenu.EscapeBlocked = true;
        }

        public void Close()
        {
            _window.SetActive(false);
            _releaseEscape = true;
        }

        // 기본 배치를 만들어 참조 칸에 넣는다. 에디터 메뉴가 프리팹을 만들 때와, 참조가 빈 오브젝트의 실행 시 대비용으로 쓴다. 목록 항목과 버튼 동작은 넣지 않는다
        public void BuildDefaultLayout()
        {
            RectTransform canvas = UiFactory.Canvas(transform, "CreditsCanvas", _sortingOrder);
            Image overlay = UiFactory.Fill(canvas, "Window", new Color(0f, 0f, 0f, 0.55f), 0f, true);
            _window = overlay.gameObject;

            RectTransform panel = UiFactory.Rect(overlay.transform, "Panel", Center, Center, Vector2.zero, new Vector2(PanelWidth, PanelHeight));
            UiFactory.Fill(panel, "Background", UiFactory.PanelColor, 0f, true);
            UiFactory.Label(panel, "Title", "크레딧", 34, TextAlignmentOptions.Center, UiFactory.TextColor,
                new Vector2(0.5f, 1f), Center, new Vector2(0f, -44f), new Vector2(PanelWidth, 50f));

            float y = 96f;
            UiFactory.Label(panel, "Header", "저작자 표시", 24, TextAlignmentOptions.Left, UiFactory.SelectedColor,
                TopLeft, MiddleLeft, new Vector2(MarginX - 8f, -y), new Vector2(300f, 36f));
            RectTransform line = UiFactory.Rect(panel, "Line", TopLeft, MiddleLeft, new Vector2(MarginX - 8f, -(y + 22f)),
                new Vector2(PanelWidth - 2f * (MarginX - 8f), 2f));
            line.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.12f);

            float listTop = y + 40f;
            float listHeight = PanelHeight - listTop - 100f;
            _content = BuildScrollList(panel, new Vector2(MarginX, -listTop), new Vector2(PanelWidth - 2f * MarginX, listHeight));

            _closeButton = UiFactory.Button(panel, "Close", "닫기", new Vector2(0.5f, 0f), Center, new Vector2(0f, 50f), new Vector2(200f, 52f), null);
            UiFactory.MarkPrimary(_closeButton);
        }

        // 마우스 휠·드래그로 세로 스크롤되는 목록. 항목 높이는 글자 양에 맞춰 자동으로 정해진다
        private static RectTransform BuildScrollList(RectTransform panel, Vector2 position, Vector2 size)
        {
            RectTransform area = UiFactory.Rect(panel, "List", TopLeft, TopLeft, position, size);
            Image viewportImage = UiFactory.Fill(area, "Viewport", new Color(0f, 0f, 0f, 0.2f), 0f, true);
            RectTransform viewport = viewportImage.rectTransform;
            viewport.gameObject.AddComponent<RectMask2D>();

            RectTransform content = UiFactory.Rect(viewport, "Content", TopLeft, TopLeft, Vector2.zero, new Vector2(0f, 0f));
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

        // 프리팹에 남아 있는 견본 항목을 지우고 데이터로 다시 채운다
        private void FillEntries()
        {
            if (_content == null)
            {
                return;
            }

            for (int i = _content.childCount - 1; i >= 0; i--)
            {
                Destroy(_content.GetChild(i).gameObject);
            }

            if (_data != null && !string.IsNullOrEmpty(_data.Note))
            {
                AddParagraph(Loc.Data("credits.note", _data.Note), 19, UiFactory.DimTextColor);
            }

            if (_data == null || _data.Entries.Count == 0)
            {
                AddParagraph(Loc.Get("credits.empty"), 21, UiFactory.DimTextColor);
                return;
            }

            for (int i = 0; i < _data.Entries.Count; i++)
            {
                AddParagraph(FormatEntry(_data.Entries[i]), 21, UiFactory.TextColor);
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

            _builder.Append("\n<color=#").Append(ColorUtility.ToHtmlStringRGB(UiFactory.SelectedColor)).Append('>').Append(entry.License).Append("</color>");

            if (!string.IsNullOrEmpty(entry.Usage))
            {
                _builder.Append("  ·  ").Append(entry.Usage);
            }

            if (!string.IsNullOrEmpty(entry.SourceUrl))
            {
                _builder.Append("\n<size=85%><color=#").Append(ColorUtility.ToHtmlStringRGB(UiFactory.DimTextColor)).Append('>').Append(entry.SourceUrl).Append("</color></size>");
            }

            return _builder.ToString();
        }

        private void AddParagraph(string text, float size, Color color)
        {
            TextMeshProUGUI label = UiFactory.Label(_content, "Entry", text, size, TextAlignmentOptions.TopLeft, color,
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