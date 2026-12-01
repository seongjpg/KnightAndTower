using System;
using System.Collections.Generic;
using KnightTower.Data;
using KnightTower.Enemies;
using UnityEngine;

namespace KnightTower.Towers
{
    // 타워 자동 공격. 공격 속도마다 가장 가까운 적에게 넉백 화살을 쏘고, 화살은 자체 풀에서 재사용한다
    public class TowerAutoAttack
    {
        private readonly TowerModel _model;
        private readonly TowerData _data;
        private readonly TowerArrow _arrowPrefab;
        private readonly GameObject _owner;
        private readonly Stack<TowerArrow> _idleArrows = new Stack<TowerArrow>();
        private float _cooldown;

        public TowerAutoAttack(TowerModel model, TowerData data, TowerArrow arrowPrefab, GameObject owner)
        {
            _model = model;
            _data = data;
            _arrowPrefab = arrowPrefab;
            _owner = owner;
            LaunchOrigin = model.Position;
        }

        public EnemyController CurrentTarget { get; private set; }

        // 화살이 나가는 위치. 석궁이 있으면 TowerController가 매 프레임 석궁 끝으로 바꾼다
        public Vector2 LaunchOrigin { get; set; }

        // 화살을 쏠 때마다(사운드 등 표현 계층용)
        public event Action Fired;

        public void Tick(float deltaTime)
        {
            CurrentTarget = EnemyRegistry.GetClosest(_model.Position);

            if (_cooldown > 0f)
            {
                _cooldown -= deltaTime;
            }

            if (_cooldown > 0f || CurrentTarget == null)
            {
                return;
            }

            _cooldown = 1f / Mathf.Max(Mathf.Epsilon, _model.AttackSpeed);
            TowerArrow arrow = GetArrow();
            arrow.transform.SetPositionAndRotation(LaunchOrigin, Quaternion.identity);
            arrow.Launch(CurrentTarget, _model.AttackPower * _data.ArrowDamageRate, _data.ArrowSpeed, _data.ArrowKnockback, _owner);
            Fired?.Invoke();
        }

        private TowerArrow GetArrow()
        {
            if (_idleArrows.Count > 0)
            {
                return _idleArrows.Pop();
            }

            TowerArrow arrow = UnityEngine.Object.Instantiate(_arrowPrefab);
            arrow.Finished += ReturnArrow;
            return arrow;
        }

        private void ReturnArrow(TowerArrow arrow)
        {
            _idleArrows.Push(arrow);
        }
    }
}