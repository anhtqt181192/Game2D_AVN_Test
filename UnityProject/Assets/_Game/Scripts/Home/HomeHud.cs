using CuuCung.Core;
using CuuCung.Systems;
using UnityEngine;
using UnityEngine.UI;

namespace CuuCung.Home
{
    /// <summary>
    /// Hiển thị số liệu sống trên Trang chủ (tài nguyên, cấp, VIP, Lực Chiến, EXP, ải hiện tại, chấm đỏ)
    /// và cập nhật mỗi khi <see cref="GameState.Changed"/>. Ảnh thanh trên đã xoá số in sẵn (Resources/UI/Live).
    /// </summary>
    public class HomeHud : MonoBehaviour
    {
        public Text gold, ingot, food, level, vip, power, stage;
        public RectTransform expFill;
        public float expFullWidth;
        public GameObject welfareDot, questDot, freeGeneralDot, mailDot;

        float tickTimer;

        void OnEnable()
        {
            GameState.Changed += Refresh;
            Refresh();
        }

        void OnDisable() => GameState.Changed -= Refresh;

        void Update()
        {
            tickTimer += Time.unscaledDeltaTime;
            if (tickTimer < 1f) return;
            tickTimer = 0f;
            GameState.Tick(); // hồi Lương Thảo, sang ngày mới
        }

        public void Refresh()
        {
            Set(gold, $"VÀNG: {GameState.Format(Economy.Gold)}");
            Set(ingot, $"KIM NGUYÊN BẢO: {GameState.Format(Economy.Ingot)}");
            Set(food, $"LƯƠNG THẢO: {GameState.Format(Economy.Food)}/{GameState.Format(Economy.FoodCap)}");
            Set(level, $"Lv.{PlayerProgress.Level}");
            Set(vip, $"VIP {PlayerProgress.Vip}");
            Set(power, $"LỰC CHIẾN: {GameState.Format(PlayerProgress.Power)}");
            Set(stage, Campaign.CurrentTitle.ToUpperInvariant());

            if (expFill != null)
                expFill.sizeDelta = new Vector2(expFullWidth * PlayerProgress.ExpFraction, expFill.sizeDelta.y);

            Show(welfareDot, Daily.GiftAvailable);
            Show(questDot, Daily.Claimable > 0);
            Show(freeGeneralDot, Recruit.FreeGeneralAvailable);
            Show(mailDot, MailBox.Unclaimed > 0);
        }

        static void Set(Text t, string s)
        {
            if (t != null && t.text != s) t.text = s;
        }

        static void Show(GameObject go, bool on)
        {
            if (go != null && go.activeSelf != on) go.SetActive(on);
        }

        // ---------- Dựng UI (gọi từ HomeScreen.Build) ----------

        static readonly Color Cream = new Color32(0xf6, 0xea, 0xd0, 0xff);

        /// <summary>
        /// Chữ đặt lên một vùng của ảnh. (x0,y0)-(x1,y1) là toạ độ pixel trên ảnh gốc;
        /// tự nhân theo tỉ lệ ảnh đang hiển thị.
        /// </summary>
        public static Text LabelOn(Image img, string name, float x0, float y0, float x1, float y1, TextAnchor align, int maxSize = 20)
        {
            float k = ScaleOf(img);
            var t = UIKit.Label(name, img.transform, "", maxSize, Cream, align);
            UIKit.Place(t.rectTransform, x0 * k, y0 * k, (x1 - x0) * k, (y1 - y0) * k);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 9;
            t.resizeTextMaxSize = maxSize;
            var sh = t.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0.12f, 0.06f, 0.02f, 0.8f);
            sh.effectDistance = new Vector2(1f, -1.5f);
            return t;
        }

        /// <summary>Tỉ lệ giữa kích thước hiển thị và kích thước ảnh gốc.</summary>
        public static float ScaleOf(Image img)
        {
            var sp = img.sprite;
            return sp != null ? img.rectTransform.sizeDelta.x / sp.rect.width : 1f;
        }

        /// <summary>Thanh EXP vẽ đè lên thanh in sẵn trong khung Chủ Công.</summary>
        public static RectTransform ExpBar(Image lord, float x0, float y0, float x1, float y1, out float fullWidth)
        {
            float k = ScaleOf(lord);
            var track = UIKit.Panel("ExpTrack", lord.transform, new Color32(0x40, 0x2b, 0x1a, 0xff));
            UIKit.Place(track.rectTransform, x0 * k, y0 * k, (x1 - x0) * k, (y1 - y0) * k);
            var fill = UIKit.Panel("ExpFill", track.transform, Color.white);
            fill.sprite = GradientSprite();
            fullWidth = (x1 - x0) * k;
            var rt = fill.rectTransform;
            rt.anchorMin = new Vector2(0, 0);
            rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(fullWidth * 0.5f, 0);
            return rt;
        }

        /// <summary>Chấm đỏ báo có quà/việc cần làm, đặt ở góc trên bên phải của nút.</summary>
        public static GameObject Dot(Graphic target, float size = 18f, Vector2? center = null)
        {
            var img = UIKit.Panel("RedDot", target.transform, Color.white);
            img.sprite = DotSprite();
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(1, 1);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = center ?? new Vector2(-size * 0.35f, -size * 0.35f);
            rt.sizeDelta = new Vector2(size, size);
            return img.gameObject;
        }

        static Sprite gradientSprite, dotSprite;

        static Sprite GradientSprite()
        {
            if (gradientSprite != null) return gradientSprite;
            var tex = new Texture2D(1, 8, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            Color top = new Color32(0xfb, 0xdc, 0x7e, 0xff), bottom = new Color32(0xd9, 0x9c, 0x3e, 0xff);
            for (int y = 0; y < 8; y++) tex.SetPixel(0, y, Color.Lerp(bottom, top, y / 7f));
            tex.Apply();
            gradientSprite = Sprite.Create(tex, new Rect(0, 0, 1, 8), new Vector2(0.5f, 0.5f));
            gradientSprite.hideFlags = HideFlags.DontSave;
            return gradientSprite;
        }

        static Sprite DotSprite()
        {
            if (dotSprite != null) return dotSprite;
            const int n = 32;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            Color red = new Color32(0xe2, 0x2b, 0x1d, 0xff), rim = new Color32(0xff, 0xf0, 0xd0, 0xff);
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = x + 0.5f - n / 2f, dy = y + 0.5f - n / 2f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(n / 2f - d);              // viền mịn
                var c = d > n / 2f - 3f ? rim : Color.Lerp(red, new Color(1f, 0.45f, 0.35f), Mathf.Clamp01(-dy / n));
                c.a = a;
                tex.SetPixel(x, y, c);
            }
            tex.Apply();
            dotSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
            dotSprite.hideFlags = HideFlags.DontSave;
            return dotSprite;
        }
    }
}
