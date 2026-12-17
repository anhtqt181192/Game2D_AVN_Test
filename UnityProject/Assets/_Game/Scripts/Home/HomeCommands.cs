using CuuCung.Systems;

namespace CuuCung.Home
{
    /// <summary>Nối nút trên Trang chủ với các service dữ liệu. Mỗi lệnh trả về câu thông báo để hiện Toast.</summary>
    public static class HomeCommands
    {
        public static string Run(HomeAction a)
        {
            switch (a.kind)
            {
                case HomeActionKind.Sortie: return Campaign.Sortie().message;
                case HomeActionKind.BuyFood: return Economy.BuyFood();
                case HomeActionKind.BuyIngot: return string.IsNullOrEmpty(a.message) ? "Nạp Kim Nguyên Bảo sẽ mở ở bản sau" : a.message;
                case HomeActionKind.Settings: return ToggleSpeed();
                case HomeActionKind.Mail: return MailBox.ClaimAll();
                case HomeActionKind.Welfare: return Daily.ClaimGift();
                case HomeActionKind.DailyQuests: return Daily.ClaimAll();
                case HomeActionKind.FreeGeneral: return Recruit.ClaimFreeGeneral();
                case HomeActionKind.Arena: return Activities.Arena();
                case HomeActionKind.Dungeon: return Activities.Dungeon();
                case HomeActionKind.TabGenerals: return Roster.Summary();
                case HomeActionKind.TabTroops: return Roster.UpgradeWeakestTroop();
                case HomeActionKind.TabUpgrade: return Roster.LevelUpWeakest();
                case HomeActionKind.TabRecruit: return Recruit.Single();
                case HomeActionKind.TabBag: return Inventory.Summary();
                case HomeActionKind.OpenCampaign: return $"Bản đồ Vượt Ải chưa có trong Build. {Campaign.CurrentTitle}";
                default: return a.message;
            }
        }

        static string ToggleSpeed()
        {
            var st = GameState.Save.settings;
            st.battleSpeed = st.battleSpeed >= 2 ? 1 : 2;
            GameState.Commit();
            return $"Cài đặt: tốc độ trận x{st.battleSpeed}.";
        }
    }
}
