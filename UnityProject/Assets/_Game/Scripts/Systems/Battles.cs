using System;
using System.Collections.Generic;
using System.Linq;
using CuuCung.Battle;
using CuuCung.Data;
using UnityEngine;

namespace CuuCung.Systems
{
    /// <summary>
    /// Tạo đội hình hai bên cho một trận ải: phe ta lấy từ đội hình chủ công (chỉ số theo cấp, sao, cấp binh chủng),
    /// phe địch lấy từ "enemies" của ải trong config, hoặc tự tạo theo chương nếu bỏ trống.
    /// Chỉ số địch được co giãn để tổng Lực Chiến đúng bằng enemyPower của ải.
    /// </summary>
    public static class Battles
    {
        static GameConfig Cfg => GameState.Config;

        /// <summary>Lực chiến của một bộ chỉ số, cùng công thức với <see cref="PlayerProgress.GeneralPower"/>.</summary>
        public static float StatPower(float hp, float atk, float def, float spd)
        {
            var p = Cfg.power;
            return hp * p.hpWeight + atk * p.atkWeight + def * p.defWeight + spd * p.spdWeight;
        }

        /// <summary>Hệ số cấp × sao × cấp binh chủng (giống công thức Lực Chiến).</summary>
        public static float Multiplier(int level, int stars, int troopLevel)
        {
            var p = Cfg.power;
            return (1f + p.perGeneralLevel * (level - 1)) * (1f + p.perStar * (stars - 1)) * (1f + p.perTroopLevel * (troopLevel - 1));
        }

        public static List<UnitSetup> PlayerUnits()
        {
            var list = new List<UnitSetup>();
            foreach (var slot in GameState.Save.formation.OrderBy(f => f.row).ThenBy(f => f.col))
            {
                var g = Roster.Get(slot.generalId);
                var def = Cfg.General(slot.generalId);
                if (g == null || def == null) continue;
                var troop = g.Troop(def);
                float k = Multiplier(g.level, g.stars, Roster.TroopLevelOf(troop));
                var st = def.baseStats;
                list.Add(new UnitSetup
                {
                    side = (int)Side.Player, generalId = g.id, name = def.displayName, troop = troop.ToString(),
                    row = slot.row, col = slot.col, level = g.level, stars = g.stars,
                    hp = Mathf.RoundToInt(st.hp * k), atk = Mathf.RoundToInt(st.atk * k),
                    def = Mathf.RoundToInt(st.def * k), spd = Mathf.RoundToInt(st.spd * k)
                });
            }
            return list;
        }

        /// <summary>Vị trí đặt quân địch tự tạo, từ hàng trước ra sau.</summary>
        static readonly Vector2Int[] AutoSlots =
        {
            new Vector2Int(0, 1), new Vector2Int(0, 0), new Vector2Int(0, 2), new Vector2Int(1, 1), new Vector2Int(2, 1)
        };

        /// <summary>Đội hình địch của ải (trước khi co giãn chỉ số).</summary>
        public static List<EnemySlot> EnemySlots(StageDef stage)
        {
            if (stage.enemies != null && stage.enemies.Length > 0)
                return stage.enemies.Where(e => e != null && Cfg.General(e.generalId) != null).ToList();

            int index = Math.Max(0, Cfg.StageIndex(stage.id));
            bool boss = stage.id.EndsWith("-5");
            int count = Mathf.Clamp(2 + stage.chapter, 3, 5);
            var pool = Cfg.generals;
            var picked = new List<GeneralData>();
            for (int k = 0; picked.Count < count && k < pool.Length * 2; k++)
            {
                var g = pool[(index * 3 + k * 7) % pool.Length];
                if (!picked.Contains(g)) picked.Add(g);
            }
            // Quân đỡ đòn (Bộ, Thương, Kỵ) đứng trước, Cung và Mưu đứng sau
            int Rank(GeneralData g) => g.DefaultTroop switch
            {
                TroopType.BoBinh => 0, TroopType.ThuongBinh => 1, TroopType.KyBinh => 2, TroopType.CungBinh => 3, _ => 4
            };
            picked = picked.OrderBy(Rank).ToList();
            var slots = new List<EnemySlot>();
            for (int i = 0; i < picked.Count; i++)
                slots.Add(new EnemySlot { generalId = picked[i].id, row = AutoSlots[i].x, col = AutoSlots[i].y, weight = 1f });
            if (boss)
            {
                // Tướng mạnh nhất làm chủ ải
                var chief = slots.OrderByDescending(s => Cfg.General(s.generalId).rarity).First();
                chief.weight = 1.8f;
            }
            return slots;
        }

        public static List<UnitSetup> EnemyUnits(StageDef stage)
        {
            var slots = EnemySlots(stage);
            var list = new List<UnitSetup>();
            if (slots.Count == 0) return list;
            float totalWeight = slots.Sum(s => Mathf.Max(0.1f, s.weight));
            int index = Math.Max(0, Cfg.StageIndex(stage.id));
            int level = Mathf.Clamp(3 + index + stage.chapter * 2, 1, Cfg.playerLevel.maxLevel);
            foreach (var s in slots)
            {
                var def = Cfg.General(s.generalId);
                var troop = GeneralData.ParseEnum(s.troop, def.DefaultTroop);
                var b = def.baseStats;
                // Co giãn chỉ số để Lực Chiến của đạo quân này = phần của nó trong enemyPower
                float share = stage.enemyPower * Mathf.Max(0.1f, s.weight) / totalWeight;
                float k = share / Mathf.Max(1f, StatPower(b.hp, b.atk, b.def, b.spd));
                float hard = Mathf.Max(0.1f, Cfg.battle.enemyStatScale);
                list.Add(new UnitSetup
                {
                    side = (int)Side.Enemy, generalId = def.id, name = def.displayName, troop = troop.ToString(),
                    row = Mathf.Clamp(s.row, 0, 2), col = Mathf.Clamp(s.col, 0, 2),
                    level = level, stars = Mathf.Clamp(1 + stage.chapter / 2 + (s.weight > 1.2f ? 1 : 0), 1, 6),
                    hp = Mathf.RoundToInt(b.hp * k * hard), atk = Mathf.RoundToInt(b.atk * k * hard),
                    def = Mathf.RoundToInt(b.def * k * hard), spd = Mathf.RoundToInt(b.spd * k)
                });
            }
            // Hai quân cùng một ô: dời sang ô trống
            var used = new HashSet<int>();
            foreach (var u in list)
            {
                int cell = u.row * 3 + u.col;
                if (used.Contains(cell)) cell = Enumerable.Range(0, 9).First(c => !used.Contains(c));
                used.Add(cell);
                u.row = cell / 3; u.col = cell % 3;
            }
            return list;
        }

        public static BattleSetup ForStage(StageDef stage)
        {
            var setup = new BattleSetup { stageId = stage.id, title = $"Ải {stage.id}: {stage.displayName}" };
            setup.units.AddRange(PlayerUnits());
            setup.units.AddRange(EnemyUnits(stage));
            return setup;
        }

        public static string EnemyNames(StageDef stage) =>
            string.Join(", ", EnemySlots(stage).Select(s => Cfg.General(s.generalId)?.displayName).Where(n => n != null));

        public static int NewSeed() => unchecked((int)(DateTime.UtcNow.Ticks & 0x7fffffff)) ^ Recruit.Rng.Next();
    }
}
