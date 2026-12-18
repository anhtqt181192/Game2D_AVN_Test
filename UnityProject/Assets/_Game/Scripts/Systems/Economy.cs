using System.Collections.Generic;
using System.Text;
using CuuCung.Data;

namespace CuuCung.Systems
{
    public enum Currency { Gold, Ingot, Food }

    /// <summary>Vàng, Kim Nguyên Bảo, Lương Thảo: cộng, trừ, hồi Lương Thảo theo thời gian, mua Lương Thảo.</summary>
    public static class Economy
    {
        static PlayerSave S => GameState.Save;
        static FoodConfig FoodCfg => GameState.Config.food;

        public static long Gold => S.gold;
        public static long Ingot => S.ingot;
        public static int Food => S.food;
        public static int FoodCap => FoodCfg.cap;

        public static string Name(Currency c) => c switch
        {
            Currency.Gold => "Vàng",
            Currency.Ingot => "Kim Nguyên Bảo",
            _ => "Lương Thảo",
        };

        public static long Get(Currency c) => c switch
        {
            Currency.Gold => S.gold,
            Currency.Ingot => S.ingot,
            _ => S.food,
        };

        public static bool Has(Currency c, long amount) => Get(c) >= amount;

        /// <summary>Trừ tài nguyên nếu đủ. Không tự lưu: gọi GameState.Commit() sau khi xong cả thao tác.</summary>
        public static bool TrySpend(Currency c, long amount)
        {
            if (amount < 0 || !Has(c, amount)) return false;
            switch (c)
            {
                case Currency.Gold: S.gold -= amount; break;
                case Currency.Ingot: S.ingot -= amount; break;
                default:
                    bool wasFull = S.food >= FoodCap;
                    S.food -= (int)amount;
                    // Vừa rời mức đầy thì bắt đầu tính hồi từ bây giờ
                    if (wasFull && S.food < FoodCap) S.foodUpdatedUnix = GameState.NowUnix;
                    break;
            }
            return true;
        }

        public static void Add(Currency c, long amount)
        {
            if (amount <= 0) return;
            switch (c)
            {
                case Currency.Gold: S.gold += amount; break;
                case Currency.Ingot: S.ingot += amount; break;
                default: S.food = (int)System.Math.Min(FoodCfg.overflowCap, S.food + amount); break;
            }
        }

        /// <summary>Hồi 1 Lương Thảo mỗi regenSeconds khi chưa đầy. Trả về true nếu có thay đổi.</summary>
        public static bool ApplyFoodRegen(PlayerSave s)
        {
            var cfg = GameState.Config.food;
            long now = GameState.NowUnix;
            if (s.food >= cfg.cap || cfg.regenSeconds <= 0)
            {
                s.foodUpdatedUnix = now;
                return false;
            }
            if (s.foodUpdatedUnix <= 0 || s.foodUpdatedUnix > now) { s.foodUpdatedUnix = now; return false; }

            long ticks = (now - s.foodUpdatedUnix) / cfg.regenSeconds;
            if (ticks <= 0) return false;
            int gain = (int)System.Math.Min(ticks, cfg.cap - s.food);
            s.food += gain;
            s.foodUpdatedUnix = s.food >= cfg.cap ? now : s.foodUpdatedUnix + ticks * cfg.regenSeconds;
            return gain > 0;
        }

        /// <summary>Số giây đến khi hồi 1 Lương Thảo tiếp theo (0 nếu đã đầy).</summary>
        public static int SecondsToNextFood()
        {
            if (S.food >= FoodCap) return 0;
            long elapsed = GameState.NowUnix - S.foodUpdatedUnix;
            return (int)System.Math.Max(0, FoodCfg.regenSeconds - elapsed % FoodCfg.regenSeconds);
        }

        /// <summary>Nút "+" của Lương Thảo: đổi Kim Nguyên Bảo lấy Lương Thảo.</summary>
        public static string BuyFood()
        {
            if (S.food >= FoodCfg.overflowCap) return "Lương Thảo đã đầy kho.";
            if (!TrySpend(Currency.Ingot, FoodCfg.buyIngotCost))
                return $"Cần {FoodCfg.buyIngotCost} Kim Nguyên Bảo để mua Lương Thảo.";
            Add(Currency.Food, FoodCfg.buyAmount);
            GameState.Commit();
            return $"Đã mua {FoodCfg.buyAmount} Lương Thảo (−{FoodCfg.buyIngotCost} Kim Nguyên Bảo).";
        }
    }

    /// <summary>Phát phần thưởng (vàng, KNB, lương thảo, exp, vật phẩm) và mô tả chúng thành chữ.</summary>
    public static class Rewards
    {
        public static void Grant(IEnumerable<Reward> rewards)
        {
            if (rewards == null) return;
            foreach (var r in rewards) Grant(r);
        }

        public static void Grant(Reward r)
        {
            if (r == null || r.amount <= 0) return;
            switch (r.type)
            {
                case "gold": Economy.Add(Currency.Gold, r.amount); break;
                case "ingot": Economy.Add(Currency.Ingot, r.amount); break;
                case "food": Economy.Add(Currency.Food, r.amount); break;
                case "exp": PlayerProgress.AddExp(r.amount); break;
                case "item": Inventory.Add(r.itemId, r.amount); break;
            }
        }

        public static string Describe(Reward r)
        {
            if (r == null) return "";
            string n = GameState.Format(r.amount);
            switch (r.type)
            {
                case "gold": return n + " Vàng";
                case "ingot": return n + " Kim Nguyên Bảo";
                case "food": return n + " Lương Thảo";
                case "exp": return n + " EXP";
                case "item":
                    var def = GameState.Config.Item(r.itemId);
                    return n + " " + (def != null ? def.displayName : r.itemId);
                default: return n + " " + r.type;
            }
        }

        public static string Describe(IEnumerable<Reward> rewards)
        {
            var sb = new StringBuilder();
            if (rewards != null)
                foreach (var r in rewards)
                {
                    if (r == null || r.amount <= 0) continue;
                    if (sb.Length > 0) sb.Append(", ");
                    sb.Append(Describe(r));
                }
            return sb.ToString();
        }
    }
}
