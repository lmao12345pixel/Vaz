# Checklist đợt `<số đợt>` — `<tên ngắn>`

> Mẫu phiếu giao việc. Chép vào `docs/evidence/<đợt>/checklist.md` rồi điền.
> Điền đủ trước khi làm mục đầu tiên — thiếu đặc tả là nguyên nhân số 1 của làm sai hướng.
> Giữ NGUYÊN số thứ tự và nội dung các mục Master giao: không gộp, không tách, không đánh số lại.

## 1. Mục tiêu đợt

`<1–2 câu: đợt này xong thì người dùng thấy gì khác? Không phải "sửa code" mà là kết quả quan sát được.>`

## 2. Baseline đầu đợt (đo thật, không dùng số cũ)

| Gate | Lệnh | Kết quả |
|---|---|---|
| Build | `dotnet build Vaz.sln -c Debug` | `<0 error, ? warning>` |
| Test | `dotnet test Vaz.sln` | `<?/? pass>` |
| Static | `.\scripts\check.ps1 -Scope static` | `<PASSED / chi tiết>` |
| UI smoke (nếu đụng UI) | `dotnet test tests/Vaz.UiTests/Vaz.UiTests.csproj` | `<?/4 pass>` |

## 3. Danh sách mục

| # | Mục (nguyên văn Master giao) | Phạm vi được sửa | Tiêu chí xong (đo được) | Test tay | Commit | Trạng thái |
|---|---|---|---|---|---|---|
| 1 | `<nguyên văn>` | `<file/thư mục cụ thể>` | `<vd: banner lỗi biến mất; test 518/518>` | `<bấm gì → mong đợi gì>` | `<hash>` | ☐ |
| 2 |  |  |  |  |  | ☐ |

**Phạm vi KHÔNG sửa trong đợt này:** `<liệt kê: file WIP đang dở, phần ngoài yêu cầu...>`

## 4. Giả định đã chốt (khi đề bài mơ hồ)

| # | Điểm mơ hồ | Đã hỏi Master? | Giả định đang dùng |
|---|---|---|---|
| 1 | `<vd: "tối ưu" nghĩa là tốc độ hay code gọn?>` | `<có/không>` | `<chọn một, ghi lý do>` |

> Quy tắc: mơ hồ thì gom hỏi **một lần** ngay từ đầu. Không hỏi được thì ghi giả định ở đây rồi làm.

## 5. Nhật ký thực hiện

| Thời điểm | Mục | Việc đã làm | Bằng chứng (đường dẫn) |
|---|---|---|---|
|  |  |  |  |

## 6. Chốt đợt

- [ ] Đủ số mục Master giao, mỗi mục một commit, không sửa ngoài phạm vi
- [ ] Test ≥ baseline; build 0 warning (WinUI bật `TreatWarningsAsErrors`)
- [ ] `docs/evidence/<đợt>/report.md` đã ghi, chat tóm tắt ≤40 dòng
- [ ] Kịch bản test tay viết cho Master — **không tự ghi PASS**
- [ ] `git status` sạch phần thuộc đợt; phần WIP của người khác để nguyên
