using System;
using KnightTower.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KnightTower.UI.InGame
{
    // 강화 카드 한 장. 대상별 배경(이미지, 없으면 색) 위에 카드 이미지(카드 에셋 → 대상별 기본 순, 비율 유지)와 이름·설명(대상·종류 줄은 선택)을 보여 주고 클릭되면 자기 순번을 알린다
    [RequireComponent(typeof(Button))]
    public class UpgradeCardSlotUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text _categoryText; // 웹 빌드에서 큰 한글이 안 보이는 문제로 TMP 사용
        [SerializeField] private TMP_Text _nameText;
        [SerializeField] private TMP_Text _descriptionText;
        [SerializeField] private Image _background;
        [SerializeField] private Sprite _playerBackgroundSprite;
        [SerializeField] private Sprite _towerBackgroundSprite;
        [SerializeField] private Image _artwork;
        [SerializeField] private Sprite _playerArtwork;
        [SerializeField] private Sprite _towerArtwork;
        [SerializeField] private bool _tintBackgroundByTarget = true;
        [SerializeField] private Color _playerColor = new Color(0.2f, 0.32f, 0.5f, 0.95f);
        [SerializeField] private Color _towerColor = new Color(0.45f, 0.32f, 0.15f, 0.95f);

        private Button _button;
        private int _index;
        private Sprite _originalBackgroundSprite;

        public event Action<int> Clicked;

        private void Awake()
        {
            _button = GetComponent<Button>();
            _button.onClick.AddListener(HandleClick);

            if (_background != null)
            {
                _originalBackgroundSprite = _background.sprite;
            }

            if (_artwork != null)
            {
                _artwork.preserveAspect = true;
            }
        }

        public void Show(UpgradeData upgrade, int index)
        {
            _index = index;
            _nameText.text = upgrade.DisplayName;
            _descriptionText.text = upgrade.Description;

            if (_categoryText != null)
            {
                _categoryText.text = $"{GetTargetLabel(upgrade.Target)} · {GetKindLabel(upgrade.Kind)}";
            }

            ApplyBackground(upgrade);
            gameObject.SetActive(true);
        }

        // 배경은 대상별 이미지(원본 색으로 꽉 채움), 없으면 대상별 색. 그 위 카드 이미지는 비율을 지켜 원본 색으로 보이고, 없으면 숨긴다
        private void ApplyBackground(UpgradeData upgrade)
        {
            bool isPlayer = upgrade.Target == UpgradeTarget.Player;

            if (_background != null)
            {
                Sprite backgroundSprite = isPlayer ? _playerBackgroundSprite : _towerBackgroundSprite;

                if (backgroundSprite != null)
                {
                    _background.sprite = backgroundSprite;
                    _background.color = Color.white;
                }
                else
                {
                    _background.sprite = _originalBackgroundSprite;

                    if (_tintBackgroundByTarget)
                    {
                        _background.color = isPlayer ? _playerColor : _towerColor;
                    }
                }
            }

            if (_artwork == null)
            {
                return;
            }

            Sprite sprite = upgrade.Artwork != null ? upgrade.Artwork : isPlayer ? _playerArtwork : _towerArtwork;
            _artwork.sprite = sprite;
            _artwork.color = Color.white;
            _artwork.enabled = sprite != null;
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        private void HandleClick()
        {
            Clicked?.Invoke(_index);
        }

        private static string GetTargetLabel(UpgradeTarget target)
        {
            return Loc.Get(target == UpgradeTarget.Player ? "card.target.player" : "card.target.tower");
        }

        private static string GetKindLabel(UpgradeKind kind)
        {
            switch (kind)
            {
                case UpgradeKind.Stat:
                    return Loc.Get("card.kind.stat");
                case UpgradeKind.BoonUpgrade:
                    return Loc.Get("card.kind.boon_upgrade");
                case UpgradeKind.BoonSwap:
                    return Loc.Get("card.kind.boon_swap");
                default:
                    return string.Empty;
            }
        }
    }
}