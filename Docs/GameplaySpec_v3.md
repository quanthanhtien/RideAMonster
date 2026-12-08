# Ride A Dino – Gameplay Spec (bản đang làm)

2026-11-12 · Bản lưu từ tài liệu online: https://claude.ai/artifact/TwW7AHzmenoayp5q61S6PC

Tài liệu mô tả gameplay hiện có trong bản Unity RideADino_New để đối chiếu với game gốc trên Roblox. Mọi con số lấy từ code và dữ liệu build hiện tại.

## 1. Vòng chơi chính

Một vòng chơi đi từ nhà ra hẻm núi bắt pet, rồi mang pet về chuồng để kiếm tiền, sau đó dùng tiền tăng Stamina để bắt được pet mạnh hơn.

1. Người chơi xuất hiện ở khu nhà (z=12), gồm chuồng của mình, 4 nhà NPC, các quầy hàng và máy tập lò xo.
2. Đi bộ khoảng 24 m qua vạch **START ZONE** (z=28) thì lượt chạy bắt đầu, người chơi đi bằng chân.
3. Pet hoang đã chạy sẵn trong hẻm núi từ trước khi qua vạch (khoảng 10 con).
4. Bấm **Nhảy** để nhảy một cú vòng cung. Đang rơi mà có pet đủ sức trong 11 m thì tự nhảy lên lưng nó; bấm lần nữa trên không thì lao thẳng xuống pet có vòng vàng.
5. Ngồi trên pet hoang thì **thanh tim** đầy dần (thuần phục) và **stamina** tụt dần. Tim đầy trước thì bắt được, pet vào danh sách SECURED.
6. Nhảy sang pet khác thì stamina hồi đầy. Cứ thế bắt nhiều con trong một lượt.
7. Lượt kết thúc khi: rơi xuống đất mà không có pet nào để đáp, hết stamina lúc đang cưỡi pet của mình, chạm vùng chưa mở khóa, hoặc bấm **My pen**.
8. Bảng kết quả hiện số pet bắt được và quãng đường, rồi về nhà.
9. Ở nhà, pet đã bắt nằm trong hotbar. Chọn một con thì nhân vật ôm nó trên tay; đi vào chuồng bấm **Place** để đặt vào.
10. Pet trong chuồng (ô Active) tạo tiền mỗi giây. Tiền dùng mua máy tập, aura, mở zone, nâng chuồng.
11. Ngồi máy tập lò xo để tăng Stamina, rồi quay lại hẻm núi bắt pet zone cao hơn.

## 2. Điều khiển và HUD

Bố cục HUD làm theo video gốc: stamina và tiền ở góc dưới trái, bảng GOAL góc trên trái, Shop/Index bên trái, hotbar ở giữa đáy.

| Điều khiển | PC | Điện thoại |
| --- | --- | --- |
| Di chuyển / lái pet trái-phải | WASD | Joystick bên trái |
| Nhảy / lao xuống | Space | Nút mũi tên (đổi thành mũi tên xuống khi đang ở trên không) |
| Tương tác (máy tập, chuồng, quầy, Ride pet) | E | Nút tương tác hiện khi đứng gần |
| Xoay camera | Chuột phải kéo | Vuốt nửa phải màn hình |
| Zoom camera (×0,45–×2,2) | Lăn chuột | Chụm/mở hai ngón |

**HUD ở nhà**

| Vị trí | Thành phần | Chức năng |
| --- | --- | --- |
| Dưới trái | Ô Stamina (icon tia sét) + nút "+" | Hiện Stamina hiện tại; "+" mở bảng Aura |
| Dưới trái | Ô Tiền + thu nhập/giây + nút "+" | "+" xem quảng cáo nhân đôi tiền 5 phút (placeholder) |
| Trên trái | Bảng GOAL | Mục tiêu kế tiếp: bắt pet, đặt vào chuồng, mua Dino Machine (thanh tiến độ tiền/300), bắt pet tốt hơn |
| Trên giữa | Dải hướng dẫn tối | Câu hướng dẫn tutorial |
| Trái | Nút Shop (đỏ), Index (xanh) | Shop mở bảng SHOP (Luck Boost, 2X Money, Cash Pack, link sang Aura Shop); Index mở bộ sưu tập |
| Phải | Nút bàn chân, nút cài đặt | Danh sách pet của bạn; cài đặt |
| Đáy giữa | Hotbar 7 ô | Pet đã bắt chưa đặt vào chuồng; bấm để cầm |

