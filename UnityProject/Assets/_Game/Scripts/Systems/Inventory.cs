using CuuCung.Data;

namespace CuuCung.Systems
{
    /// <summary>
    /// Túi đồ. Mỗi loại vật phẩm chiếm ceil(số lượng / stackMax) ô; tổng ô dùng không vượt bagCapacity.
    /// Vật phẩm không còn chỗ được gửi vào Hộp thư để không mất.
    /// </summary>
    public static class Inventory
    {
        static PlayerSave S => GameState.Save;

        public static int Capacity => S.bagCapacity;

        public static int Count(string itemId)
        {
            var st = S.items.Find(x => x.itemId == itemId);
            return st != null ? st.count : 0;
        }

        static int StackMax(string itemId)
        {
            var def = GameState.Config.Item(itemId);
            return def != null && def.stackMax > 0 ? def.stackMax : 99;
        }

        static int SlotsFor(string itemId, int count) => count <= 0 ? 0 : (count + StackMax(itemId) - 1) / StackMax(itemId);

        public static int UsedSlots
        {
            get
            {
                int n = 0;
                foreach (var st in S.items) n += SlotsFor(st.itemId, st.count);
                return n;
            }
        }

        public static int FreeSlots => System.Math.Max(0, Capacity - UsedSlots);

        /// <summary>Thêm vật phẩm. Phần không vừa túi được gửi thư. Trả về số đã vào túi.</summary>
        public static int Add(string itemId, int count)
        {
            if (string.IsNullOrEmpty(itemId) || count <= 0) return 0;
            var st = S.items.Find(x => x.itemId == itemId);
            int have = st != null ? st.count : 0;
            int otherSlots = UsedSlots - SlotsFor(itemId, have);
            int maxCount = (Capacity - otherSlots) * StackMax(itemId);
            int fit = System.Math.Max(0, System.Math.Min(count, maxCount - have));

            if (fit > 0)
            {
                if (st == null) S.items.Add(st = new ItemStack { itemId = itemId, count = 0 });
                st.count += fit;
            }
            int overflow = count - fit;
            if (overflow > 0)
                MailBox.Send("Túi đồ đã đầy", "Vật phẩm không vừa túi được gửi vào đây.", new Reward("item", overflow, itemId));
            return fit;
        }

        public static bool TryRemove(string itemId, int count)
        {
            var st = S.items.Find(x => x.itemId == itemId);
            if (st == null || st.count < count || count < 0) return false;
            st.count -= count;
            if (st.count == 0) S.items.Remove(st);
            return true;
        }

        public static string Summary()
        {
            int equip = 0, other = 0;
            foreach (var st in S.items)
            {
                var def = GameState.Config.Item(st.itemId);
                if (def != null && def.category == "equipment") equip += st.count; else other += st.count;
            }
            return $"Túi đồ: {UsedSlots}/{Capacity} ô — {equip} trang bị, {other} vật phẩm khác.";
        }
    }
}
