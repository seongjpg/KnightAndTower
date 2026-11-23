using System.Collections.Generic;
using System.Text;
using KnightTower.Data;
using KnightTower.Players;
using KnightTower.Towers;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KnightTower.Core
{
    // 임시 테스트 드라이버. F1~F12 플레이어 카드·키패드 1~9 타워 카드 즉시 적용, 키패드 0 웨이브 클리어 회복, 카드 제시 중 Z·X·C로 선택
    public class UpgradeTestDriver : MonoBehaviour
    {
        [SerializeField] private UpgradeManager _upgradeManager;
        [SerializeField] private PlayerController _player;
        [SerializeField] private TowerController _tower;

        private readonly StringBuilder _builder = new StringBuilder();

        private void OnEnable()
        {
            _upgradeManager.OffersPresented += HandleOffersPresented;
            _upgradeManager.UpgradeApplied += HandleUpgradeApplied;
        }

        private void OnDisable()
        {
            _upgradeManager.OffersPresented -= HandleOffersPresented;
            _upgradeManager.UpgradeApplied -= HandleUpgradeApplied;
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;

            if (keyboard == null)
            {
                return;
            }

            if (_upgradeManager.IsOffering)
            {
                UpdateChoice(keyboard);
                return;
            }

            ApplyByKeys(keyboard, _upgradeManager.PlayerCards, Key.F1, Key.F12 - Key.F1 + 1);
            ApplyByKeys(keyboard, _upgradeManager.TowerCards, Key.Numpad1, Key.Numpad9 - Key.Numpad1 + 1);

            if (keyboard.numpad0Key.wasPressedThisFrame)
            {
                _tower.RecoverOnWaveClear();
                Debug.Log($"[Upgrade] 타워 웨이브 클리어 회복 → 체력 {_tower.Model.Health.Current}/{_tower.Model.Health.MaxHp}");
            }
        }

        private void UpdateChoice(Keyboard keyboard)
        {
            if (keyboard.zKey.wasPressedThisFrame)
            {
                _upgradeManager.Choose(0);
            }
            else if (keyboard.xKey.wasPressedThisFrame)
            {
                _upgradeManager.Choose(1);
            }
            else if (keyboard.cKey.wasPressedThisFrame)
            {
                _upgradeManager.Choose(2);
            }
        }

        private void ApplyByKeys(Keyboard keyboard, IReadOnlyList<UpgradeData> cards, Key firstKey, int keyCount)
        {
            if (cards == null)
            {
                return;
            }

            int count = Mathf.Min(cards.Count, keyCount);

            for (int i = 0; i < count; i++)
            {
                if (keyboard[firstKey + i].wasPressedThisFrame)
                {
                    _upgradeManager.Apply(cards[i]);
                }
            }
        }

        private void HandleOffersPresented(UpgradeOfferKind kind, IReadOnlyList<UpgradeData> offers)
        {
            _builder.Clear();
            _builder.Append(kind == UpgradeOfferKind.LevelUp ? "[Upgrade] 레벨업 카드" : "[Upgrade] 웨이브 보상 카드");

            for (int i = 0; i < offers.Count; i++)
            {
                _builder.Append("  ").Append("ZXC"[i]).Append(": ").Append(offers[i].DisplayName).Append(" (").Append(offers[i].Description).Append(')');
            }

            Debug.Log(_builder.ToString());
        }

        private void HandleUpgradeApplied(UpgradeData upgrade)
        {
            if (upgrade.Target == UpgradeTarget.Player)
            {
                LogPlayer(upgrade);
            }
            else
            {
                LogTower(upgrade);
            }
        }

        private void LogPlayer(UpgradeData upgrade)
        {
            PlayerModel model = _player.Model;

            if (upgrade.Kind == UpgradeKind.Stat)
            {
                Stat stat = model.Stats.Get(upgrade.StatType);
                Debug.Log($"[Upgrade] {upgrade.DisplayName} → {stat.Type} {stat.Value} (Lv{stat.UpgradeCount}, +{stat.BonusRate * 100f}%), 체력 {model.Health.Current}/{model.Health.MaxHp}");
                return;
            }

            Debug.Log($"[Upgrade] {upgrade.DisplayName} → {model.Boon.GetSummary(model.BoonLevel)}");
        }

        private void LogTower(UpgradeData upgrade)
        {
            TowerModel model = _tower.Model;

            if (upgrade.Kind == UpgradeKind.Stat)
            {
                Stat stat = model.Stats.Get(upgrade.StatType);
                Debug.Log($"[Upgrade] {upgrade.DisplayName} → {stat.Type} {stat.Value} (Lv{stat.UpgradeCount}, +{stat.BonusRate * 100f}%), 체력 {model.Health.Current}/{model.Health.MaxHp}");
                return;
            }

            Debug.Log($"[Upgrade] {upgrade.DisplayName} → {model.Skill.GetSummary(model.SkillLevel, model.SkillDamageMultiplier)}");
        }
    }
}