**HUD khi chạy** (ô Stamina, Tiền, hotbar vẫn giữ)

| Thành phần | Chức năng |
| --- | --- |
| Dải icon zone trên cùng + chấm vàng | Tiến độ trên toàn tuyến 10 era |
| Ô khoảng cách "N m" | Quãng đường từ lúc xuất phát; dưới đó tên zone và Stamina |
| "N SECURED" xanh góc trên trái | Số pet đã bắt trong lượt, kèm icon từng con |
| Nút My pen (đỏ) | Kết thúc lượt, về nhà |
| "Steer left/right" | Hiện khi đang cưỡi |
| Thanh STAMINA mỏng | Thời gian còn lại trên pet hiện tại |
| Vòng vàng nét đứt dưới pet | Pet mục tiêu khi nhảy |
| Dấu "!" + khoảng cách trên pet | Pet gần nhất phía trước mà bạn đủ sức bắt |
| Vòng tròn cạnh pet | Xanh: tiến độ thuần phục; đỏ + "Not enough stamina": pet quá mạnh |
| Thẻ "IT'S YOURS!" xanh góc trái | Hiện 2,5 giây khi bắt được pet, có icon |

## 3. Lượt chạy: bắt đầu, nhảy, lao xuống

Lượt chạy bắt đầu khi bước qua vạch START ZONE, và cơ chế nhảy là một cú vòng cung ngắn như video, không bay lơ lửng.

**Bắt đầu lượt**

- Chưa chọn pet để cưỡi: người chơi **chạy bộ** (12 m/s), lái trái-phải trong lòng hẻm núi, lasso quay trên đầu.
- Đã chọn pet để cưỡi (bấm Ride trong chuồng): pet đó xuất hiện dưới chân và người chơi cưỡi ngay từ vạch.
- Có thể bắt đầu ở zone đã mở bằng Jurassic Airlines.
- Đàn thú: khoảng 10 pet hoang luôn chạy trong hẻm núi, kể cả khi chưa vào lượt. Pet chạy về phía trước với tốc độ bằng 60% tốc độ chạy của loài đó; con tụt lại phía sau 25 m bị xóa và pet mới xuất hiện phía trước (14–85 m).
- Loài xuất hiện theo zone đang đứng, bốc ngẫu nhiên theo trọng số. Con đầu tiên của lượt luôn là con dễ nhất của zone.

**Nhảy**

1. Bấm Nhảy (khi đang chạy bộ hoặc đang cưỡi): bật lên với vận tốc 14 m/s, trọng lực 22 m/s², bay về phía trước theo tốc độ lúc nhảy. Thời gian trên không khoảng 1,3 giây.
2. Trên không vẫn lái trái-phải được. Stamina **không tụt** khi ở trên không.
3. **Tự nhảy vào pet**: khi đang rơi, nếu có pet bạn đủ sức cưỡi trong bán kính 11 m phía trước, nhân vật tự nhắm và đáp trúng lưng nó, không cần bấm thêm.
4. **Lao xuống (SLAM)**: bấm Nhảy lần nữa trên không thì lao thẳng xuống pet đang có vòng vàng (24 m/s), đáp trúng hiện chữ "SLAM!" và rung camera.
5. **Rơi xuống đất mà không có pet**: lượt chạy kết thúc ngay với lý do "YOU FELL!", hiện bảng kết quả rồi về nhà cùng các pet đã bắt.
6. Đáp lên pet quá mạnh (Stamina không lớn hơn Required): bị hất ngược lên một đoạn ngắn, hiện vòng đỏ "Not enough stamina", rồi rơi tiếp (có thể tự nhảy vào con khác hoặc rơi xuống đất).

**Các cách kết thúc lượt**

| Lý do | Kết quả |
| --- | --- |
| Rơi xuống đất không có pet ("YOU FELL!") | Bảng kết quả, về nhà |
| Hết stamina lúc cưỡi pet đã thuần hoặc pet của mình | Pet hất xuống, rơi, hỏi hồi sinh (3 lượt miễn phí/ngày), không hồi sinh thì kết thúc |
| Thuần phục thất bại (mục 4) | Bị giẫm, rồi hỏi hồi sinh |
| Chạm cổng zone chưa mở ("ZONE LOCKED AHEAD!") | Bảng kết quả, về nhà |
| Bấm My pen | Về nhà ngay |

