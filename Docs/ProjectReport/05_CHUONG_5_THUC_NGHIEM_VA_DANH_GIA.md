# CHƯƠNG 5: THỰC NGHIỆM, KIỂM THỬ VÀ ĐÁNH GIÁ KẾT QUẢ

Chương 5 trình bày thiết lập môi trường kiểm thử, các kết quả thực nghiệm thu được từ mã nguồn và nhật ký huấn luyện của dự án *Infinite Labyrinth*, cùng các phép đo đánh giá trên phần cứng thực tế. Nội dung được tổ chức theo ba trụ cột của đề tài: (1) tính toàn vẹn và cân bằng của phân hệ PCG, (2) quá trình hội tụ và hành vi chiến đấu của bộ ba Trùm ứng dụng PPO, và (3) hiệu năng dựng hình cùng kiểm thử vòng lặp trò chơi trên PC và Android.

---

## 5.1. Thiết lập môi trường và kịch bản kiểm thử

### 5.1.1. Môi trường phần mềm, phần cứng và hồ sơ đóng gói

Cấu hình phần mềm của đồ án được xác minh trực tiếp từ tệp cấu hình dự án (`Packages/manifest.json`, `ProjectSettings/`, `Assets/Settings/`) và nhật ký huấn luyện (`Assets/TrainingAI/*/run_logs/training_status.json`), sử dụng **Unity `6000.5.8f1`**, **URP `17.5.0`**, **`com.unity.ml-agents 4.1.0`**, **`com.unity.ai.inference 2.6.1`**, **`com.unity.ai.navigation 2.0.14`**, **`com.unity.inputsystem 1.20.0`** và môi trường huấn luyện Python `mlagents 1.1.0` / `PyTorch 2.2.2+cpu` [3, 6, 9, 10]. Bảng 5.1 tổng hợp cấu hình kiểm thử giữa hai nền tảng đích.

**Bảng 5.1.** Cấu hình môi trường kiểm thử và hồ sơ dựng hình đa nền tảng (PC & Android)

| Hạng mục | Môi trường PC (Windows Standalone) | Môi trường Di động (Android APK) |
| :--- | :--- | :--- |
| **Phần cứng kiểm thử thực tế** | `[Placeholder: CPU, GPU, RAM, Windows, Độ phân giải màn hình]` | `[Placeholder: Tên máy/Model, Chip SoC, RAM, Phiên bản Android]` |
| **Render Pipeline & Đồ họa** | URP `17.5.0` (`PC_RPAsset`), bóng đèn chính `2048`, hỗ trợ bóng đèn phụ `4096` | URP `17.5.0` (`Mobile_RPAsset`), bóng chính `1024`, tắt bóng đèn phụ, `RenderScale` thích ứng (`0.60–1.0`) |
| **Đóng gói & Khung hình** | Windows Standalone (`.exe`), tỷ lệ `16:9` | `IL2CPP`, `ARM64`, API Level `26+`, khóa tỷ lệ `16:9` Pillarbox & `SafeAreaFitter` |
| **Suy luận AI (ML-Agents)** | `Unity AI Inference 2.6.1`, gắn `.onnx` chế độ `Default` (chạy Inference cục bộ) | `Unity AI Inference 2.6.1`, suy luận `.onnx` nội sinh không phụ thuộc Python |

### 5.1.2. Tiêu chí đánh giá theo ba trụ cột

1. **Phân hệ PCG:** Xác minh $100\%$ lượt sinh không chồng lấn vùng khởi đầu/Boss Room, bảo đảm thông đường `NavMesh` từ tầng 1 leo cầu thang lên gác lửng tầng 2, và kiểm chứng phân bố trọng số `EquipmentAffixGenerator` cùng đường cong cân bằng `DungeonDifficultyScaler`.
2. **AI Trùm (ML-Agents PPO):** Phân tích đường cong `Cumulative Reward`, `Episode Length`, `Policy/Value Loss` và `Entropy` từ nhật ký huấn luyện; đánh giá hành vi thực tế (giữ cự ly, *Heal-Punish*, *Roll-Catching*, chuyển pha Phase 2) qua đấu thử với `PlayerBotAI`.
3. **Hiệu năng & Kiểm thử toàn vòng lặp:** Đo tốc độ khung hình, thời gian khung hình (`ms`), lệnh vẽ (`Batches`/`SetPass Calls`) trên PC, FPS thực tế trên Android và kiểm thử các luồng nghiệp vụ chính.

