using System;
using KnightTower.Enemies;
using UnityEngine;

namespace KnightTower.Towers
{
    // 타워 화살. 대상의 현재 위치를 따라가 명중 시 날아온 방향으로 넉백을 주고, 대상이 죽으면 마지막 위치까지 날아가 사라진다
    public class TowerArrow : MonoBehaviour
    {
        private EnemyController _target;
        private Vector2 _destination;
        private float _damage;
        private float _speed;
        private float _knockback;
        private Vector2 _direction;
        private GameObject _source;
        private bool _isTargetLost;

        public event Action<TowerArrow> Finished;

        public void Launch(EnemyController target, float damage, float speed, float knockback, GameObject source)
        {
            _target = target;
            _destination = target.Position;
            _damage = damage;
            _speed = speed;
            _knockback = knockback;
            _direction = GetDirection(transform.position, _destination, Vector2.right);
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(_direction.y, _direction.x) * Mathf.Rad2Deg);
            _source = source;
            _isTargetLost = false;
            gameObject.SetActive(true);
        }

        private void Update()
        {
            if (!_isTargetLost)
            {
                if (_target != null && _target.IsAlive)
                {
                    _destination = _target.Position;
                }
                else
                {
                    _isTargetLost = true;
                }
            }

            Vector2 position = transform.position;
            Vector2 toDestination = _destination - position;
            float step = _speed * Time.deltaTime;
            float hitDistance = _isTargetLost ? 0f : _target.Radius;

            if (toDestination.magnitude <= step + hitDistance)
            {
                Arrive();
                return;
            }

            _direction = toDestination.normalized;
            float angle = Mathf.Atan2(_direction.y, _direction.x) * Mathf.Rad2Deg;
            transform.SetPositionAndRotation(position + _direction * step, Quaternion.Euler(0f, 0f, angle));
        }

        // 대상이 살아 있으면 피해와 넉백을 주고, 놓친 화살은 피해 없이 사라진다
        private void Arrive()
        {
            if (!_isTargetLost)
            {
                DamageInfo info = DamageInfo.FromTower(_source, _damage);
                info.Knockback = GetDirection(transform.position, _target.Position, _direction) * _knockback;
                _target.Health.TakeDamage(info);
            }

            _target = null;
            gameObject.SetActive(false);
            Finished?.Invoke(this);
        }

        private static Vector2 GetDirection(Vector2 from, Vector2 to, Vector2 fallback)
        {
            Vector2 offset = to - from;
            return offset.sqrMagnitude > Mathf.Epsilon ? offset.normalized : fallback;
        }
    }
}