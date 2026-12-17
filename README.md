# Cửu Cung Tam Quốc

Game chiến thuật 3x3 bối cảnh Tam Quốc.

- Bản web HTML5: `index.html` (bên dưới).
- Bản Unity: thư mục [`UnityProject/`](UnityProject/README.md), mở bằng Unity Hub.

## Trang chủ (bản thử)

Mở `index.html` trực tiếp trên trình duyệt. Màn hình được dựng trên khung 1344x756 và tự co giãn theo cửa sổ.

- Toàn bộ hình ảnh (doanh trại, tướng chibi, icon) vẽ bằng CSS/SVG, chưa dùng asset ngoài.
- Tướng chibi sinh từ hàm `chibi()` trong script, đổi màu/mũ/vũ khí qua tham số.
- Các nút hiện thông báo tạm thời; màn hình chức năng sẽ làm ở bước sau.

## Asset

- `assets/ui/`: asset trang chủ cắt từ bảng thiết kế (khung avatar, thanh tài nguyên, khung Vượt Ải, nút, thanh điều hướng dưới, icon sự kiện, 3 tướng chibi). Đã tách nền trắng thành trong suốt.
- `assets/bg/doanh-trai-main.jpg`: nền doanh trại đang dùng. `doanh-trai.svg/.png` là bản nền vẽ bằng code trước đó.
- `assets/ui2/`: khung thoại, khung thông báo, ô nhập liệu, chữ bay (`ft-*`: Bạo Kích, Nộ, Khắc Chế, Hồi Máu, Né Tránh, Choáng) và icon trạng thái (`st-*`). Trang chủ đang dùng `bubble-float.png`; phần còn lại để dành cho màn chiến đấu.
- Ảnh gốc có độ phân giải thấp nên khi có bản xuất chất lượng cao chỉ cần ghi đè file cùng tên.
- `assets/sheets/`: 13 bảng asset gốc nền trong suốt (bản 2026-12-17). `assets/ui` và `assets/ui2` được cắt từ bảng 05 và 06, nền trang chủ lấy từ bảng 07. Các bảng còn lại (sân đấu 3x3, bản đồ chiến dịch, spritesheet Quan Vũ, VFX kỹ năng) để dành cho màn chiến đấu và bản đồ.
