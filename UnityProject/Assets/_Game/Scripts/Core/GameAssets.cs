using System.Collections.Generic;
using UnityEngine;

namespace CuuCung.Core
{
    /// <summary>
    /// Tải sprite và font từ thư mục Assets/_Game/Resources.
    /// Nếu ảnh chưa được import dạng Sprite thì tự tạo Sprite từ Texture2D để game vẫn chạy.
    /// </summary>
    public static class GameAssets
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        static Font font;

        public static Sprite GetSprite(string path, bool warn = true)
        {
            if (cache.TryGetValue(path, out var s) && s != null) return s;

            s = Resources.Load<Sprite>(path);
            if (s == null)
            {
                var tex = Resources.Load<Texture2D>(path);
                if (tex == null)
                {
                    if (warn) Debug.LogWarning($"[GameAssets] Không tìm thấy ảnh Resources/{path}");
                    return null;
                }
                s = UnityEngine.Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                s.name = tex.name;
            }
            cache[path] = s;
            return s;
        }

        /// <summary>Font Be Vietnam Pro (hỗ trợ đầy đủ dấu tiếng Việt).</summary>
        public static Font Font
        {
            get
            {
                if (font != null) return font;
                font = Resources.Load<Font>("Fonts/BeVietnamPro-Bold");
                if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return font;
            }
        }
    }
}
