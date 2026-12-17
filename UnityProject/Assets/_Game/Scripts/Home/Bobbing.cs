using UnityEngine;

namespace CuuCung.Home
{
    /// <summary>Nhún nhẹ lên xuống (tướng đứng thở).</summary>
    public class Bobbing : MonoBehaviour
    {
        public float amplitude = 5f;
        public float period = 2.8f;
        public float phase;

        RectTransform rt;
        Vector2 basePos;

        void Start()
        {
            rt = (RectTransform)transform;
            basePos = rt.anchoredPosition;
        }

        void Update()
        {
            float t = (Time.time + phase) / period * Mathf.PI * 2f;
            rt.anchoredPosition = basePos + new Vector2(0, (1 - Mathf.Cos(t)) * 0.5f * amplitude);
        }
    }
}
