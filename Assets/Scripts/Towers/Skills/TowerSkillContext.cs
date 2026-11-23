using System.Collections.Generic;
using KnightTower.Enemies;
using UnityEngine;

namespace KnightTower.Towers.Skills
{
    // 타워 특수능력들이 함께 쓰는 참조 묶음. 피해 적용과 지속형 레이저 상태를 맡는다
    public class TowerSkillContext
    {
        private readonly TowerAutoAttack _autoAttack;
        private Vector2 _beamOrigin;
        private Vector2 _beamDirection;
        private float _beamLength;
        private float _beamWidth;
        private float _beamDamagePerSecond;
        private float _beamTimeLeft;

        public TowerSkillContext(TowerModel model, TowerView view, TowerAutoAttack autoAttack, GameObject owner)
        {
            Model = model;
            View = view;
            _autoAttack = autoAttack;
            Owner = owner;
            EnemyBuffer = new List<EnemyController>();
        }

        public TowerModel Model { get; }
        public TowerView View { get; }
        public GameObject Owner { get; }
        public List<EnemyController> EnemyBuffer { get; }
        public EnemyController CurrentTarget => _autoAttack.CurrentTarget;
        public bool IsBeamActive => _beamTimeLeft > 0f;

        public void Hit(EnemyController enemy, float damage, Vector2 knockback = default)
        {
            DamageInfo info = DamageInfo.FromTower(Owner, damage);
            info.Knockback = knockback;
            enemy.Health.TakeDamage(info);
        }

        // 방향이 고정된 직선 레이저를 지정 시간 동안 유지한다
        public void StartBeam(Vector2 origin, Vector2 direction, float length, float width, float damagePerSecond, float duration)
        {
            _beamOrigin = origin;
            _beamDirection = direction;
            _beamLength = length;
            _beamWidth = width;
            _beamDamagePerSecond = damagePerSecond;
            _beamTimeLeft = duration;
            View.ShowBeam(origin, direction, length, width);
        }

        public void StopBeam()
        {
            _beamTimeLeft = 0f;
            View.HideBeam();
        }

        public void Tick(float deltaTime)
        {
            if (_beamTimeLeft <= 0f)
            {
                return;
            }

            float damage = _beamDamagePerSecond * deltaTime;
            IReadOnlyList<EnemyController> alive = EnemyRegistry.Alive;

            for (int i = alive.Count - 1; i >= 0; i--)
            {
                EnemyController enemy = alive[i];

                if (IsInBeam(enemy))
                {
                    Hit(enemy, damage);
                }
            }

            _beamTimeLeft -= deltaTime;

            if (_beamTimeLeft <= 0f)
            {
                StopBeam();
            }
        }

        private bool IsInBeam(EnemyController enemy)
        {
            Vector2 toEnemy = enemy.Position - _beamOrigin;
            float along = Vector2.Dot(toEnemy, _beamDirection);
            float side = Mathf.Abs(toEnemy.x * _beamDirection.y - toEnemy.y * _beamDirection.x);
            return along >= 0f && along <= _beamLength + enemy.Radius && side <= _beamWidth * 0.5f + enemy.Radius;
        }
    }
}