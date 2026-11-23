using KnightTower.Players;
using UnityEngine;

namespace KnightTower.Items
{
    // 맵에 떨어진 체력 회복 아이템. 플레이어가 습득 반경에 들어오면 최대 체력 비율만큼 회복시키고 풀로 돌아간다
    public class HealthPickup : MonoBehaviour
    {
        private PlayerController _player;
        private float _healRatio;
        private float _pickupRadius;
        private bool _keepWhenFullHealth;

        public void Init(PlayerController player, float healRatio, float pickupRadius, bool keepWhenFullHealth)
        {
            _player = player;
            _healRatio = healRatio;
            _pickupRadius = pickupRadius;
            _keepWhenFullHealth = keepWhenFullHealth;
        }

        private void Update()
        {
            if (_player == null || !_player.IsAlive)
            {
                return;
            }

            float reach = _pickupRadius + _player.Radius;

            if ((_player.Position - (Vector2)transform.position).sqrMagnitude > reach * reach)
            {
                return;
            }

            Health health = _player.Model.Health;

            if (_keepWhenFullHealth && health.Current >= health.MaxHp)
            {
                return;
            }

            _player.RecoverByMaxHealthRatio(_healRatio);
            _player = null;
            PrefabPool.Release(gameObject);
        }
    }
}