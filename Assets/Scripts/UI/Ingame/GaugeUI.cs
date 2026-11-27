using UnityEngine;
using UnityEngine.UI;

namespace KnightTower.UI.InGame
{
    // BattleHUD 방식 게이지. 줄면 바로 내려가고 흰 잔상이 잠깐 남았다 따라 내려오며, 늘면(회복) 일정 속도로 차오른다. 가로 막대(앵커)와 원형(Image Filled) 모두 지원하고, 값 텍스트는 실제 값으로 바뀔 때만 갱신한다
    public class GaugeUI : MonoBehaviour
    {
        [SerializeField] private GaugeFillMode _fillMode = GaugeFillMode.Anchor;
        [SerializeField] private RectTransform _fill;
        [SerializeField] private RectTransform _trail;
        [SerializeField] private Text _valueText;

        [Header("잔상 (줄어들 때)")]
        [SerializeField] private bool _useTrail = true;
        [SerializeField] private float _trailDelay = 0.35f;
        [SerializeField] private float _trailSpeed = 1.2f;

        [Header("차오르기 (늘어날 때)")]
        [SerializeField] private bool _animateRise = true;
        [SerializeField] private float _riseSpeed = 0.6f;

        private Image _fillImage;
        private Image _trailImage;
        private bool _isInitialized;
        private float _fillRatio;
        private float _trailRatio;
        private float _trailWait;
        private float _shownFill = -1f;
        private float _shownTrail = -1f;
        private int _shownCurrent = -1;
        private int _shownMax = -1;

        private void Awake()
        {
            if (_fillMode != GaugeFillMode.ImageFill)
            {
                return;
            }

            _fillImage = _fill.GetComponent<Image>();
            _trailImage = _trail != null ? _trail.GetComponent<Image>() : null;
        }

        public void Set(float current, float max)
        {
            float target = max > 0f ? Mathf.Clamp01(current / max) : 0f;

            if (_isInitialized)
            {
                Animate(target, Time.deltaTime);
            }
            else
            {
                _isInitialized = true;
                _fillRatio = target;
                _trailRatio = target;
            }

            ApplyRatio(_fill, _fillImage, _fillRatio, ref _shownFill);

            if (_trail != null)
            {
                ApplyRatio(_trail, _trailImage, _trailRatio, ref _shownTrail);
            }

            RefreshText(current, max);
        }

        // 줄면 채움을 바로 내리고 잔상을 잠깐 멈췄다가 따라 내린다. 늘면 채움을 riseSpeed(초당 비율)로 올린다
        private void Animate(float target, float deltaTime)
        {
            if (target < _fillRatio)
            {
                if (_useTrail)
                {
                    _trailRatio = Mathf.Max(_trailRatio, _fillRatio);
                    _trailWait = _trailDelay;
                }

                _fillRatio = target;
            }
            else if (target > _fillRatio)
            {
                _fillRatio = _animateRise ? Mathf.MoveTowards(_fillRatio, target, _riseSpeed * deltaTime) : target;
            }

            if (!_useTrail || _trailRatio <= _fillRatio)
            {
                _trailRatio = _fillRatio;
                return;
            }

            if (_trailWait > 0f)
            {
                _trailWait -= deltaTime;
                return;
            }

            _trailRatio = Mathf.Max(_fillRatio, _trailRatio - _trailSpeed * deltaTime);
        }

        private void ApplyRatio(RectTransform rect, Image image, float ratio, ref float shown)
        {
            if (Mathf.Approximately(ratio, shown))
            {
                return;
            }

            shown = ratio;

            if (_fillMode == GaugeFillMode.ImageFill)
            {
                image.fillAmount = ratio;
                return;
            }

            rect.anchorMax = new Vector2(ratio, 1f);
        }

        private void RefreshText(float current, float max)
        {
            if (_valueText == null)
            {
                return;
            }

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
    }
}