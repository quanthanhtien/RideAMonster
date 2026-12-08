# Ride a Dino – Báo cáo xử lý Gap (không multiplayer)

Đầu vào: `D:\download\RideADino_GapNotes_NoMultiplayer.md`. Ngày: 2026-11-12. Build Unity: scene `Assets/_Game/Scenes/Game.unity` (đã rebuild: 10 Era, 50 đoạn hẻm núi Blender, track end z=5036).

Quy ước: **[SRC]** = có nguồn gốc (link/video). **[VERIFY]** = số tự đặt, chưa xác minh trên Roblox build, KHÔNG phải số gốc. Trạng thái: ✅ đã sửa · ⚠️ sửa một phần · ⏸ chờ dữ liệu gốc · ⛔ ngoài phạm vi.

Nguồn:
- S1 Bloxodes Eras – https://bloxodes.com/wiki/ride-a-dino/eras
- S2 Bloxodes Auras – https://bloxodes.com/wiki/ride-a-dino/auras
- S3 Bloxodes beginner guide – https://bloxodes.com/articles/ride-a-dino-beginner-guide
- S4 games.gg Mutations & Sizes – https://games.gg/roblox/guides/mutations-and-sizes/
- S5 progameguides Mutations/Sizes – https://progameguides.com/roblox/ride-a-dino-mutations-sizes-multipliers-how-to-get/
- S6 allthings.how Stamina & Pet Pen – https://allthings.how/ride-a-dino-beginner-s-guide-to-stamina-and-the-pet-pen/
- S7 robloxguide.wiki (eras / dino machines) – https://robloxguide.wiki/ride-a-dino/guides/ride-a-dino-eras
- V  Video tham chiếu `Ride A Dino GUIDE! [KC5iiD8iHYc].mp4` (+ `Docs/VideoAnalysis.md`, `Docs/VideoTranscript_KC5iiD8iHYc.txt`)

---

## P0

### 1. Era / map progression — ✅ (số liệu tiến trình ⚠️ VERIFY)
| | |
|---|---|
| **Original** | 10 Era theo thứ tự: Plains → Forest → Desert → Jungle → Snow → Giant Forest → Abyss Ocean → Volcano → Extinction → Cosmic. Era mở bằng flyer (Jurassic Airlines): Fern Flyer (Forest), Dune Hopper 25M (Desert), Frostwing 1B (Snow), Canopy (Giant Forest). [SRC S1] — S7 quảng cáo "nine eras": có xung đột 9/10, chọn S1 vì liệt kê đủ tên. |
| **Unity trước** | 13 zone tự đặt (Green Hill, Sandy Dunes, Coral Reef, Prehistory, Starry Night…). |
| **Unity hiện tại** | 10 Era đúng tên/thứ tự S1 (`GameContentBuilder.Eras`). Pet của các zone cũ được gộp vào Era gần nhất (Abyss Ocean, Volcano, Cosmic có 16 loài; còn lại 8). 10 palette + 10 kiểu hẻm núi Blender (`Tools/Blender/zone_styles.json`, `MapGenerator.Biomes`). Tên flyer hiển thị trong mô tả zone. |
| **Difference** | Giá mở Era: Desert 25M, Snow 1B là [SRC]; Forest 2.5M, Jungle 160M, Giant Forest 6.3B, Abyss 40B, Volcano 250B, Extinction 1.6T, Cosmic 10T là [VERIFY] (nội suy). Tên flyer Vine Glider / Tide Rider / Ember Wing / Fossil Flyer / Star Sail là [VERIFY] (tự đặt). Required theo Era (8 → 20 000) là [VERIFY]. Danh sách loài theo Era đến từ asset Steal-Escape, không phải roster gốc. |
| **Evidence** | S1; ảnh render 10 Era (Forest vs Giant Forest có cây to ×2.6; Snow trắng vs Abyss teal; Desert vàng vs Extinction tro). |
| **Task còn lại** | Lấy giá flyer/Required thật từ Roblox build; thay roster loài khi có danh sách gốc; kiểm tra chiều dài Era (hiện 500 m/Era [VERIFY]). |

