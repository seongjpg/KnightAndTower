namespace KnightTower
{
    // 여러 시스템이 함께 쓰는 상수 모음. 거리 단위는 유니티 1유닛(= 1타일, 스프라이트 64px). 씬 이름은 빌드 설정의 씬 파일 이름과 같아야 한다
    public static class GameConstants
    {
        public const int StartLevel = 1;
        public const string TitleSceneName = "Title";
        public const string InGameSceneName = "InGame";
    }
}