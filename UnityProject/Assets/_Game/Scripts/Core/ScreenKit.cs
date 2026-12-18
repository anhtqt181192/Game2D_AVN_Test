using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace CuuCung.Core
{
    /// <summary>
    /// Phần dựng chung cho các màn (Vượt Ải, Chiến đấu): Canvas 16:9, nền, khung 9-slice, nút có chữ, lớp phủ tối.
    /// Toạ độ theo khung 1344x756, gốc trên-trái như <see cref="UIKit"/>.
    /// </summary>
    public static class ScreenKit
    {
        public static readonly Color Cream = new Color32(0xf6, 0xea, 0xd0, 0xff);
        public static readonly Color Gold = new Color32(0xf8, 0xd2, 0x7a, 0xff);
        public static readonly Color Ink = new Color32(0x2d, 0x1d, 0x10, 0xff);
        public static readonly Color Good = new Color32(0x9f, 0xe0, 0x7a, 0xff);
        public static readonly Color Bad = new Color32(0xff, 0x8a, 0x6a, 0xff);

        /// <summary>Tạo Canvas (theo camera, khoá 16:9), nền phủ kín và khung thiết kế 1344x756 ở giữa.</summary>
        public static RectTransform BuildRoot(Transform owner, string canvasName, string backgroundSprite)
        {
            UIKit.EnsureEventSystem();
            var canvasRt = UIKit.Node(canvasName, owner);
            var canvas = canvasRt.gameObject.AddComponent<Canvas>();
            var cam = Camera.main != null ? Camera.main : UnityEngine.Object.FindAnyObjectByType<Camera>();
            if (cam != null)
            {
                if (cam.GetComponent<AspectLock>() == null) cam.gameObject.AddComponent<AspectLock>();
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 10f;
            }
            else canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasRt.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(UIKit.DesignWidth, UIKit.DesignHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            canvasRt.gameObject.AddComponent<GraphicRaycaster>();

            var bg = UIKit.Panel("Background", canvasRt, Color.white);
            bg.sprite = GameAssets.GetSprite(backgroundSprite);
            var bgRt = bg.rectTransform;
            bgRt.anchorMin = bgRt.anchorMax = new Vector2(0.5f, 0.5f);
            bgRt.sizeDelta = new Vector2(UIKit.DesignWidth, UIKit.DesignHeight);
            var fitter = bg.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = UIKit.DesignWidth / UIKit.DesignHeight;

            var stage = UIKit.Node("Stage", canvasRt);
            stage.anchorMin = stage.anchorMax = new Vector2(0.5f, 0.5f);
            stage.pivot = new Vector2(0.5f, 0.5f);
            stage.sizeDelta = new Vector2(UIKit.DesignWidth, UIKit.DesignHeight);
            return stage;
        }

        static readonly Dictionary<string, Sprite> sliced = new Dictionary<string, Sprite>();

        /// <summary>Sprite 9-slice tạo từ ảnh trong Resources (viền tính theo pixel ảnh: trái, dưới, phải, trên).</summary>
        public static Sprite Sliced(string path, float left, float bottom, float right, float top)
        {
            string key = $"{path}|{left}|{bottom}|{right}|{top}";
            if (sliced.TryGetValue(key, out var s) && s != null) return s;
            var src = GameAssets.GetSprite(path);
            if (src == null) return null;
            s = Sprite.Create(src.texture, src.rect, new Vector2(0.5f, 0.5f), src.pixelsPerUnit, 0, SpriteMeshType.FullRect,
                new Vector4(left, bottom, right, top));
            s.name = src.name + "-sliced";
            sliced[key] = s;
            return s;
        }

        public static Image Box(string name, Transform parent, Sprite sprite, float x, float y, float w, float h, float borderScale = 1f)
        {
            var img = UIKit.Panel(name, parent, Color.white);
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1f / Mathf.Max(0.01f, borderScale);
            UIKit.Place(img.rectTransform, x, y, w, h);
            return img;
        }

        // ----- Khung dùng nhiều -----
        public static Sprite PlateRed => Sliced("Campaign/plate-red", 34, 12, 34, 12);
        public static Sprite DarkBox => Sliced("UI2/box-stat", 18, 18, 18, 18);
        public static Sprite LogBox => Sliced("UI2/box-combatlog", 16, 16, 16, 16);
        public static Sprite Parchment => Sliced("UI2/box-tooltip", 26, 26, 26, 26);
        public static Sprite Scroll => Sliced("Campaign/scroll", 34, 10, 34, 10);

        // Nút cắt từ bảng 04 (gỗ, đỏ, vàng, tab nhỏ)
        public static Sprite BtnWood => Sliced("Buttons/btn-wood", 46, 40, 46, 40);
        public static Sprite BtnWoodActive => Sliced("Buttons/btn-wood-active", 48, 42, 48, 42);
        public static Sprite BtnRed => Sliced("Buttons/btn-red", 48, 38, 48, 38);
        public static Sprite BtnGold => Sliced("Buttons/btn-gold", 52, 42, 52, 42);
        public static Sprite BtnBronze => Sliced("Buttons/btn-bronze-active", 50, 42, 50, 42);
        public static Sprite Tab => Sliced("Buttons/tab-small", 24, 22, 24, 22);
        public static Sprite TabActive => Sliced("Buttons/tab-small-active", 24, 22, 24, 22);

        public static Text Label(string name, Transform parent, string text, int size, Color color, TextAnchor align,
            float x, float y, float w, float h, bool shadow = true)
        {
            var t = UIKit.Label(name, parent, text, size, color, align);
            UIKit.Place(t.rectTransform, x, y, w, h);
            t.supportRichText = true;
            if (shadow)
            {
                var sh = t.gameObject.AddComponent<Shadow>();
                sh.effectColor = new Color(0.1f, 0.05f, 0.02f, 0.85f);
                sh.effectDistance = new Vector2(1.2f, -1.6f);
            }
            return t;
        }

        /// <summary>Nút có chữ trên nền khung đỏ (hoặc sprite khác).</summary>
        public static Button TextButton(string name, Transform parent, string text, float x, float y, float w, float h,
            UnityAction onClick, int fontSize = 20, Sprite sprite = null)
        {
            var sp = sprite ?? PlateRed;
            float srcH = sp != null ? sp.rect.height : 58f;
            var img = Box(name, parent, sp, x, y, w, h, Mathf.Clamp(h / srcH, 0.3f, 1.2f));
            var btn = UIKit.MakeButton(img);
            var label = Label("Text", img.transform, text, fontSize, Cream, TextAnchor.MiddleCenter, 0, 0, w, h);
            UIKit.Stretch(label.rectTransform, 14, 2, 14, 4);
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 10;
            label.resizeTextMaxSize = fontSize;
            if (onClick != null) btn.onClick.AddListener(onClick);
            return btn;
        }

        public static void SetButtonText(Button b, string text)
        {
            var t = b.GetComponentInChildren<Text>();
            if (t != null) t.text = text;
        }

        /// <summary>Lớp phủ tối chặn bấm xuyên xuống dưới (dùng cho bảng bật lên).</summary>
        public static Image Dim(string name, Transform parent, float alpha = 0.72f)
        {
            var img = UIKit.Panel(name, parent, new Color(0.05f, 0.03f, 0.02f, alpha), raycast: true);
            UIKit.Stretch(img.rectTransform, -1200, -800, -1200, -800);
            return img;
        }

        static Sprite circle, white;

        /// <summary>Hình tròn trắng viền mịn (tô màu bằng Image.color).</summary>
        public static Sprite Circle
        {
            get
            {
                if (circle != null) return circle;
                const int n = 64;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = x + 0.5f - n / 2f, dy = y + 0.5f - n / 2f;
                    float a = Mathf.Clamp01(n / 2f - Mathf.Sqrt(dx * dx + dy * dy));
                    tex.SetPixel(x, y, new Color(1, 1, 1, a));
                }
                tex.Apply();
                circle = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
                circle.hideFlags = HideFlags.DontSave;
                return circle;
            }
        }

        /// <summary>Đốm sáng mềm (tâm đặc, mờ dần ra ngoài).</summary>
        public static Sprite SoftDot
        {
            get
            {
                if (white != null) return white;
                const int n = 64;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    tex.SetPixel(x, y, new Color(1, 1, 1, a * a));
                }
                tex.Apply();
                white = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
                white.hideFlags = HideFlags.DontSave;
                return white;
            }
        }

        /// <summary>Ảnh đặt theo tâm (cx, cy) với chiều rộng w, cao theo tỉ lệ ảnh.</summary>
        public static Image PictureCentered(string name, Transform parent, string sprite, float cx, float cy, float w)
        {
            var img = UIKit.Picture(name, parent, sprite, 0, 0, w);
            var rt = img.rectTransform;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(cx, -cy);
            return img;
        }

        public static string Plural(int n, string unit) => $"{n} {unit}";

        public static void SafeInvoke(Action a)
        {
            try { a?.Invoke(); }
            catch (Exception e) { Debug.LogException(e); }
        }
    }
}