### 2. Dino Machine / Grip — ⚠️
| | |
|---|---|
| **Original** | Video: máy Dodo, Compy, Parasaurolophus… (tập Grip theo giây). Bảng cấp/giá/chỉ số đầy đủ: KHÔNG tìm thấy nguồn. |
| **Unity trước** | 4 máy; "Compy" dùng model Triceratops, "Parasaurolophus" dùng model Ankylosaurus (sai loài). |
| **Unity hiện tại** | Đổi tên theo đúng model đang có: Dodo Machine (2/s, $300) · Triceratops Machine (5/s, $15K) · Ankylosaurus Machine (12/s, $250K) · T-Rex Machine (30/s, $5M). Không còn tên–model sai loài. |
| **Difference** | Asset ripped không có model Compy/Parasaurolophus (đã tìm trong `D:\dev\Secret\Asset` và project). Số cấp, giá, Grip/s là [VERIFY]. |
| **Evidence** | V (tên máy trong video); tìm file `*compy*`, `*parasaur*` → 0 kết quả. |
| **Task còn lại** | ⏸ Cần bảng máy gốc + model đúng loài (hoặc dựng model Blender) rồi mới khôi phục tên Compy/Parasaurolophus. |

### 3. Size — ✅ (tỉ lệ ⚠️ VERIFY)
| | |
|---|---|
| **Original** | Tiny ×0.75, Big ×1.5, Giant ×3, Huge ×5, Colossal ×10 (thu nhập). [SRC S4, S5] |
| **Unity trước** | Tiny / Normal / Big / Giant. |
| **Unity hiện tại** | `PetSize { Tiny, Normal, Big, Giant, Huge, Colossal }`, hệ số đúng S4; Fuse lên tới Colossal. Đã test: thẻ "MAGMA COLOSSAL Chicken" hiển thị đúng nhãn/màu. |
| **Difference** | Tỉ lệ roll (Tiny 24%, Big 14%, Giant 2.7%, Huge 1%, Colossal 0.3%), scale model và hệ số Required là [VERIFY]. |
| **Evidence** | S4; mô phỏng 100 000 lần: 23 994 / 58 117 / 13 920 / 2 694 / 1 019 / 256. |
| **Task còn lại** | Xác minh tỉ lệ thật. |

### 4. Mutation — ✅ (tỉ lệ ⚠️ VERIFY)
| | |
|---|---|
| **Original** | Silver ×1.25, Golden ×1.5, Rainbow ×2.25, Magma ×4 (chỉ ở biome núi lửa; Meteor Shower tăng tỉ lệ), Spectral (chưa công bố). Size và Mutation cộng dồn kiểu cộng. [SRC S4] |
| **Unity trước** | Normal / Golden / Magma; nhân hệ số. |
| **Unity hiện tại** | `DinoVariant` thêm Silver, Rainbow (màu HSV động), Spectral (để sẵn, tỉ lệ 0). `PetValue.Multiplier` cộng dồn (ví dụ Silver+Big = 2.75, Magma+Colossal = 14 — đã test). Magma chỉ roll ở Volcano/Extinction, ×5 khi có Meteor Shower. Luck ×2 cho tất cả mutation. |
| **Difference** | Tỉ lệ cơ bản (Silver 7%, Golden 4%, Rainbow 0.8%, Magma 1%) và hệ số Luck là [VERIFY]. VFX hiện chỉ là tint màu. |
| **Evidence** | S4; mô phỏng 100 000 lần ở biome magma: Normal 87 285, Golden 4 001, Magma 974, Silver 6 932, Rainbow 808. |
| **Task còn lại** | Xác minh tỉ lệ; thêm VFX riêng (lấp lánh cho Silver, vệt cầu vồng cho Rainbow). |

### 5. Fuse — ✅ (một số quy tắc ⚠️ VERIFY)
| | |
|---|---|
| **Original** | 3 pet cùng loài và cùng size → 50% thành công, Luck tăng tỉ lệ. [SRC S3/S6] |
| **Unity hiện tại** | Ghép 3 pet cùng loài + cùng size; thành công thì giữ con tốt nhất và tăng 1 size (tới Colossal), thất bại thì mất cả 3. Colossal không được fuse. `FuseChance = 0.5`, có Luck thì 0.75 (đã test). |
| **Difference** | "Thất bại mất cả 3" và hệ số Luck ×1.5 là [VERIFY]. |
| **Task còn lại** | Xác minh hình phạt khi thất bại. |

## P1

