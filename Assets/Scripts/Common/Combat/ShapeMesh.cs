using System.Collections.Generic;
using UnityEngine;

namespace KnightTower
{
    /// <summary>
    /// 범위 표시용 메쉬를 코드로 만든다(캐시). 모든 메쉬는 +X 방향을 바라본다.
    /// - 원/부채꼴: 기준점(중심·꼭짓점) = 로컬 원점 → 스케일하면 바깥으로 자람
    /// - 직선: x 0~length → X 스케일하면 앞으로 뻗음
    /// </summary>
    public static class ShapeMesh
    {
        static readonly Dictionary<(int, int, int), Mesh> cache = new Dictionary<(int, int, int), Mesh>();

        public static Mesh Get(AttackShape s)
        {
            switch (s.type)
            {
                case ShapeType.Line: return Rect(s.length, s.width);
                case ShapeType.Sector: return Sector(s.radius, s.angle);
                case ShapeType.Single: return Sector(s.radius, 360f);
                default: return Sector(s.radius, 360f);
            }
        }

        /// <summary>반경 radius, 전체 각도 angle(도)의 부채꼴. 360이면 원.</summary>
        public static Mesh Sector(float radius, float angle)
        {
            var key = (0, Mathf.RoundToInt(radius * 100f), Mathf.RoundToInt(angle * 10f));
            if (cache.TryGetValue(key, out var mesh) && mesh != null) return mesh;

            angle = Mathf.Clamp(angle, 1f, 360f);
            int segments = Mathf.Max(6, Mathf.CeilToInt(angle / 6f));
            var verts = new Vector3[segments + 2];
            var colors = new Color[verts.Length];
            var tris = new int[segments * 3];
            verts[0] = Vector3.zero;
            float start = -angle * 0.5f * Mathf.Deg2Rad;
            float step = angle * Mathf.Deg2Rad / segments;
            for (int i = 0; i <= segments; i++)
            {
                float a = start + step * i;
                verts[i + 1] = new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, 0f);
            }
            for (int i = 0; i < segments; i++)
            {
                tris[i * 3] = 0;
                tris[i * 3 + 1] = i + 2;
                tris[i * 3 + 2] = i + 1;
            }
            for (int i = 0; i < colors.Length; i++) colors[i] = Color.white;

            mesh = Build("Sector", verts, tris, colors);
            cache[key] = mesh;
            return mesh;
        }

        /// <summary>x 0~length, y ±width/2 사각형.</summary>
        public static Mesh Rect(float length, float width)
        {
            var key = (1, Mathf.RoundToInt(length * 100f), Mathf.RoundToInt(width * 100f));
            if (cache.TryGetValue(key, out var mesh) && mesh != null) return mesh;

            float h = width * 0.5f;
            var verts = new[]
            {
                new Vector3(0f, -h, 0f), new Vector3(0f, h, 0f),
                new Vector3(length, h, 0f), new Vector3(length, -h, 0f),
            };
            var tris = new[] { 0, 1, 2, 0, 2, 3 };
            var colors = new[] { Color.white, Color.white, Color.white, Color.white };

            mesh = Build("Rect", verts, tris, colors);
            cache[key] = mesh;
            return mesh;
        }

        static Mesh Build(string name, Vector3[] verts, int[] tris, Color[] colors)
        {
            var mesh = new Mesh { name = name };
            mesh.vertices = verts;
            mesh.triangles = tris;
            mesh.colors = colors;
            mesh.RecalculateBounds();
            return mesh;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => cache.Clear();
    }
}
