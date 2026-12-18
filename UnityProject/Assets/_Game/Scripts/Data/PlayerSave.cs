using System;
using System.Collections.Generic;
using CuuCung.Battle;

namespace CuuCung.Data
{
    /// <summary>Một tướng người chơi đang sở hữu.</summary>
    [Serializable]
    public class OwnedGeneral
    {
        public string id;
        public int level = 1;
        public int stars = 1;
        public string troop;   // binh chủng đang gán; rỗng = dùng binh chủng mặc định của tướng

        public TroopType Troop(GeneralData def) =>
            GeneralData.ParseEnum(troop, def != null ? def.DefaultTroop : TroopType.BoBinh);
    }

    [Serializable] public class TroopLevel { public string troop; public int level = 1; }
    [Serializable] public class FormationSlot { public string generalId; public int row; public int col; }

    /// <summary>Một đội hình lưu sẵn (màn Thiết lập đội hình có 3 đội hình để chuyển qua lại).</summary>
    [Serializable] public class FormationPreset { public List<FormationSlot> slots = new List<FormationSlot>(); }
    [Serializable] public class ItemStack { public string itemId; public int count; }
    [Serializable] public class StageStars { public string stageId; public int stars; }
    [Serializable] public class QuestProgress { public string questId; public int progress; public bool claimed; }

    [Serializable]
    public class MailData
    {
        public int id;
        public string title;
        public string body;
        public long sentUnix;
        public bool read;
        public bool claimed;
        public List<Reward> rewards = new List<Reward>();
    }

    [Serializable]
    public class DailySave
    {
        public string dateKey;        // "2026-12-17" theo giờ máy
        public bool giftClaimed;
        public int giftStreak;        // số ngày đã nhận quà Phúc Lợi liên tiếp
        public string lastGiftDate;
        public int arenaTicketsUsed;
        public int dungeonRunsUsed;
        public List<QuestProgress> quests = new List<QuestProgress>();
    }

    /// <summary>
    /// Chiến báo đã lưu. Không lưu từng đòn đánh: lưu đội hình hai bên + seed, khi xem lại thì mô phỏng lại
    /// (mô phỏng tất định nên ra đúng trận cũ).
    /// </summary>
    [Serializable]
    public class BattleReport
    {
        public int id;
        public string stageId;
        public string title;      // "Ải 4-5: Đại Chiến Hổ Lao Quan"
        public long unix;
        public int seed;
        public bool won;
        public int stars;
        public int rounds;
        public string mvp;
        public string rewards;    // câu mô tả phần thưởng đã nhận
        public BattleSetup setup;
    }

    [Serializable]
    public class SettingsSave
    {
        public float musicVolume = 0.8f;
        public float sfxVolume = 0.8f;
        public int battleSpeed = 1;   // 1 hoặc 2
    }

    /// <summary>
    /// Toàn bộ dữ liệu lưu của người chơi. Lưu dạng JSON trong PlayerPrefs (chạy được cả trên WebGL).
    /// Tăng <see cref="CurrentVersion"/> khi đổi cấu trúc không tương thích.
    /// </summary>
    [Serializable]
    public class PlayerSave
    {
        // 2: Vượt Ải 10 ải mỗi chương, 3 đội hình lưu sẵn (dữ liệu bản 1 được làm mới)
        public const int CurrentVersion = 2;
        public const int PresetCount = 3;

        public int version = CurrentVersion;
        public long createdUnix;
        public long lastSavedUnix;

        // Hồ sơ
        public string playerName;
        public int level = 1;
        public int exp;
        public int vip;
        public string avatarGeneralId = "quanvu";

        // Tài nguyên
        public long gold;
        public long ingot;
        public int food;
        public long foodUpdatedUnix;   // mốc tính hồi Lương Thảo

        // Tướng, binh chủng, đội hình
        public List<OwnedGeneral> generals = new List<OwnedGeneral>();
        public List<TroopLevel> troops = new List<TroopLevel>();
        public List<FormationSlot> formation = new List<FormationSlot>();   // đội hình đang dùng để ra trận
        public List<FormationPreset> presets = new List<FormationPreset>();
        public int activePreset;

        // Túi đồ
        public int bagCapacity = 200;
        public List<ItemStack> items = new List<ItemStack>();

        // Vượt ải: số ải đã qua theo thứ tự trong config, và số sao từng ải
        public int clearedStages;
        public List<StageStars> stageStars = new List<StageStars>();

        // Chiêu mộ
        public int recruitPity;
        public int recruitTotal;
        public bool freeGeneralClaimed;

        // Diễn Võ Trường
        public int arenaRank;
        public int arenaPoints;

        // Hằng ngày, thư, cài đặt
        public DailySave daily = new DailySave();
        public int nextMailId = 1;
        public List<MailData> mails = new List<MailData>();
        public int nextReportId = 1;
        public List<BattleReport> reports = new List<BattleReport>();
        public SettingsSave settings = new SettingsSave();

        /// <summary>Bảo đảm không còn trường null sau khi đọc JSON cũ.</summary>
        public void Normalize()
        {
            generals ??= new List<OwnedGeneral>();
            troops ??= new List<TroopLevel>();
            formation ??= new List<FormationSlot>();
            presets ??= new List<FormationPreset>();
            while (presets.Count < PresetCount) presets.Add(new FormationPreset());
            foreach (var p in presets) p.slots ??= new List<FormationSlot>();
            activePreset = Math.Max(0, Math.Min(PresetCount - 1, activePreset));
            if (presets[activePreset].slots.Count == 0 && formation.Count > 0)
                foreach (var f in formation) presets[activePreset].slots.Add(new FormationSlot { generalId = f.generalId, row = f.row, col = f.col });
            items ??= new List<ItemStack>();
            stageStars ??= new List<StageStars>();
            daily ??= new DailySave();
            daily.quests ??= new List<QuestProgress>();
            mails ??= new List<MailData>();
            foreach (var m in mails) m.rewards ??= new List<Reward>();
            reports ??= new List<BattleReport>();
            reports.RemoveAll(r => r == null || r.setup == null);
            settings ??= new SettingsSave();
        }
    }
}
