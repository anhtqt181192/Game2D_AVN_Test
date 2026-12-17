using System;
using System.Globalization;
using CuuCung.Data;
using UnityEngine;

namespace CuuCung.Systems
{
    /// <summary>
    /// Điểm vào của dữ liệu game: config tĩnh (<see cref="GameConfig"/>) + dữ liệu lưu (<see cref="PlayerSave"/>).
    /// Các service (Economy, Roster, Campaign...) đọc/ghi qua đây rồi gọi <see cref="Commit"/> để lưu và báo UI.
    /// Không phải MonoBehaviour, gọi được ở bất cứ đâu.
    /// </summary>
    public static class GameState
    {
        public const string SaveKey = "CuuCung.Save";

        static PlayerSave save;

        /// <summary>Bắn ra mỗi khi dữ liệu người chơi thay đổi (UI lắng nghe để cập nhật số liệu).</summary>
        public static event Action Changed;

        public static GameConfig Config => GameConfig.Current;

        public static PlayerSave Save
        {
            get
            {
                if (save == null) Load();
                return save;
            }
        }

        /// <summary>Hàm lấy giờ hiện tại, thay được khi viết test.</summary>
        public static Func<DateTime> Clock = () => DateTime.Now;

        public static DateTime Now => Clock();
        public static long NowUnix => new DateTimeOffset(Now).ToUnixTimeSeconds();
        public static string TodayKey => Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        public static void Load()
        {
            save = null;
            var json = PlayerPrefs.GetString(SaveKey, "");
            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    var loaded = JsonUtility.FromJson<PlayerSave>(json);
                    if (loaded != null && loaded.version == PlayerSave.CurrentVersion) save = loaded;
                    else Debug.LogWarning("[GameState] Dữ liệu lưu khác phiên bản, tạo dữ liệu mới.");
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[GameState] Dữ liệu lưu hỏng, tạo dữ liệu mới: " + e.Message);
                }
            }

            if (save == null) save = NewGame.Create(Config, NowUnix);
            save.Normalize();
            Daily.EnsureToday(save);
            Economy.ApplyFoodRegen(save);
            Persist();
        }

        /// <summary>Lưu xuống PlayerPrefs và báo cho UI.</summary>
        public static void Commit()
        {
            Persist();
            Changed?.Invoke();
        }

        /// <summary>true: không ghi xuống PlayerPrefs (dùng khi chạy thử, kiểm tra cân bằng).</summary>
        public static bool Transient;

        /// <summary>Dùng một dữ liệu lưu tạm (không ghi xuống máy) — cho công cụ kiểm tra trong Editor.</summary>
        public static void UseTemporary(PlayerSave s)
        {
            Transient = true;
            save = s;
            save.Normalize();
        }

        static void Persist()
        {
            if (save == null || Transient) return;
            save.lastSavedUnix = NowUnix;
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(save));
            PlayerPrefs.Save();
        }

        /// <summary>Xoá dữ liệu lưu và bắt đầu lại từ trạng thái khởi đầu trong config.</summary>
        public static void ResetSave()
        {
            PlayerPrefs.DeleteKey(SaveKey);
            save = NewGame.Create(Config, NowUnix);
            save.Normalize();
            Daily.EnsureToday(save);
            Commit();
        }

        /// <summary>Gọi định kỳ (mỗi giây) để hồi Lương Thảo và qua ngày mới.</summary>
        public static void Tick()
        {
            var s = Save;
            bool changed = Economy.ApplyFoodRegen(s);
            changed |= Daily.EnsureToday(s);
            if (changed) Commit();
        }

        /// <summary>Định dạng số kiểu Việt Nam: 258400 → "258.400".</summary>
        public static string Format(long n) => n.ToString("N0", CultureInfo.InvariantCulture).Replace(',', '.');
    }
}
