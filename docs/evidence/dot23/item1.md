# Đợt 23 · Mục 1 — Tạo instance không chặn UI thread

## Triệu chứng Master báo

Tạo instance bằng Vanilla (có mạng hay không mạng) → app "Not Responding".

## Nguyên nhân gốc (đo, không đoán)

`VanillaInstaller.InstallAsync` gọi thẳng `_launcher.InstallAsync(...)` (CmlLib) từ chuỗi
gọi bắt đầu ở UI thread. CmlLib thực hiện kiểm tra file + tải + giải nén **đồng bộ trên
luồng gọi** → UI thread bị chặn suốt quá trình.

Bằng chứng đo: probe `tests/Vaz.UiTests/HangProbeTests.cs` đọc một thuộc tính UIA mỗi
500ms trong lúc tạo instance; lần đọc > 1.5s tính là đóng băng.

| | Trước sửa | Sau sửa |
|---|---|---|
| Thời gian chạy | 306.9s | 300.4s |
| Số mẫu đo | 37 | 388 |
| Số lần đóng băng | **1 lần, kéo dài 301.2s** | **0** |
| Độ trễ đọc lớn nhất | 4.04s (timeout) | 0.00s |

Bằng chứng gốc: `docs/evidence/ui-smoke/20261204-141714/hang-probe.md` (trước) và
`docs/evidence/ui-smoke/20261204-142537/hang-probe.md` (sau). Cùng version 26.3, cùng máy.

## Thay đổi

| File | Sửa gì |
|---|---|
| `src/Vazer.Core/Loaders/VanillaInstaller.cs` | `Task.Run` quanh `InstallAsync`; `byteProgress` nối thật (đo byte, hiện `x MB / y MB`); `fileProgress` chỉ ghi log để hai nguồn không tranh nhau % |
| `src/Vazer.Core/Loaders/FabricInstaller.cs` | `Task.Run` quanh `CmlLibFabric.Install` — cùng loại lỗi |
| `src/Vazer.Core/Loaders/QuiltInstaller.cs` | `Task.Run` quanh `CmlLibQuilt.Install` — cùng loại lỗi |
| `tests/Vaz.UiTests/HangProbeTests.cs` | Probe đo đóng băng (chỉ chạy khi `VAZ_HANG_PROBE=1`) |

Forge/NeoForge không cần sửa: chúng dùng `Process.WaitForExitAsync` — đã bất đồng bộ đúng.

## Ghi chú

- Hai `Progress<T>` được tạo trên UI thread trước khi vào `Task.Run`, nên callback vẫn
  marshal về UI — không có rủi ro cập nhật binding từ thread nền.
- `TotalBytes = 0` ở giai đoạn chuẩn bị → `Percent = -1` (thanh vô định), đúng thỏa thuận Q16.
- Chưa chụp được ảnh thanh tiến trình đang chạy theo byte: mọi version chưa cài thử trong
  phiên đo đều tải xong trong ~20 giây (version cũ/nhỏ). Master xác nhận bằng mắt ở lần test tay.
- 7 instance do probe tạo đã xóa; còn đúng 5 instance của Master.
