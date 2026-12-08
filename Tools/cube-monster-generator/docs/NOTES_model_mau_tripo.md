# Ghi chú rút ra từ model mẫu (Tripo) – dùng cho các model sau

## 0. QUY TẮC CHÍNH (người dùng, 24/11/2026) – CHỐT STYLE, TẠO MỚI TỪ ẢNH REF

- Model Tripo đã sửa (`PurpleAntlerBrute_TripoEdit`, ĐÃ DUYỆT) là **mẫu style + mẫu cách phân tích**, KHÔNG phải cách làm.
  Các monster sau được **tạo mới chỉ từ ảnh ref** (không Tripo, không model 3D mẫu), cho ra đúng style đã chốt.
- **Style đã chốt:** `config/style_lock/style_lock.json` ("chunky_lowpoly_block_v1"), đo từ model duyệt bằng `tools/measure_style.py`:
  1 mesh low-poly khối mập, cạnh hộp có vát (chamfer), shading phẳng, **mỗi mặt 1 màu phẳng**, 4 tông chính + 3 tông phụ + điểm nhấn
  vàng/trắng/tối, ~1.1k tam giác, rig 19 xương (Generic). Ngưỡng: tam giác 900–1500, diện tích mặt trung vị 0.05–0.16 H²,
  cạnh vát 18–38 %, cạnh hộp 38–62 %, ≤ 11 màu, 19 xương, tỷ lệ họ màu lệch ≤ 0.12 so với model duyệt.
  Kiểm: `python -I -X utf8 validation/style_validator.py <measured.json>`.

### Quy trình tạo monster mới từ ảnh ref (đã chạy thử trên brute)
1. **Phân tích ảnh ref:** tách nền BiRefNet (ComfyUI local, `tools/comfy_rmbg.py`) cho từng panel (front / side / 3-4) →
   `calibration.json` + `tools/extract_reference_masks.py` → `tools/reference_proportion_map.py`; palette = k-means pixel nhân vật,
   xếp thành ramp 4 tông chính + 3 tông phụ + vàng/trắng/tối.
2. **Blueprint khối V6** (body plan, landmark khớp, mặt 7 lớp, đồ thị sừng, accent) – bắt đầu từ blueprint gần nhất đã có.
3. **Fit tự động vào silhouette ảnh** (không cần model 3D): `python -I -X utf8 tools/fit_to_mesh_target.py <bp.json> --sweeps 8`
   (chế độ 2D khi không có `mesh_target`; mỗi bước chỉ được giữ nếu IoU tăng **và không làm hỏng luật** – tỷ lệ, sừng, thứ tự landmark,
   chân chạm đất; hộp sọ không được fit). Brute: front 0.793→0.867, side 0.782→0.838, 3/4 0.766→0.819, 0 vi phạm.
   Sau đó `qa_v6.evaluate` phải sạch hard-gate (sửa tay nếu cần: đồng tử lún vào mắt, nâng thân cho Walk/Run/Roar của knuckle-walker).
4. **Pass style:** `blender --background --factory-startup --python tools/stylize_from_blueprint.py -- <bp.json> <out> <Tên> 0.055 1150`
   – mỗi đoạn xương union riêng (voxel 0.055 H) → giảm đa giác về ngân sách → gộp mặt phẳng → khối nhỏ (mắt, đồng tử, nanh, đinh,
   móng) giữ nguyên dạng hộp → mỗi mặt 1 màu: họ màu theo khối gần nhất, tông = rải theo mặt (+ ánh sáng nhẹ + độ lệch tông của
   khối), cắt theo tỷ lệ tông **theo diện tích** → rig 19 xương, mỗi đoạn 100 % một xương (không kéo giãn, khớp chồng lên nhau).
5. **Kiểm:** `tools/measure_style.py` + `style_validator.py` (phải PASS), re-import FBX (1 armature, 1 mesh, 19 xương, 0 đỉnh không
   trọng số), smoke 6 tư thế, so ảnh với ref; người dùng duyệt.

