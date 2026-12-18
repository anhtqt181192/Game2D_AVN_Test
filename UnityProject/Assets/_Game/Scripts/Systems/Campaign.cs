using System.Collections.Generic;
using System.Linq;
using CuuCung.Battle;
using CuuCung.Data;

namespace CuuCung.Systems
{
    /// <summary>
    /// Vượt Ải: chương, ải, khoá/mở, sao, và đánh ải bằng <see cref="BattleSimulator"/>.
    /// Sao: thắng không mất tướng = 3★, mất 1 tướng = 2★, mất nhiều hơn = 1★.
    /// Thua được hoàn một nửa Lương Thảo.
    /// </summary>
    public static class Campaign
    {
        static PlayerSave S => GameState.Save;
        static GameConfig Cfg => GameState.Config;

        public class Outcome
        {
            public bool ok;            // false = không vào được trận (thiếu Lương Thảo, ải khoá...)
            public string message;     // câu thông báo ngắn
            public BattleResult result;
            public BattleReport report;
            public bool firstClear;
            public int levelUps;
            public string rewards;     // "+5.200 Vàng · +800 EXP · +2 Chiêu Mộ Lệnh · +100 KNB (lần đầu)"
        }

        public static bool AllCleared => S.clearedStages >= Cfg.stages.Length;

        /// <summary>Ải đang đánh: ải đầu tiên chưa qua (hết ải thì là ải cuối để đánh lại).</summary>
        public static StageDef Current
        {
            get
            {
                if (Cfg.stages.Length == 0) return null;
                int i = System.Math.Min(S.clearedStages, Cfg.stages.Length - 1);
                return Cfg.stages[i];
            }
        }

        public static string CurrentTitle
        {
            get
            {
                var st = Current;
                return st == null ? "" : $"Ải {st.id}: {st.displayName}";
            }
        }

        public static StageDef Stage(string id) => System.Array.Find(Cfg.stages, s => s.id == id);

        public static bool IsUnlocked(StageDef st) => st != null && Cfg.StageIndex(st.id) <= S.clearedStages;
        public static bool IsCleared(StageDef st) => st != null && Cfg.StageIndex(st.id) < S.clearedStages;

        public static int StarsOf(string stageId)
        {
            var row = S.stageStars.Find(x => x.stageId == stageId);
            return row != null ? row.stars : 0;
        }

        // ---------- Chương ----------
        public static int ChapterCount => Cfg.stages.Length == 0 ? 0 : Cfg.stages.Max(s => s.chapter);
        public static List<StageDef> StagesOf(int chapter) => Cfg.stages.Where(s => s.chapter == chapter).ToList();
        public static string ChapterName(int chapter) =>
            Cfg.Chapter(chapter)?.name is string n && n.Length > 0 ? n : StagesOf(chapter).FirstOrDefault()?.chapterName ?? "";

        /// <summary>Ải cuối mỗi chương là ải BOSS (thành lớn trên bản đồ).</summary>
        public static bool IsBoss(StageDef st)
        {
            if (st == null) return false;
            var list = StagesOf(st.chapter);
            return list.Count > 0 && list[list.Count - 1].id == st.id;
        }

        public static int IndexInChapter(StageDef st) => st == null ? -1 : StagesOf(st.chapter).FindIndex(s => s.id == st.id);

        /// <summary>Tâm doanh trại của ải trên bản đồ chương (khung 1344x756); config thiếu thì xếp theo đường chéo.</summary>
        public static UnityEngine.Vector2 NodeOf(StageDef st)
        {
            int i = IndexInChapter(st);
            var ch = Cfg.Chapter(st.chapter);
            if (ch != null && i >= 0 && i < ch.nodes.Length) return new UnityEngine.Vector2(ch.nodes[i].x, ch.nodes[i].y);
            return new UnityEngine.Vector2(150 + 110 * i, 600 - 40 * i);
        }

