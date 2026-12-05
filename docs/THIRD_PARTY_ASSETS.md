# Third-party assets — nguồn + license

> Mọi file ảnh lấy từ bên ngoài phải ghi nguồn và license ở đây trước khi đưa vào repo.
> Không thêm file có license không rõ.

## Loader icons (đợt 24.3)

| File | Kích thước | Trang gốc | Dòng license (nguyên văn) | Ghi chú |
|---|---|---|---|---|
| `src/Vaz.WinUI/Assets/loaders/fabric-logo.png` | 52×56 | https://github.com/FabricMC/fabricmc.net/blob/599dd37a039a0f0212093dcc960ec3847c5b9825/assets/logo.png | `MIT License` / `Copyright (c) 2016-2022 FabricMC` | Bản gốc, không sửa |
| `src/Vaz.WinUI/Assets/loaders/quilt-logo.png` | 512×512 | https://github.com/QuiltMC/art/blob/849d6dfd9ba639895e15c7b200e06b3bb50e9c2e/brand/512png/quilt_logo_transparent.png | `Creative Commons Legal Code` / `CC0 1.0 Universal` | Bản gốc, không sửa |
| `src/Vaz.WinUI/Assets/loaders/neoforge-logo.svg` | 86×93 | https://github.com/neoforged/NeoForge/blob/2ffbdab6d4ef41bce895fbeb14cca0795af239f0/.idea/icon.svg | `GNU LESSER GENERAL PUBLIC LICENSE` / `Version 2.1, February 1999` | Icon dự án NeoForged (cáo), bản gốc; thay cho ảnh đe xanh 420×420 không rõ nguồn |
| `src/Vaz.WinUI/Assets/loaders/forge-logo.png` | 589×94 | https://github.com/MinecraftForge/MinecraftForge/blob/c974df523e776da36f436433e8623307d433f381/src/main/resources/forge_logo.png | `Unless noted below, Minecraft Forge, Forge Mod Loader, and all` / `parts herein are licensed under the terms of the LGPL 2.1 found` | Wordmark gốc; **chưa dùng ở 24.3** vì không có ô đủ rộng — dành cho layout rộng ở 24.4 |

License file tương ứng: Fabric `LICENSE`, Quilt `brand/LICENSE`, NeoForge `LICENSE.txt`,
Forge `LICENSE.txt` — đều ở đúng commit ghi trong cột “Trang gốc”.

> **Sửa sai:** bản trước ghi Forge là “Minecraft Forge Public License 1.0” — sai.
> `LICENSE.txt` của repo ghi LGPL 2.1 (không có ngoại lệ cho file ảnh).
>
> **Lưu ý:** giấy phép ở đây là license của repo nguồn; thương hiệu (logo, tên) có thể bị quản lý riêng.

SHA-256 (đo 2026-12-04):

```
fabric-logo.png    A41878C3C4C5790CFC920EABF98D3404103A74A6F3DF69D632CEB220C9EC9DC7
quilt-logo.png     3EEB4F570E5DE90533CFA62D9D429F3A8EDD2C162A5C67C7948027C258F0D8B1
neoforge-logo.svg  8408BFD60A620FA4B13FE8A56EC8F27AF95B6C7B11212F782168EA9DF2B7FADC
forge-logo.png     E3BA319DBE46F650678513CB27EBF0E3F4C1BBFFF24DDC54D4335CA380CB5048
```

## Độ phân giải

| File | Kích thước gốc | Ô hiện tại | Kết luận |
|---|---|---|---|
| `fabric-logo.png` | 52×56 | 44×48 (bước 2), 64×64 (bước 3) | Đủ nét ở ô hiện tại. **Phóng lên 256 sẽ mờ** — đã thử bicubic 256×256, cạnh pixel bị nhoè rõ. Nếu 24.4 dùng ô ≥128 cần xin asset SVG/PNG lớn hơn từ Fabric |
| `quilt-logo.png` | 512×512 | 48×48 | Đủ cho mọi ô tới 512 |
| `neoforge-logo.svg` | 86×93 (vector) | 48×48 | Vector — không mờ ở mọi cỡ |
| `forge-logo.png` | 589×94 | chưa dùng | Wordmark đủ rộng cho layout ≥ 256 |

## Ghi chú

- `vanilla-logo.png` (128×128, grass block) **có từ trước 24.3**, không nằm trong phạm vi
  thay icon lần này; nguồn/license chưa được ghi — cần xử lý riêng nếu Master yêu cầu.
- Icon Forge trong ô nhỏ dùng chữ `FORGE`, không dùng wordmark — wordmark 589×94 chỉ đọc
  được khi đủ rộng (ô 64px không đủ).
- NeoForge không có icon đe vuông chính thức; icon dự án (cáo) là bản chính thức duy nhất
  tìm được có license rõ, nên dùng thay ảnh đe xanh cũ.
