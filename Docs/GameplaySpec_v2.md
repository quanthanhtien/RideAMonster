# Ride a Dino: gameplay chuẩn (v2)

Tổng hợp từ rideadino.com, allthings.how, 9to5gaming.com (đọc ngày 2026-11-11) và mô tả của người dùng.
Ký hiệu: **[nguồn]** = các trang viết rõ; **[user]** = người dùng mô tả; **[thiết kế]** = mình tự chọn vì nguồn không ghi.

## 1. Một lượt chạy (run)
1. Người chơi đứng ở START ZONE trước canyon, đi qua vạch xuất phát. **[nguồn][user]**
2. Qua vạch thì tự cưỡi lên **pet mặc định**. Đó là con được chọn trong chuồng; chưa có thì dùng Dodo khởi đầu. **[nguồn: pen dino làm thú khởi đầu, tutorial bắt đầu bằng Dodo][user]**
3. Thú tự chạy về phía trước theo canyon. Có thanh **quãng đường** của tuyến. **[nguồn]**
4. **Đồng hồ đếm ngược** của lượt chạy. Hết giờ thì kết thúc lượt và về nhà. **[user]** (độ dài: [thiết kế] 60 giây, nâng cấp được)
5. Bấm **Nhảy (Space / nút JUMP)** thì bay lên khỏi lưng thú và vẫn lao về phía trước. Khi đang bay có thể đáp lên **con thú khác** trong đàn. **[nguồn: Jump để nhảy từ thú này sang thú khác][user]**
6. Đáp được lên thú mới thì **stamina hồi đầy**. **[nguồn]**
7. Bay mà không đáp trúng con nào thì rơi xuống đất và lượt chạy kết thúc (có thể hồi sinh). **[thiết kế, nguồn có nói "trượt khi đáp"]**

## 2. Cưỡi, stamina, thuần phục
- Khi cưỡi có 2 thanh: **Stamina** (vòng xanh, giảm dần) và **Capture** (tim hồng, tăng dần). **[nguồn]**
- Tim đầy trước thì **bắt được**: hiện "IT'S YOURS!" và con thú vào khay "secured catches" của lượt. Sau đó tiếp tục cưỡi hoặc nhảy sang con khác. **[nguồn]**
- Stamina về 0 trước thì **bị hất văng về phía trước**, thú bỏ chạy. **[nguồn]**
- Mỗi con thú có nhãn: kích thước (TINY/BIG/GIANT), màu độ hiếm, tên loài, và **⚡ Required** (sức mạnh = độ thuần phục). **[nguồn]**
- **Luật cưỡi:** Stamina tối đa của người chơi phải ≥ ⚡ Required của con đó. Thiếu thì bị hất ra ngay ("Not enough stamina"). **[nguồn][user: "tuỳ độ thuần phục"]**
- Con càng mạnh thì stamina tụt càng nhanh. **[nguồn]**
- Hết lượt, bảng "GREAT RUN! You caught N dinos!" hiện ra, có lựa chọn **Revive** (3 lần miễn phí). **[nguồn]**

## 3. Ranch / chuồng
- Thú bắt được nằm trong khay cho tới khi về nhà, rồi đi tới **chuồng của mình** để Deposit ("GO TO YOUR PEN TO DEPOSIT", "GET CLOSER"). **[nguồn]**
- Chuồng có ô **Active** (vd 7/7) và kho **Stored**, có nút Equip Best và Unequip. Chỉ con Active mới tạo **$/giây**, kể cả khi đang chạy lượt hoặc offline. **[nguồn]**
- Thu nhập tăng theo độ hiếm, khu, kích thước (TINY/BIG/GIANT) và biến thể (GOLDEN, MAGMA ×4). **[nguồn]** Ví dụ: Wildebeest TINY $26/s, thường $35/s, GIANT $105/s.
- Biển **Upgrade Pen** (tăng sức chứa) và quầy **Sell Dinos**. **[nguồn]**

## 4. Tăng sức mạnh
- **Dino Machine** (máy lò xo): mở khoá $300 khi đã có vài con. Bấm E thì tự nảy, mỗi lần nảy cộng Stamina (khoảng +1.8 lúc đầu). Biển **Upgrade Machine** tăng stamina mỗi giây. **[nguồn]**
- **Aura** (Aura Shop): nhân Stamina, đổi qua lại tự do. Silver ×1.5 (miễn phí), Lime ×1.75 $5K, Cyan ×2 $75K, Cobalt ×2.25 $1.5M, các tier sau **[thiết kế]** tăng tiếp. **[nguồn]**
- **Dino Index:** bắt lần đầu một loài/biến thể thì được tiền và **+Stamina vĩnh viễn**, có nút CLAIM ALL. **[nguồn]**
- **Fuse Machine:** gộp 3 con cùng loài, 50% cơ hội tăng kích thước con lớn nhất (BIG → GIANT). Luck tăng tỉ lệ. **[nguồn]**

## 5. Thế giới
- 9 biome (Plains, Forest, Jungle, Desert, Snow, Volcano, Bone Badlands, Extinction, …). Mỗi biome mở khi đủ Stamina và trả phí ở **Jurassic Airlines** (NPC Captain Pip, đứng cạnh START ZONE). **[nguồn]**
- **Secret dino** xuất hiện ngẫu nhiên, có thông báo toàn server ("A Secret TINY … spawned in Extinction!"). Có sự kiện "ALL HERDS RESET!". **[nguồn]**
- Độ hiếm: Common, Uncommon, Rare, Epic, Legendary, Mythic, Secret. **[nguồn]**

