using System;
using System.Linq;
using CuuCung.Battle;
using CuuCung.BattleView;
using CuuCung.Core;
using CuuCung.Data;
using CuuCung.Home;
using CuuCung.Systems;
using UnityEngine;
using UnityEngine.UI;

namespace CuuCung.CampaignView
{
    /// <summary>
    /// Bảng Bố Trận: lưới 3x3 (hàng trước nằm bên phải, giống sân đấu) và danh sách tướng.
    /// Bấm một ô để chọn, bấm ô khác để đổi chỗ/di chuyển; chọn ô rồi bấm tướng để đưa vào ô đó.
    /// </summary>
    public class FormationPanel : MonoBehaviour
    {
        RectTransform gridRoot, listRoot;
        Text powerLabel;
        ToastView toast;
        Action onChanged;
        int selectedCell = -1;

        public static void Open(RectTransform overlay, ToastView toast, Action onChanged)
        {
            var dim = ScreenKit.Dim("Formation", overlay);
            var panel = dim.gameObject.AddComponent<FormationPanel>();
            panel.toast = toast;
            panel.onChanged = onChanged;
            panel.Build(dim.transform);
        }

        void Build(Transform root)
        {
            var box = ScreenKit.Box("Box", root, ScreenKit.DarkBox, 0, 0, 980, 600);
            var rt = box.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            ScreenKit.Label("Title", box.transform, "BỐ TRẬN", 26, ScreenKit.Gold, TextAnchor.MiddleCenter, 0, 12, 980, 36);
            ScreenKit.Label("Hint", box.transform, "Tối đa 5 đạo quân. Bấm ô để chọn, bấm ô khác để đổi chỗ; chọn ô rồi bấm tướng bên phải để đưa vào.",
                14, ScreenKit.Cream, TextAnchor.MiddleCenter, 20, 46, 940, 22);
            ScreenKit.Label("Axis", box.transform, "Hàng hậu          Hàng trung          Hàng tiền  »", 15, ScreenKit.Gold, TextAnchor.MiddleCenter, 30, 78, 420, 22);

            gridRoot = UIKit.Node("Grid", box.transform);
            UIKit.Place(gridRoot, 30, 104, 420, 360);
            listRoot = BattleScreen.ScrollList(box.transform, 476, 80, 480, 410);
            powerLabel = ScreenKit.Label("Power", box.transform, "", 17, ScreenKit.Cream, TextAnchor.MiddleLeft, 34, 474, 420, 28);

            ScreenKit.TextButton("Auto", box.transform, "Tự xếp", 30, 530, 170, 50, () => Done(Roster.AutoArrange()), 19);
            ScreenKit.TextButton("Remove", box.transform, "Rút khỏi đội", 214, 530, 200, 50, RemoveSelected, 18);
            ScreenKit.TextButton("Close", box.transform, "Xong", 780, 530, 170, 50, () => Destroy(gameObject), 19);
            Refresh();
        }

        static OwnedGeneral At(int cell)
        {
            var slot = GameState.Save.formation.Find(f => f.row * 3 + f.col == cell);
            return slot != null ? Roster.Get(slot.generalId) : null;
        }

