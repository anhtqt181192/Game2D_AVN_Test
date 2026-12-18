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
  Scenes/Campaign.unity   scene Vượt Ải (bản đồ chương, chọn ải, Bố Trận, Chiến Báo)
  Scenes/Battle.unity     scene Chiến đấu (phát lại trận, nhật ký, bảng kết quả)
  Resources/Campaign      bản đồ chương (bảng 08) + nốt ải, khung, sao cắt từ bảng 09
  Resources/Battle        nền sân đấu (bảng 01)
  Scripts/Core            GameAssets (tải sprite/font), UIKit (dựng uGUI bằng code), PressScale
  Scripts/Home            HomeScreen (dựng + nối sự kiện), ToastView, SpeechBubble, Bobbing, PulseGlow, PetalRain, HomeAction
  Resources/Data          game-config.json: toàn bộ số liệu game (tướng, vật phẩm, ải, nhiệm vụ, chiêu mộ, trạng thái khởi đầu)
  Resources/UI/Live       bản ảnh thanh tài nguyên / khung Chủ Công / bảng Vượt Ải đã xoá số in sẵn
  Scripts/Data            TroopType, RageArea, GeneralData, GeneralDatabase, GameConfig (đọc JSON), PlayerSave (dữ liệu lưu)
  Scripts/Systems         GameState + các service: Economy, Inventory, PlayerProgress, Roster, Recruit, Campaign, Daily, MailBox, Activities
  Scripts/Battle          Formation (lưới 3x3, tối đa 5 đạo quân), BattleRules (sát thương, +30% khắc chế, Nộ 25/15/100, vùng kỹ năng),
                          BattleModel + BattleSimulator (mô phỏng cả trận ra danh sách sự kiện, cùng seed thì ra cùng trận)
  Scripts/BattleView      BattleScreen (phát lại sự kiện, x1/x2, tạm dừng, bỏ qua, kết quả), UnitView (tướng, thanh máu/Nộ, trạng thái)
  Scripts/Campaign        CampaignScreen (bản đồ, doanh trại, Chiến Báo), FormationScreen (Thiết lập đội hình, Chinh Chiến)
  Resources/Buttons       khung nút gỗ / đỏ / vàng / tab cắt từ bảng 04
  Scripts/Editor          tự đặt ảnh thành Sprite, cài đặt project, menu "Cửu Cung"
