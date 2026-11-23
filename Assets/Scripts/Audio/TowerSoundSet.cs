using UnityEngine;

namespace KnightTower.Audio
{
    /// <summary>타워 특수능력 종류(기획서 4.3). 타워 Q 스킬을 구현할 때 이 값으로 소리를 고른다.</summary>
    public enum TowerSpecialType { RangedBlast, Laser, PiercingShot, Nova }

    /// <summary>
    /// 타워 소리 묶음. 타워 스크립트는 이 에셋 하나만 들고 있으면 된다.
    /// 특수능력은 아직 구현 전이라, 구현할 때 PlaySpecial(종류, 위치)만 부르면 된다.
    /// </summary>
    [CreateAssetMenu(menuName = "Knight and Tower/Tower Sound Set", fileName = "TowerSounds")]
    public class TowerSoundSet : ScriptableObject
    {
        [Tooltip("기본 공격(화살)")] public SoundCue attack;

        [Header("특수능력 (Q)")]
        [Tooltip("원거리 광역 — 지정 위치 폭발")] public SoundCue rangedBlast;
        [Tooltip("레이저 — 직선 2초 지속")] public SoundCue laser;
        [Tooltip("단일 고출력 — 한 발")] public SoundCue piercingShot;
        [Tooltip("범위(주변 반경) — 타워 중심 충격파")] public SoundCue nova;

        public SoundCue SpecialOf(TowerSpecialType type)
        {
            switch (type)
            {
                case TowerSpecialType.RangedBlast: return rangedBlast;
                case TowerSpecialType.Laser: return laser;
                case TowerSpecialType.PiercingShot: return piercingShot;
                default: return nova;
            }
        }

        public void PlayAttack(Vector2 position) => attack.PlayAt(position);
        public void PlaySpecial(TowerSpecialType type, Vector2 position) => SpecialOf(type).PlayAt(position);
    }
}
