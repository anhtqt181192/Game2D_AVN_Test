using System.Linq;
using System.Text;
using CuuCung.Battle;
using CuuCung.Data;
using CuuCung.Systems;
using UnityEditor;
using UnityEngine;

namespace CuuCung.EditorTools
{
    /// <summary>Menu "Cửu Cung/Dữ liệu": xoá dữ liệu lưu, đọc lại config, mở file config, in số liệu hiện tại.</summary>
    public static class DataTools
    {
        [MenuItem("Cửu Cung/Dữ liệu/Xoá dữ liệu lưu (chơi lại từ đầu)")]
        static void ResetSave()
        {
            if (!EditorUtility.DisplayDialog("Cửu Cung", "Xoá dữ liệu lưu và bắt đầu lại từ trạng thái khởi đầu trong game-config.json?", "Xoá", "Huỷ")) return;
            GameConfig.Reload();
            GameState.ResetSave();
            Debug.Log("[Cửu Cung] Đã xoá dữ liệu lưu.");
        }

        [MenuItem("Cửu Cung/Dữ liệu/Đọc lại game-config.json")]
        static void ReloadConfig()
        {
            GameConfig.Reload();
            Debug.Log($"[Cửu Cung] Config: {GameConfig.Current.generals.Length} tướng, {GameConfig.Current.items.Length} vật phẩm, {GameConfig.Current.stages.Length} ải, {GameConfig.Current.dailyQuests.Length} nhiệm vụ.");
        }

        [MenuItem("Cửu Cung/Dữ liệu/Mở game-config.json")]
        static void OpenConfig()
        {
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Game/Resources/Data/game-config.json");
            if (asset != null) AssetDatabase.OpenAsset(asset);
        }

        [MenuItem("Cửu Cung/Dữ liệu/In số liệu người chơi")]
        static void Dump()
        {
            Debug.Log($"[Cửu Cung] Lv.{PlayerProgress.Level} VIP{PlayerProgress.Vip} | Vàng {GameState.Format(Economy.Gold)} | KNB {GameState.Format(Economy.Ingot)} | " +
                      $"Lương Thảo {Economy.Food}/{Economy.FoodCap} | Lực chiến {GameState.Format(PlayerProgress.Power)} | {Campaign.CurrentTitle} | " +
                      $"Nhiệm vụ {Daily.Completed}/{Daily.Total} | Túi {Inventory.UsedSlots}/{Inventory.Capacity}\n{JsonUtility.ToJson(GameState.Save, true)}");
        }

        [MenuItem("Cửu Cung/Dữ liệu/Thử cân bằng trận (đội hình khởi đầu, không lưu)")]
        public static void BalanceReport()
        {
            var keepSave = GameState.Transient;
            GameState.UseTemporary(Systems.NewGame.Create(GameState.Config, GameState.NowUnix));
            try { Debug.Log(BuildBalanceReport(200)); }
            finally
            {
                GameState.Transient = keepSave;
                GameState.Load();
            }
        }

        /// <summary>Chạy từ dòng lệnh: -executeMethod CuuCung.EditorTools.DataTools.BalanceReportBatch</summary>
        public static void BalanceReportBatch()
        {
            GameState.UseTemporary(Systems.NewGame.Create(GameState.Config, GameState.NowUnix));
            var env = System.Environment.GetEnvironmentVariable("CCTQ_SCALES");
            if (!string.IsNullOrEmpty(env))
                foreach (var part in env.Split(','))
                {
                    GameState.Config.battle.enemyStatScale = float.Parse(part, System.Globalization.CultureInfo.InvariantCulture);
                    Debug.Log("SCALE " + part + "\n" + BuildBalanceReport(200));
                }
            else Debug.Log(BuildBalanceReport(200));
            // Kiểm tra đánh ải + xem lại ra đúng trận
            var o = Campaign.Fight(Campaign.Current.id, 12345);
            var again = BattleReports.Replay(o.report);
            bool same = again.won == o.result.won && again.events.Count == o.result.events.Count && again.rounds == o.result.rounds;
            var sb = new StringBuilder();
            sb.AppendLine($"CCTQ_FIGHT ok={o.ok} won={o.result.won} stars={o.result.stars} rounds={o.result.rounds} events={o.result.events.Count} replaySame={same} msg={o.message}");
            foreach (var e in o.result.events.Where(e => !string.IsNullOrEmpty(e.text)).Take(40)) sb.AppendLine("  " + e.text);
            Debug.Log(sb.ToString());
        }

        static string BuildBalanceReport(int runs)
        {
            var sb = new StringBuilder("CCTQ_BALANCE (đội hình khởi đầu, Lực chiến " + PlayerProgress.Power + ")\n");
            var rng = new System.Random(7);
            foreach (var st in GameState.Config.stages)
            {
                var setup = Battles.ForStage(st);
                int wins = 0, rounds = 0, stars = 0;
                for (int i = 0; i < runs; i++)
                {
                    var r = BattleSimulator.Run(setup, rng.Next(), GameState.Config);
                    if (r.won) { wins++; stars += r.stars; }
                    rounds += r.rounds;
                }
                sb.AppendLine($"  Ải {st.id} địch {st.enemyPower,7} ({setup.units.Count(u => u.side == 1)} quân): thắng {wins * 100 / runs,3}%  sao TB {(wins > 0 ? stars / (float)wins : 0):0.0}  hiệp TB {rounds / (float)runs:0.0}");
            }
            return sb.ToString();
        }
    }
}