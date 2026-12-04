# Checklist đợt `23` — sửa 3 lỗi luồng tạo instance

> Mẫu phiếu giao việc. Chép vào `docs/evidence/<đợt>/checklist.md` rồi điền.
> Điền đủ trước khi làm mục đầu tiên — thiếu đặc tả là nguyên nhân số 1 của làm sai hướng.
> Giữ NGUYÊN số thứ tự và nội dung các mục Master giao: không gộp, không tách, không đánh số lại.

## 1. Mục tiêu đợt

Tạo instance không còn làm app "not responding"; Vanilla bật nút Tiếp tục ngay; Fabric bản mới nhất hoặc chạy được, hoặc bị chặn kèm thông báo rõ.

## 2. Baseline đầu đợt (đo thật, không dùng số cũ)

| Gate | Lệnh | Kết quả |
|---|---|---|
| Build | `dotnet build Vaz.sln -c Debug` | 0 error, 0 warning |
| Test | `dotnet test Vaz.sln` | 518/518 pass |
| Static | `.\scripts\check.ps1 -Scope static` | PASSED (12/12 agent, đo 2026-12-03) |
| UI smoke | `dotnet test tests/Vaz.UiTests/Vaz.UiTests.csproj` | 4/4 pass (lần 2; lần 1 có 1 flake — đã ghi ở README) |

## 3. Danh sách mục

| # | Mục (nguyên văn Master giao) | Phạm vi được sửa | Tiêu chí xong (đo được) | Test tay | Commit | Trạng thái |
|---|---|---|---|---|---|---|
| 1 | Tạo instance bằng Vanilla (có mạng và không mạng) làm app "not responding" — sửa treo, có thanh tiến trình theo byte, không cẩu thả | `Loaders/VanillaInstaller.cs`, `Instances/InstanceCreationService.cs`, `ViewModels/CreateInstanceViewModel.cs`, `Controls/WizardStep3Confirm.*` | Không còn "Not Responding" suốt quá trình tạo; thanh tiến trình chạy theo byte; giai đoạn cài loader (Forge/NeoForge) chạy vô định | Probe đo: 301.2s đóng băng → 0; xem `item1.md` | `d0d4a1e`* | ☑ xong, chờ Master duyệt ảnh |
| 2 | A4: bấm **Vanilla** ở bước chọn loader phải bật nút Tiếp tục **ngay**, không chờ mạng | `Views/Controls/WizardStep2Loader.xaml.cs` | Bấm Vanilla → nút bật trong ≤200ms, không phụ thuộc mạng | Ngắt mạng, bấm Vanilla | — | ☐ |
| 3 | Fabric bản mới nhất lỗi khi chơi — điều tra; nếu do thư viện ngoài thì chặn chọn + báo "chưa hỗ trợ" | `Loaders/FabricInstaller.cs`, `Views/Controls/WizardStep2Loader.xaml.cs`, `VersionService` | Tái hiện được lỗi, ghi rõ nguyên nhân; hoặc chạy được, hoặc bị chặn kèm thông báo version chưa hỗ trợ | Tạo Fabric với version mới nhất, chơi thử | — | ☐ |

**Phạm vi KHÔNG sửa trong đợt này:** giao diện wizard (đợt 24), font, icon, hệ card, light theme, Settings/Account. Không đụng 9 instance thật của Master — instance test đặt tên `_uitest-*` và xóa sau khi xong.

## 4. Giả định đã chốt (khi đề bài mơ hồ)

| # | Điểm mơ hồ | Đã hỏi Master? | Giả định đang dùng |
|---|---|---|---|
| 1 | "Không cẩu thả" nghĩa là gì | có (22 câu hỏi đã chốt) | Có thanh tiến trình thật theo byte, không giả lập; xong mục nào chụp ảnh + bằng chứng + giải thích 2 dòng để Master duyệt |
| 2 | Được tạo instance thật để tái hiện | có (Q21) | Tạo `_uitest-*`, xóa sau khi xong, không đụng dữ liệu thật |

> Quy tắc: mơ hồ thì gom hỏi **một lần** ngay từ đầu. Không hỏi được thì ghi giả định ở đây rồi làm.

## 5. Nhật ký thực hiện

| Thời điểm | Mục | Việc đã làm | Bằng chứng (đường dẫn) |
|---|---|---|---|
| 2026-12-04 | — | Baseline: build 0 warning, 518/518, UI smoke 4/4 | — |
| 2026-12-04 | 1 | Đọc đường tạo instance: `VanillaInstaller` gọi `_launcher.InstallAsync` trực tiếp từ UI thread, `ByteProgress` là no-op | `docs/evidence/dot23/` |

## 6. Chốt đợt

- [ ] Đủ số mục Master giao, mỗi mục một commit, không sửa ngoài phạm vi
- [ ] Test ≥ baseline; build 0 warning (WinUI bật `TreatWarningsAsErrors`)
- [ ] `docs/evidence/<đợt>/report.md` đã ghi, chat tóm tắt ≤40 dòng
- [ ] Kịch bản test tay viết cho Master — **không tự ghi PASS**
- [ ] `git status` sạch phần thuộc đợt; phần WIP của người khác để nguyên
