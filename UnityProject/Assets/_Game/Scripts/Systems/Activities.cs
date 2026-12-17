using CuuCung.Data;

namespace CuuCung.Systems
{
    /// <summary>Diễn Võ Trường (đấu với đội hình người chơi khác, giả lập) và Phụ Bản Binh Pháp.</summary>
    public static class Activities
    {
        static PlayerSave S => GameState.Save;
        static ActivityConfig Cfg => GameState.Config.activities;

        public static int ArenaTicketsLeft => System.Math.Max(0, Cfg.arenaDailyTickets - S.daily.arenaTicketsUsed);
        public static int DungeonRunsLeft => System.Math.Max(0, Cfg.dungeonDailyRuns - S.daily.dungeonRunsUsed);

        static readonly string[] Rivals = { "Viên Thiệu", "Công Tôn Toản", "Lưu Biểu", "Tôn Kiên", "Mã Đằng", "Đào Khiêm" };

        public static string Arena()
        {
            if (ArenaTicketsLeft <= 0) return $"Hết lượt Diễn Võ Trường hôm nay ({Cfg.arenaDailyTickets}/{Cfg.arenaDailyTickets}).";
            S.daily.arenaTicketsUsed++;

            var rng = Recruit.Rng;
            string rival = Rivals[rng.Next(Rivals.Length)];
            int myPower = PlayerProgress.Power;
            int rivalPower = (int)(myPower * (0.85 + rng.NextDouble() * 0.3));
            double winChance = System.Math.Max(0.1, System.Math.Min(0.9, 0.5 + (myPower - rivalPower) / (double)System.Math.Max(1, myPower) * 2.0));
            bool win = rng.NextDouble() < winChance;

            Daily.Progress("arena");
            string left = $"Còn {ArenaTicketsLeft} lượt.";
            if (win)
            {
                S.arenaPoints += Cfg.arenaWinPoints;
                int climb = 10 + rng.Next(30);
                S.arenaRank = System.Math.Max(1, S.arenaRank - climb);
                Economy.Add(Currency.Gold, Cfg.arenaWinGold);
                GameState.Commit();
                return $"Diễn Võ: thắng {rival} ({GameState.Format(rivalPower)})! Hạng {S.arenaRank} (↑{climb}), +{GameState.Format(Cfg.arenaWinGold)} Vàng. {left}";
            }
            Economy.Add(Currency.Gold, Cfg.arenaLoseGold);
            GameState.Commit();
            return $"Diễn Võ: thua {rival} ({GameState.Format(rivalPower)}). +{GameState.Format(Cfg.arenaLoseGold)} Vàng. {left}";
        }

        public static string Dungeon()
        {
            if (DungeonRunsLeft <= 0) return $"Hết lượt Phụ Bản Binh Pháp hôm nay ({Cfg.dungeonDailyRuns}/{Cfg.dungeonDailyRuns}).";
            S.daily.dungeonRunsUsed++;
            Inventory.Add(Cfg.dungeonRewardItemId, Cfg.dungeonRewardCount);
            Inventory.Add("exp_book_s", Cfg.dungeonBookCount);
            Daily.Progress("dungeon");
            GameState.Commit();
            var token = GameState.Config.Item(Cfg.dungeonRewardItemId);
            return $"Phụ Bản Binh Pháp: +{Cfg.dungeonRewardCount} {token?.displayName}, +{Cfg.dungeonBookCount} Binh Thư Sơ Cấp. Còn {DungeonRunsLeft} lượt.";
        }
    }
}
