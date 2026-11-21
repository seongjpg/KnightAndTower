using System.Collections.Generic;
using KnightTower.Data;
using KnightTower.Enemies;
using UnityEngine;

namespace KnightTower.Towers
{
    // 타워 접촉 피해. 일정 간격마다 타워 가장자리 근처의 모든 적에게 공격력 비례 피해를 준다
    public class TowerContactAttack
    {
        private readonly TowerModel _model;
        private readonly TowerData _data;
        private readonly GameObject _owner;
        private readonly List<EnemyController> _buffer = new List<EnemyController>();
        private float _timer;

        public TowerContactAttack(TowerModel model, TowerData data, GameObject owner)
        {
            _model = model;
            _data = data;
            _owner = owner;
        }

        public void Tick(float deltaTime)
        {
            _timer -= deltaTime;

            if (_timer > 0f)
            {
                return;
            }

            _timer = _data.ContactInterval;
            EnemyRegistry.GetInRadius(_model.Position, _model.BodyRadius + _data.ContactRange, _buffer);
            float damage = _model.AttackPower * _data.ContactDamageRate;

            for (int i = 0; i < _buffer.Count; i++)
            {
                _buffer[i].Health.TakeDamage(DamageInfo.FromTower(_owner, damage));
            }

            _buffer.Clear();
        }
    }
}