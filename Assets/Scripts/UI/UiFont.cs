using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace KnightTower.UI
{
    /// <summary>
    /// UI용 TextMeshPro 폰트. 우선순위:
    ///  1) Resources/Fonts/UIFont (TMP 폰트 에셋) — 직접 만든 폰트 에셋으로 바꾸고 싶을 때 이 이름으로 두면 된다
    ///  2) Resources/Fonts/NanumGothic.ttf — 실행 중 동적 TMP 폰트 에셋을 만든다(쓰는 글자만 그때그때 생성)
    ///  3) TMP 기본 폰트(한글 없음)
    /// 폰트를 바꾸려면 2)의 TTF를 교체하거나 1)을 넣으면 된다. 코드는 그대로.
    /// </summary>
    public static class UIFont
    {
        const string AssetPath = "Fonts/UIFont";
        const string TtfPath = "Fonts/NanumGothic";

        static TMP_FontAsset font;
        static Font legacyFont;
        static bool warned;

        /// <summary>UGUI Text(legacy)용 한글 TTF(Resources/Fonts/NanumGothic). 없으면 null</summary>
        public static Font LegacyFont
        {
            get
            {
                if (legacyFont == null) legacyFont = Resources.Load<Font>(TtfPath);
                return legacyFont;
            }
        }

        public static TMP_FontAsset Font
        {
            get
            {
                if (font != null) return font;

                font = Resources.Load<TMP_FontAsset>(AssetPath);
                if (font == null)
                {
                    var ttf = Resources.Load<Font>(TtfPath);
                    if (ttf != null)
                    {
                        // 샘플링 90pt, 여백 9, 1024 아틀라스. 큰 글씨도 선명하게 나오는 TMP 권장값
                        font = TMP_FontAsset.CreateFontAsset(ttf, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024,
                            AtlasPopulationMode.Dynamic, true);
                        if (font != null) font.name = ttf.name + " (Dynamic SDF)";
                    }
                }
                if (font == null)
                {
                    font = TMP_Settings.defaultFontAsset;
                    if (!warned)
                    {
                        warned = true;
                        Debug.LogWarning("[UI] 한글 폰트를 찾지 못해 TMP 기본 폰트를 씁니다(한글이 □로 보일 수 있음). " +
                                         "Tools > Knight and Tower > 8번 메뉴를 실행하세요.");
                    }
                }
                return font;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { font = null; legacyFont = null; warned = false; }
    }
}