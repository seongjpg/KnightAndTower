using System;
using System.Collections.Generic;
using KnightTower.Core;
using KnightTower.Data;
using UnityEngine;
using UnityEngine.UI;

namespace KnightTower.UI.InGame
{
    // 강화 카드 3택 1 팝업. 제시된 카드를 칸에 채워 보여 주고, 클릭된 카드의 순번을 알린다. 선택 처리는 UIManager가 UpgradeManager에 요청한다
    public class UpgradeCardUI : MonoBehaviour
    {
        [SerializeField] private GameObject _root;
        [SerializeField] private Text _titleText;
        [SerializeField] private UpgradeCardSlotUI[] _slots;

        public event Action<int> CardChosen;

        private void Awake()
        {
            for (int i = 0; i < _slots.Length; i++)
            {
                _slots[i].Clicked += HandleSlotClicked;
            }

            _root.SetActive(false);
        }

        private void OnDestroy()
        {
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
            _titleText.text = kind == UpgradeOfferKind.LevelUp ? "레벨 업! 강화를 하나 고르세요" : "웨이브 클리어! 타워 강화를 하나 고르세요";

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
        }

        public void Hide()
        {
            _root.SetActive(false);
        }

        private void HandleSlotClicked(int index)
        {
            CardChosen?.Invoke(index);
        }
    }
}