## 4. Thuần phục

Ngồi trên pet hoang là một cuộc đua giữa thanh tim (thuần phục) và thanh stamina: tim đầy trước thì bắt được, stamina hết trước thì bị hất xuống và giẫm.

- **Điều kiện cưỡi**: Stamina của bạn phải **lớn hơn** Required của pet (Required = giá trị cơ bản × hệ số kích cỡ, xem mục 7). Mỗi pet hiện nhãn: kích cỡ (TINY/BIG/GIANT), độ hiếm theo màu, tên, "Required ⚡N".
- **Thanh tim**: đầy trong `captureTime` giây = 2,5 + 0,45 × thứ hạng trong zone + 0,2 × số zone, khoảng 2,5–9 giây.
- **Thanh stamina**: có thời lượng `rideSeconds` = 5 × 1,2 × √(Stamina / Required), kẹp trong 3–20 giây. Stamina càng vượt xa Required thì cưỡi càng lâu.
- **Hiển thị**: vòng tròn xanh cạnh pet đầy dần theo thanh tim; lasso căng từ tay tới cổ pet như dây cương.
- **Thành công**: tim bung, thẻ "IT'S YOURS!", pet vào danh sách SECURED của lượt. Bạn vẫn ngồi trên con đó và có thể nhảy tiếp sang con khác.
- **Nhảy sang con khác**: stamina hồi đầy 100% cho con mới (tính lại `rideSeconds` theo Required của con mới).
- **Thất bại** (stamina hết khi tim chưa đầy):
    1. Pet hất người chơi văng ra phía trước, có xoay người, "TAMING FAILED!".
    2. Pet lao tới, chồm lên và giẫm: nhân vật bị ép dẹt, rung camera, tiếng gầm, bụi, "STOMPED!".
    3. Pet bỏ chạy, nhân vật đứng dậy, hiện bảng hồi sinh (hoặc kết thúc lượt nếu hết lượt hồi sinh).
- **Vị trí ngồi**: điểm yên tính từ lưới của con vật (giữa thân, bỏ qua vây và gai). Tư thế ngồi lấy từ clip Sitting_Player của Ride-a-Dino.

## 5. Sau lượt chạy: mang pet về và chuồng

Pet bắt được không tự vào chuồng: người chơi phải cầm từng con về đặt vào, như trong video.

1. Bảng kết quả ("GREAT RUN!" nếu bắt được, "RUN OVER" nếu không) hiện lý do kết thúc, số pet, quãng đường và thẻ từng pet. Bấm nút để về nhà.
2. Pet đã bắt nằm trong **hotbar 7 ô** ở đáy màn hình (icon, kích cỡ, tên). Dữ liệu này được lưu nên thoát game vẫn còn.
3. Về tới nhà, nhân vật tự cầm con đầu tiên; bấm ô khác để đổi. Pet được **ôm trên tay**, hai tay đưa lên.
4. Dải thông báo: "Holding <tên> · WALK INTO YOUR PEN TO PLACE IT"; bảng GOAL ghi "Put it in your pen".
5. Đứng trong chuồng, bấm **Place** (E): pet vào chuồng — vào ô Active nếu còn chỗ, không thì vào kho (Stored). Hiện "<tên> is in your pen!" và nhân vật tự cầm con kế tiếp. Nút **Deposit all** đặt hết một lần.
6. Pet trong chuồng đi lang thang, trên đầu ghi tên và tiền/giây.
7. **Chọn pet để cưỡi**: đến gần một pet trong chuồng, bấm **Ride** — lượt sau bạn sẽ cưỡi con đó từ vạch xuất phát.

**Chuồng**

| Cấp chuồng | Số ô Active | Giá nâng lên cấp này |
| --- | --- | --- |
| 1 | 5 | — |
| 2 | 7 | 1.000 |
| 3 | 9 | 25.000 |
| 4 | 12 | 600.000 |
| 5 | 15 | 15 triệu |
| 6 | 20 | 500 triệu |

Chỉ pet ở ô Active tạo tiền; nút **Equip Best** đặt các con kiếm nhiều nhất vào ô Active. Bán pet ở quầy Sell Pets được giá bằng 60 giây thu nhập của con đó. Khi offline, chuồng vẫn kiếm 35% thu nhập, tối đa 8 giờ.

