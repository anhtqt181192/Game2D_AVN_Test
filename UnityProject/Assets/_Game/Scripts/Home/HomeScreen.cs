using CuuCung.Core;
using CuuCung.Systems;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CuuCung.Home
{
    /// <summary>
    /// Màn hình Trang chủ. Khi chạy, nếu scene chưa có UI thì tự dựng từ asset trong Resources;
    /// nếu đã có (dựng sẵn bằng menu Cửu Cung > Dựng UI Trang chủ vào Scene) thì chỉ nối sự kiện.
    /// Toạ độ lấy đúng theo bản HTML5 (khung 1344x756).
    /// </summary>
    public class HomeScreen : MonoBehaviour
    {
        public const string CanvasName = "HomeCanvas";
        public const string BattleSceneName = "Battle";

        [SerializeField] ToastView toast;
        [SerializeField] SpeechBubble bubble;
        [SerializeField] HomeHud hud;

        void Awake()
        {
            UIKit.EnsureEventSystem();
            EnsureAspectLock();
            if (transform.Find(CanvasName) == null) Build();
            if (toast == null) toast = GetComponentInChildren<ToastView>(true);
            if (bubble == null) bubble = GetComponentInChildren<SpeechBubble>(true);
            if (hud == null) hud = GetComponentInChildren<HomeHud>(true);
            Wire();
        }

        /// <summary>Khoá khung hình 16:9 trên camera chính.</summary>
        public static Camera EnsureAspectLock()
        {
            var cam = Camera.main;
            if (cam == null) cam = Object.FindAnyObjectByType<Camera>();
            if (cam != null && cam.GetComponent<AspectLock>() == null) cam.gameObject.AddComponent<AspectLock>();
            return cam;
        }

        void Wire()
        {
            foreach (var action in GetComponentsInChildren<HomeAction>(true))
            {
                var button = action.GetComponent<Button>();
                if (button == null) continue;
                var a = action;
                button.onClick.AddListener(() => Handle(a));
            }
        }

        void Handle(HomeAction a)
        {
            switch (a.kind)
            {
                case HomeActionKind.Hero:
                    if (bubble != null) bubble.Show(a.index);
                    break;
                case HomeActionKind.Sortie:
                    // Đánh ngay ải đang tới; có scene Battle thì xem trận, không thì chỉ báo kết quả
                    if (Application.CanStreamedLevelBeLoaded(BattleSceneName))
                    {
                        var o = Campaign.Sortie();
                        if (!o.ok) { if (toast != null) toast.Show(o.message); break; }
                        BattleLaunch.Set(o.result, o.report, false, BattleLaunch.HomeScene);
                        SceneManager.LoadScene(BattleSceneName);
                    }
                    else if (toast != null) toast.Show(HomeCommands.Run(a));
                    break;
                case HomeActionKind.OpenCampaign:
                    if (Application.CanStreamedLevelBeLoaded(BattleLaunch.CampaignScene))
                    {
                        BattleLaunch.SelectedStageId = null;
                        SceneManager.LoadScene(BattleLaunch.CampaignScene);
                    }
                    else if (toast != null) toast.Show(HomeCommands.Run(a));
                    break;
                default:
                    if (toast != null) toast.Show(HomeCommands.Run(a));
                    break;
            }
        }

        static HomeAction Act(Component c, HomeActionKind kind, string message, int index = 0)
        {
            var a = c.gameObject.AddComponent<HomeAction>();
            a.kind = kind;
            a.message = message;
            a.index = index;
            return a;
        }

        static HomeAction Toast(Component c, string message) => Act(c, HomeActionKind.Toast, message);

        /// <summary>Ảnh đã xoá số in sẵn nếu có, không thì dùng ảnh gốc.</summary>
        static string LiveSprite(string name) =>
            GameAssets.GetSprite("UI/Live/" + name + "-blank", warn: false) != null ? "UI/Live/" + name + "-blank" : "UI/" + name;

        /// <summary>Dựng toàn bộ UI Trang chủ. Gọi được cả lúc chạy lẫn trong Editor.</summary>
        public void Build()
        {
            // ----- Canvas -----
            var canvasRt = UIKit.Node(CanvasName, transform);
            var canvas = canvasRt.gameObject.AddComponent<Canvas>();
            var cam = EnsureAspectLock();
            if (cam != null)
            {
                // Canvas vẽ theo camera nên chỉ nằm trong khung 16:9 của camera, không tràn ra viền
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 10f;
            }
            else
            {
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            }
            var scaler = canvasRt.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(UIKit.DesignWidth, UIKit.DesignHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand; // luôn thấy trọn khung 16:9
            canvasRt.gameObject.AddComponent<GraphicRaycaster>();
            hud = canvasRt.gameObject.AddComponent<HomeHud>();

            // Nền phủ kín mọi tỉ lệ màn hình
            var bg = UIKit.Panel("Background", canvasRt, Color.white);
            bg.sprite = GameAssets.GetSprite("BG/doanh-trai-main");
            var bgRt = bg.rectTransform;
            bgRt.anchorMin = bgRt.anchorMax = new Vector2(0.5f, 0.5f);
            bgRt.sizeDelta = new Vector2(UIKit.DesignWidth, UIKit.DesignHeight);
            var fitter = bg.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = UIKit.DesignWidth / UIKit.DesignHeight;

            // Khung thiết kế 1344x756 ở giữa màn hình
            var stage = UIKit.Node("Stage", canvasRt);
            stage.anchorMin = stage.anchorMax = new Vector2(0.5f, 0.5f);
            stage.pivot = new Vector2(0.5f, 0.5f);
            stage.sizeDelta = new Vector2(UIKit.DesignWidth, UIKit.DesignHeight);

            BuildTopBar(stage);
            BuildEvents(stage);
            BuildHeroes(stage);
            BuildCampaign(stage);
            BuildBottomBar(stage);

            var petals = UIKit.Node("Petals", stage);
            UIKit.Stretch(petals);
            petals.gameObject.AddComponent<PetalRain>();

            toast = BuildToast(stage);
            hud.Refresh();
        }

        void BuildTopBar(RectTransform stage)
        {
            var bar = UIKit.Panel("TopBar", stage, UIKit.Hex("#6a3e21"));
            UIKit.Place(bar.rectTransform, -1000, 0, UIKit.DesignWidth + 2000, 62); // tràn hai bên cho màn hình rộng
            var shine = UIKit.Panel("Shine", bar.transform, UIKit.Hex("#c08a43"));
            UIKit.Stretch(shine.rectTransform, 0, 0, 0, 59);
            var edge = UIKit.Panel("Edge", bar.transform, UIKit.Hex("#3a1f0f"));
            UIKit.Stretch(edge.rectTransform, 0, 58, 0, -4);

            // Ảnh trong UI/Live là bản đã xoá số in sẵn; số liệu thật do HomeHud vẽ đè lên (toạ độ theo pixel ảnh gốc)
            var lord = UIKit.Picture("Lord", stage, LiveSprite("lord"), 8, 2, 400);
            hud.level = HomeHud.LabelOn(lord, "Level", 40, 91, 83, 107, TextAnchor.MiddleCenter, 18);
            hud.vip = HomeHud.LabelOn(lord, "Vip", 301, 30, 343, 45, TextAnchor.MiddleCenter, 16);
            hud.power = HomeHud.LabelOn(lord, "Power", 134, 76, 296, 93, TextAnchor.MiddleLeft, 19);
            hud.expFill = HomeHud.ExpBar(lord, 114, 53, 325, 61, out hud.expFullWidth);

            var gold = UIKit.Picture("Gold", stage, LiveSprite("res-gold"), 500, 10, 170);
            hud.gold = HomeHud.LabelOn(gold, "Value", 37, 7, 133, 27, TextAnchor.MiddleLeft, 16);

            var ingot = UIKit.Picture("Ingot", stage, LiveSprite("res-ingot"), 680, 9, 252);
            hud.ingot = HomeHud.LabelOn(ingot, "Value", 43, 8, 196, 29, TextAnchor.MiddleLeft, 16);
            var ingotPlus = UIKit.HitArea("Plus", ingot.transform, 252 - 42, 0, 38, ingot.rectTransform.sizeDelta.y);
            Act(ingotPlus, HomeActionKind.BuyIngot, "Nạp Kim Nguyên Bảo sẽ mở ở bản sau");

            var food = UIKit.Picture("Food", stage, LiveSprite("res-food"), 944, 10, 262);
            hud.food = HomeHud.LabelOn(food, "Value", 40, 7, 208, 28, TextAnchor.MiddleLeft, 16);
            var foodPlus = UIKit.HitArea("Plus", food.transform, 262 - 42, 0, 38, food.rectTransform.sizeDelta.y);
            Act(foodPlus, HomeActionKind.BuyFood, "");

            Act(UIKit.MakeButton(UIKit.Picture("Settings", stage, "UI/gear", 1224, 10, 42)), HomeActionKind.Settings, "");
            var mail = UIKit.Picture("Mail", stage, "UI/mail", 1276, 13, 50);
            Act(UIKit.MakeButton(mail), HomeActionKind.Mail, "");
            hud.mailDot = HomeHud.Dot(mail, 16);
        }

        void BuildEvents(RectTransform stage)
        {
            var welfare = UIKit.Picture("Ev_PhucLoi", stage, LiveSprite("ev-phucloi"), 14, 146, 92);
            Act(UIKit.MakeButton(welfare), HomeActionKind.Welfare, "");
            hud.welfareDot = HomeHud.Dot(welfare, 22, new Vector2(-11, -10));

            var quests = UIKit.Picture("Ev_NhiemVu", stage, LiveSprite("ev-nhiemvu"), 112, 146, 96);
            Act(UIKit.MakeButton(quests), HomeActionKind.DailyQuests, "");
            hud.questDot = HomeHud.Dot(quests, 22, new Vector2(-11, -10));

            var unlock = UIKit.Picture("Ev_MoKhoa", stage, "UI/ev-mokhoa", 2, 250, 150);
            Act(UIKit.MakeButton(unlock), HomeActionKind.FreeGeneral, "");
            hud.freeGeneralDot = HomeHud.Dot(unlock);
        }

        void BuildHeroes(RectTransform stage)
        {
            var heroes = UIKit.Node("Heroes", stage);
            UIKit.Stretch(heroes);
            // Bóng đổ dưới chân (vẽ trước để nằm sau cả 3 tướng)
            var s1 = AddShadow(heroes, "Shadow_QuanVu", 135, 522, 170);
            var s2 = AddShadow(heroes, "Shadow_TrieuVan", 389, 492, 150);
            var s3 = AddShadow(heroes, "Shadow_KhongMinh", 553, 484, 150);
            AddHero(heroes, "QuanVu", "UI/hero-quanvu", 124, 301, 245, 1, 0f, s1);
            AddHero(heroes, "TrieuVan", "UI/hero-trieuvan", 364, 272, 203, 2, 0.8f, s2);
            AddHero(heroes, "KhongMinh", "UI/hero-khongminh", 559, 268, 151, 3, 1.6f, s3);

            // Bóng thoại
            var frame = UIKit.Panel("Bubble", stage, Color.white);
            frame.sprite = GameAssets.GetSprite("UI2/bubble-float");
            UIKit.Place(frame.rectTransform, 216, 176, 220, 84);
            var text = UIKit.Label("Text", frame.transform, "", 15, UIKit.Hex("#2d1d10"), TextAnchor.UpperLeft);
            UIKit.Stretch(text.rectTransform, 16, 12, 16, 26);
            bubble = frame.gameObject.AddComponent<SpeechBubble>();
            bubble.label = text;
            text.text = bubble.lines[0];
        }

        static RectTransform AddShadow(RectTransform parent, string name, float x, float y, float w)
        {
            var img = UIKit.Panel(name, parent, Color.white);
            img.sprite = GameAssets.GetSprite("UI/shadow");
            UIKit.Place(img.rectTransform, x, y, w, 34);
            img.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            img.rectTransform.anchoredPosition += new Vector2(w * 0.5f, -17f);
            return img.rectTransform;
        }

        static void AddHero(RectTransform parent, string name, string sprite, float x, float y, float w, int lineIndex, float phase, RectTransform shadow)
        {
            var img = UIKit.Picture(name, parent, sprite, x, y, w);
            var btn = UIKit.MakeButton(img, pressEffect: false);
            btn.transition = Selectable.Transition.None;
            Act(img, HomeActionKind.Hero, "", lineIndex);
            var bob = img.gameObject.AddComponent<Bobbing>();
            bob.phase = phase;
            bob.shadow = shadow;
        }

        void BuildCampaign(RectTransform stage)
        {
            var vuotai = UIKit.Picture("VuotAi", stage, LiveSprite("vuotai"), 810, 150, 456);
            var size = vuotai.rectTransform.sizeDelta;
            hud.stage = HomeHud.LabelOn(vuotai, "StageName", 78, 101, 336, 126, TextAnchor.MiddleCenter, 19);

            // Bấm vào khung (ngoài nút Xuất Chinh) để mở bản đồ Vượt Ải
            Act(UIKit.HitArea("OpenMap", vuotai.transform, 0, 0, size.x, size.y * 0.72f), HomeActionKind.OpenCampaign, "");

            var glow = UIKit.Panel("SortieGlow", vuotai.transform, Color.clear);
            UIKit.Place(glow.rectTransform, size.x * 0.2f, size.y * 0.66f, size.x * 0.6f, size.y * 0.37f);
            glow.gameObject.AddComponent<PulseGlow>();

            var go = UIKit.HitArea("Sortie", vuotai.transform, size.x * 0.265f, size.y * 0.73f, size.x * 0.47f, size.y * 0.23f);
            Act(go, HomeActionKind.Sortie, "");

            Act(UIKit.MakeButton(UIKit.Picture("DienVoTruong", stage, "UI/btn-dienvo", 796, 478, 226)), HomeActionKind.Arena, "");
            Act(UIKit.MakeButton(UIKit.Picture("PhuBanBinhPhap", stage, "UI/btn-phuban", 1036, 478, 236)), HomeActionKind.Dungeon, "");
        }

        void BuildBottomBar(RectTransform stage)
        {
            var bar = UIKit.Picture("BottomBar", stage, "UI/bottombar", 0, 615, 1344);
            float h = bar.rectTransform.sizeDelta.y;
            (string name, float x, float w, HomeActionKind kind)[] tabs =
            {
                ("Tab_Tuong", 140, 182, HomeActionKind.TabGenerals),
                ("Tab_BinhChung", 352, 186, HomeActionKind.TabTroops),
                ("Tab_NangCap", 578, 186, HomeActionKind.TabUpgrade),
                ("Tab_ChieuMo", 798, 187, HomeActionKind.TabRecruit),
                ("Tab_TuiDo", 1018, 186, HomeActionKind.TabBag),
            };
            foreach (var t in tabs)
                Act(UIKit.HitArea(t.name, bar.transform, t.x, h - 140, t.w, 140), t.kind, "");
        }

        public static ToastView BuildToast(RectTransform stage)
        {
            var panel = UIKit.Panel("Toast", stage, new Color(0.17f, 0.086f, 0.03f, 0.92f));
            var rt = panel.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0, -96);
            var outline = panel.gameObject.AddComponent<Outline>();
            outline.effectColor = UIKit.Hex("#d9a653");
            outline.effectDistance = new Vector2(2, -2);

            var layout = panel.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(26, 26, 12, 12);
            layout.childControlWidth = layout.childControlHeight = true;
            var fit = panel.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var label = UIKit.Label("Text", panel.transform, "", 17, UIKit.Hex("#fbecd0"));
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.fontStyle = FontStyle.Bold;

            panel.gameObject.AddComponent<CanvasGroup>();
            var view = panel.gameObject.AddComponent<ToastView>();
            view.label = label;
            return view;
        }
    }
}