### Kết quả thử trên brute (chỉ từ ảnh ref) – `output/working/purple_antler_brute_refonly/style_v04/`
- Style lock: PASS 9/9 (1142 tam giác, vát 27 %, 10 màu, 19 xương).
- Hình 3D so với model duyệt (chuẩn hoá chiều cao): front 0.82, top 0.75, 3/4 0.76, side 0.67.
- Còn lệch: **thân nhìn ngang** – ảnh ref (panel side vẽ tay) cho thân gọn, model duyệt (Tripo) hiểu thân dài nằm ngang;
  **sừng** to hơn (fitter làm dày để lấp silhouette ảnh). Bài học: panel side của ảnh minh hoạ không đáng tin bằng front/3-4;
  với dòng brute, tỷ lệ sâu/cao của model duyệt ≈ 1.04 (bản từ ảnh ≈ 0.92) → dùng làm tiên nghiệm khi panel side mơ hồ.

### Không còn đúng (đã sai trước đây)
- ~~"Có model mẫu thì sửa ngay trên model đó"~~ – `tools/edit_ai_model.py` chỉ là công cụ đã dùng để tạo ra mẫu style.

## 1. Model mẫu AI có gì / thiếu gì

| Mặt | Model Tripo | Hệ quả |
|---|---|---|
| Hình khối | Silhouette rất sát ảnh ref (là bản 3D của ảnh) | **Dùng làm mục tiêu hình dạng 3D chính xác** – tốt hơn so với ảnh 2D (ảnh là tranh vẽ, phối cảnh, không đo được) |
| Lưới | 1 mesh dính liền, 596 đỉnh, cạnh bo mềm | Không thấy "khối ghép"; không tách được từng bộ phận |
| Màu | 1 texture 4096² vẽ loang, gradient xanh-tím | Nhìn mờ, bẩn; màu hơi xanh lam hơn ref |
| Rig | Template người 78 xương (có ngón tay, xương twist) ép lên quái gù | **Sai hoàn toàn:** sừng bị skin vào xương vai/clavicle, nắm đấm do xương ngón tay điều khiển, tay giơ ngang vai trong khi mesh tay chống đất, L/R bị đảo (L_ ở −X trong khi quái nhìn −Y), ngón chân chĩa ra sau |
| Kích thước | Cao 0.915 m, rộng 1.00 m, sâu 0.95 m; mặt hướng −Y, +Z lên | Đúng hệ trục Blender của tool; scale nhỏ (đầu rộng H ≈ 0.18 m) |

**Quy tắc:** model AI = *tham chiếu hình dạng*, không dùng trực tiếp làm asset game. Không cố sửa rig auto của nó – dựng rig mới.

## 2. Số đo của Purple Antler Brute (đơn vị H = bề ngang hộp sọ, không tính má/sừng)

Đo trên hình chiếu trực giao chính xác của model mẫu (H ≈ 0.177 m sau khi fit):

| Đại lượng | Model mẫu | Spec V6 seed (cũ) |
|---|---|---|
| Sải tay (ngang toàn thân) | ~5.3–5.5 H | 2.8–3.3 H ❌ |
| Cao có sừng | ~5.2 H | 3.0–3.4 H ❌ |
| Cao không sừng (tới đỉnh bờm lưng) | ~3.7 H | 2.2–2.5 H ❌ |
| Sải sừng | ~4.5 H | 2.8–3.5 H ❌ |
| Thân giữa hai tay | ~2.2–2.5 H | 1.25–1.45 H ❌ |
| Đầu + hàm (mở) cao | ~1.5–1.7 H | 0.85–0.95 H ❌ |
| Thân nghiêng | ~40° | 15–25° ❌ |