## 6. Stamina và tiến trình

Stamina quyết định bạn cưỡi được pet nào; người chơi mới có 20 Stamina, chưa có aura.

**Công thức**: Stamina = sàn (20 + Stamina đã tập + Stamina từ Index) × hệ số Aura đang đeo (chưa có aura = ×1).

**Dino Machine** (máy tập lò xo trong chuồng): ngồi lên thì con pet trên lò xo lắc lư và cộng Stamina mỗi giây, hiện "+N ⚡". Mỗi nhà có máy riêng; các cấp sau mua ở bảng Machine cạnh máy, con pet trên lò xo đổi theo cấp.

| Cấp máy | Pet trên lò xo | Stamina/giây | Giá |
| --- | --- | --- | --- |
| 1 | Dodo | 2 | 300 |
| 2 | Triceratops | 5 | 15.000 |
| 3 | Ankylosaurus | 12 | 250.000 |
| 4 | T-Rex | 30 | 5 triệu |

Tên máy theo đúng model đang có; video gốc có Compy/Parasaurolophus nhưng asset không có model đó. Số cấp, giá và Stamina/giây là tự đặt (chưa xác minh).

Mua đủ 4 cấp rồi, bảng Machine chuyển sang **Upgrade Machine**: mỗi cấp +0,25 hệ số tốc độ tập, giá bắt đầu 500 và nhân 2,6 mỗi cấp, tối đa 20 cấp.

**Aura** (mua ở Aura Shop hoặc nút Shop; chỉ đeo 1 cái, không cộng dồn, không tăng tiền)

| Aura | Độ hiếm | Hệ số Stamina | Giá |
| --- | --- | --- | --- |
| Silver | Common | ×1,5 | 100 |
| Lime | Common | ×1,75 | 5.000 |
| Cyan | Uncommon | ×2 | 75.000 |
| Cobalt | Uncommon | ×2,25 | 1,5 triệu |
| Violet | Rare | ×2,5 | 30 triệu |
| Pink | Rare | ×2,75 | 750 triệu |
| Golden | Epic | ×3 | 20 tỷ |
| Blaze | Epic | ×3,25 | 500 tỷ |
| Crimson | Legendary | ×3,5 | 12,5 nghìn tỷ |
| Emerald | Legendary | ×3,75 | 300 nghìn tỷ |
| Divine | Mythic | ×4 | 5 triệu tỷ |

**Index**: lần đầu bắt mỗi loài thì mở một ô trong Index. Claim All thưởng tiền = 30 giây thu nhập của loài (tối thiểu 50) và cộng Stamina vĩnh viễn = (1 + bậc độ hiếm) × (1 + số zone) × 0,6.

**Cấp người chơi**: +20 XP mỗi lần bắt, +0,5 XP mỗi giây tập (cấp hiện đang ẩn trên HUD cho giống game gốc).

## 7. Pet: độ hiếm, kích cỡ, biến thể, Fuse

Có 111 loài pet lấy từ Steal-Escape, gộp vào 10 era của game gốc (Abyss Ocean, Volcano, Cosmic mỗi era 16 loài, các era khác 8 loài) cùng 7 pet sự kiện. Mỗi con bắt được còn quay ngẫu nhiên kích cỡ và biến thể.

- **Độ hiếm**: Common, Uncommon, Rare, Epic, Legendary, Mythic, Cosmic, Divine, Eternal, Secret. Độ hiếm càng cao thì mô hình to hơn, chạy nhanh hơn, thuần phục lâu hơn.
- **Thu nhập**: 2 × 10^era × 30^(thứ hạng trong era), cộng dồn hệ số kích cỡ và biến thể (chưa xác minh).
- **Required**: mỗi zone có một khoảng (mục 8), 8 loài trong zone rải từ thấp tới cao.
- **Tốc độ chạy**: 8,5 + 0,55 × số zone + 0,12 × thứ hạng, tối đa 17 m/s.

Hệ số thu nhập theo games.gg (nguồn); tỉ lệ xuất hiện, kích thước và Required là tự đặt (chưa xác minh). Kích cỡ và biến thể **cộng dồn**: hệ số = (kích cỡ nếu khác Normal) + (biến thể nếu khác Normal). Ví dụ Silver + Big = 1,25 + 1,5 = ×2,75.