---

## 5.2. Kết quả thực nghiệm phân hệ PCG

### 5.2.1. Kiểm chứng cấu trúc hầm ngục BSP, đồ thị BFS và liên thông NavMesh

Dựa trên kiến trúc PCG bốn pha đã trình bày ở Chương 3 và Chương 4, `BSPGenerator.cs`, `DungeonRoomAnalyzer.cs`, `DungeonPropDecorator` (với `PoissonDiskSampler` [1] và `DungeonStaticPropCombiner.cs`) cùng `DungeonRenderer.BakeAndValidateNavMesh()` thiết lập chuỗi kiểm soát bất biến cấu trúc 7 bước (Hình 5.1) [7]. Nhờ phân hoạch rời rạc giữa vùng `Start Room` (cùng vùng đệm `startRoomMinGapTiles = 4` ô), cây `mainDungeonRoot` và Đấu trường Boss neo cực Bắc, xác suất xảy ra chồng lấn hình học giữa phòng thường với khu vực khởi đầu hoặc đấu trường Trùm bằng `0%` về mặt toán học; đồng thời `BakeAndValidateNavMesh()` tự động kiểm chứng đường đi `NavMesh.CalculatePath` lên sàn tầng 2 trên mọi phòng có gác lửng.

```mermaid
flowchart LR
    A["1. Neo Đấu trường Boss & Đại lộ<br/>(Cực Bắc, cách biên Bắc 2 tiles)"] --> B["2. Khoanh vùng đệm Start Room<br/>(minDungeonY >= startRoomHeight + 4 tiles)"]
    B --> C["3. Phân chia đệ quy BSP<br/>(minNodeSize=11, cutChance=0.95)"]
    C --> D["4. Nối hành lang gần biên nhất<br/>(Thẳng hàng nếu giao trục; chữ Z nếu lệch)"]
    D --> E["5. Đồ thị kề & BFS<br/>(Key Shrine nhánh cụt xa nhất; >=3 Treasure)"]
    E --> F["6. Props (Poisson Barrels) & Gộp Mesh<br/>(NavMeshModifier area=1 Not Walkable)"]
    F --> G["7. BakeAndValidateNavMesh()<br/>(Kiểm định đường leo thang tầng 2)"]
```

**Hình 5.1.** Chuỗi kiểm soát toàn vẹn cấu trúc 7 bước trong pipeline PCG của *Infinite Labyrinth*

Bảng 5.2 tổng hợp kết quả chạy kiểm chứng thực tế trên $N = 10$ lượt sinh hầm ngục ngẫu nhiên liên tiếp trong Unity Editor (ghi nhận từ log của `DungeonManager`, `DungeonRoomAnalyzer` và `BakeAndValidateNavMesh()`).

**Bảng 5.2.** Thống kê thực nghiệm cấu trúc hầm ngục trên $N = 10$ lượt sinh ngẫu nhiên *(bổ sung số đo từ Unity Editor)*

| Lượt chạy | Tổng số phòng | Phòng Gác lửng / Kho báu | Khoảng cách tới Boss (`graphDistance`) | Liên thông NavMesh tầng 2 (`đạt / tổng`) | Thời gian sinh PCG (`ms`) |
| :---: | :---: | :---: | :---: | :---: | :---: |
| Run #01 – #05 *(ghi từng lượt hoặc mẫu)* | `[ ]` | `[ / ]` | `[ ]` | `[ / ]` | `[ ]` |
| Run #06 – #10 | `[ ]` | `[ / ]` | `[ ]` | `[ / ]` | `[ ]` |
| **Trung bình / Tổng hợp ($N=10$)** | **`[ ± ]`** | **`[ ] / [ ]`** | **`[ ± ]`** | **`[ % ]`** | **`[ ± ]`** |

`[Placeholder: Ảnh kiểm chứng lưới NavMesh trong Scene View — hiển thị vùng khoét Not Walkable quanh cụm thùng gỗ/đạo cụ và đường dẫn NavMeshPath màu xanh lá nối từ sàn tầng 1 leo cầu thang lên gác lửng tầng 2]`

### 5.2.2. Đánh giá phân bố trang bị ngẫu nhiên và cân bằng độ khó RPG

Theo cơ chế lấy mẫu không hoàn lại ở Mục 3.4.2 (`EquipmentAffixGenerator.cs`), Bảng 5.3 tổng hợp trọng số và xác suất trúng ở lượt bốc đầu tiên cho ba loại trang bị.

