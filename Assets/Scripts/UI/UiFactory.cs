using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace KnightTower.UI
{
    /// <summary>
    /// 코드로 uGUI를 만드는 도우미. 프리팹 없이 Canvas·버튼·슬라이더·토글을 만든다.
    /// 글자는 TextMeshPro(선명한 SDF 글꼴), 폰트는 UiFont가 정한다.
    /// 나중에 디자인된 UI 프리팹으로 바꿔도 화면 로직(SettingsMenu 등)은 그대로 쓸 수 있다.
    /// </summary>
    public static class UiFactory
    {
        public static readonly Color PanelColor = new Color(0.10f, 0.11f, 0.13f, 0.96f);
        public static readonly Color ButtonColor = new Color(0.22f, 0.24f, 0.28f, 1f);
        public static readonly Color SelectedColor = new Color(0.95f, 0.75f, 0.25f, 1f);
        public static readonly Color TextColor = new Color(0.95f, 0.95f, 0.95f, 1f);
        public static readonly Color DimTextColor = new Color(0.65f, 0.67f, 0.72f, 1f);
        public static readonly Color DarkTextColor = new Color(0.12f, 0.12f, 0.12f, 1f);

        /// <summary>마우스가 UI 위에 있는가(UI 클릭이 게임 입력으로 새지 않도록).</summary>
        public static bool PointerOverUI => EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

        /// <summary>버튼 클릭에 필요한 EventSystem이 없으면 만든다.</summary>
        public static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
#if UNITY_2023_1_OR_NEWER
            if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() != null) return;
#else
            if (UnityEngine.Object.FindObjectOfType<EventSystem>() != null) return;
#endif
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            go.AddComponent<InputSystemUIInputModule>();
#else
            go.AddComponent<StandaloneInputModule>();
#endif
        }

        public static RectTransform Canvas(Transform parent, string name, int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return (RectTransform)go.transform;
        }

        /// <summary>anchor 한 점에 붙는 사각형. pivot 기준으로 pos만큼 떨어진다.</summary>
        public static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        /// <summary>부모를 꽉 채우는 이미지(가장자리 여백 inset).</summary>
        public static Image Fill(Transform parent, string name, Color color, float inset = 0f, bool raycast = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
            var img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        public static TextMeshProUGUI Label(Transform parent, string name, string text, float size, TextAlignmentOptions align, Color color,
            Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 rectSize)
        {
            var rt = Rect(parent, name, anchor, pivot, pos, rectSize);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = UIFont.Font;
            t.fontSize = size;
            t.alignment = align;
            t.color = color;
            t.text = text;
            t.raycastTarget = false;
            t.enableWordWrapping = false;
            t.overflowMode = TextOverflowModes.Overflow;
            return t;
        }

        /// <summary>
        /// 하위 글자 전부에 한글 폰트(UiFont)를 입힌다. 프리팹으로 저장된 UI는 실행 중 만든 동적 폰트를 기억하지 못하므로 시작할 때 부른다.
        /// </summary>
        public static void ApplyFont(Transform root)
        {
            var font = UIFont.Font;
            if (font == null) return;
            foreach (var t in root.GetComponentsInChildren<TMP_Text>(true)) t.font = font;
        }

        /// <summary>글자 외곽선(밝은 배경 위 HUD 글씨용). 글자마다 머티리얼 사본이 생기니 많이 쓰지 말 것.</summary>
        public static void Outline(TMP_Text text, float width = 0.2f)
        {
            text.outlineWidth = width;
            text.outlineColor = new Color32(0, 0, 0, 220);
        }

        /// <summary>
        /// 배경 없이 글자만 있는 버튼. 마우스를 올리면 글자가 금색이 된다.
        /// 클릭 영역은 투명 이미지가 맡고, 색 변화는 글자(targetGraphic)에 준다.
        /// </summary>
        public static Button Button(Transform parent, string name, string label, Vector2 anchor, Vector2 pivot, Vector2 pos,
            Vector2 size, Action onClick, float fontSize = 22f)
        {
            var rt = Rect(parent, name, anchor, pivot, pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = Color.clear; // 보이지 않지만 클릭은 받는다
            var btn = rt.gameObject.AddComponent<Button>();
            if (onClick != null) btn.onClick.AddListener(() => onClick());
            var t = Label(rt, "Label", label, fontSize, TextAlignmentOptions.Center, TextColor,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
            t.name = "Label";
            btn.targetGraphic = t;
            SetTint(btn, SelectedColor);
            return btn;
        }

        /// <summary>주 버튼(게임 시작·계속하기 등). 평소에도 금색 글자, 올리면 더 밝아진다.</summary>
        public static void MarkPrimary(Button btn)
        {
            btn.GetComponentInChildren<TMP_Text>().color = SelectedColor;
            SetTint(btn, new Color(1.25f, 1.25f, 1.25f, 1f));
        }

        /// <summary>여러 개 중 하나를 고르는 버튼의 선택 표시. 선택은 금색 글자 + 밑줄, 나머지는 흐린 글자.</summary>
        public static void SetOptionSelected(Button btn, bool selected)
        {
            var t = btn.GetComponentInChildren<TMP_Text>();
            t.color = selected ? SelectedColor : DimTextColor;
            t.fontStyle = selected ? FontStyles.Underline : FontStyles.Normal;
        }

        // 글자 색에 곱해지는 상태별 색. 클릭 뒤 선택 상태로 남아 색이 고정되지 않게 selected는 평소와 같게 둔다
        static void SetTint(Button btn, Color highlighted)
        {
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.selectedColor = Color.white;
            colors.highlightedColor = highlighted;
            colors.pressedColor = highlighted * 0.8f;
            colors.disabledColor = new Color(1f, 1f, 1f, 0.4f);
            btn.colors = colors;
        }

        public static Slider Slider(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size,
            float value, Action<float> onChange)
        {
            var rt = Rect(parent, name, anchor, pivot, pos, size);
            var slider = rt.gameObject.AddComponent<Slider>();

            Fill(rt, "Background", new Color(0f, 0f, 0f, 0.55f), 0f, true);

            var fillArea = new GameObject("Fill Area").AddComponent<RectTransform>();
            fillArea.SetParent(rt, false);
            fillArea.anchorMin = Vector2.zero;
            fillArea.anchorMax = Vector2.one;
            fillArea.offsetMin = new Vector2(4f, 4f);
            fillArea.offsetMax = new Vector2(-4f, -4f);
            var fill = Fill(fillArea, "Fill", SelectedColor);

            var handleArea = new GameObject("Handle Slide Area").AddComponent<RectTransform>();
            handleArea.SetParent(rt, false);
            handleArea.anchorMin = Vector2.zero;
            handleArea.anchorMax = Vector2.one;
            handleArea.offsetMin = new Vector2(8f, 0f);
            handleArea.offsetMax = new Vector2(-8f, 0f);
            var handle = new GameObject("Handle").AddComponent<RectTransform>();
            handle.SetParent(handleArea, false);
            handle.sizeDelta = new Vector2(16f, 8f);
            var handleImg = handle.gameObject.AddComponent<Image>();
            handleImg.color = Color.white;

            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle;
            slider.targetGraphic = handleImg;
            slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.SetValueWithoutNotify(value);
            if (onChange != null) slider.onValueChanged.AddListener(v => onChange(v));
            return slider;
        }

        /// <summary>체크박스(사각 배경 + 안쪽 체크 표시).</summary>
        public static Toggle Toggle(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos,
            bool isOn, Action<bool> onChange)
        {
            var rt = Rect(parent, name, anchor, pivot, pos, new Vector2(34f, 34f));
            var bg = Fill(rt, "Background", ButtonColor, 0f, true);
            var check = Fill(rt, "Checkmark", SelectedColor, 7f);
            var toggle = rt.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = bg;
            toggle.graphic = check;
            toggle.SetIsOnWithoutNotify(isOn);
            if (onChange != null) toggle.onValueChanged.AddListener(v => onChange(v));
            return toggle;
        }

    }
}