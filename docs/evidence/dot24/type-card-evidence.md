# 24.2 — Thang chữ + hệ card — bằng chứng

> Agent nộp bằng chứng. **Master kết luận, agent không tự ghi PASS.**
>
> **24.2 CHỈ LÀ NỀN:** đặt token + style dùng chung, chưa áp thang chữ/card vào hai màn
> trọng tâm (Tạo instance, Chi tiết instance). Việc áp dụng thật nằm ở 24.4 / 24.6.
> Hover card: **Master test tay** — không có mục nghiệm thu riêng.

## Quyết định thiết kế (Master chốt)

| Câu hỏi | Master chọn |
|---|---|
| Thang chữ bao nhiêu bậc? | 5 bậc |
| Card trông thế nào? | Bo góc 8 + bóng rất nhẹ |
| Token cũ xử lý sao? | **Đổi giá trị, giữ nguyên tên** |

## 1. Thang chữ 5 bậc

Nguồn: `src/Vaz.WinUI/Resources/MinecraftTheme.xaml` dòng 138–154.

```
145:    <x:Double x:Key="MkVibeFontDisplay">28</x:Double>
146:    <x:Double x:Key="MkVibeFontTitle">20</x:Double>
147:    <x:Double x:Key="MkVibeFontBody">14</x:Double>
148:    <x:Double x:Key="MkVibeFontLabel">12</x:Double>
149:    <x:Double x:Key="MkVibeFontCaption">12</x:Double>
152:    <FontWeight x:Key="MkVibeWeightDisplay">SemiBold</FontWeight>
153:    <FontWeight x:Key="MkVibeWeightTitle">SemiBold</FontWeight>
154:    <FontWeight x:Key="MkVibeWeightBody">Normal</FontWeight>
155:    <FontWeight x:Key="MkVibeWeightLabel">SemiBold</FontWeight>
```

Bậc nhỏ nhất là **12px** (Master chốt: không dưới 12px). Label và Caption cùng cỡ 12,
khác nhau ở độ đậm — Caption dùng `MkVibeWeightBody` (Normal). Độ đậm của bốn bậc còn
lại đi kèm từng bậc, để chỗ dùng không phải tự đoán.

## 2. Hệ card

Nguồn: `MinecraftTheme.xaml` dòng 162–174.

```
162:    <CornerRadius x:Key="MkVibeCardCorner">8</CornerRadius>
163:    <CornerRadius x:Key="MkVibeCardCornerSmall">6</CornerRadius>
164:    <CornerRadius x:Key="MkVibeCardCornerPill">999</CornerRadius>
165:    <Thickness x:Key="MkVibeCardBorderThickness">1</Thickness>
166:    <Thickness x:Key="MkVibeCardPadding">16</Thickness>
167:    <Thickness x:Key="MkVibeCardPaddingTight">12</Thickness>
```

Khoảng cách: `MkVibeSpaceXs/Sm/Md/Lg/Xl` = 4 / 8 / 16 / 24 / 32 (dòng 170–174).

### Bóng (shadow) — và vì sao không có trong token

Master chọn "bóng rất nhẹ". **Không khai báo được `DropShadow` trong `ResourceDictionary`**:
`DropShadow` thuộc `Microsoft.UI.Composition`, phải tạo bằng code và gán vào
`UIElement.Shadow`. Khai báo trong XAML làm `XamlCompiler` abort với `MSB3073` và
**không in ra thông báo lỗi** (đã thử, mất thời gian tìm nguyên nhân).

Cách làm thay thế đã dùng: card phẳng mặc định, **nổi lên khi rê chuột** — nền đổi
sáng nhẹ + viền đổi màu. Đây cũng là cách phân cấp quen thuộc trên desktop.

Có thể làm thật gần bóng bằng `Microsoft.UI.Composition` trong code-behind sau này
nếu Master thấy cần — hiện chưa làm vì nằm ngoài phạm vi 24.2.

### Màu card (thêm vào CẢ BA theme dictionary: Light, Dark, Default)

| Token | Light | Dark / Default |
|---|---|---|
| `MkVibeCardBorderBrush` | `#D8DEE6` | `#333B47` |
| `MkVibeCardHoverBrush` | `#FAFCFE` | `#2B323C` |
| `MkVibeCardPressedBrush` | `#EEF2F6` | `#222830` |

## 3. Style mới (MinecraftStyles.xaml)

