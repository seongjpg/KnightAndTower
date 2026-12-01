using System;
using KnightTower.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace KnightTower.UI
{
    /// <summary>
    /// 설정 겸 일시정지 창. 배치는 SettingsMenu 프리팹(Prefabs/UI/SettingsMenu.prefab)에서 고치고, 이 스크립트는 연결된 UI에 동작만 붙인다.
    /// 참조가 비어 있으면(프리팹이 아닌 빈 오브젝트) 실행 때 기본 배치를 직접 만든다.
    /// - 우측 상단 "설정" 버튼 또는 ESC로 열고 닫는다. 열려 있는 동안 게임이 멈춘다(GamePause)
    /// - 언어: 제목 오른쪽 언어 버튼(누를 때마다 번역표의 다음 언어). 프리팹의 고정 글자는 실행 때 번역 키에 자동 연결(LocalizedText.BindChildren)
    /// - 사운드: 전체·효과음·배경음 볼륨, 음소거
    /// - 전투 표시: 몬스터 공격 예고, 머리 위 체력바, 어그로 표시
    /// - 계속하기 / 재시작 / 타이틀로 / 게임 종료, 기본값 복원 (타이틀 씬에서는 inGameButtons를 끄면 기본값·닫기만 둔다)
    /// 바꾼 값은 즉시 반영되고, 창을 닫을 때 저장된다(GameSettings).
    /// </summary>
    public class SettingsMenu : MonoBehaviour
    {
        [SerializeField] int sortingOrder = 200;      // 기본 배치를 만들 때의 Canvas 순서
        [SerializeField] bool inGameButtons = true;   // 재시작·타이틀로·게임 종료 버튼 (타이틀 씬에서는 끈다)
        [SerializeField] bool cornerButton = true;    // 우측 상단 "설정" 버튼 (타이틀 씬은 자체 메뉴 버튼을 쓴다)
        [SerializeField] bool applyUiFont = true;     // 실행 때 하위 글자에 한글 폰트(UiFont)를 입힌다

        [Header("창")]
        [SerializeField] GameObject window;           // 열고 닫는 대상(어두운 배경 + 패널)
        [SerializeField] TMP_Text titleText;          // "일시정지" / "설정"
        [SerializeField] Button settingsButton;       // 우측 상단 버튼

        [Header("사운드")]
        [SerializeField] Slider masterSlider;
        [SerializeField] Slider sfxSlider;
        [SerializeField] Slider bgmSlider;
        [SerializeField] TMP_Text masterValue;
        [SerializeField] TMP_Text sfxValue;
        [SerializeField] TMP_Text bgmValue;
        [SerializeField] Toggle muteToggle;

        [Header("전투 표시 (선택지 순서: 기본·진하게·옅게·끔 / 기본·항상·피해 시·끔)")]
        [SerializeField] Button[] telegraphButtons;
        [SerializeField] Button[] healthBarButtons;
        [SerializeField] Toggle aggroToggle;

        [Header("아래 버튼")]
        [SerializeField] Button defaultsButton;
        [SerializeField] Button restartButton;
        [SerializeField] Button toTitleButton;
        [SerializeField] Button quitButton;
        [SerializeField] Button resumeButton;         // "계속하기" / "닫기"

        [Header("언어 (비워 두면 실행 때 제목 오른쪽에 만든다)")]
        [SerializeField] Button languageButton;       // 누를 때마다 다음 언어로

        class OptionRow
        {
            public Button[] Buttons;
            public void Select(int index)
            {
                if (Buttons == null) return;
                for (int i = 0; i < Buttons.Length; i++)
                {
                    if (Buttons[i]) UiFactory.SetOptionSelected(Buttons[i], i == index);
                }
            }
        }

        OptionRow telegraphRow, healthBarRow;

        public bool IsOpen => window != null && window.activeSelf;

        /// <summary>다른 창(레벨업 카드 등)이 ESC를 쓰고 싶을 때 잠시 막는다.</summary>
        public static bool EscapeBlocked { get; set; }

        void Start()
        {
            UiFactory.EnsureEventSystem();
            if (window == null) BuildDefaultLayout();
            Bind();
            BindLanguage();
            // 다국어: 프리팹에 한국어로 적힌 고정 글자(사운드, 효과음, 기본값 …)를 번역 키에 연결한다
            LocalizedText.BindChildren(transform, "settings.", "ui.");
            if (applyUiFont) UiFactory.ApplyFont(transform);
            window.SetActive(false);
        }

        void Update()
        {
            if (EscapePressed() && !EscapeBlocked)
            {
                if (IsOpen) Close();
                else Open();
            }
        }

        void OnDisable()
        {
            if (GamePause.IsPausedBy(this)) GamePause.Pop(this);
        }

        void OnDestroy() => Loc.Changed -= RefreshLanguageLabel;

        public void Open()
        {
            if (IsOpen || window == null) return;
            RefreshFromSettings();
            window.SetActive(true);
            GamePause.Push(this);
        }

        public void Close()
        {
            if (!IsOpen) return;
            window.SetActive(false);
            GameSettings.Flush();
            GamePause.Pop(this);
        }

        // 씬 전환은 SceneLoader가 설정 저장·일시정지 해제·소리 정지를 함께 처리한다
        void Restart()
        {
            window.SetActive(false);
            SceneLoader.ReloadActiveScene();
        }

        void ToTitle()
        {
            window.SetActive(false);
            SceneLoader.LoadTitle();
        }

        void Quit() => SceneLoader.Quit();

        // ───────────── 연결 ─────────────

        // 프리팹에 연결된 UI에 동작을 붙이고, 씬 종류(인게임/타이틀)에 맞게 버튼·글자를 정한다
        void Bind()
        {
            if (settingsButton)
            {
                settingsButton.gameObject.SetActive(cornerButton);
                settingsButton.onClick.AddListener(() => { if (IsOpen) Close(); else Open(); });
            }
            if (titleText) LocalizedText.Bind(titleText, inGameButtons ? "ui.pause" : "ui.settings");

            BindVolume(masterSlider, masterValue, v => GameSettings.MasterVolume = v);
            BindVolume(sfxSlider, sfxValue, v => GameSettings.SfxVolume = v);
            BindVolume(bgmSlider, bgmValue, v => GameSettings.BgmVolume = v);
            if (muteToggle) muteToggle.onValueChanged.AddListener(v => GameSettings.Muted = v);
            if (aggroToggle) aggroToggle.onValueChanged.AddListener(v => GameSettings.ShowAggro = v);

            telegraphRow = BindOptions(telegraphButtons, i => GameSettings.MobTelegraph = (MobTelegraphOption)i);
            healthBarRow = BindOptions(healthBarButtons, i => GameSettings.HealthBars = (HealthBarOption)i);

            if (defaultsButton) defaultsButton.onClick.AddListener(() => { GameSettings.ResetToDefaults(); RefreshFromSettings(); });
            BindInGame(restartButton, Restart);
            BindInGame(toTitleButton, ToTitle);
            BindInGame(quitButton, Quit);
            if (resumeButton)
            {
                resumeButton.onClick.AddListener(Close);
                var label = resumeButton.GetComponentInChildren<TMP_Text>(true);
                if (label) LocalizedText.Bind(label, inGameButtons ? "ui.resume" : "ui.close");
            }
        }

        // 언어 버튼: 프리팹에 없으면 제목 오른쪽에 만든다. 글자는 "언어: 한국어" / "Language: English"
        void BindLanguage()
        {
            if (languageButton == null && titleText != null)
            {
                languageButton = UiFactory.Button(titleText.rectTransform.parent, "LanguageButton", string.Empty, new Vector2(1f, 1f), new Vector2(1f, 0.5f),
                    new Vector2(-24f, -44f), new Vector2(200f, 42f), null, 20f);
            }
            if (languageButton == null) return;

            languageButton.onClick.AddListener(NextLanguage);
            Loc.Changed += RefreshLanguageLabel;
            RefreshLanguageLabel();
        }

        static void NextLanguage()
        {
            var codes = Loc.Languages;
            if (codes.Count < 2) return;
            int index = 0;
            for (int i = 0; i < codes.Count; i++)
                if (codes[i] == Loc.Language) index = i;
            Loc.SetLanguage(codes[(index + 1) % codes.Count]);
        }

        void RefreshLanguageLabel()
        {
            if (languageButton == null) return;
            var label = languageButton.GetComponentInChildren<TMP_Text>(true);
            if (label) label.text = Loc.Get("settings.language") + ": " + Loc.LanguageName(Loc.Language);
        }

        void BindInGame(Button button, Action action)
        {
            if (button == null) return;
            button.gameObject.SetActive(inGameButtons);
            button.onClick.AddListener(() => action());
        }

        static void BindVolume(Slider slider, TMP_Text value, Action<float> onChange)
        {
            if (slider == null) return;
            slider.onValueChanged.AddListener(v => { onChange(v); if (value) value.text = Percent(v); });
        }

        static OptionRow BindOptions(Button[] buttons, Action<int> onSelect)
        {
            var row = new OptionRow { Buttons = buttons };
            if (buttons == null) return row;
            for (int i = 0; i < buttons.Length; i++)
            {
                int index = i;
                if (buttons[i]) buttons[i].onClick.AddListener(() => { onSelect(index); row.Select(index); });
            }
            return row;
        }

        // ───────────── 기본 배치 ─────────────

        const float PanelW = 780f, PanelH = 720f, LabelX = 44f, ControlX = 280f, RowH = 54f;

        /// <summary>
        /// 기본 배치를 만들어 이 컴포넌트의 참조 칸에 넣는다. 에디터 메뉴가 프리팹을 만들 때와, 참조가 빈 오브젝트의 실행 시 대비용으로 쓴다.
        /// 동작(리스너)은 붙이지 않는다(Start의 Bind가 붙인다).
        /// </summary>
        public void BuildDefaultLayout()
        {
            var canvas = UiFactory.Canvas(transform, "SettingsCanvas", sortingOrder);

            // 우측 상단 버튼
            settingsButton = UiFactory.Button(canvas, "SettingsButton", "설정", new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-24f, -24f), new Vector2(100f, 46f), null);

            // 창: 화면 전체를 덮는 어두운 배경(뒤쪽 클릭 차단) + 가운데 패널
            var overlay = UiFactory.Fill(canvas, "Window", new Color(0f, 0f, 0f, 0.55f), 0f, true);
            window = overlay.gameObject;
            var panel = UiFactory.Rect(overlay.transform, "Panel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(PanelW, PanelH));
            UiFactory.Fill(panel, "Background", UiFactory.PanelColor, 0f, true);

            titleText = UiFactory.Label(panel, "Title", "일시정지", 34, TextAlignmentOptions.Center, UiFactory.TextColor,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -44f), new Vector2(PanelW, 50f));

            float y = 96f;
            Header(panel, "사운드", y); y += 46f;
            masterSlider = VolumeRow(panel, "전체 볼륨", y, out masterValue); y += RowH;
            sfxSlider = VolumeRow(panel, "효과음", y, out sfxValue); y += RowH;
            bgmSlider = VolumeRow(panel, "배경음", y, out bgmValue); y += RowH;
            RowLabel(panel, "음소거", y);
            muteToggle = UiFactory.Toggle(panel, "Mute", TopLeft, new Vector2(0f, 0.5f), new Vector2(ControlX, -y), false, null);
            y += RowH + 10f;

            Header(panel, "전투 표시", y); y += 46f;
            telegraphButtons = Options(panel, "몬스터 공격 예고", y, new[] { "기본", "진하게", "옅게", "끔" });
            y += RowH;
            healthBarButtons = Options(panel, "머리 위 체력바", y, new[] { "기본", "항상", "피해 시", "끔" });
            y += RowH;
            RowLabel(panel, "어그로 표시", y);
            aggroToggle = UiFactory.Toggle(panel, "Aggro", TopLeft, new Vector2(0f, 0.5f), new Vector2(ControlX, -y), true, null);
            UiFactory.Label(panel, "AggroHint", "적 머리 위 어그로 게이지와 도발(!) 아이콘", 17, TextAlignmentOptions.Left, UiFactory.DimTextColor,
                TopLeft, new Vector2(0f, 0.5f), new Vector2(ControlX + 50f, -y), new Vector2(400f, 30f));
            y += 40f;
            UiFactory.Label(panel, "Hint", "기본 = 몬스터·캐릭터마다 정한 값.  보스 공격 예고는 항상 표시됩니다.", 17, TextAlignmentOptions.Left,
                UiFactory.DimTextColor, TopLeft, new Vector2(0f, 0.5f), new Vector2(LabelX, -y), new Vector2(PanelW - 2 * LabelX, 30f));

            // 아래 버튼: 가로 정렬 묶음이라 타이틀에서 3개를 숨기면 남은 둘이 가운데로 모인다
            var row = UiFactory.Rect(panel, "Buttons", new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 50f), new Vector2(PanelW - 40f, 52f));
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 14f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            Vector2 size = new Vector2(132f, 52f);
            defaultsButton = UiFactory.Button(row, "Defaults", "기본값", Center, Center, Vector2.zero, size, null);
            restartButton = UiFactory.Button(row, "Restart", "재시작", Center, Center, Vector2.zero, size, null);
            toTitleButton = UiFactory.Button(row, "ToTitle", "타이틀로", Center, Center, Vector2.zero, size, null);
            quitButton = UiFactory.Button(row, "Quit", "게임 종료", Center, Center, Vector2.zero, size, null);
            resumeButton = UiFactory.Button(row, "Resume", "계속하기", Center, Center, Vector2.zero, size, null);
            UiFactory.MarkPrimary(resumeButton);
        }

        static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

        static void Header(RectTransform panel, string text, float y)
        {
            UiFactory.Label(panel, "Header_" + text, text, 24, TextAlignmentOptions.Left, UiFactory.SelectedColor,
                TopLeft, new Vector2(0f, 0.5f), new Vector2(LabelX - 8f, -y), new Vector2(300f, 36f));
            var line = UiFactory.Rect(panel, "Line", TopLeft, new Vector2(0f, 0.5f), new Vector2(LabelX - 8f, -(y + 22f)), new Vector2(PanelW - 2 * (LabelX - 8f), 2f));
            line.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.12f);
        }

        static void RowLabel(RectTransform panel, string text, float y) =>
            UiFactory.Label(panel, "Label_" + text, text, 21, TextAlignmentOptions.Left, UiFactory.TextColor,
                TopLeft, new Vector2(0f, 0.5f), new Vector2(LabelX, -y), new Vector2(ControlX - LabelX - 10f, 36f));

        static Slider VolumeRow(RectTransform panel, string label, float y, out TMP_Text valueText)
        {
            RowLabel(panel, label, y);
            valueText = UiFactory.Label(panel, "Value_" + label, "100%", 20, TextAlignmentOptions.Right, UiFactory.DimTextColor,
                TopLeft, new Vector2(0f, 0.5f), new Vector2(ControlX + 380f, -y), new Vector2(80f, 36f));
            return UiFactory.Slider(panel, "Slider_" + label, TopLeft, new Vector2(0f, 0.5f), new Vector2(ControlX, -y), new Vector2(360f, 26f), 1f, null);
        }

        static Button[] Options(RectTransform panel, string label, float y, string[] names)
        {
            RowLabel(panel, label, y);
            var buttons = new Button[names.Length];
            float w = 108f, gap = 8f;
            for (int i = 0; i < names.Length; i++)
            {
                buttons[i] = UiFactory.Button(panel, $"Option_{label}_{i}", names[i], TopLeft, new Vector2(0f, 0.5f),
                    new Vector2(ControlX + i * (w + gap), -y), new Vector2(w, 42f), null, 20);
            }
            return buttons;
        }

        void RefreshFromSettings()
        {
            if (masterSlider) masterSlider.SetValueWithoutNotify(GameSettings.MasterVolume);
            if (sfxSlider) sfxSlider.SetValueWithoutNotify(GameSettings.SfxVolume);
            if (bgmSlider) bgmSlider.SetValueWithoutNotify(GameSettings.BgmVolume);
            if (masterValue) masterValue.text = Percent(GameSettings.MasterVolume);
            if (sfxValue) sfxValue.text = Percent(GameSettings.SfxVolume);
            if (bgmValue) bgmValue.text = Percent(GameSettings.BgmVolume);
            if (muteToggle) muteToggle.SetIsOnWithoutNotify(GameSettings.Muted);
            if (aggroToggle) aggroToggle.SetIsOnWithoutNotify(GameSettings.ShowAggro);
            telegraphRow?.Select((int)GameSettings.MobTelegraph);
            healthBarRow?.Select((int)GameSettings.HealthBars);
        }

        static string Percent(float v) => Mathf.RoundToInt(v * 100f) + "%";

        static bool EscapePressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Escape);
#endif
        }
    }
}