# Vaz.UiTests — tool test giao diện

Chạy app thật (`Vaz.WinUI.exe`), bấm qua 6 màn hình chính, chụp ảnh từng bước, và báo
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

- Dòng `Passed!` / `Failed!` trong console.
- Ảnh chụp: `docs/evidence/ui-smoke/<ngày-giờ>/`
- Mở `docs/evidence/ui-smoke/<ngày-giờ>/index.html` để xem toàn bộ ảnh theo thứ tự.

Chạy lại sau mỗi lần sửa giao diện. Không cần cấu hình gì thêm.

---

## Nó kiểm cái gì

| Bước | Kiểm | Ảnh |
|---|---|---|
| 01 | App khởi động, có cửa sổ tên chứa "Vazer", UI thread trả lời | `01-main-window.png` |
| 02 | Trang Instances render, `InstanceGrid` có ít nhất 1 thẻ | `02-instances.png` |
| 03 | Bấm thẻ instance → **thật sự chuyển sang trang chi tiết**, và **nhãn loader hiện ra** | `03-instance-detail.png` |
| 04 | Trang Accounts mở được | `04-accounts.png` |
| 05 | Trang Settings mở được | `05-settings.png` |
| 06 | Bấm chuông → trung tâm thông báo mở | `06-notification-center.png` |
| 07 | Không có dòng lỗi mới trong `%APPDATA%\Vazer\crash.txt` | `new-crash-log.txt` nếu có |

Bước 03 là bước quan trọng nhất: nó bắt đúng lỗi "bấm vào instance mà trang không mở"
và kiểm nhãn loader — thứ vừa được sửa từ `task.Wait()` sang bất đồng bộ.

---

## Nó KHÔNG kiểm cái gì

Nói rõ để không ỷ lại:

- **Không đánh giá giao diện đẹp hay xấu.** Không so sánh ảnh, không kiểm màu, không kiểm bố cục.
- **Không kiểm luồng cài mod / tạo instance** (cần mạng, dễ đỏ vì lý do ngoài code).
- **Không kiểm nội dung chữ có đúng không** — chỉ kiểm thành phần chính có hiện.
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

## Khi test đỏ

Thông báo lỗi đã ghi rõ màn hình nào, thiếu phần tử gì, và đường dẫn thư mục ảnh.
Trình tự xử lý:

1. Mở `index.html` xem ảnh bước bị đỏ và bước ngay trước nó.
2. Nếu ảnh cho thấy app đang ở màn hình khác → điều hướng hỏng, không phải test hỏng.
3. Nếu ảnh trắng/đen → cửa sổ không lên trước, chạy lại khi không có app khác che.
4. Nếu có `new-crash-log.txt` → đọc file đó, đó là lỗi thật của app.

---

## Ghi chú kỹ thuật

- FlaUI 5.0.0 phát hành cho .NET Framework nên NuGet cảnh báo `NU1701`; đã tắt cảnh báo
  này trong `.csproj` vì đã chạy thật được trên `net8.0-windows`.
- Ảnh chụp phải đưa cửa sổ lên trước (`BringToFront`). Không làm vậy, FlaUI chụp theo
  vùng màn hình và có thể ra ảnh của ứng dụng khác đang che — đã từng xảy ra.
- Tool tự tắt mọi tiến trình `Vaz.WinUI` trước khi chạy, để không dính cửa sổ cũ.