| Style | TargetType | Dùng để |
|---|---|---|
| `MkVibeDisplayTextStyle` | TextBlock | 28 — tên instance ở hero |
| `MkVibeTitleTextStyle` | TextBlock | 20 — tiêu đề khối, tên màn |
| `MkVibeBodyTextStyle` | TextBlock | 14 — nội dung chính |
| `MkVibeLabelTextStyle` | TextBlock | 12 — nhãn phụ |
| `MkVibeCaptionTextStyle` | TextBlock | 12 — chi tiết nhỏ nhất (weight Normal) |
| `MkVibeCardStyle` | Border | card tĩnh |
| `MkVibeCardButtonStyle` | Button | card bấm được (có PointerOver/Pressed/Disabled) |
| `MkVibeCardSelectedStyle` | Border | card đang chọn (viền accent 2px) |
| `MkVibeSecondaryButtonStyle` | Button | nút phụ |

Tên cũ giữ làm alias `BasedOn` (dòng 229–232) nên **không chỗ nào phải sửa**:

```
229:    <Style x:Key="MkVibeTitleStyle" TargetType="TextBlock"
230:           BasedOn="{StaticResource MkVibeTitleTextStyle}" />
231:    <Style x:Key="MkVibeLabelStyle" TargetType="TextBlock"
232:           BasedOn="{StaticResource MkVibeLabelTextStyle}" />
```

## 4. Token cũ — đổi giá trị, giữ tên

Đúng như Master chốt. Grep toàn bộ `src/` (bỏ `obj/`):

| Token | Cũ | Mới | Chỗ dùng |
|---|---|---|---|
| `MkVibeBlockCorner` | 0 | **8** | 21 chỗ |
| `MkVibeBlockThickness` | 3 | **1** | 1 chỗ (`ModCard.xaml:333`) |
| `MkVibeBlockBorder` | 3 | **1** | **0 chỗ — token chết** |
| `MkVibeTitleSize` | 22 | **20** | **0 chỗ — token chết** |
| `MkVibeLabelSize` | 12 | 12 (không đổi) | **0 chỗ — token chết** |

Ba token cuối chỉ được khai báo trong `MinecraftTheme.xaml`, không nơi nào tham chiếu.
Vẫn giữ lại (Master chốt "giữ tên"), nhưng ghi ra ở đây để không ai tưởng là chúng
đang có tác dụng.

Lệnh đếm:

```
$ grep -rn "MkVibeBlockBorder\|MkVibeBlockThickness\|MkVibeBlockCorner\|MkVibeTitleSize\|MkVibeLabelSize" \
    src/ --include=*.xaml --include=*.cs | grep -v "/obj/" | grep -v "MinecraftTheme.xaml" | wc -l
22
```

## 5. Sửa lỗi phát sinh: tràn cửa sổ ở Settings

Sau khi đổi token, trang Settings tràn cửa sổ (8 section header × 8px thêm = ~64px).

Nguyên nhân: `MkVibeSectionHeaderStyle` bị nâng từ 14 → 20 (Title). Nhưng section
header là **nhãn nhỏ đứng trên nội dung**, không phải tiêu đề màn.

Đã hạ về Label 12, margin 16 → 12 (dòng 208–217):

```xml
<Style x:Key="MkVibeSectionHeaderStyle" TargetType="TextBlock">
    <Setter Property="FontFamily" Value="{ThemeResource MkVibeUiFont}" />
    <Setter Property="FontSize" Value="{ThemeResource MkVibeFontLabel}" />
    <Setter Property="FontWeight" Value="{ThemeResource MkVibeWeightLabel}" />
    <Setter Property="Foreground" Value="{ThemeResource MkVibeEmeraldBrush}" />
    <Setter Property="Margin" Value="0,0,0,12" />
    <Setter Property="TextWrapping" Value="Wrap" />
</Style>
```

Ảnh `05-settings.png` cho thấy trang vừa khít, không tràn.

## 6. Sửa lỗi hạ tầng: ảnh chụp bị cắt đáy (không phải do 24.2)

Trước khi đổi style, ảnh evidence bị cắt đáy **ngẫu nhiên giữa các lần chạy**. Đo
3 lần chạy liên tiếp với **cùng một code**: nội dung vẽ được lần lượt 700 / 660 / 634
hàng. Đây không phải hồi quy 24.2.

Đào tới nguyên nhân bằng cách đọc thẳng hình học cửa sổ qua Win32, không đoán:

```
frame=1100x700 client=1084x692 clientOrigin=164,186
```

→ Màn hình chỉ 1366x768. Client cao 692px nhưng đặt ở y=186 → **~110px đáy nằm ngoài
màn hình**, phần đó không được vẽ nên ảnh chụp thiếu.

Sửa:

| Nơi | Việc |
|---|---|
| `MainWindow.xaml.cs` | `Resize()` chuyển sang sau khi cửa sổ **kích hoạt** (trước đó WinUI ghi đè kích thước lúc activate) → thêm `EnforceStartupWindowSize()` + hook `Activated` |
| `UiSmokeFixture.cs` | Trước mỗi lần chụp: ép **cả kích thước lẫn vị trí** vào vùng làm việc (trừ taskbar), chờ Win32 xác nhận, ghi log `window-size.txt` |