        public static string MapOf(int chapter) => Cfg.Chapter(chapter)?.map is string m && m.Length > 0 ? m : "Campaign/map";
        public static bool ChapterUnlocked(int chapter) => StagesOf(chapter).Any(IsUnlocked);
        public static int ChapterStars(int chapter) => StagesOf(chapter).Sum(s => StarsOf(s.id));
        public static int ChapterCleared(int chapter) => StagesOf(chapter).Count(IsCleared);

        public static string RewardPreview(StageDef st)
        {
            var parts = new List<string> { $"{GameState.Format(st.gold)} Vàng", $"{st.exp} EXP" };
            if (!string.IsNullOrEmpty(st.dropItemId) && st.dropCount > 0)
                parts.Add($"{st.dropCount} {Cfg.Item(st.dropItemId)?.displayName ?? st.dropItemId}");
            return string.Join(" · ", parts);
        }

        /// <summary>Đánh ải đang tới (nút Xuất Chinh ở Trang chủ).</summary>
        public static Outcome Sortie() => Fight(Current?.id);

        /// <summary>
        /// Đánh một ải đã mở: trừ Lương Thảo, mô phỏng trận, phát thưởng, lưu sao và chiến báo.
        /// </summary>
        public static Outcome Fight(string stageId, int? seed = null)
        {
            var st = Stage(stageId);
            if (st == null) return new Outcome { message = "Chưa có ải nào trong config." };
            if (!IsUnlocked(st)) return new Outcome { message = $"Ải {st.id} chưa mở, hãy vượt ải trước đó." };
            if (Roster.FormationCount == 0) return new Outcome { message = "Đội hình trống, hãy Bố Trận trước." };
            if (!Economy.TrySpend(Currency.Food, st.foodCost))
                return new Outcome { message = $"Thiếu Lương Thảo: cần {st.foodCost}, đang có {Economy.Food}." };

            var setup = Battles.ForStage(st);
            var result = BattleSimulator.Run(setup, seed ?? Battles.NewSeed(), Cfg);
            Daily.Progress("sortie");
            var o = new Outcome { ok = true, result = result };

            if (!result.won)
            {
                int refund = st.foodCost / 2;
                Economy.Add(Currency.Food, refund);
                o.rewards = refund > 0 ? $"Hoàn {refund} Lương Thảo" : "";
                o.message = $"Thua Ải {st.id} sau {result.rounds} hiệp. Hãy nâng cấp tướng hoặc đổi đội hình.";
            }
            else
            {
                int index = Cfg.StageIndex(st.id);
                o.firstClear = index >= S.clearedStages;
                if (o.firstClear) S.clearedStages = index + 1;

                var row = S.stageStars.Find(x => x.stageId == st.id);
                if (row == null) S.stageStars.Add(row = new StageStars { stageId = st.id });
                row.stars = System.Math.Max(row.stars, result.stars);

                var parts = new List<string>();
                Economy.Add(Currency.Gold, st.gold);
                parts.Add($"+{GameState.Format(st.gold)} Vàng");
                o.levelUps = PlayerProgress.AddExp(st.exp);
                parts.Add($"+{st.exp} EXP");
                if (!string.IsNullOrEmpty(st.dropItemId) && st.dropCount > 0)
                {
                    Inventory.Add(st.dropItemId, st.dropCount);
                    parts.Add($"+{st.dropCount} {Cfg.Item(st.dropItemId)?.displayName ?? st.dropItemId}");
                }
                if (o.firstClear && st.firstClearIngot > 0)
                {
                    Economy.Add(Currency.Ingot, st.firstClearIngot);
                    parts.Add($"+{st.firstClearIngot} KNB (lần đầu)");
                }
                o.rewards = string.Join(" · ", parts);
                o.message = $"Thắng Ải {st.id} ({result.stars} sao)! {o.rewards}";
                if (o.levelUps > 0) o.message += $". Chủ Công lên Lv.{PlayerProgress.Level}!";
            }

            o.report = BattleReports.Add(result, o.rewards);
            GameState.Commit();
            return o;
        }
    }
}
