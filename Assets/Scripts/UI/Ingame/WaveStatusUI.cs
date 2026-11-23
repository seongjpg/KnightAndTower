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

        public void Refresh(in WaveHudInfo info)
        {
            bool isReady = info.ReadyRemaining > 0f;
            int wave = isReady ? info.NextWave : info.CurrentWave;

            if (wave != _shownWave || info.TotalWaves != _shownTotal)
            {
                _shownWave = wave;
                _shownTotal = info.TotalWaves;
                _waveText.text = $"WAVE {wave} / {info.TotalWaves}";
            }

            if (info.RemainingEnemies != _shownRemaining)
            {
                _shownRemaining = info.RemainingEnemies;
                _remainingText.text = $"남은 적 {info.RemainingEnemies}";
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
                _readyText.text = $"다음 웨이브까지 {ready}";
            }
        }
    }
}