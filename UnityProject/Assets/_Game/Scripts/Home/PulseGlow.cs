using UnityEngine;
using UnityEngine.UI;

namespace CuuCung.Home
{
    /// <summary>Quầng sáng nhấp nháy quanh nút Xuất Chinh. Texture quầng sáng được tạo bằng code.</summary>
    [RequireComponent(typeof(Image))]
    public class PulseGlow : MonoBehaviour
    {
        public Color color = new Color(1f, 0.84f, 0.43f, 0.8f);
        public float period = 1.8f;

        Image image;
        static Sprite glowSprite;

        void Awake()
        {
            image = GetComponent<Image>();
            image.sprite = GetGlowSprite();
            image.raycastTarget = false;
        }

        void Update()
        {
            float k = (1 - Mathf.Cos(Time.time / period * Mathf.PI * 2f)) * 0.5f;
            var c = color;
            c.a *= k;
            image.color = c;
            transform.localScale = Vector3.one * (1f + 0.06f * k);
        }

        static Sprite GetGlowSprite()
        {
            if (glowSprite != null) return glowSprite;
            const int w = 128, h = 64;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float dx = (x + 0.5f) / w * 2f - 1f;
                float dy = (y + 0.5f) / h * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx * 0.9f + dy * dy);
                float a = Mathf.Clamp01(1f - d);
                tex.SetPixel(x, y, new Color(1, 1, 1, a * a));
            }
            tex.Apply();
            glowSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
            return glowSprite;
        }
    }
}
