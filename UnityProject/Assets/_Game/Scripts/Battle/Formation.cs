using System;
using System.Collections.Generic;
using CuuCung.Data;

namespace CuuCung.Battle
{
    /// <summary>Một đạo quân: 1 tướng chỉ huy + binh chủng được gán.</summary>
    [Serializable]
    public class Squad
    {
        public string generalId;
        public TroopType troop;
        public Squad(string generalId, TroopType troop) { this.generalId = generalId; this.troop = troop; }
    }

    /// <summary>
    /// Lưới 3x3 của một phe. row 0 = hàng trước, 2 = hàng sau; col 0..2.
    /// Tối đa 5 đạo quân.
    /// </summary>
    [Serializable]
    public class Formation
    {
        public const int Size = 3;
        public const int MaxSquads = 5;

        readonly Squad[,] cells = new Squad[Size, Size];

        public int Count
        {
            get
            {
                int n = 0;
                foreach (var s in cells) if (s != null) n++;
                return n;
            }
        }

        public Squad this[int row, int col] => cells[row, col];

        public bool CanPlace(int row, int col) =>
            InBounds(row, col) && (cells[row, col] != null || Count < MaxSquads);

        public bool Place(int row, int col, Squad squad)
        {
            if (!CanPlace(row, col)) return false;
            cells[row, col] = squad;
            return true;
        }

        public void Remove(int row, int col)
        {
            if (InBounds(row, col)) cells[row, col] = null;
        }

        public IEnumerable<(int row, int col, Squad squad)> Occupied()
        {
            for (int r = 0; r < Size; r++)
            for (int c = 0; c < Size; c++)
                if (cells[r, c] != null) yield return (r, c, cells[r, c]);
        }

        public static bool InBounds(int row, int col) => row >= 0 && row < Size && col >= 0 && col < Size;
    }
}
