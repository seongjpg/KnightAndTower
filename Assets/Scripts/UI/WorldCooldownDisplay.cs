using System.Collections.Generic;
using KnightTower.UI.InGame;
using UnityEngine;
using UnityEngine.UI;

namespace KnightTower.UI
{
    /// <summary>
    /// HUD(좌상단)의 스킬 칸을 복제해 기사·타워 오른쪽 위 바깥에 세로로 작게 띄운다(월드 공간, 글자 없음). HUD 칸은 그대로 둔다.
    /// - 기사: 찍기·방패·랜스 칸(HUD와 같은 순서, 위→아래). 타워: 특수능력(Q) 칸
    /// - 아이콘은 흰색, 쿨타임 덮개는 HUD 그대로(검은 반투명이 원형으로 줄어듦). 칸 배경 사각형은 숨긴다
    /// - 매 프레임 HUD 칸의 그림·채움 정도를 따라간다 → 쿨타임, 타워 스킬 교체 시 아이콘 변경이 같이 반영된다
    /// - 자리는 처음에 잰 그림 크기로 대상 위치 기준 고정 → 걷기 모션(기울기·튐)에 흔들리지 않는다
    /// - 씬의 아무 오브젝트에나 하나 두면 된다. HUD 칸은 이름(SlamSlot 등)으로 찾는다
    /// </summary>
    public class WorldCooldownDisplay : MonoBehaviour
    {
        [Header("복제할 HUD 칸 이름")]
        [SerializeField] string[] knightSlots = { "SlamSlot", "ShieldSlot", "LanceSlot" };
        [SerializeField] string[] towerSlots = { "TowerSkillSlot" };

        [Header("크기·위치 (월드 단위)")]
        [SerializeField] float knightIconSize = 0.36f;
        [Tooltip("칸 사이 세로 간격(칸 크기 포함)")]
        [SerializeField] float knightSpacing = 0.4f;
        [Tooltip("그림 오른쪽 위 모서리에서 첫 칸까지(x: 오른쪽, y: 위)")]
        [SerializeField] Vector2 knightOffset = new Vector2(0.06f, -0.55f); // 기사 그림 위쪽 여백만큼 내려 머리~몸통 높이에 맞춤
        [SerializeField] float towerIconSize = 0.6f;
        [Tooltip("타워 칸은 체력 링 바깥, 이 각도(0=오른쪽, 90=위) 방향에 둔다")]
        [SerializeField] float towerAngle = 45f;
        [Tooltip("타워 체력 링 크기 배율(TowerHealthRing의 Auto Scale과 맞출 것)")]
        [SerializeField] float towerRingScale = 1.2f;
        [Tooltip("링 바깥에서 칸까지 띄울 거리")]
        [SerializeField] float towerRingGap = 0.12f;
        [SerializeField] Vector2 towerOffset = Vector2.zero;
        [SerializeField] Color iconColor = Color.white;
        [SerializeField] int sortingOrder = 60;

        // 복제한 그림의 역할: 덮개는 HUD 색 그대로, 배경은 숨김, 나머지(아이콘)는 흰색
        enum Role { Icon, Cover, Hidden }

        class Mirror
        {
            public Image[] Source;
            public Image[] Copy;
            public Role[] Roles;
            public Color IconColor;
        }

        class Group
        {
            public Transform Canvas;
            public Transform Target;
            public Vector2 Anchor; // 대상 위치 → 그림 오른쪽 위 모서리(처음 한 번 잼)
            public bool AnchorIsCenter; // true면 Anchor가 첫 칸의 가운데(타워: 링 바깥 지점)
            public float IconSize;
            public Vector2 Offset;
            public readonly List<Mirror> Mirrors = new List<Mirror>();
        }

        Group knight, tower;
        CooldownSlotUI[] hudSlots;

        void LateUpdate()
        {
            Refresh(ref knight, BattleTargets.Player, knightSlots, knightIconSize, knightSpacing, knightOffset);
            Refresh(ref tower, BattleTargets.Tower, towerSlots, towerIconSize, 0f, towerOffset, true);
        }

        void Refresh(ref Group g, ITargetable target, string[] slotNames, float size, float spacing, Vector2 offset, bool outsideRing = false)
        {
            if (!BattleTargets.IsValid(target))
            {
                if (g != null && g.Canvas != null) g.Canvas.gameObject.SetActive(false);
                return;
            }

            var targetTransform = ((Component)target).transform;
            if (g == null || g.Canvas == null || g.Target != targetTransform)
            {
                if (g != null && g.Canvas != null) Destroy(g.Canvas.gameObject);
                g = Build(targetTransform, slotNames, size, spacing, offset, outsideRing);
                if (g == null) return; // HUD가 아직 없음 → 다음 프레임에 다시
            }
            if (!g.Canvas.gameObject.activeSelf) g.Canvas.gameObject.SetActive(true);

            foreach (var m in g.Mirrors) Sync(m);
            Place(g);
        }

        // HUD 칸의 그림 상태를 복제본에 옮긴다. 아이콘은 흰색(투명도만 따름), 덮개는 색까지 그대로
        static void Sync(Mirror m)
        {
            for (int i = 0; i < m.Source.Length; i++)
            {
                Image s = m.Source[i], c = m.Copy[i];
                if (s == null || c == null) continue;
                if (m.Roles[i] == Role.Hidden)
                {
                    if (c.enabled) c.enabled = false;
                    continue;
                }
                if (c.sprite != s.sprite) c.sprite = s.sprite;
                Color color = m.Roles[i] == Role.Cover ? s.color : new Color(m.IconColor.r, m.IconColor.g, m.IconColor.b, m.IconColor.a * s.color.a);
                if (c.color != color) c.color = color;
                if (c.enabled != s.enabled) c.enabled = s.enabled;
                if (s.type == Image.Type.Filled && !Mathf.Approximately(c.fillAmount, s.fillAmount)) c.fillAmount = s.fillAmount;
            }
        }

