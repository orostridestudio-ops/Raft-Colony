# GAME DESIGN DOCUMENT — Sinh tồn trên bè (tên: chưa chốt)

> Chỉ ghi những gì đã chốt. Mục nào ghi "chưa chốt" nghĩa là chưa quyết định.

## Nhật ký chốt
| Ngày | Nội dung đã chốt |
|---|---|
| 02/12/2026 | Thể loại: sinh tồn quản lý thuộc địa (nhân vật tự làm việc), nhìn từ trên xuống, sống trên bè; ghé đảo lấy tài nguyên, đụng bộ lạc và thú dữ (mục 1, 4, 5) |
| 02/12/2026 | Engine Unity 2D, phong cách pixel art (mục 10, 11) |
| 02/12/2026 | Điều khiển gián tiếp hoàn toàn: người chơi đặt việc, ưu tiên, vùng; thuyền viên tự quyết định làm gì (mục 3) |
| 02/12/2026 | Bè di chuyển bằng cách chọn điểm đến trên hải đồ (mục 4) |
| 02/12/2026 | Mục tiêu: sandbox vô tận, không có kết thúc (mục 2) |
| 02/12/2026 | Đồ hoạ đơn giản như các dự án trước (HordeLab, Crew of the Last Ark), không vẽ phức tạp (mục 10) |
| 02/12/2026 | Người chơi chọn đội lên bờ, số còn lại ở trên bè; bè an toàn khi neo; đi giữa các đảo mất thời gian và có sự kiện dọc đường; phải có lý do khiến không ở lại đảo được (mục 4, 5) |
| 02/12/2026 | Có ngày/đêm; đêm trên đảo nguy hiểm: phải rút về bè trước khi tối, ai còn trên đảo ban đêm sẽ chết (mục 5) |
| 02/12/2026 | 3 loại đảo: đảo có thổ dân (sinh vật bị khói độc biến đổi), đảo hoang (động vật, cây cối), đảo tàn tích nền văn minh cũ (mục 1, 5) |
| 02/12/2026 | Thuyền viên: nhu cầu đói, khát, ngủ/mệt, tinh thần, sức khoẻ/bệnh; mỗi người có ưu/nhược điểm (ai cũng làm được mọi việc, người có ưu điểm làm nhanh hơn); có đặc điểm riêng; thêm người khi gặp bè/thuyền khác (mục 6) |
| 02/12/2026 | Tài nguyên từ biển quanh bè, trồng trọt/nuôi trên bè, đảo hoang, tàn tích và đảo thổ dân; chế tạo theo chuỗi sản xuất; bè mở rộng bằng cách đặt sàn từng ô; mở khoá bằng cây nghiên cứu + bản vẽ từ tàn tích (mục 4, 7) |
| 02/12/2026 | Ban đêm khói độc bốc lên phủ đảo (sáng tan) — đó là thứ giết người; khói do nền văn minh cũ gây ra, khám phá dần qua tàn tích; khói không bao giờ ra tới biển (mục 1, 5) |
| 02/12/2026 | Đánh nhau: đặt thái độ trước + lệnh nhóm đơn giản; thổ dân thù địch hay ôn hoà tuỳ loại; hết máu là chết ngay; có chế tạo vũ khí/giáp gán cho từng người (mục 3.1, 5) |
| 02/12/2026 | Nguy hiểm trên biển: bão và sóng lớn, sinh vật biển, cướp biển; hải đồ cho thấy một phần dấu hiệu; sự việc diễn ra trực tiếp trên bè (mục 4.1) |
| 02/12/2026 | Bè/thuyền khác: thương nhân, người gặp nạn, cướp biển, làng bè cố định; kết nạp bằng cách xem rồi chọn; trao đổi hàng đổi hàng; không có danh tiếng/phe phái (giữa biển không có liên lạc) (mục 4.2, 6.4) |
| 02/12/2026 | Ô lưới 16px, nhân vật khung 16 (người cao ~11px), PPU 16; bản thử 1 gồm: thuyền viên tự làm việc + nhu cầu, vớt đồ trôi + câu cá, xây sàn + vài công trình, ngày đêm + ghé 1 đảo (mục 10, 11, 12) |
| 02/12/2026 | Sửa đồ hoạ theo kiểu HordeLab: ô 32px nhìn chéo (thấy mặt trên + mặt trước), nhân vật khung 16 nhìn ngang (thân ~6x11px), PPU 32; chỗ ngủ trên bè là lều chứ không phải giường (mục 10, 11, 12) |
| 02/12/2026 | Vớt đồ trôi: thuyền viên nhảy xuống bơi ra lấy đồ rồi bơi về; đồ lấy được cất vào rương, không phải để đống trên sàn (mục 7.1, 12) |
| 02/12/2026 | Giao diện theo bố cục game quản lý thuộc địa kiểu Oxygen Not Included (chỉ học bố cục): không bày hết thông số lên màn hình; bấm vào người / công trình mới hiện bảng thông tin; kéo khung để chọn đồ cần nhặt (mục 3) |
| 02/12/2026 | Thanh xây chia tab theo nhóm công trình (bấm tab mở bảng công trình của nhóm đó), công cụ ở góc dưới phải dạng nút icon có tên dưới — theo bố cục kiểu Oxygen Not Included. Tên / cách chia tab: _chưa chốt_ (mục 3) |
| 02/12/2026 | Toàn bộ chữ trong game bằng tiếng Anh. Công trình ở thanh xây có thẻ thông tin (tác dụng, giá, thời gian xây) khi rê chuột / chọn (mục 3) |
| 02/12/2026 | Tab đầu thanh xây là khung bè kiểu tab Base của ONI, gộp cả kho (Chest) vào đây (mục 3) |
| 02/12/2026 | Có mưa. Chỗ hứng nước chỉ có nước khi trời mưa, không mưa thì không tự tăng. Bể nước là công trình riêng, chứa nhiều hơn chỗ hứng; dân chở nước từ chỗ hứng về bể để chỗ hứng trống mà hứng tiếp; dân uống được ở cả hai chỗ (mục 6, 7) |
| 02/12/2026 | Dân không có việc thì làm việc rảnh cho tự nhiên (không đứng im); hai người không đứng trùng một chỗ (mục 6) |
| 02/12/2026 | Dùng URP với 2D Renderer để có ánh sáng 2D: ánh sáng ngày đêm đổi màu theo giờ, đèn từ lửa (mục 10, 11) |
| 02/12/2026 | Chuẩn bị cho đông dân: bảng việc chung (việc đăng lên khi có, dân lấy việc gần nhất) và tìm đường bằng Jobs + Burst, có lưu đường đã tìm (mục 11) |
| 02/12/2026 | Bè lúc bắt đầu 4x4 ô (mục 12) |

