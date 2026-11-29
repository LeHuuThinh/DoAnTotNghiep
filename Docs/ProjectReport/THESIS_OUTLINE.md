# DÀN Ý CHI TIẾT BÁO CÁO ĐỒ ÁN TỐT NGHIỆP

> **Tên đề tài:** *Nghiên cứu và ứng dụng thuật toán sinh nội dung tự động (PCG) cùng các phương pháp học máy vào phát triển trò chơi nhập vai (RPG)*  
> **Sản phẩm minh họa:** **Infinite Labyrinth** (Trò chơi 3D Action RPG Roguelite, phát triển trên Unity `6000.5.8f1` URP, ngôn ngữ C# & Python/PyTorch)  
> **Quy chuẩn tham chiếu:** Quy định hình thức trình bày báo cáo đồ án — Khoa Công Nghệ Thông Tin, Trường Đại học Đà Lạt *(áp dụng phần cấu trúc học thuật và bố cục nội dung; bỏ qua phần quy cách nộp đĩa CD/DVD cũ)*

---

## PHẦN 0: QUY CÁCH TRÌNH BÀY VÀ PHÂN BỔ DUNG LƯỢNG DỰ KIẾN

### 1. Quy chuẩn hình thức (theo quy định Khoa CNTT - ĐH Đà Lạt)
* **Khổ giấy & Độ dài:** Khổ A4, phần nội dung chính (từ *Mở đầu* đến hết *Hướng phát triển*) dài **40 – 80 trang** (không tính bìa, lời cảm ơn, mục lục, tài liệu tham khảo, phụ lục).
* **Kiểu chữ & Căn lề:** Font Unicode **Times New Roman**, cỡ chữ **13pt**, giãn dòng **1.5 lines**, căn đều hai bên. Lề trên `2.5 cm`, lề dưới `2.5 cm`, lề trái `3.5 cm`, lề phải `2.0 cm`. Đánh số trang ở giữa bên dưới.
* **Đánh số đề mục:** Sử dụng hoàn toàn **hệ thống số Ả-rập**, không dùng số La Mã. Tối đa 3 cấp đánh số (`Chương 3` $\to$ `3.1.` $\to$ `3.1.1.`).
* **Quy ước viết tắt:** Xếp theo thứ tự bảng chữ cái ở trang Danh mục viết tắt; hạn chế lạm dụng từ viết tắt ít xuất hiện.
* **Tài liệu tham khảo:** Đánh số thứ tự và sắp xếp theo **thứ tự từ điển (A–Z)**; chỉ liệt kê tài liệu có trích dẫn hoặc bàn luận trong báo cáo.

### 2. Bảng phân bổ dung lượng trang dự kiến (~58 – 70 trang nội dung chính)

| Thành phần | Dung lượng dự kiến | Trọng tâm chính |
| :--- | :---: | :--- |
| **Mở đầu** | 2 – 3 trang | Lý do chọn đề tài, mục tiêu, đối tượng, phạm vi, phương pháp |
| **Chương 1: Tổng quan** | 6 – 8 trang | Bối cảnh PCG & Học máy trong RPG, phân tích tồn tại, bài toán đặt ra |
| **Chương 2: Cơ sở lý thuyết và công nghệ** | 10 – 12 trang | BSP, BFS, Perlin Noise, Poisson Disk, RL/MDP/PPO, Reward Shaping, Action Masking, Unity 6/ML-Agents/ONNX |
| **Chương 3: Phân tích và thiết kế hệ thống** | 14 – 16 trang | Core Loop, kiến trúc PCG đa tầng, thiết kế AI Boss (Observations/Actions/Rewards), chiến đấu & kinh tế RPG |
| **Chương 4: Triển khai xây dựng và tối ưu hóa** | 14 – 16 trang | Cài đặt chi tiết các module C#, huấn luyện PPO đa sàn đấu, tối ưu hóa FPS (110+ FPS) & đóng gói Android |
| **Chương 5: Thực nghiệm, kiểm thử và đánh giá** | 10 – 12 trang | Thực nghiệm PCG & Affix, kết quả hội tụ PPO & hành vi Boss, benchmark hiệu năng PC/Android |
| **Kết luận & Hướng phát triển** | 2 – 3 trang | Tóm tắt kết quả, đóng góp mới; đề xuất mở rộng Co-op 4 người & AI nâng cao |
| **Tổng cộng (Nội dung chính)** | **~58 – 70 trang** | *Đạt chuẩn 40 – 80 trang theo quy định* |

---

## PHẦN ĐẦU BÁO CÁO (FRONT MATTER — KHÔNG TÍNH VÀO SỐ TRANG NỘI DUNG)

1. **Bìa chính và bìa phụ** *(theo mẫu M01: Trường Đại học Đà Lạt, Khoa Công Nghệ Thông Tin, tên đề tài, GVHD, SVTH & MSSV, Đà Lạt – tháng/năm; ghi "ĐỒ ÁN TỐT NGHIỆP")*.
2. **Trang nhận xét của Giáo viên hướng dẫn** *(theo mẫu M02)*.
3. **Lời cảm ơn**.
4. **Đề cương thực hiện đồ án** *(theo mẫu M03, có chữ ký GVHD)*.
5. **Mục lục** *(tự động cập nhật đến tiểu mục cấp 3)*.
6. **Danh mục hình vẽ, bảng biểu, ký hiệu và chữ viết tắt** *(xếp theo thứ tự A–Z: AI, APK, ARPG, BFS, BGM, BSP, DEF, DRL, FPS, FSM, HUD, IL2CPP, JSON, LOD, MDP, ML, NavMesh, ONNX, PCG, PPO, RL, RPG, SFX, UI/UX, URP, VFX...)*.
7. **Tóm tắt đồ án (Abstract):** Trình bày cô đọng (khoảng 0.5 – 1 trang) về bài toán nghiên cứu, cách tiếp cận kết hợp PCG (BSP + BFS + Perlin Noise + Procedural Affixes) với Học tăng cường sâu (PPO qua Unity ML-Agents + ONNX) trong trò chơi hành động nhập vai *Infinite Labyrinth*, cùng những kết quả chính đạt được trên PC và Android.

---

## PHẦN NỘI DUNG CHÍNH (MAIN CONTENT)

---

### MỞ ĐẦU

1. **Lý do chọn đề tài**
   * Thực trạng chi phí sản xuất nội dung thủ công (level design, bố trí vật phẩm/quái vật) rất lớn trong phát triển game nhập vai (RPG), dễ dẫn đến lặp lại trải nghiệm khi người chơi chơi lại nhiều lần.
   * Hạn chế của AI đối thủ truyền thống dùng máy trạng thái hữu hạn (FSM) hoặc cây hành vi (Behavior Tree) viết cứng: hành vi dễ đoán, thiếu thích nghi chiến thuật trước lối chơi biến hóa của con người.
   * Tiềm năng khi kết hợp **Sinh nội dung tự động (PCG)** cho không gian/trang bị/quái vật với **Học tăng cường sâu (Deep RL - PPO)** cho trí tuệ nhân tạo Trùm (Boss AI) chuẩn phong cách Souls-like trong một sản phẩm RPG hoàn chỉnh.
2. **Mục đích nghiên cứu**
   * Nghiên cứu có hệ thống các thuật toán PCG (phân chia không gian, phân tích đồ thị, phân bố có ràng buộc, sinh thuộc tính ngẫu nhiên theo trọng số) và Học tăng cường PPO.
   * Xây dựng hoàn chỉnh trò chơi 3D Action RPG Roguelite **Infinite Labyrinth** nhằm kiểm chứng tính khả thi, độ ổn định, hiệu năng thời gian thực và giá trị trải nghiệm của các thuật toán trên cả PC (Windows) và di động (Android).
3. **Đối tượng và phạm vi nghiên cứu**
   * **Đối tượng:** Các thuật toán PCG tạo hầm ngục 3D đa tầng, phân bổ đạo cụ/quái vật/trang bị ngẫu nhiên; thuật toán học tăng cường PPO ứng dụng vào điều khiển Boss chiến đấu thời gian thực qua mô hình ONNX.
   * **Phạm vi:** Thiết kế và triển khai trò chơi *Infinite Labyrinth* trên Unity `6000.5.8f1` (URP `17.5.0`), tập trung vào chế độ chơi đơn (Single-player) hoàn chỉnh từ Làng trung tâm (`LandScene`) đến Hầm ngục sinh tự động (`DungeonScene`) và bộ ba Boss ML-Agents (`Ice Golem`, `Red Ignis`, `Darkness Ignis`). Các phần mở rộng Co-op nhiều người chơi được giới hạn ở mức đề xuất kiến trúc và hướng phát triển.
4. **Phương pháp nghiên cứu**
   * Phương pháp nghiên cứu lý thuyết (tổng hợp tài liệu về PCG, BSP, BFS, Perlin Noise, Poisson Disk Sampling, MDP, PPO, Action Masking).
   * Phương pháp thiết kế và thực nghiệm phần mềm (xây dựng kiến trúc phân tách module trên Unity/C#, huấn luyện mô hình AI bằng Python `mlagents 1.1.0` / PyTorch `2.2.2+cpu`, xuất ONNX chạy `Inference Only`).
   * Phương pháp kiểm thử và đo lường định lượng (kiểm tra tính liên thông hầm ngục, phân tích log huấn luyện PPO, profiling FPS/Draw Calls/CPU trước và sau tối ưu hóa).
5. **Bố cục báo cáo**
   * Tóm tắt ngắn gọn nội dung 5 chương của đồ án.

---

### CHƯƠNG 1: TỔNG QUAN

*Mục tiêu chương: Đánh giá các hướng nghiên cứu liên quan, chỉ rõ khoảng trống/tồn tại thực tiễn và xác định chính xác vấn đề đồ án giải quyết.*

**1.1. Tổng quan về thuật toán sinh nội dung tự động (PCG) trong trò chơi nhập vai**
* 1.1.1. Khái niệm, phân loại PCG (Constructive, Generate-and-Test, Search-based, ML-based) và vai trò trong game RPG/Roguelite (*Diablo, Hades, Dead Cells, Enter the Gungeon*).
* 1.1.2. Các hướng tiếp cận sinh hầm ngục và thế giới 3D (Cellular Automata, Random Walk, Wave Function Collapse, Binary Space Partitioning - BSP).
* 1.1.3. Sinh nội dung phi không gian trong RPG: Hệ thống vật phẩm ngẫu nhiên (Procedural Loot & Affixes), cân bằng độ khó và phân bổ kẻ thù.

**1.2. Tổng quan về học máy và học tăng cường trong phát triển AI trò chơi**
* 1.2.1. Từ AI kịch bản truyền thống (FSM, Behavior Tree, GOAP) đến Học tăng cường sâu (Deep Reinforcement Learning - DRL).
* 1.2.2. Các nghiên cứu và ứng dụng tiêu biểu của Học tăng cường trong game đối kháng/hành động (tối ưu hóa chiến thuật, hành vi tự nhiên, cân bằng độ khó).
* 1.2.3. Thách thức khi đưa DRL vào game hành động thời gian thực (bùng nổ không gian hành động, độ trễ suy luận, kiểm soát tính "công bằng" và cảm giác chiến đấu cho người chơi).

**1.3. Những vấn đề còn tồn tại và mục tiêu giải quyết của đề tài**
* 1.3.1. Hạn chế của các hệ thống PCG thông thường:
  * Hầm ngục phẳng 1 tầng đơn điệu, thiếu chiều sâu không gian (gác lửng, cầu thang).
  * Xung đột hình học: phòng đè cửa khởi đầu, đạo cụ chắn lối đi/lọt lưới NavMesh khiến quái đi xuyên vật cản, thiếu tối ưu khiến tụt FPS khi map lớn (~300m) có hàng trăm đèn đuốc và quái vật.
  * Lạm phát kinh tế hoặc mất cân bằng trang bị khi rơi đồ ngẫu nhiên thiếu kiểm soát trọng số và phân tầng.
* 1.3.2. Hạn chế của AI Trùm trong game RPG hiện nay:
  * Boss theo kịch bản cố định dễ bị người chơi "bắt bài"; hoặc Boss RL thuần túy lại có xu hướng di chuyển giật cục, spam chiêu vô tội vạ, hoặc lùi câu giờ (kiting) gây ức chế.
  * Thiếu cầu nối huấn luyện tự động khiến việc train AI tốn công sức điều khiển thủ công.
* 1.3.3. Các vấn đề trọng tâm đề tài tập trung giải quyết:
  * Xây dựng pipeline PCG 3D đa tầng hoàn chỉnh (BSP + hành lang thông minh + BFS phân loại phòng + gác lửng Mezzanine + Facade trang trí + gộp Mesh + NavMesh đồng bộ + Time-slicing Loading).
  * Thiết kế hệ thống trang bị Procedural Affixes có trọng số, 10 phù phép thức tỉnh và ma trận rơi đồ phân tầng.
  * Thiết kế kiến trúc Boss AI tách biệt Body–Brain ứng dụng PPO (Action Masking, Reward Shaping Souls-like, Locomotion Smoothing, Timing Mixup) cùng Bot đối luyện `PlayerBotAI` và triển khai suy luận `.onnx` độc lập trên PC & Android.

---

### CHƯƠNG 2: CƠ SỞ LÝ THUYẾT VÀ CÔNG NGHỆ SỬ DỤNG

*Mục tiêu chương: Trình bày nền tảng toán học, thuật toán và công cụ được sử dụng xuyên suốt quá trình thiết kế và cài đặt.*

**2.1. Cơ sở lý thuyết về Sinh nội dung tự động (PCG)**
* 2.1.1. **Phân chia không gian nhị phân (Binary Space Partitioning - BSP):** Nguyên lý chia đệ quy không gian 2D thành cây nhị phân (`BSPNode`), tỷ lệ cắt ngang/dọc, sinh phòng lá không chồng lấn và kết nối hành lang theo cây phân cấp.
* 2.1.2. **Phân tích đồ thị và duyệt theo chiều rộng (BFS):** Biểu diễn tập phòng và hành lang thành đồ thị vô hướng $G=(V,E)$; ứng dụng BFS tính khoảng cách bước (`graphDistance`), nhận diện phòng nhánh cụt (`degree <= 1`) để phân bổ phòng chức năng (Start, Key Shrine, Treasure, Boss).
* 2.1.3. **Nhiễu Perlin (Perlin Noise) và phân bố không gian:** Hàm nhiễu giả ngẫu nhiên liên tục tạo biến thiên vật liệu sàn tự nhiên; nguyên lý thuật toán Bridson (Poisson Disk Sampling) bảo đảm khoảng cách tối thiểu $r$ trong phân bố điểm và phương pháp đánh dấu lưới vùng cấm (`forbiddenTiles`).
* 2.1.4. **Sinh thuộc tính ngẫu nhiên theo trọng số (Weighted Random Sampling):** Mô hình phân tầng độ hiếm (Rarity Tiers), lấy mẫu không hoàn lại theo trọng số $P(i) = \frac{w_i}{\sum w_j}$ trong sinh dòng phụ trang bị (Procedural Affixes) và sinh biến thể đạo cụ.

**2.2. Cơ sở lý thuyết về Học tăng cường và thuật toán PPO**
* 2.2.1. **Quá trình quyết định Markov (MDP):** Bộ $(S, A, P, R, \gamma)$ — Trạng thái quan sát $S$ (Vector Observations), Tập hành động rời rạc đa nhánh $A$, Hàm phần thưởng $R$, Hệ số chiết khấu $\gamma$.
* 2.2.2. **Thuật toán Proximal Policy Optimization (PPO):** Kiến trúc Actor-Critic, hàm lợi thế tổng quát GAE ($\lambda$), hàm mục tiêu cắt (Clipped Surrogate Objective):
  $$L^{CLIP}(\theta) = \hat{\mathbb{E}}_t \left[ \min\left(r_t(\theta)\hat{A}_t,\ \text{clip}(r_t(\theta), 1-\epsilon, 1+\epsilon)\hat{A}_t\right) \right]$$
  và vai trò của các siêu tham số (`batch_size`, `buffer_size`, `learning_rate`, `beta` entropy, `epsilon`, `num_epoch`).
* 2.2.3. **Định hình phần thưởng (Reward Shaping) và Che chắn hành động (Action Masking):**
  * Kỹ thuật thiết kế thưởng/phạt trung gian hướng hành vi tác tử về phong cách chiến đấu chiến thuật mong muốn mà không phá vỡ mục tiêu chính.
  * Cơ chế Action Masking vô hiệu hóa các hành động không hợp lệ theo ngữ cảnh (hết hồi chiêu, ngoài tầm đánh, kẹt góc/khoảng cách) giúp thu hẹp không gian tìm kiếm và tăng tốc hội tụ.

**2.3. Công nghệ và công cụ phát triển**
* 2.3.1. **Unity Engine (`Unity 6 - 6000.5.8f1`) & Universal Render Pipeline (`URP 17.5.0`):** Cấu trúc Scene, Component, Prefab, ScriptableObject, Mesh Combining, Lighting & Shadow Atlas trên URP (PC và `Mobile_RPAsset`).
* 2.3.2. **Unity ML-Agents (`com.unity.ml-agents 4.1.0`), Python (`mlagents 1.1.0` / PyTorch `2.2.2+cpu`) & Unity AI Inference (`com.unity.ai.inference 2.6.1`):** Luồng giao tiếp giữa Unity Agent và Python Trainer khi huấn luyện; xuất mạng nơ-ron sang định dạng **ONNX** để nhúng chạy trực tiếp trong game mà không cần môi trường Python.
* 2.3.3. **Các hệ thống phụ trợ:** `Unity AI Navigation (2.0.14)` (NavMesh Surface & NavMeshModifier động sau PCG), `Unity Input System (1.20.0)` đa nền tảng, `SpringBone` cho vật lý vải/tóc nhân vật Boss, JSON Serialization (`SaveData`).

---

### CHƯƠNG 3: PHÂN TÍCH VÀ THIẾT KẾ HỆ THỐNG INFINITE LABYRINTH

*Mục tiêu chương: Trình bày bức tranh kiến trúc tổng thể và thiết kế chi tiết từng phân hệ trước khi đi vào mã nguồn.*

**3.1. Đặc tả yêu cầu và Vòng lặp trò chơi cốt lõi (Core Game Loop)**
* 3.1.1. Đặc tả luồng trải nghiệm tổng thể: `MainMenuScene` (Video nền, Settings URP, Truyện tranh mở màn 10 panel) $\leftrightarrow$ `LandScene` (Làng Haven: Chuông Thánh hồi máu/Respawn, 2 NPC Shop, Thợ rèn, NPC Quest, Bia tập đánh Dummy, Cổng dịch chuyển) $\leftrightarrow$ `DungeonScene` (Hầm ngục PCG đa tầng & Đấu trường Boss).
* 3.1.2. Vòng lặp Ngày/Tầng (`GameManager`): Cơ chế tăng tầng khi thắng Boss (Floor $N \to N+1$) hoặc quay về Làng bảo toàn tài sản qua ngày mới (Day $N+1$); xử lý tử trận (`YOU DIED` $\to$ hồi sinh tại Chuông Làng).
* 3.1.3. Kiến trúc dữ liệu xuyên cảnh & ScriptableObjects: Phân tách logic khỏi dữ liệu (`ItemData`, `CraftingRecipe`, `ShopData`, `QuestData`, `BlacksmithUpgradeConfig`).

**3.2. Thiết kế phân hệ Sinh hầm ngục tự động (Dungeon PCG Architecture)**
* 3.2.1. **Thiết kế sinh cấu trúc không gian (`BSPGenerator`):**
  * Quy hoạch vùng bản đồ ($50 \times 50$ tiles + `startRoomHeight = 15`, `tileSize = 2m`): Neo Đấu trường Boss ($26 \dots 30$ tiles) và Đại lộ Boss ($40\text{m}$ dài, rộng $12\text{m}$) ở cực Bắc; vùng đệm an toàn `startRoomMinGapTiles` bảo vệ cửa khởi đầu; tách nhánh BSP cho Main Dungeon.
  * Chiến lược nối hành lang thông minh: Nối cặp phòng gần đường biên cắt nhất (`FindClosestRoomToSplit`), ép thẳng hàng khi giao thoa trục hoặc bẻ góc L/Z có khoảng cách tách tối thiểu.
* 3.2.2. **Thiết kế phân tích đồ thị & kiến trúc đa tầng (`DungeonRoomAnalyzer`):**
  * Quy trình BFS xác định khoảng cách đồ thị (`graphDistance`), lựa chọn phòng Key Shrine (ưu tiên nhánh cụt xa nhất), các phòng Treasure ($\ge 75\%$ nhánh cụt còn lại, tối thiểu 3 phòng), phòng tiền sảnh Boss (`bossPrevRoom`), và phân loại phòng Mezzanine / Normal.
  * Thiết kế gác lửng tầng 2 (cao độ sàn `8.0m`, trần `16.0m`) với 3 hình thái (`Rectangle`, `L-Shape`, `U-Shape`) và thuật toán đặt cầu thang né cửa (`GetMinDoorDistance`, `isFreestanding`).
* 3.2.3. **Thiết kế hệ thống trang trí, bố trí Boss ngẫu nhiên & vật thể tương tác (`DungeonPropDecorator`):**
  * Mô hình **Facade Orchestrator** tách 7 sub-modules (`Spatial`, `Templates`, `Lighting`, `Mezzanine`, `Furniture`, `DungeonStaticPropCombiner`).
  * Hệ thống 6 chủ đề phòng (`RoomTheme`: *Barracks, ArmoryStorage, LibraryStudy, RuinsAbandoned, GrandHall, DiningQuarters*), 8 cụm tường tàn tích & 5 cụm tiểu cảnh có Bounding Box + `forbiddenTiles` chống đè, rải cụm thùng gỗ đập được bằng thuật toán **Poisson Disk Sampling** (`PoissonDiskSampler`, `barrelClusterMinDistance = 4.0m`), gắn Socket sinh thùng/rương (`[Loot_Barrel_Socket]`, `[Loot_Chest_Socket]`), và gộp Mesh tĩnh theo Material.
  * Cơ chế **xoay vòng ngẫu nhiên Bộ ba Boss (`SelectRandomBossPrefab`)**: chọn ngẫu nhiên 1 trong 3 Boss (`Ice Golem`, `Red Ignis`, `Darkness Ignis`) từ bể `bossCharacterPrefabs` có cờ `avoidConsecutiveDuplicateBoss` chống trùng lặp giữa các tầng liên tiếp, định vị theo loại Boss trên `BossPedestal` (`[Boss_Socket]` cho Ice Golem; `[Ignis_Start_Socket]` / `[Ignis_Landing_Socket]` cho hai biến thể Ignis).
* 3.2.4. **Thiết kế sinh quái theo biệt đội & điều phối lượt đánh:**
  * `ProceduralEnemySpawner`: Đội hình 4 cấp (`Solo`, `Duo`, `Trio`, `Quad`) phối hợp 4 loại quái Skeleton (`Warrior`, `Minion`, `Rogue`, `Mage`); định vị cụm (`squadClusterRadius = 3.0m`, `minDistanceBetweenSquads = 8.5m`); giữ trống Start Room & Boss Room.
  * `AttackTokenDirector`: Cơ chế bể vé kép (`Melee Token Pool` & `Ranged Token Pool`) kèm `tokenHoldTimeout` chống spam hội đồng và chống kẹt vé.

**3.3. Thiết kế hệ thống AI Trùm ứng dụng Học máy (ML-Agents Boss AI)**
* 3.3.1. **Triết lý thiết kế hành vi Souls-like (5 nguyên lý):**
  * Báo hiệu đòn đánh (Wind-up $\to$ Active $\to$ Recovery window `0.8s – 1.5s`), Vờn giữ cự ly (Pacing & Strafing `3.5m – 6.5m`), Bắt nhịp lộn (Roll-Catching bằng Timing Mixup `0.35s`), Trừng phạt hồi máu (Heal-Punish window `1.5s`), và Chuyển pha thức tỉnh Phase 2 tại $\le 50\%$ HP (`Ice Golem` & `Red Ignis`).
* 3.3.2. **Kiến trúc Body – Brain tách biệt, giao diện `IBossEncounter` & Read-Only Player Observation:**
  * Tầng **Body (`*Controller`)**: Quản lý Animator, Locomotion 4 hướng, Hitbox, VFX, Poise, đồng bộ chuẩn giao diện thống nhất **`IBossEncounter`** (`BossEncounterEvents`, `BossArenaBoundsHelper`) và cung cấp API sạch (`Move`, `CastAttack`, `CanCastAttack`, `GetCooldownNormalized`, `IsBusy`).
  * Tầng **Brain (`*Agent`)**: Thu thập quan sát chỉ đọc từ Player (không chỉnh sửa mã nguồn Player), cô lập vòng lặp reset chiến đấu khi chạy trong chiến dịch hầm ngục (`HasDungeonCampaign()`), quyết định hành động qua PPO và áp dụng bộ lọc làm mượt di chuyển (Move Persistence & Strafe Commitment).
* 3.3.3. **Đặc tả không gian quan sát, hành động và hàm thưởng cho bộ ba Trùm:**
  * Bảng so sánh chi tiết 3 Boss:
    * **Ice Golem (`IceGolemAgent`):** 29 Vector Obs, Discrete `[5, 8, 2]` (7 kỹ năng + Timing Mixup).
    * **Red Ignis (`RedIgnisAgent`):** 27 Vector Obs, Discrete `[5, 5, 2]` (4 kỹ năng, có cờ `IsPhase2`, khóa tiến `< 3.5m` & khóa lùi `> 6.5m`).
    * **Darkness Ignis (`DarknessIgnisAgent`):** 29 Vector Obs (bổ sung `isPlayerHealingWindow` và `lastUsedSkillIndex` chống spam chiêu), Discrete `[5, 6, 2]` (5 kỹ năng gồm `HorizontalSlashDI`, `JumpAttackDI`, `ComboAttackDI`, `TeleportSlashDI`, `AttackSlashDI`).
  * Thiết kế bảng hàm thưởng (Reward Shaping) và Action Masking theo tầm đánh từng kỹ năng.
* 3.3.4. **Thiết kế Bot đối luyện (`PlayerBotAI`) và Đấu trường liên hoàn (`*BattleArena`):**
  * Thiết kế FSM 9 trạng thái giao tiếp với Player qua Reflection (Zero Code Modification) hỗ trợ cả 3 Boss.
  * Trọng tài Arena tự động hồi phục tài nguyên, reset vị trí không reload scene, hỗ trợ nhân bản nhiều Arena song song.

**3.4. Thiết kế các phân hệ RPG, Chiến đấu, Tối ưu hóa & Đa nền tảng**
* 3.4.1. **Hệ thống chiến đấu Souls-like:** Thanh HP Player (kèm Ghost Bar), Stamina, 4 Spirit Stars (`E`, `Q`, `R`), thanh chịu đòn Poise (Super Armor & Stagger), công thức giảm sát thương ARPG $\text{Damage} = \text{Attack} \times \frac{100}{100 + \text{DEF}}$, số sát thương bay 3D, cùng `BossHUDController` tự thích ứng màu thanh máu (`Frost Cyan` / `Inferno Red` / `Void Purple`), banner tên riêng (`IceGolemName` / `RedIgnisName` / `DarknessIgnisName`), vạch Phase 2 và thanh Poise theo từng Boss.
* 3.4.2. **Hệ thống Vật phẩm (62 ScriptableObjects), Procedural Affixes & Kinh tế Làng Haven:**
  * Phân cấp 62 vật phẩm (20 Vũ khí, 8 Giáp, 11 Trang sức, 15 Nguyên liệu/Đá quý/Lõi Boss, 6 Dược phẩm, Vàng & Chìa khóa Boss).
  * Thiết kế `EquipmentAffixGenerator` (Weighted Random Substats theo Tier S/A/B/C và 10 Phù phép thức tỉnh tại mốc cường hóa `+1, +3, +5`), ma trận rơi đồ phân tầng (`Floor-Based Tiered Loot`), Rương Boss ánh xạ nguyên liệu đặc thù theo Boss vừa bị hạ (`ConfigureBossSpecificLoot`: Ice Core/Rune, Fire Core/Crest, Void Eye/Essence), `BlacksmithUpgradeConfig` công thức động 3 chiều (`ItemType × Rarity × Level`) và Shop NPC.
* 3.4.3. **Hệ thống cân bằng độ khó, Nhiệm vụ, Bản đồ, Âm thanh & Lưu trữ:**
  * `DungeonDifficultyScaler`: Quy luật tăng tiến HP/ATK/DEF/EXP của Quái, Boss (mở rộng đều cả 3 Boss gồm `DarknessIgnisController`) và tỷ lệ xuất hiện Quái Tinh Nhuệ (Elite) từ Tầng 2.
  * `QuestManager` (3 Main Quests, 16 Side Quests hỗ trợ mục tiêu `IceGolem`, `RedIgnis`, `DarknessIgnis`), `Dual Map System` (`DungeonMapManager` Fog of War 3 trạng thái & `VillageMapManager`), `AudioManager` (3 kênh BGM + Silence Gap 5–10s + `PlayBossMusic(BossKind)` + SFX 2D/3D pools), `SaveManager` (JSON `savegame.json`).
* 3.4.4. **Thiết kế thích ứng đa nền tảng (PC & Android):** Tầng trừu tượng hóa input (`MobileControlsManager`, `FloatingJoystick`, `MobileCameraTouchZone`), `SafeAreaFitter` xử lý màn hình tai thỏ và khóa tỷ lệ 16:9 Pillarbox chống biến dạng UI trên màn hình 20:9.

---

### CHƯƠNG 4: TRIỂN KHAI XÂY DỰNG VÀ TỐI ƯU HÓA HỆ THỐNG

*Mục tiêu chương: Trình bày chi tiết quá trình hiện thực hóa bằng mã nguồn C#/Python, các kỹ thuật xử lý lỗi thực tế và giải pháp tối ưu hiệu năng.*

**4.1. Môi trường phát triển, tổ chức dự án và quy chuẩn công cụ**
* 4.1.1. Phiên bản công cụ & thư viện thực tế (`Unity 6000.5.8f1`, `URP 17.5.0`, `com.unity.ml-agents 4.1.0`, `com.unity.ai.inference 2.6.1`, `com.unity.ai.navigation 2.0.14`, Python 3.10 + `mlagents 1.1.0` + `torch 2.2.2+cpu`).
* 4.1.2. Tổ chức mã nguồn theo phân hệ (`Assets/Scripts/`, `Assets/Characters/Boss/Script_Boss/`) và các quy chuẩn kỹ thuật:
  * **Non-Destructive Editor Tooling:** Loại bỏ `[InitializeOnLoadMethod]` ghi đè dữ liệu Inspector; xây dựng `ProjectDashboardEditor` (`Ctrl + Alt + D`).
  * **Build Data Integrity:** Giải quyết lỗi mất 80+ Prefabs trong bản Standalone Build (do `AssetDatabase` không tồn tại ngoài Editor) bằng `DungeonPropSetupEditor` kế thừa `IPreprocessBuildWithReport` — khóa cứng toàn bộ pool 3 Boss trên `DungeonPropDecorator`, bộ nguyên liệu Boss trên `BossVictoryDirector` vào `DungeonScene.unity`, và serialize `itemDatabase` lên prefab Lò rèn.

**4.2. Cài đặt phân hệ PCG Hầm ngục, Đạo cụ và Sinh quái**
* 4.2.1. Hiện thực `BSPGenerator.cs` & `DungeonRoomAnalyzer.cs`:
  * Triển khai `Generate()`, `SplitMainDungeon()`, `ConnectStartRoom()` (giữ vùng đệm `startRoomMinGapTiles` & rẽ dogleg an toàn) và `ConnectGrandBossAvenue()`.
  * Triển khai `BuildRoomAdjacency()` (hỗ trợ hành lang thẳng, chữ L, chữ Z) và `RunBFS()`, `CalculateMezzanineLayout()` (gác lửng cao 8m, cầu thang tránh cửa `minDist >= 3` tiles).
* 4.2.2. Hiện thực `DungeonRenderer.cs` & `DungeonPropDecorator` (7 partial files):
  * Dựng sàn bằng `Mathf.PerlinNoise`, dựng trần tường theo cao độ từng phòng (8m / 16m / 24m) và bịt đáy trên vòm cửa (`IsWallAtHeight`).
  * Quy trình bắt buộc: Sinh & gộp Mesh Props (`DungeonStaticPropCombiner`) và gắn `NavMeshModifier (Not Walkable)` cho thùng/rương/bục Boss **trước khi** gọi `BakeAndValidateNavMesh()`, khắc phục hoàn toàn lỗi quái đi xuyên vật cản.
  * Tách nhóm `Interactables` không gộp mesh để giữ nguyên tương tác phá thùng (`BreakableProp`) và mở rương 3 cấp (`ChestInteractable`).
  * Điều phối vòng đời Boss ngẫu nhiên tại Đấu trường Bắc (`SpawnBossArenaEntities` + `BossIntroDirector`): chọn 1 trong 3 Boss không lặp lại Boss tầng trước, tách hai kịch bản cắt cảnh mở màn (`JumpDown` lao dốc từ bục 12m cho Ice Golem và bước xuống cầu thang từ đỉnh bục `WalkDownStairsRoutine` cho Red/Darkness Ignis), đồng bộ nhạc, HUD và rương thưởng `BossVictoryDirector` theo `IBossEncounter`.
* 4.2.3. Hiện thực `ProceduralEnemySpawner.cs` & `AttackTokenDirector.cs`:
  * Sinh đội hình quái tầng 1 & tầng 2 theo coroutine phân mảnh thời gian (`SpawnEnemiesRoutine`), nắn vị trí bằng `NavMesh.SamplePosition`.
  * Điều phối bể vé kép Melee/Ranged và tự thu hồi vé quá hạn (`tokenHoldTimeout = 4.0s`).

**4.3. Cài đặt và huấn luyện Bộ ba Boss AI với ML-Agents**
* 4.3.1. Hiện thực các lớp Body (`IceGolemController`, `RedIgnisController`, `DarknessIgnisController`):
  * Hệ thống kỹ năng đặc thù: `Ice Golem` (7 kỹ năng, JumpDown intro lao dốc, `ClampToArenaSafeBounds` + `SphereCast` 1.2m chống xuyên Đại Môn); `Red Ignis` (4 kỹ năng, kiếm lửa Phase 2 +10 DMG, vệt kiếm dynamic ribbon Catmull-Rom `IgnisSwordTrail`); `Darkness Ignis` (5 kỹ năng gồm `HorizontalSlashDI`, `JumpAttackDI`, `ComboAttackDI`, `TeleportSlashDI` 5 pha tránh tường, `AttackSlashDI`).
  * Mô phỏng vật lý áo choàng & đuôi tóc (`RedIgnisClothMotion`, `DarknessIgnisClothMotion`, `IgnisClothMotionBase`) với 11–14 `SpringBone` và 16 collider giải phẫu chống xuyên thân ở bước cố định 60Hz.
* 4.3.2. Hiện thực các lớp Brain (`IceGolemAgent`, `RedIgnisAgent`, `DarknessIgnisAgent`) & `PlayerBotAI`:
  * Cài đặt `CollectObservations`, `WriteDiscreteActionMask` (đồng bộ tầm đánh từ Controller, khóa lùi chống câu giờ), `OnActionReceived` (bộ lọc `movePersistenceTime`, `minStrafeDistance`, `DelayedAttack` 0.35s) và `OnTakeDamage` / `OnDeath` tính điểm thưởng phạt.
  * Hiện thực `PlayerBotAI.cs` bằng `System.Reflection` gọi các phương thức chiến đấu của `PlayerCombat` và đồng bộ cờ `isRolling` hai chiều.
* 4.3.3. Quy trình huấn luyện PPO đa sàn đấu & đóng gói ONNX:
  * Cấu hình siêu tham số trong `MLAgents/Config/*_PPO.yaml`.
  * Nhân bản nhiều Arena song song (`--time-scale=10`), thu thập file `.onnx` xuất xưởng (`IceGolem_Run10/IceGolemSoulsAI.onnx`, `RedIgnis_Run06/RedIgnisSoulsAI.onnx`, `DarknessIgnis_Run01/DarknessIgnisSoulsAI.onnx`) gắn chế độ `Inference Only`.

**4.4. Cài đặt các phân hệ RPG, Tối ưu hóa Hiệu năng & Đóng gói Đa nền tảng**
* 4.4.1. Cài đặt chiến đấu (`PlayerCombat`, `WeaponHitbox`, `Health`, `DamageNumberManager`), túi đồ & trang bị ngẫu nhiên (`InventoryManager`, `EquipmentAffixGenerator`, `BlacksmithUIController`, `ShopUIController`), nhiệm vụ (`QuestManager`) và lưu trữ JSON (`SaveManager`).
* 4.4.2. Cài đặt màn hình tải bất đồng bộ 2 pha (`LoadingScreenManager`: Pha 1 nạp Scene 0–40%, Pha 2 chạy `GenerateWorldRoutine` Time-Slicing 40–100% tránh đơ khung hình) và hệ thống Bản đồ kép (`DungeonMapManager` 9-slice + Fog of War; `VillageMapManager` nền trực giao `2624×1632`).
* 4.4.3. **Các giải pháp tối ưu hóa hiệu năng đạt 110+ FPS trên PC:**
  * `DungeonLightOptimizer.cs`: Culling 3 vùng cự ly cho PointLight, Soft Shadow (`maxActiveShadowLights = 4`) và 160+ ParticleSystem của đuốc kèm Hysteresis Buffer 6m; triệt tiêu Shadow Pass của Directional Light cường độ 0.
  * `DungeonEnemyOptimizer.cs`: Ngủ đông 3 vùng (`< 40m` thức, `40–48m` đệm, `> 48m` tắt Animator/NavMesh/AI) kết hợp Time-Slicing 4 batch (`0.12s`), đánh thức tức thì khi bị tấn công từ xa.
  * `LandSceneOptimizerEditor.cs`: Gộp 94 viên sỏi thành 1 mesh giảm 93 Draw Calls, Static batching 214 đối tượng, tối ưu Terrain GPU Instancing & Distance LOD cho 61 NPC (`NpcPatrol`).
* 4.4.4. Công cụ kiểm thử `AdminCheatManager` (Teleport Matrix, Creative Mode, 10k HP Dummy) và tối ưu/đóng gói Android (`Mobile_RPAsset` RenderScale `0.8`, `IL2CPP`, `ARM64`, API 26+, `FloatingJoystick`, `SafeAreaFitter`, Pillarbox 16:9).

---

### CHƯƠNG 5: THỰC NGHIỆM, KIỂM THỬ VÀ ĐÁNH GIÁ KẾT QUẢ

*Mục tiêu chương: Trình bày bằng chứng thực nghiệm định lượng và định tính để chứng minh tính đúng đắn của các thuật toán PCG, ML-Agents và chất lượng sản phẩm.*

**5.1. Thiết lập môi trường và kịch bản kiểm thử**
* Cấu hình phần cứng máy phát triển/kiểm thử (PC Windows và thiết bị Android thực tế — *bổ sung thông số CPU/GPU/RAM/điện thoại thực tế khi viết*).
* Bộ tiêu chí đánh giá cho 3 trụ cột: (1) Chất lượng & tính toàn vẹn PCG, (2) Quá trình học & hành vi Boss ML-Agents, (3) Hiệu năng & tính ổn định trò chơi.

**5.2. Kết quả thực nghiệm phân hệ PCG**
* 5.2.1. **Kiểm chứng cấu trúc hầm ngục BSP + BFS:**
  * Thống kê qua nhiều hạt giống sinh ngẫu nhiên liên tiếp *(nên chạy thực nghiệm thống kê trên N = 20–30 lần sinh map để lấy số phòng trung bình, số phòng gác lửng, số phòng kho báu, thời gian sinh theo từng chặng)*.
  * Đánh giá tính liên thông 100% từ Start Room $\to$ Key Room $\to$ Đại lộ Boss $\to$ Boss Room; kiểm chứng đường đi NavMesh từ sàn trệt leo cầu thang lên gác lửng tầng 2 và tránh vật cản props.
* 5.2.2. **Đánh giá phân bố trang bị ngẫu nhiên (Weighted Procedural Affixes) & Kinh tế RPG:**
  * Phân tích tỷ lệ xuất hiện dòng phụ theo trọng số (Tier S ~10–12% vs Tier C ~40–45%), kiểm chứng chống trùng lặp dòng chính/phụ trên Trang sức và đường cong cân bằng Vàng/EXP từ Tầng 1 lên tầng sâu.

**5.3. Kết quả huấn luyện và đánh giá AI Trùm (ML-Agents PPO)**
* 5.3.1. **Phân tích kết quả huấn luyện qua các lần chạy (Training Runs):**
  * Tổng hợp số liệu thực tế từ logs dự án (`Assets/TrainingAI/*/run_logs/training_status.json`) và xuất biểu đồ TensorBoard (`Cumulative Reward`, `Episode Length`, `Policy Loss`, `Value Loss`, `Entropy`):
    * **Ice Golem:** Tiến hóa qua các đợt tinh chỉnh từ `IceGolem_Run7` (`601,077` steps, mean reward `49.37`) đến `IceGolem_Run10` (`228,836` steps, mean reward `134.16` — model xuất xưởng) và `IceGolem_Run11` (`39,888` steps, mean reward `171.17`).
    * **Red Ignis:** Tinh chỉnh cự ly chống kiting từ `RedIgnis_Run03` (`33,411` steps, mean reward `43.29`) đến `RedIgnis_Run06` (`52,580` steps — model xuất xưởng).
    * **Darkness Ignis:** Huấn luyện `DarknessIgnis_Run01` (`38,272` steps — model xuất xưởng).
  * *(Lưu ý khi viết: Đọc trực tiếp file `events.out.tfevents.*` bằng TensorBoard để vẽ đồ thị đường cong hội tụ đầy đủ cho cả 3 Boss, đặc biệt bổ sung bảng reward chi tiết cho `RedIgnis_Run06` và `DarknessIgnis_Run01`).*
* 5.3.2. **Đánh giá hành vi chiến đấu thực tế (Qualitative & Matchup Evaluation):**
  * Khả năng giữ cự ly vàng và di chuyển vòng cung mượt mà (không giật khựng nhờ Strafe Commitment).
  * Phản xạ chiến thuật Souls-like: Trừng phạt khi người chơi uống máu (`Heal-Punish`), hoãn đòn 0.35s bắt nhịp lăn né (`Roll-Catching`), lựa chọn kỹ năng hợp lý theo khoảng cách nhờ Action Masking và kích hoạt Phase 2.
  * Kiểm chứng hoạt động suy luận `.onnx` (`Inference Only`) hoàn toàn độc lập với Python ở bản build `.exe` và `.apk`.

**5.4. Kết quả tối ưu hiệu năng và kiểm thử toàn hệ thống**
* 5.4.1. **Đánh giá hiệu năng (Profiling Benchmarks):**
  * So sánh FPS, thời gian khung hình (Frame Time), Draw Calls, Shadow Pass ở `DungeonScene` (từ ~40 FPS trước tối ưu lên **110+ FPS** sau khi áp dụng `DungeonStaticPropCombiner`, `DungeonLightOptimizer` và `DungeonEnemyOptimizer`) và `LandScene` (từ ~65 FPS lên **110+ FPS**).
  * *(Khuyến nghị chụp ảnh Unity Profiler / Mini Debug Overlay ở cả `DungeonScene`, `LandScene` và đo FPS trên điện thoại Android thực tế để đưa bảng số liệu đối chứng cụ thể).*
* 5.4.2. **Kiểm thử chức năng toàn vòng lặp (End-to-End Functional Testing):**
  * Kiểm thử luồng New Game $\to$ Làng Haven (Quest, Shop, Blacksmith +1..+5, Save/Load JSON) $\to$ Hầm ngục (Key Shrine, Boss Gate, xoay vòng ngẫu nhiên 3 Boss kèm Intro/HUD/Nhạc/Loot riêng theo từng Boss và giữ nguyên HP/Spirit Player giữa các tầng nhờ cô lập `HasDungeonCampaign()`, Victory Portal về làng / xuống Tầng 2, Death Loop).
  * Kiểm thử Build độc lập Windows `.exe` (`IPreprocessBuildWithReport` nhúng đầy đủ 80+ prefabs & item database) và Android `.apk` (Joystick, Tap/Hold interaction, SafeArea, tỷ lệ 16:9 trên màn hình 20:9).

**5.5. Thảo luận ưu điểm và hạn chế**
* **Ưu điểm nổi bật:** Pipeline PCG 3D đa tầng chặt chẽ không lỗi lối đi; cơ chế xoay vòng ngẫu nhiên Bộ ba Boss (`Ice Golem`, `Red Ignis`, `Darkness Ignis`) thống nhất qua `IBossEncounter`; Boss AI ML-Agents mang phong cách Souls-like tự nhiên; hệ thống RPG & tối ưu hóa hiệu năng đồng bộ đa nền tảng.
* **Hạn chế còn tồn tại:**
  * Thuật toán huấn luyện Boss mới dừng ở huấn luyện đối đầu với `PlayerBotAI` (chưa đa dạng hóa đối thủ bằng Self-Play hoặc nhiều phong cách bot khác nhau).
  * Phân hệ chơi chung 4 người (Co-op Multiplayer - Giai đoạn 9) mới hoàn thành ở mức thiết kế kiến trúc, chưa triển khai mã nguồn thực tế.

---

### KẾT LUẬN

*(Viết ngắn gọn, súc tích, không thêm bình luận dài dòng theo đúng quy định của Khoa CNTT)*
1. Tóm tắt các mục tiêu nghiên cứu và hiện thực hóa đã hoàn thành trong đề tài *Infinite Labyrinth*.
2. Khẳng định những đóng góp kỹ thuật chính:
   * Ứng dụng thành công tổ hợp thuật toán PCG (BSP, BFS, Perlin Noise, Weighted Random Affixes) xây dựng hầm ngục 3D đa tầng và hệ thống kinh tế/trang bị RPG có tính tái chơi cao.
   * Ứng dụng thành công Học tăng cường sâu (PPO qua Unity ML-Agents & ONNX) xây dựng bộ ba Boss Souls-like với kiến trúc Body–Brain tách biệt và Bot đối luyện tự động.
   * Đạt hiệu năng ổn định (110+ FPS trên PC) và xuất bản thành công đa nền tảng (PC & Android).

---

### HƯỚNG PHÁT TRIỂN

1. **Triển khai hệ thống Chơi chung 4 người (4-Player Co-op Multiplayer — Giai đoạn 9):**
   * Tích hợp *Unity Netcode for GameObjects (NGO)* theo mô hình 1 Host – 3 Clients (LAN / Relay).
   * Áp dụng **Seed-based PCG Replication** (đồng bộ hạt giống `dungeonSeed` để 4 máy tái lập hầm ngục giống nhau 100% với băng thông tối thiểu) và **Host-Authoritative AI** (máy Host điều phối suy luận ML-Agents cho Boss & quái, hỗ trợ Instanced Loot và Team Revive).
2. **Mở rộng Archetype Boss mới và đồng bộ chủ đề môi trường (Biomes) PCG:**
   * Kế thừa hạ tầng xoay vòng ngẫu nhiên Bộ ba Boss (`Ice Golem`, `Red Ignis`, `Darkness Ignis`) qua `IBossEncounter` đã hoàn thiện trong `DungeonPropDecorator` để bổ sung thêm các Archetype Boss mới, đồng thời biến đổi đồng bộ vật liệu, ánh sáng và bẫy môi trường theo chủ đề (Băng, Lửa, Hư Không) tương ứng với Boss xuất hiện tại mỗi tầng.
3. **Nâng cấp phương pháp huấn luyện Học máy:**
   * Áp dụng **Curriculum Learning** (tăng dần độ khó đối thủ) và **Multi-Style Bot / Self-Play** để Boss thích nghi với nhiều lối chơi khác nhau (cận chiến, cấu rỉa phép, né tránh liên hoàn).
   * Nghiên cứu thêm **Dynamic Difficulty Adjustment (DDA)** tự điều chỉnh hành vi quái vật dựa trên kỹ năng thực tế của người chơi.

---

### DANH MỤC TÀI LIỆU THAM KHẢO

*(Hướng dẫn: Đánh số `[1]`, `[2]`, ... và xếp theo **thứ tự từ điển A–Z** của tên tác giả/tổ chức; tuân thủ quy ước ghi tạp chí, hội nghị, sách và tài liệu kỹ thuật trong quy định PDF)*

* Gợi ý các nhóm tài liệu cần trích dẫn chính xác trong báo cáo (xếp A–Z):
  1. **Bridson, R. (2007):** *Fast Poisson Disk Sampling in Arbitrary Dimensions*, ACM SIGGRAPH Sketches.
  2. **Huang, S., & Ontañón, S. (2022):** *A Closer Look at Invalid Action Masking in Policy Gradient Algorithms*, FLAIRS.
  3. **Juliani, A. et al. (2020):** *Unity: A General Platform for Intelligent Agents* (Unity ML-Agents Toolkit), arXiv:1809.02627.
  4. **Ng, A. Y., Harada, D., & Russell, S. (1999):** *Policy Invariance Under Reward Transformations: Theory and Application to Reward Shaping*, ICML.
  5. **Perlin, K. (1985 / 2002):** *An Image Synthesizer* / *Improving Noise*, ACM SIGGRAPH.
  6. **Schulman, J., Wolski, F., Dhariwal, P., Radford, A., & Klimov, O. (2017):** *Proximal Policy Optimization Algorithms*, arXiv:1707.06347.
  7. **Shaker, N., Togelius, J., & Nelson, M. J. (2016):** *Procedural Content Generation in Games*, Springer *(sách chuẩn về PCG: BSP, Dungeon Generation, Grammars, Noise)*.
  8. **Sutton, R. S., & Barto, A. G. (2018):** *Reinforcement Learning: An Introduction* (2nd ed.), MIT Press.
  9. **Unity Technologies (2025a, 2025b):** Tài liệu kỹ thuật chính thức về *Unity 6 Manual*, *Universal Render Pipeline (URP)*, *Unity AI Navigation*, *Unity AI Inference (Sentis/ONNX)*, và *Unity ML-Agents Documentation*.

---

### PHỤ LỤC

* **Phụ lục A:** Danh mục 62 vật phẩm (`ItemData`) và 18 công thức chế tạo (`CraftingRecipe`) trong *Infinite Labyrinth*.
* **Phụ lục B:** Ma trận rơi đồ phân tầng (`Floor-Based Loot Tables`) và bảng thông số cân bằng độ khó theo tầng (`DungeonDifficultyScaler`).
* **Phụ lục C:** Cấu trúc thư mục mã nguồn dự án, sơ đồ các Scene chính và hướng dẫn điều khiển (PC / Android) cùng các phím tắt công cụ kiểm thử (`AdminCheatManager`).

---

## CHECKLIST HÌNH ẢNH, SƠ ĐỒ & SỐ LIỆU CẦN CHUẨN BỊ KHI VIẾT BÁO CÁO

> [!TIP]
> Để phần Chương 3, 4, 5 có tính thuyết phục cao trong buổi bảo vệ, cần chuẩn bị sẵn các tư liệu trực quan sau từ dự án:

1. **Sơ đồ kiến trúc (Mermaid / Draw.io):**
   * Vòng lặp trò chơi cốt lõi (Core Game Loop: Haven $\leftrightarrow$ Dungeon).
   * Pipeline sinh hầm ngục 4 pha (BSP $\to$ BFS/RoomAnalyzer $\to$ DungeonRenderer/Props $\to$ NavMesh/EnemySpawner).
   * Kiến trúc tách biệt **Body (`*Controller`) – Brain (`*Agent` PPO)** và vòng tương tác với `PlayerBotAI`.
2. **Ảnh chụp minh họa từ Unity Editor & Game Build:**
   * Gizmos cây BSP, phân loại phòng (Start/Boss/Mezzanine/Treasure/Shrine), sàn gác lửng 3 dạng và đường NavMesh leo cầu thang.
   * Ảnh so sánh hầm ngục trước/sau trang trí Props & ánh sáng đuốc; ảnh Bản đồ hầm ngục Fog of War và Bản đồ Làng Haven.
   * Ảnh chiến đấu với bộ ba Boss (`Ice Golem`, `Red Ignis`, `Darkness Ignis`), UI Inventory 2 cửa sổ + Popup Procedural Affixes + Lò rèn trước/sau + Phiên bản Android APK chạy trên điện thoại.
3. **Số liệu & Biểu đồ thực nghiệm cần trích xuất ở Chương 5:**
   * Xuất ảnh đồ thị từ **TensorBoard** (`Assets/TrainingAI/*/events.out.tfevents.*`) cho 3 Boss (`Cumulative Reward`, `Episode Length`, `Losses`).
   * Bảng thống kê 20–30 lần chạy `BSPGenerator` (thời gian sinh trung bình, số phòng, số gác lửng, tỷ lệ liên thông 100%).
   * Ảnh chụp **Unity Profiler** (hoặc Mini Debug Overlay) chứng minh hiệu năng 110+ FPS trên PC và mức FPS ổn định trên thiết bị Android thực tế.
