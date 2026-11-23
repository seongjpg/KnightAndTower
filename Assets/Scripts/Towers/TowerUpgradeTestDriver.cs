//using KnightTower.Data;
//using UnityEngine;
//using UnityEngine.InputSystem;

//namespace KnightTower.Towers
//{
//    // 임시 테스트 드라이버. 키패드 1부터 순서대로 타워 강화 카드를, 키패드 0으로 웨이브 클리어 회복을 적용하고 결과를 콘솔에 찍는다
//    public class TowerUpgradeTestDriver : MonoBehaviour
//    {
//        [SerializeField] private TowerController _tower;
//        [SerializeField] private UpgradeData[] _upgrades;

//        private void Start()
//        {
//            LogSkill("시작 특수능력");
//        }

//        private void Update()
//        {
//            Keyboard keyboard = Keyboard.current;

//            if (keyboard == null || _upgrades == null)
//            {
//                return;
//            }

//            if (keyboard.numpad0Key.wasPressedThisFrame)
//            {
//                _tower.RecoverOnWaveClear();
//                Debug.Log($"[TowerUpgrade] 웨이브 클리어 회복 → 체력 {_tower.Model.Health.Current}/{_tower.Model.Health.MaxHp}");
//            }

//            int count = Mathf.Min(_upgrades.Length, Key.Numpad9 - Key.Numpad1 + 1);

//            for (int i = 0; i < count; i++)
//            {
//                if (keyboard[Key.Numpad1 + i].wasPressedThisFrame)
//                {
//                    Apply(_upgrades[i]);
//                }
//            }
//        }

//        private void Apply(UpgradeData upgrade)
//        {
//            TowerModel model = _tower.Model;

//            if (upgrade != null && upgrade.Kind == UpgradeKind.BoonUpgrade && model.IsSkillMaxLevel)
//            {
//                Debug.LogWarning($"[TowerUpgrade] 특수능력이 최대 레벨(Lv{model.MaxSkillLevel})입니다.");
//                return;
//            }

//            if (upgrade == null || !_tower.ApplyUpgrade(upgrade))
//            {
//                Debug.LogWarning("[TowerUpgrade] 적용할 수 없는 강화 카드입니다.");
//                return;
//            }

//            if (upgrade.Kind == UpgradeKind.Stat)
//            {
//                Stat stat = model.Stats.Get(upgrade.StatType);
//                Debug.Log($"[TowerUpgrade] {upgrade.DisplayName} → {stat.Type} {stat.Value} (기본 {stat.BaseValue}, +{stat.BonusRate * 100f}%), 체력 {model.Health.Current}/{model.Health.MaxHp}");
//                return;
//            }

//            LogSkill(upgrade.DisplayName);
//        }

//        private void LogSkill(string label)
//        {
//            TowerModel model = _tower.Model;

//            if (model.Skill != null)
//            {
//                Debug.Log($"[TowerUpgrade] {label} → {model.Skill.GetSummary(model.SkillLevel, model.SkillDamageMultiplier)}");
//            }
//        }
//    }
//}