```

## Cách màn Trang chủ hoạt động

- Khung hình khoá cứng 16:9 (1344x756): `AspectLock` trên Main Camera thêm viền đen khi cửa sổ rộng hoặc cao hơn, Canvas ở chế độ *Screen Space - Camera* nên UI không bị kéo giãn. Bản build chạy cửa sổ 1344x756, không cho kéo giãn cửa sổ.
- Toạ độ từng thành phần lấy đúng theo `index.html` (gốc trên-trái, đơn vị px của khung 1344x756).
- Khi Play, nếu scene chưa có UI thì `HomeScreen` tự dựng. Muốn kéo thả chỉnh vị trí trong Editor: menu **Cửu Cung → Dựng UI Trang chủ vào Scene**, rồi lưu scene. Từ đó UI là GameObject thật, sửa được trong Inspector (câu thông báo của mỗi nút nằm ở component `HomeAction`).
- Nút **Xuất Chinh** và bảng **Vượt Ải** mở bản đồ `Campaign`; trận chỉ bắt đầu khi bấm **CHINH CHIẾN** trong màn Thiết lập đội hình.

## Vượt Ải và Chiến Báo

- **Luồng chơi**: Trang chủ bấm **XUẤT CHINH** (hoặc bảng Vượt Ải) » **bản đồ Vượt Ải** » bấm một doanh trại » màn **Thiết lập đội hình** » **CHINH CHIẾN** mới vào trận » xong trận bấm **Về bản đồ**.
- **Bản đồ** (`Campaign`): mỗi chương 10 ải nằm đúng trên 10 doanh trại vẽ sẵn trong bảng 08, theo con đường; thành lớn trên cao là ải BOSS (ải cuối chương). Doanh trại chưa mở bị phủ tối + ổ khoá, ải đang tới sáng nhấp nháy có Quan Vũ đứng cạnh, ải đã qua có dấu tích và số sao; biển tên ghi số ải + tên ải. Nút « » đổi chương (chương sau mở khi qua hết chương trước), thanh tiến độ đếm ải và sao. Vị trí doanh trại nằm trong mục `chapters` của `game-config.json` (mỗi chương một ảnh `map` và 10 điểm `nodes`), muốn đổi bản đồ chỉ cần sửa ở đó.
- **Thiết lập đội hình** (theo ảnh mẫu `assets/sheets/ref/thiet-lap-doi-hinh-mockup.png`): sân 3x3 như màn chiến đấu (trái sang phải: Hàng sau, Hàng giữa, Hàng trước; quân địch ở bên phải, mỗi tướng đứng đúng chỗ như khi vào trận), Tổng Lực Chiến, Đã ra trận x/5, **3 đội hình lưu sẵn** (« Đội hình 1/3 »), danh sách tướng lọc theo Tất cả / Bộ / Kỵ / Cung / Thương / Mưu (thẻ có sao, cấp, binh chủng, trạng thái Đã ra trận; tướng chưa chiêu mộ hiện mờ). **Kéo thả**: kéo tướng sang ô khác (ô trống thì chuyển, ô có tướng thì đổi chỗ), kéo thẻ tướng từ danh sách vào ô, kéo tướng ra khỏi sân để rút; khi kéo, ô nhận được sáng vàng, ô không nhận được sáng đỏ. Vẫn bấm được: bấm ô có tướng để chọn rồi bấm ô khác để đổi chỗ, nút **Rút** để rút; dòng "Chưa lưu" hiện khi đội hình đổi mà chưa bấm Lưu; **Ra trận** trên thẻ đưa tướng vào ô đang chọn (hoặc ô hợp nhất: Bộ / Thương / Kỵ đứng trước, Cung / Mưu đứng sau). **Xếp nhanh**, **Xóa đội hình**, **Lưu đội hình**; góc dưới trái xem trước quân địch, Lực Chiến hai bên và phần thưởng. Tối đa 5 đạo quân.
- Dữ liệu lưu lên phiên bản 2 (10 ải mỗi chương, 3 đội hình): dữ liệu cũ của bản trước được làm mới, bắt đầu lại ở ải 4-10.
- **Trận đánh** do `BattleSimulator` tính trọn trước khi phát: thứ tự theo Tốc độ, Cung nhắm quân yếu máu nhất, Kỵ đánh cùng cột, quân khác đánh hàng tiền; khắc chế +30%, bạo kích, né, Bộ Binh giảm sát thương tầm xa, Thương Binh phản đòn; Nộ đầy thì tung kỹ năng theo vùng (cột, hàng, chữ thập, xuyên cột, toàn lưới, buff toàn quân) kèm hiệu ứng: choáng, trúng độc, câm lặng, tăng công / thủ / tốc. Tối đa 20 hiệp, hết hiệp chưa phân thắng bại thì tính thua.
- **Sao**: 3 sao nếu không mất tướng nào, 2 sao nếu mất 1, còn lại 1 sao. Thua được hoàn một nửa Lương Thảo.
- **Màn chiến đấu**: thanh máu, thanh Nộ, chữ bay sát thương / bạo kích / né / hồi máu, icon trạng thái, cắt cảnh tên kỹ năng Nộ, nhật ký 5 dòng gần nhất; nút Tốc độ x1/x2, Tạm dừng, Bỏ qua, Nhật ký, Rời trận.
- **Chiến Báo**: bảng kết quả (thắng / thua, sao, phần thưởng, bảng sát thương, chịu đòn, hồi máu, hạ gục, số lần dùng Nộ của từng tướng, MVP). 20 trận gần nhất được lưu lại (chỉ lưu seed + đội hình, rất nhẹ); nút **Chiến Báo** trên bản đồ mở danh sách, **Xem lại** phát lại đúng trận đã đánh.
- **Số liệu trận** nằm trong mục `battle` của `game-config.json` (tỉ lệ bạo kích, né, độc, phản đòn, `enemyStatScale` để chỉnh độ khó...). Mỗi tướng có `rageEffect`, `effectChance`, `effectTurns` cho hiệu ứng của kỹ năng Nộ; mỗi ải có thể ghi `enemies` để đặt đội hình địch cố định (ải 4-8, 4-10 đã có Lữ Bố trấn giữ), không ghi thì game tự tạo đội hình theo Lực Chiến địch.
- Menu **Cửu Cung → Dữ liệu → Thử cân bằng trận**: đánh thử mỗi ải 200 lần bằng đội hình khởi đầu, in tỉ lệ thắng ra Console (không đụng tới dữ liệu lưu). Với đội khởi đầu (Lực Chiến 150.256): tới ải 4-7 thắng gần chắc, 4-8 (Tam Anh Chiến Lữ Bố) khoảng 43%, BOSS 4-10 khoảng 62%, từ 5-2 phải nâng cấp mới qua.

## Dữ liệu game

**Số liệu tĩnh** nằm trong `Assets/_Game/Resources/Data/game-config.json`, đọc bằng `JsonUtility` (chỉ dùng mảng, không dùng dictionary). Sửa file này để cân bằng game, không cần sửa code:

| Mục | Nội dung |
|---|---|
| `generals` | 10 tướng: độ hiếm (3–5), binh chủng mặc định, chỉ số, kỹ năng Nộ, vùng Nộ, ảnh |
| `items` | vật phẩm: trang bị, Binh Thư (EXP), Binh Phù (nâng binh chủng), Chiêu Mộ Lệnh, ...; `stackMax` = số lượng mỗi ô túi |
| `chapters` | 5 chương: tên, ảnh bản đồ, vị trí 10 doanh trại trên bản đồ |
| `stages` | 50 ải (5 chương × 10), Lực Chiến địch, Lương Thảo tiêu hao, thưởng, thưởng KNB lần đầu, đội hình địch cố định (tuỳ chọn) |
| `dailyQuests` | 8 nhiệm vụ hằng ngày (đăng nhập, xuất chinh, chiêu mộ, nâng tướng, nâng binh chủng, Diễn Võ, Phụ Bản, Phúc Lợi) |
| `dailyGifts` | quà Phúc Lợi 7 ngày liên tiếp |
| `recruit` | giá chiêu mộ 1/10 lần, tỉ lệ ra tướng 5/4/3 sao, bảo hiểm 40 lượt, tướng miễn phí |
| `upgrade`, `power` | giá nâng tướng / binh chủng, công thức Lực Chiến |
| `playerLevel`, `food`, `activities` | EXP lên cấp, Lương Thảo (1.200, hồi 1 điểm / 3 phút, mua bằng KNB), lượt Diễn Võ / Phụ Bản mỗi ngày |
| `start` | trạng thái khi chơi lần đầu: Lv.28, VIP 3, 258.400 Vàng, 4.850 KNB, Quan Vũ / Triệu Vân / Gia Cát Lượng, túi 46/200, đang ở ải 4-10 (BOSS chương 4) |

**Dữ liệu người chơi** là một `PlayerSave` lưu dạng JSON trong `PlayerPrefs` (khoá `CuuCung.Save`, chạy được cả trên WebGL), có số phiên bản; Lương Thảo hồi theo mốc thời gian, nhiệm vụ và lượt chơi làm mới theo ngày của máy.

**Service** (`Scripts/Systems`, C# thường, không phải MonoBehaviour): mỗi thao tác sửa `GameState.Save` rồi gọi `GameState.Commit()` để lưu và bắn sự kiện `GameState.Changed`; `HomeHud` nghe sự kiện này để cập nhật số trên Trang chủ.

Nút trên Trang chủ: **+** Lương Thảo mua bằng KNB · Thư nhận hết quà · Phúc Lợi / Nhiệm Vụ / Mở Khóa nhận thưởng (có chấm đỏ khi có quà) · Xuất Chinh đánh ải hiện tại (xem phần Vượt Ải) · Diễn Võ Trường, Phụ Bản Binh Pháp · tab Tướng (tóm tắt), Binh Chủng (nâng binh chủng yếu nhất), Nâng Cấp (nâng tướng yếu nhất), Chiêu Mộ (1 lượt, dùng Chiêu Mộ Lệnh trước), Túi Đồ (ô đã dùng).

Menu **Cửu Cung → Dữ liệu**: xoá dữ liệu lưu, đọc lại config, mở config, in số liệu người chơi ra Console.

## Việc tiếp theo

- Hoạt ảnh tướng: thay ảnh tĩnh bằng spritesheet trong `Art/Sheets` (đánh, trúng đòn, tung chiêu).
- Thêm ảnh cho 7 tướng còn lại (hiện là huy hiệu tròn màu binh chủng).
- Thay ảnh bằng bản xuất độ phân giải cao: ghi đè file cùng tên trong `Resources`.
