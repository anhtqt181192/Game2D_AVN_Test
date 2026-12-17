using System;
using System.Collections.Generic;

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
        public const int CurrentVersion = 1;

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
        public List<FormationSlot> formation = new List<FormationSlot>();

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
        public SettingsSave settings = new SettingsSave();

        /// <summary>Bảo đảm không còn trường null sau khi đọc JSON cũ.</summary>
        public void Normalize()
        {
            generals ??= new List<OwnedGeneral>();
            troops ??= new List<TroopLevel>();
            formation ??= new List<FormationSlot>();
            items ??= new List<ItemStack>();
            stageStars ??= new List<StageStars>();
            daily ??= new DailySave();
            daily.quests ??= new List<QuestProgress>();
            mails ??= new List<MailData>();
            foreach (var m in mails) m.rewards ??= new List<Reward>();
            settings ??= new SettingsSave();
        }
    }
}
