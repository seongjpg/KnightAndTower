using KnightTower.Core;
using KnightTower.UI.InGame;
using UnityEngine;
using UnityEngine.UI;

namespace KnightTower.UI
{
    // 인게임 UI 루트. 매 프레임 GameManager에 표시 정보를 요청해 각 HUD에 넘긴다. 지정한 폰트를 하위 텍스트 전체에 적용한다
    public class UIManager : MonoBehaviour
    {
        [SerializeField] private GameManager _gameManager;
        [SerializeField] private Font _font;
        [SerializeField] private PlayerStatusUI _playerStatus;
        [SerializeField] private TowerStatusUI _towerStatus;
        [SerializeField] private WaveStatusUI _waveStatus;

        private void Awake()
        {
            ApplyFont();
        }

        private void Start()
        {
            if (_gameManager == null)
            {
                _gameManager = GameManager.Instance;
            }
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
        }

        // 웹 빌드에서는 OS 폰트가 없으므로 한글이 들어 있는 폰트를 지정해야 한다
        private void ApplyFont()
        {
            if (_font == null)
            {
                return;
            }

            Text[] texts = GetComponentsInChildren<Text>(true);

            for (int i = 0; i < texts.Length; i++)
            {
                texts[i].font = _font;
            }
        }
    }
}