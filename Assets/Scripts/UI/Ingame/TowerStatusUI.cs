using KnightTower.Core;
using KnightTower.Data;
using KnightTower.Towers.Skills;
using UnityEngine;
using UnityEngine.UI;

namespace KnightTower.UI.InGame
{
    // 타워 HUD. 체력, 특수능력 아이콘·레벨·쿨타임, 능력치 레벨을 표시한다. 체력 외의 칸은 비워 두면 건너뛴다
    public class TowerStatusUI : MonoBehaviour
    {
        [SerializeField] private GaugeUI _healthGauge;
        [SerializeField] private Text _skillText;
        [SerializeField] private CooldownSlotUI _skillSlot;
        [SerializeField] private Image _skillIcon;
        [SerializeField] private Text _statText;

        private BoonData _shownSkill;
        private int _shownSkillLevel = -1;
        private BoonData _shownIconSkill;
        private bool _hasShownIcon;
        private int _shownStatKey = -1;

        public void Refresh(in TowerHudInfo info)
        {
            _healthGauge.Set(info.CurrentHealth, info.MaxHealth);
            if (_skillSlot != null)
            {
                _skillSlot.Set(info.SkillCooldown);
            }

            RefreshIcon(info.Skill);

            if (_skillText != null && (info.Skill != _shownSkill || info.SkillLevel != _shownSkillLevel))
            {
                _shownSkill = info.Skill;
                _shownSkillLevel = info.SkillLevel;
                _skillText.text = info.Skill != null ? $"{info.Skill.DisplayName} Lv{info.SkillLevel}/{info.MaxSkillLevel}" : "특수능력 없음";
            }

            int key = info.MaxHealthLevel | info.AttackPowerLevel << 10 | info.AttackSpeedLevel << 20;

            if (_statText == null || key == _shownStatKey)
            {
                return;
            }

            _shownStatKey = key;
            _statText.text = $"체력 Lv{info.MaxHealthLevel}  공격력 Lv{info.AttackPowerLevel}  공격 속도 Lv{info.AttackSpeedLevel}";
        }

        // 특수능력이 바뀔 때만 아이콘을 바꾼다. 아이콘이 없는 특수능력이면 숨긴다
        private void RefreshIcon(BoonData skill)
        {
            if (_skillIcon == null || (_hasShownIcon && skill == _shownIconSkill))
            {
                return;
            }

            _hasShownIcon = true;
            _shownIconSkill = skill;
            TowerSkill towerSkill = skill as TowerSkill;
            Sprite icon = towerSkill != null ? towerSkill.Icon : null;
            _skillIcon.sprite = icon;
            _skillIcon.enabled = icon != null;
        }
    }
}