using System;
using System.Collections.Generic;
using UnityEngine;

namespace CuuCung.Data
{
    /// <summary>Phần thưởng: type = "gold" | "ingot" | "food" | "exp" | "item" (khi là item thì cần itemId).</summary>
    [Serializable]
    public class Reward
    {
        public string type;
        public string itemId;
        public int amount;

        public Reward() { }
        public Reward(string type, int amount, string itemId = "") { this.type = type; this.amount = amount; this.itemId = itemId; }
    }

    [Serializable]
    public class ItemDef
    {
        public string id;
        public string displayName;
        public string category;   // equipment, expBook, material, ticket, consumable
        public int stackMax = 99; // số lượng tối đa trong một ô túi đồ
        public int value;         // exp của sách, lượng lương thảo/vàng khi dùng...
    }

    [Serializable]
    public class StageDef
    {
        public string id;          // "4-5"
        public int chapter;
        public string chapterName;
        public string displayName; // "Đại Chiến Hổ Lao Quan"
        public int enemyPower;
        public int foodCost;
        public int gold;
        public int exp;
        public int firstClearIngot;
        public string dropItemId;
        public int dropCount;
        public EnemySlot[] enemies;  // đội hình địch; bỏ trống thì game tự tạo theo chương và Lực Chiến địch
    }

    /// <summary>Một chương trên bản đồ Vượt Ải: ảnh nền và tâm các doanh trại (khung 1344x756) theo thứ tự ải.</summary>
    [Serializable]
    public class CampaignChapter
    {
        public int chapter;
        public string name;
        public string map = "Campaign/map";
        public MapPoint[] nodes;
    }

    [Serializable] public class MapPoint { public float x; public float y; }

    /// <summary>Một đạo quân địch trong ải. weight = tỉ trọng Lực Chiến (tướng chủ ải nên để 1.5–2).</summary>
    [Serializable]
    public class EnemySlot
    {
        public string generalId;
        public int row;
        public int col;
        public string troop;        // bỏ trống = binh chủng mặc định của tướng
        public float weight = 1f;
    }

    /// <summary>Thông số mô phỏng trận đấu.</summary>
    [Serializable]
    public class BattleConfig
    {
        public int maxRounds = 20;
        public float critChance = 0.12f;
        public float critMultiplier = 1.5f;
        public float dodgeChance = 0.05f;
        public float spdUpDodgeBonus = 0.10f;
        public float buffPercent = 0.25f;          // atkUp / defUp / spdUp
        public float poisonPercent = 0.06f;        // % máu tối đa mỗi lượt
        public float allyBuffHealRate = 0.5f;
        public float infantryRangedReduction = 0.25f; // Bộ Binh giảm sát thương từ Cung Binh
        public float spearRiposteChance = 0.3f;    // Thương Binh phản công khi bị đánh cận chiến
        public float spearRiposteRate = 0.5f;
        public int maxReports = 20;
        // Quân địch chia Lực Chiến cho nhiều đạo quân nhỏ nên yếu hơn con số; hệ số này bù lại (nhân vào Máu, Công, Thủ)
        public float enemyStatScale = 1f;
    }

    [Serializable]
    public class QuestDef
    {
        public string id;
        public string displayName;
        public string type;   // login, sortie, recruit, upgradeGeneral, upgradeTroop, arena, dungeon, claimGift
        public int target;
        public Reward reward;
    }

    [Serializable]
    public class DailyGiftDef
    {
        public int day;
        public Reward[] rewards;
    }

    [Serializable]
    public class RecruitConfig
    {
        public int singleCostIngot = 280;
        public int tenCostIngot = 2520;
        public string ticketItemId = "recruit_ticket";
        public float rarity5Rate = 0.03f;
        public float rarity4Rate = 0.12f;
        public float rarity3Rate = 0.10f;
        public int pityPulls = 40;
        public int maxStars = 6;
        public int duplicateAtMaxTokens = 30;
        public string freeGeneralId = "truongphi";
        public Reward[] itemDrops;
    }

    [Serializable]
    public class UpgradeConfig
    {
        public int generalGoldBase = 800;
        public int generalGoldPerLevel = 260;
        public int troopMaxLevel = 30;
        public int troopGoldBase = 2000;
        public int troopGoldPerLevel = 1500;
        public int troopTokenBase = 5;
        public int troopTokenPerLevel = 2;
    }

    [Serializable]
    public class PowerConfig
    {
        public float hpWeight = 0.2f, atkWeight = 4f, defWeight = 3f, spdWeight = 8f;
        public float perGeneralLevel = 0.1f, perStar = 0.2f, perTroopLevel = 0.08f;
    }

    [Serializable]
    public class PlayerLevelConfig
    {
        public int maxLevel = 80;
        public int expBase = 400;
        public int expPerLevelSquared = 60;
        public bool foodRefillOnLevelUp = true;
    }

    [Serializable]
    public class FoodConfig
    {
        public int cap = 1200;
        public int regenSeconds = 180;
        public int buyIngotCost = 50;
        public int buyAmount = 120;
        public int overflowCap = 2400;
    }