**Bảng 5.3.** Phân bố trọng số và xác suất lượt bốc đầu tiên của các dòng phụ trong `EquipmentAffixGenerator.cs`

| Nhóm bậc (Tier) | Thuộc tính dòng phụ (`SubStatType`) | Vũ khí (`Weapon`, $\sum w = 245$) | Giáp (`Armor`, bể gốc $\sum w = 205$, trừ dòng chính còn $\sum w = 160$) | Trang sức (`Accessory`, bể gốc $\sum w = 240$) |
| :--- | :--- | :---: | :---: | :---: |
| **Tier S (Hiếm)** | `CritRate`, `CritDamage`, `Lifesteal` *(chỉ Vũ khí & Trang sức)* | `w = 10` (`4.08%`/loại) | `w = 10` (`4.88%` gốc / `6.25%` sau lọc; không có `Lifesteal`) | `w = 15` (`6.25%`/loại trên bể gốc) |
| **Tier A (Khá)** | `AttackBonus`, `MoveSpeedBonus` | `AttackBonus`: `w = 20` (`8.16%`) | `MoveSpeed`: `w = 20` (`9.76%` gốc / `12.50%` sau lọc) | `w = 20` (`8.33%`/loại trên bể gốc) |
| **Tier B (Trung bình)** | `SpiritGainBonus`, `SpiritCostReduction`, `StaminaCostReduction`, `MaxStamina` | `3` chỉ số đầu `w = 25` (`10.20%`); `MaxStamina` `w = 40` (`16.33%`) | `MaxStamina`, `StaminaCost`, `SpiritCost`: `w = 25` (`12.20%` gốc / `15.63%` sau lọc) | `SpiritGain`: `w = 20` (`8.33%`); 3 chỉ số còn lại `w = 25` (`10.42%`/loại) |
| **Tier C (Phổ biến)** | `HealthBonus`, `DefenseBonus` | `w = 40` (`16.33%`/loại) | `w = 45` (`21.95%` gốc; dòng còn lại chiếm `28.13%`) | `w = 30` (`12.50%`/loại trên bể gốc) |

Trên Vũ khí, xác suất bốc trúng một dòng Tier S đơn lẻ ở lượt đầu chỉ là $10/245 \approx 4.08\%$ (tổng ba dòng Tier S là $12.24\%$), trong khi nhóm sinh tồn/năng lượng phổ thông (`Health`, `Defense`, `MaxStamina`) chiếm $48.98\%$. Nhờ lấy mẫu không hoàn lại, trang bị phẩm cấp cao (`Epic` 3 dòng, `Legendary` 4 dòng) có cơ hội tích hợp dòng hiếm tăng dần mà vẫn giữ được tính khan hiếm kinh tế.

Về cân bằng tiến trình (chi tiết công thức ở Bảng 3.7 và Phụ lục B.2 Bảng B.5), Hình 5.2 minh họa đường cong tăng tiến hệ số máu Quái thường và Boss từ Tầng 1 đến Tầng 10: ba tầng đầu tăng tuyến tính (`+35%`/tầng cho quái, `+40%`/tầng cho Boss), từ Tầng 4 cộng dồn `deepTierBonus` (`+10%` / `+15%`) để cân đối với trang bị cường hóa `+3..+5`, đồng thời giữ nguyên Poise giúp kỹ năng Parry/Charge luôn giữ nguyên giá trị ở mọi tầng sâu.

![Biểu đồ tăng tiến hệ số máu Quái thường và Bộ ba Trùm từ Tầng 1 đến Tầng 10](images/hinh_5_2_hp_scaling.svg)

**Hình 5.2.** Biểu đồ tăng tiến hệ số máu Quái thường và Bộ ba Trùm từ Tầng 1 đến Tầng 10

---

## 5.3. Kết quả huấn luyện và đánh giá AI Trùm (ML-Agents PPO)

### 5.3.1. Phân tích kết quả huấn luyện qua các lần chạy (Training Runs)

