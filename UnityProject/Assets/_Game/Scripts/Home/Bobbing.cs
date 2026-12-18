using UnityEngine;

namespace CuuCung.Home
{
    /// <summary>Nhún nhẹ lên xuống (tướng đứng thở).</summary>
    public class Bobbing : MonoBehaviour
    {
        public float amplitude = 5f;
        public float period = 2.8f;
        public float phase;
        [Tooltip("Bóng đổ dưới chân: thu nhỏ và nhạt đi khi tướng nhún lên")]
        public RectTransform shadow;
        public float shadowShrink = 0.12f;

        UnityEngine.UI.Graphic shadowGraphic;

        RectTransform rt;
        Vector2 basePos;

        void Start()
        {
            rt = (RectTransform)transform;
            basePos = rt.anchoredPosition;
            if (shadow != null) shadowGraphic = shadow.GetComponent<UnityEngine.UI.Graphic>();
        }

        void Update()
        {
            float t = (Time.time + phase) / period * Mathf.PI * 2f;
            float k = (1 - Mathf.Cos(t)) * 0.5f;
            rt.anchoredPosition = basePos + new Vector2(0, k * amplitude);
            if (shadow != null)
            {
                shadow.localScale = Vector3.one * (1f - shadowShrink * k);
                if (shadowGraphic != null) shadowGraphic.canvasRenderer.SetAlpha(1f - 0.2f * k);
            }
        }
    }
}
