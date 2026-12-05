# Bằng chứng font — đợt 24.1

> Agent chỉ nộp ảnh + output lệnh. **Mục 12 checklist chưa đánh PASS — chờ Master kết luận.**

## 1. Dòng token font

Nguồn: `src/Vaz.WinUI/Resources/MinecraftTheme.xaml`

```xml
<FontFamily x:Key="MkVibeUiFont">Segoe UI Variable Text, Segoe UI</FontFamily>
```

Giá trị gồm hai font: `Segoe UI Variable Text` (Windows 11), dự phòng `Segoe UI` (Windows 10 không có biến thể Variable thì tự lùi).

## 2. Grep — output thật

Lệnh (chạy trong `C:\OptizimeProject\Vaz`):

```
$ grep -rn "PressStart2P\|Press Start 2P\|MkVibePixelFont\|Minecraftia" src tests .editorconfig --exclude-dir=obj --exclude-dir=bin
exit=1 (1 = 0 kết quả)
```

```
$ grep -rn "PressStart2P\|Press Start 2P\|MkVibePixelFont\|Minecraftia" --include=*.csproj .
exit=1 (1 = 0 kết quả)
```

```
$ grep -rn "PressStart2P\|Press Start 2P\|MkVibePixelFont\|Minecraftia" . \
    --exclude-dir=.git --exclude-dir=obj --exclude-dir=bin \
    --exclude=font-evidence.md --exclude-dir=dot21
exit=1 (1 = 0 kết quả)
```

`exit=1` của grep = **không tìm thấy dòng nào**.

### Hai chỗ bị loại trừ — và vì sao

| Chỗ bị loại | Lý do |
|---|---|
| `docs/evidence/dot24/font-evidence.md` (chính file này) | File này phải nhắc tên font cũ để làm bằng chứng, nếu không loại thì grep tự khớp chính nó. |
| `docs/evidence/dot21/` | **Báo cáo lịch sử của đợt 21**, ghi trạng thái lúc đợt 21 còn đang dùng font pixel. Sửa lại tài liệu lịch sử là viết sai quá khứ — Master yêu cầu hoàn lại. 3 dòng còn lại: `docs/evidence/dot21/minecraft-vibe-report.md:39`, `:104`, `:105`. |

Ngoài `dot21`, không còn tham chiếu nào ở tài liệu lịch sử nào khác.

### Trạng thái thư mục font

```
$ ls -A src/Vaz.WinUI/Assets/Fonts/ | wc -l
0
```

Thư mục rỗng — file font cũ đã xoá, không còn gì để tham chiếu.

## 3. Ba tầng bằng chứng về dấu tiếng Việt

Chuỗi thử: `Ắ Ề Ợ ữ Ặ Ỡ ằ ệ ộ`

### Tầng 1 — chuỗi trong ô nhập khớp chuỗi gốc

Log từ probe (`font-probe-log.txt` cạnh ảnh):

```
[textbox] gốc      = "Ắ Ề Ợ ữ Ặ Ỡ ằ ệ ộ"
[textbox] nhập được= "Ắ Ề Ợ ữ Ặ Ỡ ằ ệ ộ"
[textbox] khớp     = CÓ
[textbox] độ dài   = gốc 17 / nhập 17
[textbox] [0]  nhập=Ắ (U+1EAE)  gốc=Ắ (U+1EAE)  =
[textbox] [2]  nhập=Ề (U+1EC0)  gốc=Ề (U+1EC0)  =
[textbox] [4]  nhập=Ợ (U+1EE2)  gốc=Ợ (U+1EE2)  =
[textbox] [6]  nhập=ữ (U+1EEF)  gốc=ữ (U+1EEF)  =
[textbox] [8]  nhập=Ặ (U+1EB6)  gốc=Ặ (U+1EB6)  =
[textbox] [10] nhập=Ỡ (U+1EE0)  gốc=Ỡ (U+1EE0)  =
[textbox] [12] nhập=ằ (U+1EB1)  gốc=ằ (U+1EB1)  =
[textbox] [14] nhập=ệ (U+1EC7)  gốc=ệ (U+1EC7)  =
[textbox] [16] nhập=ộ (U+1ED9)  gốc=ộ (U+1ED9)  =
```

17/17 ký tự khớp, đúng code point. Loại trừ được giả thuyết "lỗi nhập/đọc".

### Tầng 2 — chụp phóng to ô nhập

