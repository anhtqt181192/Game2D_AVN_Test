using System.Collections.Generic;
using System.Linq;
using CuuCung.Battle;
using CuuCung.Data;

namespace CuuCung.Systems
{
    /// <summary>Tướng sở hữu, nâng cấp tướng, binh chủng và đội hình chủ công (lưới 3x3, tối đa 5 đạo quân).</summary>
    public static class Roster
    {
        static PlayerSave S => GameState.Save;
        static GameConfig Cfg => GameState.Config;

        // ---------- Tướng ----------
        public static IReadOnlyList<OwnedGeneral> Owned => S.generals;
        public static OwnedGeneral Get(string id) => S.generals.Find(g => g.id == id);
        public static bool Has(string id) => Get(id) != null;

        /// <summary>Nhận tướng mới; trùng thì +1 sao, đầy sao thì đổi thành Binh Phù. Trả về câu mô tả.</summary>
        public static string Grant(string generalId)
        {
            var def = Cfg.General(generalId);
            if (def == null) return "";
            var g = Get(generalId);
            if (g == null)
            {
                S.generals.Add(new OwnedGeneral { id = generalId, level = 1, stars = 1 });
                TryAutoPlace(generalId);
                return $"Tướng mới: {def.displayName}!";
            }
            if (g.stars < Cfg.recruit.maxStars)
            {
                g.stars++;
                return $"{def.displayName} lên {g.stars} sao!";
            }
            Inventory.Add("troop_token", Cfg.recruit.duplicateAtMaxTokens);
            return $"{def.displayName} đã đủ sao, đổi thành {Cfg.recruit.duplicateAtMaxTokens} Binh Phù.";
        }

        public static long LevelUpCost(OwnedGeneral g) => Cfg.upgrade.generalGoldBase + (long)Cfg.upgrade.generalGoldPerLevel * g.level;

        public static string LevelUp(string generalId)
        {
            var g = Get(generalId);
            var def = Cfg.General(generalId);
            if (g == null || def == null) return "Chưa sở hữu tướng này.";
            if (g.level >= PlayerProgress.Level) return $"{def.displayName} đã bằng cấp Chủ Công (Lv.{PlayerProgress.Level}).";
            long cost = LevelUpCost(g);
            if (!Economy.TrySpend(Currency.Gold, cost)) return $"Cần {GameState.Format(cost)} Vàng để nâng {def.displayName}.";
            g.level++;
            Daily.Progress("upgradeGeneral");
            GameState.Commit();
            return $"{def.displayName} lên Lv.{g.level} (−{GameState.Format(cost)} Vàng).";
        }

        /// <summary>Nâng tướng yếu nhất trong đội hình (nút Nâng Cấp trên Trang chủ).</summary>
        public static string LevelUpWeakest()
        {
            var team = S.formation.Select(f => Get(f.generalId)).Where(g => g != null).ToList();
            if (team.Count == 0) team = S.generals.ToList();
            var target = team.Where(g => g.level < PlayerProgress.Level).OrderBy(g => g.level).ThenBy(PlayerProgress.GeneralPower).FirstOrDefault();
            if (target == null) return "Mọi tướng đã bằng cấp Chủ Công. Hãy Vượt Ải để lên cấp!";
            return LevelUp(target.id);
        }

        public static string AssignTroop(string generalId, TroopType troop)
        {
            var g = Get(generalId);
            var def = Cfg.General(generalId);
            if (g == null || def == null) return "Chưa sở hữu tướng này.";
            g.troop = troop.ToString();
            GameState.Commit();
            return $"{def.displayName} chỉ huy {TroopInfo.DisplayName(troop)}.";
        }

        // ---------- Binh chủng ----------
        public static int TroopLevelOf(TroopType t)
        {
            var row = S.troops.Find(x => x.troop == t.ToString());
            return row != null ? row.level : 1;
        }

