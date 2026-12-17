using UnityEngine;

namespace CuuCung.Data
{
    /// <summary>5 binh chủng. Thứ tự khắc chế: Kỵ > Bộ > Cung > Thương > Kỵ; Mưu xuyên giáp vật lý.</summary>
    public enum TroopType
    {
        BoBinh,     // Bộ Binh - xanh lá, đỡ đòn tuyến đầu
        KyBinh,     // Kỵ Binh - đỏ/cam, đột kích hàng dọc
        CungBinh,   // Cung Binh - xanh dương, tầm xa
        ThuongBinh, // Thương Binh - vàng đồng, chống kỵ
        MuuBinh     // Mưu Binh - tím, phép/khống chế/hỗ trợ
    }

    public static class TroopInfo
    {
        public static string DisplayName(TroopType t) => t switch
        {
            TroopType.BoBinh => "Bộ Binh",
            TroopType.KyBinh => "Kỵ Binh",
            TroopType.CungBinh => "Cung Binh",
            TroopType.ThuongBinh => "Thương Binh",
            _ => "Mưu Binh",
        };

        public static Color GetColor(TroopType t) => t switch
        {
            TroopType.BoBinh => new Color32(0x4c, 0xa8, 0x4a, 0xff),
            TroopType.KyBinh => new Color32(0xe0, 0x62, 0x2e, 0xff),
            TroopType.CungBinh => new Color32(0x3a, 0x8b, 0xd8, 0xff),
            TroopType.ThuongBinh => new Color32(0xd9, 0xa6, 0x53, 0xff),
            _ => new Color32(0x9b, 0x5c, 0xd6, 0xff),
        };

        /// <summary>Binh chủng mà t khắc chế (Mưu Binh không khắc ai, thay vào đó xuyên giáp).</summary>
        public static TroopType? Counters(TroopType t) => t switch
        {
            TroopType.BoBinh => TroopType.CungBinh,
            TroopType.KyBinh => TroopType.BoBinh,
            TroopType.CungBinh => TroopType.ThuongBinh,
            TroopType.ThuongBinh => TroopType.KyBinh,
            _ => (TroopType?)null,
        };

        public static bool IsCounter(TroopType attacker, TroopType defender) => Counters(attacker) == defender;
    }
}
