# Vaz.UiTests — tool test giao diện

Chạy app thật (`Vaz.WinUI.exe`), bấm qua các màn hình chính, chụp ảnh từng bước, và báo
lỗi nếu màn hình không mở được hoặc app ghi lỗi vào `crash.txt`.

Dùng **FlaUI** (điều khiển app qua Windows UI Automation) + **xUnit**.

---

## Chạy

```powershell
# 1. Build app trước (tool chạy trên bản build, không tự build)
dotnet build Vaz.sln -c Debug

# 2. Chạy tool
dotnet test tests/Vaz.UiTests/Vaz.UiTests.csproj
```

Kết quả:

- Dòng `Passed!` / `Failed!` trong console (4 test, ~1 phút).
- Ảnh chụp: `docs/evidence/ui-smoke/<ngày-giờ>/` (mỗi test một thư mục riêng).
- Mở `docs/evidence/ui-smoke/<ngày-giờ>/index.html` để xem toàn bộ ảnh theo thứ tự.

Chạy lại sau mỗi lần sửa giao diện. Không cần cấu hình gì thêm.

---

## 4 test — mỗi test một app riêng

| # | Test | Kiểm gì |
|---|---|---|
| 1 | **Chuông thông báo + DND** | Bật/tắt DND, mở/đóng trung tâm thông báo, không crash |
| 2 | **Walkthrough 6 màn hình** | Instances → chi tiết instance (nhãn loader) → Accounts → Settings → thông báo |
| 3 | **Wizard tạo instance 3 bước** | Chọn version thật → Vanilla (không cần mạng) → đặt tên → **HỦY ở bước 3** (không tạo instance rác) |
| 4 | **Đổi theme + accent** | Sáng → Obsidian → trả về theme đã lưu; accent best-effort (xem dưới) |

Mỗi test đều kiểm **không có dòng lỗi mới trong `crash.txt`**.

Test 2 (walkthrough) chạy trong **collection riêng, app riêng** — app mới hoàn toàn,
không dính state của test khác. Ba test còn lại dùng chung một app (thứ tự ép bằng
`UiTestOrderer`, đổi theme luôn chạy cuối).

---

## Nó KHÔNG kiểm cái gì

Nói rõ để không ỷ lại:

- **Không đánh giá giao diện đẹp hay xấu.** Không so sánh ảnh, không kiểm màu, không kiểm bố cục.
- **Không cài mod thật / chạy game thật** (cần mạng + GPU, dễ đỏ vì lý do ngoài code).
- **Đổi accent là best-effort** — ListView accent có ảo hóa, item ngoài viewport không tồn tại
  trong UIA. Nếu bỏ qua, tool ghi `accent-skipped.txt` vào thư mục ảnh. Kiểm accent bằng tay:
  Settings → Giao diện → bấm màu (5 giây).
- **Không thay thế việc Master nhìn bằng mắt.** Nó trả lời "có mở được không, có treo không",
  không trả lời "dùng có thích không".

---

## Vì sao không nằm trong `Vaz.sln`

Cố ý. Nếu thêm vào solution, `dotnet test Vaz.sln` (lệnh đang dùng cho 518 test lõi) sẽ
kéo theo tool này và **cần desktop session** — CI không có, sẽ đỏ. Tách riêng để:

- `dotnet test Vaz.sln` vẫn là 518 test thuần logic, chạy được ở đâu cũng được.
- Tool này chạy riêng khi cần, trên máy có màn hình.

Đánh đổi: lỗi biên dịch trong project này không bị CI bắt. Chấp nhận, vì nó chỉ được
sửa khi có người sửa giao diện.

---

## Hiểu biết về WinUI UIA (đo thực 2026-12-02) — đọc trước khi sửa test

Tool này tồn tại xung quanh mấy hành vi lạ của WinUI 3 với UI Automation. Đã đo bằng chứng,
không phỏng đoán:

1. **Flyout thông báo mở → cây UIA của cửa sổ bị cắt còn ~10 phần tử** (titlebar + popup).
   Tra cứu theo TÊN vào nội dung app trả về rỗng. Đóng flyout bằng **cú click chuột ra
   ngoài** (light-dismiss) → cây hồi phục đầy đủ (3 → 157 phần tử). Invoke chuông lần 2
   **không** đóng được flyout.
2. **Đổi theme → cây UIA bị cắt và KHÔNG hồi phục** (đo 12 giây vẫn chết). Cách vượt:
   **giữ sẵn element** combo theme từ trước khi đổi — element đã giữ vẫn hoạt động sau khi
   cây dựng lại. Test theme dùng cách này cho cả 3 lần chọn.
3. **Chuyển bước wizard cắt cây y như đổi theme** — hồi phục được bằng chu kỳ mở+đóng
   flyout thông báo **khi dialog còn mở**; sau khi đóng dialog thì không hồi phục được nữa.
4. **Chu kỳ chuông trên cây còn SỐNG lại tự cắt cây** — `RecoverTree()` chỉ hành động khi
   cây thật sự chết, không bao giờ "phòng	han".
5. **xUnit v2 xếp test theo thứ tự khai báo trong file**, không phải tên method.
   `ITestCaseOrderer` phải gắn trên **từng test class** — gắn trên collection không có hiệu lực.
6. **App lưu trang cuối**, có thể khởi động ngay trên trang Settings — lần điều hướng đầu
   chờ tới 35s cho trang kịp quét Java.
7. **Grid thường (không có peer) không bao giờ thấy trong UIA** — tìm phần tử con có peer
   (nút `CardButton`) thay vì tìm container.
8. `LegacyIAccessible.DoDefaultAction` có thể ném `InvalidOperationException` tức thì trên
   một số nút WinUI — helper `Open()`/`OpenItem()` bắt lỗi từng bước: Invoke → Legacy → chuột.

---

## Khi test đỏ

Thông báo lỗi đã ghi rõ màn hình nào, thiếu phần tử gì, và đường dẫn thư mục ảnh.
Trình tự xử lý:

1. Mở `index.html` xem ảnh bước bị đỏ và bước ngay trước nó.
2. Nếu ảnh cho thấy app đang ở màn hình khác → điều hướng hỏng, không phải test hỏng.
3. Nếu ảnh trắng/đen → cửa sổ không lên trước, chạy lại khi không có app khác che.
4. Nếu có `new-crash-log.txt` → đọc file đó, đó là lỗi thật của app.
5. Chạy lại một lần trước khi kết luận — UIA có race nhẹ với lúc app bận nạp trang.

---

## Ghi chú kỹ thuật

- FlaUI 5.0.0 phát hành cho .NET Framework nên NuGet cảnh báo `NU1701`; đã tắt cảnh báo
  này trong `.csproj` vì đã chạy thật được trên `net8.0-windows`.
- Ảnh chụp phải đưa cửa sổ lên trước (`BringToFront`). Không làm vậy, FlaUI chụp theo
  vùng màn hình và có thể ra ảnh của ứng dụng khác đang che — đã từng xảy ra.
- Tool tự tắt mọi tiến trình `Vaz.WinUI` trước khi chạy, để không dính cửa sổ cũ.
- `xunit.runner.json` tắt song song hóa: các collection chạy tuần tự, không giành chuột.