`screenshots/11-font-zoom-input.png` — ô nhậm phóng 3x. Nét dấu vẽ đủ, không có ký tự nào bị cắt ở đáy ô.

### Tầng 3 — cùng chuỗi ở 3 cỡ chữ

Ba `TextBlock` cùng nội dung, khác cỡ, đặt ngoài ô nhập để loại trừ chuyện chữ bị cắt đáy ô:

| Cỡ | Ảnh | Chấm dưới của Ợ / Ặ / ệ / ộ |
|---|---|---|
| 14 | `screenshots/08-font-size-14.png` | Có, nhưng mờ — nét dưới chỉ vài pixel, xem ở ảnh toàn cảnh thì dễ tưởng như mất |
| 20 | `screenshots/09-font-size-20.png` | Có, rõ hơn cỡ 14 |
| 32 | `screenshots/10-font-size-32.png` | Rõ ràng, tách bạch khỏi thân chữ |

Ở cỡ 32 nhìn rõ: Ợ, Ặ, ệ, ộ đều có chấm dưới; dấu trên của Ắ, Ặ, Ỡ, ằ, ộ cũng đủ.

**Điểm Master nêu trong lượt trước — "thiếu chấm dưới ở Ợ, Ặ, ệ, ộ" — có thể là do ảnh cũ chụp ở cỡ nhỏ nên nét dưới mờ, không phải thiếu glyph.** Tầng 1 cho thấy chuỗi trong ô đúng từng ký tự, tầng 3 cho thấy glyph ở cỡ 32 có đủ nét. Kết luận cuối cùng vẫn để Master.

## 4. Ảnh trong `screenshots/`

| File | Nội dung |
|---|---|
| `01-instances.png` | Màn Instances — font mới, dấu tiếng Việt đủ |
| `02-instance-detail.png` | Màn chi tiết instance |
| `03-accounts.png` | Màn Accounts |
| `04-settings.png` | Màn Settings |
| `05-notification-center.png` | Màn thông báo |
| `06-font-wizard-grid.png` | Wizard **có lưới version** (26.3 / 26.2 / 26.1.2) + dải dấu 3 cỡ |
| `07-font-wizard-typed.png` | Wizard sau khi gõ dòng dấu vào ô tìm |
| `08-font-size-14.png` | Phóng to dòng dấu ở cỡ 14 |
| `09-font-size-20.png` | Phóng to dòng dấu ở cỡ 20 |
| `10-font-size-32.png` | Phóng to dòng dấu ở cỡ 32 |
| `11-font-zoom-input.png` | Phóng to ô nhậm sau khi gõ dòng dấu |

## 5. Lỗi cắt chữ ở hàng nút màn chi tiết — không phải do đổi font

`02-instance-detail.png` cho thấy hàng nút bên phải bị cắt ("Insta…"). Đã so với ảnh **trước** khi đổi font:

| Ảnh | Thời điểm | Kết quả |
|---|---|---|
| `docs/evidence/ui-smoke/20261203-165425/03-instance-detail.png` | 03/12 — font pixel | Cũng bị cắt "Insta…" |
| `docs/evidence/ui-smoke/20261204-152810/03-instance-detail.png` | 04/12 — font pixel | Cũng bị cắt "Insta…" |
| `docs/evidence/ui-smoke/20261204-154059/03-instance-detail.png` | 04/12 — font mới | Cũng bị cắt "Insta…" |

Cả 3 ảnh giống nhau → lỗi có sẵn từ trước, **không phải do đổi font**. Nguyên nhân: hàng nút nằm trong `StackPanel` không xuống dòng, cửa sổ hẹp thì phần cuối tràn ra ngoài. Chưa sửa (ngoài phạm vi đợt 24.1, sẽ gộp vào đợt làm lại trang chi tiết).

## 6. Kết quả chạy

| Hạng mục | Kết quả |
|---|---|
| Build `Vaz.sln` | 0 warning / 0 error |
| `dotnet test` (lõi) | 518/518 |
| UI smoke | 1/1 |
| Font probe (`VAZ_FONT_PROBE=1`) | 1/1 |

Dải `TextBlock` 14/20/32 trong `WizardStep1Version.xaml` và `FontProbeTests.cs` đã được xoá sau khi Master kết luận mục 12 Đạt (commit 24.2 probe removal). Số probe 1/1 ở trên là kết quả lịch sử của lần chạy trước khi xoá.
