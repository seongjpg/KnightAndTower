using KnightTower.Core;
using KnightTower.Data;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace KnightTower.UI.InGame
{
    // 플레이어 HUD. 레벨·경험치, 체력, 스킬 쿨타임 4칸과 돌진 칸, 특수능력과 레벨, 능력치 레벨을 표시한다. 레벨·특수능력·능력치 글자와 돌진 칸은 비워 두면 건너뛰고, 돌진을 꺼 두면 돌진 칸을 숨긴다
    public class PlayerStatusUI : MonoBehaviour
    {
        [SerializeField] private Text _levelText;
        [SerializeField] private GaugeUI _experienceGauge;
        [SerializeField] private GaugeUI _healthGauge;
        [SerializeField] private CooldownSlotUI _basicAttackSlot;
        [SerializeField] private CooldownSlotUI _shieldSlot;
        [SerializeField] private CooldownSlotUI _slamSlot;
        [SerializeField] private CooldownSlotUI _lanceSlot;
        [FormerlySerializedAs("_passiveSlot")]
        [SerializeField] private CooldownSlotUI _chargeSlot;
        [SerializeField] private Text _boonText;
        [SerializeField] private Text _statText;

        private int _shownLevel = -1;
        private BoonData _shownBoon;
        private int _shownBoonLevel = -1;
        private int _shownStatKey = -1;
        private int _shownLocVersion = -1;
        private int _shownChargeEnabled = -1;

        public void Refresh(in PlayerHudInfo info)
        {
            // 언어가 바뀌면 글자를 다시 만든다
            if (_shownLocVersion != Loc.Version)
            {
                _shownLocVersion = Loc.Version;
                _shownBoon = null;
                _shownBoonLevel = -1;
                _shownStatKey = -1;
            }

            if (_levelText != null && info.Level != _shownLevel)
            {
                _shownLevel = info.Level;
                _levelText.text = $"Lv {info.Level}";
            }

            _experienceGauge.Set(info.CurrentExperience, info.RequiredExperience);
            _healthGauge.Set(info.CurrentHealth, info.MaxHealth);
            _basicAttackSlot.Set(info.BasicAttack);
            _shieldSlot.Set(info.Shield);
            _slamSlot.Set(info.Slam);
            _lanceSlot.Set(info.Lance);

            RefreshCharge(info);
            RefreshBoon(info);
            RefreshStats(info);
        }

        // 사용 여부가 바뀔 때만 칸을 켜고 끈다
        private void RefreshCharge(in PlayerHudInfo info)
        {
            if (_chargeSlot == null)
            {
                return;
            }

            int isEnabled = info.IsChargeEnabled ? 1 : 0;

            if (isEnabled != _shownChargeEnabled)
            {
                _shownChargeEnabled = isEnabled;
                _chargeSlot.gameObject.SetActive(info.IsChargeEnabled);
            }

            if (info.IsChargeEnabled)
            {
                _chargeSlot.Set(info.Charge);
            }
        }

        private void RefreshBoon(in PlayerHudInfo info)
        {
            if (_boonText == null || (info.Boon == _shownBoon && info.BoonLevel == _shownBoonLevel && _shownBoonLevel >= 0))
            {
                return;
            }

            _shownBoon = info.Boon;
            _shownBoonLevel = info.BoonLevel;
            _boonText.text = info.Boon != null ? Loc.Format("hud.ability_level", info.Boon.DisplayName, info.BoonLevel, info.MaxBoonLevel) : Loc.Get("hud.no_ability");
        }

        // 능력치 레벨 넷을 하나의 키로 묶어 바뀐 경우에만 문자열을 만든다
        private void RefreshStats(in PlayerHudInfo info)
        {
            int key = info.MaxHealthLevel | info.MoveSpeedLevel << 8 | info.AggroGainLevel << 16 | info.AttackPowerLevel << 24;

            if (_statText == null || key == _shownStatKey)
            {
                return;
            }

            _shownStatKey = key;
            _statText.text = Loc.Format("hud.player_stats", info.MaxHealthLevel, info.MoveSpeedLevel, info.AggroGainLevel, info.AttackPowerLevel);
        }
    }
}