        void Refresh()
        {
            foreach (Transform c in gridRoot) Destroy(c.gameObject);
            foreach (Transform c in listRoot) Destroy(c.gameObject);
            var cfg = GameState.Config;

            for (int cell = 0; cell < 9; cell++)
            {
                int row = cell / 3, col = cell % 3;
                // Hàng trước (row 0) ở bên phải
                float x = (2 - row) * 140, y = col * 120;
                var g = At(cell);
                var def = g != null ? cfg.General(g.id) : null;
                bool sel = cell == selectedCell;
                var bg = UIKit.Panel("Cell" + cell, gridRoot, sel ? new Color(0.55f, 0.38f, 0.12f, 0.95f) : new Color(0.1f, 0.06f, 0.03f, 0.75f));
                UIKit.Place(bg.rectTransform, x, y, 132, 112);
                var o = bg.gameObject.AddComponent<Outline>();
                o.effectColor = sel ? ScreenKit.Gold : new Color(0.6f, 0.45f, 0.25f, 0.8f);
                o.effectDistance = new Vector2(2, -2);
                var btn = UIKit.MakeButton(bg, pressEffect: false);
                int c2 = cell;
                btn.onClick.AddListener(() => ClickCell(c2));
                if (g != null && def != null)
                {
                    var troop = g.Troop(def);
                    var stripe = UIKit.Panel("Troop", bg.transform, TroopInfo.GetColor(troop));
                    UIKit.Place(stripe.rectTransform, 0, 0, 132, 8);
                    ScreenKit.Label("Name", bg.transform, $"<b>{def.displayName}</b>\n<size=13>Lv.{g.level} · {g.stars} sao\n{TroopInfo.DisplayName(troop)}</size>",
                        17, ScreenKit.Cream, TextAnchor.MiddleCenter, 0, 12, 132, 96);
                }
                else ScreenKit.Label("Empty", bg.transform, "Trống", 15, new Color(0.7f, 0.65f, 0.6f, 0.7f), TextAnchor.MiddleCenter, 0, 0, 132, 112, shadow: false);
            }

            foreach (var g in GameState.Save.generals.OrderByDescending(PlayerProgress.GeneralPower))
            {
                var def = cfg.General(g.id);
                if (def == null) continue;
                bool inTeam = Roster.InFormation(g.id);
                var row = UIKit.Panel("Gen", listRoot, inTeam ? new Color(0.2f, 0.3f, 0.12f, 0.6f) : new Color(0.12f, 0.08f, 0.05f, 0.6f));
                var le = row.gameObject.AddComponent<LayoutElement>();
                le.minHeight = le.preferredHeight = 54;
                var troop = g.Troop(def);
                var dot = UIKit.Panel("Troop", row.transform, TroopInfo.GetColor(troop));
                dot.sprite = ScreenKit.Circle;
                UIKit.Place(dot.rectTransform, 10, 15, 24, 24);
                ScreenKit.Label("Text", row.transform,
                    $"<b>{def.displayName}</b>  <size=13>Lv.{g.level} · {g.stars} sao · {TroopInfo.DisplayName(troop)}</size>\n<size=13>Lực chiến {GameState.Format(PlayerProgress.GeneralPower(g))}{(inTeam ? "  ·  <color=#9fe07a>Trong đội</color>" : "")}</size>",
                    16, ScreenKit.Cream, TextAnchor.MiddleLeft, 44, 2, 420, 50);
                var btn = UIKit.MakeButton(row, pressEffect: false);
                string id = g.id;
                btn.onClick.AddListener(() => ClickGeneral(id));
            }

            powerLabel.text = $"Lực chiến: <b>{GameState.Format(PlayerProgress.Power)}</b>   ·   Đạo quân {Roster.FormationCount}/{Formation.MaxSquads}";
        }

        void ClickCell(int cell)
        {
            if (selectedCell < 0) { selectedCell = cell; Refresh(); return; }
            if (selectedCell == cell) { selectedCell = -1; Refresh(); return; }
            var from = At(selectedCell);
            if (from == null) { selectedCell = cell; Refresh(); return; }
            Roster.Place(from.id, cell / 3, cell % 3);
            selectedCell = -1;
            Done(null);
        }

        void ClickGeneral(string id)
        {
            if (selectedCell < 0)
            {
                toast.Show("Hãy chọn một ô trên lưới trước.");
                return;
            }
            string msg = Roster.Place(id, selectedCell / 3, selectedCell % 3);
            selectedCell = -1;
            Done(msg == "Đã xếp đội hình." ? null : msg);
        }

        void RemoveSelected()
        {
            var g = selectedCell >= 0 ? At(selectedCell) : null;
            if (g == null) { toast.Show("Chọn ô có tướng để rút khỏi đội."); return; }
            if (Roster.FormationCount <= 1) { toast.Show("Đội hình cần ít nhất 1 đạo quân."); return; }
            Roster.Remove(g.id);
            selectedCell = -1;
            Done(null);
        }

        void Done(string message)
        {
            if (!string.IsNullOrEmpty(message)) toast.Show(message);
            Refresh();
            onChanged?.Invoke();
        }
    }
}