| Kích cỡ | Tỉ lệ xuất hiện | Thu nhập |
| --- | --- | --- |
| TINY | 24% | ×0,75 |
| Normal | 58% | ×1 |
| BIG | 14% | ×1,5 |
| GIANT | 2,7% | ×3 |
| HUGE | 1% | ×5 |
| COLOSSAL | 0,3% | ×10 |

| Biến thể | Tỉ lệ cơ bản | Thu nhập | Ghi chú |
| --- | --- | --- | --- |
| Silver | 7% | ×1,25 | bạc |
| Golden | 4% | ×1,5 | vàng |
| Rainbow | 0,8% | ×2,25 | màu đổi liên tục |
| Magma | 1% | ×4 | chỉ ở Volcano/Extinction; ×5 tỉ lệ khi có Meteor Shower |
| Spectral | – | chưa công bố | để sẵn, chưa xuất hiện |

Luck Boost (Shop) nhân đôi tỉ lệ mọi biến thể.

**Fuse Machine**: đưa 3 con cùng loài và cùng cỡ, tỉ lệ thành công 50% (75% khi có Luck). Thành công: con tốt nhất tăng một cỡ (tối đa COLOSSAL), hai con kia mất. Thất bại: mất cả 3 con (chưa xác minh).

**Meteor Shower**: mỗi 25 phút có 3 phút mưa thiên thạch, kèm banner; đồng hồ đếm ngược ở góc dưới phải (icon thiên thạch). Đồng hồ mặt trăng là lần reset đàn kế tiếp.

**Secret / sự kiện**: mỗi lần sinh pet có 0,6% là pet sự kiện; pet sự kiện hoặc từ Eternal trở lên xuất hiện sẽ báo banner "SECRET SPAWN!" kèm tên zone.

## 8. Map và zone

Tuyến đường là một hẻm núi cong dài khoảng 5 km dựng trong Blender (50 đoạn), chia 10 era × 500 m, mỗi zone có màu, dáng địa hình và vật thể riêng.

- **Khu nhà**: sân cỏ ô caro, chuồng của bạn ở giữa (z≈−6), 4 nhà NPC hai bên, quầy Sell Pets, Jurassic Airlines, Fuse Machine, Aura Shop, bao quanh bởi vách đá bậc thang.
- **Vạch START ZONE**: nền cát có chữ, cách cửa chuồng khoảng 24 m.
- **Hẻm núi**: đường uốn theo hai sóng sin chồng nhau (biên độ 46 m và 15 m), lòng đường rộng 64 m, nền nhấp nhô nhẹ.
- **Kiểu đoạn** (mỗi đoạn 100 m): C = vách hai bên, 3 bậc có mép cỏ; L/R = bên trái/phải là vực thẳm có gờ cỏ và đảo lego nổi; O = cao nguyên mở, vực hai bên.
- **Vật thể**: khối lego to nhỏ (có chồng), cảnh nền xa theo zone (núi mesa, tháp đá, núi lửa, đảo bay), dây cờ đuôi nheo ngang đường mỗi ~140 m, cây/xương rồng/đá/xương/san hô/tinh thể lấy từ asset gốc.
- **Tầm nhìn**: sương mù từ 35 m tới 175 m, màu trời và sương đổi mượt theo zone.
- **Cổng zone**: màn chắn xanh mờ giữa hai zone; zone chưa mở thì chạm cổng là kết thúc lượt.
- **Jurassic Airlines**: trả tiền một lần để mở zone và chọn zone xuất phát cho lượt sau.
- **ALL HERDS RESET!**: mỗi 300 giây, đàn pet trên đường được thay mới.

| # | Era | Required | Giá mở (flyer) | Kiểu đoạn | Cảnh nền |
| --- | --- | --- | --- | --- | --- |
| 1 | Plains | 8–30 | miễn phí | C C L O C | mesa |
| 2 | Forest | 30–80 | 2,5 triệu (Fern Flyer) | C R C C L | mesa |
| 3 | Desert | 80–200 | 25 triệu (Dune Hopper) | O L O O R | mesa |
| 4 | Jungle | 200–450 | 160 triệu (Vine Glider) | C C R C O | mesa |
| 5 | Snow | 450–900 | 1 tỷ (Frostwing) | L C O C R | tháp đá |
| 6 | Giant Forest | 900–1.700 | 6,3 tỷ (Canopy) | C C R C C | mesa, cây to ×2,6 |
| 7 | Abyss Ocean | 1.700–3.200 | 40 tỷ (Tide Rider) | O R O L O | tháp đá |
| 8 | Volcano | 3.200–6.000 | 250 tỷ (Ember Wing) | C L R C O | núi lửa |
| 9 | Extinction | 6.000–11.000 | 1,6 nghìn tỷ (Fossil Flyer) | C L O R C | núi lửa |
| 10 | Cosmic | 11.000–20.000 | 10 nghìn tỷ (Star Sail) | O O C O O | đảo bay |

