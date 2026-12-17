using UnityEngine;
using UnityEngine.EventSystems;

namespace CuuCung.Core
{
    /// <summary>Nút lún xuống nhẹ khi nhấn (như hiệu ứng .press trong bản HTML).</summary>
    public class PressScale : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [SerializeField] float pressedScale = 0.97f;
        [SerializeField] float pressedOffset = 3f;

        RectTransform rt;
        Vector2 basePos;
        bool down;

        void Awake() { rt = (RectTransform)transform; }

        public void OnPointerDown(PointerEventData e)
        {
            if (down) return;
            down = true;
            basePos = rt.anchoredPosition;
            rt.localScale = Vector3.one * pressedScale;
            rt.anchoredPosition = basePos + new Vector2(0, -pressedOffset);
        }

        public void OnPointerUp(PointerEventData e) => Release();
        public void OnPointerExit(PointerEventData e) => Release();

        void Release()
        {
            if (!down) return;
            down = false;
            rt.localScale = Vector3.one;
            rt.anchoredPosition = basePos;
        }
    }
}
