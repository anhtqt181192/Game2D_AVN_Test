using UnityEngine;

namespace CuuCung.Core
{
    /// <summary>
    /// Khoá khung hình ở tỉ lệ cố định (mặc định 16:9 = 1344x756). Màn hình rộng hơn hoặc cao hơn
    /// sẽ có viền đen (letterbox / pillarbox), UI không bị kéo giãn hay vỡ bố cục.
    /// Gắn lên Main Camera; Canvas cần ở chế độ Screen Space - Camera trỏ tới camera này.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class AspectLock : MonoBehaviour
    {
        public float targetWidth = UIKit.DesignWidth;
        public float targetHeight = UIKit.DesignHeight;
        public Color barColor = Color.black;

        Camera cam;
        Camera barCamera;
        int lastW, lastH;

        void OnEnable()
        {
            cam = GetComponent<Camera>();
            lastW = lastH = 0;
            Apply();
        }

        void OnDisable()
        {
            if (cam != null) cam.rect = new Rect(0, 0, 1, 1);
        }

        void Update()
        {
            if (Screen.width != lastW || Screen.height != lastH) Apply();
        }

        void Apply()
        {
            if (cam == null) return;
            lastW = Screen.width;
            lastH = Screen.height;
            if (lastW <= 0 || lastH <= 0) return;

            float target = targetWidth / targetHeight;
            float screen = (float)lastW / lastH;
            Rect r;
            if (screen > target)
            {
                float w = target / screen;           // màn hình rộng hơn: viền đen hai bên
                r = new Rect((1f - w) * 0.5f, 0f, w, 1f);
            }
            else
            {
                float h = screen / target;           // màn hình cao hơn: viền đen trên dưới
                r = new Rect(0f, (1f - h) * 0.5f, 1f, h);
            }
            cam.rect = r;

            if (Application.isPlaying) EnsureBarCamera();
        }

        /// <summary>Camera phụ xoá toàn màn hình màu đen, vẽ trước camera chính.</summary>
        void EnsureBarCamera()
        {
            if (barCamera != null) return;
            var go = new GameObject("LetterboxCamera");
            go.hideFlags = HideFlags.DontSave;
            barCamera = go.AddComponent<Camera>();
            barCamera.depth = cam.depth - 1;
            barCamera.clearFlags = CameraClearFlags.SolidColor;
            barCamera.backgroundColor = barColor;
            barCamera.cullingMask = 0;
            barCamera.rect = new Rect(0, 0, 1, 1);
        }
    }
}
