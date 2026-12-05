# Test tay — luồng tạo instance + thay đổi gần đây

> Ngày: 2026-12-04 · Người test: Master · App: `Vaz.WinUI.exe` (Debug)
> Cách ghi: mỗi mục đánh ✅ đạt / ❌ lỗi / ⚠️ đạt nhưng chưa ưng.
> Khi ❌: ghi **bước số mấy**, **chữ lỗi nguyên văn**, chụp ảnh màn hình.
> Log lỗi (nếu app không sập): `%APPDATA%\Vazer\crash.txt`.

## A. Tạo instance — luồng chính (trọng tâm)

| # | Bấm gì | Mong đợi | Kết quả |
|---|---|---|---|
| A1 | Instances → nút **Tạo Instance mới** | Wizard mở nhanh (≤2 giây), thấy lưới thẻ phiên bản có ảnh bìa |✅ |
| A2 | Gõ vào ô tìm kiếm: `1.21` | Thẻ lọc đúng, gõ không bị giật/khựng |✅|
| A3 | Bấm 1 thẻ phiên bản | Thẻ hiện dấu chọn, nút **Tiếp tục →** bật lên |✅|
| A4 | Bước 2: bấm **Vanilla** | Nút **Tiếp tục →** bật **ngay** (không chờ mạng) |❌|
| A5 | Bước 2 (làm lại): bấm **Fabric** | Hiện danh sách loader version tải về trong vài giây |✅ |
| A6 | Gõ tên instance (vd `Test 1.21`) | Nút **Tạo Instance** bật; để trống tên thì nút tắt | ✅ |
| A7 | Bấm **Tạo Instance** | Có phản hồi rõ đang tải/cài (thanh tiến trình hoặc chữ trạng thái); **không** đứng im không dấu hiệu | ✅ |
| A8 | Chờ tạo xong | Tự về danh sách Instances, instance mới xuất hiện đúng tên + đúng loader | ✅|
| A9 | Bấm **Chơi** instance vừa tạo | Game khởi động được. Nếu lỗi: chép nguyên văn chữ báo lỗi | ✅ game khoi dong duoc nhung voi fabric cac phien ban moi nhat thi bi loi farbic|
| A10 | Tạo thêm 1 instance cùng version nhưng chọn **Fabric** | Instance cũ không bị ảnh hưởng; hai instance tách biệt | ✅ |

## B. Thay đổi gần đây — xác nhận không hồi quy

| # | Bấm gì | Mong đợi | Kết quả |
|---|---|---|---|
| B1 | Settings → mục Java (lần đầu mở app) | Danh sách Java hiện đúng | ✅ |
| B2 | Thoát app, mở lại → Settings → Java | Lần này **nhanh hơn rõ rệt** (cache 24 giờ) | ✅ |
| B3 | Instances | Danh sách đủ instance, instance mới chơi nằm đầu | ✅ |
| B4 | Nhìn theme tối ở Settings | Chữ phụ (xám/cam/vàng) đọc rõ, không mờ | ✅ |
| B5 | Đổi theme Sáng ↔ Tối ↔ Obsidian | Đổi ngay, không treo, không nháy trắng | ✅ |
| B6 | Accounts → đăng nhập Microsoft | Không đứng hình (rủi ro blocking đã biết trong `MsalAuthProvider`) | khong biet khong co acc microsoft de test |
| B7 | Bấm chuông thông báo → bấm ra ngoài để đóng | Mở/đóng mượt, không treo | ✅ |
| B8 | Bật/tắt DND (nút cạnh chuông) | Đổi trạng thái ngay, mở lại app vẫn nhớ | ✅ |

## C. Ghi chú tự do của Master

```
giao diện light chưa ưng 
khi tạo instance mới bằng vailla không mạng hay có mạng đều bị not responding với app 
cần chăm chút thêm giao diện phần setting và account
phần tạo instance vẫn chưa ưng nhìn nó quá nhựa tôi chỉ muốn giữ lại phần chỗ chọn phiên bản có hình ảnh khèm theo thôi còn các cái khác tôi muốn bạn làm lại toàn bộ cả font chữ nữa
các icon của fabric hay quilt v.v tôi yêu cầu lấy icon của nhà phát hành 
yêu cầu chăm chút lại các font chữ và các hero border trên app làm quá sơ sài 
```
