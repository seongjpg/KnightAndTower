using KnightTower.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KnightTower.UI.Title
{
    // 타이틀 화면. 배치는 TitleUI 프리팹에서 고치고, 이 스크립트는 버튼 동작(시작·설정·크레딧·종료)과 배경 이미지 맞춤만 맡는다. 웹 빌드에서는 종료 버튼을 숨긴다
    public class TitleMenu : MonoBehaviour
    {
        [SerializeField] private SettingsMenu _settings;
        [SerializeField] private CreditsWindow _credits;

        [Header("버튼 (비워 두면 건너뜀)")]
        [SerializeField] private Button _startButton;
        [SerializeField] private Button _settingsButton;
        [SerializeField] private Button _creditsButton;
        [SerializeField] private Button _quitButton;

        [Header("배경 (Source Image를 넣으면 이미지, 비우면 색)")]
        [SerializeField] private Image _background;
        [SerializeField] private bool _coverScreen = true;

        [Header("글꼴")]
        [SerializeField] private bool _applyUiFont = true;

        private void Awake()
        {
            UiFactory.EnsureEventSystem();
            Bind(_startButton, SceneLoader.LoadInGame);
            Bind(_settingsButton, OpenSettings);
            Bind(_creditsButton, OpenCredits);
            Bind(_quitButton, SceneLoader.Quit);

            if (_quitButton != null && Application.platform == RuntimePlatform.WebGLPlayer)
            {
                _quitButton.gameObject.SetActive(false);
            }

            FitBackground();
            // 다국어: 프리팹 고정 글자(나이트 앤 타워, 게임 시작, 설정, 크레딧, 게임 종료)를 번역 키에 연결
            LocalizedText.BindChildren(transform, "title.", "ui.");
            ApplyFont();
        }

        private static void Bind(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button != null)
            {
                button.onClick.AddListener(action);
            }
        }

        // 배경 이미지가 있으면 화면 덮기(비율 유지, 넘치면 잘림) 또는 전체 보이기로 맞춘다
        private void FitBackground()
        {
            if (_background == null || _background.sprite == null)
            {
                return;
            }

            _background.preserveAspect = !_coverScreen;
            AspectRatioFitter fitter = _background.GetComponent<AspectRatioFitter>();

            if (!_coverScreen)
            {
                if (fitter != null)
                {
                    fitter.enabled = false;
                }

                return;
            }

            if (fitter == null)
            {
                fitter = _background.gameObject.AddComponent<AspectRatioFitter>();
            }

            Rect rect = _background.sprite.rect;
            fitter.enabled = true;
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = rect.width / rect.height;
        }

        // 웹 빌드에는 OS 글꼴이 없으므로 하위 글자에 한글 글꼴(UiFont)을 입힌다. 프리팹에서 직접 글꼴을 고르려면 끈다
        private void ApplyFont()
        {
            TMP_FontAsset font = UIFont.Font;

            if (!_applyUiFont || font == null)
            {
                return;
            }

            TMP_Text[] texts = GetComponentsInChildren<TMP_Text>(true);

            for (int i = 0; i < texts.Length; i++)
            {
                texts[i].font = font;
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