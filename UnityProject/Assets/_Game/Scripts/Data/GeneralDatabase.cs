using System.Collections.Generic;

namespace CuuCung.Data
{
    /// <summary>Danh sách tướng. Số liệu nằm trong Resources/Data/game-config.json (mục "generals").</summary>
    public static class GeneralDatabase
    {
        public static IReadOnlyList<GeneralData> All => GameConfig.Current.generals;

        public static GeneralData Get(string id) => GameConfig.Current.General(id);
    }
}
