using CuuCung.Data;

namespace CuuCung.Systems
{
    /// <summary>
    /// Vượt Ải. Khi màn chiến đấu chưa có, kết quả tính theo Lực Chiến so với Lực Chiến địch
    /// (có dao động ±10%): ≥1.3 → 3 sao, ≥1.1 → 2 sao, ≥0.9 → 1 sao, thấp hơn là thua.
    /// </summary>
    public static class Campaign
    {
        static PlayerSave S => GameState.Save;
        static GameConfig Cfg => GameState.Config;

        public struct Result
        {
            public bool won;
            public int stars;
            public bool firstClear;
            public string message;
        }

        public static bool AllCleared => S.clearedStages >= Cfg.stages.Length;

        /// <summary>Ải đang đánh: ải đầu tiên chưa qua (hết ải thì là ải cuối để đánh lại).</summary>
        public static StageDef Current
        {
            get
            {
                if (Cfg.stages.Length == 0) return null;
                int i = System.Math.Min(S.clearedStages, Cfg.stages.Length - 1);
                return Cfg.stages[i];
            }
        }

        public static int StarsOf(string stageId)
        {
            var row = S.stageStars.Find(x => x.stageId == stageId);
            return row != null ? row.stars : 0;
        }

        public static string CurrentTitle
        {
            get
            {
                var st = Current;
                return st == null ? "" : $"Ải {st.id}: {st.displayName}";
            }
        }

        public static Result Sortie()
        {
            var st = Current;
            if (st == null) return new Result { message = "Chưa có ải nào trong config." };
            if (Roster.FormationCount == 0) return new Result { message = "Đội hình trống, hãy xếp tướng trước." };
            if (!Economy.TrySpend(Currency.Food, st.foodCost))
                return new Result { message = $"Thiếu Lương Thảo: cần {st.foodCost}, đang có {Economy.Food}." };

            float roll = 0.9f + (float)Recruit.Rng.NextDouble() * 0.2f;
            float ratio = PlayerProgress.Power * roll / System.Math.Max(1, st.enemyPower);
            int stars = ratio >= 1.3f ? 3 : ratio >= 1.1f ? 2 : ratio >= 0.9f ? 1 : 0;
            Daily.Progress("sortie");

            if (stars == 0)
            {
                // Thua: hoàn một nửa Lương Thảo
                Economy.Add(Currency.Food, st.foodCost / 2);
                GameState.Commit();
                return new Result
                {
                    message = $"Thua Ải {st.id}! Lực chiến {GameState.Format(PlayerProgress.Power)} < địch {GameState.Format(st.enemyPower)}. Hãy nâng cấp tướng."
                };
            }

            int index = Cfg.StageIndex(st.id);
            bool first = index >= S.clearedStages;
            if (first) S.clearedStages = index + 1;

            var row = S.stageStars.Find(x => x.stageId == st.id);
            if (row == null) S.stageStars.Add(row = new StageStars { stageId = st.id });
            row.stars = System.Math.Max(row.stars, stars);

            Economy.Add(Currency.Gold, st.gold);
            int levelUps = PlayerProgress.AddExp(st.exp);
            if (!string.IsNullOrEmpty(st.dropItemId) && st.dropCount > 0) Inventory.Add(st.dropItemId, st.dropCount);
            if (first && st.firstClearIngot > 0) Economy.Add(Currency.Ingot, st.firstClearIngot);
            GameState.Commit();

            string msg = $"Thắng Ải {st.id} {new string('★', stars)}! +{GameState.Format(st.gold)} Vàng, +{st.exp} EXP";
            if (first && st.firstClearIngot > 0) msg += $", +{st.firstClearIngot} KNB lần đầu";
            if (levelUps > 0) msg += $". Chủ Công lên Lv.{PlayerProgress.Level}!";
            return new Result { won = true, stars = stars, firstClear = first, message = msg };
        }
    }
}
