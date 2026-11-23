using KnightTower.Core;
using UnityEngine;
using UnityEngine.UI;

namespace KnightTower.UI.InGame
{
    // 스킬 슬롯 하나. 남은 쿨타임 비율만큼 덮개를 채우고 남은 초와 최대 쿨타임을 표시한다
    public class CooldownSlotUI : MonoBehaviour
    {
        [SerializeField] private Image _cooldownFill;
        [SerializeField] private Text _remainingText;
        [SerializeField] private Text _maxText;

        private int _shownRemaining = -1;
        private float _shownMax = -1f;

        public void Set(CooldownInfo info)
        {
            _cooldownFill.fillAmount = Mathf.Clamp01(info.RemainingRatio);
            int remaining = info.Remaining > 0f ? Mathf.CeilToInt(info.Remaining) : 0;

            if (remaining != _shownRemaining)
            {
                _shownRemaining = remaining;
                _remainingText.text = remaining > 0 ? remaining.ToString() : string.Empty;
            }

            if (!Mathf.Approximately(info.Max, _shownMax))
            {
                _shownMax = info.Max;
                _maxText.text = $"{info.Max:0.##}초";
            }
        }
    }
}