        public static long TroopGoldCost(int level) => Cfg.upgrade.troopGoldBase + (long)Cfg.upgrade.troopGoldPerLevel * level;
        public static int TroopTokenCost(int level) => Cfg.upgrade.troopTokenBase + Cfg.upgrade.troopTokenPerLevel * level;

        public static string UpgradeTroop(TroopType t)
        {
            var row = S.troops.Find(x => x.troop == t.ToString());
            if (row == null) S.troops.Add(row = new TroopLevel { troop = t.ToString(), level = 1 });
            string name = TroopInfo.DisplayName(t);
            if (row.level >= Cfg.upgrade.troopMaxLevel) return $"{name} đã đạt cấp tối đa.";
            long gold = TroopGoldCost(row.level);
            int tokens = TroopTokenCost(row.level);
            if (!Economy.Has(Currency.Gold, gold) || Inventory.Count("troop_token") < tokens)
                return $"Nâng {name} cần {GameState.Format(gold)} Vàng và {tokens} Binh Phù.";
            Economy.TrySpend(Currency.Gold, gold);
            Inventory.TryRemove("troop_token", tokens);
            row.level++;
            Daily.Progress("upgradeTroop");
            GameState.Commit();
            return $"{name} lên cấp {row.level} (−{GameState.Format(gold)} Vàng, −{tokens} Binh Phù).";
        }

        /// <summary>Nâng binh chủng thấp nhất đang được dùng trong đội hình (nút Binh Chủng trên Trang chủ).</summary>
        public static string UpgradeWeakestTroop()
        {
            var used = S.formation.Select(f => Get(f.generalId)).Where(g => g != null)
                .Select(g => g.Troop(Cfg.General(g.id))).Distinct().ToList();
            if (used.Count == 0) used = System.Enum.GetValues(typeof(TroopType)).Cast<TroopType>().ToList();
            var t = used.OrderBy(TroopLevelOf).First();
            return UpgradeTroop(t);
        }

        public static string TroopSummary()
        {
            var parts = System.Enum.GetValues(typeof(TroopType)).Cast<TroopType>()
                .Select(t => $"{TroopInfo.DisplayName(t)} {TroopLevelOf(t)}");
            return string.Join(" · ", parts);
        }

        // ---------- Đội hình ----------
        public static int FormationCount => S.formation.Count;

        public static bool InFormation(string generalId) => S.formation.Any(f => f.generalId == generalId);

        public static string Place(string generalId, int row, int col)
        {
            if (!Has(generalId)) return "Chưa sở hữu tướng này.";
            if (!Formation.InBounds(row, col)) return "Ô không hợp lệ.";
            var occupant = S.formation.Find(f => f.row == row && f.col == col);
            var current = S.formation.Find(f => f.generalId == generalId);
            if (current == null && occupant == null && S.formation.Count >= Formation.MaxSquads)
                return $"Đội hình tối đa {Formation.MaxSquads} đạo quân.";
            if (occupant != null && current != null) { occupant.row = current.row; occupant.col = current.col; }
            else if (occupant != null) S.formation.Remove(occupant);
            if (current == null) S.formation.Add(current = new FormationSlot { generalId = generalId });
            current.row = row;
            current.col = col;
            GameState.Commit();
            return "Đã xếp đội hình.";
        }

        public static void Remove(string generalId)
        {
            S.formation.RemoveAll(f => f.generalId == generalId);
            GameState.Commit();
        }

        /// <summary>Đưa tướng mới vào ô trống đầu tiên nếu đội hình còn chỗ.</summary>
        static void TryAutoPlace(string generalId)
        {
            if (S.formation.Count >= Formation.MaxSquads || InFormation(generalId)) return;
            for (int r = 0; r < Formation.Size; r++)
            for (int c = 0; c < Formation.Size; c++)
                if (!S.formation.Any(f => f.row == r && f.col == c))
                {
                    S.formation.Add(new FormationSlot { generalId = generalId, row = r, col = c });
                    return;
                }
        }