    [Serializable]
    public class ActivityConfig
    {
        public int arenaDailyTickets = 5;
        public int arenaWinGold = 6000;
        public int arenaLoseGold = 1500;
        public int arenaWinPoints = 25;
        public int arenaStartRank = 1520;
        public int dungeonDailyRuns = 3;
        public string dungeonRewardItemId = "troop_token";
        public int dungeonRewardCount = 8;
        public int dungeonBookCount = 3;
    }

    [Serializable] public class StartGeneral { public string id; public int level = 1; public int stars = 1; }
    [Serializable] public class StartTroop { public string troop; public int level = 1; }
    [Serializable] public class StartSlot { public string generalId; public int row; public int col; }
    [Serializable] public class StartItem { public string itemId; public int count; }
    [Serializable] public class StartQuest { public string questId; public int progress; }
    [Serializable] public class StartMail { public string title; public string body; public Reward[] rewards; }

    /// <summary>Trạng thái khi chơi lần đầu (hoặc sau khi xoá dữ liệu lưu).</summary>
    [Serializable]
    public class StartState
    {
        public string playerName = "Chủ Công";
        public int level = 1;
        public int exp;
        public int vip;
        public long gold;
        public long ingot;
        public int food;
        public int bagCapacity = 200;
        public int clearedStages;
        public StartGeneral[] generals;
        public StartTroop[] troopLevels;
        public StartSlot[] formation;
        public StartItem[] items;
        public StartQuest[] questProgress;
        public StartMail[] mails;
    }

    /// <summary>
    /// Toàn bộ số liệu tĩnh của game, đọc một lần từ Resources/Data/game-config.json.
    /// Sửa file JSON để cân bằng game mà không cần đụng code.
    /// </summary>
    [Serializable]
    public class GameConfig
    {
        public const string ResourcePath = "Data/game-config";

        public int version;
        public GeneralData[] generals;
        public ItemDef[] items;
        public CampaignChapter[] chapters;
        public StageDef[] stages;
        public QuestDef[] dailyQuests;
        public DailyGiftDef[] dailyGifts;
        public RecruitConfig recruit;
        public UpgradeConfig upgrade;
        public PowerConfig power;
        public PlayerLevelConfig playerLevel;
        public FoodConfig food;
        public ActivityConfig activities;
        public BattleConfig battle;
        public StartState start;

        static GameConfig current;

        public static GameConfig Current
        {
            get
            {
                if (current == null) current = Load();
                return current;
            }
        }

        /// <summary>Đọc lại file config (dùng sau khi sửa JSON trong Editor).</summary>
        public static void Reload() => current = Load();

        static GameConfig Load()
        {
            var text = Resources.Load<TextAsset>(ResourcePath);
            GameConfig cfg = null;
            if (text != null)
            {
                try { cfg = JsonUtility.FromJson<GameConfig>(text.text); }
                catch (Exception e) { Debug.LogError("[GameConfig] JSON lỗi: " + e.Message); }
            }
            else Debug.LogError($"[GameConfig] Không tìm thấy Resources/{ResourcePath}.json");

            cfg ??= new GameConfig();
            cfg.Normalize();
            return cfg;
        }

        public static GameConfig FromJson(string json)
        {
            var cfg = JsonUtility.FromJson<GameConfig>(json) ?? new GameConfig();
            cfg.Normalize();
            return cfg;
        }

        void Normalize()
        {
            generals ??= new GeneralData[0];
            items ??= new ItemDef[0];
            stages ??= new StageDef[0];
            chapters ??= new CampaignChapter[0];
            foreach (var ch in chapters) if (ch != null) ch.nodes ??= new MapPoint[0];
            dailyQuests ??= new QuestDef[0];
            dailyGifts ??= new DailyGiftDef[0];
            recruit ??= new RecruitConfig();
            recruit.itemDrops ??= new Reward[0];
            upgrade ??= new UpgradeConfig();
            power ??= new PowerConfig();
            playerLevel ??= new PlayerLevelConfig();
            food ??= new FoodConfig();
            activities ??= new ActivityConfig();
            battle ??= new BattleConfig();
            start ??= new StartState();

            generalById = new Dictionary<string, GeneralData>();
            foreach (var g in generals) if (g != null && !string.IsNullOrEmpty(g.id)) generalById[g.id] = g;
            itemById = new Dictionary<string, ItemDef>();
            foreach (var i in items) if (i != null && !string.IsNullOrEmpty(i.id)) itemById[i.id] = i;
        }

        [NonSerialized] Dictionary<string, GeneralData> generalById;
        [NonSerialized] Dictionary<string, ItemDef> itemById;

        public GeneralData General(string id) => id != null && generalById.TryGetValue(id, out var g) ? g : null;
        public ItemDef Item(string id) => id != null && itemById.TryGetValue(id, out var i) ? i : null;

        public int StageIndex(string stageId) => Array.FindIndex(stages, s => s.id == stageId);
        public CampaignChapter Chapter(int chapter) => Array.Find(chapters, c => c != null && c.chapter == chapter);
        public QuestDef Quest(string id) => Array.Find(dailyQuests, q => q.id == id);
    }
}
