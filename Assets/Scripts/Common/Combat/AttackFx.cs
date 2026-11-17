using UnityEngine;

namespace KnightTower
{
    /// <summary>
    /// 공격 예고·타격 이펙트 진입점. 누가 쓰든(적, 보스, 기사, 타워) 여기만 부르면 된다.
    /// 설정 에셋이 없으면 조용히 아무것도 안 한다(로직에는 영향 없음).
    /// </summary>
    public static class AttackFx
    {
        /// <summary>예고 표시를 띄운다. 끝나면 Release로 돌려줘야 한다(AttackRunner가 알아서 함).</summary>
        public static AttackVisual ShowTelegraph(AttackShape shape, Vector2 origin, Vector2 dir, Team team, TelegraphStyle style)
        {
            if (style == TelegraphStyle.None) return null;
            var cfg = AttackVisualSettings.Instance;
            if (cfg == null || cfg.visualPrefab == null) return null;

            var v = Spawn(cfg);
            bool strong = style == TelegraphStyle.Strong;
            v.ShowTelegraph(shape, origin, dir, cfg.ColorOf(team),
                strong ? cfg.strongBaseAlpha : cfg.faintBaseAlpha,
                strong ? cfg.strongFillAlpha : cfg.faintFillAlpha);
            return v;
        }

        /// <summary>타격 모션 재생(재생 후 자동 반환).</summary>
        public static void PlayStrike(AttackShape shape, Vector2 origin, Vector2 dir, Team team, TelegraphStyle style)
        {
            if (style == TelegraphStyle.None) return;
            var cfg = AttackVisualSettings.Instance;
            if (cfg == null || cfg.visualPrefab == null) return;

            var v = Spawn(cfg);
            v.PlayStrike(shape, origin, dir, cfg.ColorOf(team),
                style == TelegraphStyle.Strong ? cfg.strongStrikeAlpha : cfg.faintStrikeAlpha, cfg);
        }

        public static void Release(AttackVisual v)
        {
            if (v != null) PrefabPool.Release(v.gameObject);
        }

        static AttackVisual Spawn(AttackVisualSettings cfg) =>
            PrefabPool.Get(cfg.visualPrefab.gameObject, Vector3.zero, Quaternion.identity).GetComponent<AttackVisual>();
    }
}
