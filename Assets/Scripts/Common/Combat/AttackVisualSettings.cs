using UnityEngine;

namespace KnightTower
{
    /// <summary>
    /// 공격 예고·이펙트 공용 설정. Resources/AttackVisualSettings.asset에서 자동으로 읽는다
    /// (에디터 메뉴가 만들어 준다). 씬에 따로 배치할 필요 없음.
    /// </summary>
    [CreateAssetMenu(menuName = "Knight and Tower/Attack Visual Settings", fileName = "AttackVisualSettings")]
    public class AttackVisualSettings : ScriptableObject
    {
        public AttackVisual visualPrefab;
        [Tooltip("타워가 공격 중인 적 머리 위 표식")] public Sprite targetMarkerSprite;

        [Header("색")]
        public Color enemyColor = new Color(1f, 0.22f, 0.15f);
        public Color allyColor = new Color(0.3f, 0.65f, 1f);

        [Header("예고 투명도 (테두리 / 차오르는 안쪽)")]
        public float strongBaseAlpha = 0.18f;
        public float strongFillAlpha = 0.45f;
        public float faintBaseAlpha = 0.07f;
        public float faintFillAlpha = 0.2f;

        [Header("타격 이펙트 투명도")]
        public float strongStrikeAlpha = 0.75f;
        public float faintStrikeAlpha = 0.35f;

        [Header("타격 이펙트 시간(초)")]
        public float swingTime = 0.12f;
        public float thrustTime = 0.1f;
        public float shockwaveTime = 0.18f;
        public float fadeTime = 0.1f;

        static AttackVisualSettings instance;
        static bool warned;

        public static AttackVisualSettings Instance
        {
            get
            {
                if (instance == null) instance = Resources.Load<AttackVisualSettings>("AttackVisualSettings");
                if (instance == null && !warned)
                {
                    warned = true;
                    Debug.LogWarning("Resources/AttackVisualSettings 에셋이 없어 공격 범위 표시가 꺼집니다. " +
                                     "Tools > Knight and Tower > 4번 메뉴를 실행하세요.");
                }
                return instance;
            }
        }

        public Color ColorOf(Team team) => team == Team.Enemy ? enemyColor : allyColor;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { instance = null; warned = false; }
    }
}
