using System;
using KnightTower.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KnightTower.UI.InGame
{
    // 결과 화면. 설정창과 같은 톤(UIFactory)으로 런타임에 만든다. 승리/패배, 패배 원인, 도달 웨이브, 처치 수를 보여 주고 재시작·타이틀로·종료 클릭을 알린다
    public class ResultUI : MonoBehaviour
    {
        private const float PanelWidth = 640f;
        private const float PanelHeight = 470f;
        private const float LabelX = 64f;
        private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        private static readonly Vector2 MiddleLeft = new Vector2(0f, 0.5f);
        private static readonly Color DefeatColor = new Color(0.9f, 0.35f, 0.3f, 1f);

        [SerializeField] private int _sortingOrder = 250;

        private GameObject _window;
        private TMP_Text _titleText;
        private TMP_Text _reasonText;
        private TMP_Text _waveText;
        private TMP_Text _killText;

        public event Action RestartClicked;
        public event Action TitleClicked;
        public event Action QuitClicked;

        public bool IsOpen => _window != null && _window.activeSelf;

        private void Awake()
        {
            UIFactory.EnsureEventSystem();
            Build();
            _window.SetActive(false);
        }

        private void OnDestroy()
        {
            SettingsMenu.EscapeBlocked = false;
        }

        // 결과 화면이 떠 있는 동안에는 ESC로 설정창이 열리지 않게 막는다
        public void Show(ResultInfo info)
        {
            _titleText.text = info.IsVictory ? "승리" : "패배";
            _titleText.color = info.IsVictory ? UIFactory.SelectedColor : DefeatColor;
            _reasonText.text = GetReasonText(info.Reason);
            _waveText.text = $"{info.ReachedWave} / {info.TotalWaves}";
            _killText.text = info.KillCount.ToString();
            _window.SetActive(true);
            SettingsMenu.EscapeBlocked = true;
        }

        public void Hide()
        {
            _window.SetActive(false);
            SettingsMenu.EscapeBlocked = false;
        }

        private void Build()
        {
            RectTransform canvas = UIFactory.Canvas(transform, "ResultCanvas", _sortingOrder);
            Image overlay = UIFactory.Fill(canvas, "Window", new Color(0f, 0f, 0f, 0.55f), 0f, true);
            _window = overlay.gameObject;

            Vector2 center = new Vector2(0.5f, 0.5f);
            RectTransform panel = UIFactory.Rect(overlay.transform, "Panel", center, center, Vector2.zero, new Vector2(PanelWidth, PanelHeight));
            UIFactory.Fill(panel, "Background", UIFactory.PanelColor, 0f, true);

            Vector2 topCenter = new Vector2(0.5f, 1f);
            _titleText = UIFactory.Label(panel, "Title", "승리", 44, TextAlignmentOptions.Center, UIFactory.SelectedColor,
                topCenter, center, new Vector2(0f, -56f), new Vector2(PanelWidth, 60f));
            _reasonText = UIFactory.Label(panel, "Reason", string.Empty, 20, TextAlignmentOptions.Center, UIFactory.DimTextColor,
                topCenter, center, new Vector2(0f, -102f), new Vector2(PanelWidth, 30f));

            float y = 160f;
            CreateHeader(panel, "기록", y);
            y += 56f;
            _waveText = CreateRow(panel, "도달 웨이브", y);
            y += 54f;
            _killText = CreateRow(panel, "처치 수", y);

            float buttonWidth = 170f;
            float gap = 18f;
            float buttonX = (PanelWidth - (buttonWidth * 3f + gap * 2f)) * 0.5f;
            float buttonY = PanelHeight - 56f;
            UIFactory.Button(panel, "Quit", "게임 종료", TopLeft, MiddleLeft, new Vector2(buttonX, -buttonY), new Vector2(buttonWidth, 52f), HandleQuitClicked);
            UIFactory.Button(panel, "ToTitle", "타이틀로", TopLeft, MiddleLeft, new Vector2(buttonX + buttonWidth + gap, -buttonY),
                new Vector2(buttonWidth, 52f), HandleTitleClicked);
            Button restart = UIFactory.Button(panel, "Restart", "재시작", TopLeft, MiddleLeft, new Vector2(buttonX + (buttonWidth + gap) * 2f, -buttonY),
                new Vector2(buttonWidth, 52f), HandleRestartClicked);
            restart.targetGraphic.color = UIFactory.SelectedColor;
            restart.GetComponentInChildren<TMP_Text>().color = UIFactory.DarkTextColor;
        }

        // 설정창의 소제목과 같은 모양: 금색 글자 + 아래 얇은 선
        private static void CreateHeader(RectTransform panel, string text, float y)
        {
            UIFactory.Label(panel, "Header_" + text, text, 24, TextAlignmentOptions.Left, UIFactory.SelectedColor,
                TopLeft, MiddleLeft, new Vector2(LabelX - 8f, -y), new Vector2(300f, 36f));
            RectTransform line = UIFactory.Rect(panel, "Line", TopLeft, MiddleLeft, new Vector2(LabelX - 8f, -(y + 22f)),
                new Vector2(PanelWidth - 2f * (LabelX - 8f), 2f));
            line.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.12f);
        }

        private static TMP_Text CreateRow(RectTransform panel, string label, float y)
        {
            UIFactory.Label(panel, "Label_" + label, label, 22, TextAlignmentOptions.Left, UIFactory.TextColor,
                TopLeft, MiddleLeft, new Vector2(LabelX, -y), new Vector2(260f, 36f));
            return UIFactory.Label(panel, "Value_" + label, "0", 26, TextAlignmentOptions.Right, UIFactory.TextColor,
                TopLeft, MiddleLeft, new Vector2(PanelWidth - LabelX - 240f, -y), new Vector2(240f, 36f));
        }

        private static string GetReasonText(GameEndReason reason)
        {
            switch (reason)
            {
                case GameEndReason.BossDefeated:
                    return "보스를 쓰러뜨렸습니다";
                case GameEndReason.TowerDestroyed:
                    return "타워가 파괴되었습니다";
                case GameEndReason.PlayerDied:
                    return "기사가 쓰러졌습니다";
                default:
                    return string.Empty;
            }
        }

        private void HandleRestartClicked()
        {
            RestartClicked?.Invoke();
        }

        private void HandleTitleClicked()
        {
            TitleClicked?.Invoke();
        }

        private void HandleQuitClicked()
        {
            QuitClicked?.Invoke();
        }
    }
}