using CuuCung.Data;
using UnityEngine;

namespace CuuCung.Systems
{
    /// <summary>Cấp độ Chủ Công, EXP và Lực Chiến.</summary>
    public static class PlayerProgress
    {
        static PlayerSave S => GameState.Save;
        static PlayerLevelConfig Cfg => GameState.Config.playerLevel;

        public static int Level => S.level;
        public static int Exp => S.exp;
        public static int Vip => S.vip;
        public static string Name => S.playerName;

        public static int ExpToNext(int level) => Cfg.expBase + Cfg.expPerLevelSquared * level * level;

        /// <summary>Tỉ lệ thanh EXP (0..1).</summary>
        public static float ExpFraction => S.level >= Cfg.maxLevel ? 1f : Mathf.Clamp01(S.exp / (float)ExpToNext(S.level));

        /// <summary>Cộng EXP, tự lên cấp. Trả về số cấp đã lên.</summary>
        public static int AddExp(int amount)
        {
            if (amount <= 0) return 0;
            int ups = 0;
            S.exp += amount;
            while (S.level < Cfg.maxLevel && S.exp >= ExpToNext(S.level))
            {
                S.exp -= ExpToNext(S.level);
                S.level++;
                ups++;
            }
            if (S.level >= Cfg.maxLevel) S.exp = 0;
            if (ups > 0 && Cfg.foodRefillOnLevelUp && S.food < GameState.Config.food.cap)
                S.food = GameState.Config.food.cap;
            return ups;
        }

        /// <summary>Lực chiến một tướng: chỉ số gốc × cấp × sao × cấp binh chủng.</summary>
        public static int GeneralPower(OwnedGeneral g)
        {
            var def = GameState.Config.General(g.id);
            if (def == null) return 0;
            var p = GameState.Config.power;
            var st = def.baseStats;
            float raw = st.hp * p.hpWeight + st.atk * p.atkWeight + st.def * p.defWeight + st.spd * p.spdWeight;
            float k = (1f + p.perGeneralLevel * (g.level - 1))
                      * (1f + p.perStar * (g.stars - 1))
                      * (1f + p.perTroopLevel * (Roster.TroopLevelOf(g.Troop(def)) - 1));
            return Mathf.RoundToInt(raw * k);
        }

        /// <summary>Lực chiến = tổng lực chiến các tướng đang trong đội hình chủ công.</summary>
        public static int Power
        {
            get
            {
                int sum = 0;
                foreach (var slot in S.formation)
                {
                    var g = Roster.Get(slot.generalId);
                    if (g != null) sum += GeneralPower(g);
                }
                return sum;
            }
        }
    }
}
