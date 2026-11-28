using KnightTower.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KnightTower.UI.Title
{
    // 타이틀 화면. 설정창과 같은 톤(UIFactory)으로 런타임에 만든다. 시작(인게임 씬)·설정·크레딧·종료 버튼을 둔다. 웹 빌드에서는 종료 버튼을 숨긴다
    public class TitleMenu : MonoBehaviour
    {
        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

        [SerializeField] private string _gameTitle = "나이트 앤 타워";
        [SerializeField] private string _subtitle = "Knight & Tower";
        [SerializeField] private SettingsMenu _settings;
        [SerializeField] private CreditsWindow _credits;
        [SerializeField] private int _sortingOrder = 100;
        [SerializeField] private Color _backgroundColor = new Color(0.06f, 0.07f, 0.09f, 1f);

        [Header("배경 이미지 (비워 두면 배경색)")]
        [SerializeField] private Sprite _backgroundImage;
        [SerializeField] private Color _backgroundTint = Color.white;
        [SerializeField] private bool _coverScreen = true;

        private void Awake()
        {
            UIFactory.EnsureEventSystem();
            Build();
        }

        private void Build()
        {
            RectTransform canvas = UIFactory.Canvas(transform, "TitleCanvas", _sortingOrder);
            Image background = UIFactory.Fill(canvas, "Background", _backgroundColor, 0f, true);
            ApplyBackgroundImage(background);

            TextMeshProUGUI title = UIFactory.Label(canvas, "Title", _gameTitle, 96, TextAlignmentOptions.Center, UIFactory.TextColor,
                Center, Center, new Vector2(0f, 230f), new Vector2(1400f, 130f));
            title.fontStyle = FontStyles.Bold;
            UIFactory.Label(canvas, "Subtitle", _subtitle, 30, TextAlignmentOptions.Center, UIFactory.SelectedColor,
                Center, Center, new Vector2(0f, 140f), new Vector2(1000f, 44f));

            Vector2 buttonSize = new Vector2(340f, 64f);
            float y = 10f;
            float step = 84f;
            Button start = UIFactory.Button(canvas, "Start", "게임 시작", Center, Center, new Vector2(0f, y), buttonSize, SceneLoader.LoadInGame, 26f);
            start.targetGraphic.color = UIFactory.SelectedColor;
            start.GetComponentInChildren<TMP_Text>().color = UIFactory.DarkTextColor;
            y -= step;
            UIFactory.Button(canvas, "Settings", "설정", Center, Center, new Vector2(0f, y), buttonSize, OpenSettings, 26f);
            y -= step;
            UIFactory.Button(canvas, "Credits", "크레딧", Center, Center, new Vector2(0f, y), buttonSize, OpenCredits, 26f);

            if (Application.platform != RuntimePlatform.WebGLPlayer)
            {
                y -= step;
                UIFactory.Button(canvas, "Quit", "게임 종료", Center, Center, new Vector2(0f, y), buttonSize, SceneLoader.Quit, 26f);
            }
        }

        // 배경 이미지를 넣는다. 화면 덮기면 비율을 유지한 채 화면을 꽉 채우고 넘치는 부분은 잘린다
        private void ApplyBackgroundImage(Image background)
        {
            if (_backgroundImage == null)
            {
                return;
            }

            background.sprite = _backgroundImage;
            background.color = _backgroundTint;
            background.preserveAspect = !_coverScreen;
            if (_coverScreen)
            {
                AspectRatioFitter fitter = background.gameObject.AddComponent<AspectRatioFitter>();
                fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fitter.aspectRatio = _backgroundImage.rect.width / _backgroundImage.rect.height;
            }
        }

        private void OpenSettings()
        {
            if (_settings != null)
            {
                _settings.Open();
            }
        }

        private void OpenCredits()
        {
            if (_credits != null)
            {
                _credits.Open();
            }
        }
    }
}