→ Các ngưỡng tỷ lệ trong spec chỉ là khởi điểm; **mỗi monster phải đo lại từ ref của chính nó** (`proportion_ranges` trong blueprint, ghi nguồn đo).
Kiểu dáng chung của dòng "brute": đầu nhỏ thấp giữa hai vai, tay rất dài chống đất bằng nắm đấm (knuckle-walker), chân ngắn, bờm/lưng gù cao gần bằng đỉnh đầu, sừng là khối lớn nhất phía trên.

## 3. Quy trình chuẩn cho model tiếp theo (đã chạy thật trên brute)

1. **Có model mẫu 3D (Tripo/AI)?** → `blender --background --python tools/dump_mesh_target.py -- <model.fbx> <target.npz>` (lấy tam giác ở rest pose, bỏ qua rig hỏng, kèm màu texture).
   Khai báo `reference_manifest.mesh_target` trong blueprint → QA so silhouette **cùng camera trực giao theo mét**, không cần căn chỉnh.
   Chỉ có ảnh 2D? → tách nền bằng BiRefNet trên ComfyUI local (`tools/comfy_rmbg.py`), `tools/reference_proportion_map.py`, camera 3/4 fit một lần rồi khoá. Kém chính xác hơn nhiều (ảnh vẽ phối cảnh).
2. **Blueprint V6** (copy `tools/make_purple_antler_brute_blocks.py`): landmark khớp (vai/khuỷu/cổ tay/hông/gối/cổ chân/đầu/hàm/đuôi), khối chính, mặt 7 lớp, đồ thị sừng, accent gắn vào host.
3. **Fit tự động:** `python -I -X utf8 tools/fit_to_mesh_target.py <blueprint.json> --sweeps 10 --res 192`
   (coordinate descent có giới hạn, mỗi bước đổi 1 tham số, chỉ giữ nếu IoU trung bình front/side/top/3-4 tăng; ~5 phút).
   Brute: 0.749 → 0.874 (front 0.876, side 0.821, top 0.910, 3/4 0.891).
4. **Sửa tay những gì fitter làm hỏng** (fitter chỉ nhìn silhouette, không biết luật):
   - hộp sọ to ra → mắt/mày/mõm bị chôn → dời các phần mặt ra mặt trước hộp sọ;
   - chi tiết nhỏ (đồng tử) mỏng hơn ngưỡng tiếp xúc 4 mm khi model nhỏ → làm dày/lún sâu hơn;
   - chân lơ lửng vì nắm đấm thấp hơn → hạ bàn chân;
   - pivot hàm phải nằm ở bản lề (mép sau-trên của hàm), nếu không Roar mở hàm sẽ rời khối.
5. **Màu:** đo palette từ ảnh ref (k-means 12 cụm trên pixel nhân vật), không lấy từ texture AI.
   Brute: tím #2D1879 / #5324B4 / #7D38EA / #AC54F7, cyan #2E8ADA / #51C0F8 / #81E4FB, vàng #FAE351; tỷ lệ ~60 % tím, 34 % cyan, 3 % vàng.
   Phân vai màu theo ref: thân/tay tím (khối trên sáng hơn), sừng gốc xanh đậm → thân cyan → ngọn cyan nhạt, móng/ngón chân/bờm/mào cyan, đinh + mắt vàng, mõm tím sáng, mũi tối, răng trắng ngà.
6. **Rig:** `blueprint.rig = {"type": "armature_rigid"}` → 1 xương/khớp (Pelvis, Spine, Chest, Neck, Head, Jaw, Shoulder/Elbow/Wrist L-R, Hip/Knee/Ankle L-R, Tail), mọi khối gộp 1 mesh, mỗi đỉnh 100 % vào xương sở hữu khối → khối xoay quanh khớp, không méo (đúng chất "khối ghép").
   Unity: Rig = **Generic**, Avatar tạo từ model (không Humanoid: quái gù không khớp xương người).
