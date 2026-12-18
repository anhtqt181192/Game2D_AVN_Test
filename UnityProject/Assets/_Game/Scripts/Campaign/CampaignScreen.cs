using System.Collections.Generic;
using System.Linq;
using CuuCung.Battle;
using CuuCung.BattleView;
using CuuCung.Core;
using CuuCung.Data;
using CuuCung.Home;
using CuuCung.Systems;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CuuCung.CampaignView
{
    /// <summary>
    /// Màn Vượt Ải: bản đồ chương (nền bảng 08), mỗi ải là một doanh trại vẽ sẵn trên bản đồ (vị trí lấy từ mục
    /// "chapters" của game-config.json). Doanh trại khoá bị phủ tối, ải đang đánh sáng nhấp nháy, ải đã qua có sao.
    /// Bấm doanh trại để mở màn Thiết lập đội hình rồi Chinh Chiến.
    /// </summary>
    public class CampaignScreen : MonoBehaviour
    {
        public const string CanvasName = "CampaignCanvas";

        RectTransform stage, mapLayer, overlay;
        Image mapImage;
        Text chapterLabel, chapterSub, foodLabel, goldLabel, progressLabel;
        Image prevBtn, nextBtn;
        RectTransform progressFill;
        float progressWidth;
        ToastView toast;
        int chapter = 1;
        StageDef focus;   // ải vừa đánh (hoặc ải đang tới) để biết mở chương nào
        float tick;

        void Awake()
        {
            stage = ScreenKit.BuildRoot(transform, CanvasName, "Campaign/map");
            mapImage = stage.parent.Find("Background")?.GetComponent<Image>();
            focus = Campaign.Stage(BattleLaunch.SelectedStageId) ?? Campaign.Current;
            if (focus != null) chapter = focus.chapter;
            Build();
            ShowChapter(chapter);
        }

        void OnEnable() => GameState.Changed += RefreshTexts;
        void OnDisable() => GameState.Changed -= RefreshTexts;

        void Update()
        {
            tick += Time.unscaledDeltaTime;
            if (tick < 1f) return;
            tick = 0;
            GameState.Tick();
        }

        // ---------- Dựng khung cố định ----------

        void Build()
        {
            mapLayer = UIKit.Node("Map", stage);
            UIKit.Stretch(mapLayer);

            ScreenKit.TextButton("Back", stage, "« Trang chủ", 14, 14, 170, 48, GoHome, 18);

            var banner = UIKit.Picture("ChapterBanner", stage, "Campaign/title-banner", 458, 4, 428);
            chapterLabel = HomeHud.LabelOn(banner, "Chapter", 80, 18, 348, 42, TextAnchor.MiddleCenter, 17);
            chapterLabel.color = ScreenKit.Gold;
            chapterSub = HomeHud.LabelOn(banner, "Name", 80, 40, 348, 74, TextAnchor.MiddleCenter, 26);
            prevBtn = ScreenKit.TextButton("Prev", stage, "«", 398, 26, 58, 46, () => ShowChapter(chapter - 1), 24).targetGraphic as Image;
            nextBtn = ScreenKit.TextButton("Next", stage, "»", 888, 26, 58, 46, () => ShowChapter(chapter + 1), 24).targetGraphic as Image;

            var food = UIKit.Picture("Food", stage, Live("res-food"), 1068, 14, 262);
            foodLabel = HomeHud.LabelOn(food, "Value", 40, 7, 208, 28, TextAnchor.MiddleLeft, 16);
            var gold = UIKit.Picture("Gold", stage, Live("res-gold"), 1068, 56, 170);
            goldLabel = HomeHud.LabelOn(gold, "Value", 37, 7, 133, 27, TextAnchor.MiddleLeft, 16);

            ScreenKit.TextButton("Reports", stage, "Chiến Báo", 14, 694, 176, 50, ShowReports, 19);
            var bar = UIKit.Picture("Progress", stage, "Campaign/progress", 200, 682, 410);
            progressFill = HomeHud.ExpBar(bar, 42, 41, 384, 58, out progressWidth);
            HomeHud.LabelOn(bar, "Tab", 140, 12, 284, 30, TextAnchor.MiddleCenter, 13).text = "TIẾN ĐỘ CHƯƠNG";
            progressLabel = ScreenKit.Label("ProgressText", stage, "", 16, ScreenKit.Cream, TextAnchor.MiddleLeft, 618, 702, 240, 30);

            var hint = ScreenKit.Box("Hint", stage, ScreenKit.DarkBox, 878, 700, 452, 44, 0.7f);
            hint.raycastTarget = false;
            ScreenKit.Label("Text", hint.transform, "Chọn doanh trại để thiết lập đội hình và Chinh Chiến", 15, ScreenKit.Cream,
                TextAnchor.MiddleCenter, 0, 0, 452, 44);

            overlay = UIKit.Node("Overlay", stage);
            UIKit.Stretch(overlay);
            toast = HomeScreen.BuildToast(stage);
        }

        static string Live(string name) =>
            GameAssets.GetSprite("UI/Live/" + name + "-blank", warn: false) != null ? "UI/Live/" + name + "-blank" : "UI/" + name;

        // ---------- Chương và doanh trại ----------

        void ShowChapter(int ch)
        {
            int max = Mathf.Max(1, Campaign.ChapterCount);
            if (ch < 1 || ch > max) return;
            if (!Campaign.ChapterUnlocked(ch))
            {
                toast.Show($"Chương {ch} chưa mở. Hãy vượt hết các ải của chương {ch - 1}.");
                return;
            }
            chapter = ch;
            if (mapImage != null)
            {
                var sp = GameAssets.GetSprite(Campaign.MapOf(ch), warn: false);
                if (sp != null) mapImage.sprite = sp;
            }
            BuildNodes();
            RefreshTexts();
        }

        void BuildNodes()
        {
            foreach (Transform c in mapLayer) Destroy(c.gameObject);
            var stages = Campaign.StagesOf(chapter);
            // Doanh trại phía trên vẽ trước để biển tên doanh trại phía dưới đè lên
            foreach (var st in stages.OrderBy(s => Campaign.NodeOf(s).y)) BuildNode(st);
        }

        void BuildNode(StageDef st)
        {
            var c = Campaign.NodeOf(st);
            bool boss = Campaign.IsBoss(st);
            bool cleared = Campaign.IsCleared(st);
            bool unlocked = Campaign.IsUnlocked(st);
            bool isCurrent = unlocked && !cleared;
            float w = boss ? 186 : 112, h = boss ? 140 : 88;

            var root = UIKit.Node("Stage " + st.id, mapLayer);
            root.anchorMin = root.anchorMax = new Vector2(0, 1);
            root.pivot = new Vector2(0.5f, 0.5f);
            root.anchoredPosition = new Vector2(c.x, -c.y);
            root.sizeDelta = new Vector2(w, h);

            // Vùng bấm phủ lên doanh trại vẽ sẵn trên bản đồ
            var hit = UIKit.Panel("Hit", root, Color.clear, raycast: true);
            UIKit.Stretch(hit.rectTransform, -6, -6, -6, -6);
            var btn = UIKit.MakeButton(hit);
            var stageRef = st;
            btn.onClick.AddListener(() => OpenStage(stageRef));

            if (!unlocked)
            {
                // Phủ tối doanh trại chưa mở + ổ khoá
                var shade = UIKit.Panel("Shade", root, new Color(0.04f, 0.03f, 0.05f, 0.78f));
                shade.sprite = ScreenKit.SoftDot;
                Center(shade.rectTransform, Vector2.zero, w * 1.35f, h * 1.25f);
                var lockIcon = ScreenKit.PictureCentered("Lock", root, "Campaign/lock", 0, 0, boss ? 48 : 36);
                Center(lockIcon.rectTransform, new Vector2(0, boss ? 6 : 4), boss ? 48 : 36, boss ? 55 : 42);
                lockIcon.preserveAspect = true;
            }
            if (isCurrent)
            {
                var glow = UIKit.Panel("Glow", root, Color.clear);
                Center(glow.rectTransform, new Vector2(0, -h * 0.18f), w * 1.5f, h * 0.95f);
                glow.transform.SetAsFirstSibling();
                glow.gameObject.AddComponent<PulseGlow>();
                var marker = UIKit.Picture("Lord", root, "Campaign/mini-quanvu", 0, 0, 52);
                var mr = marker.rectTransform;
                mr.anchorMin = mr.anchorMax = new Vector2(0.5f, 0.5f);
                mr.pivot = new Vector2(0.5f, 0f);
                mr.anchoredPosition = new Vector2(-w * 0.5f - 8, -h * 0.35f);
                var bob = marker.gameObject.AddComponent<Bobbing>();
                bob.amplitude = 6f; bob.period = 1.4f;
            }
            if (cleared)
            {
                var check = ScreenKit.PictureCentered("Check", root, "Campaign/check", 0, 0, 34);
                Center(check.rectTransform, new Vector2(w * 0.42f, h * 0.18f), 34, 35);
                check.preserveAspect = true;
            }

            // Biển tên: "4-3 · Ôn Tửu Trảm Hoa Hùng"
            var plate = ScreenKit.Box("Plate", root, boss ? ScreenKit.PlateRed : ScreenKit.DarkBox, 0, 0, 10, 10, 0.55f);
            plate.raycastTarget = false;
            var pr = plate.rectTransform;
            pr.anchorMin = pr.anchorMax = new Vector2(0.5f, 0f);
            pr.pivot = new Vector2(0.5f, 1f);
            string plateText = $"{st.id} · {st.displayName}{(boss ? " · BOSS" : "")}";
            float plateW = Mathf.Clamp(plateText.Length * (boss ? 7.6f : 6.9f) + (boss ? 56 : 22), 110, 300);
            pr.sizeDelta = new Vector2(plateW, boss ? 34 : 28);
            pr.anchoredPosition = new Vector2(0, boss ? 14 : 6);
            var label = ScreenKit.Label("Name", plate.transform,
                $"<color=#f8d27a>{st.id}</color> · {st.displayName}{(boss ? " · BOSS" : "")}", boss ? 15 : 13,
                unlocked ? ScreenKit.Cream : new Color(0.72f, 0.68f, 0.64f), TextAnchor.MiddleCenter, 0, 0, plateW, 28);
            UIKit.Stretch(label.rectTransform, boss ? 26 : 8, 1, boss ? 26 : 8, 2);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;

            if (cleared)
            {
                int stars = Campaign.StarsOf(st.id);
                for (int s = 0; s < 3; s++)
                {
                    var star = UIKit.Panel("Star" + s, root, s < stars ? Color.white : new Color(0.2f, 0.15f, 0.1f, 0.6f));
                    star.sprite = GameAssets.GetSprite("Campaign/star");
                    var sr = star.rectTransform;
                    sr.anchorMin = sr.anchorMax = new Vector2(0.5f, 0f);
                    sr.pivot = new Vector2(0.5f, 1f);
                    sr.sizeDelta = new Vector2(20, 20);
                    sr.anchoredPosition = new Vector2((s - 1) * 21, (boss ? 14 : 6) - (boss ? 34 : 28) - 1);
                }
            }
        }

        static void Center(RectTransform rt, Vector2 pos, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = pos;
        }

        void OpenStage(StageDef st)
        {
            if (!Campaign.IsUnlocked(st))
            {
                toast.Show($"Ải {st.id} chưa mở. Hãy vượt ải trước đó.");
                return;
            }
            focus = st;
            BattleLaunch.SelectedStageId = st.id;
            FormationScreen.Open(overlay, st, toast, () => { BuildNodes(); RefreshTexts(); });
        }

        // ---------- Chữ, số liệu ----------

        void RefreshTexts()
        {
            if (chapterLabel == null) return;
            int max = Mathf.Max(1, Campaign.ChapterCount);
            chapterLabel.text = $"CHƯƠNG {chapter}";
            chapterSub.text = Campaign.ChapterName(chapter).ToUpperInvariant();
            SetEnabled(prevBtn, chapter > 1);
            SetEnabled(nextBtn, chapter < max && Campaign.ChapterUnlocked(chapter + 1));
            foodLabel.text = $"LƯƠNG THẢO: {GameState.Format(Economy.Food)}/{GameState.Format(Economy.FoodCap)}";
            goldLabel.text = $"VÀNG: {GameState.Format(Economy.Gold)}";

            var stages = Campaign.StagesOf(chapter);
            int cleared = Campaign.ChapterCleared(chapter);
            progressFill.sizeDelta = new Vector2(progressWidth * (stages.Count == 0 ? 0 : cleared / (float)stages.Count), progressFill.sizeDelta.y);
            progressLabel.text = $"{cleared}/{stages.Count} ải  ·  {Campaign.ChapterStars(chapter)}/{stages.Count * 3} sao";
        }

        static void SetEnabled(Image img, bool on)
        {
            if (img == null) return;
            img.color = on ? Color.white : new Color(1, 1, 1, 0.35f);
            var b = img.GetComponent<Button>();
            if (b != null) b.interactable = on;
        }

        // ---------- Hành động ----------

        void GoHome()
        {
            if (Application.CanStreamedLevelBeLoaded(BattleLaunch.HomeScene)) SceneManager.LoadScene(BattleLaunch.HomeScene);
        }

        void ShowReports()
        {
            var dim = ScreenKit.Dim("Reports", overlay);
            var box = ScreenKit.Box("Box", dim.transform, ScreenKit.DarkBox, 0, 0, 860, 600);
            var rt = box.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            ScreenKit.Label("Title", box.transform, "CHIẾN BÁO", 26, ScreenKit.Gold, TextAnchor.MiddleCenter, 0, 14, 860, 36);
            ScreenKit.Label("Hint", box.transform, $"{BattleReports.All.Count} trận gần nhất (lưu tối đa {GameState.Config.battle.maxReports}). Bấm Xem lại để phát lại đúng trận đã đánh.",
                14, ScreenKit.Cream, TextAnchor.MiddleCenter, 0, 48, 860, 22);
            var list = BattleScreen.ScrollList(box.transform, 24, 78, 812, 446);
            if (BattleReports.All.Count == 0)
                UIKit.Label("Empty", list, "Chưa có chiến báo nào. Hãy Xuất Chinh!", 18, ScreenKit.Cream).gameObject.AddComponent<LayoutElement>().minHeight = 60;
            foreach (var r in BattleReports.All)
            {
                var row = UIKit.Panel("Row", list, r.won ? new Color(0.2f, 0.32f, 0.14f, 0.55f) : new Color(0.38f, 0.14f, 0.1f, 0.55f));
                var le = row.gameObject.AddComponent<LayoutElement>();
                le.minHeight = le.preferredHeight = 62;
                string stars = r.won ? $"{r.stars} sao" : "";
                var t = ScreenKit.Label("Text", row.transform,
                    $"<b>{r.title}</b>   <color={(r.won ? "#9fe07a" : "#ff8a6a")}>{(r.won ? "Thắng" : "Thua")}</color> <color=#f8d27a>{stars}</color>\n" +
                    $"<size=13>{BattleReports.When(r)} · {r.rounds} hiệp · MVP {r.mvp}{(string.IsNullOrEmpty(r.rewards) ? "" : " · " + r.rewards)}</size>",
                    16, ScreenKit.Cream, TextAnchor.MiddleLeft, 12, 4, 640, 54);
                t.horizontalOverflow = HorizontalWrapMode.Wrap;
                var rep = r;
                ScreenKit.TextButton("Replay", row.transform, "Xem lại", 660, 9, 120, 44, () => Replay(rep), 17);
            }
            ScreenKit.TextButton("Close", box.transform, "Đóng", 350, 536, 160, 48, () => Destroy(dim.gameObject), 18);
        }

        void Replay(BattleReport r)
        {
            var result = BattleReports.Replay(r);
            BattleLaunch.Set(result, r, true, BattleLaunch.CampaignScene);
            if (Application.CanStreamedLevelBeLoaded(BattleLaunch.BattleScene)) SceneManager.LoadScene(BattleLaunch.BattleScene);
            else toast.Show("Chưa có scene Battle trong Build Settings.");
        }
    }
}
