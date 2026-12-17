using System.Collections.Generic;
using System.Linq;
using CuuCung.Data;

namespace CuuCung.Systems
{
    /// <summary>Chiêu mộ tướng (quay ngẫu nhiên có bảo hiểm) và nhận tướng miễn phí một lần.</summary>
    public static class Recruit
    {
        static PlayerSave S => GameState.Save;
        static RecruitConfig Cfg => GameState.Config.recruit;

        /// <summary>Nguồn ngẫu nhiên, thay được khi viết test.</summary>
        public static System.Random Rng = new System.Random();

        public static int PullsToPity => System.Math.Max(0, Cfg.pityPulls - S.recruitPity);

        public static bool FreeGeneralAvailable => !S.freeGeneralClaimed && GameState.Config.General(Cfg.freeGeneralId) != null;

        public static string ClaimFreeGeneral()
        {
            if (!FreeGeneralAvailable) return "Đã nhận tướng miễn phí rồi.";
            S.freeGeneralClaimed = true;
            string msg = Roster.Grant(Cfg.freeGeneralId);
            GameState.Commit();
            return "Mở khóa miễn phí — " + msg;
        }

        /// <summary>Chiêu mộ 1 lần: dùng Chiêu Mộ Lệnh nếu có, không thì trừ Kim Nguyên Bảo.</summary>
        public static string Single()
        {
            bool ticket = Inventory.Count(Cfg.ticketItemId) > 0;
            if (ticket) Inventory.TryRemove(Cfg.ticketItemId, 1);
            else if (!Economy.TrySpend(Currency.Ingot, Cfg.singleCostIngot))
                return $"Cần 1 Chiêu Mộ Lệnh hoặc {Cfg.singleCostIngot} Kim Nguyên Bảo.";

            string result = Pull();
            Daily.Progress("recruit");
            GameState.Commit();
            string paid = ticket ? "−1 Chiêu Mộ Lệnh" : $"−{Cfg.singleCostIngot} KNB";
            return $"Chiêu mộ ({paid}): {result}";
        }

        public static string Ten()
        {
            if (!Economy.TrySpend(Currency.Ingot, Cfg.tenCostIngot))
                return $"Chiêu mộ 10 lần cần {GameState.Format(Cfg.tenCostIngot)} Kim Nguyên Bảo.";
            var results = new List<string>();
            for (int i = 0; i < 10; i++) results.Add(Pull());
            Daily.Progress("recruit", 10);
            GameState.Commit();
            var generals = results.Where(r => r.StartsWith("Tướng") || r.Contains("sao")).ToList();
            return generals.Count > 0 ? "Chiêu mộ 10 lần: " + string.Join(" ", generals) : "Chiêu mộ 10 lần: nhận vật phẩm.";
        }

        /// <summary>Một lượt quay, chưa trừ phí và chưa lưu.</summary>
        static string Pull()
        {
            S.recruitTotal++;
            S.recruitPity++;
            int rarity = RollRarity();
            if (rarity >= 5) S.recruitPity = 0;

            if (rarity > 0)
            {
                var pool = GameState.Config.generals.Where(g => g.rarity == rarity).ToList();
                if (pool.Count > 0) return Roster.Grant(pool[Rng.Next(pool.Count)].id);
            }

            var drops = Cfg.itemDrops;
            if (drops.Length == 0) return "Không có gì.";
            var drop = drops[Rng.Next(drops.Length)];
            Rewards.Grant(drop);
            return Rewards.Describe(drop);
        }

        /// <summary>Trả về 5/4/3 nếu ra tướng, 0 nếu ra vật phẩm. Đủ lượt bảo hiểm thì chắc chắn ra tướng 5 sao.</summary>
        static int RollRarity()
        {
            if (S.recruitPity >= Cfg.pityPulls) return 5;
            double r = Rng.NextDouble();
            if (r < Cfg.rarity5Rate) return 5;
            if (r < Cfg.rarity5Rate + Cfg.rarity4Rate) return 4;
            if (r < Cfg.rarity5Rate + Cfg.rarity4Rate + Cfg.rarity3Rate) return 3;
            return 0;
        }
    }
}
