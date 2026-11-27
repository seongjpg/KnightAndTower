using KnightTower.Core;
using KnightTower.Data;
using UnityEngine;
using UnityEngine.UI;

namespace KnightTower.UI.InGame
{
    // 플레이어 HUD. 레벨·경험치, 체력, 스킬 쿨타임 4칸과 패시브 충전 칸, 특수능력과 레벨, 능력치 레벨을 표시한다. 레벨·특수능력·능력치 글자와 패시브 칸은 비워 두면 건너뛴다
    public class PlayerStatusUI : MonoBehaviour
    {
        [SerializeField] private Text _levelText;
        [SerializeField] private GaugeUI _experienceGauge;
        [SerializeField] private GaugeUI _healthGauge;
        [SerializeField] private CooldownSlotUI _basicAttackSlot;
        [SerializeField] private CooldownSlotUI _shieldSlot;
        [SerializeField] private CooldownSlotUI _slamSlot;
        [SerializeField] private CooldownSlotUI _lanceSlot;
        [SerializeField] private CooldownSlotUI _passiveSlot;
        [SerializeField] private Text _boonText;
        [SerializeField] private Text _statText;

        private int _shownLevel = -1;
        private BoonData _shownBoon;
        private int _shownBoonLevel = -1;
        private int _shownStatKey = -1;

        public void Refresh(in PlayerHudInfo info)
        {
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

            if (_passiveSlot != null)
            {
                _passiveSlot.Set(info.Passive);
            }
            RefreshBoon(info);
            RefreshStats(info);
        }

        private void RefreshBoon(in PlayerHudInfo info)
        {
            if (_boonText == null || (info.Boon == _shownBoon && info.BoonLevel == _shownBoonLevel))
            {
                return;
            }

            _shownBoon = info.Boon;
            _shownBoonLevel = info.BoonLevel;
            _boonText.text = info.Boon != null ? $"{info.Boon.DisplayName} Lv{info.BoonLevel}/{info.MaxBoonLevel}" : "특수능력 없음";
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
            _statText.text = $"체력 Lv{info.MaxHealthLevel}  이동 Lv{info.MoveSpeedLevel}  어그로 Lv{info.AggroGainLevel}  공격력 Lv{info.AttackPowerLevel}";
        }
    }
}