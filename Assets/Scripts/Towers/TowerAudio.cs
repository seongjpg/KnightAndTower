using KnightTower.Audio;
using KnightTower.Towers.Skills;
using UnityEngine;

namespace KnightTower.Towers
{
    /// <summary>
    /// 타워 사운드. TowerController의 자동 공격·특수능력 이벤트만 구독하므로 타워 로직과 분리돼 있다.
    /// 이 컴포넌트를 빼면 소리만 안 나고 나머지는 그대로 동작한다.
    /// </summary>
    [RequireComponent(typeof(TowerController))]
    public class TowerAudio : MonoBehaviour
    {
        [Tooltip("타워 소리 묶음(기본 공격 + 특수능력 4종)")]
        [SerializeField] TowerSoundSet sounds;

        TowerController tower;
        bool subscribed;

        void Awake() => tower = GetComponent<TowerController>();

        // 자동 공격·특수능력 객체는 TowerController.Awake에서 만들어지므로 Start에서 구독
        void Start() => Subscribe();

        void OnEnable()
        {
            if (tower != null && tower.AutoAttack != null) Subscribe();
        }

        void OnDisable() => Unsubscribe();

        void Subscribe()
        {
            if (subscribed || tower == null || tower.AutoAttack == null || tower.SkillSlot == null) return;
            tower.AutoAttack.Fired += OnAttack;
            tower.SkillSlot.Fired += OnSkill;
            subscribed = true;
        }

        void Unsubscribe()
        {
            if (!subscribed || tower == null) return;
            if (tower.AutoAttack != null) tower.AutoAttack.Fired -= OnAttack;
            if (tower.SkillSlot != null) tower.SkillSlot.Fired -= OnSkill;
            subscribed = false;
        }

        void OnAttack()
        {
            if (sounds != null) sounds.PlayAttack(tower.Position);
        }

        void OnSkill(TowerSkill skill, Vector2 aimPoint)
        {
            if (sounds == null || skill == null) return;

            // 원거리 광역은 터지는 자리에서, 나머지는 타워에서 소리가 난다
            if (skill is SelectedSpotSkill) sounds.PlaySpecial(TowerSpecialType.RangedBlast, aimPoint);
            else if (skill is LaserSkill) sounds.PlaySpecial(TowerSpecialType.Laser, tower.Position);
            else if (skill is PointShotSkill) sounds.PlaySpecial(TowerSpecialType.PiercingShot, tower.Position);
            else if (skill is AroundTowerSkill) sounds.PlaySpecial(TowerSpecialType.Nova, tower.Position);
        }
    }
}
