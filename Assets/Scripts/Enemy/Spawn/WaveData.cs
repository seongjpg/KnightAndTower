using System;
using System.Collections.Generic;
using UnityEngine;

namespace KnightTower.Enemies
{
    /// <summary>웨이브 1개의 구성. 마릿수는 기획서 6.3 표를 그대로 입력.</summary>
    [CreateAssetMenu(menuName = "Knight and Tower/Wave Data", fileName = "Wave01")]
    public class WaveData : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            public EnemyData enemy;
            public int count = 10;
        }

        public List<Entry> entries = new List<Entry>();
        [Tooltip("스폰 주기(초)")] public float spawnInterval = 0.7f;
        [Tooltip("한 번에 나오는 마릿수")] public int spawnPerTick = 2;
        [Tooltip("종류를 무작위로 섞어서 스폰(보스는 항상 맨 먼저)")] public bool shuffle = true;

        public int TotalCount
        {
            get
            {
                int n = 0;
                foreach (var e in entries) if (e != null && e.enemy != null) n += Mathf.Max(0, e.count);
                return n;
            }
        }
    }
}
