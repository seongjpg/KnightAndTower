//using KnightTower.Data;
//using UnityEngine;
//using UnityEngine.InputSystem;

//namespace KnightTower.Players
//{
//    // 임시 테스트 드라이버. F1부터 순서대로 강화 카드를 적용하고 결과를 콘솔에 찍는다
//    public class PlayerUpgradeTestDriver : MonoBehaviour
//    {
//        [SerializeField] private PlayerController _player;
//        [SerializeField] private UpgradeData[] _upgrades;

//        private void Start()
//        {
//            PlayerModel model = _player.Model;

//            if (model.Boon != null)
//            {
//                Debug.Log($"[Upgrade] 시작 특수능력 → {model.Boon.GetSummary(model.BoonLevel)}");
//            }
//        }

//        private void Update()
//        {
//            Keyboard keyboard = Keyboard.current;

//            if (keyboard == null || _upgrades == null)
//            {
//                return;
//            }

//            int count = Mathf.Min(_upgrades.Length, Key.F12 - Key.F1 + 1);

//            for (int i = 0; i < count; i++)
//            {
//                if (keyboard[Key.F1 + i].wasPressedThisFrame)
//                {
//                    Apply(_upgrades[i]);
//                }
//            }
//        }

//        private void Apply(UpgradeData upgrade)
//        {
//            PlayerModel model = _player.Model;

//            if (upgrade != null && upgrade.Kind == UpgradeKind.BoonUpgrade && model.IsBoonMaxLevel)
//            {
//                Debug.LogWarning($"[Upgrade] 특수능력이 최대 레벨(Lv{model.MaxBoonLevel})입니다.");
//                return;
//            }

//            if (upgrade == null || !_player.ApplyUpgrade(upgrade))
//            {
//                Debug.LogWarning("[Upgrade] 적용할 수 없는 강화 카드입니다.");
//                return;
//            }

//            if (upgrade.Kind == UpgradeKind.Stat)
//            {
//                Stat stat = model.Stats.Get(upgrade.StatType);
//                Debug.Log($"[Upgrade] {upgrade.DisplayName} → {stat.Type} {stat.Value} (기본 {stat.BaseValue}, +{stat.BonusRate * 100f}%)");
//                return;
//            }

//            Debug.Log($"[Upgrade] {upgrade.DisplayName} → {model.Boon.GetSummary(model.BoonLevel)}");
//        }
//    }
//}