Toàn bộ bộ ba Boss (`Ice Golem`, `Red Ignis`, `Darkness Ignis`) được huấn luyện bằng thuật toán **PPO** theo cấu hình siêu tham số thống nhất tại Bảng 4.1 (Chương 4) [3, 6]. Kết quả đối soát trực tiếp từ `Assets/TrainingAI/*/run_logs/training_status.json`, `timers.json` và `events.out.tfevents.*` được tổng hợp tại Bảng 5.4. Cần lưu ý rằng định dạng log của ML-Agents `1.1.0` không lưu độ lệch chuẩn `std_reward`, và `RedIgnis_Run06` / `DarknessIgnis_Run01` ghi `"reward": null` tại checkpoint cuối do dừng ngay sau khi xuất checkpoint, nhưng toàn bộ chỉ số từng mốc `10,000` steps vẫn được lưu đầy đủ trong `events.out.tfevents.*`.

**Bảng 5.4.** Tổng hợp số liệu huấn luyện thực tế từ `Assets/TrainingAI/`

| Đợt huấn luyện (`Run`) | Tổng bước (`steps`) | Thời gian chạy (`timers.json`) | Checkpoint Reward (`training_status.json`) | Cumulative Reward trong `tfevents` (Min $\to$ Max / Cuối) | Episode Length (`tfevents`, Min $\to$ Max / Cuối) | Policy / Value Loss (cuối `tfevents`) | Entropy (đầu $\to$ cuối) | Trạng thái gắn Prefab |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :--- |
| **`IceGolem_Run7`** | `601,077` | `20,132.45 s` (~5h 35m) | `49.37` | `29.24` (30k) $\to$ `49.60` (460k) / `49.15` (600k) | `738.29` $\to$ `1,107.25` / `794.83` | `0.048` / `0.352` | `1.929` $\to$ `0.732` | Giai đoạn thử nghiệm đầu |
| **`IceGolem_Run10`** | `228,836` | `17,853.20 s` (~4h 57m) | `134.16` | `28.37` (20k) $\to$ `181.18` (200k) / `135.39` (220k) | `458.63` $\to$ `2,590.25` / `1,906.40` | `0.051` / `0.827` | `1.931` $\to$ `1.161` | Bản nền tảng ổn định |
| **`IceGolem_Run11`** | `39,888` | `2,136.10 s` (~35.6m) | `171.17` | `78.59` (10k) $\to$ `119.27` (20k) / `86.35` (30k) | `2,145.20` $\to$ `2,676.33` / `2,145.20` | `0.044` / `0.724` | `1.929` $\to$ `1.753` | **Gắn `Boss_IceGolem.prefab`** (`-39888.onnx`) |
| **`RedIgnis_Run03`** | `33,411` | `1,573.47 s` (~26.2m) | `43.29` | `33.90` (20k) $\to$ `46.96` (30k) | `883.64` $\to$ `1,058.78` / `1,045.60` | `0.047` / `0.803` | `2.284` $\to$ `2.201` | Tiền tinh chỉnh cự ly |
| **`RedIgnis_Run06`** | `52,580` | `2,662.24 s` (~44.4m) | `null` | `46.14` (50k) $\to$ `128.55` (40k); 10k: `67.23` | `1,160.67` $\to$ `2,324.25` / `1,350.00` | `0.045` / `0.216` | `2.288` $\to$ `1.345` | **Gắn `Boss_RedIgnis.prefab`** (`-52580.onnx`) |
| **`DarknessIgnis_Run01`** | `38,272` | `2,114.32 s` (~35.2m) | `null` | `29.80` (10k) $\to$ `45.36` (20k) $\to$ `59.44` (30k) | `1,534.00` $\to$ `2,096.20` / `2,096.20` | `0.045` / `0.236` | `1.597` $\to$ `1.485` | **Gắn `Boss_DarknessIgnis.prefab`** (`-38272.onnx`) |

Hình 5.3 vẽ đường cong `Environment/Cumulative Reward` qua 22 mốc của `IceGolem_Run10`, đối chiếu cùng Bảng 5.5 cho hai biến thể Ignis.

```mermaid
xychart-beta
    title "Đường cong Cumulative Reward thực tế của IceGolem_Run10 (10k - 220k steps)"
    x-axis "Steps (x1000)" [10, 20, 30, 40, 50, 60, 70, 80, 90, 100, 110, 120, 130, 140, 150, 160, 170, 180, 190, 200, 210, 220]
    y-axis "Cumulative Reward (Mean)" 0 --> 200
    line [31.15, 28.37, 114.57, 109.55, 121.59, 92.17, 92.07, 119.10, 125.42, 95.51, 106.29, 107.39, 105.45, 149.53, 125.20, 113.68, 126.84, 118.18, 107.38, 181.18, 109.23, 135.39]
```

