# Raft Colony — bản thử 1

Game sinh tồn quản lý thuộc địa trên bè (xem [GDD.md](GDD.md)). Bản thử 1 (GDD mục 12): thuyền viên tự làm việc + nhu cầu, vớt đồ trôi + câu cá, xây sàn + vài công trình, ngày đêm + ghé 1 đảo.

Mã nguồn: https://github.com/orostridestudio-ops/Raft-Colony

## Mở và chạy
- **Bản build:** chạy `Build\RaftColony.exe` (Windows, cửa sổ 1440×810, kéo giãn được).
- **Build lại:** (thư mục `Build` không đưa lên git) menu Unity **Raft → Build Windows** (hoặc `-batchmode -executeMethod Raft.EditorTools.BuildGame.Windows`), ra thư mục `Build`.
- **Trong Unity:** mở thư mục `Game` bằng Unity **6000.3.12f1**, mở scene `Assets/Scenes/Main.unity`, bấm Play.

## Điều khiển
Chữ trong game là tiếng Anh. Bố cục: trên trái là đồng hồ và ảnh thuyền viên · bên trái là bảng thông tin thứ đang chọn · trên phải là nút **Work**, nút **Dock** và kho · dưới trái là thanh xây · dưới phải là công cụ.

| Thao tác | Tác dụng |
|---|---|
| Bấm ảnh thuyền viên (trên trái) | Chọn người đó · bấm lần nữa: camera chạy tới |
| Công cụ **Select** + chuột trái | Bấm vào người / công trình để xem thông tin (rương: đồ đang chứa; bản thiết kế: vật liệu) · bấm vào đồ trôi, cây, đá: bật tắt đánh dấu |
| Công cụ **Salvage** (V) | Kéo khung: đánh dấu mọi đồ trôi, cây, đá trong khung. Thuyền viên sẽ bơi ra vớt đồ trôi rồi mang về cất vào rương |
| Công cụ **Cancel** (C) | Kéo khung: bỏ đánh dấu và huỷ bản thiết kế trong khung |
| Tab ở thanh xây (dưới trái) | Bấm tab (Raft, Rest, Food, Water) để mở bảng công trình của tab đó, bấm lại để đóng · rê chuột / chọn một công trình: thẻ bên cạnh hiện tác dụng, giá (đỏ = chưa đủ đồ), thời gian xây · chuột trái đặt (Raft floor: giữ kéo, phải sát mép bè) |
| Chuột phải / Esc | Thả công trình đang cầm / về công cụ Select / bỏ chọn · ở công cụ Select: huỷ bản thiết kế dưới chuột |
| **Work** (L) | Bảng ưu tiên việc cả đội: bấm ô để đổi 3 → 2 → 1 → tắt; cột "Ashore" = thuộc đội lên bờ |
| Dock / Leave | Cập vào đảo hoang / rời đi. Bấm Leave khi còn người trên đảo: cả đội bỏ việc rút về bè, người cuối lên bè thì bè tự rời (nút hiện "Leaving...") |
| WASD / mũi tên, giữ chuột giữa | Kéo camera |
| Lăn chuột | Phóng to / thu nhỏ |
| Space, 1, 2, 3 | Tạm dừng, tốc độ x1 / x2 / x3 |

Đồ lấy được (vớt, câu, nấu, khuân từ đảo) cất trong từng rương, mỗi rương 40 món; hết chỗ thì đồ để thành đống trên sàn và việc vớt tạm dừng, cần đóng thêm rương.

Nước: Water catcher chỉ hứng được khi trời mưa (tối đa 12 phần). Dân tự chở nước từ chỗ hứng về Water tank (tối đa 40 phần) để chỗ hứng trống mà hứng tiếp; uống được ở cả hai chỗ. Lúc rảnh, dân tự đi dạo, ngồi mép bè, rủ nhau nói chuyện hoặc đứng nhìn quanh.

Luật chính: trời chiều thì đội lên bờ tự rút về bè; ai còn trên đảo khi khói độc phủ kín (ban đêm) sẽ chết.

## Sửa nội dung
- **Số liệu, đồ, công trình, thuyền viên, đảo:** ScriptableObject trong `Game/Assets/Data` (sửa trong Inspector). `GameConfig.asset` chứa mọi con số.
- **Ánh sáng (URP 2D):** màu và độ sáng theo giờ, mức tối khi mưa ở `GameConfig` (Light Color / Light Intensity / Rain Light); đèn của công trình ở mục "Đèn" trong asset công trình (Firepit có đèn lửa chập chờn). URP asset ở `Game/Assets/Settings`.
- **Mô tả công trình:** ô `description` trong asset công trình (`Data/Buildings`), hiện trên thẻ thông tin.
- **Tab thanh xây:** mỗi tab là một asset trong `Game/Assets/Data/BuildCategories` (tên, icon, danh sách công trình); thứ tự tab ở `GameConfig.buildCategories`. Công trình mới chỉ cần kéo vào tab.
- **Hình** (kiểu HordeLab: ô 32px nhìn chéo, người khung 16px nhìn ngang): mỗi nhóm có một công cụ Python đặt từng pixel, chạy từ thư mục `E:\RaftColony`:
  - `python Tools/art_raft.py` — sàn bè, đầu gỗ 2 mép, mặt trước bè, nước
  - `python Tools/art_crew16.py` — thuyền viên (đứng, đi 1, đi 2, làm việc, bơi 1, bơi 2, ngồi)
  - `python Tools/art_build.py` — lều, rương, bếp lửa, chỗ hứng nước, bể nước
  - `python Tools/art_island.py` — cỏ, cát, mép đảo, cây dừa, tảng đá, khói độc
  - `python Tools/render_sprites.py` — đồ vật và dấu hiệu nhỏ vẽ dạng chữ trong `Art/src`
  - `python Tools/art_float.py` — (chạy sau render_sprites) hình đồ trôi chìm một phần `float_<tên>.png`
  Ảnh xem trước ở `Art/preview`. Mép bè / mép đảo được game tự ghép theo ô xung quanh.
- **Dựng lại asset / scene:** menu Unity **Raft → Build Prototype Assets** (hoặc `-batchmode -executeMethod Raft.EditorTools.ProjectSetup.Build`). Thứ gì đã có thì giữ nguyên; muốn dựng lại thứ nào thì xoá asset đó trước.

## Nội dung tạm (chưa chốt trong GDD)
Tên thuyền viên (Minh, Lan, Tung), ưu/nhược điểm, 3 đặc điểm (Glutton, Short sleeper, Cheerful), danh sách đồ (Wood, Rope, Scrap, Stone, Raw fish, Cooked fish), tên và cách chia tab thanh xây (trừ tab đầu: khung bè + kho), nhịp mưa, sức chứa nước, mô tả công trình, giá công trình, mọi con số — đều là bản thử để chơi, sửa thoải mái.
