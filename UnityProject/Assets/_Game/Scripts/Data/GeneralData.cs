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

    /// <summary>
    /// Định nghĩa một tướng, đọc từ Resources/Data/game-config.json (mục "generals").
    /// Binh chủng và vùng Nộ ghi bằng chữ trong JSON cho dễ sửa, ví dụ "KyBinh", "Column".
    /// </summary>
    [Serializable]
    public class GeneralData
    {
        public string id;
        public string displayName;
        public int rarity = 3;          // 3 = R, 4 = SR, 5 = SSR
        public string troop;            // binh chủng mặc định, tên trong enum TroopType
        public Stats baseStats;
        public string rageSkillName;
        public string rageArea;         // tên trong enum RageArea
        public float rageMultiplier = 2f;
        public string portraitSprite;   // đường dẫn trong Resources, ví dụ "UI/hero-quanvu"

        public TroopType DefaultTroop => ParseEnum(troop, TroopType.BoBinh);
        public RageArea RageArea => ParseEnum(rageArea, Data.RageArea.SingleTarget);

        public static T ParseEnum<T>(string value, T fallback) where T : struct =>
            !string.IsNullOrEmpty(value) && Enum.TryParse(value, out T v) ? v : fallback;
    }
}