        // 대상 위치 + 고정 모서리 → 첫 칸의 왼쪽 위가 모서리 바깥에 오도록. 칸은 아래로 쌓인다(Clone에서 배치)
        static void Place(Group g)
        {
            Vector2 p = (Vector2)g.Target.position + g.Anchor + g.Offset;
            if (!g.AnchorIsCenter) p += new Vector2(g.IconSize * 0.5f, -g.IconSize * 0.5f);
            g.Canvas.position = new Vector3(p.x, p.y, 0f);
        }

        // 대상 그림(Body)의 오른쪽 위 모서리를 대상 위치 기준으로 잰다. 회전·튐을 무시하려고 스프라이트 원래 크기와 크기 배율만 쓴다
        static Vector2 MeasureCorner(Transform target)
        {
            SpriteRenderer body = FindBody(target);
            if (body == null || body.sprite == null) return new Vector2(0.4f, 0.5f);
            Bounds local = body.sprite.bounds;
            Vector3 scale = body.transform.lossyScale;
            Vector2 center = (Vector2)(body.transform.position - target.position)
                + new Vector2(local.center.x * Mathf.Abs(scale.x), local.center.y * Mathf.Abs(scale.y));
            Vector2 half = new Vector2(local.extents.x * Mathf.Abs(scale.x), local.extents.y * Mathf.Abs(scale.y));
            return center + half;
        }

        // 타워 체력 링(그림의 큰 쪽 × 배율) 바깥, towerAngle 방향의 칸 가운데 위치. 대상 위치 기준
        Vector2 MeasureRingPoint(Transform target, float size)
        {
            SpriteRenderer body = FindBody(target);
            if (body == null || body.sprite == null) return new Vector2(1f, 1f);
            Bounds b = body.bounds;
            float radius = Mathf.Max(b.size.x, b.size.y) * towerRingScale * 0.5f;
            float rad = towerAngle * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
            // 칸(정사각형)이 링에 닿지 않도록 칸 대각선 절반만큼 더 띄운다
            float push = radius + towerRingGap + size * 0.71f;
            return (Vector2)(b.center - target.position) + dir * push;
        }

        Group Build(Transform target, string[] slotNames, float size, float spacing, Vector2 offset, bool outsideRing)
        {
            if (hudSlots == null || hudSlots.Length == 0)
            {
#if UNITY_2023_1_OR_NEWER
                hudSlots = FindObjectsByType<CooldownSlotUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
#else
                hudSlots = FindObjectsOfType<CooldownSlotUI>(true);
#endif
            }

            var go = new GameObject("Cooldowns_" + target.name, typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = sortingOrder;
            ((RectTransform)go.transform).sizeDelta = new Vector2(size, size);

            var g = new Group
            {
                Canvas = go.transform, Target = target, IconSize = size, Offset = offset,
                Anchor = outsideRing ? MeasureRingPoint(target, size) : MeasureCorner(target),
                AnchorIsCenter = outsideRing,
            };
            for (int i = 0; i < slotNames.Length; i++)
            {
                CooldownSlotUI slot = FindSlot(slotNames[i]);
                if (slot == null) continue;
                g.Mirrors.Add(Clone(slot, go.transform, -i * spacing, size, iconColor));
            }

            if (g.Mirrors.Count == 0)
            {
                Destroy(go);
                hudSlots = null;
                return null;
            }
            return g;
        }

        CooldownSlotUI FindSlot(string slotName)
        {
            foreach (var s in hudSlots)
                if (s != null && s.name == slotName) return s;
            return null;
        }

        // HUD 칸을 복제하고 그림(Image)만 남긴다. 글자·동작 스크립트는 지운다
        static Mirror Clone(CooldownSlotUI slot, Transform parent, float y, float size, Color iconColor)
        {
            var source = (RectTransform)slot.transform;
            var copy = Instantiate(source.gameObject, parent, false);
            copy.name = slot.name;
            copy.SetActive(true);

            foreach (var mb in copy.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (mb is Image || mb is Mask || mb is RectMask2D) continue;
                DestroyImmediate(mb); // 글자(Text)·외곽선·CooldownSlotUI·LocalizedText 등
            }

            var rt = (RectTransform)copy.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, y);
            float width = Mathf.Max(1f, source.rect.width);
            rt.localScale = Vector3.one * (size / width);

            foreach (var image in copy.GetComponentsInChildren<Image>(true)) image.raycastTarget = false;

            var sourceImages = source.GetComponentsInChildren<Image>(true);
            var roles = new Role[sourceImages.Length];
            for (int i = 0; i < roles.Length; i++)
            {
                string n = sourceImages[i].name;
                roles[i] = n == "CooldownCover" ? Role.Cover : n == "Background" ? Role.Hidden : Role.Icon;
            }
            return new Mirror
            {
                Source = sourceImages,
                Copy = copy.GetComponentsInChildren<Image>(true),
                Roles = roles,
                IconColor = iconColor,
            };
        }

        // 대상 그림 = 자식 중 이름이 Body인 SpriteRenderer(공격 범위 표시 등은 제외)
        static SpriteRenderer FindBody(Transform target)
        {
            foreach (var r in target.GetComponentsInChildren<SpriteRenderer>(true))
                if (r.name == "Body") return r;
            return target.GetComponentInChildren<SpriteRenderer>();
        }
    }
}
