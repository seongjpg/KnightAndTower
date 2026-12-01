using KnightTower.Core;
using KnightTower.UI.InGame;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KnightTower.UI
{
    // 인게임 UI 루트. 매 프레임 GameManager에 표시 정보를 요청해 각 HUD(보스 체력바 포함)에 넘기고, 강화 카드 팝업을 열고 닫으며 선택을 UpgradeManager에 요청하고, 게임이 끝나면 결과 화면을 띄운다. 지정한 폰트를 텍스트 전체에 적용한다
    public class UIManager : MonoBehaviour
    {
        [SerializeField] private GameManager _gameManager;
        [SerializeField] private Font _font;
        [SerializeField] private PlayerStatusUI _playerStatus;
        [SerializeField] private TowerStatusUI _towerStatus;
        [SerializeField] private WaveStatusUI _waveStatus;
        [SerializeField] private BossStatusUI _bossStatus;
        [SerializeField] private UpgradeCardUI _upgradeCards;
        [SerializeField] private ResultUI _result;

        private UpgradeManager _upgradeManager;

        private void Awake()
        {
            ApplyFont(GetComponentsInChildren<Text>(true));
            ApplyTmpFont(GetComponentsInChildren<TMP_Text>(true));
            LocalizedText.BindChildren(transform, HudLabelKeys); // 다국어: 슬롯 이름·조작 키 같은 고정 글자

            ApplyFontOutside(_upgradeCards);
            ApplyFontOutside(_bossStatus);
        }

        // 다국어: HUD 프리팹의 고정 글자로 취급하는 번역 키(실행 중에 바뀌는 글자는 넣지 않는다)
        private static readonly string[] HudLabelKeys = { "hud.slot.", "hud.key.", "hud.label." };

        private void Start()
        {
            if (_gameManager == null)
            {
                _gameManager = GameManager.Instance;
            }

            if (_gameManager == null)
            {
                return;
            }

            if (_result != null)
            {
                _gameManager.GameEnded += HandleGameEnded;
                _result.RestartClicked += _gameManager.RestartGame;
                _result.TitleClicked += _gameManager.GoToTitle;
                _result.QuitClicked += _gameManager.QuitGame;
            }

            if (_upgradeCards == null)
            {
                return;
            }

            _upgradeManager = _gameManager.UpgradeManager;
            _upgradeManager.OffersPresented += _upgradeCards.Show;
            _upgradeManager.OfferResolved += HandleOfferResolved;
            _upgradeCards.CardChosen += HandleCardChosen;

            if (_upgradeManager.IsOffering)
            {
                _upgradeCards.Show(_upgradeManager.OfferKind, _upgradeManager.Offers);
            }
        }

        private void OnDestroy()
        {
            if (_gameManager != null && _result != null)
            {
                _gameManager.GameEnded -= HandleGameEnded;
                _result.RestartClicked -= _gameManager.RestartGame;
                _result.TitleClicked -= _gameManager.GoToTitle;
                _result.QuitClicked -= _gameManager.QuitGame;
            }

            if (_upgradeManager == null)
            {
                return;
            }

            _upgradeManager.OffersPresented -= _upgradeCards.Show;
            _upgradeManager.OfferResolved -= HandleOfferResolved;
            _upgradeCards.CardChosen -= HandleCardChosen;
        }

        private void LateUpdate()
        {
            if (_gameManager == null)
            {
                return;
            }

            _playerStatus.Refresh(_gameManager.GetPlayerInfo());
            _towerStatus.Refresh(_gameManager.GetTowerInfo());
            _waveStatus.Refresh(_gameManager.GetWaveInfo());

            if (_bossStatus != null)
            {
                _bossStatus.Refresh(_gameManager.GetBossInfo());
            }
        }

        private void HandleGameEnded(bool isVictory)
        {
            if (_upgradeCards != null)
            {
                _upgradeCards.Hide();
            }
            _result.Show(_gameManager.GetResultInfo());
        }

        // GameManager가 같은 이벤트에서 다음 카드를 먼저 띄웠을 수 있으므로, 제시 중인 카드가 없을 때만 닫는다
        private void HandleOfferResolved()
        {
            if (!_upgradeManager.IsOffering)
            {
                _upgradeCards.Hide();
            }
        }

        private void HandleCardChosen(int index)
        {
            _upgradeManager.Choose(index);
        }

        // HUD 밖에 따로 둔 프리팹(카드 팝업, 보스 체력바)에도 같은 폰트를 적용한다
        private void ApplyFontOutside(Component view)
        {
            if (view != null && !view.transform.IsChildOf(transform))
            {
                ApplyFont(view.GetComponentsInChildren<Text>(true));
                ApplyTmpFont(view.GetComponentsInChildren<TMP_Text>(true));
                LocalizedText.BindChildren(view.transform, HudLabelKeys);
            }
        }

        // TMP 글자(카드, 웨이브)에 한글 TMP 폰트를 입히고, 붙어 있는 Outline 효과(TMP에는 먹지 않음)를 TMP 외곽선으로 바꾼다
        private static void ApplyTmpFont(TMP_Text[] texts)
        {
            TMP_FontAsset font = UIFont.Font;

            for (int i = 0; i < texts.Length; i++)
            {
                if (font != null)
                {
                    texts[i].font = font;
                }

                Outline outline = texts[i].GetComponent<Outline>();

                if (outline != null)
                {
                    outline.enabled = false;
                    texts[i].outlineColor = outline.effectColor;
                    texts[i].outlineWidth = 0.2f;
                }
            }
        }

        // 웹 빌드에서는 OS 폰트가 없어 한글이 그려지지 않으므로 한글 폰트를 입힌다. 지정한 폰트가 없으면 Resources의 나눔고딕을 쓴다
        private void ApplyFont(Text[] texts)
        {
            Font font = _font != null ? _font : UIFont.LegacyFont;

            if (font == null)
            {
                Debug.LogWarning("[UI] 한글 폰트가 없어 웹 빌드에서 한글이 보이지 않습니다. UIManager의 Font를 지정하거나 Resources/Fonts/NanumGothic.ttf를 넣으세요.");
                return;
            }

            for (int i = 0; i < texts.Length; i++)
            {
                texts[i].font = font;
            }
        }
    }
}