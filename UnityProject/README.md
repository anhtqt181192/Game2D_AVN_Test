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
  Resources/Data          game-config.json: toàn bộ số liệu game (tướng, vật phẩm, ải, nhiệm vụ, chiêu mộ, trạng thái khởi đầu)
  Resources/UI/Live       bản ảnh thanh tài nguyên / khung Chủ Công / bảng Vượt Ải đã xoá số in sẵn
  Scripts/Data            TroopType, RageArea, GeneralData, GeneralDatabase, GameConfig (đọc JSON), PlayerSave (dữ liệu lưu)
  Scripts/Systems         GameState + các service: Economy, Inventory, PlayerProgress, Roster, Recruit, Campaign, Daily, MailBox, Activities
  Scripts/Battle          Formation (lưới 3x3, tối đa 5 đạo quân), BattleRules (sát thương, +30% khắc chế, Nộ 25/15/100, vùng kỹ năng)
  Scripts/Editor          tự đặt ảnh thành Sprite, cài đặt project, menu "Cửu Cung"
```

## Cách màn Trang chủ hoạt động

- Khung hình khoá cứng 16:9 (1344x756): `AspectLock` trên Main Camera thêm viền đen khi cửa sổ rộng hoặc cao hơn, Canvas ở chế độ *Screen Space - Camera* nên UI không bị kéo giãn. Bản build chạy cửa sổ 1344x756, không cho kéo giãn cửa sổ.
- Toạ độ từng thành phần lấy đúng theo `index.html` (gốc trên-trái, đơn vị px của khung 1344x756).
- Khi Play, nếu scene chưa có UI thì `HomeScreen` tự dựng. Muốn kéo thả chỉnh vị trí trong Editor: menu **Cửu Cung → Dựng UI Trang chủ vào Scene**, rồi lưu scene. Từ đó UI là GameObject thật, sửa được trong Inspector (câu thông báo của mỗi nút nằm ở component `HomeAction`).
- Nút **Xuất Chinh** sẽ chuyển sang scene tên `Battle` khi scene đó có trong Build Settings; hiện tính kết quả theo Lực Chiến (xem phần Dữ liệu).

## Dữ liệu game

**Số liệu tĩnh** nằm trong `Assets/_Game/Resources/Data/game-config.json`, đọc bằng `JsonUtility` (chỉ dùng mảng, không dùng dictionary). Sửa file này để cân bằng game, không cần sửa code:

| Mục | Nội dung |
|---|---|
| `generals` | 10 tướng: độ hiếm (3–5), binh chủng mặc định, chỉ số, kỹ năng Nộ, vùng Nộ, ảnh |
| `items` | vật phẩm: trang bị, Binh Thư (EXP), Binh Phù (nâng binh chủng), Chiêu Mộ Lệnh, ...; `stackMax` = số lượng mỗi ô túi |
| `stages` | 25 ải (5 chương), Lực Chiến địch, Lương Thảo tiêu hao, thưởng, thưởng KNB lần đầu |
| `dailyQuests` | 8 nhiệm vụ hằng ngày (đăng nhập, xuất chinh, chiêu mộ, nâng tướng, nâng binh chủng, Diễn Võ, Phụ Bản, Phúc Lợi) |
| `dailyGifts` | quà Phúc Lợi 7 ngày liên tiếp |
| `recruit` | giá chiêu mộ 1/10 lần, tỉ lệ ra tướng 5/4/3 sao, bảo hiểm 40 lượt, tướng miễn phí |
| `upgrade`, `power` | giá nâng tướng / binh chủng, công thức Lực Chiến |
| `playerLevel`, `food`, `activities` | EXP lên cấp, Lương Thảo (1.200, hồi 1 điểm / 3 phút, mua bằng KNB), lượt Diễn Võ / Phụ Bản mỗi ngày |
| `start` | trạng thái khi chơi lần đầu: Lv.28, VIP 3, 258.400 Vàng, 4.850 KNB, Quan Vũ / Triệu Vân / Gia Cát Lượng, túi 46/200, đang ở ải 4-5 |

**Dữ liệu người chơi** là một `PlayerSave` lưu dạng JSON trong `PlayerPrefs` (khoá `CuuCung.Save`, chạy được cả trên WebGL), có số phiên bản; Lương Thảo hồi theo mốc thời gian, nhiệm vụ và lượt chơi làm mới theo ngày của máy.

**Service** (`Scripts/Systems`, C# thường, không phải MonoBehaviour): mỗi thao tác sửa `GameState.Save` rồi gọi `GameState.Commit()` để lưu và bắn sự kiện `GameState.Changed`; `HomeHud` nghe sự kiện này để cập nhật số trên Trang chủ.

Nút trên Trang chủ: **+** Lương Thảo mua bằng KNB · Thư nhận hết quà · Phúc Lợi / Nhiệm Vụ / Mở Khóa nhận thưởng (có chấm đỏ khi có quà) · Xuất Chinh đánh ải hiện tại (thắng theo Lực Chiến so với địch, có dao động) · Diễn Võ Trường, Phụ Bản Binh Pháp · tab Tướng (tóm tắt), Binh Chủng (nâng binh chủng yếu nhất), Nâng Cấp (nâng tướng yếu nhất), Chiêu Mộ (1 lượt, dùng Chiêu Mộ Lệnh trước), Túi Đồ (ô đã dùng).

Menu **Cửu Cung → Dữ liệu**: xoá dữ liệu lưu, đọc lại config, mở config, in số liệu người chơi ra Console.

## Việc tiếp theo

- Màn chiến đấu: scene `Battle` dùng `Formation` + `BattleRules`, asset `UI2/ft-*` (chữ bay) và `UI2/st-*` (icon trạng thái).
- Thay ảnh bằng bản xuất độ phân giải cao: ghi đè file cùng tên trong `Resources`.
