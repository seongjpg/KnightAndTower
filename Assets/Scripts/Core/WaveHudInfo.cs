namespace KnightTower.Core
{
    // UI에 넘기는 웨이브 표시 정보. 준비 중이면 ReadyRemaining이 0보다 크고 NextWave가 곧 시작할 웨이브다
    public struct WaveHudInfo
    {
        public int CurrentWave;
        public int NextWave;
        public int TotalWaves;
        public int RemainingEnemies;
        public float ReadyRemaining;
    }
}