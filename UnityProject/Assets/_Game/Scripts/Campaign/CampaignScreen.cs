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
    /// Màn Vượt Ải: bản đồ chương (nền bảng 08), các nốt ải nối bằng đường chấm (khoá / đang đánh / đã qua + sao),
    /// bảng thông tin ải, Bố Trận, Xuất Chinh và danh sách Chiến Báo.
    /// </summary>
    public class CampaignScreen : MonoBehaviour
    {
        public const string CanvasName = "CampaignCanvas";

        /// <summary>Tâm các nốt ải trên bản đồ (khung 1344x756), trùng các đồn vẽ sẵn trên nền.</summary>
        static readonly Vector2[] NodeCenters =
        {
            new Vector2(158, 540), new Vector2(338, 456), new Vector2(702, 282), new Vector2(972, 292), new Vector2(1170, 226)
        };

        RectTransform stage, mapLayer, overlay;
        Text chapterLabel, chapterSub, foodLabel, goldLabel, progressLabel, infoTitle, infoBody;
        Image prevBtn, nextBtn;
        RectTransform progressFill;
        float progressWidth;
        Button sortieButton, formationButton;
        ToastView toast;
        int chapter = 1;
        StageDef selected;
        float tick;

        void Awake()
        {
            stage = ScreenKit.BuildRoot(transform, CanvasName, "Campaign/map");
            var pick = Campaign.Stage(BattleLaunch.SelectedStageId) ?? Campaign.Current;
            if (pick != null) { chapter = pick.chapter; selected = pick; }
            Build();
            ShowChapter(chapter, keepSelection: true);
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

            BuildInfoPanel();
            overlay = UIKit.Node("Overlay", stage);
            UIKit.Stretch(overlay);
            toast = HomeScreen.BuildToast(stage);
        }

        static string Live(string name) =>
            GameAssets.GetSprite("UI/Live/" + name + "-blank", warn: false) != null ? "UI/Live/" + name + "-blank" : "UI/" + name;

        void BuildInfoPanel()
        {
            var panel = ScreenKit.Box("StageInfo", stage, ScreenKit.DarkBox, 870, 412, 462, 334);
            var scroll = ScreenKit.Box("Header", panel.transform, ScreenKit.Scroll, 12, 10, 438, 56);
            infoTitle = ScreenKit.Label("Title", scroll.transform, "", 20, ScreenKit.Ink, TextAnchor.MiddleCenter, 0, 0, 438, 56, shadow: false);
            UIKit.Stretch(infoTitle.rectTransform, 40, 6, 40, 8);
            infoTitle.resizeTextForBestFit = true;
            infoTitle.resizeTextMinSize = 12;
            infoTitle.resizeTextMaxSize = 20;
            infoTitle.fontStyle = FontStyle.Bold;

            infoBody = ScreenKit.Label("Body", panel.transform, "", 16, ScreenKit.Cream, TextAnchor.UpperLeft, 24, 74, 414, 190);
            infoBody.lineSpacing = 1.15f;

            formationButton = ScreenKit.TextButton("Formation", panel.transform, "Bố Trận", 20, 268, 190, 54, ShowFormation, 20);
            var glow = UIKit.Panel("SortieGlow", panel.transform, Color.clear);
            UIKit.Place(glow.rectTransform, 214, 256, 236, 78);
            glow.gameObject.AddComponent<PulseGlow>();
            sortieButton = ScreenKit.TextButton("Sortie", panel.transform, "XUẤT CHINH", 222, 268, 220, 54, Sortie, 22);
        }

        // ---------- Chương và nốt ải ----------

        void ShowChapter(int ch, bool keepSelection = false)
        {
            int max = Mathf.Max(1, Campaign.ChapterCount);
            if (ch < 1 || ch > max) return;
            if (!Campaign.ChapterUnlocked(ch))
            {
                toast.Show($"Chương {ch} chưa mở. Hãy vượt hết các ải của chương {ch - 1}.");
                return;
            }
            chapter = ch;
            if (!keepSelection || selected == null || selected.chapter != ch)
            {
                var stages = Campaign.StagesOf(ch);
                selected = stages.FirstOrDefault(s => Campaign.IsUnlocked(s) && !Campaign.IsCleared(s))
                           ?? stages.LastOrDefault(Campaign.IsUnlocked) ?? stages.FirstOrDefault();
            }
            BuildNodes();
            RefreshTexts();
        }

        void BuildNodes()
        {
            foreach (Transform c in mapLayer) Destroy(c.gameObject);
            var stages = Campaign.StagesOf(chapter);
            var centers = new List<Vector2>();
            for (int i = 0; i < stages.Count; i++)
                centers.Add(i < NodeCenters.Length ? NodeCenters[i] : NodeCenters[NodeCenters.Length - 1] + new Vector2(-60 * (i - NodeCenters.Length + 1), 80 * (i - NodeCenters.Length + 1)));

            // Đường chấm giữa các ải
            for (int i = 0; i + 1 < stages.Count; i++)
            {
                bool done = Campaign.IsCleared(stages[i]);
                var a = centers[i]; var b = centers[i + 1];
                float len = Vector2.Distance(a, b);
                int n = Mathf.Max(2, Mathf.FloorToInt(len / 24f));
                for (int k = 2; k < n - 1; k++)
                {
                    var p = Vector2.Lerp(a, b, k / (float)n);
                    var dot = UIKit.Panel("Path", mapLayer, done ? new Color(1f, 0.86f, 0.45f, 0.95f) : new Color(0.95f, 0.9f, 0.8f, 0.6f));
                    dot.sprite = ScreenKit.Circle;
                    var rt = dot.rectTransform;
                    rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
                    rt.sizeDelta = new Vector2(11, 8);
                    rt.anchoredPosition = new Vector2(p.x, -p.y);
                    dot.gameObject.AddComponent<Outline>().effectColor = new Color(0.3f, 0.18f, 0.08f, 0.7f);
                }
            }

            var current = Campaign.Current;
            for (int i = 0; i < stages.Count; i++) BuildNode(stages[i], centers[i], current);
        }

        void BuildNode(StageDef st, Vector2 c, StageDef current)
        {
            bool boss = st.id.EndsWith("-5");
            bool cleared = Campaign.IsCleared(st);
            bool unlocked = Campaign.IsUnlocked(st);
            bool isCurrent = unlocked && !cleared;
            bool isSelected = selected != null && selected.id == st.id;

            var root = UIKit.Node("Stage " + st.id, mapLayer);
            root.anchorMin = root.anchorMax = new Vector2(0, 1);
            root.pivot = new Vector2(0.5f, 0.5f);
            root.anchoredPosition = new Vector2(c.x, -c.y);
            root.sizeDelta = new Vector2(boss ? 200 : 140, boss ? 170 : 130);

            if (isSelected)
            {
                var ring = UIKit.Panel("Selected", root, Color.clear);
                var rr = ring.rectTransform;
                rr.anchorMin = rr.anchorMax = new Vector2(0.5f, 0.5f);
                rr.sizeDelta = new Vector2(boss ? 230 : 170, boss ? 110 : 80);
                rr.anchoredPosition = new Vector2(0, -(boss ? 40 : 32));
                ring.gameObject.AddComponent<PulseGlow>();
            }

            string sprite = boss
                ? (unlocked ? "Campaign/boss-active" : "Campaign/boss-locked")
                : (cleared ? "Campaign/node-cleared" : isCurrent ? "Campaign/node-current" : "Campaign/node-locked");
            float w = boss ? (unlocked ? 190f : 170f) : (isCurrent ? 92f : 124f);
            var img = ScreenKit.PictureCentered("Node", root, sprite, root.sizeDelta.x / 2f, root.sizeDelta.y / 2f, w);
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            var btn = UIKit.MakeButton(img);
            var stageRef = st;
            btn.onClick.AddListener(() => Select(stageRef));
            if (!unlocked) img.color = new Color(0.82f, 0.8f, 0.78f, 1f);
            if (boss && cleared)
            {
                var check = ScreenKit.PictureCentered("Check", root, "Campaign/check", root.sizeDelta.x / 2f + 60, root.sizeDelta.y / 2f + 40, 44);
                check.rectTransform.anchorMin = check.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                check.rectTransform.anchoredPosition = new Vector2(62, -36);
            }
            if (isCurrent)
            {
                img.gameObject.AddComponent<Bobbing>().amplitude = 4f;
                var marker = UIKit.Picture("Lord", root, "Campaign/mini-quanvu", 0, 0, 54);
                var mr = marker.rectTransform;
                mr.anchorMin = mr.anchorMax = new Vector2(0.5f, 0.5f);
                mr.pivot = new Vector2(0.5f, 0f);
                mr.anchoredPosition = new Vector2(boss ? -104 : -66, -40);
                var bob = marker.gameObject.AddComponent<Bobbing>();
                bob.amplitude = 6f; bob.period = 1.4f;
            }

            // Biển tên ải + sao
            var plate = UIKit.Panel("Plate", root, new Color(0.17f, 0.09f, 0.04f, 0.88f));
            var pr = plate.rectTransform;
            pr.anchorMin = pr.anchorMax = new Vector2(0.5f, 0f);
            pr.pivot = new Vector2(0.5f, 1f);
            pr.sizeDelta = new Vector2(boss ? 96 : 70, 24);
            pr.anchoredPosition = new Vector2(0, boss ? 8 : 4);
            plate.gameObject.AddComponent<Outline>().effectColor = new Color(0.85f, 0.65f, 0.33f, 0.9f);
            var label = UIKit.Label("Id", plate.transform, boss ? $"{st.id} · BOSS" : st.id, 15, unlocked ? ScreenKit.Gold : new Color(0.75f, 0.72f, 0.68f));
            UIKit.Stretch(label.rectTransform);

            if (cleared)
            {
                int stars = Campaign.StarsOf(st.id);
                for (int s = 0; s < 3; s++)
                {
                    var star = UIKit.Panel("Star" + s, root, s < stars ? Color.white : new Color(0.2f, 0.15f, 0.1f, 0.55f));
                    star.sprite = GameAssets.GetSprite("Campaign/star");
                    var sr = star.rectTransform;
                    sr.anchorMin = sr.anchorMax = new Vector2(0.5f, 0f);
                    sr.pivot = new Vector2(0.5f, 1f);
                    sr.sizeDelta = new Vector2(20, 20);
                    sr.anchoredPosition = new Vector2((s - 1) * 21, boss ? -18 : -22);
                }
            }
        }

        void Select(StageDef st)
        {
            if (!Campaign.IsUnlocked(st))
            {
                toast.Show($"Ải {st.id} chưa mở. Hãy vượt ải trước đó.");
                return;
            }
            selected = st;
            BattleLaunch.SelectedStageId = st.id;
            BuildNodes();
            RefreshTexts();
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

            if (selected == null)
            {
                infoTitle.text = "";
                infoBody.text = "Chưa có ải.";
                return;
            }
            var st = selected;
            infoTitle.text = $"Ải {st.id}: {st.displayName}";
            int mine = PlayerProgress.Power;
            string mineColor = mine >= st.enemyPower ? "#9fe07a" : mine >= st.enemyPower * 0.85f ? "#ffd27a" : "#ff8a6a";
            string first = Campaign.IsCleared(st)
                ? $"Thành tích: <color=#f8d27a>{Campaign.StarsOf(st.id)}/3 sao</color>"
                : st.firstClearIngot > 0 ? $"Lần đầu: <color=#f8d27a>+{st.firstClearIngot} Kim Nguyên Bảo</color>" : "";
            infoBody.text =
                $"Quân địch: <color=#ffb89a>{Battles.EnemyNames(st)}</color>\n" +
                $"Lực chiến địch: <b><color=#ff9b7a>{GameState.Format(st.enemyPower)}</color></b>   Ta: <b><color={mineColor}>{GameState.Format(mine)}</color></b>\n" +
                $"Tiêu hao: {st.foodCost} Lương Thảo  ·  Đội hình {Roster.FormationCount}/{Formation.MaxSquads}\n" +
                $"Thưởng: {Campaign.RewardPreview(st)}\n" + first;
        }

        static void SetEnabled(Image img, bool on)
        {
            if (img == null) return;
            img.color = on ? Color.white : new Color(1, 1, 1, 0.35f);
            var b = img.GetComponent<Button>();
            if (b != null) b.interactable = on;
        }

        // ---------- Hành động ----------

        void Sortie()
        {
            if (selected == null) return;
            var o = Campaign.Fight(selected.id);
            if (!o.ok)
            {
                toast.Show(o.message);
                return;
            }
            BattleLaunch.SelectedStageId = selected.id;
            BattleLaunch.Set(o.result, o.report, false, BattleLaunch.CampaignScene);
            if (Application.CanStreamedLevelBeLoaded(BattleLaunch.BattleScene)) SceneManager.LoadScene(BattleLaunch.BattleScene);
            else
            {
                toast.Show(o.message);
                ShowChapter(chapter, keepSelection: true);
            }
        }

        void GoHome()
        {
            if (Application.CanStreamedLevelBeLoaded(BattleLaunch.HomeScene)) SceneManager.LoadScene(BattleLaunch.HomeScene);
        }

        void ShowFormation()
        {
            FormationPanel.Open(overlay, toast, () => { BuildNodes(); RefreshTexts(); });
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
