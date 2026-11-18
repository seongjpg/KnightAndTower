using UnityEngine;

namespace KnightTower.Data
{
    // 특수능력 에셋의 공통 부모. 강화 카드가 교체 대상으로 참조한다
    public abstract class BoonData : ScriptableObject
    {
        [SerializeField] private string _displayName = "특수능력";
        [SerializeField] private string _description = "";

        public string DisplayName => _displayName;
        public string Description => _description;
    }
}