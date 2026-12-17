using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace CuuCung.Home
{
    /// <summary>Thông báo nhỏ hiện ở trên màn hình rồi tự ẩn.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class ToastView : MonoBehaviour
    {
        public Text label;
        public float showSeconds = 1.8f;
        public float fadeSeconds = 0.25f;

        CanvasGroup group;
        RectTransform rt;
        Vector2 basePos;
        Coroutine routine;

        void Awake()
        {
            group = GetComponent<CanvasGroup>();
            rt = (RectTransform)transform;
            basePos = rt.anchoredPosition;
            group.alpha = 0;
            group.blocksRaycasts = false;
        }

        public void Show(string message)
        {
            if (label != null) label.text = message;
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            yield return Fade(0, 1);
            yield return new WaitForSecondsRealtime(showSeconds);
            yield return Fade(1, 0);
            routine = null;
        }

        IEnumerator Fade(float from, float to)
        {
            for (float t = 0; t < fadeSeconds; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.SmoothStep(from, to, t / fadeSeconds);
                group.alpha = k;
                rt.anchoredPosition = basePos + new Vector2(0, (1 - k) * 20f);
                yield return null;
            }
            group.alpha = to;
            rt.anchoredPosition = basePos + new Vector2(0, (1 - to) * 20f);
        }
    }
}