Tên và thứ tự era, Fern Flyer, Dune Hopper 25 triệu, Frostwing 1 tỷ, Canopy lấy từ Bloxodes. Các giá, tên flyer và khoảng Required còn lại là tự đặt (chưa xác minh).

## 9. NPC và các hệ phụ

Game là chơi đơn, nên có NPC giả làm người chơi khác cho đỡ vắng; NPC không tranh pet của bạn.

- **NPC ở nhà**: 8 người, 2 người mỗi nhà NPC, dùng 14 skin nhân vật gốc và có tên trên đầu. Họ đi dạo, ngồi máy tập nhà mình 12–30 giây, hoặc đi qua vạch xuất phát rồi biến mất 25–70 giây như đang chạy lượt.
- **NPC trên đường**: khi bạn đang chạy, luôn có khoảng 5 NPC cưỡi pet của zone, thỉnh thoảng nhảy sang con khác; họ né người chơi và né nhau.
- **Máy tập NPC**: mỗi nhà NPC có máy riêng ghi "<tên>'s Machine", người chơi không dùng được.
- **Hồi sinh**: 3 lượt miễn phí mỗi ngày; hồi sinh xong tiếp tục bằng chân (hoặc trên pet cưỡi đã chọn).
- **Quảng cáo**: nút x2 Cash là chỗ đặt sẵn, chưa nối SDK quảng cáo thật.
- **Camera**: camera theo sau, tự xoay ra sau lưng khi chạy, zoom ×0,45–×2,2.
- **Tutorial**: dải hướng dẫn trên cùng dẫn qua các bước qua vạch, nhảy vào pet, giữ đến khi tim đầy, đặt pet vào chuồng, mua máy tập.

## 10. Khác biệt đã biết so với game gốc

Bảng dưới gom những chỗ bản này khác hoặc chưa chắc so với video và các trang hướng dẫn (Bloxodes, Roonby), để bạn đánh dấu khi so sánh.

| Mục | Bản đang làm | Game gốc (theo video/hướng dẫn) |
| --- | --- | --- |
| Pet và map | 10 era đúng tên gốc; pet vẫn là 111 pet Steal-Escape gộp theo era | Pet khủng long riêng cho từng era |
| Tên cấp máy tập | Đổi tên theo model đang có (Triceratops, Ankylosaurus) | Compy, Parasaurolophus (asset chưa có model) |
| Giá cấp máy 4 | T-Rex, 30/giây, 5 triệu (tự đặt) | Chưa thấy trong video |
| Tỉ lệ kích cỡ, biến thể | Hệ số khớp games.gg; tỉ lệ tự đặt | Tỉ lệ chưa có nguồn |
| Tốc độ tụt stamina, tốc độ đầy tim | Công thức tự đặt (mục 4) | Hướng dẫn không nêu số |
| Bị giẫm khi thuần phục thất bại | Có (theo yêu cầu) | Hướng dẫn chỉ nói bị hất xuống, pet chạy mất |
| Shop | Bảng SHOP: Luck, 2X Money, Cash Pack bằng xem quảng cáo | Shop Robux (2X Money 199 Robux, gói tiền) |
| Giờ sự kiện góc dưới phải | Có: Meteor Shower + reset đàn (chu kỳ tự đặt) | Có hai đồng hồ đếm ngược |
| Slipstream sau người chơi khác | Chưa có | Có thanh SLIPSTREAM khi chạy sau người khác |
| Người chơi khác | NPC giả lập | Người chơi thật (Roblox multiplayer) |
| Gamepass 2X Money, Robux packs | Thay bằng rewarded ad | Có |
| Vị trí ngồi | Đa số đúng; Dodo còn ngồi hơi cao | Đúng trên lưng |
