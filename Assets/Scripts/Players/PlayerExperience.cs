using System;
using UnityEngine;

namespace KnightTower.Players
{
    // 경험치 누적과 레벨업 판정
    public class PlayerExperience
    {
        private readonly float _baseRequired;
        private readonly float _growth;
        private int _level;
        private float _current;
        private float _required;

        public event Action<float, float> Changed;
        public event Action<int> LeveledUp;

        public PlayerExperience(float baseRequired, float growth)
        {
            _baseRequired = baseRequired;
            _growth = growth;
            _level = GameConstants.StartLevel;
            _required = CalculateRequired(_level);
        }

        public int Level => _level;
        public float Current => _current;
        public float Required => _required;

        // 한 번에 여러 레벨이 오르면 레벨마다 LeveledUp을 알린다
        public void AddExperience(float amount)
        {
            if (amount <= 0f)
            {
                return;
            }

            _current += amount;

            while (_current >= _required)
            {
                _current -= _required;
                _level++;
                _required = CalculateRequired(_level);
                LeveledUp?.Invoke(_level);
            }

            Changed?.Invoke(_current, _required);
        }

        private float CalculateRequired(int level)
        {
            return Mathf.Round(_baseRequired * Mathf.Pow(_growth, level - GameConstants.StartLevel));
        }
    }
}