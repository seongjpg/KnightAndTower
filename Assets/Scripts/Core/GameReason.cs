namespace KnightTower.Core
{
    // 게임이 끝난 이유. 보스 처치는 승리, 나머지는 패배
    public enum GameEndReason
    {
        None,
        BossDefeated,
        TowerDestroyed,
        PlayerDied
    }
}