# Ride a Dino Mobile (dự án học tập)

Gameplay theo spec `Docs/GameplaySpec_v2.md`, tổng hợp từ 3 trang hướng dẫn, video Bi Huỳnh và mô tả của người làm.
- **Map, nhân vật và toàn bộ 111 monster/pet** lấy từ Steal-Escape-Egg-Speed (`D:\dev\Secret\Asset`). Dữ liệu pet (độ hiếm, thu nhập, tỉ lệ xuất hiện, icon) đọc từ PetConfig/ZoneConfig gốc.
- **Giao diện** (popup, nút, khung, joystick, icon, font Simply Rounded) cũng lấy từ Steal-Escape.

## Chạy game
Mở `Assets/_Game/Scenes/Game.unity` rồi bấm Play.
- Bàn phím: WASD để di chuyển hoặc lái thú, chuột phải + kéo để xoay camera, Space để nhảy (giữ để lướt), E để tương tác.
- Cảm ứng: joystick bên trái, vuốt bên phải để xoay camera, nút JUMP, nút tương tác màu cam.

## Một lượt chạy
1. Đi qua **vạch START** thì tự cưỡi pet khởi đầu. Pet khởi đầu là con bạn bấm "Ride" trong mục Pets, nếu chưa chọn thì dùng Starter Dodo.
2. Thú tự chạy về phía trước, bạn lái trái/phải. **Đồng hồ 45 giây** bắt đầu đếm.
3. **JUMP** để bay lên, giữ nút để lướt. Đáp lên một pet hoang: nếu ⚡Stamina của bạn ≥ ⚡Required của nó thì cưỡi được, và vòng stamina xanh hồi đầy. Nếu thiếu thì bị hất văng.
4. Khi cưỡi: thanh **stamina xanh** giảm dần, **tim hồng** tăng dần. Tim đầy trước thì hiện "IT'S YOURS!", con đó vào khay "SECURED". Stamina hết trước thì bị hất về phía trước.
5. Chạm đất thì được hồi sinh miễn phí (3 lần mỗi ngày), hoặc kết thúc lượt. Hết giờ, chạm cổng khu chưa mở, hoặc bấm "My pen" cũng kết thúc lượt. Sau đó hiện bảng **GREAT RUN!**, bạn về nhà và **Deposit** ở chuồng.

## Ở nhà
- **Chuồng**: ô Active/Stored, Equip Best, Upgrade Pen. Chỉ con Active mới ra tiền mỗi giây, kể cả khi offline (tối đa 8 giờ, hiệu suất 35%).
- **Dino Machine**: 4 máy, mua rồi đứng lên là tự tập, cộng ⚡ mỗi giây. Biển "Upgrade Machine" tăng tốc độ tập cho mọi máy.
- **Aura Shop**: Silver ×1.5 (miễn phí), Lime ×1.75, Cyan ×2, Cobalt ×2.25, Violet, Golden, Rainbow ×4.
- **Pet Index**: bắt được loài mới lần đầu thì nhận tiền và +⚡ vĩnh viễn (nút CLAIM ALL).
- **Fuse Machine**: gộp 3 con cùng loài và cùng size, 50% cơ hội con tốt nhất lên một size (TINY → thường → BIG → GIANT).
- **Sell Pets**, và **Jurassic Airlines**: mua vé một lần để mở khu, chọn khu bắt đầu lượt chạy.
- Biến thể GOLDEN ×2 và MAGMA ×4 thu nhập. Pet sự kiện/Secret xuất hiện ngẫu nhiên kèm thông báo. Cứ 5 phút có "ALL HERDS RESET!".

## Map
Track gốc dài khoảng 1,7 km. Bộ dựng lặp lại từng khu cho tới khi mỗi khu dài ít nhất 450 m, nên tổng khoảng **7 km** với 13 khu: Green Hill → Ancient Forest → Sandy Dunes → Jungle Forest → Frosty Snow → Lava Ridge → Coral Reef → Prehistory → Starry Night → Sakura Village → Sugar Kingdom → Nether Citadel → Crystal Jungle. Các đoạn ở xa người chơi tự ẩn để mobile chạy nhẹ.

## Dựng lại
- Menu **Ride A Dino → Rebuild Game Scene**: chạy `Editor/GameContentBuilder.cs` (dữ liệu và cân bằng: bảng ⚡ theo khu, giá vé, máy, aura) rồi `Editor/GameSceneBuilder.cs` (lắp scene, kéo dài map qua `MinZoneLength`, gắn các trạm). Lệnh này ghi đè các chỉnh sửa tay trong `Data/`.
- `Tools/RipImport/`: `collect_deps.py` copy asset rip kèm phụ thuộc, `gen_shaders.py` viết lại shader rỗng, `dump_pets.py` trích dữ liệu pet ra `steal_escape_zones.json`.
