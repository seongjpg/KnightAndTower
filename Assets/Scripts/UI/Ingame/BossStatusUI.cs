using KnightTower.Core;
using UnityEngine;
using UnityEngine.UI;

namespace KnightTower.UI.InGame
{
    // 보스 체력바. 보스가 살아 있을 때만 보이고, 이름은 바뀔 때만 갱신한다
    public class BossStatusUI : MonoBehaviour
    {
        [SerializeField] private GameObject _root;
        [SerializeField] private Text _nameText;
        [SerializeField] private GaugeUI _healthGauge;

        private int _shownActive = -1;
        private string _shownName;

        public void Refresh(in BossHudInfo info)
        {
            int active = info.IsActive ? 1 : 0;

            if (active != _shownActive)
            {
                _shownActive = active;
                _root.SetActive(info.IsActive);
            }

            if (!info.IsActive)
            {
                return;
            }

            if (info.Name != _shownName)
            {
                _shownName = info.Name;
                _nameText.text = info.Name;
            }

            _healthGauge.Set(info.CurrentHealth, info.MaxHealth);
        }
    }
}