using System;
using System.Collections.Generic;
using KnightTower.Core;
using KnightTower.Data;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KnightTower.UI.InGame
{
    // 강화 카드 3택 1 팝업. 제시된 카드를 칸에 채워 보여 주고, 클릭된 카드의 순번을 알린다. 선택 처리는 UIManager가 UpgradeManager에 요청한다
    public class UpgradeCardUI : MonoBehaviour
    {
        [SerializeField] private GameObject _root;
        [SerializeField] private TMP_Text _titleText; // 웹 빌드에서 큰 한글이 안 보이는 문제로 TMP 사용
        [SerializeField] private UpgradeCardSlotUI[] _slots;

        public event Action<int> CardChosen;

        // 카드가 떠 있는 동안 언어가 바뀌면 같은 카드로 다시 그린다
        private UpgradeOfferKind _shownKind;
        private IReadOnlyList<UpgradeData> _shownOffers;

        private void Awake()
        {
            Loc.Changed += HandleLanguageChanged;
            for (int i = 0; i < _slots.Length; i++)
            {
                _slots[i].Clicked += HandleSlotClicked;
            }

            _root.SetActive(false);
        }

        private void OnDestroy()
        {
            Loc.Changed -= HandleLanguageChanged;
            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i] != null)
                {
                    _slots[i].Clicked -= HandleSlotClicked;
                }
            }
        }

        public void Show(UpgradeOfferKind kind, IReadOnlyList<UpgradeData> offers)
        {
            _shownKind = kind;
            _shownOffers = offers;
            _titleText.text = Loc.Get(kind == UpgradeOfferKind.LevelUp ? "card.title.levelup" : "card.title.wave");

            for (int i = 0; i < _slots.Length; i++)
            {
                if (i < offers.Count)
                {
                    _slots[i].Show(offers[i], i);
                }
                else
                {
                    _slots[i].Hide();
                }
            }

            _root.SetActive(true);
            ClearSelection();
        }

        public void Hide()
        {
            _root.SetActive(false);
        }

        private void HandleLanguageChanged()
        {
            if (_root.activeSelf && _shownOffers != null)
            {
                Show(_shownKind, _shownOffers);
            }
        }

        private void HandleSlotClicked(int index)
        {
            ClearSelection();
            CardChosen?.Invoke(index);
        }

        // 클릭한 카드 버튼이 선택된 채로 남으면 Space(돌진 키)가 UI 제출로 읽혀 다음 카드가 저절로 골라지므로 선택을 비운다
        private static void ClearSelection()
        {
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }
        }
    }
}