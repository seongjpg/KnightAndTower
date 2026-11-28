using UnityEngine;

namespace KnightTower
{
    // 그림을 지정 크기(타일)에 비율 유지로 맞춰 입힌다. 그림이 없으면 아무것도 하지 않아 임시 도형이 그대로 남는다
    public static class SpriteFit
    {
        public static bool ApplyHeight(SpriteRenderer renderer, Sprite sprite, float height)
        {
            return Apply(renderer, sprite, height, false);
        }

        public static bool ApplyWidth(SpriteRenderer renderer, Sprite sprite, float width)
        {
            return Apply(renderer, sprite, width, true);
        }

        // 임시 도형의 색을 지우고(흰색), 그림 원본 크기 대비 배율을 Transform 크기에 넣는다
        private static bool Apply(SpriteRenderer renderer, Sprite sprite, float size, bool byWidth)
        {
            if (renderer == null || sprite == null || size <= 0f)
            {
                return false;
            }

            Vector2 spriteSize = sprite.bounds.size;
            float source = byWidth ? spriteSize.x : spriteSize.y;

            if (source <= 0f)
            {
                return false;
            }

            float scale = size / source;
            renderer.sprite = sprite;
            renderer.color = Color.white;
            renderer.transform.localScale = new Vector3(scale, scale, 1f);
            return true;
        }
    }
}