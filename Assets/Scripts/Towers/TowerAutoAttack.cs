using System;
using System.Collections.Generic;
using KnightTower.Data;
using KnightTower.Enemies;
using UnityEngine;

namespace KnightTower.Towers
{
    // 타워 자동 공격. 석궁 수만큼 가까운 적을 하나씩 맡아 공격 속도마다 동시에 넉백 화살을 쏜다. 적이 석궁보다 적으면 남는 석궁은 가장 가까운 적을 쏜다. 화살은 자체 풀에서 재사용한다
    public class TowerAutoAttack
    {
        private readonly TowerModel _model;
        private readonly TowerData _data;
        private readonly TowerArrow _arrowPrefab;
        private readonly GameObject _owner;
        private readonly Stack<TowerArrow> _idleArrows = new Stack<TowerArrow>();
        private readonly EnemyController[] _targets;
        private readonly float[] _targetSqrDistances;
        private readonly Vector2[] _launchOrigins;
        private float _cooldown;

        public TowerAutoAttack(TowerModel model, TowerData data, TowerArrow arrowPrefab, GameObject owner)
        {
            _model = model;
            _data = data;
            _arrowPrefab = arrowPrefab;
            _owner = owner;
            LauncherCount = data.CrossbowCount;
            _targets = new EnemyController[LauncherCount];
            _targetSqrDistances = new float[LauncherCount];
            _launchOrigins = new Vector2[LauncherCount];

            for (int i = 0; i < LauncherCount; i++)
            {
                _launchOrigins[i] = model.Position;
            }
        }

        public int LauncherCount { get; }

        // 가장 가까운 적. 단일 고출력 특수능력이 쓴다
        public EnemyController CurrentTarget => _targets[0];

        public EnemyController GetTarget(int index) => _targets[index];

        // 화살이 나가는 위치. TowerController가 매 프레임 석궁 끝으로 바꾼다
        public void SetLaunchOrigin(int index, Vector2 position)
        {
            _launchOrigins[index] = position;
        }

        // 화살을 쏠 때마다(사운드 등 표현 계층용)
        public event Action Fired;

        public void Tick(float deltaTime)
        {
            FindTargets();

            if (_cooldown > 0f)
            {
                _cooldown -= deltaTime;
            }

            if (_cooldown > 0f || CurrentTarget == null)
            {
                return;
            }

            _cooldown = 1f / Mathf.Max(Mathf.Epsilon, _model.AttackSpeed);
            float damage = _model.AttackPower * _data.ArrowDamageRate;

            for (int i = 0; i < LauncherCount; i++)
            {
                TowerArrow arrow = GetArrow();
                arrow.transform.SetPositionAndRotation(_launchOrigins[i], Quaternion.identity);
                arrow.Launch(_targets[i], damage, _data.ArrowSpeed, _data.ArrowKnockback, _owner);
            }

            Fired?.Invoke();
        }

        // 타워에서 가까운 순으로 서로 다른 적을 석궁 수만큼 고른다. 모자라면 가장 가까운 적으로 채운다
        private void FindTargets()
        {
            int found = 0;
            Vector2 center = _model.Position;
            IReadOnlyList<EnemyController> alive = EnemyRegistry.Alive;

            for (int i = 0; i < alive.Count; i++)
            {
                EnemyController enemy = alive[i];
                float sqrDistance = (enemy.Position - center).sqrMagnitude;
                int slot = found;

                while (slot > 0 && _targetSqrDistances[slot - 1] > sqrDistance)
                {
                    slot--;
                }

                if (slot >= LauncherCount)
                {
                    continue;
                }

                int last = Mathf.Min(found, LauncherCount - 1);

                for (int j = last; j > slot; j--)
                {
                    _targets[j] = _targets[j - 1];
                    _targetSqrDistances[j] = _targetSqrDistances[j - 1];
                }

                _targets[slot] = enemy;
                _targetSqrDistances[slot] = sqrDistance;
                found = Mathf.Min(found + 1, LauncherCount);
            }

            for (int i = found; i < LauncherCount; i++)
            {
                _targets[i] = found > 0 ? _targets[0] : null;
            }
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