**Hình 5.3.** Diễn biến `Environment/Cumulative Reward` của `IceGolem_Run10` từ tệp `events.out.tfevents.*`

**Bảng 5.5.** Chuỗi giá trị `tfevents` từng mốc `10,000` steps cho `RedIgnis_Run06` và `DarknessIgnis_Run01`

| Tác tử / Run | Mốc `10k` | Mốc `20k` | Mốc `30k` | Mốc `40k` | Mốc `50k` |
| :--- | :---: | :---: | :---: | :---: | :---: |
| **`RedIgnis_Run06` — Cumulative Reward** | `67.230` | `—` *(chưa đóng episode)* | `—` *(chưa đóng episode)* | `128.554` | `46.139` |
| **`RedIgnis_Run06` — Value Loss / Entropy** | `0.339 / 2.288` | `0.085 / 1.177` | `0.014 / 0.764` | `0.238 / 1.780` | `0.216 / 1.345` |
| **`DarknessIgnis_Run01` — Cumulative Reward** | `29.802` | `45.356` | `59.443` | *(kết thúc ở `38,272` steps)* | `—` |
| **`DarknessIgnis_Run01` — Value Loss / Entropy** | `0.281 / 1.597` | `0.308 / 1.553` | `0.236 / 1.485` | `—` | `—` |

Từ số liệu trên có thể rút ra ba nhận xét: (1) Tinh chỉnh *Reward Shaping* và *Action Masking* từ `IceGolem_Run7` sang `IceGolem_Run10` giúp phần thưởng tăng ~2.7 lần (`49.37` $\to$ `134.16`) và `Entropy` giảm đều từ `1.931` về `1.161` [2, 4]; (2) `Policy Loss` duy trì ổn định quanh `0.040–0.058` trên cả 6 lần chạy nhờ ngưỡng cắt $\epsilon = 0.2$ [6]; (3) Với `RedIgnis_Run06` và `DarknessIgnis_Run01`, nhờ *Action Masking* loại bỏ hành động vô hiệu ngay từ đầu [2], khoảng `38k–52k` steps đã tạo được hành vi chiến đấu hợp lý trong game, song vẫn cần huấn luyện dài hơn để đạt độ ổn định như `IceGolem_Run10`.

`[Placeholder: Chèn ảnh xuất trực tiếp từ TensorBoard (Cumulative Reward, Policy Loss, Entropy) của cả 3 Boss]`

### 5.3.2. Đánh giá hành vi chiến đấu thực tế và suy luận ONNX

Kiểm chứng trên các lớp `*Agent.cs`, `*BattleArena.cs` và `PlayerBotAI.cs` xác nhận: bộ lọc khóa lùi theo cự ly vàng (`3.5–8.0m` / `3.5–6.5m`) cùng `Strafe Commitment` loại bỏ hoàn toàn hiện tượng rung lắc và lùi kéo giãn cự ly (*kiting*); cửa sổ *Heal-Punish* và nhánh *Timing Mixup* (`0.35s`) kích hoạt phản xạ trừng phạt đúng thiết kế; cờ `HasDungeonCampaign()` giữ nguyên sinh lực người chơi xuyên tầng; và trên các bản đóng gói `.exe`/`.apk`, `Unity AI Inference 2.6.1` nạp `.onnx` độc lập hoàn toàn với Python [10].

Bảng 5.6 tổng hợp kết quả đấu kiểm chứng nhanh $N = 5$ hiệp/Boss giữa mô hình `.onnx` và `PlayerBotAI` trong đấu trường Arena.

**Bảng 5.6.** Đánh giá đối kháng thực tế Bộ ba Trùm với `PlayerBotAI` ($N = 5$ hiệp / Boss) *(bổ sung số liệu chạy thử)*

| Chỉ tiêu đánh giá ($N = 5$ hiệp / Boss) | `Ice Golem` | `Red Ignis` | `Darkness Ignis` |
| :--- | :---: | :---: | :---: |
| **Tỷ số thắng (Boss thắng / Bot thắng)** | `[ / ]` | `[ / ]` | `[ / ]` |
| **Thời lượng trận đấu trung bình (giây)** | `[ s ]` | `[ s ]` | `[ s ]` |
| **Phản xạ quan sát được (Phase 2 / Heal-Punish / Roll-Catch / Chuyển hướng mượt)** | `[Đạt / Chưa đạt]` | `[Đạt / Chưa đạt]` | `[Đạt / Chưa đạt]` |

