using UnityEngine;
using UnityEngine.UI;

namespace CuuCung.Home
{
    /// <summary>Bóng thoại của tướng trên Trang chủ, tự đổi câu sau mỗi vài giây.</summary>
    public class SpeechBubble : MonoBehaviour
    {
        public Text label;
        public float interval = 4.5f;
        [TextArea]
        public string[] lines =
        {
            "Chủ công, quân mã đã sẵn sàng xuất chinh!",
            "Thanh Long đao đã mài sắc, chỉ chờ lệnh!",
            "Tử Long nguyện làm tiên phong!",
            "Lượng đã tính kỹ, Hổ Lao Quan tất phá."
        };

        int current;
        float timer;

        void Start() => Show(0);

        void Update()
        {
            timer += Time.deltaTime;
            if (timer >= interval) Show((current + 1) % lines.Length);
        }

        public void Show(int index)
        {
            if (lines == null || lines.Length == 0) return;
            current = Mathf.Clamp(index, 0, lines.Length - 1);
            timer = 0;
            if (label != null) label.text = lines[current];
        }
    }
}
