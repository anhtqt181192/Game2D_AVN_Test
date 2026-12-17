using System;
using UnityEngine;

namespace CuuCung.Data
{
    /// <summary>Chỉ số chiến đấu cơ bản.</summary>
    [Serializable]
    public struct Stats
    {
        public int hp, atk, def, spd;
        public Stats(int hp, int atk, int def, int spd) { this.hp = hp; this.atk = atk; this.def = def; this.spd = spd; }
        public static Stats operator *(Stats s, float k) =>
            new Stats(Mathf.RoundToInt(s.hp * k), Mathf.RoundToInt(s.atk * k), Mathf.RoundToInt(s.def * k), Mathf.RoundToInt(s.spd * k));
    }

    /// <summary>Định nghĩa một tướng. Sau này có thể chuyển sang ScriptableObject để chỉnh trong Editor.</summary>
    [Serializable]
    public class GeneralData
    {
        public string id;
        public string displayName;
        public TroopType defaultTroop;
        public Stats baseStats;
        public string rageSkillName;
        public RageArea rageArea;
        public float rageMultiplier = 2f;
        public string portraitSprite; // đường dẫn trong Resources, ví dụ "UI/hero-quanvu"
    }
}
