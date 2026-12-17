using System.Collections.Generic;
using CuuCung.Data;
using UnityEngine;

namespace CuuCung.Battle
{
    /// <summary>Hằng số và công thức chiến đấu theo spec. Màn chiến đấu sẽ dùng lại các hàm này.</summary>
    public static class BattleRules
    {
        public const int RageMax = 100;
        public const int RageOnAttack = 25;
        public const int RageOnHit = 15;
        public const float CounterBonus = 0.30f;   // đánh đúng binh chủng bị khắc: +30%
        public const float StrategistArmorPierce = 0.5f; // Mưu Binh bỏ qua 50% giáp

        public static int Damage(int atk, int def, TroopType attacker, TroopType defender, float skillMultiplier = 1f)
        {
            float effectiveDef = attacker == TroopType.MuuBinh ? def * (1f - StrategistArmorPierce) : def;
            float raw = atk * skillMultiplier * (atk / (atk + effectiveDef));
            if (TroopInfo.IsCounter(attacker, defender)) raw *= 1f + CounterBonus;
            return Mathf.Max(1, Mathf.RoundToInt(raw));
        }

        /// <summary>Các ô bị ảnh hưởng khi kỹ năng Nộ nhắm vào ô (row, col).</summary>
        public static IEnumerable<Vector2Int> AreaCells(RageArea area, int row, int col)
        {
            switch (area)
            {
                case RageArea.Column:
                    for (int r = 0; r < Formation.Size; r++) yield return new Vector2Int(r, col);
                    break;
                case RageArea.Row:
                    for (int c = 0; c < Formation.Size; c++) yield return new Vector2Int(row, c);
                    break;
                case RageArea.Cross:
                    yield return new Vector2Int(row, col);
                    foreach (var d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                    {
                        int r = row + d.x, c = col + d.y;
                        if (Formation.InBounds(r, c)) yield return new Vector2Int(r, c);
                    }
                    break;
                case RageArea.BackRowPierce:
                    for (int r = row; r < Formation.Size; r++) yield return new Vector2Int(r, col);
                    break;
                case RageArea.WholeGrid:
                case RageArea.AllyBuff:
                    for (int r = 0; r < Formation.Size; r++)
                    for (int c = 0; c < Formation.Size; c++)
                        yield return new Vector2Int(r, c);
                    break;
                default:
                    yield return new Vector2Int(row, col);
                    break;
            }
        }
    }
}
