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
        [Tooltip("Câu dài hơn bề rộng này sẽ tự xuống dòng")]
        public float maxWidth = 1000f;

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
            if (label != null)
            {
                label.text = message;
                FitWidth();
            }
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(Run());
        }

        /// <summary>Câu ngắn hiện một dòng; câu dài thì giới hạn bề rộng và xuống dòng.</summary>
        void FitWidth()
        {
            var le = label.GetComponent<LayoutElement>();
            if (le == null) le = label.gameObject.AddComponent<LayoutElement>();
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            le.preferredWidth = -1;
            if (label.preferredWidth > maxWidth)
            {
                label.horizontalOverflow = HorizontalWrapMode.Wrap;
                le.preferredWidth = maxWidth;
            }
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