---

## 1. Tổng quan
- Thể loại: **sinh tồn quản lý thuộc địa** (colony sim): các nhân vật **tự làm việc**, người chơi quản lý từ xa.
- Góc nhìn: **từ trên xuống (top-down)**.
- Bối cảnh: một nhóm người **sống trên bè giữa biển**; bè **ghé vào các đảo** để **thu thập tài nguyên**; trên đảo có thể **đụng độ thổ dân** hoặc **động vật nguy hiểm**.
- "Thổ dân" thực chất là **sinh vật bị khói độc biến đổi** (do hít khói qua nhiều đêm). Thế giới có **tàn tích của một nền văn minh cũ**.
- **Khói độc do nền văn minh cũ gây ra**; người chơi **ghép dần sự thật** qua đồ cổ, bản vẽ trong tàn tích. Chuyện cụ thể đã xảy ra: _chưa chốt_.
- Khói **không bao giờ ra tới biển** — mặt nước luôn an toàn với khói, đó là lý do mọi người sống trên bè.
- Game tham khảo chỉ để học thể loại; thiết kế, tên, hình ảnh **tự làm riêng**.
- Theme chi tiết, thời đại, giọng điệu, ngôn ngữ trong game: _chưa chốt_.

## 2. Core Loop & mục tiêu
- Mục tiêu: **sandbox vô tận** — sống sót và phát triển càng lâu càng tốt, **không có kết thúc**.
- Vòng lặp cụ thể (trên bè ↔ ghé đảo): _chưa chốt_.

## 3. Điều khiển thuyền viên
- **Gián tiếp hoàn toàn**: người chơi chỉ **đặt việc cần làm, ưu tiên, vùng** (và các lệnh quản lý tương tự); thuyền viên **tự quyết định** làm gì.
- Danh sách lệnh cụ thể, hệ thống ưu tiên, lịch làm việc: _chưa chốt_.

### 3.1 Đánh nhau
- Vẫn **gián tiếp**: mỗi thuyền viên có **thái độ đặt trước** (ví dụ xông lên / giữ vị trí / né đánh nhau); gặp địch thì **tự xử lý** theo thái độ đó.
- Thêm vài **lệnh nhóm đơn giản** cho đội lên bờ (ví dụ "Rút về bè ngay", "Đánh dấu mục tiêu cần hạ"); **không điều khiển từng người**.
- **Hết máu là chết ngay** (mất người vĩnh viễn).
- Có **chế tạo vũ khí và giáp**, gán cho từng người; đồ tốt từ bản vẽ tàn tích.
- Danh sách thái độ, lệnh nhóm, vũ khí, giáp, chỉ số: _chưa chốt_.

