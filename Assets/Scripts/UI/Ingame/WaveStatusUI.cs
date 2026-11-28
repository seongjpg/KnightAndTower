using KnightTower.Core;
using UnityEngine;
using UnityEngine.UI;

namespace KnightTower.UI.InGame
{
    // 웨이브 HUD. 현재/총 웨이브, 남은 적, 다음 웨이브까지 남은 준비 시간을 표시한다
    public class WaveStatusUI : MonoBehaviour
    {
        [SerializeField] private Text _waveText;
        [SerializeField] private Text _remainingText;
        [SerializeField] private Text _readyText;

        private int _shownWave = -1;
        private int _shownTotal = -1;
        private int _shownRemaining = -1;
        private int _shownReady = -1;
        private int _shownLocVersion = -1;

        public void Refresh(in WaveHudInfo info)
        {
            // 언어가 바뀌면 글자를 다시 만든다
            if (_shownLocVersion != Loc.Version)
            {
                _shownLocVersion = Loc.Version;
                _shownWave = _shownTotal = _shownRemaining = _shownReady = -1;
            }

            bool isReady = info.ReadyRemaining > 0f;
            int wave = isReady ? info.NextWave : info.CurrentWave;

            if (wave != _shownWave || info.TotalWaves != _shownTotal)
            {
                _shownWave = wave;
                _shownTotal = info.TotalWaves;
                _waveText.text = Loc.Format("hud.wave", wave, info.TotalWaves);
            }

            if (info.RemainingEnemies != _shownRemaining)
            {
                _shownRemaining = info.RemainingEnemies;
                _remainingText.text = Loc.Format("hud.remaining", info.RemainingEnemies);
            }

            int ready = isReady ? Mathf.CeilToInt(info.ReadyRemaining) : 0;

            if (ready == _shownReady)
            {
                return;
            }

            _shownReady = ready;
            _readyText.gameObject.SetActive(ready > 0);

            if (ready > 0)
            {
                _readyText.text = Loc.Format("hud.next_wave", ready);
            }
        }
    }
}