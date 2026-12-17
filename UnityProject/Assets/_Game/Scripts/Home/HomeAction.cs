using UnityEngine;

namespace CuuCung.Home
{
    public enum HomeActionKind
    {
        Toast,   // hiện thông báo tạm (chức năng chưa làm)
        Hero,    // bấm vào tướng: đổi lời thoại
        Sortie   // nút Xuất Chinh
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
