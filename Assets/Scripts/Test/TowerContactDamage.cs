using System.Collections.Generic;
using KnightTower.Enemies;
using UnityEngine;

namespace KnightTower.Testing
{
    /// <summary>
    /// 타워 접촉 피해(기획서 4.1 "근접한 적에게 공격력 비례 지속 피해") — 추천값.
    /// 타워 몸에서 contactRange 안의 모든 적에게 tick초마다 타워 공격력 × ratio.
    /// 기본값: 1타일, 0.5초, 20% → 공격력 25 기준 초당 10. 고블린(60)이 붙어서 6초.
    /// </summary>
    [RequireComponent(typeof(DummyTower))]
    public class TowerContactDamage : MonoBehaviour
    {
        [Tooltip("타워 몸 가장자리에서의 거리(타일)")] public float contactRange = 1f;
        [Tooltip("피해 주기(초)")] public float tick = 0.5f;
        [Tooltip("타워 공격력 대비 1틱 피해 비율")] public float ratio = 0.2f;

        DummyTower tower;
        float timer;
        readonly List<EnemyController> buffer = new List<EnemyController>();

        void Awake() => tower = GetComponent<DummyTower>();

        void Update()
        {
            if (!tower.IsAlive) return;
            timer -= Time.deltaTime;
            if (timer > 0f) return;
            timer = tick;

            EnemyRegistry.GetInRadius(tower.Position, tower.Radius + contactRange, buffer);
            float dmg = tower.attack * ratio;
            for (int i = 0; i < buffer.Count; i++)
                buffer[i].Health.TakeDamage(DamageInfo.FromTower(gameObject, dmg));
        }

#if UNITY_EDITOR
        void OnDrawGizmosSelected()
        {
            var t = GetComponent<DummyTower>();
            Gizmos.color = new Color(1f, 0.3f, 0.3f, 0.6f);
            Gizmos.DrawWireSphere(transform.position, (t != null ? t.Radius : 1f) + contactRange);
        }
#endif
    }
}