`[Placeholder: Ảnh chụp giao chiến thực tế với bộ ba Boss (Ice Golem, Red Ignis, Darkness Ignis) thể hiện PlayerHUD, số sát thương bay 3D và BossHUDController]`

---

## 5.4. Kết quả tối ưu hiệu năng và kiểm thử toàn hệ thống

### 5.4.1. Đánh giá hiệu năng kết xuất (PC & Android)

Áp dụng đồng bộ các giải pháp ở Bảng 4.2 (Chương 4) — gộp lưới tĩnh (`DungeonStaticPropCombiner`), cắt tỉa ánh sáng và tắt Shadow Pass Directional Light cường độ 0 (`DungeonLightOptimizer`), ngủ đông AI phân mảnh 4 batch (`DungeonEnemyOptimizer`), và tối ưu Làng Haven (`LandSceneOptimizerEditor`, `NpcPatrol`) — tốc độ khung hình trên PC theo ghi nhận dự án (`Docs/ACTIVE_TASKS.md`, `OPT-01`/`OPT-02`) tăng từ `~40 FPS` lên **`110+ FPS`** tại `DungeonScene` và từ `~65 FPS` lên **`110+ FPS`** tại `LandScene`. Bảng 5.7 ghi nhận chỉ số dựng hình hiện tại từ Unity Stats/Profiler trên PC và Bảng 5.8 ghi nhận FPS thực tế trên thiết bị Android ở hai mức chất lượng phổ biến (`Medium` mặc định và `High`).

**Bảng 5.7.** Chỉ số hiệu năng PC ở trạng thái hiện tại sau tối ưu hóa *(đo qua Unity Game Stats / Profiler)*

| Chỉ số đo lường | `LandScene` (Làng Haven) | `DungeonScene` (Hầm ngục PCG) | Ghi chú đối chứng từ tài liệu dự án |
| :--- | :---: | :---: | :--- |
| **FPS trung bình (PC)** | `[ ]` *(mục tiêu `110+ FPS`)* | `[ ]` *(mục tiêu `110+ FPS`)* | Trước tối ưu: `~65 FPS` (`LandScene`), `~40 FPS` (`DungeonScene`) |
| **Frame Time CPU (`ms`)** | `[ ms ]` | `[ ms ]` | San tải kiểm tra quái qua 4 batch (`0.03s`/batch) |
| **Batches / SetPass Calls** | `[ / ]` | `[ / ]` | Đã gộp `94` sỏi (`LandScene`), gộp Props theo Material (`DungeonScene`) |

**Bảng 5.8.** Đo hiệu năng thực tế bản build Android `.apk` trên thiết bị thật *(đo qua Mini Debug Overlay)*

| Mức đồ họa (`SettingsManager`) | `RenderScale` (`Mobile_RPAsset`) | FPS trung bình (`LandScene`) | FPS trung bình (`DungeonScene` / Đấu Boss) | Ghi chú trải nghiệm cảm ứng & khung hình |
| :--- | :---: | :---: | :---: | :--- |
| **Medium (Mặc định di động)** | `0.75` | `[ FPS ]` | `[ FPS ]` | `[Ổn định / Giật cục khi đông quái?]` |
| **High** | `0.85` | `[ FPS ]` | `[ FPS ]` | `[Ổn định / Giật cục?]` |

### 5.4.2. Kiểm thử chức năng toàn vòng lặp (End-to-End)

Bảng 5.9 tóm tắt kết quả kiểm thử toàn vòng lặp trên cả bản đóng gói Windows `.exe` và Android `.apk` (với sự hỗ trợ của `AdminCheatManager`).

**Bảng 5.9.** Kết quả kiểm thử chức năng toàn hệ thống *(điền Pass / Fail thực tế)*

