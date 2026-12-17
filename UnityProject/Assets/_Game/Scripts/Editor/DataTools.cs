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
    }
}
