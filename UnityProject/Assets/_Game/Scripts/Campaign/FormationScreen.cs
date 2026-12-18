using System;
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
    /// Màn "Thiết lập đội hình" mở khi chọn một doanh trại trên bản đồ: sân 3x3 nhìn nghiêng, 3 đội hình lưu sẵn,
    /// danh sách tướng có lọc theo binh chủng, xem trước quân địch và nút CHINH CHIẾN để vào trận.
    /// Bấm ô có tướng để chọn, bấm ô khác để di chuyển / đổi chỗ; bấm "Ra trận" trên thẻ tướng để đưa vào ô đang chọn
    /// (hoặc ô trống hợp nhất). Tối đa 5 đạo quân.
    /// </summary>
    public class FormationScreen : MonoBehaviour
    {
        // Sân nhìn nghiêng: tâm sân và hai trục (khung 1344x756, y hướng xuống)
        static readonly Vector2 BoardCenter = new Vector2(404, 420);
        const float CellSide = 150f;                         // cạnh ô vuông trước khi xoay 45° và ép dẹt
        const float Squash = 0.575f;
        static readonly Vector2 LaneAxis = new Vector2(106, 61);   // cột (dải) +1: xuống phải
        static readonly Vector2 DepthAxis = new Vector2(-106, 61); // hàng +1 (về sau): xuống trái

        static readonly (string label, TroopType? troop)[] Filters =
        {
            ("Tất cả", null), ("Bộ", TroopType.BoBinh), ("Kỵ", TroopType.KyBinh), ("Cung", TroopType.CungBinh),
            ("Thương", TroopType.ThuongBinh), ("Mưu", TroopType.MuuBinh)
        };

        StageDef stageDef;
        ToastView toast;
        Action onClosed;
        RectTransform root, unitLayer, cellLayer, listContent, filterRow;
        Text powerLabel, countLabel, presetLabel, enemyLabel, listTitle, costLabel;
        readonly Image[] cells = new Image[9];
        int selectedCell = -1;
        int filter;

        public static FormationScreen Open(RectTransform overlay, StageDef stage, ToastView toast, Action onClosed)
        {
            var bg = UIKit.Panel("FormationScreen", overlay, Color.white, raycast: true);
            UIKit.Stretch(bg.rectTransform);
            bg.sprite = GameAssets.GetSprite("BG/doanh-trai-main", warn: false);
            var screen = bg.gameObject.AddComponent<FormationScreen>();
            screen.stageDef = stage;
            screen.toast = toast;
            screen.onClosed = onClosed;
            screen.root = bg.rectTransform;
            screen.Build();
            return screen;
        }

        void OnEnable() => GameState.Changed += Refresh;
        void OnDisable() => GameState.Changed -= Refresh;

        // ---------- Dựng ----------

        void Build()
        {
            var shade = UIKit.Panel("Shade", root, new Color(0.08f, 0.05f, 0.03f, 0.55f));
            UIKit.Stretch(shade.rectTransform);

            BuildHeader();
            BuildBoard();
            BuildRoster();
            BuildFooter();
            Refresh();
        }

        void BuildHeader()
        {
            var bar = ScreenKit.Box("Header", root, ScreenKit.BtnWood, -6, -4, 1356, 74, 0.62f);
            bar.raycastTarget = false;
            ScreenKit.TextButton("Back", root, "«", 10, 8, 72, 52, Close, 30, ScreenKit.BtnRed);
            var title = ScreenKit.Label("Title", root, "THIẾT LẬP ĐỘI HÌNH", 28, ScreenKit.Gold, TextAnchor.MiddleLeft, 98, 8, 520, 52);
            title.fontStyle = FontStyle.Bold;

            var pBox = ScreenKit.Box("PowerBox", root, ScreenKit.DarkBox, 742, 12, 318, 44, 0.8f);
            powerLabel = ScreenKit.Label("Power", pBox.transform, "", 18, ScreenKit.Cream, TextAnchor.MiddleCenter, 0, 0, 318, 44);
            var cBox = ScreenKit.Box("CountBox", root, ScreenKit.DarkBox, 1070, 12, 196, 44, 0.8f);
            countLabel = ScreenKit.Label("Count", cBox.transform, "", 18, ScreenKit.Cream, TextAnchor.MiddleCenter, 0, 0, 196, 44);
            ScreenKit.TextButton("Close", root, "X", 1276, 8, 58, 52, Close, 26, ScreenKit.BtnRed);

            // Đội hình 1/3
            var preset = ScreenKit.Box("Preset", root, ScreenKit.Scroll, 26, 78, 300, 48);
            ScreenKit.TextButton("PresetPrev", preset.transform, "«", 14, 6, 44, 36, () => SwitchPreset(-1), 22, ScreenKit.BtnWood);
            presetLabel = ScreenKit.Label("PresetText", preset.transform, "", 19, ScreenKit.Ink, TextAnchor.MiddleCenter, 60, 0, 180, 48, shadow: false);
            presetLabel.fontStyle = FontStyle.Bold;
            ScreenKit.TextButton("PresetNext", preset.transform, "»", 242, 6, 44, 36, () => SwitchPreset(1), 22, ScreenKit.BtnWood);

            // Tên ải
            bool boss = Campaign.IsBoss(stageDef);
            var plate = ScreenKit.Box("Stage", root, ScreenKit.PlateRed, 340, 80, 490, 46);
            var st = ScreenKit.Label("StageText", plate.transform, $"Ải {stageDef.id}: {stageDef.displayName}{(boss ? "  ·  BOSS" : "")}", 19,
                ScreenKit.Cream, TextAnchor.MiddleCenter, 0, 0, 490, 46);
            UIKit.Stretch(st.rectTransform, 30, 2, 30, 4);
            st.resizeTextForBestFit = true;
            st.resizeTextMinSize = 12;
            st.resizeTextMaxSize = 19;
        }

        void BuildBoard()
        {
            var tag = ScreenKit.Box("BoardTag", root, ScreenKit.DarkBox, 0, 142, 186, 40, 0.7f);
            ScreenKit.Label("Text", tag.transform, "SÂN TRẬN 3x3", 17, ScreenKit.Gold, TextAnchor.MiddleCenter, 0, 0, 186, 40);

            // Ô vuông xoay 45° rồi ép dẹt để thành sân nhìn nghiêng
            var squash = UIKit.Node("Board", root);
            squash.anchorMin = squash.anchorMax = new Vector2(0, 1);
            squash.pivot = new Vector2(0.5f, 0.5f);
            squash.anchoredPosition = new Vector2(BoardCenter.x, -BoardCenter.y);
            squash.sizeDelta = Vector2.zero;
            squash.localScale = new Vector3(1f, Squash, 1f);
            var rot = UIKit.Node("Rot", squash);
            rot.anchorMin = rot.anchorMax = new Vector2(0.5f, 0.5f);
            rot.sizeDelta = Vector2.zero;
            rot.localRotation = Quaternion.Euler(0, 0, 45f);

            float side = CellSide * 3 + 34;
            var edge = UIKit.Panel("Edge", rot, new Color32(0x4a, 0x2b, 0x14, 0xff));
            Center(edge.rectTransform, Vector2.zero, side + 18, side + 18);
            var baseImg = UIKit.Panel("Base", rot, new Color32(0x8a, 0x5a, 0x2c, 0xff));
            Center(baseImg.rectTransform, Vector2.zero, side, side);
            baseImg.gameObject.AddComponent<Outline>().effectColor = new Color(0.98f, 0.8f, 0.42f, 0.9f);

            cellLayer = rot;
            for (int cell = 0; cell < 9; cell++)
            {
                int r = cell / 3, c = cell % 3;
                var img = UIKit.Panel("Cell" + cell, rot, Color.white, raycast: true);
                img.sprite = ScreenKit.BtnWood;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 1.6f;
                Center(img.rectTransform, new Vector2(-(r - 1) * CellSide, -(c - 1) * CellSide), CellSide - 10, CellSide - 10);
                var o = img.gameObject.AddComponent<Outline>();
                o.effectDistance = new Vector2(3, -3);
                var btn = UIKit.MakeButton(img, pressEffect: false);
                int id = cell;
                btn.onClick.AddListener(() => ClickCell(id));
                cells[cell] = img;
            }

            // Nhãn hàng dọc theo cạnh dưới-phải của sân, mũi tên chỉ hướng quân địch
            string[] rows = { "HÀNG TRƯỚC", "HÀNG GIỮA", "HÀNG SAU" };
            for (int r = 0; r < 3; r++)
            {
                var p = BoardCenter + LaneAxis * 1.95f + DepthAxis * (r - 1);
                ScreenKit.Label("Row" + r, root, rows[r], 16, ScreenKit.Gold, TextAnchor.MiddleLeft, p.x + 8, p.y - 4, 140, 24);
            }
            var arrow = ScreenKit.Label("Enemy", root, "Hướng quân địch »", 16, ScreenKit.Cream, TextAnchor.MiddleLeft, 600, 222, 220, 26);
            arrow.fontStyle = FontStyle.Italic;

            unitLayer = UIKit.Node("Units", root);
            UIKit.Stretch(unitLayer);
        }

        void BuildRoster()
        {
            var panel = ScreenKit.Box("Roster", root, ScreenKit.DarkBox, 846, 74, 488, 572);
            var head = ScreenKit.Box("Head", panel.transform, ScreenKit.Scroll, 40, 8, 408, 46);
            listTitle = ScreenKit.Label("Title", head.transform, "", 19, ScreenKit.Ink, TextAnchor.MiddleCenter, 0, 0, 408, 46, shadow: false);
            listTitle.fontStyle = FontStyle.Bold;

            filterRow = UIKit.Node("Filters", panel.transform);
            UIKit.Place(filterRow, 14, 62, 460, 36);

            var view = UIKit.Panel("List", panel.transform, new Color(0, 0, 0, 0.2f), raycast: true);
            UIKit.Place(view.rectTransform, 12, 104, 464, 456);
            view.gameObject.AddComponent<RectMask2D>();
            listContent = UIKit.Node("Content", view.transform);
            listContent.anchorMin = new Vector2(0, 1);
            listContent.anchorMax = new Vector2(1, 1);
            listContent.pivot = new Vector2(0.5f, 1);
            listContent.offsetMin = listContent.offsetMax = Vector2.zero;
            var grid = listContent.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(144, 214);
            grid.spacing = new Vector2(8, 10);
            grid.padding = new RectOffset(6, 6, 8, 8);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;
            listContent.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var sr = view.gameObject.AddComponent<ScrollRect>();
            sr.content = listContent;
            sr.horizontal = false;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 30;
        }

        void BuildFooter()
        {
            // Quân địch
            var enemy = ScreenKit.Box("Enemy", root, ScreenKit.DarkBox, 8, 588, 310, 160, 0.8f);
            enemyLabel = ScreenKit.Label("Text", enemy.transform, "", 14, ScreenKit.Cream, TextAnchor.UpperLeft, 14, 10, 284, 142);
            enemyLabel.lineSpacing = 1.1f;

            ScreenKit.TextButton("Auto", root, "XẾP NHANH", 326, 670, 170, 64, AutoArrange, 20, ScreenKit.BtnWood);
            ScreenKit.TextButton("Clear", root, "XÓA ĐỘI HÌNH", 504, 670, 170, 64, ClearAll, 18, ScreenKit.BtnRed);
            ScreenKit.TextButton("Save", root, "LƯU ĐỘI HÌNH", 682, 670, 170, 64, SavePreset, 18, ScreenKit.BtnBronze);

            var glow = UIKit.Panel("FightGlow", root, Color.clear);
            UIKit.Place(glow.rectTransform, 874, 646, 448, 108);
            glow.gameObject.AddComponent<PulseGlow>();
            ScreenKit.TextButton("Fight", root, "CHINH CHIẾN", 892, 662, 412, 80, Fight, 30, ScreenKit.BtnGold);
            costLabel = ScreenKit.Label("Cost", root, "", 14, ScreenKit.Cream, TextAnchor.MiddleCenter, 892, 646, 412, 18);
        }

        static void Center(RectTransform rt, Vector2 pos, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = pos;
        }

        /// <summary>Tâm ô (hàng, cột) trên màn hình, khung 1344x756.</summary>
        static Vector2 CellCenter(int row, int col) => BoardCenter + LaneAxis * (col - 1) + DepthAxis * (row - 1);

        // ---------- Làm mới ----------

        void Refresh()
        {
            if (root == null) return;
            var cfg = GameState.Config;
            powerLabel.text = $"TỔNG LỰC CHIẾN: <b>{GameState.Format(PlayerProgress.Power)}</b>";
            countLabel.text = $"ĐÃ RA TRẬN: <b>{Roster.FormationCount}/{Formation.MaxSquads}</b>";
            presetLabel.text = $"ĐỘI HÌNH {Roster.ActivePreset + 1} / {Roster.PresetCount}";

            for (int i = 0; i < 9; i++)
            {
                bool occupied = At(i) != null;
                bool sel = i == selectedCell;
                cells[i].color = sel ? new Color(1f, 0.78f, 0.32f) : occupied ? new Color(1f, 0.95f, 0.86f) : new Color(0.8f, 0.74f, 0.66f);
                var o = cells[i].GetComponent<Outline>();
                o.effectColor = sel ? new Color(1f, 0.95f, 0.45f, 1f) : new Color(0.98f, 0.8f, 0.42f, occupied ? 0.75f : 0.35f);
                o.effectDistance = sel ? new Vector2(6, -6) : new Vector2(3, -3);
            }

            // Tướng trên sân (dải xa vẽ trước)
            foreach (Transform c in unitLayer) Destroy(c.gameObject);
            var views = new List<UnitView>();
            foreach (var u in Battles.PlayerUnits())
            {
                var p = CellCenter(u.row, u.col) + new Vector2(0, 20);
                var v = UnitView.Create(unitLayer, u, new Vector2(p.x, -p.y));
                v.root.localScale = Vector3.one * 0.92f;
                views.Add(v);
            }
            foreach (var v in views.OrderByDescending(v => v.root.anchoredPosition.y)) v.root.SetAsLastSibling();
            if (selectedCell >= 0 && At(selectedCell) != null)
            {
                var p = CellCenter(selectedCell / 3, selectedCell % 3);
                ScreenKit.TextButton("Withdraw", unitLayer, "Rút", p.x + 34, p.y + 4, 64, 34, WithdrawSelected, 15, ScreenKit.BtnRed);
            }

            // Danh sách tướng
            int owned = GameState.Save.generals.Count(g => cfg.General(g.id) != null);
            listTitle.text = $"DANH SÁCH TƯỚNG ({owned}/{cfg.generals.Length})";
            foreach (Transform c in filterRow) Destroy(c.gameObject);
            for (int i = 0; i < Filters.Length; i++)
            {
                int k = i;
                var tab = ScreenKit.TextButton("F" + i, filterRow, Filters[i].label, i * 77, 0, 73, 36, () => { filter = k; Refresh(); }, 15,
                    i == filter ? ScreenKit.TabActive : ScreenKit.Tab);
                var tt = tab.GetComponentInChildren<Text>();
                UIKit.Stretch(tt.rectTransform, 3, 1, 3, 3);
                tt.horizontalOverflow = HorizontalWrapMode.Overflow;
                if (i == filter) tt.color = ScreenKit.Gold;
            }
            foreach (Transform c in listContent) Destroy(c.gameObject);
            var wanted = Filters[filter].troop;
            var all = cfg.generals
                .Select(def => (def, g: Roster.Get(def.id)))
                .Where(x => wanted == null || (x.g != null ? x.g.Troop(x.def) : x.def.DefaultTroop) == wanted)
                .OrderByDescending(x => x.g != null && Roster.InFormation(x.g.id))
                .ThenByDescending(x => x.g != null)
                .ThenByDescending(x => x.g != null ? PlayerProgress.GeneralPower(x.g) : x.def.rarity);
            foreach (var (def, g) in all) BuildCard(def, g);

            // Quân địch
            int mine = PlayerProgress.Power;
            string mineColor = mine >= stageDef.enemyPower ? "#9fe07a" : mine >= stageDef.enemyPower * 0.85f ? "#ffd27a" : "#ff8a6a";
            enemyLabel.text =
                $"<color=#f8d27a><b>QUÂN ĐỊCH</b></color>   Lực chiến <b><color=#ff9b7a>{GameState.Format(stageDef.enemyPower)}</color></b>\n" +
                $"<size=14>{Battles.EnemyNames(stageDef)}</size>\n" +
                $"<size=14>Ta: <b><color={mineColor}>{GameState.Format(mine)}</color></b>  ·  Thưởng: {Campaign.RewardPreview(stageDef)}</size>";
            costLabel.text = $"Tiêu hao {stageDef.foodCost} Lương Thảo  (còn {GameState.Format(Economy.Food)})";
        }

        void BuildCard(GeneralData def, OwnedGeneral g)
        {
            var troop = g != null ? g.Troop(def) : def.DefaultTroop;
            Color rarity = def.rarity >= 5 ? new Color32(0x9c, 0x2a, 0x1e, 0xff) : def.rarity == 4 ? new Color32(0x5e, 0x34, 0x8a, 0xff) : new Color32(0x2a, 0x52, 0x86, 0xff);
            var card = UIKit.Panel("Card " + def.id, listContent, Color.clear);
            var frame = UIKit.Panel("Frame", card.transform, g != null ? rarity : rarity * 0.45f + new Color(0, 0, 0, 0.55f));
            UIKit.Place(frame.rectTransform, 0, 0, 144, 170);
            var o = frame.gameObject.AddComponent<Outline>();
            o.effectColor = g != null ? new Color(0.98f, 0.8f, 0.42f, 1f) : new Color(0.5f, 0.42f, 0.32f, 1f);
            o.effectDistance = new Vector2(2, -2);

            // Chân dung (nửa trên ảnh tướng) hoặc chữ cái đầu trên nền màu binh chủng
            var picArea = UIKit.Node("Pic", frame.transform);
            UIKit.Place(picArea, 4, 26, 136, 112);
            picArea.gameObject.AddComponent<RectMask2D>();
            var portrait = !string.IsNullOrEmpty(def.portraitSprite) ? GameAssets.GetSprite(def.portraitSprite, warn: false) : null;
            if (portrait != null)
            {
                var img = UIKit.Panel("Portrait", picArea, g != null ? Color.white : new Color(0.35f, 0.35f, 0.35f, 1f));
                img.sprite = portrait;
                img.preserveAspect = true;
                float h = 230f, w = h * portrait.rect.width / portrait.rect.height;
                var rt = img.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.sizeDelta = new Vector2(w, h);
                rt.anchoredPosition = new Vector2(0, 4);
            }
            else
            {
                var disc = UIKit.Panel("Disc", picArea, TroopInfo.GetColor(troop) * (g != null ? 0.9f : 0.45f) + new Color(0, 0, 0, 0.2f));
                disc.sprite = ScreenKit.Circle;
                Center(disc.rectTransform, new Vector2(0, 14), 76, 76);
                disc.rectTransform.anchorMin = disc.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                var init = UIKit.Label("Init", disc.transform, def.displayName.Replace(' ', '\n'), 16, ScreenKit.Cream);
                UIKit.Stretch(init.rectTransform, 4, 4, 4, 4);
                init.fontStyle = FontStyle.Bold;
                init.gameObject.AddComponent<Outline>().effectColor = new Color(0.1f, 0.05f, 0.02f, 0.9f);
            }

            // Sao, binh chủng, tên, cấp
            int stars = g != null ? g.stars : def.rarity;
            for (int s = 0; s < Mathf.Min(stars, 6); s++)
            {
                var star = UIKit.Panel("Star" + s, frame.transform, Color.white);
                star.sprite = GameAssets.GetSprite("Campaign/star");
                UIKit.Place(star.rectTransform, 6 + s * 17, 5, 17, 17);
            }
            var badge = UIKit.Panel("Troop", frame.transform, TroopInfo.GetColor(troop));
            badge.sprite = ScreenKit.Circle;
            UIKit.Place(badge.rectTransform, 112, 3, 28, 28);
            badge.gameObject.AddComponent<Outline>().effectColor = new Color(0.98f, 0.85f, 0.5f, 1f);
            var tl = UIKit.Label("T", badge.transform, TroopShort(troop), 11, Color.white);
            UIKit.Stretch(tl.rectTransform);
            tl.fontStyle = FontStyle.Bold;

            var nameBg = UIKit.Panel("NameBg", frame.transform, new Color(0.08f, 0.04f, 0.02f, 0.75f));
            UIKit.Place(nameBg.rectTransform, 4, 138, 136, 28);
            var nm = ScreenKit.Label("Name", nameBg.transform, def.displayName, 15, ScreenKit.Cream, TextAnchor.MiddleLeft, 6, 0, 88, 28);
            nm.fontSize = def.displayName.Length > 10 ? 12 : 15;
            nm.horizontalOverflow = HorizontalWrapMode.Overflow;
            ScreenKit.Label("Lv", nameBg.transform, g != null ? $"Lv.{g.level}" : "", 13, ScreenKit.Gold, TextAnchor.MiddleRight, 80, 0, 52, 28);

            bool inTeam = g != null && Roster.InFormation(g.id);
            if (inTeam)
            {
                var ribbon = UIKit.Panel("InTeam", frame.transform, new Color(0.12f, 0.06f, 0.03f, 0.72f));
                UIKit.Place(ribbon.rectTransform, 4, 96, 136, 26);
                ScreenKit.Label("Text", ribbon.transform, "ĐÃ RA TRẬN", 14, ScreenKit.Gold, TextAnchor.MiddleCenter, 0, 0, 136, 26);
            }
            else if (g == null)
            {
                var ribbon = UIKit.Panel("Locked", frame.transform, new Color(0.05f, 0.03f, 0.02f, 0.7f));
                UIKit.Place(ribbon.rectTransform, 4, 96, 136, 26);
                ScreenKit.Label("Text", ribbon.transform, "CHƯA CHIÊU MỘ", 13, new Color(0.8f, 0.76f, 0.7f), TextAnchor.MiddleCenter, 0, 0, 136, 26);
            }

            string id = def.id;
            if (g == null)
            {
                var b = ScreenKit.TextButton("Btn", card.transform, "Chiêu Mộ", 8, 176, 128, 36, () => toast.Show($"Chiêu mộ {def.displayName} ở mục Chiêu Mộ trên Trang chủ."), 15, ScreenKit.Tab);
                b.targetGraphic.color = new Color(1, 1, 1, 0.55f);
            }
            else if (inTeam)
                ScreenKit.TextButton("Btn", card.transform, "Rút khỏi trận", 8, 176, 128, 36, () => Withdraw(id), 15, ScreenKit.BtnRed);
            else
                ScreenKit.TextButton("Btn", card.transform, "Ra trận", 8, 176, 128, 36, () => Deploy(id), 16, ScreenKit.BtnWoodActive);
        }

        static string TroopShort(TroopType t) => t switch
        {
            TroopType.BoBinh => "Bộ", TroopType.KyBinh => "Kỵ", TroopType.CungBinh => "Cung", TroopType.ThuongBinh => "Thg", _ => "Mưu"
        };

        static OwnedGeneral At(int cell)
        {
            var slot = GameState.Save.formation.Find(f => f.row * 3 + f.col == cell);
            return slot != null ? Roster.Get(slot.generalId) : null;
        }

        // ---------- Thao tác ----------

        void ClickCell(int cell)
        {
            if (selectedCell < 0 || selectedCell == cell)
            {
                selectedCell = selectedCell == cell ? -1 : cell;
                Refresh();
                return;
            }
            var from = At(selectedCell);
            if (from == null) { selectedCell = cell; Refresh(); return; }
            Roster.Place(from.id, cell / 3, cell % 3);
            selectedCell = -1;
            Refresh();
        }

        void Deploy(string id)
        {
            int cell = selectedCell >= 0 && At(selectedCell) == null ? selectedCell : BestFreeCell(id);
            if (Roster.FormationCount >= Formation.MaxSquads)
            {
                toast.Show($"Đội hình đã đủ {Formation.MaxSquads} đạo quân. Hãy rút bớt một tướng.");
                return;
            }
            if (cell < 0) { toast.Show("Sân đã kín ô."); return; }
            string msg = Roster.Place(id, cell / 3, cell % 3);
            if (msg != "Đã xếp đội hình.") toast.Show(msg);
            selectedCell = -1;
            Refresh();
        }

        /// <summary>Bộ, Thương, Kỵ ưu tiên hàng trước; Cung, Mưu ưu tiên hàng sau.</summary>
        static int BestFreeCell(string id)
        {
            var g = Roster.Get(id);
            var def = GameState.Config.General(id);
            var t = g != null && def != null ? g.Troop(def) : TroopType.BoBinh;
            bool front = t == TroopType.BoBinh || t == TroopType.ThuongBinh || t == TroopType.KyBinh;
            int[] order = front ? new[] { 1, 0, 2, 4, 3, 5, 7, 6, 8 } : new[] { 7, 6, 8, 4, 3, 5, 1, 0, 2 };
            foreach (int c in order) if (At(c) == null) return c;
            return -1;
        }

        void Withdraw(string id)
        {
            Roster.Remove(id);
            selectedCell = -1;
            Refresh();
        }

        void WithdrawSelected()
        {
            var g = selectedCell >= 0 ? At(selectedCell) : null;
            if (g != null) Withdraw(g.id);
        }

        void AutoArrange()
        {
            toast.Show(Roster.AutoArrange());
            selectedCell = -1;
            Refresh();
        }

        void ClearAll()
        {
            Roster.ClearFormation();
            selectedCell = -1;
            toast.Show("Đã xóa đội hình. Bấm Ra trận trên thẻ tướng hoặc Xếp nhanh để xếp lại.");
            Refresh();
        }

        void SavePreset()
        {
            toast.Show(Roster.SavePreset());
            Refresh();
        }

        void SwitchPreset(int delta)
        {
            Roster.SwitchPreset(Roster.ActivePreset + delta);
            selectedCell = -1;
            toast.Show(Roster.FormationCount == 0
                ? $"Đội hình {Roster.ActivePreset + 1} còn trống. Bấm Xếp nhanh hoặc Ra trận để xếp."
                : $"Đang dùng Đội hình {Roster.ActivePreset + 1}.");
            Refresh();
        }

        void Fight()
        {
            if (Roster.FormationCount == 0)
            {
                toast.Show("Đội hình trống. Hãy đưa ít nhất một tướng ra trận.");
                return;
            }
            var o = Campaign.Fight(stageDef.id);
            if (!o.ok)
            {
                toast.Show(o.message);
                return;
            }
            BattleLaunch.SelectedStageId = stageDef.id;
            BattleLaunch.Set(o.result, o.report, false, BattleLaunch.CampaignScene);
            if (Application.CanStreamedLevelBeLoaded(BattleLaunch.BattleScene)) SceneManager.LoadScene(BattleLaunch.BattleScene);
            else
            {
                toast.Show(o.message);
                Close();
            }
        }

        void Close()
        {
            onClosed?.Invoke();
            Destroy(gameObject);
        }
    }
}