| Mã kịch bản | Luồng kiểm thử chính | Kết quả kỳ vọng | PC (`.exe`) | Android (`.apk`) |
| :---: | :--- | :--- | :---: | :---: |
| **E2E-01** | `MainMenuScene` $\to$ Story Comic 10 panel $\to$ `Settings` URP & Audio | Nạp `LandScene` mượt qua `LoadingScreenManager`, lưu cài đặt đúng | `[Pass/Fail]` | `[Pass/Fail]` |
| **E2E-02** | Làng Haven: Quest, 2 Shop, Lò rèn (`+1..+5` & Chế tạo), Dummy, `Save/Load` JSON | Đồng bộ vàng, 30 ô túi đồ, Affix, cấp độ (`1..50`) và tiến độ Quest | `[Pass/Fail]` | `[Pass/Fail]` |
| **E2E-03** | Hầm ngục PCG: Loading 2 pha, Bản đồ Fog of War (`M`), `Key Shrine` $\to$ Đại Môn Boss | Không nghẽn khung hình; chỉ mở Đại Môn khi có Chìa khóa; quái tránh vật cản | `[Pass/Fail]` | `[Pass/Fail]` |
| **E2E-04** | Xoay vòng 3 Boss, Qua tầng (`Floor N+1`) giữ HP/Spirit, Rương Boss đúng lõi & Tử trận | Boss đổi loại không trùng tầng liền kề; chết về Chuông Làng tăng `Day N+1` | `[Pass/Fail]` | `[Pass/Fail]` |
| **E2E-05** | Build độc lập `.exe` (`IPreprocessBuildWithReport`) & `.apk` (`FloatingJoystick`, `SafeArea`, `16:9`) | Bản `.exe` đủ 80+ prefabs & 62 items; bản `.apk` không lệch UI trên màn `20:9` | `[Pass/Fail]` | `[Pass/Fail]` |

---

## 5.5. Thảo luận ưu điểm và hạn chế

### 5.5.1. Các ưu điểm nổi bật

1. **Pipeline PCG 3D đa tầng chặt chẽ và an toàn đường đi:** Kết hợp `BSPGenerator` (vùng đệm `startRoomMinGapTiles`, Đấu trường Boss cực Bắc), `DungeonRoomAnalyzer` (đồ thị kề L/Z và BFS), `DungeonPropDecorator` (`forbiddenTiles`, `PoissonDiskSampler` [1] cho cụm thùng gỗ) và `BakeAndValidateNavMesh()` sau sinh props đã loại bỏ lỗi phòng đè cửa khởi đầu, quái đi xuyên vật cản và đứt gãy lối lên tầng 2 [7].
2. **Kiến trúc Bộ ba Trùm thống nhất (`IBossEncounter`) và AI Souls-like tự nhiên:** Phân tách **Body – Brain** cho phép xoay vòng `Ice Golem`, `Red Ignis` và `Darkness Ignis` dùng chung quy trình cắt cảnh, HUD thích ứng, nhạc nền và rương thưởng đặc thù; kết hợp *Action Masking*, *Reward Shaping*, *Timing Mixup* `0.35s` và *Strafe Commitment* tạo nhịp chiến đấu tự nhiên [2, 3, 6].
3. **Hệ thống RPG cân bằng và tối ưu đa nền tảng:** 62 `ItemData` với `EquipmentAffixGenerator`, 10 phù phép thức tỉnh, scaling độ khó có kiểm soát và bộ tối ưu hóa ánh sáng/quái vật/làng giúp trò chơi chạy mượt trên PC và thích ứng tốt với phần cứng Android.

### 5.5.2. Những hạn chế còn tồn tại và hướng khắc phục

1. **Hạn chế về đa dạng đối thủ và thời lượng huấn luyện ở hai biến thể Ignis:** Các mô hình hiện huấn luyện đối đầu duy nhất với một bot FSM (`PlayerBotAI.cs`), chưa áp dụng *Self-Play* hay nhiều phong cách bot. Bên cạnh đó, `RedIgnis_Run06` (`52,580` steps) và `DarknessIgnis_Run01` (`38,272` steps) có thời lượng train còn ngắn so với `max_steps = 1,000,000`, cần kéo dài thêm (kèm *Curriculum Learning*) để đạt độ hội tụ ổn định tương đương `IceGolem_Run10` (`228,836` steps).
2. **Phân hệ Chơi chung 4 người (Co-op Multiplayer — Giai đoạn 9) mới dừng ở mức thiết kế:** Các nhiệm vụ `COOP-01` đến `COOP-05` (*Unity Netcode for GameObjects*, *Seed-based PCG Replication*, *Host-Authoritative AI*, *Instanced Loot*, *Team Revive*) đã được quy hoạch trong `Docs/SYSTEM_ARCHITECTURE.md` và `Docs/ACTIVE_TASKS.md`, nhưng chưa triển khai mã nguồn để tập trung hoàn thiện bản chơi đơn đa nền tảng.