## 6. Asset
- Map và toàn bộ model (player, thú, quái): `D:\dev\Secret\Asset\Steal-Escape-Egg-Speed_1.26_apkcube`, scene `_ROOT/Scenes/Game.unity`. **[user]**

## 7. Khác với bản đang có (phải làm lại)
| Bản hiện tại | Bản chuẩn |
|---|---|
| Đi bộ tới gần thú rồi nhảy lên | Qua vạch thì tự cưỡi pet mặc định, thú tự chạy |
| Không có đồng hồ | Đếm ngược, hết giờ thì về nhà |
| Nhảy chỉ để lên thú | Nhảy để bay, rồi đáp sang thú khác (stamina hồi đầy) |
| Grip ≥ yêu cầu cộng thêm nhịp bấm BALANCE | ⚡ Stamina ≥ Required; stamina tụt, tim capture tăng |
| Mỗi lần cưỡi chỉ được 1 con | Một lượt bắt được nhiều con, có bảng GREAT RUN và Revive |
| Máy chạy bộ, phải bấm Train | Máy lò xo tự nảy, nâng cấp stamina/giây |
| Chưa có | Index reward, Fuse Machine, kích thước TINY/BIG/GIANT, Sell |

## 8. Quan sát từ video (Bi Huỳnh, youtu.be/TIKPzBBXuHk)
- **START ZONE**: một dải chữ "START ZONE" kẻ ngang mặt đất. Bước qua dải này thì người chơi tự cưỡi pet đang equip ở ô hotbar Q (vd Raptor cầu vồng).
- **Đường chạy**: một cánh đồng dài và rộng, biome nối tiếp nhau (cỏ → sa mạc → tuyết → xương...). Hai bên có đồi hoặc vách. Đàn thú chạy cùng chiều phía trước.
- **HUD khi chạy**:
  - Giữa trên cùng: thanh tiến trình gồm các icon biome, có dấu vị trí người chơi.
  - Trên phải: nút "My pen" để về nhà.
  - Dưới phải: nút Jump (Space). Cạnh đó là **vòng xanh** (stamina, dạng donut) và **bánh hồng** nhỏ (capture).
  - Trái: ô "N SECURED" hiện icon các thú đã bắt trong lượt. Dưới cùng giữa: hotbar pet.
  - Dưới trái: ⚡ Stamina và $ Cash.
- **Mục tiêu**: vòng tròn vàng trên mặt đất đánh dấu con sẽ đáp xuống. Nhãn thú ghi "Required ⚡X", con nào thiếu thì hiện chữ đỏ "Not enough stamina".
- **Máy tập ở nhà**: ngồi lên máy hình khủng long nhún nhảy, chỉ số "+31.6 ⚡" bay lên liên tục.
- **Jurassic Airlines**: "Buy once. Fly forever." Mỗi tier là một Pteranodon tương ứng một zone, có giá tiền và yêu cầu ⚡ (vd Zone 2 $100K ⚡49, Zone 3 $25M ⚡90, Zone 5 $1B ⚡180).
- Hai đồng hồ dưới phải ("In 10m", "In 0m 41s", có icon mặt trăng) là sự kiện / chu kỳ ngày đêm. Video không cho thấy rõ đồng hồ của lượt chạy, nên phần đó vẫn theo mô tả của user.

## 9. Quan sát từ video thứ 2 (CHALLS guide, youtu.be/KC5iiD8iHYc) và ảnh ref của user
- **Tư thế cưỡi**: người chơi **ngồi giạng chân giữa lưng** pet (hông chạm lưng, chân hai bên thân), vừa cưỡi vừa quay vòng dây thừng vàng. Pet thường cỡ ngang hoặc nhỉnh hơn nhân vật.
- **Bay**: khi bay, nút Jump đổi thành **mũi tên xuống**; bấm thì lao xuống để đáp. Đáp được lên pet khác thì sạc lại stamina. Hết stamina thì kết thúc lượt.
- **Dino Machine**: con khủng long nhỏ dạng **ngựa bập bênh trên lò xo** (lò xo + đế tròn). Ngồi lên thì nó lắc lư, số "+0.4 ⚡" bay lên liên tục. Cạnh đó có biển "Upgrade Machine".
- **Chuồng**: nền gạch lego màu cát, hàng rào gỗ thấp.
- **Nhà**: quảng trường cỏ lego rất rộng, chuồng của các người chơi xếp quanh. Lối ra là bệ cát ghi "Khu vực khởi đầu", dẫn vào cánh đồng.
- **Đường chạy**: cánh đồng lego rộng hơn 100 m, ô cỏ hai sắc kiểu bàn cờ. Hai bên là **vách bậc thang lego** (đỉnh cỏ, mặt vách nhạt màu) uốn cong theo đường. Cây khối và bụi hoa thưa thớt, có sương mù ở xa.
- **HUD**: bảng "GOAL" (nhiệm vụ) bên trái, panel Aura dạng thẻ ngang (Lime ×1.75 $5K, Cyan ×2 $75K, Cobalt ×2.25 $1.5M, Violet ×2.5 $30M...).
