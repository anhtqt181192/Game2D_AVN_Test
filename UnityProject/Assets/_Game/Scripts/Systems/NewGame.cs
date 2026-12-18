using CuuCung.Data;

namespace CuuCung.Systems
{
    /// <summary>Tạo dữ liệu lưu mới từ mục "start" của config.</summary>
    public static class NewGame
    {
        public static PlayerSave Create(GameConfig cfg, long nowUnix)
        {
            var st = cfg.start;
            var s = new PlayerSave
            {
                createdUnix = nowUnix,
                playerName = string.IsNullOrEmpty(st.playerName) ? "Chủ Công" : st.playerName,
                level = System.Math.Max(1, st.level),
                exp = st.exp,
                vip = st.vip,
                gold = st.gold,
                ingot = st.ingot,
                food = st.food,
                foodUpdatedUnix = nowUnix,
                bagCapacity = st.bagCapacity > 0 ? st.bagCapacity : 200,
                clearedStages = st.clearedStages,
                arenaRank = cfg.activities.arenaStartRank,
            };

            if (st.generals != null)
                foreach (var g in st.generals)
                    if (cfg.General(g.id) != null)
                        s.generals.Add(new OwnedGeneral { id = g.id, level = System.Math.Max(1, g.level), stars = System.Math.Max(1, g.stars) });
            if (s.generals.Count > 0) s.avatarGeneralId = s.generals[0].id;

            foreach (TroopType t in System.Enum.GetValues(typeof(TroopType)))
                s.troops.Add(new TroopLevel { troop = t.ToString(), level = 1 });
            if (st.troopLevels != null)
                foreach (var tl in st.troopLevels)
                {
                    var row = s.troops.Find(x => x.troop == tl.troop);
                    if (row != null) row.level = System.Math.Max(1, tl.level);
                }

            if (st.formation != null)
                foreach (var f in st.formation)
                    s.formation.Add(new FormationSlot { generalId = f.generalId, row = f.row, col = f.col });

            if (st.items != null)
                foreach (var i in st.items)
                    if (i.count > 0) s.items.Add(new ItemStack { itemId = i.itemId, count = i.count });

            // Các ải đã qua lúc khởi đầu coi như đạt 3 sao
            for (int i = 0; i < s.clearedStages && i < cfg.stages.Length; i++)
                s.stageStars.Add(new StageStars { stageId = cfg.stages[i].id, stars = 3 });

            s.daily.dateKey = GameState.TodayKey;
            foreach (var q in cfg.dailyQuests) s.daily.quests.Add(new QuestProgress { questId = q.id });
            if (st.questProgress != null)
                foreach (var qp in st.questProgress)
                {
                    var row = s.daily.quests.Find(x => x.questId == qp.questId);
                    if (row != null) row.progress = qp.progress;
                }

            if (st.mails != null)
                foreach (var m in st.mails)
                {
                    var mail = new MailData { id = s.nextMailId++, title = m.title, body = m.body, sentUnix = nowUnix };
                    if (m.rewards != null) mail.rewards.AddRange(m.rewards);
                    s.mails.Add(mail);
                }

            return s;
        }
    }
}
