using System.Collections.Generic;
using UnityEngine;

namespace KnightTower.Data
{
    // 크레딧 목록 (ScriptableObject). CC BY 등 라이선스가 저작자 표시를 요구하는 외부 저작물만 적는다. CC0처럼 표시가 필요 없는 것은 넣지 않아도 된다
    [CreateAssetMenu(fileName = "CreditData", menuName = "KnightTower/Credit Data")]
    public class CreditData : ScriptableObject
    {
        [SerializeField, TextArea] private string _note = "아래 저작물은 각 라이선스의 저작자 표시 조건에 따라 표기합니다.";
        [SerializeField] private List<CreditEntry> _entries = new List<CreditEntry>();

        public string Note => _note;
        public IReadOnlyList<CreditEntry> Entries => _entries;
    }
}