## 4. Bè và hải đồ
- Bè di chuyển bằng cách **chọn điểm đến trên hải đồ** (các đảo / vùng biển là các điểm).
- Đi giữa các đảo **mất thời gian** (tuỳ khoảng cách) và có **sự kiện dọc đường**; thuyền viên vẫn sống và làm việc trên bè trong lúc đi. Thời gian cụ thể, danh sách sự kiện: _chưa chốt_.
- Bè **an toàn khi đang neo** ở đảo (không bị tấn công).
- Bè là **lưới ô sàn**: người chơi **đặt thêm từng ô sàn** để mở rộng bè, rồi đặt công trình (giường, bếp, xưởng, tường, mái...) lên trên.
- Giới hạn kích thước, ảnh hưởng của kích thước bè lên tốc độ, danh sách công trình: _chưa chốt_.

### 4.1 Nguy hiểm trên biển
| Mối nguy | Mô tả (chi tiết, con số chưa chốt) |
|---|---|
| **Bão và sóng lớn** | Làm hỏng ô sàn và công trình, cuốn trôi đồ, người có thể rơi xuống biển |
| **Sinh vật biển** | Gặm phá mép bè, tấn công người đang làm việc sát nước |
| **Cướp biển** | Bè / thuyền khác áp sát cướp; đánh nhau trên bè theo mục 3.1 |

- Trên hải đồ người chơi **thấy một phần dấu hiệu** mối nguy (ví dụ mây bão, lãnh hải cướp biển) nhưng vẫn có **sự việc bất ngờ**.
- Khi gặp chuyện, mọi thứ **diễn ra trực tiếp trên bè** theo thời gian; thuyền viên tự phản ứng theo việc và thái độ.
- Cách phòng thủ (tường, mái, rào...), tần suất sự kiện: _chưa chốt_.

### 4.2 Bè / thuyền khác
| Gặp ai | Mô tả (chi tiết chưa chốt) |
|---|---|
| **Thương nhân** | Ghé sát để trao đổi hàng |
| **Người gặp nạn** | Bè chìm, thuyền hỏng xin giúp; cứu thì có thể được người mới hoặc đồ |
| **Cướp biển** | Áp sát cướp (mục 4.1) |
| **Làng bè cố định** | Cộng đồng nổi nằm cố định trên hải đồ: chợ, nơi tuyển người |

- Trao đổi theo kiểu **hàng đổi hàng**, không có tiền tệ chung.
- **Không có danh tiếng / phe phái**: giữa biển không có phương tiện liên lạc, nên **mỗi lần gặp là độc lập**.
- Cách định giá trao đổi, làng bè có gì cụ thể: _chưa chốt_.

## 5. Đảo
- Bè ghé đảo để **thu thập tài nguyên**.
- Khi neo, **người chơi chọn đội lên bờ**; số còn lại ở trên bè. Trên đảo, đội vẫn tự làm việc theo lệnh/vùng người chơi đặt.
- Phải có **lý do khiến không thể ở lại đảo lâu dài** (nếu không thì người chơi sẽ định cư trên đảo, bỏ bè):
  - Game có **ngày và đêm**.
  - **Đêm trên đảo nguy hiểm**: đội lên bờ phải **rút về bè trước khi tối**; **ai còn ở trên đảo ban đêm sẽ chết**.
  - Thứ giết người: khi trời tối, **khói độc bốc lên từ lòng đất, phủ kín đảo**; sáng ra thì tan.
  - Độ dài ngày/đêm, cách cảnh báo sắp tối: _chưa chốt_.
- **Loại đảo:**

| Loại đảo | Có gì |
|---|---|
| **Đảo có thổ dân** | Thổ dân — sinh vật bị **khói độc biến đổi** |
| **Đảo hoang** | Chỉ có **động vật**, **cây cối** và tài nguyên tự nhiên |
| **Đảo tàn tích** | Tàn tích của một **nền văn minh cũ** |

- **Thổ dân tuỳ loại**: có loại **hung dữ**, có loại **ôn hoà** (có thể trao đổi đồ). Danh sách loại thổ dân, cách trao đổi: _chưa chốt_.
- Luật đánh nhau: mục 3.1.
- Tài nguyên từng loại đảo, cách thăm dò, loại thú dữ: _chưa chốt_.

## 6. Thuyền viên
### 6.1 Nhu cầu
- **Đói**, **khát**, **ngủ / mệt**, **tinh thần**, **sức khoẻ / bệnh**.
- Hậu quả khi thiếu, cách đáp ứng từng nhu cầu, con số: _chưa chốt_.

### 6.2 Ưu điểm / nhược điểm
- Mỗi thuyền viên có **ưu điểm và nhược điểm** riêng.
- **Ai cũng làm được mọi việc**; người **không có ưu điểm** về một việc vẫn làm được nhưng **chậm hơn** người có ưu điểm về việc đó.
- Danh sách loại việc / ưu điểm, có lên cấp dần hay không: _chưa chốt_.

