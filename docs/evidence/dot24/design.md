# Bản vẽ đợt 24 — "Tạo instance" + "Chi tiết instance"

> Chốt qua 3 vòng grilling với Master. Đây là nguồn sự thật duy nhất cho phần thiết kế;
> mọi thay đổi sau này phải sửa file này trước rồi mới sửa code.

## 0. Hướng chung

| Mã | Quyết định |
|---|---|
| D1 | **Phẳng hiện đại**: bo góc, bóng mờ nhẹ, chữ thường. Bỏ viền dày 3px + font pixel. Chất Minecraft giữ bằng màu và ảnh phiên bản |
| D2 | **Thoáng**: ít chữ, nhiều khoảng trắng, mỗi màn một việc. Đọc 3 giây phải hiểu |
| D3 | Màn tạo **một màn duy nhất** — bỏ bước xác nhận |
| D4 | Trang chi tiết **scroll một trang**, chia khối có tiêu đề — bỏ tab |
| D5 | Nút **Chơi** cố định trong hero, to nhất màn |
| D6 | Ảnh bìa instance = **ảnh minh hoạ block theo version** (dùng lại bộ ảnh của wizard) |
| D7 | **Light theme làm cùng đợt**, không để sau |

## 1. Màn tạo instance

### Bố cục (E1)

```
┌───────────────────────────────────────────────────────────────┐
│  Tạo instance mới                                    [×]      │
├──────────────────────────────────┬────────────────────────────┤
│  [🔍 Tìm version…        ] [◉ Chỉ Release]  │  Mod Loader      │
│                                  │  ┌────┐┌────┐┌────┐        │
│  ┌────────┐ ┌────────┐ ┌──────┐  │  │Van ││Fab ││Quilt│  …    │
│  │ ảnh bìa│ │ ảnh bìa│ │ ảnh  │  │  └────┘└────┘└────┘        │
│  │ 26.3   │ │ 26.2   │ │ …    │  │                            │
│  │Release │ │Release │ │      │  │  Tên instance              │
│  │ Đã cài │ │        │ │      │  │  [ Vanilla 26.3        ]   │
│  └────────┘ └────────┘ └──────┘  │  ⚠ trùng tên → đỏ + link   │
│                                  │  ─────────────────────     │
│  (lưới cuộn)                     │  Tóm tắt: 26.3 · Vanilla   │
│                                  │  ~214 MB · Java 21         │
│                                  │  [    Tạo instance    ]    │
└──────────────────────────────────┴────────────────────────────┘
```

- Trái 70% (lưới + tìm kiếm), phải 30%, **tối thiểu 320px**, dính khi cuộn.
- Cửa sổ **dưới ~900px** → xếp 1 cột, nút Tạo **dính đáy**.

### Thẻ version (E2)

Ảnh bìa · số version · loại (Release/Snapshot) · nhãn **Đã cài**.
**Không hiện ngày** — ngày chỉ hiện khi rê chuột hoặc Tab vào thẻ.
"Đã cài" = **file game đã tải**, khác "đã có instance".

### Lọc (E3)

- Công tắc **Chỉ bản Release**, mặc định bật, **nhớ trạng thái** (`settings.json`, ghi ngay khi gạt).
- File thiếu/hỏng → mặc định bật. Dùng chung cho cả màn Tạo và Đổi phiên bản.
- Lọc ra 0 kết quả → hiện "Có N bản Snapshot bị ẩn – **Hiện**".
- Mặc định chọn **Release mới nhất lấy từ danh sách**, không hardcode số version.

### Trạng thái sau khi bấm Tạo (E4, F1, F3)

**Master chốt:**

1. Bấm **Tạo** hợp lệ → **tạo instance ngay** + mở trang chi tiết với **"Đang cài…"**. Không chờ cài xong mới mở trang chi tiết.
2. **Mọi lỗi cài** hiện **banner + "Thử lại"** ở trang chi tiết. Không quay về màn tạo khi lỗi xảy ra sau khi instance đã được ghi.
3. Chỉ lỗi xảy ra **trước khi instance được ghi** thì ở lại màn tạo + giữ dữ liệu đã nhập. Lỗi trước khi ghi: **tên sai**, **không lấy được danh sách version**, **không ghi được thư mục**.

```
Bấm Tạo hợp lệ → instance đã ghi → mở trang chi tiết + "Đang cài…"
               → xong → trang chi tiết (Chơi bật)
               → lỗi cài → trang chi tiết + banner + "Thử lại"

Lỗi trước khi instance được ghi:
   tên sai | không lấy được danh sách version | không ghi được thư mục
   → ở lại màn tạo + giữ nguyên dữ liệu đã nhập
```