        /// <summary>
        /// Tự xếp đội hình: lấy tối đa 5 tướng mạnh nhất; Bộ, Thương, Kỵ đứng hàng trước, Cung và Mưu đứng hàng sau.
        /// </summary>
        public static string AutoArrange()
        {
            if (S.generals.Count == 0) return "Chưa có tướng nào.";
            int Rank(OwnedGeneral g) => g.Troop(Cfg.General(g.id)) switch
            {
                TroopType.BoBinh => 0, TroopType.ThuongBinh => 1, TroopType.KyBinh => 2, TroopType.CungBinh => 3, _ => 4
            };
            var best = S.generals.Where(g => Cfg.General(g.id) != null)
                .OrderByDescending(PlayerProgress.GeneralPower).Take(Formation.MaxSquads)
                .OrderBy(Rank).ThenByDescending(PlayerProgress.GeneralPower).ToList();
            int[] front = { 1, 0, 2, 4, 3, 5, 7, 6, 8 };
            int[] back = { 7, 6, 8, 4, 3, 5, 1, 0, 2 };
            var used = new HashSet<int>();
            S.formation.Clear();
            foreach (var g in best)
            {
                int cell = (Rank(g) <= 2 ? front : back).First(c => !used.Contains(c));
                used.Add(cell);
                S.formation.Add(new FormationSlot { generalId = g.id, row = cell / 3, col = cell % 3 });
            }
            GameState.Commit();
            return $"Đã tự xếp {best.Count} đạo quân. Lực chiến {GameState.Format(PlayerProgress.Power)}.";
        }

        // ---------- Đội hình lưu sẵn (3 bộ) ----------
        public static int ActivePreset => S.activePreset;
        public static int PresetCount => PlayerSave.PresetCount;

        static List<FormationSlot> Copy(List<FormationSlot> src) =>
            src.Select(f => new FormationSlot { generalId = f.generalId, row = f.row, col = f.col }).ToList();

        /// <summary>Lưu đội hình đang xếp vào bộ đang chọn.</summary>
        public static string SavePreset()
        {
            S.presets[S.activePreset].slots = Copy(S.formation);
            GameState.Commit();
            return $"Đã lưu Đội hình {S.activePreset + 1} ({S.formation.Count}/{Formation.MaxSquads} đạo quân).";
        }

        /// <summary>Đổi sang bộ đội hình khác (bộ đang xếp được giữ lại vào ô của nó).</summary>
        public static void SwitchPreset(int index)
        {
            index = ((index % PresetCount) + PresetCount) % PresetCount;
            if (index == S.activePreset) return;
            S.presets[S.activePreset].slots = Copy(S.formation);
            S.activePreset = index;
            S.formation = Copy(S.presets[index].slots).Where(f => Has(f.generalId)).ToList();
            GameState.Commit();
        }

        public static void ClearFormation()
        {
            S.formation.Clear();
            GameState.Commit();
        }

        /// <summary>Chuyển đội hình lưu thành <see cref="Formation"/> cho màn chiến đấu.</summary>
        public static Formation BuildFormation()
        {
            var f = new Formation();
            foreach (var slot in S.formation)
            {
                var g = Get(slot.generalId);
                var def = Cfg.General(slot.generalId);
                if (g == null || def == null) continue;
                f.Place(slot.row, slot.col, new Squad(g.id, g.Troop(def)));
            }
            return f;
        }

        public static string Summary()
        {
            var strongest = S.generals.OrderByDescending(PlayerProgress.GeneralPower).FirstOrDefault();
            string best = strongest != null ? $", mạnh nhất {Cfg.General(strongest.id)?.displayName} Lv.{strongest.level} {strongest.stars} sao" : "";
            return $"Tướng: {S.generals.Count}/{Cfg.generals.Length}, đội hình {S.formation.Count}/{Formation.MaxSquads}{best}.";
        }
    }
}