### 6.3 Đặc điểm riêng
- Mỗi thuyền viên có **đặc điểm (tính cách) riêng**.
- Danh sách đặc điểm và tác dụng: _chưa chốt_.

### 6.4 Thêm người
- Có thêm người khi **gặp bè / thuyền khác** trên biển (mục 4.2).
- Kết nạp kiểu **xem rồi chọn**: xem ưu/nhược điểm và đặc điểm của người đó rồi quyết định nhận hay không.
- Điều kiện để họ chịu theo, số người tối đa: _chưa chốt_.

## 7. Tài nguyên & chế tạo
### 7.1 Nguồn tài nguyên
| Nguồn | Ví dụ (gợi ý, danh sách cụ thể chưa chốt) |
|---|---|
| **Biển quanh bè** | Vớt đồ trôi (thuyền viên bơi ra lấy, mang về cất vào rương), câu cá, thả lưới, hứng nước mưa — làm được cả khi đang đi biển |
| **Trồng trọt / nuôi trên bè** | Luống rau, chuồng vật nuôi đặt trên bè |
| **Đảo hoang** | Gỗ, đá, đất, trái cây, thịt, hạt giống, nước ngọt |
| **Tàn tích và đảo thổ dân** | Kim loại, linh kiện, đồ cổ, bản vẽ — quý nhưng nguy hiểm hơn |

### 7.2 Chế tạo
- Theo **chuỗi sản xuất**: nguyên liệu thô → (qua trạm) bán thành phẩm → đồ / công trình. Thuyền viên **tự khuân vác và vận hành trạm**.
- Danh sách nguyên liệu, trạm, công thức: _chưa chốt_.

### 7.3 Mở khoá
- **Cây nghiên cứu** cho công nghệ cơ bản (thuyền viên nghiên cứu tại bàn nghiên cứu).
- **Bản vẽ / đồ cổ tìm ở tàn tích** mở các nhánh cao cấp.
- Nội dung cây nghiên cứu, cách tính điểm nghiên cứu: _chưa chốt_.

## 8. Kiếm tiền
_(chưa chốt)_

## 9. UI/UX
_(chưa chốt)_

## 10. Mỹ thuật & Âm thanh
- Phong cách: **pixel art 2D**, góc nhìn từ trên xuống.
- Đồ hoạ **đơn giản** như các dự án trước của người dùng (**HordeLab**, **Crew of the Last Ark**): nhân vật nhỏ, ít chi tiết, ít màu, mảng màu phẳng, viền tối 1px, dáng nhận ra ngay.
- **Không** vẽ kiểu phức tạp (đổ bóng nhiều tông, nhiều chi tiết nhỏ, hình lớn).
- Ô lưới **32x32 px**, góc nhìn **chéo từ trên xuống** như ô nhà HordeLab (thấy mặt trên + dải mặt trước).
- Nhân vật khung **16x16**, thân khoảng **6x11 px**, **nhìn ngang** quay phải như lính HordeLab (người cao khoảng 1/3 ô).
- Đồ vật trên bè là **đồ thật** của người sống trên bè (ví dụ chỗ ngủ là **lều**, không phải giường đặt trơ trọi).
- Bảng màu: _chưa chốt_.

## 11. Kỹ thuật
- Engine: **Unity** (2D), **URP với 2D Renderer** để có ánh sáng 2D (ánh sáng ngày đêm theo giờ, đèn từ lửa).
- Đông dân: **bảng việc chung** (việc đăng / gỡ theo sự kiện, dân lấy việc gần nhất) và **tìm đường A* bằng Jobs + Burst** (gom yêu cầu mỗi khung hình, chạy song song, lưu đường tới khi bè / đảo đổi).
- Pixels Per Unit **32** (1 ô = 1 unit). Filter, nén, camera: theo chuẩn pixel art (Point, không nén, Pixel Perfect Camera).

## 12. Bản thử 1
Mục đích: thử cảm giác colony sim trên bè. Gồm:
- **Thuyền viên tự làm việc + nhu cầu**: 2–3 người tự đi lại, nhận việc theo ưu tiên, tự ăn, uống, ngủ.
- **Vớt đồ trôi + câu cá**: đồ trôi quanh bè, đánh dấu để thuyền viên bơi ra lấy; câu cá lấy đồ ăn; đồ lấy được cất vào rương.
- **Xây sàn + vài công trình**: đặt ô sàn, lều, chỗ chứa đồ, bếp, chỗ hứng nước; thuyền viên tự mang vật liệu đến xây.
- **Ngày đêm + ghé 1 đảo**: chu kỳ ngày đêm, neo vào 1 đảo hoang, chọn đội lên bờ lấy gỗ, đá; phải rút trước khi khói độc dâng.
- Chưa có: hải đồ, thổ dân, đánh nhau, cướp biển, bè khác.
