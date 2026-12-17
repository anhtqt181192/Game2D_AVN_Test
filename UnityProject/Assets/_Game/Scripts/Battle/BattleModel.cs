using System;
using System.Collections.Generic;
using CuuCung.Data;

namespace CuuCung.Battle
{
    public enum Side { Player = 0, Enemy = 1 }

    /// <summary>Một đạo quân khi vào trận: chỉ số đã tính sẵn (cấp, sao, cấp binh chủng) để xem lại đúng như lúc đánh.</summary>
    [Serializable]
    public class UnitSetup
    {
        public int side;          // 0 = phe ta, 1 = địch
        public string generalId;
        public string name;
        public string troop;      // tên trong enum TroopType
        public int row, col;
        public int level, stars;
        public int hp, atk, def, spd;

        public Side Side => (Side)side;
        public TroopType Troop => GeneralData.ParseEnum(troop, TroopType.BoBinh);
    }

    /// <summary>Đội hình hai bên của một trận.</summary>
    [Serializable]
    public class BattleSetup
    {
        public string stageId;
        public string title;
        public List<UnitSetup> units = new List<UnitSetup>();
    }

    public enum BattleEventKind
    {
        Round,       // bắt đầu hiệp mới (value = số hiệp)
        Attack,      // actor đánh thường target
        Skill,       // actor dùng kỹ năng Nộ (text = tên kỹ năng, cells = các ô trúng chiêu)
        Hit,         // target mất value máu (hp = máu còn lại)
        Dodge,       // target né
        Heal,        // target hồi value máu
        Status,      // target nhận trạng thái status trong value lượt
        StatusEnd,   // trạng thái status của target hết hạn
        Stunned,     // actor bị choáng, mất lượt
        Poison,      // target mất value máu vì trúng độc
        Riposte,     // actor (Thương Binh) phản công target
        Death,       // target tử trận
        End          // kết thúc (value = 1 thắng / 0 thua)
    }

    /// <summary>Một sự kiện trong trận. Màn chiến đấu phát lại lần lượt các sự kiện này.</summary>
    public class BattleEvent
    {
        public BattleEventKind kind;
        public int actor = -1;
        public int target = -1;
        public int value;
        public int hp;            // máu của target sau sự kiện
        public int rage;          // Nộ của target (Hit) hoặc actor (Attack/Skill) sau sự kiện
        public int actorRage = -1;
        public bool crit, counter;
        public string status;     // stun, poison, silence, atkUp, defUp, spdUp
        public List<int> cells;   // Skill: các ô trúng chiêu (row * 3 + col) trên lưới của phe bị đánh
        public Side cellsSide;
        public string text;       // dòng nhật ký (rich text), có thể rỗng
    }

    /// <summary>Thống kê từng đạo quân sau trận (bảng chiến báo).</summary>
    public class UnitTally
    {
        public int damageDealt, damageTaken, healing, kills, skills;
        public bool alive = true;
        public int hpLeft;
    }

    public class BattleResult
    {
        public BattleSetup setup;
        public int seed;
        public bool won;
        public int stars;
        public int rounds;
        public int playerDeaths;
        public int mvp = -1;      // chỉ số đạo quân phe ta có công lớn nhất
        public List<BattleEvent> events = new List<BattleEvent>();
        public List<UnitTally> tally = new List<UnitTally>();

        public string MvpName => mvp >= 0 && mvp < setup.units.Count ? setup.units[mvp].name : "";
    }
}
