namespace KnightTower.Core
{
    // 결과 화면에 넘기는 정보. 도달 웨이브와 처치 수 (GDD 7장)
    public struct ResultInfo
    {
        public bool IsVictory;
        public GameEndReason Reason;
        public int ReachedWave;
        public int TotalWaves;
        public int KillCount;
    }
}