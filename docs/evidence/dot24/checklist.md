# Checklist đợt 24 — đại tu "Tạo instance" + "Chi tiết instance"

> Master chốt sau 3 vòng grilling (D1–D7, E1–E7, F1–F6). Giữ NGUYÊN 14 mục nghiệm thu.
> Agent chỉ nộp ảnh chụp + bằng chứng; **không tự ghi PASS**.

## Phạm vi

Chỉ 2 màn: **Tạo instance** (gồm chế độ Đổi phiên bản) và **Chi tiết instance**.
Font đổi ở token chung (toàn app) vì là token dùng chung.

## Nghiệm thu (Master test tay)

| # | Mục | Trạng thái |
|---|---|---|
| 1 | Kéo cửa sổ hẹp → chuyển 1 cột, vẫn thấy nút Tạo | ☐ |
| 2 | Có instance "ABC", gõ "abc " → báo đỏ, có link, nút Tạo tắt | ☐ |
| 3 | Tạo xong vào chi tiết, thấy "Đang cài…", Chơi tắt rồi tự bật | ☐ |
| 4 | Ngắt mạng khi tạo → ở lại màn tạo, dữ liệu còn nguyên | ☐ |
| 5 | Bật công tắc Release, tìm snapshot → thấy "N bản bị ẩn" | ☐ |
| 6 | Mods trên 50 mục vẫn nhảy tới được Resource Packs và Shaders | ☐ |
| 7 | Menu "⋯": Xóa cuối, màu đỏ, hỏi xác nhận | ☐ |
| 8 | Rê chuột hoặc Tab vào thẻ version → hiện ngày | ☐ |
| 9 | Đang cài thì đóng app (và kill Task Manager) → mở lại "Chưa hoàn tất" + "Cài tiếp", Chơi tắt; Cài tiếp không tải lại file đã đủ | ☐ |
| 10 | Gạt Release rồi đóng mở app → giữ nguyên; xóa settings.json → mặc định bật | ☐ |
| 11 | Ngắt mạng ở trang chi tiết → banner + "Thử lại"; bật mạng, Thử lại → xong | ☐ |
| 12 | Mọi màn một font; chữ có dấu tiếng Việt đủ, không bị cắt | ☐ chờ Master |
| 13 | Đổi phiên bản: không ô tên, nút "Đổi phiên bản", version hiện tại nhãn "Đang dùng"; world/mods còn nguyên; dialog cũ không còn | ☐ |
| 14 | Gập Mods rồi vào lại hoặc đóng mở app → mọi khối mở | ☐ |

## Trạng thái các mục đã thi

| Mục | Trạng thái | Bằng chứng |
|---|---|---|
| 24.1 — Font toàn app | Đã thi, chờ Master duyệt 24.1b | `docs/evidence/dot24/font-evidence.md` |

### Commit của đợt 24.1

| Commit | Nội dung |
|---|---|
| `4d2816b` | 24.1 — thay font pixel bằng Segoe UI Variable, đổi tên token, xoá file font cũ |
| `b14a621` | 24.1b — gói bằng chứng: bản vẽ, ảnh màn hình, dòng token + grep |
| `0bf3655` | 24.1c — đánh dấu mục 12 checklist chờ Master kết luận |
| `fb9b1a4` | 24.1b vòng 2 — sửa 7 điểm Master nêu: 3 tầng bằng chứng dấu, ảnh wizard có lưới, so ảnh cũ cho lỗi cắt nút, token có fallback, grep thật, hoàn lại dot21 |
| `d3428d5` | 24.1b vòng 3 — sửa 2 chi tiết trong font-evidence (đường dẫn đầy đủ, 3 dòng dot21) |

## Quyết định còn áp dụng khi làm tiếp

- **Công tắc "Chỉ bản Release" mặc định BẬT ở CẢ HAI màn** (Tạo instance và Đổi phiên bản) — không có ngoại lệ.
- Font: token `MkVibeUiFont` = `Segoe UI Variable Text, Segoe UI`.
- Dải `TextBlock` 14/20/32 trong `WizardStep1Version.xaml` chỉ hiện khi `VAZ_FONT_PROBE=1` — xoá sau khi Master duyệt mục 12.
- Hàng nút màn chi tiết bị cắt ("Insta…") là lỗi có sẵn từ trước đổi font, không phải do font — sửa khi làm lại trang chi tiết.

## Thứ tự thi công

1. Nền: font (bỏ pixel font) + thang chữ + hệ card.
2. Icon loader chính thức 256px + sửa chuỗi "1.21.x".
3. Light theme.
4. Màn tạo instance (1 màn, 2 cột) + chế độ Đổi phiên bản.
5. Trạng thái cài: Đang cài → Lỗi/Chưa hoàn tất → Cài tiếp (dùng chung 2 lối vào).
6. Trang chi tiết (scroll 1 trang, 3 khối gập được, hero 1 nút + menu "⋯").
