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
    /// 설정 겸 일시정지 창. 빈 오브젝트에 붙이면 런타임에 UI를 만든다.
    /// - 우측 상단 "설정" 버튼 또는 ESC로 열고 닫는다. 열려 있는 동안 게임이 멈춘다(GamePause)
    /// - 언어: 번역표(Loc)에 있는 언어 중 선택. 바꾸면 모든 글자가 즉시 바뀐다
    /// - 사운드: 전체·효과음·배경음 볼륨, 음소거
    /// - 전투 표시: 몬스터 공격 예고, 머리 위 체력바, 어그로 표시
    /// - 계속하기 / 재시작 / 타이틀로 / 게임 종료, 기본값 복원 (타이틀 씬에서는 inGameButtons를 끄면 기본값·닫기만 둔다)
    /// 바꾼 값은 즉시 반영되고, 창을 닫을 때 저장된다(GameSettings).
    /// </summary>
    public class SettingsMenu : MonoBehaviour
    {
        [SerializeField] int sortingOrder = 200;
        [SerializeField] bool inGameButtons = true;   // 재시작·타이틀로·게임 종료 버튼 (타이틀 씬에서는 끈다)
        [SerializeField] bool cornerButton = true;    // 우측 상단 "설정" 버튼 (타이틀 씬은 자체 메뉴 버튼을 쓴다)

        class OptionRow
        {
            public Button[] Buttons;
            public void Select(int index)
            {
                for (int i = 0; i < Buttons.Length; i++)
                {
                    bool on = i == index;
                    Buttons[i].targetGraphic.color = on ? UIFactory.SelectedColor : UIFactory.ButtonColor;
                    Buttons[i].GetComponentInChildren<TMP_Text>().color = on ? UIFactory.DarkTextColor : UIFactory.TextColor;
                }
            }
        }

        GameObject window;
        Slider masterSlider, sfxSlider, bgmSlider;
        TMP_Text masterValue, sfxValue, bgmValue;
        Toggle muteToggle, aggroToggle;
        OptionRow telegraphRow, healthBarRow, languageRow;

        public bool IsOpen => window != null && window.activeSelf;

        /// <summary>다른 창(레벨업 카드 등)이 ESC를 쓰고 싶을 때 잠시 막는다.</summary>
        public static bool EscapeBlocked { get; set; }

        void Start()
        {
            UIFactory.EnsureEventSystem();
            Build();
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

        public void Open()
        {
            if (IsOpen) return;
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

        // ───────────── UI 만들기 ─────────────

        const float PanelW = 780f, PanelH = 774f, LabelX = 44f, ControlX = 280f, RowH = 54f;

        void Build()
        {
            var canvas = UIFactory.Canvas(transform, "SettingsCanvas", sortingOrder);

            // 우측 상단 버튼
            if (cornerButton)
                LocalizedText.BindButton(UIFactory.Button(canvas, "SettingsButton", string.Empty, new Vector2(1f, 1f), new Vector2(1f, 1f),
                    new Vector2(-24f, -24f), new Vector2(100f, 46f), () => { if (IsOpen) Close(); else Open(); }), "ui.settings");

            // 창: 화면 전체를 덮는 어두운 배경(뒤쪽 클릭 차단) + 가운데 패널
            var overlay = UIFactory.Fill(canvas, "Window", new Color(0f, 0f, 0f, 0.55f), 0f, true);
            window = overlay.gameObject;
            var panel = UIFactory.Rect(overlay.transform, "Panel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(PanelW, PanelH));
            UIFactory.Fill(panel, "Background", UIFactory.PanelColor, 0f, true);

            Title(panel, inGameButtons ? "ui.pause" : "ui.settings", 34);

            float y = 96f;
            languageRow = LanguageRow(panel, y); y += RowH;
            Header(panel, "settings.sound", y); y += 46f;
            masterSlider = VolumeRow(panel, "settings.master", y, v => GameSettings.MasterVolume = v, out masterValue); y += RowH;
            sfxSlider = VolumeRow(panel, "settings.sfx", y, v => GameSettings.SfxVolume = v, out sfxValue); y += RowH;
            bgmSlider = VolumeRow(panel, "settings.bgm", y, v => GameSettings.BgmVolume = v, out bgmValue); y += RowH;
            RowLabel(panel, "settings.mute", y);
            muteToggle = UIFactory.Toggle(panel, "Mute", TopLeft, new Vector2(0f, 0.5f), new Vector2(ControlX, -y), false,
                v => GameSettings.Muted = v);
            y += RowH + 10f;

            Header(panel, "settings.combat", y); y += 46f;
            telegraphRow = Options(panel, "settings.telegraph", y, new[] { "settings.opt.default", "settings.opt.strong", "settings.opt.faint", "settings.opt.off" },
                i => GameSettings.MobTelegraph = (MobTelegraphOption)i);
            y += RowH;
            healthBarRow = Options(panel, "settings.healthbar", y, new[] { "settings.opt.default", "settings.opt.always", "settings.opt.damaged", "settings.opt.off" },
                i => GameSettings.HealthBars = (HealthBarOption)i);
            y += RowH;
            RowLabel(panel, "settings.aggro", y);
            aggroToggle = UIFactory.Toggle(panel, "Aggro", TopLeft, new Vector2(0f, 0.5f), new Vector2(ControlX, -y), true,
                v => GameSettings.ShowAggro = v);
            LocalizedText.Bind(UIFactory.Label(panel, "AggroHint", string.Empty, 17, TextAlignmentOptions.Left, UIFactory.DimTextColor,
                TopLeft, new Vector2(0f, 0.5f), new Vector2(ControlX + 50f, -y), new Vector2(400f, 30f)), "settings.aggro_hint");
            y += 40f;
            LocalizedText.Bind(UIFactory.Label(panel, "Hint", string.Empty, 17, TextAlignmentOptions.Left,
                UIFactory.DimTextColor, TopLeft, new Vector2(0f, 0.5f), new Vector2(LabelX, -y), new Vector2(PanelW - 2 * LabelX, 30f)), "settings.hint");

            // 아래 버튼: 인게임은 기본값·재시작·타이틀로·게임 종료·계속하기, 타이틀은 기본값·닫기
            int count = inGameButtons ? 5 : 2;
            float bw = inGameButtons ? 132f : 200f, gap = 14f, bx = (PanelW - (bw * count + gap * (count - 1))) * 0.5f, by = PanelH - 50f;
            int slot = 0;
            LocalizedText.BindButton(UIFactory.Button(panel, "Defaults", string.Empty, TopLeft, new Vector2(0f, 0.5f), new Vector2(bx + (bw + gap) * slot++, -by), new Vector2(bw, 52f),
                () => { GameSettings.ResetToDefaults(); RefreshFromSettings(); }), "ui.defaults");
            if (inGameButtons)
            {
                LocalizedText.BindButton(UIFactory.Button(panel, "Restart", string.Empty, TopLeft, new Vector2(0f, 0.5f), new Vector2(bx + (bw + gap) * slot++, -by), new Vector2(bw, 52f), Restart), "ui.restart");
                LocalizedText.BindButton(UIFactory.Button(panel, "ToTitle", string.Empty, TopLeft, new Vector2(0f, 0.5f), new Vector2(bx + (bw + gap) * slot++, -by), new Vector2(bw, 52f), ToTitle), "ui.to_title");
                LocalizedText.BindButton(UIFactory.Button(panel, "Quit", string.Empty, TopLeft, new Vector2(0f, 0.5f), new Vector2(bx + (bw + gap) * slot++, -by), new Vector2(bw, 52f), Quit), "ui.quit");
            }
            var resume = UIFactory.Button(panel, "Resume", string.Empty, TopLeft, new Vector2(0f, 0.5f), new Vector2(bx + (bw + gap) * slot, -by), new Vector2(bw, 52f), Close);
            LocalizedText.BindButton(resume, inGameButtons ? "ui.resume" : "ui.close");
            resume.targetGraphic.color = UIFactory.SelectedColor;
            resume.GetComponentInChildren<TMP_Text>().color = UIFactory.DarkTextColor;
        }

        static readonly Vector2 TopLeft = new Vector2(0f, 1f);

        // 아래 글자 함수들의 text·label은 번역 키(Loc)
        static void Title(RectTransform panel, string key, float size) =>
            LocalizedText.Bind(UIFactory.Label(panel, "Title", string.Empty, size, TextAlignmentOptions.Center, UIFactory.TextColor,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -44f), new Vector2(PanelW, 50f)), key);

        static void Header(RectTransform panel, string key, float y)
        {
            LocalizedText.Bind(UIFactory.Label(panel, "Header_" + key, string.Empty, 24, TextAlignmentOptions.Left, UIFactory.SelectedColor,
                TopLeft, new Vector2(0f, 0.5f), new Vector2(LabelX - 8f, -y), new Vector2(300f, 36f)), key);
            var line = UIFactory.Rect(panel, "Line", TopLeft, new Vector2(0f, 0.5f), new Vector2(LabelX - 8f, -(y + 22f)), new Vector2(PanelW - 2 * (LabelX - 8f), 2f));
            line.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.12f);
        }

        static void RowLabel(RectTransform panel, string key, float y) =>
            LocalizedText.Bind(UIFactory.Label(panel, "Label_" + key, string.Empty, 21, TextAlignmentOptions.Left, UIFactory.TextColor,
                TopLeft, new Vector2(0f, 0.5f), new Vector2(LabelX, -y), new Vector2(ControlX - LabelX - 10f, 36f)), key);

        Slider VolumeRow(RectTransform panel, string label, float y, Action<float> onChange, out TMP_Text valueText)
        {
            RowLabel(panel, label, y);
            var value = UIFactory.Label(panel, "Value_" + label, "100%", 20, TextAlignmentOptions.Right, UIFactory.DimTextColor,
                TopLeft, new Vector2(0f, 0.5f), new Vector2(ControlX + 380f, -y), new Vector2(80f, 36f));
            valueText = value;
            return UIFactory.Slider(panel, "Slider_" + label, TopLeft, new Vector2(0f, 0.5f), new Vector2(ControlX, -y), new Vector2(360f, 26f), 1f,
                v => { onChange(v); value.text = Percent(v); });
        }

        OptionRow Options(RectTransform panel, string label, float y, string[] names, Action<int> onSelect)
        {
            RowLabel(panel, label, y);
            var row = new OptionRow { Buttons = new Button[names.Length] };
            float w = 108f, gap = 8f;
            for (int i = 0; i < names.Length; i++)
            {
                int index = i;
                row.Buttons[i] = UIFactory.Button(panel, $"Option_{label}_{i}", string.Empty, TopLeft, new Vector2(0f, 0.5f),
                    new Vector2(ControlX + i * (w + gap), -y), new Vector2(w, 42f), () => { onSelect(index); row.Select(index); }, 20);
                LocalizedText.BindButton(row.Buttons[i], names[i]);
            }
            return row;
        }

        // 언어: 번역표의 언어마다 버튼 하나. 버튼 글자는 그 언어로 쓴 이름(한국어, English)이라 번역하지 않는다
        OptionRow LanguageRow(RectTransform panel, float y)
        {
            RowLabel(panel, "settings.language", y);
            var codes = Loc.Languages;
            var row = new OptionRow { Buttons = new Button[codes.Count] };
            float w = 160f, gap = 8f;
            for (int i = 0; i < codes.Count; i++)
            {
                int index = i;
                string code = codes[i];
                row.Buttons[i] = UIFactory.Button(panel, $"Language_{code}", Loc.LanguageName(code), TopLeft, new Vector2(0f, 0.5f),
                    new Vector2(ControlX + i * (w + gap), -y), new Vector2(w, 42f), () => { Loc.SetLanguage(code); row.Select(index); }, 20);
            }
            return row;
        }

        static int IndexOfLanguage()
        {
            var codes = Loc.Languages;
            for (int i = 0; i < codes.Count; i++)
                if (codes[i] == Loc.Language) return i;
            return 0;
        }

        void RefreshFromSettings()
        {
            masterSlider.SetValueWithoutNotify(GameSettings.MasterVolume);
            sfxSlider.SetValueWithoutNotify(GameSettings.SfxVolume);
            bgmSlider.SetValueWithoutNotify(GameSettings.BgmVolume);
            masterValue.text = Percent(GameSettings.MasterVolume);
            sfxValue.text = Percent(GameSettings.SfxVolume);
            bgmValue.text = Percent(GameSettings.BgmVolume);
            muteToggle.SetIsOnWithoutNotify(GameSettings.Muted);
            aggroToggle.SetIsOnWithoutNotify(GameSettings.ShowAggro);
            telegraphRow.Select((int)GameSettings.MobTelegraph);
            healthBarRow.Select((int)GameSettings.HealthBars);
            languageRow.Select(IndexOfLanguage());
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