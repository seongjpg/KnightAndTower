using KnightTower.Players;
using UnityEngine;

namespace KnightTower.Items
{
    // 맵에 떨어진 체력 회복 아이템. 받은 그림을 지정 높이로 입히고, 플레이어가 습득 반경에 들어오면 최대 체력 비율만큼 회복시키고 풀로 돌아간다
    public class HealthPickup : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _renderer;

        private PlayerController _player;
        private Sprite _appliedSprite;
        private float _healRatio;
        private float _pickupRadius;
        private bool _keepWhenFullHealth;

        private void Awake()
        {
            if (_renderer == null)
            {
                _renderer = GetComponentInChildren<SpriteRenderer>();
            }
        }

        public void Init(PlayerController player, float healRatio, float pickupRadius, bool keepWhenFullHealth, Sprite sprite, float spriteHeight)
        {
            ApplySprite(sprite, spriteHeight);
            _player = player;
            _healRatio = healRatio;
            _pickupRadius = pickupRadius;
            _keepWhenFullHealth = keepWhenFullHealth;
        }

        // 풀에서 재사용되므로 그림이 바뀔 때만 다시 맞춘다. 그림이 없으면 임시 도형 그대로
        private void ApplySprite(Sprite sprite, float spriteHeight)
        {
            if (_renderer == null || sprite == null || sprite == _appliedSprite)
            {
                return;
            }

            if (SpriteFit.ApplyHeight(_renderer, sprite, spriteHeight))
            {
                _appliedSprite = sprite;
            }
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