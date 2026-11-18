using System.Collections.Generic;
using KnightTower.Data;
using KnightTower.Enemies;
using UnityEngine;

namespace KnightTower.Players.Skills
{
    // 스킬들이 함께 쓰는 참조 묶음. 적 탐색 버퍼를 공유해 GC 할당을 줄인다
    public class PlayerSkillContext
    {
        public PlayerSkillContext(PlayerModel model, PlayerSkillData data, GameObject owner)
        {
            Model = model;
            Data = data;
            Owner = owner;
            EnemyBuffer = new List<EnemyController>();
        }

        public PlayerModel Model { get; }
        public PlayerSkillData Data { get; }
        public GameObject Owner { get; }
        public List<EnemyController> EnemyBuffer { get; }

        public void HitEnemy(EnemyController enemy, float damageRate, float aggro, float stunDuration = 0f, Vector2 knockback = default)
        {
            float damage = Model.AttackPower * damageRate;
            float scaledAggro = aggro * Model.AggroGain;
            enemy.Health.TakeDamage(DamageInfo.FromPlayer(Owner, damage, scaledAggro, stunDuration, knockback));
        }
    }
}