Lưu ý: dời cửa sổ lúc app còn đang khởi tạo làm app **tự đóng sau ~2 giây** (đo
được). Nên lần gọi lúc launch chỉ ép kích thước, không dời vị trí.

### Kiểm chứng

4 lần chạy liên tiếp, 18 ảnh, **tất cả** vẽ đủ 700 hàng:

```
RUN 1  dir 20261204-163951  last-non-black rows: [699, 699, 699, 699, 699, 699]
RUN 2  dir 20261204-164015  last-non-black rows: [699, 699, 699, 699, 699, 699]
RUN 3  dir 20261204-164036  last-non-black rows: [699, 699, 699, 699, 699, 699]
RUN 4  dir 20261204-164206  (font probe) — ảnh wizard cũng 699
```

Log chi tiết: `screenshots-24.2/window-size-smoke.txt`.

## 7. Lỗi CÓ SẴN phát hiện khi soi ảnh — KHÔNG phải do 24.2

Lưới thẻ phiên bản trong wizard bị cắt hàng thứ hai. Đã so với ảnh **trước** 24.2
(`ui-smoke/20261204-155945/01-font-wizard-grid.png`): hàng đó **đã bị cắt sẵn**.

Nguyên nhân: `CreateInstanceDialog.xaml` khai `MaxHeight="720"` trong khi client cửa sổ
chỉ cao 692px → dialog cao hơn chỗ chứa. Không sửa ở 24.2 vì nằm ngoài phạm vi; sẽ
xử lý khi làm lại màn tạo instance (24.4).

## 8. Kiểm tra tự động

```
dotnet build Vaz.sln -c Debug     → Build succeeded. 0 Warning(s) 0 Error(s)
dotnet test tests/Vazer.Core.Tests → Passed! Failed: 0, Passed: 518
dotnet test tests/Vaz.UiTests      → Passed! Failed: 0, Passed: 6, Skipped: 0, Total: 6
```

UI smoke chạy lại sau khi đổi Caption 11 → 12 (2026-12-04 19:17–19:19):
`Passed! - Failed: 0, Passed: 6, Skipped: 0, Total: 6, Duration: 57 s`.
Lần chạy đầu (19:16) hỏng test wizard vì lưới version còn đang tải manifest Mojang
(`Đang tải danh sách version...`); chạy lại ngay sau đó pass — đúng hướng dẫn trong
`tests/Vaz.UiTests/README.md` (chạy lại một lần trước khi kết luận). Đây là độ trễ mạng,
không phải hồi quy giao diện.

Ảnh dùng trong gói này lấy từ hai lần chạy pass: `ui-smoke/20261204-191750`
(walkthrough 6 màn) và `ui-smoke/20261204-191806` (wizard/theme).

## 9. Danh sách ảnh

`docs/evidence/dot24/screenshots-24.2/`

| File | Nội dung |
|---|---|
| `01-main-window.png` | Cửa sổ chính sau khởi động |
| `02-instances.png` | Lưới thẻ instance — hệ card + badge viên thuốc + card đang chọn viền accent |
| `03-instance-detail.png` | Chi tiết instance — nút CHƠI ở dock đáy hiện đủ |
| `04-accounts.png` | Accounts |
| `05-settings.png` | Settings — vừa khít, không tràn |
| `06-notification-center.png` | Trung tâm thông báo |
| `07-wizard-step1.png` | Wizard bước 1 — lưới thẻ version (dải probe ẩn vì không đặt `VAZ_FONT_PROBE`) |
| `window-size-smoke.txt` | Log hình học cửa sổ của hai lần chạy pass (19:17 / 19:18) |

Hover card **không có ảnh tự động** — Master test tay (rê chuột vào thẻ instance:
nền sáng nhẹ + viền đổi màu).

## 10. Commit

| Commit | Nội dung |
|---|---|
| `f13f2ca` | 24.2 — sửa lỗi ảnh bị cắt đáy (cửa sổ nằm lọt ngoài màn hình) |
| `bf72802` | 24.2 — thang chữ 5 bậc + hệ card phẳng |

## Việc CHƯA làm trong 24.2

- Dải probe 14/20/32 vẫn còn trong `WizardStep1Version.xaml` (chỉ hiện khi
  `VAZ_FONT_PROBE=1`) — **chờ Master kết luận mục 12** rồi mới xoá.
- Chưa có bóng card thật (xem mục 2) — cân nhắc khi làm lại màn tạo instance.
- Lưới thẻ phiên bản trong wizard vẫn bị cắt — lỗi có sẵn, để mục 24.4.
- Hai màn trọng tâm (Tạo instance, Chi tiết instance) **chưa** dùng thang chữ mới —
  24.2 mới chỉ đặt nền token + style. Việc áp dụng thật nằm ở 24.4 / 24.6.
