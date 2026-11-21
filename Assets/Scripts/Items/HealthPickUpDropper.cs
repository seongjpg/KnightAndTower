using KnightTower.Enemies;
using KnightTower.Players;
using UnityEngine;

namespace KnightTower.Items
{
    // 적이 죽으면 확률적으로 그 자리에 체력 회복 아이템을 떨어뜨린다. 아이템은 PrefabPool로 재사용한다
    public class HealthPickupDropper : MonoBehaviour
    {
        [SerializeField] private PlayerController _player;
        [SerializeField] private HealthPickup _pickupPrefab;
        [SerializeField, Range(0f, 1f)] private float _dropChance = 0.1f;
        [SerializeField] private float _healRatioOfMaxHealth = 0.1f;
        [SerializeField] private float _pickupRadius = 0.8f;
        [SerializeField] private bool _keepWhenFullHealth;

        private void OnEnable()
        {
            EnemyEvents.Died += HandleEnemyDied;
        }

        private void OnDisable()
        {
            EnemyEvents.Died -= HandleEnemyDied;
        }

        private void HandleEnemyDied(EnemyController enemy)
        {
            if (_pickupPrefab == null || _player == null || Random.value >= _dropChance)
            {
                return;
            }

            GameObject pickupObject = PrefabPool.Get(_pickupPrefab.gameObject, enemy.Position, Quaternion.identity);
            HealthPickup pickup = pickupObject.GetComponent<HealthPickup>();
            pickup.Init(_player, _healRatioOfMaxHealth, _pickupRadius, _keepWhenFullHealth);
        }
    }
}