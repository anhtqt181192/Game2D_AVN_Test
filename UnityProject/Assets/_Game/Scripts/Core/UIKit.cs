using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CuuCung.Core
{
    /// <summary>
    /// Hàm tiện ích dựng uGUI bằng code. Toạ độ theo khung thiết kế 1344x756,
    /// gốc ở góc trên bên trái (giống bản HTML5), trục y hướng xuống.
    /// </summary>
    public static class UIKit
    {
        public const float DesignWidth = 1344f;
        public const float DesignHeight = 756f;

        public static RectTransform Node(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5; // UI
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        /// <summary>Đặt vị trí theo toạ độ top-left của bản HTML.</summary>
        public static RectTransform Place(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        /// <summary>Kéo giãn phủ kín parent, có thể thêm lề (âm = tràn ra ngoài).</summary>
        public static RectTransform Stretch(RectTransform rt, float left = 0, float top = 0, float right = 0, float bottom = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        /// <summary>Ảnh đặt tại (x,y) với bề rộng w, chiều cao tự tính theo tỉ lệ ảnh.</summary>
        public static Image Picture(string name, Transform parent, string spritePath, float x, float y, float w, bool raycast = false)
        {
            var sprite = GameAssets.GetSprite(spritePath);
            float h = sprite != null ? w * sprite.rect.height / sprite.rect.width : w;
            var rt = Place(Node(name, parent), x, y, w, h);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.raycastTarget = raycast;
            return img;
        }

        public static Image Panel(string name, Transform parent, Color color, bool raycast = false)
        {
            var img = Node(name, parent).gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        /// <summary>Biến một Image thành nút bấm có hiệu ứng nhấn.</summary>
        public static Button MakeButton(Graphic target, bool pressEffect = true)
        {
            target.raycastTarget = true;
            var btn = target.gameObject.AddComponent<Button>();
            btn.targetGraphic = target;
            var colors = btn.colors;
            colors.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            btn.colors = colors;
            if (pressEffect) target.gameObject.AddComponent<PressScale>();
            return btn;
        }

        /// <summary>Vùng bấm trong suốt (dùng cho thanh menu dưới vẽ liền một ảnh).</summary>
        public static Button HitArea(string name, Transform parent, float x, float y, float w, float h, bool pressEffect = false)
        {
            var img = Place(Node(name, parent), x, y, w, h).gameObject.AddComponent<Image>();
            img.color = new Color(1, 1, 1, 0);
            var btn = MakeButton(img, pressEffect);
            btn.transition = Selectable.Transition.None;
            return btn;
        }

        public static Text Label(string name, Transform parent, string text, int size, Color color, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var t = Node(name, parent).gameObject.AddComponent<Text>();
            t.font = GameAssets.Font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.lineSpacing = 1.05f;
            return t;
        }

        public static void EnsureEventSystem()
        {
            if (Object.FindAnyObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            go.AddComponent<StandaloneInputModule>();
#endif
        }

        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            return c;
        }
    }
}
