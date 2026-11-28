using System;
using KnightTower.Data;
using UnityEngine;
using UnityEngine.UI;

namespace KnightTower.UI.InGame
{
    // 강화 카드 한 장. 이름·설명(대상·종류 줄은 선택)을 보여 주고 클릭되면 자기 순번을 알린다. 배경을 이미지로 쓰면 대상별 색 입히기를 끈다
    [RequireComponent(typeof(Button))]
    public class UpgradeCardSlotUI : MonoBehaviour
    {
        [SerializeField] private Text _categoryText;
        [SerializeField] private Text _nameText;
        [SerializeField] private Text _descriptionText;
        [SerializeField] private Image _background;
        [SerializeField] private bool _tintBackgroundByTarget = true;
        [SerializeField] private Color _playerColor = new Color(0.2f, 0.32f, 0.5f, 0.95f);
        [SerializeField] private Color _towerColor = new Color(0.45f, 0.32f, 0.15f, 0.95f);

        private Button _button;
        private int _index;

        public event Action<int> Clicked;

        private void Awake()
        {
            _button = GetComponent<Button>();
            _button.onClick.AddListener(HandleClick);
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

            if (_tintBackgroundByTarget && _background != null)
            {
                _background.color = upgrade.Target == UpgradeTarget.Player ? _playerColor : _towerColor;
            }
            gameObject.SetActive(true);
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