7. **Kiểm tra bắt buộc trước khi giao:** `main.run_v6(..., stage="final")` (Blender MCP, hoặc headless `D:\dev\toolGame\blender.exe --background --python <script>`):
   silhouette ≥ 0.80 (front/side/top), mặt (mắt lộ ≥ 60 %, khe miệng, nanh trên hàm), sừng (≥ 2 ngọn/bên, mở ngang trước), 1 cụm liền khối, 6 tư thế không rời khối và không cắm đất, FBX re-import (1 armature, 1 mesh, số xương đúng, 0 đỉnh không cứng, pose drift 0).

## 4. Bẫy đã gặp

- So bằng ảnh màu dễ tự lừa → luôn so **silhouette đen trên trắng** + báo cáo mismatch (vùng sai + bộ phận chịu trách nhiệm).
- Căn ảnh 2D theo chiều cao bbox: rút ngắn ngọn sừng làm cả model "béo ra" tương đối.
- Đuôi thấp lộ ra giữa hai chân ở góc trước.
- Ref vẽ tay có thể không đối xứng (sừng trái xa hơn phải) – model đối xứng không thể khớp 100 %.
- Knuckle-walker: khi đánh tay (Walk/Run) phải nâng thân, nếu không nắm đấm cắm xuống đất; đây là lựa chọn dáng đi (`smoke_pose_overrides`), không phải nới ngưỡng.
- Phân rã voxel tự động thành hộp trục-thẳng **không hợp** phong cách này: ở voxel 3 cm cần 285 khối để phủ 83 % (110 khối chỉ phủ 63 %) → dùng blueprint ngữ nghĩa + fitter (`generator/block_decompose.py` chỉ để thử nghiệm).
- Ngân sách: brute 82 khối / 984 tam giác (giới hạn 115 khối cho mobile).

## 5. Chưa làm / cần xác nhận

- Chưa kiểm tra trong Unity (Unity MCP không kết nối): hướng trục (FBX preset −Y forward, Z up), scale 1, Generic avatar.
- Chưa có clip animation – chỉ có smoke test tư thế.
- Model mới chưa được người dùng duyệt (`approval_status: NOT_APPROVED`).

## 6. Thử quy trình trên body plan mới: Leaf Dragon (24/11/2026) – CHƯA ĐẠT

Kết quả `output/working/leaf_dragon/style_ch0.06/ref_vs_model.png`: số đo gần đạt (IoU front 0.785, side 0.768; màu khớp ref
0.047; mọi luật mặt/khớp/tư thế đạt) nhưng **nhìn không giống ref**:
- lá cây làm bằng vài khối lớn → thành mảng to che thân; ref là **nhiều lá nhỏ** (cần sinh 20–30 lá nhỏ 0.3–0.45 H, xoay xen kẽ);
- swirl vàng tô theo vùng thổi phồng 0.12 H → thành mảng vàng lớn; cần vùng nhỏ (~0.04 H) / mảng đúng kích thước;
- sừng nâu quá nhỏ, ít nhánh; ref sừng cao, nhiều nhánh;
- thân ngắn và mập; ref thân dài, cổ và chân dài hơn; đầu hộp kiểu mèo, ref đầu rồng dài.
Bài học:
- IoU silhouette cao vẫn có thể sai hình: khối lớn lấp đầy silhouette → phải kiểm thêm bằng mắt + số lượng/kích thước chi tiết.
- Body plan mới cần blueprint mẫu riêng (đầu rồng, cổ dài, chân dài) thay vì mượn khung brute.
- Trích palette: nhóm màu liên tục (xanh lá 70–124°) không tách được bằng khoảng hở hue → cần tách theo value / chỉ định tay.
- Trục ngang (thân nằm ngang) làm tỷ lệ mặt thẳng trục 0.67 > 0.65; ngưỡng này lấy từ một golden dáng gù – cần xem lại theo body plan.
- Tư thế smoke chung (không gập khuỷu/gối) làm chân 4 chân cắm đất → cần bộ tư thế riêng cho quadruped.
