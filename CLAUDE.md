# Sinh tồn trên bè — hướng dẫn cho AI

## Nguồn thông tin chính
- **Đọc [GDD.md](GDD.md) trước khi làm bất kỳ việc gì** (code, asset, thiết kế). GDD là nguồn đúng duy nhất. Nếu file này mâu thuẫn với GDD thì theo GDD.
- Chỉ làm theo những gì GDD đã ghi. Mục nào ghi "chưa chốt" thì **hỏi người dùng**, không tự quyết.

## Quy tắc cập nhật GDD
- Người dùng tự lên ý tưởng từng bước. **Chỉ ghi vào GDD những gì người dùng đã chốt**, không tự thêm ý tưởng của AI.
- Gợi ý thì nói trong chat; khi người dùng chốt mới ghi.
- Mỗi lần ghi: cập nhật đúng mục liên quan + thêm một dòng vào bảng "Nhật ký chốt" (ngày, nội dung, số mục).
- Chi tiết nào người dùng chưa nói rõ (ví dụ con số) thì ghi "chưa chốt", không tự điền.

## Bản quyền
- Game tham khảo chỉ để học thể loại, cảm giác, chất lượng. **Không chép** tên, nhân vật, hình ảnh, cơ chế đặc trưng hay phong cách nhận diện của game khác.

## Đồ hoạ
- Vẽ **kiểu HordeLab** (xem GDD mục 10): ô 32px nhìn chéo, người khung 16 nhìn ngang. Mẫu: `E:\HordeLab\HordeLab\Assets\_Project\Resources\Art` (Buildings 32x32, Units 16x16).
- Đặt từng pixel có chủ đích (công cụ `Tools/art_*.py`), mỗi hàng của người cùng bề rộng, khối liền mạch; vẽ thử từng món, cho người dùng duyệt rồi mới làm tiếp.
- Mọi công trình và vật trên đảo (cây, đá) chạm sàn cùng một hàng pixel (hàng 24 của ô 32, viền tối hàng 25 — thân đồ nằm quanh giữa ô, không sát đáy ô). Hình công trình khung 32x48: đồ cao được nhô lên quá ô (không cắt bớt) cho có chiều cao; hình cao hơn rộng được importer neo ở giữa phần vuông dưới cùng để các món cùng hàng ô trông ngang nhau; `art_build.py` tự kiểm tra (GROUND / SHIFT).

## Làm việc với Unity
- Làm theo kiểu Unity chuẩn: prefab, scene, ScriptableObject, sửa được trong Editor; không dựng mọi thứ bằng code.
- Chạy game/bot bằng `-batchmode` (không `-nographics`) để không bật cửa sổ khi người dùng đang làm việc.

## Git
- Repo: https://github.com/orostridestudio-ops/Raft-Colony, làm thẳng trên nhánh `main` (không tách nhánh).
- **Sửa xong việc nào thì commit và push luôn**, không cần hỏi. Commit message bằng tiếng Việt.
- Không đưa lên: `Game/Library`, `Temp`, `Logs`, `Build/` (đã có trong `.gitignore`). Xoá các script thử tạm (`TmpPlaytest.cs`) trước khi commit.

## Ngôn ngữ
- Trao đổi với người dùng bằng **tiếng Việt**.
- Chữ hiện trong game (UI, tên đồ, công trình, thông báo) viết bằng **tiếng Anh**; tài liệu và chú thích code vẫn tiếng Việt.
