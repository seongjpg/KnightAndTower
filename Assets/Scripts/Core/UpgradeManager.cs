using System;
using System.Collections.Generic;
using KnightTower.Data;
using KnightTower.Players;
using KnightTower.Players.Boons;
using KnightTower.Towers;
using KnightTower.Towers.Skills;
using UnityEngine;

namespace KnightTower.Core
{
    // 강화 카드 관리. 레벨업(플레이어 카드)·웨이브 보상(타워 카드) 후보를 종류별 가중치로 뽑아 제시하고, 고른 카드를 플레이어 또는 타워에 적용한다
    public class UpgradeManager : MonoBehaviour
    {
        private static readonly int UpgradeKindCount = Enum.GetValues(typeof(UpgradeKind)).Length;

        [SerializeField] private PlayerController _player;
        [SerializeField] private TowerController _tower;
        [SerializeField] private UpgradeData[] _playerCards;
        [SerializeField] private UpgradeData[] _towerCards;
        [SerializeField] private int _offerCount = 3;

        [Header("종류별 가중치")]
        [SerializeField] private float _statWeight = 4f;
        [SerializeField] private float _boonUpgradeWeight = 1f;
        [SerializeField] private float _boonSwapWeight = 1f;

        private readonly List<UpgradeData> _offers = new List<UpgradeData>();
        private readonly List<UpgradeData> _candidates = new List<UpgradeData>();
        private readonly int[] _kindCounts = new int[UpgradeKindCount];

        public event Action<UpgradeOfferKind, IReadOnlyList<UpgradeData>> OffersPresented;
        public event Action<UpgradeData> UpgradeApplied;
        public event Action OfferResolved;

        public IReadOnlyList<UpgradeData> Offers => _offers;
        public bool IsOffering => _offers.Count > 0;
        public UpgradeOfferKind OfferKind { get; private set; }
        public IReadOnlyList<UpgradeData> PlayerCards => _playerCards;
        public IReadOnlyList<UpgradeData> TowerCards => _towerCards;

        // 적용 가능한 카드 중에서 제시 개수만큼 겹치지 않게 뽑는다. 후보가 없으면 false
        public bool PresentOffers(UpgradeOfferKind kind)
        {
            if (IsOffering)
            {
                return false;
            }

            CollectCandidates(kind == UpgradeOfferKind.LevelUp ? _playerCards : _towerCards);

            while (_offers.Count < _offerCount && _candidates.Count > 0)
            {
                _offers.Add(PickWeighted());
            }

            if (_offers.Count == 0)
            {
                return false;
            }

            OfferKind = kind;
            OffersPresented?.Invoke(kind, _offers);
            return true;
        }

        // 제시된 카드 중 하나를 적용하고 제시를 끝낸다
        public bool Choose(int index)
        {
            if (index < 0 || index >= _offers.Count)
            {
                return false;
            }

            if (!Apply(_offers[index]))
            {
                return false;
            }

            _offers.Clear();
            OfferResolved?.Invoke();
            return true;
        }

        // 카드 대상(플레이어/타워)에 바로 적용한다. 테스트 드라이버도 이 메서드를 쓴다
        public bool Apply(UpgradeData upgrade)
        {
            if (!CanApply(upgrade))
            {
                Debug.LogWarning($"[Upgrade] 적용할 수 없는 강화 카드입니다: {(upgrade != null ? upgrade.DisplayName : "없음")}");
                return false;
            }

            bool isApplied = upgrade.Target == UpgradeTarget.Player ? _player.ApplyUpgrade(upgrade) : _tower.ApplyUpgrade(upgrade);

            if (isApplied)
            {
                UpgradeApplied?.Invoke(upgrade);
            }

            return isApplied;
        }

        // 최대 레벨 특수능력 업그레이드, 지금 가진 특수능력으로의 교체, 없는 능력치 강화는 적용할 수 없다
        public bool CanApply(UpgradeData upgrade)
        {
            if (upgrade == null)
            {
                return false;
            }

            return upgrade.Target == UpgradeTarget.Player ? CanApplyToPlayer(upgrade) : CanApplyToTower(upgrade);
        }

        private bool CanApplyToPlayer(UpgradeData upgrade)
        {
            PlayerModel model = _player.Model;

            switch (upgrade.Kind)
            {
                case UpgradeKind.Stat:
                    return model.Stats.Has(upgrade.StatType);
                case UpgradeKind.BoonUpgrade:
                    return model.Boon != null && !model.IsBoonMaxLevel;
                case UpgradeKind.BoonSwap:
                    return upgrade.Boon is PlayerBoon && upgrade.Boon != model.Boon;
                default:
                    return false;
            }
        }

        private bool CanApplyToTower(UpgradeData upgrade)
        {
            TowerModel model = _tower.Model;

            if (model.IsDead)
            {
                return false;
            }

            switch (upgrade.Kind)
            {
                case UpgradeKind.Stat:
                    return model.Stats.Has(upgrade.StatType);
                case UpgradeKind.BoonUpgrade:
                    return model.Skill != null && !model.IsSkillMaxLevel;
                case UpgradeKind.BoonSwap:
                    return upgrade.Boon is TowerSkill && upgrade.Boon != model.Skill;
                default:
                    return false;
            }
        }

        private void CollectCandidates(UpgradeData[] pool)
        {
            _candidates.Clear();

            if (pool == null)
            {
                return;
            }

            for (int i = 0; i < pool.Length; i++)
            {
                if (CanApply(pool[i]) && !_candidates.Contains(pool[i]))
                {
                    _candidates.Add(pool[i]);
                }
            }
        }

        // 종류 가중치를 그 종류의 후보 수로 나눠 카드별 가중치로 쓴다 (능력치 4 : 업그레이드 1 : 교체 1은 종류 단위 확률)
        private UpgradeData PickWeighted()
        {
            Array.Clear(_kindCounts, 0, _kindCounts.Length);

            for (int i = 0; i < _candidates.Count; i++)
            {
                _kindCounts[(int)_candidates[i].Kind]++;
            }

            float total = 0f;

            for (int i = 0; i < _candidates.Count; i++)
            {
                total += GetCardWeight(_candidates[i].Kind);
            }

            float roll = UnityEngine.Random.value * total;
            int picked = _candidates.Count - 1;

            for (int i = 0; i < _candidates.Count; i++)
            {
                roll -= GetCardWeight(_candidates[i].Kind);

                if (roll <= 0f)
                {
                    picked = i;
                    break;
                }
            }

            UpgradeData card = _candidates[picked];
            _candidates.RemoveAt(picked);
            return card;
        }

        private float GetCardWeight(UpgradeKind kind)
        {
            int count = _kindCounts[(int)kind];
            return count > 0 ? GetKindWeight(kind) / count : 0f;
        }

        private float GetKindWeight(UpgradeKind kind)
        {
            switch (kind)
            {
                case UpgradeKind.Stat:
                    return _statWeight;
                case UpgradeKind.BoonUpgrade:
                    return _boonUpgradeWeight;
                case UpgradeKind.BoonSwap:
                    return _boonSwapWeight;
                default:
                    return 0f;
            }
        }
    }
}