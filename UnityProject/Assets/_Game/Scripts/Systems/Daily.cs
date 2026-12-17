using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CuuCung.Data;

namespace CuuCung.Systems
{
    /// <summary>Qua ngày mới, quà Phúc Lợi theo chuỗi ngày, và 8 nhiệm vụ hằng ngày.</summary>
    public static class Daily
    {
        static PlayerSave S => GameState.Save;
        static GameConfig Cfg => GameState.Config;

        /// <summary>Nếu đã sang ngày mới thì làm mới nhiệm vụ, lượt Diễn Võ, Phụ Bản. Trả về true nếu có thay đổi.</summary>
        public static bool EnsureToday(PlayerSave s)
        {
            string today = GameState.TodayKey;
            if (s.daily.dateKey == today) return false;

            s.daily.dateKey = today;
            s.daily.giftClaimed = false;
            s.daily.arenaTicketsUsed = 0;
            s.daily.dungeonRunsUsed = 0;
            s.daily.quests = Cfg.dailyQuests.Select(q => new QuestProgress { questId = q.id }).ToList();
            AddProgress(s, "login", 1);
            return true;
        }

        // ---------- Phúc Lợi ----------
        public static bool GiftAvailable => !S.daily.giftClaimed && Cfg.dailyGifts.Length > 0;

        public static string ClaimGift()
        {
            if (!GiftAvailable) return "Hôm nay đã nhận quà Phúc Lợi. Mai quay lại nhé!";
            string yesterday = GameState.Now.AddDays(-1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            S.daily.giftStreak = S.daily.lastGiftDate == yesterday ? S.daily.giftStreak + 1 : 1;
            S.daily.lastGiftDate = GameState.TodayKey;
            S.daily.giftClaimed = true;

            int day = (S.daily.giftStreak - 1) % Cfg.dailyGifts.Length + 1;
            var gift = Array.Find(Cfg.dailyGifts, g => g.day == day) ?? Cfg.dailyGifts[0];
            Rewards.Grant(gift.rewards);
            Progress("claimGift");
            GameState.Commit();
            return $"Phúc Lợi ngày {day}: {Rewards.Describe(gift.rewards)}";
        }

        // ---------- Nhiệm vụ ----------
        static void AddProgress(PlayerSave s, string type, int amount)
        {
            foreach (var q in Cfg.dailyQuests)
            {
                if (q.type != type) continue;
                var row = s.daily.quests.Find(x => x.questId == q.id);
                if (row == null) s.daily.quests.Add(row = new QuestProgress { questId = q.id });
                row.progress = Math.Min(q.target, row.progress + amount);
            }
        }

        /// <summary>Ghi tiến độ nhiệm vụ theo loại (sortie, recruit, ...). Không tự lưu.</summary>
        public static void Progress(string type, int amount = 1) => AddProgress(S, type, amount);

        public static int Total => Cfg.dailyQuests.Length;

        public static int Completed => Cfg.dailyQuests.Count(q => ProgressOf(q.id) >= q.target);

        public static int Claimable => Cfg.dailyQuests.Count(q =>
        {
            var row = S.daily.quests.Find(x => x.questId == q.id);
            return row != null && !row.claimed && row.progress >= q.target;
        });

        public static int ProgressOf(string questId)
        {
            var row = S.daily.quests.Find(x => x.questId == questId);
            return row != null ? row.progress : 0;
        }

        /// <summary>Nhận thưởng mọi nhiệm vụ đã xong.</summary>
        public static string ClaimAll()
        {
            var got = new List<Reward>();
            foreach (var q in Cfg.dailyQuests)
            {
                var row = S.daily.quests.Find(x => x.questId == q.id);
                if (row == null || row.claimed || row.progress < q.target) continue;
                row.claimed = true;
                Rewards.Grant(q.reward);
                got.Add(q.reward);
            }
            string head = $"Nhiệm vụ hằng ngày: {Completed}/{Total}";
            if (got.Count == 0)
            {
                var next = Cfg.dailyQuests.FirstOrDefault(q => ProgressOf(q.id) < q.target);
                return next != null ? $"{head}. Tiếp theo: {next.displayName} ({ProgressOf(next.id)}/{next.target})." : head + ". Đã nhận hết thưởng!";
            }
            GameState.Commit();
            return $"{head}. Nhận: {Rewards.Describe(got)}";
        }
    }
}
