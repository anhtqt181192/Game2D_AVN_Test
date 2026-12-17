using System.Collections.Generic;
using System.Linq;

namespace CuuCung.Data
{
    /// <summary>10 tướng mẫu theo spec. Số liệu tạm để thử cân bằng.</summary>
    public static class GeneralDatabase
    {
        public static readonly IReadOnlyList<GeneralData> All = new List<GeneralData>
        {
            G("quanvu",   "Quan Vũ",      TroopType.KyBinh,     new Stats(5200, 620, 300, 88),  "Thanh Long Trảm",  RageArea.Column,        "UI/hero-quanvu"),
            G("truongphi","Trương Phi",   TroopType.BoBinh,     new Stats(6400, 520, 380, 76),  "Đương Dương Hống", RageArea.Row),
            G("trieuvan", "Triệu Vân",    TroopType.ThuongBinh, new Stats(5000, 600, 320, 95),  "Thất Tiến Thất Xuất", RageArea.BackRowPierce, "UI/hero-trieuvan"),
            G("gialuong", "Gia Cát Lượng",TroopType.MuuBinh,    new Stats(4200, 640, 220, 90),  "Bát Trận Đồ",      RageArea.WholeGrid,     "UI/hero-khongminh"),
            G("hoangtrung","Hoàng Trung", TroopType.CungBinh,   new Stats(4300, 660, 230, 84),  "Bách Bộ Xuyên Dương", RageArea.BackRowPierce),
            G("taothao",  "Tào Tháo",     TroopType.MuuBinh,    new Stats(4800, 560, 280, 86),  "Hiệp Thiên Tử",    RageArea.AllyBuff),
            G("tumay",    "Tư Mã Ý",      TroopType.MuuBinh,    new Stats(4500, 600, 250, 87),  "Lang Cố",          RageArea.Cross),
            G("huachu",   "Hứa Chử",      TroopType.BoBinh,     new Stats(6800, 480, 420, 70),  "Hổ Si Hộ Chủ",     RageArea.AllyBuff),
            G("chudu",    "Chu Du",       TroopType.CungBinh,   new Stats(4400, 650, 240, 92),  "Hỏa Thiêu Xích Bích", RageArea.Row),
            G("lubo",     "Lữ Bố",        TroopType.KyBinh,     new Stats(5600, 700, 300, 98),  "Thiên Hạ Vô Song", RageArea.Cross),
        };

        public static GeneralData Get(string id) => All.FirstOrDefault(g => g.id == id);

        static GeneralData G(string id, string name, TroopType troop, Stats stats, string skill, RageArea area, string portrait = null) =>
            new GeneralData
            {
                id = id, displayName = name, defaultTroop = troop, baseStats = stats,
                rageSkillName = skill, rageArea = area, portraitSprite = portrait
            };
    }
}
