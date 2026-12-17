# Cửu Cung Tam Quốc — Project Unity

Project Unity 2D (uGUI) của game chiến thuật 3x3 Tam Quốc. Hiện có màn **Trang chủ** dựng lại từ bản HTML5, cùng khung dữ liệu cho màn chiến đấu.

## Mở project

1. Cài **Unity Hub** và một bản **Unity 6 LTS** (project đặt sẵn 6000.7, bản Unity 6 nào cũng mở được; Hub sẽ hỏi đổi phiên bản nếu máy bạn có bản khác, chọn *Continue*).
2. Unity Hub → **Add** → **Add project from disk** → chọn thư mục `UnityProject`.
3. Lần mở đầu Unity sẽ import asset vài phút. Nếu hiện hộp thoại *"enable the new Input System backends"* thì chọn **Yes** (Unity khởi động lại).
4. Scene `Assets/_Game/Scenes/Home.unity` tự mở (hoặc menu **Cửu Cung → Mở scene Trang chủ**). Đặt Game view về **16:9** hoặc **1344x756**, bấm **Play**.

## Cấu trúc

```
Assets/_Game/
  Resources/UI, UI2, BG   ảnh cắt từ bảng thiết kế (tự import thành Sprite)
  Art/Sheets              13 bảng asset gốc (sân đấu, bản đồ, spritesheet, VFX) cho các màn sau
  Resources/Fonts         Be Vietnam Pro (đủ dấu tiếng Việt, giấy phép OFL)
  Scenes/Home.unity       scene Trang chủ (Camera + GameObject HomeScreen)
  Scripts/Core            GameAssets (tải sprite/font), UIKit (dựng uGUI bằng code), PressScale
  Scripts/Home            HomeScreen (dựng + nối sự kiện), ToastView, SpeechBubble, Bobbing, PulseGlow, PetalRain, HomeAction
  Scripts/Data            TroopType (5 binh chủng, màu, khắc chế), RageArea, GeneralData, GeneralDatabase (10 tướng mẫu)
  Scripts/Battle          Formation (lưới 3x3, tối đa 5 đạo quân), BattleRules (sát thương, +30% khắc chế, Nộ 25/15/100, vùng kỹ năng)
  Scripts/Editor          tự đặt ảnh thành Sprite, cài đặt project, menu "Cửu Cung"
```

## Cách màn Trang chủ hoạt động

- Khung hình khoá cứng 16:9 (1344x756): `AspectLock` trên Main Camera thêm viền đen khi cửa sổ rộng hoặc cao hơn, Canvas ở chế độ *Screen Space - Camera* nên UI không bị kéo giãn. Bản build chạy cửa sổ 1344x756, không cho kéo giãn cửa sổ.
- Toạ độ từng thành phần lấy đúng theo `index.html` (gốc trên-trái, đơn vị px của khung 1344x756).
- Khi Play, nếu scene chưa có UI thì `HomeScreen` tự dựng. Muốn kéo thả chỉnh vị trí trong Editor: menu **Cửu Cung → Dựng UI Trang chủ vào Scene**, rồi lưu scene. Từ đó UI là GameObject thật, sửa được trong Inspector (câu thông báo của mỗi nút nằm ở component `HomeAction`).
- Nút **Xuất Chinh** sẽ chuyển sang scene tên `Battle` khi scene đó có trong Build Settings; hiện chỉ hiện thông báo.

## Việc tiếp theo

- Màn chiến đấu: scene `Battle` dùng `Formation` + `BattleRules`, asset `UI2/ft-*` (chữ bay) và `UI2/st-*` (icon trạng thái).
- Thay ảnh bằng bản xuất độ phân giải cao: ghi đè file cùng tên trong `Resources`.
