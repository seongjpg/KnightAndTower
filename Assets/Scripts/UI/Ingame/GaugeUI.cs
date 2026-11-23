using UnityEngine;
using UnityEngine.UI;

namespace KnightTower.UI.InGame
{
    // BattleHUD 방식 게이지. 채움은 앵커로 길이를 조절하고, 줄어든 만큼 흰 잔상이 잠깐 남았다가 따라 내려온다. 값 텍스트는 바뀔 때만 갱신한다
    public class GaugeUI : MonoBehaviour
    {
        [SerializeField] private RectTransform _fill;
        [SerializeField] private RectTransform _trail;
        [SerializeField] private Text _valueText;
        [SerializeField] private bool _useTrail = true;
        [SerializeField] private float _trailDelay = 0.35f;
        [SerializeField] private float _trailSpeed = 1.2f;

        private float _ratio = -1f;
        private float _trailRatio;
        private float _trailWait;
        private float _shownFill = -1f;
        private float _shownTrail = -1f;
        private int _shownCurrent = -1;
        private int _shownMax = -1;

        public void Set(float current, float max)
        {
            float ratio = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            UpdateTrail(ratio);
            SetWidth(_fill, ratio, ref _shownFill);
            SetWidth(_trail, _trailRatio, ref _shownTrail);

            int shownCurrent = Mathf.Max(0, Mathf.CeilToInt(current - 0.001f));
            int shownMax = Mathf.CeilToInt(max - 0.001f);

            if (shownCurrent == _shownCurrent && shownMax == _shownMax)
            {
                return;
            }

            _shownCurrent = shownCurrent;
            _shownMax = shownMax;
            _valueText.text = $"{shownCurrent} / {shownMax}";
        }

        // 줄면 잔상을 잠깐 멈췄다가 일정 속도로 따라 내리고, 늘면 잔상을 바로 맞춘다
        private void UpdateTrail(float ratio)
        {
            if (!_useTrail || _ratio < 0f)
            {
                _ratio = ratio;
                _trailRatio = ratio;
                return;
            }

            if (ratio < _ratio)
            {
                _trailWait = _trailDelay;
            }
            else if (ratio > _ratio)
            {
                _trailRatio = ratio;
            }

            _ratio = ratio;

            if (_trailRatio <= ratio)
            {
                _trailRatio = ratio;
                return;
            }

            if (_trailWait > 0f)
            {
                _trailWait -= Time.deltaTime;
                return;
            }

            _trailRatio = Mathf.Max(ratio, _trailRatio - _trailSpeed * Time.deltaTime);
        }

        private static void SetWidth(RectTransform rect, float ratio, ref float shown)
        {
            if (Mathf.Approximately(ratio, shown))
            {
                return;
            }

            shown = ratio;
            rect.anchorMax = new Vector2(ratio, 1f);
        }
    }
}