using System;
using UnityEngine;

namespace KnightTower.Data
{
    // 크레딧 한 줄. 저작자 표시가 필요한 외부 저작물(CC BY 등)의 이름·저작자·라이선스·출처
    [Serializable]
    public class CreditEntry
    {
        [SerializeField] private string _workName;
        [SerializeField] private string _author;
        [SerializeField] private string _license;
        [SerializeField] private string _sourceUrl;
        [SerializeField] private string _usage;

        public string WorkName => _workName;
        public string Author => _author;
        public string License => _license;
        public string SourceUrl => _sourceUrl;
        public string Usage => _usage;
    }
}