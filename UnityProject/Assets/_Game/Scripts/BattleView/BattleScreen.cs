using System.Collections;
using System.Collections.Generic;
using System.Linq;
using CuuCung.Battle;
using CuuCung.Core;
using CuuCung.Data;
using CuuCung.Home;
using CuuCung.Systems;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CuuCung.BattleView
{
    /// <summary>
    /// Màn chiến đấu: phát lại các <see cref="BattleEvent"/> do <see cref="BattleSimulator"/> tạo ra
    /// (tướng lao lên đánh, số sát thương bay lên, chữ Bạo Kích/Khắc Chế/Né Tránh, kỹ năng Nộ theo vùng, trạng thái),
    /// nhật ký chiến trận, x1/x2, tạm dừng, bỏ qua, và bảng Chiến Báo cuối trận.
    /// Kết quả trận đã được tính và ghi sổ trước khi vào màn này.
    /// </summary>
    public class BattleScreen : MonoBehaviour
    {
        public const string CanvasName = "BattleCanvas";

        // Vị trí chân của đạo quân theo ô (row 0 = hàng trước, gần giữa sân), toạ độ khung 1344x756.
        // [col, row] — col 0 = dải trên, 2 = dải dưới.
        static readonly Vector2[,] PlayerFeet =
        {
            { new Vector2(528, 392), new Vector2(398, 392), new Vector2(270, 392) },
            { new Vector2(512, 492), new Vector2(362, 492), new Vector2(212, 492) },
            { new Vector2(494, 604), new Vector2(318, 604), new Vector2(142, 604) },
        };
        static readonly Vector2[,] EnemyFeet =
        {
            { new Vector2(814, 392), new Vector2(944, 392), new Vector2(1074, 392) },
            { new Vector2(832, 492), new Vector2(982, 492), new Vector2(1132, 492) },
            { new Vector2(852, 604), new Vector2(1028, 604), new Vector2(1204, 604) },
        };

        public static Vector2 FootOf(Side side, int row, int col)
        {
            var p = side == Side.Player ? PlayerFeet[col, row] : EnemyFeet[col, row];
            return new Vector2(p.x, -p.y);
        }

        RectTransform stage, unitLayer, fxLayer, overlay;
        Text roundLabel, logText, titleLabel;
        Button speedButton, pauseButton, skipButton;
        ToastView toast;
        readonly List<UnitView> views = new List<UnitView>();
        readonly List<string> log = new List<string>();

        BattleResult result;
        BattleReport report;
        bool replay;
        int speed = 1;
        bool paused, skipping, finished;
        Coroutine playRoutine;

        void Awake()
        {
            stage = ScreenKit.BuildRoot(transform, CanvasName, "Battle/field");
            speed = Mathf.Clamp(GameState.Save.settings.battleSpeed, 1, 2);
            Load();
            BuildHud();
            Play();
        }

        void Load()
        {
            result = BattleLaunch.Result;
            report = BattleLaunch.Report;
            replay = BattleLaunch.IsReplay;
            if (result == null)
            {
                // Mở thẳng scene Battle trong Editor: đánh thử ải hiện tại, không trừ Lương Thảo, không nhận thưởng
                var st = Campaign.Current;
                if (st != null)
                {
                    result = BattleSimulator.Run(Battles.ForStage(st), Battles.NewSeed(), GameState.Config);
                    result.setup.title += " (trận thử)";
                }
                replay = true;
            }
        }

        // ---------- Dựng giao diện ----------

        void BuildHud()
        {
            var frame = ScreenKit.Box("TitleFrame", stage, ScreenKit.Sliced("UI2/frame-stagename", 40, 16, 40, 16), 452, 8, 440, 60);
            titleLabel = ScreenKit.Label("Title", frame.transform, result != null ? result.setup.title : "", 21, ScreenKit.Ink, TextAnchor.MiddleCenter, 0, 0, 440, 60, shadow: false);
            UIKit.Stretch(titleLabel.rectTransform, 40, 6, 40, 8);
            titleLabel.resizeTextForBestFit = true;
            titleLabel.resizeTextMinSize = 12;
            titleLabel.resizeTextMaxSize = 21;
            roundLabel = ScreenKit.Label("Round", stage, "", 18, ScreenKit.Gold, TextAnchor.MiddleCenter, 552, 70, 240, 26);

            if (replay)
            {
                var tag = UIKit.Panel("ReplayTag", stage, new Color(0.15f, 0.08f, 0.03f, 0.85f));
                UIKit.Place(tag.rectTransform, 16, 16, 150, 34);
                ScreenKit.Label("T", tag.transform, report != null ? "XEM LẠI" : "TRẬN THỬ", 16, ScreenKit.Gold, TextAnchor.MiddleCenter, 0, 0, 150, 34);
            }

            unitLayer = UIKit.Node("Units", stage);
            UIKit.Stretch(unitLayer);
            fxLayer = UIKit.Node("Fx", stage);
            UIKit.Stretch(fxLayer);

            // Nhật ký chiến trận (5 dòng gần nhất)
            var logBox = ScreenKit.Box("CombatLog", stage, ScreenKit.LogBox, 372, 640, 600, 108);
            logText = ScreenKit.Label("Lines", logBox.transform, "", 14, ScreenKit.Cream, TextAnchor.LowerLeft, 0, 0, 600, 108, shadow: false);
            UIKit.Stretch(logText.rectTransform, 16, 10, 16, 10);
            logText.verticalOverflow = VerticalWrapMode.Truncate;
            var logBtn = UIKit.HitArea("OpenLog", logBox.transform, 0, 0, 600, 108);
            logBtn.onClick.AddListener(ShowLog);

            speedButton = ScreenKit.TextButton("Speed", stage, "", 1000, 650, 104, 44, ToggleSpeed, 18);
            pauseButton = ScreenKit.TextButton("Pause", stage, "Tạm dừng", 1110, 650, 120, 44, TogglePause, 17);
            skipButton = ScreenKit.TextButton("Skip", stage, "Bỏ qua »", 1236, 650, 100, 44, Skip, 17);
            ScreenKit.TextButton("Log", stage, "Nhật ký", 1000, 700, 104, 44, ShowLog, 17);
            ScreenKit.TextButton("Leave", stage, "Rời trận", 1110, 700, 226, 44, () =>
            {
                // Trận thật đã tính xong kết quả nên rời trận = xem ngay kết quả; xem lại thì về thẳng màn trước
                if (replay) Leave(); else Skip();
            }, 17);
            UpdateSpeedLabel();

            overlay = UIKit.Node("Overlay", stage);
            UIKit.Stretch(overlay);
            toast = HomeScreen.BuildToast(stage);
        }

        void BuildUnits()
        {
            foreach (Transform c in unitLayer) Destroy(c.gameObject);
            views.Clear();
            if (result == null) return;
            foreach (var u in result.setup.units)
                views.Add(UnitView.Create(unitLayer, u, FootOf(u.Side, u.row, u.col)));
            // Quân ở dải trên vẽ trước để quân phía dưới đè lên
            foreach (var v in views.OrderByDescending(v => v.root.anchoredPosition.y)) v.root.SetAsLastSibling();
        }

        // ---------- Phát lại ----------

        void Play()
        {
            if (playRoutine != null) StopCoroutine(playRoutine);
            foreach (Transform c in overlay) Destroy(c.gameObject);
            foreach (Transform c in fxLayer) Destroy(c.gameObject);
            log.Clear();
            logText.text = "";
            paused = skipping = finished = false;
            ScreenKit.SetButtonText(pauseButton, "Tạm dừng");
            BuildUnits();
            if (result == null)
            {
                roundLabel.text = "Chưa có ải để đánh";
                return;
            }
            playRoutine = StartCoroutine(Run());
        }

        IEnumerator Wait(float seconds)
        {
            if (skipping) yield break;
            float t = 0;
            while (t < seconds)
            {
                if (skipping) yield break;
                if (!paused) t += Time.unscaledDeltaTime * speed;
                yield return null;
            }
        }

        IEnumerator Run()
        {
            yield return Wait(0.5f);
            BattleEventKind prev = BattleEventKind.Round;
            foreach (var e in result.events)
            {
                if (!string.IsNullOrEmpty(e.text)) AddLog(e.text);
                if (skipping) { ApplyInstant(e); continue; }
                yield return Show(e, prev);
                prev = e.kind;
            }
            finished = true;
            yield return Wait(0.6f);
            ShowResult();
        }

        UnitView V(int i) => i >= 0 && i < views.Count ? views[i] : null;

        void ApplyInstant(BattleEvent e)
        {
            var t = V(e.target);
            var a = V(e.actor);
            switch (e.kind)
            {
                case BattleEventKind.Round: roundLabel.text = $"Hiệp {e.value}/{GameState.Config.battle.maxRounds}"; break;
                case BattleEventKind.Attack:
                case BattleEventKind.Skill:
                    if (a != null) a.SetRage(e.actorRage);
                    break;
                case BattleEventKind.Hit:
                case BattleEventKind.Heal:
                case BattleEventKind.Poison:
                    if (t != null) { t.SetHp(e.hp, t.setup.hp); if (e.kind == BattleEventKind.Hit) t.SetRage(e.rage); }
                    break;
                case BattleEventKind.Status: t?.AddStatus(e.status); break;
                case BattleEventKind.StatusEnd: t?.RemoveStatus(e.status); break;
                case BattleEventKind.Death: if (t != null) { t.SetHp(0, t.setup.hp); t.SetDead(); } break;
            }
        }

        IEnumerator Show(BattleEvent e, BattleEventKind prev)
        {
            var t = V(e.target);
            var a = V(e.actor);
            switch (e.kind)
            {
                case BattleEventKind.Round:
                    ApplyInstant(e);
                    yield return Wait(0.3f);
                    break;

                case BattleEventKind.Attack:
                case BattleEventKind.Riposte:
                    if (a != null) a.SetRage(e.actorRage >= 0 ? e.actorRage : 0);
                    if (a != null && t != null) yield return Lunge(a, t, 0.5f);
                    break;

                case BattleEventKind.Skill:
                    ApplyInstant(e);
                    if (a != null)
                    {
                        FloatSprite("UI2/ft-rage", a.HeadPosition + new Vector2(0, 10), 0.75f);
                        SkillBanner(a.setup.name, e.status, a.setup.Side);
                        HighlightCells(e);
                        if (t != null) StartCoroutine(Lunge(a, t, 0.35f));
                    }
                    yield return Wait(0.75f);
                    break;

                case BattleEventKind.Hit:
                    if (t == null) break;
                    ApplyInstant(e);
                    Shake(t);
                    FloatNumber(t, "-" + Fmt(e.value), e.crit ? new Color(1f, 0.85f, 0.25f) : Color.white, e.crit ? 34 : 26);
                    if (e.crit) FloatSprite("UI2/ft-crit", t.HeadPosition + new Vector2(0, 26), 0.55f);
                    else if (e.counter) FloatSprite("UI2/ft-counter", t.HeadPosition + new Vector2(0, 26), 0.55f);
                    yield return Wait(prev == BattleEventKind.Hit || prev == BattleEventKind.Skill || prev == BattleEventKind.Status ? 0.16f : 0.32f);
                    break;

                case BattleEventKind.Dodge:
                    if (t != null)
                    {
                        FloatSprite("UI2/ft-dodge", t.HeadPosition + new Vector2(0, 20), 0.55f);
                        yield return Sidestep(t);
                    }
                    yield return Wait(0.2f);
                    break;

                case BattleEventKind.Heal:
                    if (t == null) break;
                    ApplyInstant(e);
                    if (e.value > 0)
                    {
                        FloatNumber(t, "+" + Fmt(e.value), new Color(0.55f, 1f, 0.5f), 24);
                        FloatSprite("UI2/ft-heal", t.HeadPosition + new Vector2(0, 26), 0.45f);
                    }
                    yield return Wait(0.12f);
                    break;

                case BattleEventKind.Status:
                    ApplyInstant(e);
                    if (t != null && e.status == "stun") FloatSprite("UI2/ft-stun", t.HeadPosition + new Vector2(0, 26), 0.5f);
                    else if (t != null) FloatWord(t, BattleSimulator.StatusName(e.status), BattleSimulator.IsBuff(e.status) ? new Color(0.6f, 0.9f, 1f) : new Color(0.85f, 0.6f, 1f));
                    yield return Wait(0.12f);
                    break;

                case BattleEventKind.StatusEnd:
                    ApplyInstant(e);
                    break;

                case BattleEventKind.Stunned:
                    if (a != null)
                    {
                        FloatSprite("UI2/ft-stun", a.HeadPosition + new Vector2(0, 26), 0.55f);
                        Shake(a);
                    }
                    yield return Wait(0.45f);
                    break;

                case BattleEventKind.Poison:
                    if (t == null) break;
                    ApplyInstant(e);
                    FloatNumber(t, "-" + Fmt(e.value), new Color(0.8f, 0.5f, 1f), 24);
                    yield return Wait(0.3f);
                    break;

                case BattleEventKind.Death:
                    if (t == null) break;
                    ApplyInstant(e);
                    yield return Wait(0.35f);
                    break;

                case BattleEventKind.End:
                    roundLabel.text = e.value == 1 ? "THẮNG!" : "THUA!";
                    break;
            }
        }

        // ---------- Hiệu ứng ----------

        IEnumerator Lunge(UnitView a, UnitView t, float reach)
        {
            var from = a.home;
            var dir = t.root.anchoredPosition - from;
            var to = from + Vector2.ClampMagnitude(dir * reach, 140f);
            a.root.SetAsLastSibling();
            yield return Move(a.root, from, to, 0.13f);
            yield return Move(a.root, to, from, 0.15f);
        }

        IEnumerator Sidestep(UnitView t)
        {
            var from = t.home;
            var to = from + new Vector2(t.setup.Side == Side.Player ? -26 : 26, 8);
            yield return Move(t.root, from, to, 0.1f);
            yield return Move(t.root, to, from, 0.14f);
        }

        IEnumerator Move(RectTransform rt, Vector2 from, Vector2 to, float seconds)
        {
            float time = 0;
            while (time < seconds && !skipping)
            {
                if (!paused) time += Time.unscaledDeltaTime * speed;
                rt.anchoredPosition = Vector2.Lerp(from, to, Mathf.SmoothStep(0, 1, time / seconds));
                yield return null;
            }
            rt.anchoredPosition = to;
        }

        void Shake(UnitView v) => StartCoroutine(ShakeRoutine(v));

        IEnumerator ShakeRoutine(UnitView v)
        {
            float time = 0;
            while (time < 0.25f && !skipping)
            {
                if (!paused) time += Time.unscaledDeltaTime * speed;
                float k = 1f - time / 0.25f;
                v.body.anchoredPosition = new Vector2(Mathf.Sin(time * 90f) * 7f * k, 0);
                foreach (var g in v.tint) if (!v.dead) g.color = Color.Lerp(Color.white, new Color(1f, 0.45f, 0.4f), k * 0.8f);
                yield return null;
            }
            v.body.anchoredPosition = Vector2.zero;
            if (!v.dead) foreach (var g in v.tint) g.color = Color.white;
        }

        void FloatNumber(UnitView v, string text, Color color, int size)
        {
            var t = UIKit.Label("Num", fxLayer, text, size, color);
            t.fontStyle = FontStyle.Bold;
            var o = t.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0.25f, 0.05f, 0.02f, 0.95f);
            o.effectDistance = new Vector2(2, -2);
            var rt = t.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.sizeDelta = new Vector2(200, 44);
            var start = v.ChestPosition + new Vector2(Random.Range(-14f, 14f), 0);
            StartCoroutine(Rise(rt, t, start, 70f, 0.9f));
        }

        void FloatWord(UnitView v, string text, Color color)
        {
            var t = UIKit.Label("Word", fxLayer, text, 18, color);
            t.fontStyle = FontStyle.Bold;
            t.gameObject.AddComponent<Outline>().effectColor = new Color(0.1f, 0.05f, 0.1f, 0.95f);
            var rt = t.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.sizeDelta = new Vector2(200, 30);
            StartCoroutine(Rise(rt, t, v.HeadPosition, 40f, 0.9f));
        }

        void FloatSprite(string path, Vector2 at, float scale)
        {
            var sp = GameAssets.GetSprite(path, warn: false);
            if (sp == null) return;
            var img = UIKit.Panel("Ft", fxLayer, Color.white);
            img.sprite = sp;
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.sizeDelta = new Vector2(sp.rect.width * scale, sp.rect.height * scale);
            StartCoroutine(Rise(rt, img, at, 34f, 0.85f, pop: true));
        }

        IEnumerator Rise(RectTransform rt, Graphic g, Vector2 start, float height, float seconds, bool pop = false)
        {
            float time = 0;
            while (time < seconds)
            {
                if (skipping) break;
                if (!paused) time += Time.unscaledDeltaTime * speed;
                float k = time / seconds;
                rt.anchoredPosition = start + new Vector2(0, height * Mathf.Sqrt(k));
                if (pop) rt.localScale = Vector3.one * (k < 0.15f ? Mathf.Lerp(0.4f, 1.15f, k / 0.15f) : Mathf.Lerp(1.15f, 1f, (k - 0.15f) * 3f));
                var c = g.color;
                c.a = k < 0.7f ? 1f : 1f - (k - 0.7f) / 0.3f;
                g.color = c;
                yield return null;
            }
            if (rt != null) Destroy(rt.gameObject);
        }

        void SkillBanner(string caster, string skill, Side side)
        {
            var box = ScreenKit.Box("SkillBanner", fxLayer, ScreenKit.Sliced("UI2/dialog-story", 60, 30, 60, 30), 432, 108, 480, 86);
            var t = ScreenKit.Label("Text", box.transform,
                $"<size=15>{caster}</size>\n<b>{skill}</b>", 30, side == Side.Player ? new Color32(0x6a, 0x22, 0x10, 0xff) : new Color32(0x7a, 0x10, 0x10, 0xff),
                TextAnchor.MiddleCenter, 0, 0, 480, 86, shadow: false);
            UIKit.Stretch(t.rectTransform, 50, 8, 50, 10);
            t.lineSpacing = 0.9f;
            StartCoroutine(FadeOut(box.gameObject, 1.1f));
        }

        void HighlightCells(BattleEvent e)
        {
            if (e.cells == null) return;
            foreach (int c in e.cells)
            {
                var img = UIKit.Panel("Cell", fxLayer, e.cellsSide == Side.Player ? new Color(0.5f, 1f, 0.6f, 0.55f) : new Color(1f, 0.35f, 0.2f, 0.6f));
                img.sprite = ScreenKit.SoftDot;
                var rt = img.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
                rt.sizeDelta = new Vector2(170, 64);
                rt.anchoredPosition = FootOf(e.cellsSide, c / 3, c % 3) + new Vector2(0, 6);
                rt.SetAsFirstSibling();
                StartCoroutine(FadeOut(img.gameObject, 0.9f));
            }
        }

        IEnumerator FadeOut(GameObject go, float seconds)
        {
            var group = go.GetComponent<CanvasGroup>();
            if (group == null) group = go.AddComponent<CanvasGroup>();
            float time = 0;
            while (time < seconds && go != null)
            {
                if (skipping) break;
                if (!paused) time += Time.unscaledDeltaTime * speed;
                float k = time / seconds;
                group.alpha = k < 0.6f ? 1f : 1f - (k - 0.6f) / 0.4f;
                yield return null;
            }
            if (go != null) Destroy(go);
        }

        // ---------- Nhật ký ----------

        void AddLog(string line)
        {
            log.Add(line);
            int from = Mathf.Max(0, log.Count - 5);
            logText.text = string.Join("\n", log.Skip(from));
        }

        void ShowLog()
        {
            var lines = finished || result == null ? log.ToList() : log.ToList();
            var dim = ScreenKit.Dim("LogPanel", overlay);
            var box = ScreenKit.Box("Box", dim.transform, ScreenKit.DarkBox, 0, 0, 760, 600);
            var rt = box.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            ScreenKit.Label("Title", box.transform, "NHẬT KÝ CHIẾN TRẬN", 24, ScreenKit.Gold, TextAnchor.MiddleCenter, 0, 14, 760, 36);
            var scroll = ScrollList(box.transform, 24, 60, 712, 470);
            // Gom theo hiệp để mỗi khối chữ không quá dài
            var block = new List<string>();
            void Flush()
            {
                if (block.Count == 0) return;
                var t = UIKit.Label("Lines", scroll, string.Join("\n", block), 15, ScreenKit.Cream, TextAnchor.UpperLeft);
                t.supportRichText = true;
                t.gameObject.AddComponent<LayoutElement>();
                block.Clear();
            }
            foreach (var l in lines)
            {
                if (l.StartsWith("<b>— Hiệp")) Flush();
                block.Add(l);
            }
            Flush();
            if (lines.Count == 0) UIKit.Label("Empty", scroll, "Chưa có diễn biến.", 16, ScreenKit.Cream);
            ScreenKit.TextButton("Close", box.transform, "Đóng", 300, 540, 160, 46, () => Destroy(dim.gameObject), 18);
            bool wasPaused = paused;
            paused = true;
            dim.gameObject.AddComponent<OnDestroyHook>().action = () => { if (!wasPaused) paused = false; };
        }

        /// <summary>Khung cuộn dọc; trả về Content để thêm phần tử.</summary>
        public static RectTransform ScrollList(Transform parent, float x, float y, float w, float h)
        {
            var view = UIKit.Panel("Scroll", parent, new Color(0, 0, 0, 0.25f), raycast: true);
            UIKit.Place(view.rectTransform, x, y, w, h);
            view.gameObject.AddComponent<RectMask2D>();
            var content = UIKit.Node("Content", view.transform);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = new Vector2(10, 0);
            content.offsetMax = new Vector2(-10, 0);
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 6;
            layout.padding = new RectOffset(0, 0, 8, 8);
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandHeight = false;
            var fit = content.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var sr = view.gameObject.AddComponent<ScrollRect>();
            sr.content = content;
            sr.horizontal = false;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 30;
            return content;
        }

        // ---------- Điều khiển ----------

        void ToggleSpeed()
        {
            speed = speed >= 2 ? 1 : 2;
            GameState.Save.settings.battleSpeed = speed;
            GameState.Commit();
            UpdateSpeedLabel();
        }

        void UpdateSpeedLabel() => ScreenKit.SetButtonText(speedButton, $"Tốc độ x{speed}");

        void TogglePause()
        {
            if (finished) return;
            paused = !paused;
            ScreenKit.SetButtonText(pauseButton, paused ? "Tiếp tục" : "Tạm dừng");
        }

        void Skip()
        {
            if (finished) return;
            paused = false;
            skipping = true;
        }

        // ---------- Chiến báo cuối trận ----------

        void ShowResult()
        {
            var dim = ScreenKit.Dim("Result", overlay, 0.6f);
            var box = ScreenKit.Box("Panel", dim.transform, ScreenKit.Parchment, 0, 0, 820, 620);
            var rt = box.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0, -6);

            bool won = result.won;
            var title = ScreenKit.Label("Outcome", box.transform, won ? "THẮNG LỢI" : "THẤT BẠI", 46,
                won ? new Color32(0xc2, 0x7a, 0x14, 0xff) : new Color32(0xa8, 0x24, 0x18, 0xff), TextAnchor.MiddleCenter, 0, 20, 820, 58, shadow: false);
            title.fontStyle = FontStyle.Bold;
            title.gameObject.AddComponent<Outline>().effectColor = new Color(1f, 0.95f, 0.8f, 0.9f);
            string sub = result.setup.title + $" · {result.rounds} hiệp";
            if (report != null && replay) sub += $" · {BattleReports.When(report)}";
            ScreenKit.Label("Sub", box.transform, sub, 17, ScreenKit.Ink, TextAnchor.MiddleCenter, 0, 76, 820, 24, shadow: false);

            for (int i = 0; i < 3; i++)
            {
                var star = ScreenKit.PictureCentered("Star" + i, box.transform, "Campaign/star", 350 + i * 60, 128, i == 1 ? 60 : 50);
                if (i >= result.stars) star.color = new Color(0.25f, 0.2f, 0.15f, 0.35f);
            }
            string starNote = won ? (result.stars == 3 ? "Không mất tướng nào" : $"Mất {result.playerDeaths} tướng") : "Thua: hoàn một nửa Lương Thảo";
            ScreenKit.Label("StarNote", box.transform, starNote, 14, ScreenKit.Ink, TextAnchor.MiddleCenter, 0, 156, 820, 20, shadow: false);

            string rewards = report != null ? report.rewards : "";
            if (!string.IsNullOrEmpty(rewards))
            {
                var rw = ScreenKit.Box("Rewards", box.transform, ScreenKit.Sliced("UI2/frame-reward", 40, 30, 40, 30), 110, 178, 600, 52);
                var rt2 = ScreenKit.Label("Text", rw.transform, (replay ? "Đã nhận: " : "Phần thưởng: ") + rewards, 17, ScreenKit.Ink, TextAnchor.MiddleCenter, 0, 0, 600, 52, shadow: false);
                UIKit.Stretch(rt2.rectTransform, 40, 6, 40, 8);
                rt2.resizeTextForBestFit = true;
                rt2.resizeTextMinSize = 11;
                rt2.resizeTextMaxSize = 17;
            }

            // Bảng thống kê
            float y = 240;
            string[] heads = { "Tướng", "Sát thương", "Chịu đòn", "Hồi máu", "Hạ gục", "Nộ" };
            float[] colX = { 60, 300, 420, 530, 630, 710 };
            float[] colW = { 230, 110, 100, 90, 70, 60 };
            for (int c = 0; c < heads.Length; c++)
                ScreenKit.Label("H" + c, box.transform, $"<b>{heads[c]}</b>", 15, new Color32(0x6a, 0x3a, 0x14, 0xff),
                    c == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight, colX[c], y, colW[c], 22, shadow: false);
            y += 26;
            var line = UIKit.Panel("Line", box.transform, new Color(0.45f, 0.28f, 0.12f, 0.6f));
            UIKit.Place(line.rectTransform, 56, y - 3, 714, 2);

            var order = Enumerable.Range(0, result.setup.units.Count)
                .OrderBy(i => result.setup.units[i].side).ThenByDescending(i => result.tally[i].damageDealt).ToList();
            float rowH = Mathf.Min(26f, 250f / Mathf.Max(1, order.Count));
            foreach (int i in order)
            {
                var u = result.setup.units[i];
                var t = result.tally[i];
                bool enemy = u.Side == Side.Enemy;
                Color col = enemy ? new Color32(0x8a, 0x2a, 0x1c, 0xff) : new Color32(0x24, 0x52, 0x1a, 0xff);
                if (!t.alive) col = Color.Lerp(col, new Color(0.5f, 0.45f, 0.4f), 0.55f);
                string name = (enemy ? "Địch · " : "") + u.name + (i == result.mvp ? "  <color=#c27a14><b>MVP</b></color>" : "") + (t.alive ? "" : " <size=12>(tử trận)</size>");
                string[] cells = { name, Fmt(t.damageDealt), Fmt(t.damageTaken), Fmt(t.healing), t.kills.ToString(), t.skills.ToString() };
                for (int c = 0; c < cells.Length; c++)
                    ScreenKit.Label("C" + c, box.transform, cells[c], 15, col,
                        c == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight, colX[c], y, colW[c], rowH, shadow: false);
                y += rowH;
            }

            float by = 548;
            ScreenKit.TextButton("Replay", box.transform, "Xem lại", 120, by, 170, 50, Play, 19);
            ScreenKit.TextButton("Log", box.transform, "Nhật ký", 325, by, 170, 50, ShowLog, 19);
            ScreenKit.TextButton("Back", box.transform, "Về bản đồ", 530, by, 170, 50, Leave, 19);

            if (!replay && report != null && won && Campaign.ChapterCount > 0)
                toast.Show($"Chiến báo đã lưu. MVP: {result.MvpName}");
        }

        void Leave()
        {
            string scene = BattleLaunch.ReturnScene;
            if (string.IsNullOrEmpty(scene) || !Application.CanStreamedLevelBeLoaded(scene)) scene = BattleLaunch.HomeScene;
            BattleLaunch.Set(null, null, false, BattleLaunch.CampaignScene);
            SceneManager.LoadScene(scene);
        }

        static string Fmt(int n) => GameState.Format(n);
    }

    /// <summary>Gọi một hàm khi GameObject bị huỷ (đóng bảng bật lên).</summary>
    public class OnDestroyHook : MonoBehaviour
    {
        public System.Action action;
        void OnDestroy() => action?.Invoke();
    }
}
