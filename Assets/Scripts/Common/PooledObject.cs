using UnityEngine;

namespace KnightTower
{
    /// <summary>풀 소속 표시용. PrefabPool이 자동으로 붙인다.</summary>
    public class PooledObject : MonoBehaviour
    {
        [HideInInspector] public GameObject Prefab;
    }
}
