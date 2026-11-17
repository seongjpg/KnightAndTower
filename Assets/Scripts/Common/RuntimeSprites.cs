using UnityEngine;

namespace KnightTower
{
    /// <summary>코드로 만드는 흰색 스프라이트(체력바 등). 1x1 유닛 크기.</summary>
    public static class RuntimeSprites
    {
        static Sprite white;

        public static Sprite White
        {
            get
            {
                if (white != null) return white;
                var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                var pixels = new Color[16];
                for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
                tex.SetPixels(pixels);
                tex.Apply();
                white = Sprite.Create(tex, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f), 4f);
                white.name = "RuntimeWhite";
                return white;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => white = null;
    }
}
