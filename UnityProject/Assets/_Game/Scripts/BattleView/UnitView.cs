using System.Collections.Generic;
using CuuCung.Battle;
using CuuCung.Core;
using CuuCung.Data;
using UnityEngine;
using UnityEngine.UI;

namespace CuuCung.BattleView
{
    /// <summary>Một đạo quân trên sân: chân dung (hoặc huy hiệu màu binh chủng), thanh máu, thanh Nộ, icon trạng thái.</summary>
    public class UnitView
    {
        public const float BodyHeight = 118f;
        const float BarWidth = 96f;

        public UnitSetup setup;
        public RectTransform root;      // đặt tại chân, pivot giữa-dưới
        public RectTransform body;      // phần nhún, lao lên, rung
        public CanvasGroup group;
        public Graphic[] tint;
        RectTransform hpFill, rageFill, statusRow;
        Text hpText;
        readonly Dictionary<string, GameObject> icons = new Dictionary<string, GameObject>();
        public Vector2 home;
        public bool dead;

        /// <summary>Huy hiệu tròn (tướng chưa có ảnh) thấp hơn ảnh tướng để các dải quân không đè chữ lên nhau.</summary>
        public const float BadgeHeight = 80f;
        public float height = BodyHeight;

        public Vector2 HeadPosition => root.anchoredPosition + new Vector2(0, height + 40);
        public Vector2 ChestPosition => root.anchoredPosition + new Vector2(0, height * 0.55f);

        public static UnitView Create(Transform parent, UnitSetup s, Vector2 foot)
        {
            var v = new UnitView { setup = s };
            v.root = UIKit.Node(s.name, parent);
            v.root.anchorMin = v.root.anchorMax = new Vector2(0, 1);
            v.root.pivot = new Vector2(0.5f, 0f);
            v.root.sizeDelta = new Vector2(130, BodyHeight + 60);
            v.root.anchoredPosition = foot;
            v.home = foot;
            v.group = v.root.gameObject.AddComponent<CanvasGroup>();
            v.group.blocksRaycasts = false;

            var troop = s.Troop;
            var color = TroopInfo.GetColor(troop);

            // Bóng + vòng màu binh chủng dưới chân
            var ring = UIKit.Panel("Ring", v.root, new Color(color.r, color.g, color.b, 0.55f));
            ring.sprite = ScreenKit.SoftDot;
            var rr = ring.rectTransform;
            rr.anchorMin = rr.anchorMax = new Vector2(0.5f, 0f);
            rr.pivot = new Vector2(0.5f, 0.5f);
            rr.sizeDelta = new Vector2(120, 34);
            rr.anchoredPosition = new Vector2(0, 4);
            var shadow = UIKit.Panel("Shadow", v.root, Color.white);
            shadow.sprite = GameAssets.GetSprite("UI/shadow");
            var sr = shadow.rectTransform;
            sr.anchorMin = sr.anchorMax = new Vector2(0.5f, 0f);
            sr.pivot = new Vector2(0.5f, 0.5f);
            sr.sizeDelta = new Vector2(104, 26);
            sr.anchoredPosition = new Vector2(0, 4);

            v.body = UIKit.Node("Body", v.root);
            v.body.anchorMin = v.body.anchorMax = new Vector2(0.5f, 0f);
            v.body.pivot = new Vector2(0.5f, 0f);
            v.body.sizeDelta = new Vector2(130, BodyHeight);
            v.body.anchoredPosition = Vector2.zero;

            var def = GameConfig.Current.General(s.generalId);
            var portrait = def != null && !string.IsNullOrEmpty(def.portraitSprite) ? GameAssets.GetSprite(def.portraitSprite, warn: false) : null;
            var tints = new List<Graphic>();
            v.height = portrait != null ? BodyHeight : BadgeHeight;
            float top = v.height;
            if (portrait != null)
            {
                var img = UIKit.Panel("Portrait", v.body, Color.white);
                img.sprite = portrait;
                img.preserveAspect = true;
                float w = BodyHeight * portrait.rect.width / portrait.rect.height;
                var pr = img.rectTransform;
                pr.anchorMin = pr.anchorMax = new Vector2(0.5f, 0f);
                pr.pivot = new Vector2(0.5f, 0f);
                pr.sizeDelta = new Vector2(w, BodyHeight);
                pr.anchoredPosition = Vector2.zero;
                // Ảnh tướng nhìn sang phải; quân địch quay mặt sang trái
                if (s.Side == Side.Enemy) pr.localScale = new Vector3(-1, 1, 1);
                tints.Add(img);
            }
            else
            {
                // Huy hiệu tròn màu binh chủng, ghi tên tướng
                var rim = UIKit.Panel("BadgeRim", v.body, new Color32(0xf1, 0xd3, 0x8c, 0xff));
                rim.sprite = ScreenKit.Circle;
                Place(rim.rectTransform, 0, 14, 66, 66);
                var fill = UIKit.Panel("Badge", rim.transform, color * 0.85f + new Color(0, 0, 0, 0.15f));
                fill.sprite = ScreenKit.Circle;
                UIKit.Stretch(fill.rectTransform, 5, 5, 5, 5);
                var name = UIKit.Label("Name", fill.transform, s.name.Replace(' ', '\n'), 15, ScreenKit.Cream);
                UIKit.Stretch(name.rectTransform, 2, 2, 2, 2);
                name.fontStyle = FontStyle.Bold;
                var sh = name.gameObject.AddComponent<Outline>();
                sh.effectColor = new Color(0.1f, 0.05f, 0.02f, 0.9f);
                var troopLabel = UIKit.Label("Troop", v.body, TroopInfo.DisplayName(troop), 12, ScreenKit.Cream);
                Place(troopLabel.rectTransform, 0, -2, 110, 16);
                troopLabel.gameObject.AddComponent<Outline>().effectColor = new Color(0.1f, 0.05f, 0.02f, 0.9f);
                tints.Add(rim); tints.Add(fill);
            }
            v.tint = tints.ToArray();

            // Tên + cấp, thanh máu, thanh Nộ, hàng icon trạng thái
            var label = UIKit.Label("Label", v.root, $"{s.name} <size=12>Lv.{s.level}</size>", 15, ScreenKit.Cream);
            label.supportRichText = true;
            Place(label.rectTransform, 0, top + 18, 150, 18);
            label.gameObject.AddComponent<Outline>().effectColor = new Color(0.1f, 0.05f, 0.02f, 0.95f);

            var hpBack = UIKit.Panel("HpBar", v.root, new Color(0.12f, 0.06f, 0.03f, 0.9f));
            Place(hpBack.rectTransform, 0, top + 6, BarWidth + 4, 12);
            var hp = UIKit.Panel("Fill", hpBack.transform, s.Side == Side.Player ? new Color32(0x6c, 0xd0, 0x4a, 0xff) : new Color32(0xe0, 0x4a, 0x36, 0xff));
            v.hpFill = Fill(hp.rectTransform);
            v.hpText = UIKit.Label("Hp", hpBack.transform, "", 10, Color.white);
            UIKit.Stretch(v.hpText.rectTransform);
            v.hpText.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.8f);

