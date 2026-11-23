namespace KnightTower.Core
{
    // 게임 진행 상태. 인게임은 Ready(웨이브 준비) → Playing → Paused(강화 카드 선택) → Result 순으로 오간다
    public enum GameState
    {
        Title,
        Loadout,
        Ready,
        Playing,
        Paused,
        Result
    }
}