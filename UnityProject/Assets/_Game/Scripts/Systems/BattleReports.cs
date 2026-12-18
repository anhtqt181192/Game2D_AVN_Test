using System.Collections.Generic;
using CuuCung.Battle;
using CuuCung.Data;

namespace CuuCung.Systems
{
    /// <summary>Lưu và xem lại chiến báo (giữ tối đa battle.maxReports trận gần nhất).</summary>
    public static class BattleReports
    {
        static PlayerSave S => GameState.Save;

        /// <summary>Mới nhất trước.</summary>
        public static IReadOnlyList<BattleReport> All => S.reports;

        public static BattleReport Add(BattleResult result, string rewards)
        {
            var r = new BattleReport
            {
                id = S.nextReportId++,
                stageId = result.setup.stageId,
                title = result.setup.title,
                unix = GameState.NowUnix,
                seed = result.seed,
                won = result.won,
                stars = result.stars,
                rounds = result.rounds,
                mvp = result.MvpName,
                rewards = rewards,
                setup = result.setup
            };
            S.reports.Insert(0, r);
            int max = System.Math.Max(1, GameState.Config.battle.maxReports);
            if (S.reports.Count > max) S.reports.RemoveRange(max, S.reports.Count - max);
            return r;
        }

        public static BattleReport Get(int id) => S.reports.Find(r => r.id == id);

        /// <summary>Mô phỏng lại trận từ đội hình + seed đã lưu.</summary>
        public static BattleResult Replay(BattleReport r) => BattleSimulator.Run(r.setup, r.seed, GameState.Config);

        public static string When(BattleReport r)
        {
            var t = System.DateTimeOffset.FromUnixTimeSeconds(r.unix).ToLocalTime();
            return t.ToString("dd/MM HH:mm");
        }
    }

    /// <summary>
    /// Dữ liệu chuyển từ màn Vượt Ải (hoặc Trang chủ) sang màn chiến đấu.
    /// Kết quả đã được tính và ghi sổ trước khi chuyển màn; màn chiến đấu chỉ phát lại.
    /// </summary>
    public static class BattleLaunch
    {
        public const string CampaignScene = "Campaign";
        public const string BattleScene = "Battle";
        public const string HomeScene = "Home";

        public static BattleResult Result;
        public static BattleReport Report;
        public static bool IsReplay;
        public static string ReturnScene = CampaignScene;

        public static void Set(BattleResult result, BattleReport report, bool replay, string returnScene)
        {
            Result = result;
            Report = report;
            IsReplay = replay;
            ReturnScene = returnScene;
        }

        /// <summary>Ải được chọn trên bản đồ (để quay lại đúng chương).</summary>
        public static string SelectedStageId;
    }
}
