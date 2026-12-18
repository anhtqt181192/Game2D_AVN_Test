using UnityEngine;
using UnityEngine.UI;

namespace CuuCung.Home
{
    /// <summary>Cánh hoa rơi chéo màn hình cho sinh động. Sinh lúc chạy, không lưu vào scene.</summary>
    public class PetalRain : MonoBehaviour
    {
        public int count = 10;
        public Color color = new Color(0.88f, 0.38f, 0.18f, 0.85f);

        struct Petal { public RectTransform rt; public float speed, offset, x0; }
        Petal[] petals;
        const float Travel = 860f;

        void Start()
        {
            petals = new Petal[count];
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("Petal", typeof(RectTransform), typeof(Image));
                go.layer = 5;
                var rt = (RectTransform)go.transform;
                rt.SetParent(transform, false);
                rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
                rt.sizeDelta = new Vector2(12, 8);
                var img = go.GetComponent<Image>();
                img.color = color;
                img.raycastTarget = false;
                petals[i] = new Petal
                {
                    rt = rt,
                    speed = 1f / Random.Range(9f, 17f),
                    offset = Random.value,
                    x0 = Random.Range(300f, 1400f)
                };
            }
        }

        void Update()
        {
            if (petals == null) return; // ví dụ khi Unity nạp lại script lúc đang Play
            foreach (var p in petals)
            {
                float k = Mathf.Repeat(p.offset + Time.time * p.speed, 1f);
                p.rt.anchoredPosition = new Vector2(p.x0 - 260f * k, 20f - Travel * k);
                p.rt.localRotation = Quaternion.Euler(0, 0, 720f * k);
            }
        }
    }
}
