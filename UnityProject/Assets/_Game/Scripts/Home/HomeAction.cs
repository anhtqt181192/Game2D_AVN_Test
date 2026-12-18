using UnityEngine;

namespace CuuCung.Home
{
    /// <summary>Việc mà một nút trên Trang chủ làm. Chỉ thêm giá trị mới vào cuối để không lệch dữ liệu scene đã lưu.</summary>
    public enum HomeActionKind
    {
        Toast,        // hiện thông báo tạm (chức năng chưa làm)
        Hero,         // bấm vào tướng: đổi lời thoại
        Sortie,       // nút Xuất Chinh: đánh ải hiện tại
        BuyFood,      // "+" Lương Thảo
        BuyIngot,     // "+" Kim Nguyên Bảo
        Settings,
        Mail,         // nhận hết thư
        Welfare,      // quà Phúc Lợi hằng ngày
        DailyQuests,  // nhận thưởng nhiệm vụ
        FreeGeneral,  // mở khóa tướng miễn phí
        Arena,        // Diễn Võ Trường
        Dungeon,      // Phụ Bản Binh Pháp
        TabGenerals,
        TabTroops,
        TabUpgrade,
        TabRecruit,
        TabBag,
        OpenCampaign  // bấm khung Vượt Ải: mở bản đồ chiến dịch
    }

    /// <summary>
    /// Gắn lên mỗi nút trên Trang chủ. HomeScreen đọc component này để nối sự kiện,
    /// nên có thể sửa câu thông báo ngay trong Inspector.
    /// </summary>
    public class HomeAction : MonoBehaviour
    {
        public HomeActionKind kind = HomeActionKind.Toast;
        [TextArea] public string message;
        public int index;
    }
}
