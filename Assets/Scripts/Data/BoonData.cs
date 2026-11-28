using UnityEngine;

namespace KnightTower.Data
{
    // 특수능력 에셋의 공통 부모. 강화 카드가 교체 대상으로 참조한다
    public abstract class BoonData : ScriptableObject
    {
        [SerializeField] private string _displayName = "특수능력";
        [SerializeField] private string _description = "";

        // 다국어: 한국어는 에셋 값, 다른 언어는 번역표의 boon.<에셋 이름>.name/desc (없으면 에셋 값)
        public string DisplayName => Loc.Data("boon." + name + ".name", _displayName);
        public string Description => Loc.Data("boon." + name + ".desc", _description);
    }
}