- Trang chi tiết hiện **"Đang cài…"** + tiến độ; **nút Chơi tắt** đến khi xong.
- Trạng thái **"chưa hoàn tất" ghi ngay khi bắt đầu cài** → tắt đột ngột (Task Manager, mất điện) vẫn tính.
- File đang tải để dạng tạm; **"Cài tiếp" chỉ tải file thiếu/hỏng**, không tải lại từ đầu.
- Đóng app lúc đang cài → hỏi **"Thoát (tạm dừng cài) / Ở lại"**.
- Instance chưa hoàn tất: nhãn rõ, Chơi tắt, vẫn xóa được trong menu "⋯".
- **Mọi lỗi cài** khi đang ở trang chi tiết → **banner + "Thử lại" tại chỗ**, nói nguyên nhân bằng tiếng thường
  (mất mạng / đầy ổ đĩa / file hỏng) + xác nhận dữ liệu còn.
- "Thử lại" và "Cài tiếp" **dùng chung một cơ chế**: Đang cài → Lỗi/Chưa hoàn tất → Cài tiếp.

### Tên instance (E5)

- Chặn trùng tên: **so sánh không phân biệt hoa thường, bỏ khoảng trắng đầu/cuối**.
- Chặn ký tự cấm Windows `\ / : * ? " < > |`, tên `CON/NUL/…`, dấu chấm cuối.
- Báo đỏ ngay dưới ô, kèm link **"Mở instance đó"**; nút Tạo tắt khi có lỗi.
- **Không** tự thêm hậu tố (#2).

### Chế độ Đổi phiên bản (F5)

- Dùng **chung màn**, tham số chế độ. Ẩn ô tên, bỏ kiểm tra trùng tên.
- Tiêu đề "Đổi phiên bản cho {tên}", nút **"Đổi phiên bản"**.
- Version hiện tại có nhãn **"Đang dùng"**; chọn lại đúng version đó → nút tắt.
- Cảnh báo nhẹ "Mods hiện có có thể không tương thích"; world/mods **không bị xóa**.
- Xong → về trang chi tiết, dùng chung luồng cài/lỗi.
- **Xóa dialog cũ khỏi code**, không chạy song song.

## 2. Trang chi tiết instance

### Bố cục (D4, D5, E6, E7)

- **Nút Tạo nằm ở đáy hộp thoại.**

```
┌───────────────────────────────────────────────────────────────┐
│  ┌──────────┐   Vanilla 26.3                    [ ▶ Chơi ]  ⋯ │
│  │ ảnh bìa  │   Release · Vanilla · Java 21 · 1.2 GB          │
│  └──────────┘   [Đang cài… ▓▓▓▓░░ 62%]                        │
├───────────────────────────────────────────────────────────────┤
│  Mods (12)                                              ⌄     │
│   … 10 dòng đầu …                              [Xem tất cả]   │
├───────────────────────────────────────────────────────────────┤
│  Resource Packs (3)                                     ⌄     │
├───────────────────────────────────────────────────────────────┤
│  Shaders (0)                                            ⌄     │
│   Chưa có shader nào.                          [+ Thêm]       │
└───────────────────────────────────────────────────────────────┘
```

- Khối theo thứ tự **Mods → Resource Packs → Shaders**, mỗi khối: tiêu đề + số lượng + **thu gọn được**.
- Danh sách dài: **10 dòng đầu + "Xem tất cả"**. Mỗi khối có **trạng thái rỗng riêng**.
- Thu gọn **mặc định mở**, **không lưu** trạng thái; vào lại trang đều mở hết. Khối rỗng vẫn hiện
  trạng thái rỗng, không tự gập.
- Menu **"⋯"** thứ tự: Mở thư mục · Sửa · Nhân bản · ─ · **Xóa (đỏ, cuối)**.
  Xóa luôn hỏi xác nhận, ghi rõ tên instance và cảnh báo mất world/save.
- Hero chỉ **một nút chính** (Chơi). Nút phụ nằm trong "⋯". **Trang chi tiết ẩn nút CHƠI ở thanh dưới; nút Chơi trong hero là nút duy nhất.**

## 3. Font (F4)

- Bỏ pixel font **toàn app**, sửa ở **token chung** `MkVibeUiFont` (đã làm, commit `4d2816b`).
- `Segoe UI Variable Text`, thiếu thì lùi `Segoe UI`.
- Phải kiểm chứng dấu tiếng Việt: **Ắ Ề Ợ ữ Ặ Ỡ**.
- Chữ đổi độ rộng → rà chỗ cắt/tràn trên **mọi màn**.

## 4. Nghiệm thu

14 mục trong [`checklist.md`](checklist.md). Agent nộp ảnh + bằng chứng, **không tự ghi PASS**.