### 6. Slipstream — ⏸
Original: không có nguồn mô tả cơ chế (không có trong S1–S7 hay video). Unity: chưa có. Theo quy tắc nghiệm thu, **không tự chế**. Task: chờ capture gameplay gốc.

### 7. Event / Live event — ⚠️
| | |
|---|---|
| **Original** | Video: góc dưới phải có 2 bộ đếm (thiên thạch, mặt trăng). Meteor Shower tăng tỉ lệ Magma [SRC S4, V]. Trang event của Bloxodes không có lịch chi tiết. |
| **Unity hiện tại** | Bộ đếm ở góc dưới phải (icon thiên thạch + mặt trăng), luôn hiển thị và đếm mỗi frame. Meteor Shower có banner "METEOR SHOWER!", kéo dài 3 phút, Magma ×5. |
| **Difference** | Chu kỳ 25 phút và thời lượng 3 phút là [VERIFY]. Chưa có event map/event currency/event shop vì chưa có nguồn. |
| **Task còn lại** | Xác minh lịch event. |

### 8. Secret spawn / herd reset — ⚠️
Original: bộ đếm mặt trăng trong video khoảng 5 phút, khớp với reset đàn [V]. Unity: reset mỗi 300 s, banner "ALL HERDS RESET!", đàn có sẵn trước khi chạy. Tỉ lệ Secret 0.6% là [VERIFY]. Task: xác minh tỉ lệ Secret và điều kiện spawn.

### 9. Monetization / Shop — ✅ (mapping offline)
| | |
|---|---|
| **Original** | 2X Money (199 Robux), Cash Packs, Luck, Aura Shop. [SRC S3] |
| **Unity trước** | Nút Shop mở thẳng Aura Shop; chỉ có placeholder x2 Cash. |
| **Unity hiện tại** | Panel SHOP riêng: Luck Boost (10 phút), 2X Money (5 phút), Cash Pack (tương đương 10 phút thu nhập), và link sang Aura Shop. Tất cả dùng rewarded ad thay Robux (đúng ghi chú "không cần sao chép Robux"). |
| **Difference** | Thời lượng buff và giá trị Cash Pack là [VERIFY]. Chưa tích hợp IAP thật. |
| **Task còn lại** | Tích hợp IAP/Ads SDK khi lên mobile. |

## P2 (đã có, cần test với capture gốc)
| # | Hiện tại | Ghi chú |
|---|---|---|
| 10 Jump/slam | Nhảy ngắn (14 m/s, g 22); khi rơi tự đáp lên dino trong 11 m; bấm lần 2 để slam (24 m/s); rơi xuống đất mà không có dino → YOU FELL | Hành vi đúng theo video [V]; tất cả số là [VERIFY] |
| 11 Taming | Vòng xanh/đỏ; thua thì bị dino giẫm; rideSeconds = clamp(6·√(St/Req), 3, 20) | Công thức là [VERIFY] |
| 12 Spawning | Đàn trên đường có sẵn từ đầu; reset 300 s | Số lượng và khoảng spawn là [VERIFY] |
| 13 Ranch | 5→20 slot Active; Deposit All, Equip Best, Sell | Giá nâng chuồng và offline 35% là [VERIFY] |
| 14 Aura/Index | 11 Aura (Silver 100 → Divine 5Qa) [SRC S2]; Index cộng Stamina | Công thức Index là [VERIFY] |
| 15 UI | HUD theo layout video (pill Stamina/Cash, GOAL, Shop/Index, hotbar, bộ đếm) | Ảnh: `Temp/DevShots/gap_hud.png`, `gap_shop.png`, `gap_coll.png` |

## Ngoài phạm vi ⛔
Multiplayer, đồng bộ mạng, tranh bắt dino, NPC giả lập, Slipstream (bản multiplayer).

## File đã sửa trong đợt này
`GameContentBuilder.cs` (Eras, EraIncome, máy, Aura) · `GameData.cs` (Size/Variant/PetValue/Luck) · `GameManager.cs` (Fuse, Luck) · `HerdSpawner.cs` (Meteor, ResetIn, roll mutation) · `GameUI.cs` (Shop, bộ đếm) · `MapGenerator.cs` (10 palette, cây Giant Forest) · `Tools/Blender/zone_styles.json` + `build_canyon.py` (50 đoạn) · `Resources/UI/icon_meteor.png`, `icon_moon.png`.