            var rageBack = UIKit.Panel("RageBar", v.root, new Color(0.12f, 0.06f, 0.03f, 0.9f));
            Place(rageBack.rectTransform, 0, top, BarWidth + 4, 6);
            var rage = UIKit.Panel("Fill", rageBack.transform, new Color32(0xff, 0xc8, 0x3a, 0xff));
            v.rageFill = Fill(rage.rectTransform);

            v.statusRow = UIKit.Node("Status", v.root);
            Place(v.statusRow, 0, top + 36, 140, 24);
            var layout = v.statusRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = 2;
            layout.childControlWidth = layout.childControlHeight = false;

            v.SetHp(s.hp, s.hp);
            v.SetRage(0);
            return v;
        }

        static void Place(RectTransform rt, float x, float yFromFoot, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(x, yFromFoot);
        }

        static RectTransform Fill(RectTransform rt)
        {
            rt.anchorMin = new Vector2(0, 0);
            rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 0.5f);
            rt.offsetMin = new Vector2(2, 2);
            rt.offsetMax = new Vector2(2, -2);
            rt.sizeDelta = new Vector2(BarWidth, rt.sizeDelta.y);
            return rt;
        }

        public void SetHp(int hp, int max)
        {
            float k = max > 0 ? Mathf.Clamp01(hp / (float)max) : 0;
            hpFill.sizeDelta = new Vector2(BarWidth * k, hpFill.sizeDelta.y);
            hpText.text = hp > 0 ? Format(hp) : "";
        }

        public void SetRage(int rage)
        {
            rageFill.sizeDelta = new Vector2(BarWidth * Mathf.Clamp01(rage / (float)BattleRules.RageMax), rageFill.sizeDelta.y);
        }

        public void AddStatus(string st)
        {
            if (icons.ContainsKey(st)) return;
            string path = st switch
            {
                "atkUp" => "UI2/st-atkup",
                "defUp" => "UI2/st-defup",
                "spdUp" => "UI2/st-spdup",
                "poison" => "UI2/st-poison",
                "silence" => "UI2/st-silence",
                _ => "UI2/st-empty"
            };
            var img = UIKit.Panel(st, statusRow, Color.white);
            img.sprite = GameAssets.GetSprite(path);
            img.rectTransform.sizeDelta = new Vector2(22, 22);
            if (st == "stun")
            {
                img.color = new Color(1f, 0.85f, 0.3f);
                var t = UIKit.Label("T", img.transform, "Ch", 10, ScreenKit.Ink);
                UIKit.Stretch(t.rectTransform);
                t.fontStyle = FontStyle.Bold;
            }
            icons[st] = img.gameObject;
        }

        public void RemoveStatus(string st)
        {
            if (icons.TryGetValue(st, out var go))
            {
                Object.Destroy(go);
                icons.Remove(st);
            }
        }

        public void ClearStatus()
        {
            foreach (var go in icons.Values) Object.Destroy(go);
            icons.Clear();
        }

        public void SetDead()
        {
            dead = true;
            ClearStatus();
            foreach (var g in tint) g.color = new Color(0.45f, 0.42f, 0.4f, 1f);
            group.alpha = 0.35f;
        }

        static string Format(int n) => n.ToString("N0", System.Globalization.CultureInfo.InvariantCulture).Replace(',', '.');
    }
}
