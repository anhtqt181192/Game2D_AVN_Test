using System.Collections.Generic;
using System.Linq;
using CuuCung.Data;

namespace CuuCung.Systems
{
    /// <summary>Hộp thư: thư hệ thống kèm quà. Nhận hết một lần từ biểu tượng thư trên Trang chủ.</summary>
    public static class MailBox
    {
        static PlayerSave S => GameState.Save;

        public static IReadOnlyList<MailData> All => S.mails;
        public static int Unclaimed => S.mails.Count(m => !m.claimed && m.rewards.Count > 0 || !m.read);

        /// <summary>Gửi thư mới. Không tự lưu.</summary>
        public static void Send(string title, string body, params Reward[] rewards)
        {
            var m = new MailData { id = S.nextMailId++, title = title, body = body, sentUnix = GameState.NowUnix };
            if (rewards != null) m.rewards.AddRange(rewards);
            S.mails.Insert(0, m);
            // Giữ tối đa 50 thư, xoá thư cũ đã nhận trước
            while (S.mails.Count > 50)
            {
                int idx = S.mails.FindLastIndex(x => x.claimed);
                S.mails.RemoveAt(idx >= 0 ? idx : S.mails.Count - 1);
            }
        }

        public static string ClaimAll()
        {
            var pending = S.mails.Where(m => !m.claimed || !m.read).ToList();
            if (pending.Count == 0) return "Hộp thư trống.";
            var got = new List<Reward>();
            // Nhận quà trước khi đánh dấu, vì túi đầy có thể gửi thêm thư mới
            foreach (var m in pending)
            {
                m.read = true;
                if (m.claimed) continue;
                m.claimed = true;
                got.AddRange(m.rewards);
            }
            Rewards.Grant(got);
            GameState.Commit();
            string titles = string.Join(", ", pending.Select(m => "«" + m.title + "»"));
            return got.Count > 0 ? $"Đã đọc {pending.Count} thư {titles}. Nhận: {Rewards.Describe(got)}" : $"Đã đọc {pending.Count} thư.";
        }
    }
}
