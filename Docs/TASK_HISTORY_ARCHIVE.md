# Lưu Trữ Chi Tiết Lịch Sử Nhiệm Vụ (Task History & Technical Archive) - Infinite Labyrinth

> [!NOTE]
> **Tài liệu lưu trữ kỹ thuật (Archive):** File này lưu trữ toàn bộ chi tiết triển khai, cấu hình Inspector, giải pháp sửa lỗi (bug post-mortem), và thông tin kỹ thuật sâu của tất cả các nhiệm vụ đã hoàn thành.  
> Khi bắt đầu phiên chat thông thường, **KHÔNG CẦN BẢO AGENT ĐỌC FILE NÀY** để tránh loãng context. Chỉ mở file này khi cần tra cứu lại lịch sử phát triển hoặc chi tiết chuyên sâu của một task cụ thể.  
> Để theo dõi tiến độ và các task đang thực hiện, vui lòng xem [Docs/ACTIVE_TASKS.md](file:///c:/2.tapcodedienloan/Đồ%20án%20tốt%20nghiệp/Infinite%20Labyrinth/Docs/ACTIVE_TASKS.md).

---

## 📊 Bảng Tổng Quan Tiến Độ Dự Án (Project Progress Dashboard)

| Giai Đoạn | Tên Phân Hệ | Số Lượng Task | Trạng Thái | Tiến Độ (%) | Ghi Chú |
| :---: | :--- | :---: | :---: | :---: | :--- |
| **Giai đoạn 1** | Hoàn Thiện Trải Nghiệm Hầm Ngục (PCG & Combat) | 18 / 18 | ✅ Hoàn thành | **100%** | PCG, Đồ họa, Combat Souls-like, Boss Arena D-02, ARPG Damage & Floating Numbers |
| **Giai đoạn 2** | Vòng Lặp Trò Chơi & Quản Lý Ngày (Core Loop) | 3 / 3 | ✅ Hoàn thành | **100%** | GameManager, Tử trận chuông làng, Thắng tầng qua cổng |
| **Giai đoạn 3** | Kinh Tế, Tiến Trình RPG & Ngôi Làng Haven | 14 / 14 | ✅ **Hoàn thành** | **100%** | **Cửa hàng RPG-07, Lò rèn RPG-08, Ma trận rơi đồ RPG-09, Cân bằng độ khó RPG-12, Trang sức RPG-14, Cường hóa linh hoạt & Giá bán RPG-16, Potions & Buffs RPG-17** |
| **Giai đoạn 4** | Điểm Nhấn Đồ Án - Cặp Trùm Souls-like & ML-Agents | 8 / 9 | 🟡 **ĐANG THỰC HIỆN** | **89%** | Xong Ice Golem, Red Ignis, ML Ice Golem & RedIgnisAgent (ML-03); Đang tiếp tục train ML-04 |
| **Giai đoạn 5** | Giao Diện Hoàn Chỉnh & Âm Thanh (UI & Polish) | 3 / 5 | 🟡 **Đang thực hiện** | **60%** | Xong Bản đồ POL-03, POL-04 & Idle Weapon Pop POL-05; Chờ Menu & Audio Final |
| **Giai đoạn 6** | Công Cụ Kiểm Thử & Quản Trị (Admin Debug) | 5 / 5 | ✅ Hoàn thành | **100%** | Admin Console (phím `~`), Master Dashboard (Ctrl+Alt+D), Teleport, God Mode, Cheats RPG |
| **Giai đoạn 7** | Tối Ưu Hệ Thống Inventory, UI & Vòng Đời Ứng Dụng | 3 / 3 | ✅ Hoàn thành | **100%** | UsableSlot, Drag & Drop, Punch scale, Sửa lỗi Scene Cleanup |

> **🔥 TRỌNG TÂM HIỆN TẠI (CURRENT FOCUS):**  
> 1. **`Task RPG-09`:** Cân bằng Ma trận rơi đồ toàn diện & 2 Đá Quý MonsterGem, BossGem - ✅ **Hoàn thành**.  
> 2. **`Task ML-03 / ML-04`:** Tiếp tục huấn luyện PPO (`RedIgnis_PPO.yaml`) & đóng gói ONNX đa sàn đấu cho kiếm sĩ Red Ignis.

---

## 🚩 GIAI ĐOẠN 1: Hoàn Thiện Trải Nghiệm Chơi Hầm Ngục (Dungeon Playability)

- [x] **CH-01: Commit Git Checkpoint hiện tại**
  - Đã lưu các commit: e6ec005 (feat: Add template for generation and Game optimization), 1dff1c6 (feat: Add random props and lighting), 929ce8b (feat: Add second floor generation).

- [x] **PCG-01: Hệ thống Templates kiến trúc tàn tích (8 Wall) & Tiểu cảnh đạo cụ (5 Props)**
  - Tự động tính toán Bounding Box footprint của Prefabs template (GetPrefabLocalBounds).
  - Xoay 4 hướng (0, 90, 180, 270) và kiểm tra an toàn đường đi (tránh cửa, hành lang, chân cầu thang).
  - Tự động đánh dấu diện tích chiếm dụng vào forbiddenTiles để props thường không bao giờ sinh đè lên.
  - Tách toàn bộ Light và ParticleSystem (khói, lửa) sang nhóm Lights để không bị xóa khi gộp mesh.

- [x] **PCG-02: Trang trí Gác lửng Tầng 2 & Hệ thống Đuốc sàn tự do**
  - Khớp chuẩn 100% cao độ tầng 2 (mY = 8.0m), triệt tiêu hoàn toàn lỗi đồ vật lơ lửng giữa 2 tầng.
  - Cờ hiệu treo tường ngẫu nhiên cao thấp (minBannerHeight = 2.2m, maxBannerHeight = 3.2m).
  - Đuốc sàn tự do trên cả sàn tầng 1 và tầng 2, bổ sung floorTorchYOffset = 0.5f chống lún chân đế.
  - Gộp Mesh tĩnh (Mesh Combine) theo từng nhóm Material thành 1 Draw Call duy nhất, lọc bỏ MeshCollider thừa cho cờ vải/thủy tinh.

- [x] **REF-01: Tái cấu trúc phân rã `DungeonPropDecorator.cs` (1.700 dòng -> Clean Sub-modules)**
  - Tách God Class `DungeonPropDecorator.cs` theo mô hình **Facade Orchestrator & Partial Classes + Utility**:
    + [`DungeonPropDecorator.cs`](file:///c:/2.tapcodedienloan/Đồ%20án%20tốt%20nghiệp/Infinite%20Labyrinth/Assets/Scripts/DungeonGeneration/DungeonPropDecorator.cs): Giữ 100% Inspector Fields, Awake/Update, API `DecorateDungeon(...)` và điều phối chính (437 dòng).
    + [`DungeonPropDecorator.Templates.cs`](file:///c:/2.tapcodedienloan/Đồ%20án%20tốt%20nghiệp/Infinite%20Labyrinth/Assets/Scripts/DungeonGeneration/DungeonPropDecorator.Templates.cs): Quản lý Templates tàn tích & tiểu cảnh, tính toán Bounding Box (337 dòng).
    + [`DungeonPropDecorator.Lighting.cs`](file:///c:/2.tapcodedienloan/Đồ%20án%20tốt%20nghiệp/Infinite%20Labyrinth/Assets/Scripts/DungeonGeneration/DungeonPropDecorator.Lighting.cs): Hệ thống đuốc sàn, đuốc tường, đuốc hành lang (221 dòng).
    + [`DungeonPropDecorator.Mezzanine.cs`](file:///c:/2.tapcodedienloan/Đồ%20án%20tốt%20nghiệp/Infinite%20Labyrinth/Assets/Scripts/DungeonGeneration/DungeonPropDecorator.Mezzanine.cs): Trang trí toàn bộ gác lửng tầng 2 (155 dòng).
    + [`DungeonPropDecorator.Furniture.cs`](file:///c:/2.tapcodedienloan/Đồ%20án%20tốt%20nghiệp/Infinite%20Labyrinth/Assets/Scripts/DungeonGeneration/DungeonPropDecorator.Furniture.cs): Đồ nội thất tường, bàn ghế tâm phòng, góc phòng, rải rác sàn (407 dòng).
    + [`DungeonPropDecorator.Spatial.cs`](file:///c:/2.tapcodedienloan/Đồ%20án%20tốt%20nghiệp/Infinite%20Labyrinth/Assets/Scripts/DungeonGeneration/DungeonPropDecorator.Spatial.cs): Thuật toán lưới, cấm đặt ô, tường đặc, họ cờ hiệu (148 dòng).
    + [`DungeonStaticPropCombiner.cs`](file:///c:/2.tapcodedienloan/Đồ%20án%20tốt%20nghiệp/Infinite%20Labyrinth/Assets/Scripts/DungeonGeneration/DungeonStaticPropCombiner.cs): Utility độc lập gộp Mesh và lọc Collider (79 dòng).
  - Đảm bảo 100% Zero Breaking Changes: Không mất dữ liệu Inspector, không ảnh hưởng `DungeonRenderer` và luồng sinh hầm ngục.

- [x] **FIX-01: Khắc phục quái vật đi xuyên qua Props (Đồng bộ Bake NavMesh sau Props)**
  - Đổi thứ tự trong `DungeonRenderer.BuildMesh`: Sinh và gộp mesh Props hoàn tất trước, sau đó mới tiến hành `BakeAndValidateNavMesh`.
  - Gắn `NavMeshModifier(ignoreFromBuild = true)` lên `areaObj` để NavMeshSurface không bake lên trần hay tường visual.
  - Gắn `NavMeshModifier(overrideArea = true, area = 1 - Not Walkable)` lên toàn bộ `combinedObj` có MeshCollider trong `DungeonStaticPropCombiner.cs`.
  - Mở rộng `navMeshSurface.layerMask = (1 << 10) | (1 << 0)`: Thu thập cả sàn (Layer 10) và props vật cản (Layer 0), tự động đục thủng NavMesh tại footprint của props, quái vật (NavMeshAgent) tự động đi vòng né tránh.

- [x] **FIX-02: Cập nhật đường dẫn Prefabs & Triệt tiêu Warning / NullReferenceException**
  - Đồng bộ việc di chuyển thư mục `Dungeon` từ `Assets/Enviro Prefabs/Dungeon` sang `Assets/Prefabs/Dungeon`.
  - Bổ sung cơ chế `ResolveDungeonFolder` thông minh trong [`DungeonPropDecorator.cs`](file:///c:/2.tapcodedienloan/Đồ%20án%20tốt%20nghiệp/Infinite%20Labyrinth/Assets/Scripts/DungeonGeneration/DungeonPropDecorator.cs) và [`DungeonRenderer.cs`](file:///c:/2.tapcodedienloan/Đồ%20án%20tốt%20nghiệp/Infinite%20Labyrinth/Assets/Scripts/DungeonGeneration/DungeonRenderer.cs), tự động phát hiện đường dẫn mới và hỗ trợ fallback.
  - Triệt tiêu 6 warnings "Folder not found" và lỗi `NullReferenceException` của Unity UIElements ListView khi render Inspector.

- [x] **FIX-03: Khắc phục phòng đầu tiên sinh quá sát Phòng Khởi Đầu (Vùng đệm an toàn Start Room Min Gap)**
  - Bảo vệ từ gốc phân chia không gian BSP: Đưa `startRoomMinGapTiles` vào thiết lập `minDungeonY = Mathf.Max(startRoomHeight, doorGridY) + Mathf.Max(2, startRoomMinGapTiles)` cho `mainDungeonRoot`. Tuyệt đối không một phòng nào trong toàn bộ hầm ngục có thể sinh trong vùng đệm an toàn trước cửa phòng khởi đầu.
  - Đồng bộ liên kết phòng: Lưu `data.startRoomBounds = closestRoom` trong `ConnectStartRoom` và cập nhật `DungeonRoomAnalyzer` ưu tiên gán `data.startRoom` theo `data.startRoomBounds`, đảm bảo phòng kết nối thực tế đồng bộ 100% với phòng bắt đầu của BFS đồ thị và Mini-map.
  - Hành lang dẫn lối an toàn: Tự động dẫn đoạn hành lang thẳng tối thiểu ra khỏi cửa (`minTurnY = gridDoorPos.y + corridorThickness + 1`) trước khi rẽ Z, loại bỏ hoàn toàn nguy cơ tường hành lang gãy góc đè lên ngàm nối cửa khởi đầu.

- [x] **FIX-04: Khắc phục hầm ngục Standalone Build (.exe) bị trống trơn đạo cụ (Bake Prefabs trực tiếp vào DungeonScene & Tự động hóa IPreprocessBuildWithReport)**
  - Phát hiện nguyên nhân cốt lõi: `DungeonPropDecorator` trước đây nạp động 80+ Prefabs (đuốc, bàn ghế, thùng vỡ, rương báu, templates tàn tích, bục Boss) qua `AssetDatabase` trong hàm `Awake()` chỉ chạy được ở Unity Editor. Khi build bản standalone (.exe), `AssetDatabase` bị loại bỏ và scene file `DungeonScene.unity` chưa từng được lưu danh sách prefabs, dẫn đến toàn bộ danh sách là null/rỗng khiến hầm ngục sinh ra trống trơn.
  - Khắc phục triệt để: Xây dựng bộ công cụ [`DungeonPropSetupEditor.cs`](file:///c:/2.tapcodedienloan/Đồ%20án%20tốt%20nghiệp/Infinite%20Labyrinth/Assets/Scripts/Editor/DungeonPropSetupEditor.cs), tích hợp `IPreprocessBuildWithReport` tự động kiểm tra và khóa cứng toàn bộ prefabs vào file `DungeonScene.unity` trước mỗi lần Build Player.
  - Tự động hóa kiểm tra và nhúng Prefabs vào scene qua `IPreprocessBuildWithReport` trước mỗi lần Build Player.

- [x] **PCG-03: Hệ thống sinh Thùng Gỗ Đập Được & Rương Báu (Interactive Chests & Breakable Barrels)**
  - Tự động nạp các Prefabs từ `Assets/Prefabs/RPG/` (`Breakable_Barrel_Small/Medium/Large`, `Interactive_Chest`, `Interactive_Chest_Gold`).
  - Khai thác Template Sockets: Nhận diện toàn bộ các socket user gắn sẵn (`[Loot_Barrel_Socket]`, `[Loot_Chest_Socket]`), roll xúc xắc theo tỉ lệ Inspector và sinh thùng/rương chính xác tại tọa độ socket.
  - Phân bổ Tầng 1 (Sàn chính): Cụm thùng rải rác tự do (Solo, Pair, Trio), Rương xuất hiện theo tỉ lệ hoặc cố định trong phòng Kho báu (Treasure Room).
  - Phân bổ Tầng 2 (Gác lửng Mezzanine): Tỉ lệ xuất hiện rương cao ở bức tường sau gác lửng và rải rác các cụm thùng gỗ trên sàn gác lửng.
  - Đưa toàn bộ thùng gỗ và rương báu vào nhóm riêng `Interactables`, **TUYỆT ĐỐI KHÔNG GỘP MESH**, giữ nguyên `IDamageable`, `BreakableProp`, `ChestInteractable`, `LootDropper` và animations.
  - Gắn `NavMeshModifier(area = 1 - Not Walkable)` và mở rộng `layerMask` của `NavMeshSurface` gồm cả Layer 8 (Damageable) và Layer 7 (Obstacle), đảm bảo NavMesh bake quanh thùng/rương, quái không đi xuyên qua.

- [x] **OPT-01: Tối ưu hóa hiệu năng URP & Hệ thống Ánh sáng (Phục hồi 40 FPS -> 110+ FPS)**
  - Triệt tiêu Shadow Caster Pass của Directional Light cường độ 0 (giải phóng 4 cascades 2048x2048 vô ích, tiết kiệm 4-6ms GPU).
  - Viết lại DungeonLightOptimizer.cs: Culling kép cả Light lẫn ParticleSystem (khói & lửa của đuốc) khi ở xa, giải phóng hơn 160 emitter hạt.
  - Bổ sung cơ chế **Hysteresis Buffer (đệm 6m)** chống nhấp nháy đèn ở ranh giới.
  - Mở rộng thanh trượt Light Culling Distance (10m - 150m, mặc định 80m) và đồng bộ Camera Far Clip Plane (200m) phù hợp hoàn hảo với hầm ngục quy mô lớn 300m x 322m.

- [x] **OPT-02: Tối ưu hóa hiệu năng LandScene (Ngôi Làng Haven Village Hub - Nâng FPS từ ~65 lên 110+ FPS)**
  - Tối ưu hóa Địa hình: Kích hoạt GPU Instancing cho bề mặt địa hình (`drawInstanced = true`), cắt giảm cự ly render cây cối xuống `treeDistance = 200m` và billboard xuống 120m, nâng `heightmapPixelError = 10`, tắt `shadowCastingMode = Off` cho Terrain.
  - Mặt Nước & Post Processing: Tắt Cast Shadows cho mặt nước, dọn GameObject Bloom trùng lặp, tắt `highQualityFiltering` trên URP Bloom.
  - Bộ Công Cụ Tối Ưu Hóa (`LandSceneOptimizerEditor.cs`): Gộp 94 viên sỏi rời rạc thành 1 Mesh 32-bit duy nhất (`Gravel_Combined_Mesh.asset`), giảm 93 Draw Calls; Đánh dấu Static cho 214 đối tượng làng; Tắt bóng đổ cho đạo cụ nhỏ; Tối ưu hóa toàn diện 61 NPC (`NpcPatrol.cs`: `CullUpdateTransforms`, `LowQualityObstacleAvoidance`, Distance LOD Hibernation 40m-48m, Time-slicing 0.35s, bộ nhớ đệm sharedWaypoints).
  - Tích hợp Tự Phục Hồi Admin Console (`AdminCheatConsole Self-Healing`): Tự động gọi `EnsureInstance()`, hỗ trợ phím nóng dự phòng `~`, `F1`, `F2`, chống bấm đúp cùng frame, thiết lập tọa độ dịch chuyển riêng cho LandScene.

- [x] **UI-01: Cập nhật `PlayerHUD` hiển thị đầy đủ 3 thanh tài nguyên Souls-like**
  - Thanh Máu (Health Bar): MainFill màu đỏ tươi kèm Ghost Bar màu vàng nhạt tụt đuổi từ từ sau thời gian trễ khi dính đòn.
  - Thanh Thể lực (Stamina Bar): Màu vàng/cam, co giãn mượt mà khi Lăn né (Roll), Chạy nhanh (Sprint), Chém kiếm (Attack).
  - Cụm Sao Năng lượng Chiêu thức (Spirit Stars): 4 ngôi sao nạp đầy khi chém trúng địch / parry, tiêu hao khi dùng kỹ năng E, Q, R.

- [x] **UI-02: Hệ Thống Thanh Máu Quái Vật World Space Souls-like (`EnemyHealthBarUI.cs`)**
  - Billboard 3D Thông Minh: Tự động xoay mặt vuông góc 100% về phía Camera người chơi, phẳng phiu không méo lệch.
  - Khai thác Sprite Grayscale & Hiệu Ứng Souls-like: `Monster_Border.png` và `Monster_Fill.png`, MainFill tô đỏ tươi qua `Image.color`, Ghost Bar vàng nhạt tụt đuổi sau 0.45s trễ.
  - Tối Ưu Hóa Hiệu Năng: Tắt Canvas khi quái ở xa hoặc ngủ đông (0 Draw Calls), ẩn khi 100% HP, Fade In khi dính đòn, Fade Out khi tử trận, tắt 100% `GraphicRaycaster`.
  - Đã đóng gói hoàn thiện `EnemyHealthBar.prefab` và cấu hình trên 4 quái Skeleton.

- [x] **UI-03: Màn hình Loading Screen chuyển cảnh Async & Hầm ngục PCG (Task LD-01 - LD-09)**
  - LD-01: `LoadingScreenData.cs` lưu trữ 21 mẹo tiếng Anh theo 5 nhóm chủ đề, mảng ảnh nền hầm ngục/làng, tự động nạp ảnh render.
  - LD-02: Prefab `LoadingScreenCanvas.prefab` & controller `LoadingScreenUI.cs` điều khiển Full-screen RawImage, Vignette, Header địa danh, Tip content, thanh tiến trình Souls-like và spinner.
  - LD-03: Singleton DontDestroyOnLoad `LoadingScreenManager.cs`, phân chia 2 pha nạp (Pha 1 nạp Scene 0-40%, Pha 2 PCG 40-100%), thời gian tối thiểu `minLoadingTime = 1.6s`.\n  - LD-04: Nâng cấp `DungeonManager.cs` và `DungeonRenderer.cs` sinh PCG theo từng chặng đa khung hình (`BuildMeshRoutine`, `GenerateWorldRoutine`).
  - LD-05: Tích hợp `PortalController.cs` nạp bất đồng bộ 2 chiều Làng <-> Hầm ngục.
  - LD-06: Chạy Loading Screen trực tiếp trong DungeonScene khi Cold Start, tích hợp Admin Console và Custom Inspector `LoadingScreenUIEditor.cs`.
  - LD-07 & LD-08 & LD-09: Hoạt ảnh Sprite Sheet 192 frame bằng `Time.unscaledDeltaTime`, tối ưu Time-Slicing Coroutine trang trí Props và sinh quái, component đa năng `UISpriteSheetAnimator.cs` và 2 prefabs UI/World Space.

- [x] **UI-04: Toggle Switch chuyển đổi xem trước 3D / 2D trong Inventory (`CharacterPreviewToggleUI.cs`)**
  - Tích hợp Custom Inspector `CharacterPreviewToggleEditor.cs`.
  - Tối ưu hóa GPU: Chế độ 2D tắt hoàn toàn `previewCamera` và `previewLight` (0% chi phí render buồng soi 3D), kích hoạt `Character2DBox` chạy hoạt ảnh meme 190 frame. Chế độ 3D bật lại camera soi nhân vật.

- [x] **D-01: Bộ sinh quái tự động cho hầm ngục theo Biệt Đội / Cụm (`ProceduralEnemySpawner.cs`)**
  - Tổ hợp Biệt Đội chuẩn RPG (Nhóm 4 quái, Nhóm 3 quái, Nhóm 2 quái, Nhóm 1 quái lẻ) kết hợp Spatial Clustering (Neo bán kính 3m, cách nhau >= 8.5m, bám sàn NavMesh).
  - Phân bổ theo quy mô phòng: Sàn trệt phòng nhỏ/vừa 1 nhóm, gác lửng tầng 2 1 nhóm, đại sảnh lớn 1-2 nhóm, kho báu 1 nhóm nhỏ, phòng đầu tiên vào hầm ngục có quái ngay, chỉ chừa trống Boss Room.
  - Tối ưu hóa quái vật hầm ngục (`DungeonEnemyOptimizer.cs`): Cơ chế 3 vùng cự ly (Thức tỉnh < 40m, Đệm 40-48m, Ngủ đông > 48m ngắt Animator, Renderers, NavMesh, Shadows); Nháy trắng GPU qua `MaterialPropertyBlock`; Chuỗi tử trận lethal hit sequence; Time-slicing 4 batch; Thức tỉnh tức thì khi dính đòn tầm xa.

- [x] **VFX-01: Hệ thống Hit VFX Phản Hồi Đòn Đánh Cho Player & Quái Vật (`MobsGetHitVFX` & `GetHitVFX`)**
  - Quái xương dính đòn sinh `MobsGetHitVFX.prefab` (vụn xương xám) tại `hitPoint`, tứa ngược chiều chém. Player dính đòn sinh `GetHitVFX.prefab` (máu đỏ). Parry thành công không tứa máu.
  - Bảo toàn phát sinh Hit VFX cả trong đòn kết liễu hạ gục quái, cấu hình trực tiếp trên Prefab.

- [x] **VFX-02: Hệ thống Sword Slash Trail & Arc VFX Cho Player (`PlayerSlashVFX` & `Slash VFX.prefab`)**
  - Kiến trúc Decoupled Arc Slash độc lập theo 6 đòn đánh cơ bản (Attack 1-3, Charge 1-2, Counter) và 2 kỹ năng đặc biệt (E sóng kiếm, Q nổ đất).
  - Tách rời Hit Impact khỏi Slash Trail: `WeaponHitbox.cs` chỉ kích nổ `Impact VFX` tại đúng điểm tiếp xúc va chạm khi chém trúng quái vật có HP.
  - Hiệu ứng gạt đòn Parry Clashing Spark: Nổ tia lửa chính xác tại tâm giữa lưỡi kiếm (`swordTransform.TransformPoint(box.center)`), kết hợp Hitlag 0.2s, zoom camera và choáng kẻ tấn công.
  - Custom Inspector `PlayerSlashVFXEditor` với đầy đủ nút test trực quan và gizmos Scene View.

- [x] **SKILL-01: Tuyệt Kỹ Tối Thượng Phím R (Ultimate Colossal Slash & Impact System)**
  - Tốn 200 Spirit (4 sao), hồi chiêu 12s, Hyper Armor & Bất tử trong chuỗi thi triển.
  - Chuỗi điện ảnh 4 pha: Tụ lực gồng kiếm (0-1.48s) -> Đỉnh điểm chớp sáng + Freeze frame 0.1s + Camera zoom punch (1.48s) -> Bung chém ngang cực đại kèm Slow-motion 0.95s, Gigantic Cleave Hitbox bán kính 5.5m quét quạt 240 độ (1.62s) -> Thu chiêu hồi vị (2.55s).
  - Khắc phục triệt để hiện tượng lệch `Time.timeScale` bằng `ActiveSlowMoScale`, đa dạng hóa phím tắt chỉnh tốc độ `T`, `[`, `]`, `\\`, `0`, giữ `G` slow-mo.

- [x] **UI-SKILL-01: Giao Diện Kỹ Năng & Hồi Chiêu (`SkillIconUI` Cooldown & Spirit Feedback)**
  - Quản lý 3 ô kỹ năng E, Q, R trên HUD với ma trận 2 tầng: Corner viền góc sáng khi đủ Spirit; CDFill quét đếm ngược; Icon alpha mờ/sáng báo trạng thái sẵn sàng.

- [x] **COMBAT-HITLAG-01 & COMBAT-SLOWMO-01: Hệ Thống Hitlag Va Chạm & Bảo Vệ Nhịp Slow-Motion**
  - Bổ sung Hitlag chuẩn game hành động cho bộ 3 chiêu: E (0.18s), Q (0.20s), R (0.22s).
  - Bảo vệ nhịp Slow-mo Skill Ult không bị đè bởi Hitlag/đòn kết liễu: Đóng băng bộ đếm slow-mo khi khựng và tự động khôi phục về tốc độ slow-mo thay vì ép về 1.0x.

- [x] **COMBAT-02: Nâng Cấp Khóa Mục Tiêu Chuẩn Souls-like & Bộ Lọc Cao Độ Tầng 2 (`TargetLockSystem.cs`)**
  - Bộ lọc chênh lệch cao độ tầng 2 (`maxLockElevationDifference = 4.2m`): Triệt tiêu lỗi camera ngửa 65 độ lên gác lửng tầng 2 khi quái tầng 1 chết.
  - Chuyển mục tiêu bằng vẩy chuột dứt khoát (`mouseFlickThreshold = 20`, Screen Viewport Space), hồi chiêu `switchCooldown = 0.25s`, lia cam mượt mà qua `ThirdPersonCamera.cs`.

- [x] **COMBAT-DMG-01: Chuẩn Hóa Công Thức Phòng Thủ ARPG & Scale Sát Thương Skill E, Q, Charge Attack**
  - Nâng cấp `Health.cs` sang công thức giảm trừ % ARPG chuẩn: $\text{Damage Nhận} = \text{Damage Gốc} \times \frac{100}{100 + \text{DEF}}$ (khắc phục lỗi trừ phẳng flat gây bất tử hoặc one-hit).
  - Đồng bộ chỉ số Defense cho Quái thường (`EnemyAIBase.cs`: Warrior 15, Rogue 10, Mage 5) và Boss (`IceGolemController`: 35 DEF, `RedIgnisController`: 25 DEF).
  - Scale sát thương kỹ năng theo ATK nhân vật: Skill E ($+1.4\times\text{ATK}$), Skill Q ($+2.0\times\text{ATK}$), Charge Attack (Base 70 Sát thương).

- [x] **COMBAT-DMG-02: Hệ Thống Số Sát Thương Bay Lên (Floating Damage Numbers / Pop & Physics Arc, Gradient TextMeshPro)**
  - Quản lý Object Pool 40 TextMeshPro 3D Mesh (`DamageNumberManager.cs` & `DamageNumberItem.cs`), Billboard tự động hướng mặt về camera.
  - Quỹ đạo búng nảy vồng cung (Physics Arc): Đòn đánh búng vọt lên cao kèm trọng lực rơi tự do, độ phóng to đanh thép (Pop scale ở 0.10s đầu) và mờ dần (Alpha fade out).
  - Bộ 7 dải màu Gradient TextMeshPro 4 góc chuẩn xác trong `Assets/Resources/Color Gradient Presets/`:
    + Combo 1-3: Trắng bạc ánh khói (`Damage_Normal`)
    + Charge Attack: Vàng kim hổ phách (`Damage_Charge`)
    + Counter Attack: Vàng cam nảy lửa (`Damage_Counter`)
    + Skill E: Lam ngọc nguyệt quang (`Damage_SkillE`)
    + Skill Q: Cam đất nung chấn địa (`Damage_SkillQ`)
    + Skill R: Đỏ Huyết Tinh Crimson uy lực tột đỉnh (`Damage_SkillR`)
    + Quái đánh Player: Đỏ tươi nguy hiểm (`Damage_PlayerHit`), hiển thị số thuần túy không dấu trừ.
  - Bảng tùy chỉnh kích thước (Base Scale, Peak Scale, Duration) và độ dày Outline (`outlineWidth = 0.1f`) trực tiếp trên Inspector với `OnValidate()`.
  - Đã tạo và cấu hình hoàn thiện Prefab `DamageNumberItem` trong `Assets/Resources/`.

- [x] **D-02: Cơ chế Boss Arena Toàn Diện tại Boss Room (D02-1 -> D02-5)**
  - [x] **D02-1:** Sinh phòng Boss khổng lồ (676-900 tiles, vòm trần 24m), Đại Lộ Hành Lang 40m uy nghi rộng 12m, 4 Cột Trụ đá chịu lực khổng lồ né đòn, hệ thống 3 Tầng Ánh Sáng Souls-like (Giếng trời ánh trăng, 4 Vạc lửa rực cháy chân cột, Hào quang thân Boss, 2 hàng đuốc Đại Lộ).
  - [x] **D02-2:** Phòng Tế Đàn nhánh cụt (`wallset_shrine`), Chìa Khóa Hầm Ngục (`DungeonKeyPickup.prefab`) phát quang Legendary xoay lơ lửng, nhặt F lưu vào `InventoryManager`.
  - [x] **D02-3:** Đại Môn Phong Ấn scale 2.5x yêu cầu Chìa Khóa (giữ F 2.5s mở), Cổng Sương Mù (Fog Gate Lock-in) khóa chặt đấu trường khi bước vào.
  - [x] **D02-4:** Đạo diễn Đấu Trường, sinh Bục Đá cao 12m ở vách Bắc, Boss đứng Standby, Cutscene Intro 5 pha điện ảnh, typography Souls-like bay lên neo thanh máu màu xanh băng; Khắc phục triệt để quỹ đạo JumpDown giáng trần 2 pha lao dốc gia tốc $u^2$ rơi đúng frame 55 (1.80s) kích nổ shockwave; 5 nhịp đập sàn GumoGumo dộng đất; Locomotion mượt mà 4 hướng.
  - [x] **D02-5A:** Hệ thống 3 Cấp Độ Rương (`Interactive_Chest` Xanh lá, `Interactive_Chest_Rare` Tím, `Interactive_Chest_Boss` Vàng kim) & VFX Tia Sáng đa tầng khi mở nắp.
  - [x] **D02-5B:** Đạo diễn Chiến Thắng Boss & Biểu Ngữ hoàng kim Souls-like "VICTORY ACHIEVED" trong `EnemyCanvas`, lia cam 3/4 mạn phải ngắm Boss gục ngã, Victory Fanfare.
  - [x] **D02-5C:** Sinh Rương Boss & Cổng Dịch Chuyển trên Bục Đá 12m sau khi hạ Boss; Lia cam tôn vinh lên đài cao 12m; Cột sáng thần thánh giáng thế; Cơn mưa chiến lợi phẩm quạt hình nón (150-300 Vàng, Đá, Trang bị); Vô hiệu hóa reset episode ML-Agents khi Boss chết; Khóa cứng `applyRootMotion = false` và khóa `localPosition.x/z = 0` chống trôi model so với Hitbox.
  - [x] **D02-5D:** Giao diện Lựa chọn Cổng Dịch Chuyển 2 Cửa Sổ (`VictoryPortalUI`): Bên trái về Làng Haven (Hold 2.0s), Bên phải xuống Tầng 2 (Hold 2.0s), Nút Stay / Phím ESC ở lại nhặt rương tự do.

---

## 🚩 GIAI ĐOẠN 2: Vòng Lặp Trò Chơi & Quản Lý Ngày (Core Game Loop & Day System)

- [x] **GM-01: Quản lý vòng lặp ngày & tầng (`GameManager.cs`, `InfoUIController.cs`)**
  - Singleton `GameManager.cs` (`DontDestroyOnLoad`) quản lý `CurrentDay`, `CurrentFloor`, các events `OnDayChanged`, `OnFloorChanged`, `OnGameStateChanged`.
  - Giao diện thông tin `InfoUIController.cs`: `TopCornerInfo` góc trên-phải (Day N, Floor X, Vị trí hiện tại); Biểu ngữ điện ảnh Souls-like `MidScreenInfo` giới thiệu vùng đất mới khi vừa bước qua cổng (Fade In/Hold 2.2s/Fade Out).
  - Tự động hóa runtime auto-wire khi khởi tạo.

- [x] **GM-02: Cơ chế Tử trận & Hồi sinh tại Chuông Làng (Death & Respawn Loop)**
  - Màn hình tử trận `DeadScreenUIController.cs`: Lắng nghe `Health.onDeath`, chờ 1.2s hoạt cảnh ngã gục, mở chuột, Fade In biểu ngữ `YOU DIED` và nút `BtnRespawn`.
  - Vòng lặp hồi sinh `GameManager.RespawnAtVillage()`: Tăng `CurrentDay += 1`, đặt lại `CurrentFloor = 1`, nạp `LandScene`, teleport Player về **Chuông Trung Tâm Làng** (`bell`) trên NavMesh an toàn, hồi 100% HP và Thể lực, khôi phục điều khiển và phát biểu ngữ Làng.

- [x] **GM-03: Cơ chế Chiến thắng Tầng & Lựa chọn Đi tiếp / Về Làng (`VictoryPortalUI.cs`, `GameManager.cs`)**
  - Lựa chọn 1 (Trở về Làng): Bảo toàn 100% kho đồ, `AdvanceDay()` (`CurrentDay += 1`), `ResetFloorToTown()` (`CurrentFloor = 1`), nạp `LandScene`.
  - Lựa chọn 2 (Tiến vào Tầng kế): Tính `targetFloor = CurrentFloor + 1`, cập nhật tiến trình `SetFloor(targetFloor)`, tải `DungeonScene` với seed mới và độ sâu mới qua `LoadingScreenManager`.
  - Cấu hình hoàn thiện toàn bộ vòng lặp GM-01 đến GM-03 trên Scene và `CoreSystems.prefab`.

---

## 🚩 GIAI ĐOẠN 3: Kinh Tế, Tiến Trình RPG & Ngôi Làng Haven (Inventory, Progression, Shop & Blacksmith)

> **Trạng thái phân hệ:** Đã hoàn thiện toàn bộ nền tảng Kho đồ, Rơi đồ, Giao diện 2 cửa sổ, Cấp độ tiềm năng, Tương tác đa năng và Cơ sở dữ liệu 49 Items. Hiện tại đang triển khai cặp đôi trung tâm kinh tế Làng Haven: **Cửa Hàng (Shop)** và **Lò Rèn (Blacksmith)**.

- [x] **RPG-01: Kiến trúc Dữ liệu Vật phẩm & Quản lý Kho đồ (`ItemData.cs`, `InventoryManager.cs`)**
  - ScriptableObject `ItemData`: ID, Tên, Mô tả, Icon, Phân loại, Độ hiếm, MaxStack, Chỉ số cộng thêm (ATK, DEF, HP, Stamina), Model 3D rớt đất, Model cầm tay.
  - Cấu trúc `InventorySlot` lưu trữ stack đồ; Singleton `InventoryManager.cs` quản lý 30 slot đồ, Tiền Vàng, ô trang bị vũ khí/giáp, toàn bộ API Add, Remove, Equip, Unequip, Use, Drop, AddGold, SpendGold.
  - Buff trực tiếp: Vũ khí tăng ATK cho combo trong `PlayerCombat.cs`, Giáp giảm sát thương trong `Health.cs`.

- [x] **RPG-02: Rơi đồ thế giới từ Quái, Thùng gỗ & Rương (`LootDropper`, `BreakableProp`, `ChestInteractable`, `WorldItemPickup`)**
  - `WorldItemPickup.cs`: Thực thể 3D rương mini xoay lơ lửng, hiệu ứng búng nảy parabol Arc Pop, PointLight hào quang đổi màu theo Rarity.
  - Mô hình Vàng phân cấp 4 bậc (`coin`, `coin_stack_small`, `coin_stack_medium`, `coin_stack_large`) theo ngưỡng số lượng; Hút vàng tự động (Magnetic Auto-pickup 4.2m).
  - `BreakableProp.cs` nhận sát thương vỡ thùng văng loot; `ChestInteractable.cs` lật nắp mở tung đồ; `LootDropper.cs` thuật toán đa lớp chống rơi lọt tường và bám sát mặt sàn NavMesh.

- [x] **RPG-03: Tương tác Nhặt đồ (Pickup Prompt UI & Feed Thông Báo Mép Trái)**
  - `PickupPromptUI.cs`: Bảng nổi mép dưới tâm màn hình khi lại gần 2m (Icon, Tên đổi màu Rarity, phím `[F] Nhặt`).
  - `PickupNotificationFeed.cs` & `PickupNotificationItem.cs`: Danh sách thông báo trượt mượt mà (Slide In/Up/Out) mép trái màn hình, lưu giữ 2.5s, hàng đợi tối đa 5 thông báo.

- [x] **RPG-04: Giao diện Túi Đồ 2 Cửa Sổ (Dual-Pane Inventory Screen - Phím Tab)**
  - Mở/đóng bằng `Tab` / `Esc`, khóa chuột/di chuyển/camera, chống xung đột New Input System.
  - Cửa sổ Trái (Character & Stats): 3D Character Preview soi nhân vật xoay 360 độ qua RenderTexture (tắt hoàn toàn camera khi đóng túi để tiết kiệm 100% GPU); 2 Ô trang bị chuyên dụng Weapon & Armor; Bảng chỉ số thời gian thực (ATK, DEF, Max HP, Stamina); Nút mở Modal Điểm tiềm năng.
  - Cửa sổ Phải (Kho đồ & Thao tác): 4 Tab phân loại (All, Weapon, Armor, Item); Lưới 30 ô túi đồ viền đổi màu Rarity; Hiển thị tiền vàng; Bảng chi tiết vật phẩm bám theo ô thông minh tự lật góc chống tràn màn hình kèm 4 nút hành động (Trang bị/Tháo, Dùng, Vứt).
  - Tích hợp đóng Popup khi click ra ngoài (`Click Outside to Close`) và cơ chế Kéo & Thả đồ ARPG (`InventoryDragDropController.cs`).

- [x] **RPG-05: Cấp độ, Kinh nghiệm & Cộng Điểm Tiềm Năng (`PlayerProgression.cs`, `AttributeAllocationUI.cs`)**
  - Singleton `PlayerProgression.cs`: Cấp độ 1-50, EXP mượt mà, thưởng 3 điểm tiềm năng/cấp, cộng chỉ số trực tiếp vào ATK, HP, Stamina.
  - Thanh EXP vòng tròn chữ C (`ExpRingFill`) trên PlayerHUD ánh xạ chuẩn fill `0.19 - 0.58`, hiển thị cấp độ trên huy hiệu.
  - Giao diện modal `AttributeAllocationUI.cs`: Tăng giảm điểm xem trước chỉ số thời gian thực, Nút Tẩy Điểm (Reset Stats) tiêu tốn Vàng.

- [x] **SYS-01: Hệ Thống Tương Tác Đa Năng Universal Interaction System (`IInteractable`, `PlayerInteraction`, `InteractPromptUI`)**
  - Interface `IInteractable` & `InteractableRegistry`: Chuẩn hóa đối tượng tương tác (câu lệnh Prompt, Tap hoặc Hold, thời lượng giữ, bán kính).
  - `PlayerInteraction` trên Player: Quét mục tiêu hình nón, xử lý Tap/Hold New Input System, hủy khi mở túi đồ.
  - `InteractPromptUI`: Thanh `HoldFill` dâng dọc từ dưới lên khi đè giữ phím F. Tái cấu trúc `PortalController` (Hold 2.0s) và `ChestInteractable` (Hold 0.8s).
  - Component `GenericInteractable.cs`: Có sẵn `UnityEvent<GameObject>` sẵn sàng gắn vào bất kỳ NPC Shop, Thợ Rèn, Chuông Làng mà không cần viết lại mã tương tác.

- [x] **SYS-02: Hệ Thống Danh Sách Tương Tác Dọc & Cuộn Chuột Tập Trung (Vertical Interaction List & Mouse Scroll Selection)**
  - Hợp nhất toàn bộ `IInteractable` (Cổng, Rương, Cửa, NPC) và `WorldItemPickup` (Vật phẩm rơi) vào kiến trúc quản lý tập trung qua [`InteractionTarget.cs`](file:///c:/2.tapcodedienloan/Đồ%20án%20tốt%20nghiệp/Infinite%20Labyrinth/Assets/Scripts/Interaction/InteractionTarget.cs).
  - Gỡ bỏ logic tự bắt phím F riêng lẻ trong từng [`WorldItemPickup.cs`](file:///c:/2.tapcodedienloan/Đồ%20án%20tốt%20nghiệp/Infinite%20Labyrinth/Assets/Scripts/Inventory/WorldItemPickup.cs) (chống triệt để hiện tượng bấm 1 lần nhặt hết toàn bộ đồ trong tầm).
  - [`PlayerInteraction.cs`](file:///c:/2.tapcodedienloan/Đồ%20án%20tốt%20nghiệp/Infinite%20Labyrinth/Assets/Scripts/Player/PlayerInteraction.cs) điều hướng danh sách bằng con lăn chuột (`Mouse Scroll Wheel`) hoặc phím Mũi Tên, hỗ trợ cửa sổ trượt (Sliding Window tối đa 5 dòng) mượt mà.
  - Phản hồi Corner kép: Mục đang chọn (Selected) tự động bật 2 Corner (Background Corner & KeyIcon Corner) và sáng rực (`alpha = 1.0f`); các mục còn lại tắt 2 Corner và làm mờ nhẹ (`alpha = 0.6f`).
  - Phím F (Tap hoặc Hold) chỉ tác động duy nhất lên mục đang được chọn. Nhặt xong món đó danh sách tự động co lại và chuyển sang món kế tiếp.
  - Cấu hình hoàn thiện danh sách tương tác và cơ chế tự phục hồi Runtime (`InteractionListUI.EnsureInstance()`).

- [x] **RPG-06: Cơ Sở Dữ Liệu 49 Vật Phẩm & Đồng Bộ Mô Hình Vũ Khí Nhân Vật (49 Items Database & Visual Sync)**
  - Khởi tạo trọn bộ 49 ScriptableObjects Items chuẩn hóa tiếng Anh:
    + 20 Vũ Khí chiến đấu (Kiếm Gỗ, Thiết Kiếm, Tân Binh, Bản Rộng, Hắc Thiết, Tiên Phong, Gai Thép, Cốt Ma Kiếm, Âm Dương, Tử Thần, Bích Ngọc, Huyết Hồng, Hồ Ly Katana, Titan Cleaver, Minh Phủ Hắc Kiếm, Băng Nha Cực Kiếm, Thái Dương Thánh Kiếm, Excalibur Sovereign, Cổ Kiếm Thất Truyền, Hỏa Long Diệt Thế Kiếm).
    + 8 Giáp Trụ bảo hộ (Áo Vải Tân Binh, Giáp Da Trinh Sát, Giáp Da Thám Hiểm, Thiết Giáp Cường Hóa, Giáp Xương Quái, Băng Giáp Cực Bắc, Hỏa Long Chiến Giáp, Hư Không Thần Giáp).
    + 13 Nguyên Liệu chế tác & Lõi Boss (Đá Cường Hóa, Tinh Thể Hoàn Mỹ, Mảnh Xương Quái, Huy Hiệu Chiến Binh, Mũi Tên Đen, Bụi Ma Pháp, Giấy Da Cổ, Mảnh Cổ Tự Băng, Trái Tim Băng Ice Core, Huy Hiệu Liệt Hỏa, Lõi Lửa Flame Core, Tinh Chất Vực Thẳm, Con Mắt Hư Không Void Eye).
    + 6 Dược Phẩm Sinh Tồn (Bình Máu Nhỏ 40 HP, Bình Máu Lớn 100 HP, Tiên Dược Thể Lực, Mật Năng Lượng Spirit, Thuốc Da Sắt +15 DEF, Rượu Cuồng Nộ +15 ATK).
    + 2 Vật phẩm nhiệm vụ & Tiền tệ: Đồng Tiền Vàng (Gold Coin) & Chìa Khóa Boss Hầm Ngục (Dungeon Boss Key).
  - Đồng bộ hóa mô hình kiếm cầm tay (`PlayerWeaponVisualSync.cs`): Gắn trên Player, tự động tìm socket `WeaponSocket`, thay đổi model 3D mượt mà khi đổi kiếm trong túi đồ, vô hiệu hóa collider con tránh lỗi hitbox/VFX chém.
  - Khởi tạo hoàn thiện cơ sở dữ liệu 49 items ScriptableObject và gắn visual sync cho Player.

- [x] **RPG-07: Hệ Thống Cửa Hàng Làng Haven (Shop NPCs - Tách 2 Cửa Hàng: Trang Bị & Nhu Yếu Phẩm)** *(ƯU TIÊN SỐ 1 HIỆN TẠI)*
  - [x] **RPG-07A: Kiến trúc Dữ liệu Cửa hàng Đa Năng (`ShopData.cs`, `ShopManager.cs`):**
    - ScriptableObject `ShopData.cs`: Danh sách mặt hàng niêm yết bán (`ItemData`, `buyPrice`, `stockQuantity` hoặc vô hạn `-1`).
    - Khởi tạo 2 Data Asset chuyên biệt:
      * `EquipmentShopData.asset`: Vũ khí tân binh, giáp da, thiết giáp, khiên cơ bản.
      * `SuppliesShopData.asset`: Bình máu nhỏ/lớn, tiên dược thể lực, mật năng lượng, đá cường hóa cơ bản.
    - Singleton / Service `ShopManager.cs` (liên kết `InventoryManager`): Xử lý giao dịch Mua (kiểm tra tiền vàng, kiểm tra slot trống túi đồ, trừ vàng, thêm đồ) và Bán (thu hồi item từ túi, cộng vàng = **40% `GoldValue`** theo `ItemData.SellPrice`).
  - [x] **RPG-07B: Giao Diện Người Dùng Shop UI 2 Panel Đồng Bộ (`ShopUIController.cs`, `ShopSlotUI.cs`):**
    - Dựng Canvas UI phong cách Dark RPG Souls-like gồm 2 Panel lớn:
      * **Panel Trái (Hàng của Shop - Chia làm 2 nửa):**
        + Nửa trái: Danh sách mặt hàng đang bày bán (ScrollView danh sách kèm Icon, Tên, Rarity, Giá niêm yết).
        + Nửa phải: Khung chi tiết của item đang chọn trong Shop (Icon lớn, Tên đổi màu Rarity, Thông số Stats, Mô tả) + Bộ chọn số lượng `[-] [N] [+]` cho vật phẩm cộng dồn + Hiển thị Giá Vàng (Đủ tiền: màu vàng/trắng mặc định; Không đủ tiền: đổi sang **màu đỏ** và **tối/vô hiệu hóa nút Mua**) + Nút **"MUA (BUY)"**.
        + Tinh chỉnh bố cục Shop Supplies: Để trống dòng `MainStats` (không hiện công dụng trên MainStats), đưa toàn bộ thông tin công dụng, hiệu ứng tức thì, thời lượng và số lượng cộng dồn tối đa (`Max Stack`) của Dược liệu/Nguyên liệu xuống cụm `SubStats`. Khắc phục triệt để lỗi tràn dòng đè chữ giữa dòng 2 (`Effect`) và dòng 3 (`Max Stack`) bằng cách tắt `wordWrapping`, bật `enableAutoSizing` (12-20pt) và rút gọn thuật ngữ hiển thị chuẩn RPG (`Instant Restore`, `x10`).
      * **Panel Phải (Túi đồ Player & Thao tác Bán):**
        + Kế thừa chuẩn giao diện Túi đồ từ `InventoryUIController` (Tabs phân loại, Lưới 30 ô đồ, hiển thị số dư Vàng người chơi thời gian thực).
        + Khi click vào 1 item trong túi: Hiện `ItemDetailPopupUI`, ẩn toàn bộ nút Equip/Unequip/Use/Drop, **chỉ hiện nút "BÁN (SELL)"** kèm số tiền vàng nhận được (+40%). Hỗ trợ bộ chọn số lượng khi bán stack vật phẩm.
        + Player tự tay chọn bán từng món/nguyên liệu (không dùng nút bán tự động để tránh bán nhầm).
        + Khóa bảo vệ an toàn (Sell Protection): Trang bị đang mặc trên người hoặc vật phẩm nhiệm vụ (`Dungeon Boss Key`) tuyệt đối không cho phép bán (làm mờ hoặc ẩn).
    - Quản lý đóng/mở mượt mà qua CanvasGroup, phím `Esc` để thoát, tự động khóa camera và di chuyển nhân vật khi đang mở Shop.
  - [x] **RPG-07C: Thiết Lập 2 NPC Thương Nhân Tại Làng Haven (`LandScene`):**
    - Gắn `GenericInteractable.cs` vào 2 NPC tại cụm `EquipmentShop` và `SuppliesShop`:
      * `EquipmentShop`: Gợi ý `"[F] Mua Trang Bị"`, truyền `EquipmentShopData` mở UI Shop tiêu đề *"TIỆM TRANG BỊ & RÈN BINH"*.
      * `SuppliesShop`: Gợi ý `"[F] Mua Nhu Yếu Phẩm"`, truyền `SuppliesShopData` mở UI Shop tiêu đề *"TIỆM DƯỢC LIỆU & TẠP HÓA"*.
    - Góc máy camera trò chuyện (Dialogue Framing) lia nhẹ tạo chiều sâu điện ảnh.
  - [x] **RPG-07D: Cấu Hình Hoàn Thiện & Kiểm Thử Toàn Diện:**
    - Đã liên kết hoàn thiện Prefab UI, ShopData và 2 NPC Shop trong LandScene.

- [x] **RPG-08: Lò Rèn Haven & Hệ Thống Cường Hóa / Chế Tạo Thần Binh (Blacksmith NPC - Upgrade & Crafting)**
  - [x] **RPG-08A: Kiến trúc Dữ liệu Cường Hóa (+1 đến +5) & Công Thức Chế Tạo (`InventorySlot.cs`, `CraftingRecipe.cs`):**
    - Mở rộng `InventorySlot.cs` và `InventoryManager.cs` lưu trữ `upgradeLevel` (0 đến 5) độc lập cho từng instance trang bị (không ghi đè ScriptableObject gốc).
    - Cường hóa Vũ khí (+1 đến +5): Mỗi cấp tăng **+15% Sát thương cơ bản (ATK)** của vũ khí; Giáp tăng +15% DEF.
    - Hiển thị Badge cấp độ `+1`..`+5` màu vàng kim ở góc icon ô đồ trong kho đồ (`InventorySlotUI.cs`) và 2 ô trang bị Weapon / Armor (`EquipmentSlotUI.cs`).
    - Công thức nâng cấp:
      * `+1`: 1 Đá Cường Hóa (`mat_upgrade_stone`) + 50 Vàng.
      * `+2`: 2 Đá Cường Hóa + 100 Vàng.
      * `+3`: 3 Đá Cường Hóa + 200 Vàng.
      * `+4`: 1 Tinh Thể Hoàn Mỹ (`mat_upgrade_crystal`) + 4 Đá Cường Hóa + 400 Vàng.
      * `+5 (MAX)`: 2 Tinh Thể Hoàn Mỹ + 6 Đá Cường Hóa + 700 Vàng.
    - ScriptableObject `CraftingRecipe.cs` cho hệ thống Chế tạo Thần Binh từ Lõi Boss & Nguyên Liệu Quái (Cốt Ma Kiếm, Hồ Ly Katana, Băng Nha Cực Kiếm, Hỏa Long Diệt Thế Kiếm, Giáp Xương Quái, Băng Giáp Cực Bắc).
  - [x] **RPG-08B: Giao Diện Lò Rèn UI 2 Panel [NÂNG CẤP | RÈN] (`BlacksmithUIController.cs`):**
    - Dựng Canvas UI phong cách Lò Rèn Dark Fantasy gồm 2 Panel lớn:
      * **Panel Trái (Lò Rèn Haven):**
        + 2 Tab chuyển đổi trên đầu: **[ NÂNG CẤP (UPGRADE) | RÈN (CRAFT) ]**.
        + **Cửa sổ Nâng cấp (Upgrade Window - Chia làm 2 nửa so sánh):**
          * Nửa trái: Item gốc & thông số hiện tại (Icon, Tên, Cấp `+0`, ATK gốc).
          * Nửa phải: Item preview cấp kế tiếp & thông số dự kiến tăng (Icon, Tên, Cấp `+1`, ATK tăng xanh lá `+15%`).
          * Trạng thái Cấp Tối Đa: Khi vật phẩm đạt `+5`, hiển thị nhãn vàng kim **"CẤP TỐI ĐA (MAX LEVEL)"**, ẩn nguyên liệu và vô hiệu hóa nút nâng cấp.
          * Phía dưới: Danh sách nguyên liệu cần (Đá cường hóa, Tinh thể) hiển thị `Đang có / Cần` (Màu xanh đủ, màu đỏ thiếu) + Chi phí Vàng + Nút **"NÂNG CẤP (UPGRADE)"**.
        + **Cửa sổ Rèn (Crafting Window):**
          * Danh sách các công thức rèn trang bị thần binh từ Lõi Boss (Ice Golem Core, Flame Core).
          * Bảng chi tiết: Nguyên liệu thành phần cần thiết (`Đang có / Cần`) + Chi phí Vàng + Nút **"RÈN (FORGE)"**.
      * **Panel Phải (Túi đồ Player & Chọn Trang Bị):**
        + Hiển thị túi đồ người chơi (Tabs All, Weapon, Armor, Item; 30 ô đồ; Vàng thời gian thực).
        + Khi click vào 1 trang bị: `ItemDetailPopupUI` chỉ hiện duy nhất nút **"Bỏ Vào Nâng Cấp" (Put in)** đưa thẳng vào slot nâng cấp.
  - [x] **RPG-08C: Thiết Lập NPC Thợ Rèn Tại Lò Rèn Làng Haven (`LandScene`):**
    - Gắn `BlacksmithInteractable.cs` vào NPC tại cụm `BlackSmith`: Gợi ý `"[F] Forge & Upgrade Armaments"`, mở giao diện Lò Rèn.
    - Tự động khóa di chuyển, mở chuột và đóng bằng ESC/Tab mượt mà qua CanvasGroup.
  - [x] **RPG-08D: Game Feel Hoành Tráng, Hào Quang +5 & Cấu Hình Hoàn Thiện:**
    - Hiệu ứng nháy sáng phồng nhẹ (Punch Scale) khi nâng cấp và rèn thành công.
    - Khi trang bị đạt cấp `+5`, kích hoạt hiệu ứng hào quang vàng kim phát sáng quanh lưỡi kiếm trong game (`PlayerWeaponVisualSync.cs`).
    - Cấu hình hoàn thiện Lò Rèn Haven trên LandScene và ScriptableObjects, bảo toàn 100% dữ liệu tùy chỉnh người dùng.
    - Chuẩn hóa quy chuẩn **Non-Destructive Tooling & Standalone Build Data Integrity (Fix lỗi Standalone Build)**:
      + Nâng cấp `BlacksmithSetupEditor.cs`: Bảo tồn 100% dữ liệu tùy chỉnh người dùng (không đè giá vàng, nguyên liệu của `CraftingRecipe` đã tồn tại trên đĩa, không ghi đè cài đặt Prompt/Radius của `BlacksmithInteractable`, merge danh sách thay vì `ClearArray()`).
      + Khắc phục triệt để lỗi nguyên liệu bị hiện `"Special Material"`, sai rarity (Rare thay vì Epic) và mất Icon trong bản Build: Bổ sung `itemDatabase` serialize cứng toàn bộ 62 Items vào `BlackSmithCanvas.prefab`, nâng cấp hàm `FindItemAssetById` với cơ chế dò tìm đa tầng (Database -> Bag Slots -> Crafting Recipes -> Resources -> AssetDatabase) bảo đảm 100% bản Build độc lập hiển thị chính xác icon, tên cuộn giấy cổ và độ hiếm Epic tím.

- [x] **RPG-09: Cân Bằng & Cập Nhật Ma Trận Rơi Đồ Toàn Diện (Detailed Drop Tables & Balanced Gold Economy)**
  - Mở rộng cơ sở dữ liệu lên **51 Items** với 2 vật phẩm đá quý bán lấy Vàng:
    + `Monster Gem` (`mat_monster_gem` - Uncommon): Tinh thể năng lượng kết tinh từ quái vật hầm ngục, giá trị 35 Vàng (bán Shop nhận 14 Vàng/viên - đã cân bằng chống lạm phát).
    + `Boss Gem` (`mat_boss_gem` - Epic): Đại ma viên ngọc tỏa hào quang cực phẩm từ Trùm hầm ngục, giá trị 400 Vàng (bán Shop nhận 160 Vàng/viên - phần thưởng lớn xứng đáng khi diệt Boss).
  - Cập nhật tỷ lệ rơi đồ chuẩn xác theo tài liệu `ITEM_SYSTEM_DESIGN.md` vào `LootDropper.cs`, `LootTableSetupEditor.cs` và lưu trực tiếp vào toàn bộ 10 Prefabs (tối ưu cho quy mô trung bình ~100 quái/tầng + 1 boss, tổng thu ~750 - 850 Gold/run chuẩn Roguelite):
    + 3 Thùng gỗ đập được: Thùng nhỏ (50% Vàng 1-3, 25% Bình máu nhỏ), Thùng vừa (70% Vàng 3-7, 35% Máu/Thể lực, 15% Đá cường hóa), Thùng lớn (100% Vàng 8-15, 40% Máu lớn, 25% 1-2 Đá cường hóa, 5% Thiết kiếm rỉ).
    + 4 Quái Skeleton: Minion (65% Vàng 1-3, 30% Mảnh xương, **6% Monster Gem**), Warrior (80% Vàng 3-6, 45% Mảnh xương, 20% Huy hiệu, 10% Đá cường hóa, **8% Monster Gem**), Rogue (80% Vàng 4-7, 40% Mũi tên đen, 20% Bình máu, 12% Tiên dược, **8% Monster Gem**), Mage (90% Vàng 7-12, 50% Bụi ma pháp, 25% Đá cường hóa, 8% Giấy da cổ, **12% Monster Gem**).
    + 3 Cấp độ Rương: Rương thường (100% Vàng 20-40, 100% Máu nhỏ, 40% Đá cường hóa, 25% Đồ Uncommon), Rương hiếm (100% Vàng 50-90, 100% Máu lớn, 100% 2-3 Đá cường hóa, 50% Vũ khí Rare, 30% Thiết giáp sắt), Rương Boss Bục Đá 12m (100% Vàng 150-250, **100% 1 Boss Gem Epic**, 100% Lõi Băng Ice Core, 100% 2-3 Mảnh Cổ Tự, 100% 3-5 Đá Cường Hóa & 1 Tinh Thể Hoàn Mỹ, 100% 3 Máu lớn & 2 Năng lượng, 65% Đồ Epic/Legendary cực phẩm).
  - Cập nhật và lưu trực tiếp Ma Trận Rơi Đồ vào toàn bộ 10 Prefabs lẫn Scene instances.

- [x] **RPG-10: Nâng Cấp Hệ Thống Chỉ Số Mở Rộng, Cơ Chế Chí Mạng, Hút Máu & Hiển Thị Icon Bạo Kích**
  - **Mở rộng 7 chỉ số chiến đấu & tiện ích:** Bổ sung `CritRate`, `CritDamage`, `Lifesteal`, `SpiritCostReduction`, `StaminaCostReduction`, `SpiritGainBonus`, `MoveSpeedBonus` vào `ItemData.cs` và tổng hợp trong `InventoryManager.cs`.
  - **Công thức Cường hóa Mới (Flat + %):** Cập nhật `BlacksmithUpgradeConfig.cs` sang công thức kết hợp:
    + ATK Vũ khí: $+8\% \text{ ATK} + 4\text{ Flat ATK}$ mỗi cấp (Kiếm gỗ +1 tăng từ 10 -> 15 ATK, +5 đạt 34 ATK).
    + DEF Giáp: $+8\% \text{ DEF} + 2\text{ Flat DEF}$; HP Giáp: $+8\% \text{ HP} + 12\text{ Flat HP}$ mỗi cấp.
    + Dòng phụ: Tăng nhẹ $+3\%$ mỗi cấp bảo đảm cân bằng.
  - **Tính toán Chiến Đấu (Combat Integration):**
    + `WeaponHitbox.cs`: Tự động roll Chí Mạng khi va chạm quái, nhân hệ số Crit Damage, kích hoạt Hút Máu (Lifesteal) hồi phục HP người chơi (cap 25 HP/hit).
    + `PlayerCombat.cs`: Nâng tỷ lệ bạo kích cơ bản `baseCritRate = 10%` (trước là 5%), sát thương bạo kích cơ bản `baseCritDamage = 150%`. Tích hợp Crit & Lifesteal cho cả 6 đòn đánh cơ bản, Skill E (`ProjectileSlash`), Skill Q (`AoeSpell`), và Tuyệt kỹ Ult R (`ExecuteGiganticCleaveHitbox`). Tăng hiệu suất nạp Spirit theo `SpiritGainBonus`.
    + `PlayerStats.cs`: Giảm tiêu hao Spirit chiêu thức E/Q/R theo `SpiritCostReduction` và giảm thể lực Sprint/Roll/Chém theo `StaminaCostReduction`.
    + `PlayerController.cs`: Tăng tốc độ di chuyển, dạt ngang và chạy nước rút mượt mà theo `MoveSpeedBonus`.
  - **Hiển Thị Số Sát Thương Chí Mạng & Icon (`DamageNumberItem.cs`):**
    + Khi kích hoạt Crit: Phóng to số sát thương (Base Scale x1.35, Peak Pop x1.45, búng cao hơn).
    + **Bảo toàn dải màu Gradient đặc trưng của từng loại đòn đánh** (Normal, Charge, Counter, Skill E, Skill Q, Skill R).
    + Tự động kích hoạt icon `CritDmg.png` nằm bên trái con số, nhuộm màu (Color tint) đồng bộ theo màu đòn đánh và đồng bộ làm mờ Alpha fade-out.
  - **Đồng Bộ Giao Diện:** Cập nhật `ItemDetailPopupUI.cs`, `BlacksmithUIController.cs` và `PlayerStatsPanelUI.cs` hiển thị trực quan các chỉ số mở rộng (đồng bộ Base Crit Rate 10%).

- [x] **RPG-11: Hệ Thống Dòng Chỉ Số Động Ngẫu Nhiên (Procedural Affixes) & 10 Phù Phép Thức Tỉnh (Enchantment System +1/+3/+5)**
  - **Dữ Liệu Động Cho Từng Trang Bị (`EquipmentAffixData.cs`):**
    + Trang bị trong túi đồ và trên người không còn cố định mà sở hữu thực thể dữ liệu riêng (`InventorySlot.AffixData`).
    + Roll dòng chính ngẫu nhiên (`rolledAttack`, `rolledDefense`, `rolledHealth`) dao động theo Rarity ($\pm 8\%\sim 25\%$).
    + Roll dòng phụ động (`SubStatEntry`): Common (0-1 dòng), Uncommon (1-2 dòng), Rare (2 dòng), Epic (3 dòng), Legendary (4 dòng) từ bộ 11 thuộc tính chiến đấu.
  - **Cân Bằng Chỉ Số Substats, Chuẩn Hóa Pool & Bốc Thăm Theo Trọng Số (Weighted Procedural Affixes):**
    + **Chuẩn hóa Substats Pool cho Kiếm (10 chỉ số):** Bổ sung `DefenseBonus`, `HealthBonus`, `MaxStamina` vào `WeaponSubStatPool` kết hợp với `CritRate`, `CritDamage`, `Lifesteal`, `AttackBonus`, `SpiritGainBonus`, `StaminaCostReduction`, `SpiritCostReduction`. Giúp tạo ra độ biến thiên đa dạng: nếu kiếm roll trúng dòng tank/thể lực thì sát thương yếu -> "Đồ dỏm" đem bán Shop lấy Vàng; roll trúng Crit/ATK -> "God Roll".
    + **Chuẩn hóa Substats Pool cho Giáp (8 chỉ số):** Loại bỏ `Lifesteal` khỏi `ArmorSubStatPool` để bảo toàn bản sắc phòng hộ thuần túy; giữ lại `CritRate`, `CritDamage`, `MoveSpeedBonus`, `MaxStamina`, `StaminaCostReduction`, `SpiritCostReduction`, `DefenseBonus`, `HealthBonus`.
    + **Thuật toán Bốc Thăm Theo Trọng Số (Weighted Random Roll without Replacement):**
      * Tier S (God Stats - `CritRate`, `CritDamage`, `Lifesteal`): Trọng số **10** (Hiếm ~10-12%, kích hoạt cảm giác hưng phấn khi nhặt được).
      * Tier A (Offensive / Mobility - `AttackBonus`, `MoveSpeedBonus`): Trọng số **20** (Khá).
      * Tier B (Utility - `SpiritGainBonus`, `SpiritCostReduction`, `StaminaCostReduction`, `MaxStamina`): Trọng số **25** (Trung bình).
      * Tier C (Defensive / Tank Filler - `HealthBonus`, `DefenseBonus`, `MaxStamina` trên Kiếm): Trọng số **40 - 45** (Phổ biến ~40-45%, tạo nguồn trang bị rác cân bằng kinh tế Shop).
    + **Xóa Bỏ Hoàn Toàn Chỉ Số Tĩnh Ẩn Gốc (Pure Procedural Equips):** Dọn sạch toàn bộ các trường `bonusCritRate`, `bonusCritDamage`, `bonusLifesteal`, `bonusHealth`, `bonusDefense`, `bonusStamina` trên toàn bộ 20 Kiếm và 8 Giáp trong `Assets/ScriptableObjects/Items/`. Trang bị chỉ sở hữu duy nhất Base Stat chính (Kiếm: Attack; Giáp: Defense / Health). Toàn bộ dòng phụ và phù phép 100% đến từ Procedural Roll.
    + **Đồng Bộ Giao Diện (`ItemDetailPopupUI.cs` & `BlacksmithUIController.cs`):** Loại bỏ hoàn toàn logic chèn thêm các trường static bonus cũ vào danh sách SubStats, đảm bảo dòng phụ hiển thị 100% đồng nhất từ `affix.subStats`.
    + Cân chỉnh biên độ Roll Substat theo Phẩm cấp:
      * `CritRate`: Common $2.0\% \sim 3.5\% \to$ Legendary $4.5\% \sim 7.5\%$ (kết hợp Lò rèn +5 đạt tới ~8.6%/món).
      * `CritDamage`: Common $10.0\% \sim 18.0\% \to$ Legendary $20.0\% \sim 35.0\%$ (kết hợp Lò rèn +5 đạt tới ~40%/món).
    + Đường cong tiến trình bạo kích (Crit Progression Curve): Khởi đầu 10% $\to$ Giữa game (Rare +3) ~20-25% $\to$ Cuối game (Legendary +5) ~30-45% bạo kích. Đòn Counter Attack đạt tới 50-60% bạo kích.
  - **Hệ Thống Phù Phép Thức Tỉnh Tại Mốc +1, +3, +5 (`EquipmentAffixGenerator.cs`):**
    + Số lượng ô phù phép theo Rarity: Common/Uncommon (1 slot tại +1), Rare (2 slots tại +1, +3), Epic/Legendary (3 slots tại +1, +3, +5).
    + **Bộ 10 Phù Phép Thần Binh Tích Hợp Toàn Diện Chiến Đấu:**
      1. `BleedingCrit` (Xuất Huyết Bạo Kích): Đòn bạo kích gây chảy máu rút thêm 30% sát thương qua 3 giây.
      2. `SkillECostReduction` (Tật Phong Trảm): Giảm thêm 30% Spirit riêng cho Kiếm Khí E.
      3. `SkillQCostReduction` (Cuồng Lôi Bão): Giảm thêm 30% Spirit riêng cho Lốc Xoáy Q.
      4. `SkillRCostReduction` (Diệt Thế Thần Uy): Giảm thêm 25% Spirit riêng cho Trảm Kích R.
      5. `LowHealthBloodthirst` (Khát Máu Cuồng Nộ): Tăng thêm +8% Hút Máu khi HP dưới 50%.
      6. `TitanCharge` (Kình Lực Titan): Đòn gồng Charge Attack tăng thêm +25% Sát thương.
      7. `ParryStaminaRestore` (Bất Động Như Sơn): Phản đòn Parry thành công hồi ngay 25 Thể Lực.
      8. `SprintWind` (Phong Hành Bộ): Sau khi Lướt/Lăn né tăng 20% Tốc độ di chuyển trong 2.5 giây.
      9. `CritFrenzy` (Cuồng Trảm): Đòn bạo kích tăng 15% Tốc đánh trong 3.5 giây.
      10. `SoulSiphon` (Thu Hồn Quyết): Tiêu diệt kẻ địch hồi phục ngay 15 Spirit và 15 HP.
  - **Tích Hợp Chiến Đấu & Hiệu Ứng Trạng Thái:**
    + `Health.cs`: Bổ sung cơ chế `ApplyBleed` (DoT damage ticks) và kích hoạt `SoulSiphon` khi Player kết liễu quái/boss.
    + `PlayerController.cs`: Bổ sung động cơ `TriggerTemporarySpeedBoost` phục vụ `SprintWind` và `CritFrenzy`.
    + `PlayerStats.cs`: Tự động nhận diện phù phép giảm Spirit cho từng kỹ năng riêng biệt.
    + `WeaponHitbox.cs`, `ProjectileSlash.cs`, `AoeSpell.cs`, `PlayerCombat.cs`: Kích hoạt Bleed, Frenzy, Titan Charge, Bloodthirst theo thời gian thực.
  - **Đồng Bộ Nguồn Thu Thập & Lò Rèn:**
    + `WorldItemPickup.cs` & `LootDropper.cs`: Bảo lưu cấp cường hóa và dòng ngẫu nhiên khi vứt ra đất hoặc quái rơi đồ.
    + `ShopUIController.cs`: Tự động roll thuộc tính ngẫu nhiên khi mua trang bị tại Cửa hàng.
    + `BlacksmithUIController.cs`: Nâng cấp bảo lưu dòng phụ, tự động kích hoạt thức tỉnh phù phép khi đạt mốc +1, +3, +5.
    + `ItemDetailPopupUI.cs`: Hiển thị phân khu Dòng Phụ và Phù Phép trực quan với mã màu tím huyền thoại (`#E040FB`), hiển thị rõ trạng thái Thức tỉnh / Khóa mốc cấp độ.
  - **Giao Diện Bảng Chỉ Số Nhân Vật Hold-To-Peek (`PlayerStatsPanelUI.cs` - Mục 1):**
    + Triển khai cơ chế Đè Chuột Soi Nhanh (Hold-to-Peek) qua `IPointerDownHandler`, `IPointerUpHandler`, `IPointerExitHandler`:
      * Mặc định: Hiển thị `MainStats` (7 chỉ số: Attack, Defense, Max Health, Stamina, Crit Rate, Crit DMG, Lifesteal).
      * Nhấp giữ chuột trên StatsPanel: Tự động chuyển sang `EffectStats` (4 chỉ số phụ trợ: Move Speed, Spirit Gain, Spirit Reduce, Stamina Reduce).
      * Nhả chuột hoặc rời con trỏ: Tự động trả về `MainStats`.
    + Đồng bộ gợi ý trực quan bằng tiếng Anh (`HintText`): Chuyển đổi linh hoạt giữa `[Hold to show effect stats]` và `[Release to return]`.
    + Tự động dò tìm (Auto-Resolve) liên kết 100% Text `Value` của cả 2 bảng `MainStats` và `EffectStats` trong hierarchy.
  - **Khung Chi Tiết Vật Phẩm Động & Dynamic Sizing (`ItemDetailPopupUI.cs` & Prefab - Mục 2 - HOÀN THÀNH):**
    + Chuyển đổi toàn diện sang Prefab dùng chung cho **Túi đồ (Inventory)**, **Cửa hàng (Shop)** và **Lò rèn (Blacksmith)**.
    + **Cụm Cấp Cường Hóa (`UpgradeLevel`):** Hiển thị nhãn cấp độ ở góc trên bên phải header (`+1`, `+3`, `+5`), tự động ẩn khi cấp độ bằng 0.
    + **Phân Tách Rõ Ràng MainStats & SubStats:**
      * `MainStats`: Chỉ số chính duy nhất nổi bật dành riêng cho Trang bị (Vũ khí: `Attack Damage`; Giáp: `Defense` hoặc `Max Health`). Đối với Vật phẩm tiêu hao / Dược liệu / Nguyên liệu: Để trống dòng MainStats, đưa toàn bộ công dụng, thời lượng, hiệu ứng và số lượng tối đa (`Max Stack`) xuống `SubStatsLayout`.
      * `SubStatsLayout`: `VerticalLayoutGroup` hiển thị từ 0 đến 4 dòng chỉ số phụ (Trang bị: `EquipmentAffixData.subStats`; Nhu yếu phẩm/Nguyên liệu: HP Recovery, Defense/Attack/Stamina Boost, Duration, Usage, Target, Upgrade Range, Max Stack). Tự động co dãn chiều cao popup linh hoạt (`Dynamic Height Scaling`) theo số lượng dòng thực tế, đồng bộ hoàn hảo với chuẩn ShopUI.
    + **Phân Khu Phù Phép Thức Tỉnh (`ItemEnchantment`):**
      * `EnchantmentLayout`: `VerticalLayoutGroup` hiển thị từ 0 đến 3 dòng phù phép.
      * Mỗi dòng gồm 2 icon trạng thái: `IconActive` (ngôi sao/ấn ký sáng khi đạt mốc level) và `IconUnactive` (sao tối/xám khi chưa đạt mốc level), cùng text tên phù phép và mốc kích hoạt.
    + **Tooltip Giải Thích Phù Phép Động (`EnchantHint`):**
      * Tích hợp `CanvasGroup` với `blocksRaycasts = false`, loại bỏ hoàn toàn lỗi flicker chớp giật khi hover chuột.
      * Bắt sự kiện hover chuột trên từng dòng `Enchant` qua `EnchantRowHoverTrigger`.
      * Khắc phục triệt để lỗi không hiện trong InventoryUI do override `m_IsActive: 0` trong `Canvas.prefab` bằng lệnh tự động `SetActive(true)` và `SetAsLastSibling()` khi hover.
      * Tự động co dãn linh hoạt chiều rộng theo độ dài text tooltip (`preferredWidth`).
      * Định dạng ngắn gọn chuẩn: `"Tên: Mô tả"` (bỏ hẳn tiền tố cấp độ và điều kiện mốc).
      * Vị trí linh hoạt theo dòng hover: Góc trái trên (`pivot = (0, 1)`) của hint bám theo vị trí chuột và cao độ Y của dòng đang hover, kèm thuật toán clamp biên an toàn 4 cạnh trong popup.
    + **Thu Gọn & Định Vị Màn Hình Thông Minh (Smart Viewport Clamping & Dynamic Height):**
      * Đối với vật phẩm thường (Consumable / Material / Currency): Tắt hoàn toàn `ItemEnchantment` và `SubStatsLayout`, co gọn chiều cao popup xuống ~460px.
      * Đối với trang bị: Tự động tính toán chiều cao nội dung theo số lượng SubStats (0..4) và Enchantments (0..3), đẩy các nút hành động và mô tả ở nửa dưới bám sát lên trên, triệt tiêu mọi khoảng trống thừa.
      * **Thuật toán định vị 3 trường hợp thông minh (`CalculatePositionNearSlot`):**
        - Ô ở hàng trên: Mở từ trên xuống dưới (`pivotY = 1.0f`).
        - Ô ở hàng dưới: Mở từ dưới lên trên (`pivotY = 0.0f`).
        - Ô ở hàng giữa (hoặc popup dài): Căn giữa theo ô (`pivotY = 0.5f`) và clamp chặt chẽ trong khoảng an toàn của màn hình, triệt tiêu hoàn toàn tình trạng bị lẹm viền trên/dưới.
      * Toàn bộ văn bản hiển thị chuẩn 100% tiếng Anh.
  - **Giao Diện Lò Rèn Before / After Windows, Chế Tạo Forge & Hiệu Ứng Thức Tỉnh (`BlacksmithUIController.cs` - Mục 3 - HOÀN THÀNH):**
    + **Đồng Bộ Cấu Trúc Before / After Giống ItemDetails:**
      * Cả 2 cửa sổ `BeforeWindow` (hiện trạng) và `AfterWindow` (xem trước mốc kế tiếp) đều được trang bị cấu trúc hiển thị hoàn chỉnh: `MainStats` (Attack / Defense / Max Health), `SubStatsLayout` (0-4 dòng chỉ số phụ kèm hiệu số `+...` xanh lá), và `ItemEnchantment` (0-3 dòng phù phép thức tỉnh).
      * Khắc phục triệt để lỗi 4 dòng SubStats bị kẹt nhãn mẫu "CRIT RATE" bằng cơ chế Resolve linh hoạt `t.Find("Text") ?? t.GetComponent<TextMeshProUGUI>()`.
      * **Trạng Thái Tối Đa (Max Level +5):**
        - Cửa sổ `AfterWindow` giữ nguyên định dạng tên trang bị theo Gradient Rarity (không bị ghi đè "MAX LEVEL").
        - Nhãn cấp độ hiển thị chữ `<color=#FFD700>MAX</color>` gọn gàng không bị rớt dòng.
        - `MainStats`, `SubStats` (4 dòng kèm giá trị max) và `Enchantments` (3 dòng tím `#E040FB` kèm 3 icon sao sáng) đồng bộ 100% y hệt bên `BeforeWindow`.
        - Phía dưới hiển thị nhãn `"Materials Needed"` như bình thường và container nguyên liệu để trống.
    + **Cửa Sổ Chế Tạo Thần Binh (Forge Window Preview):**
      * Khi chọn bất kỳ công thức rèn nào từ danh sách bên phải, cửa sổ `ItemForgeWindow` bên trái tự động hiển thị gợi ý thông số có thể sinh ra:
        - Vũ khí: Dòng chính `Attack` với khoảng biến thiên `x - y` chuẩn xác theo Rarity (Common $\pm 8\%$, Uncommon $\pm 12\%$, Rare $\pm 16\%$, Epic $\pm 20\%$, Legendary $\pm 25\%$).
        - Giáp: Dòng chính `DEF / HP` (hoặc riêng lẻ `Defense` / `Max Health`) với khoảng biến thiên `x-y / x-y`.
        - Dòng phụ: Hiển thị đúng số dòng phụ có thể xuất hiện theo Rarity (Common: 1, Uncommon/Rare: 2, Epic: 3, Legendary: 4) với nhãn `"Substat 1"`, `"Substat 2"`... và giá trị `"<color=#90A4AE>Random</color>"`.
        - Phù phép thức tỉnh: Hiển thị đúng số ô thức tỉnh theo Rarity (Uncommon: 1 ô mốc `+1`; Rare: 2 ô mốc `+1, +3`; Epic/Legendary: 3 ô mốc `+1, +3, +5`) với icon sao xám và nhãn `"[+N] Random Enchantment"`.
        - Đưa `EnchantHint` làm con trực tiếp của `blacksmithPanel` để chia sẻ dùng chung và hỗ trợ hover tooltip đầy đủ cho cả tab Nâng cấp lẫn tab Rèn.
    + **Dự Báo & Trực Quan Hóa Mốc Thức Tỉnh (Awakening Milestone Preview):**
      * Ở cột `AfterWindow`: Dòng phù phép sắp thức tỉnh trong lần nâng cấp này (ví dụ cấp hiện tại là +0 đập lên +1, hoặc +2 lên +3, +4 lên +5) chuyển sang màu vàng kim nổi bật kèm nhãn `<color=#00FFAA>[AWAKEN!]</color>` và tự động thắp sáng ngôi sao `IconActive`.
      * Ở cột `BeforeWindow`: Hiển thị rõ trạng thái thức tỉnh thực tế (`[+1] Tên Phù Phép` màu tím huyền thoại `#E040FB`) hoặc chưa thức tỉnh (màu xám kèm nhãn `(Locked)`).
    + **Hoạt Ảnh Thức Tỉnh Phù Phép (Awaken Flash Animation & Game Feel):**
      * Khi người chơi nhấn nút UPGRADE thành công và đạt mốc thức tỉnh (+1, +3, +5): Dòng phù phép vừa thức tỉnh trong `BeforeWindow` lập tức bung nở hiệu ứng `Punch Scale 1.35x` và nhấp nháy ánh hào quang màu vàng - tím rực rỡ trong 0.5s.
      * Đồng thời kích hoạt hiệu ứng rung chấn nhẹ (Punch Scale 1.1x) cho toàn bộ khung cửa sổ nâng cấp.
    + **Tooltip Giải Thích Phù Phép (`EnchantHint`) Tại Lò Rèn:**
      * Di chuột hover vào bất kỳ dòng phù phép nào ở cả 2 cột Before và After đều lập tức kích hoạt tooltip `EnchantHint` với định dạng chuẩn `"Tên: Mô tả"` bằng tiếng Anh.
      * Tọa độ Y khớp chuẩn xác với dòng đang hover; Tọa độ X bám theo chuột và tự động clamp trong giới hạn an toàn của bảng nâng cấp.
      * Cơ chế tự động khởi tạo / nhân bản (Auto-Resolve / Clone): Tự động phát hiện `EnchantHint` trong scene hoặc tự clone từ `ItemDetailPopup`, bảo đảm hoạt động ngay 100% không lo thiếu reference.
      * Có cơ chế fallback về text cũ nếu scene chưa có đầy đủ element mới, bảo đảm tuyệt đối không gây lỗi null exception.
  - **Thanh Buff HUD & Cơ Chế Tốc Đánh Frenzy (`PlayerBuffHUD.cs` - Mục 4 - HOÀN THÀNH):**
    + **Chuyển đổi `CritFrenzy` sang Tốc Đánh (Attack Speed):**
      * Cập nhật `EquipmentAffixData.cs` và `EquipmentAffixGenerator.cs`: Chém bạo kích tăng **+15% Tốc Đánh** trong 3.5s (thay vì tốc chạy, loại bỏ 100% trùng lặp với `SprintWind`).
      * `PlayerCombat.cs`: Bổ sung `TriggerAttackSpeedBoost(15f, 3.5f)`, tự động nhân hệ số tốc độ Animator (`animator.speed = 1.15f`) cho toàn bộ chuỗi chém combo 1-2-3 và Charge Attack.
      * `WeaponHitbox.cs`: Kích hoạt tăng tốc đánh cho PlayerCombat ngay khi tung cú chém Crit có phù phép.
    + **Hệ Thống Buff Phòng Thủ Tạm Thời (`Health.cs` & `InventoryManager.cs`):**
      * `Health.cs`: Tích hợp `TriggerTemporaryDefenseBoost(15f, 30f)`, cộng dồn vào `TotalDefense` và đếm ngược an toàn trong `Update()`.
      * `InventoryManager.cs`: Kích hoạt buff Da Sắt (`IronSkin`) khi sử dụng vật phẩm `potion_ironbark_brew` (+15 DEF trong 30 giây).
    + **Thanh Buff HUD Động (`PlayerBuffHUD.cs` & `Canvas.prefab`):**
      * Quản lý `EffectBar` (sử dụng `HorizontalLayoutGroup` tự động dồn hàng sang trái khi bật/tắt buff):
        - `SpeedEffect` (`SprintWind`): Đếm ngược 2.5s, Fill Amount quét từ $1.0 \to 0.0$.
        - `AttackEffect` (`CritFrenzy`): Đếm ngược 3.5s, Fill Amount quét từ $1.0 \to 0.0$.
        - `DefEffect` (`IronSkin`): Đếm ngược 30s, Fill Amount quét từ $1.0 \to 0.0$.
        - `LifeStealEffect` (`LowHealthBloodthirst`): Tự động bật khi mang phù phép và máu $\le 50\%$ HP, Fill giữ 1.0 kèm hiệu ứng nhịp đập tim (Heartbeat Pulse Scale $1.0 \leftrightarrow 1.18$).
      * Mặc định ẩn toàn bộ 4 icon khi bắt đầu game, chỉ kích hoạt khi có hiệu ứng.
      * Tích hợp tự phục hồi Runtime Auto-wire trong `PlayerHUD.cs`.
  - **Trạng Thái Xuất Huyết & Game Feel Combat (Bleed System & Feedback - Mục 5 - HOÀN THÀNH):**
    + `Health.cs`: Tích hợp Event-driven `onBleedStateChanged`, tự động nạp `BleedVFX.prefab` từ Resources. Nhịp rút máu DoT chuẩn xác (3 nhịp trong 3 giây), mỗi nhịp vừa trừ máu vừa spawn `BleedVFX` tứa máu tại thân mục tiêu. Chống trùng lặp Coroutine khi bị chém đè Crit liên tục và tự động ngắt/dọn dẹp khi quái chết.
    + `EnemyHealthBarUI.cs`: Tự động tìm kiếm `BleedIcon` (size 30x30, Y=33 trên đầu quái), lắng nghe `onBleedStateChanged` để bật/tắt đồng bộ, tích hợp hiệu ứng nhịp đập tim (Heartbeat Pulse Scale $1.0 \to 1.35 \to 1.0$) sống động khi quái bị chảy máu.
    + `BossHUDController.cs`: Tự động tìm `BleedIcon` trên thanh máu Boss (`BossHP`), liên kết với `targetBossHealth` bật/tắt và chạy nhịp đập tim đồng bộ khi Boss bị trúng phù phép `BleedingCrit`.
    + `DamageNumberManager.cs` & `DamageNumberItem.cs`: Bổ sung kiểu sát thương `DamageNumberType.Bleed`, nạp preset Gradient Đỏ Huyết Sẫm (`Damage_Bleed.asset`), giảm nhẹ lực búng nảy vồng cung, tự động hiển thị Sprite giọt máu `BloodDrop.png` bên cạnh con số sát thương và đồng bộ mờ dần Alpha.

- [x] **RPG-12: Hệ Thống Cân Bằng Độ Khó Hầm Ngục & Cấp Độ Theo Tầng (Dungeon Floor Difficulty & Level Scaling)**
  - **Chuẩn Hóa Đường Cong Tiến Trình Người Chơi (`PlayerProgression.cs`):**
    + Công thức luỹ thừa mượt mà: $\text{ExpCần} = 150 \times \text{Level}^{1.07}$.
    + Tăng trưởng gần như tuyến tính (~180-198 EXP/cấp), triệt tiêu hoàn toàn sự bùng nổ vô lý ở cấp cao (Cấp 50 cần ~9,567 EXP thay vì 20,000+ EXP).
    + Chi phí tẩy điểm tiềm năng nâng lên `resetCostGold = 1000` (cân bằng kinh tế, tạo sức nặng cho việc đổi hướng xây dựng nhân vật).
  - **Module Điều Phối Thang Đo Độ Khó Hầm Ngục (`DungeonDifficultyScaler.cs`):**
    + Tự động đồng bộ với `GameManager.Instance.CurrentFloor`.
    + **Máu quái thường (HP):** Tăng $+28\%$ mỗi tầng: $\text{BaseHP} \times [1 + 0.28(F - 1)]$, bắt kịp tốc độ tăng tiến sát thương vũ khí và cường hóa Lò rèn (+1 đến +5) của Player.
    + **Sát thương quái thường (ATK):** Tăng $+12\%$ mỗi tầng: $\text{BaseATK} \times [1 + 0.12(F - 1)]$, tăng thận trọng giữ chuẩn Souls-like, chống one-shot Player.
    + **Giáp quái thường (DEF):** Tăng $+2\text{ DEF}$ mỗi tầng: $\text{BaseDEF} + 2(F - 1)$.
    + **EXP quái thường:** Tăng tuyến tính phẳng $+2\text{ EXP}$ mỗi tầng: $\text{BaseEXP} + 2(F - 1)$, khớp chuẩn với đường cong 1.07 của Player.
  - **Cơ Chế Quái Tinh Nhuệ (Elite / Champion Monsters):**
    + Xuất hiện ngẫu nhiên từ Tầng 2 trở đi với tỷ lệ $12\% \sim 25\%$: $\text{GetEliteChance}(F)$.
    + Kích thước scale $\times 1.3$, đồng bộ NavMeshAgent (radius, height), tầm đánh AI và Poise $\times 1.5$ (Super Armor), Máu $\times 1.5$, Sát thương $\times 1.25$, EXP $\times 2.0$.
    + Viền thanh máu đổi sang Hoàng Kim (`eliteBorderColor`), thanh máu đỏ cam rực rỡ (`eliteFillColor`), tự động nạp prefab `EnemyHealthBar_Elite` nếu có, và hào quang sáng vàng quanh chân (`EliteAuraLight`).
    + Tích hợp `LootDropper.SetEliteDrop(true)`: Rơi chắc chắn Tiền Vàng nhân đôi ($\times 2.0$) và tăng $50\%$ tỷ lệ rơi nguyên liệu/đá quý.
  - **Cân Bằng Chỉ Số & Bổ Sung Phần Thưởng EXP Cho Cặp Trùm (Dual Boss Encounters):**
    + Khắc phục triệt để lỗ hổng Boss cho 0 EXP: Bổ sung `bossExpReward = 350` (Tầng 1) và tăng $+100\text{ EXP}$ mỗi tầng sâu hơn: $350 + 100(F - 1)$.
    + Khi Boss Ice Golem hoặc Red Ignis ngã gục (`Die()`), tự động thưởng EXP cho Player qua `PlayerProgression.Instance.GainExp(scaledBossExp)`.
    + Scale Máu Boss theo tầng: $\text{BaseBossHP} \times [1 + 0.32(F - 1)]$ (Tầng 1: 1500 HP $\to$ Tầng 2: 1980 HP $\to$ Tầng 5: 3420 HP).
    + Scale Giáp Boss: $+3\text{ DEF}$ mỗi tầng; Scale toàn bộ sát thương các chiêu thức của Boss $+14\%$ mỗi tầng.
    + `BossVictoryDirector.cs`: Lắng nghe đồng bộ sự kiện tử trận của cả `IceGolemController` và `RedIgnisController`.

- [x] **RPG-14: Hệ Thống Trang Sức (Accessories) Đa Dạng Hóa Trang Bị & 2 Ô Trang Bị Phụ Trợ (Dual Accessory Slots)**
  - [x] **Bước 1: Core Logic, Procedural Affix, Dual Slot Inventory & UI Bindings (HOÀN THÀNH):**
    + `ItemEnums.cs`: Bổ sung `ItemType.Accessory = 6` với giá trị int tường minh bảo toàn cấu trúc tuần tự hóa asset cũ.
    + `ItemData.cs`: Mở rộng thuộc tính `IsEquipment` bao gồm `Accessory`, ràng buộc `maxStack = 1` qua `OnValidate()`.
    + `EquipmentAffixData.cs`: Tích hợp thuộc tính chính linh hoạt `mainStatType` và `rolledMainStat`, phương thức tính toán `GetMainStatValue(upgradeLevel)` tăng tiến theo cấp cường hóa Lò rèn (+1 đến +5).
    + `EquipmentAffixGenerator.cs`: Tạo `AccessorySubStatPool` (11 chỉ số), cơ chế bốc thăm trọng số, tự động trích xuất thuộc tính chính qua `GetAccessoryPrimaryStatInfo(ItemData)` với biên độ roll $\pm 8\%\sim 25\%$, loại trừ thuộc tính chính khỏi pool substats, và kích hoạt 10 mốc phù phép thức tỉnh.
    + `InventoryManager.cs`: Thiết lập 2 ô trang sức song song (`equippedAccessory1`, `equippedAccessory2`), tự động trang bị vào ô trống hoặc thay thế ô ưu tiên, cập nhật tất cả 11 hàm tính toán tổng chỉ số nhân vật (`GetTotal...Bonus`), kiểm tra phù phép trên cả 2 trang sức (`HasEnchantment`), và nâng cấp Lò rèn (`UpgradeEquipped`).
    + `EquipmentSlotUI.cs`: Mở rộng chỉ mục `slotIndex` (0 và 1), cơ chế `AutoFindReferences` tự động nhận diện `AccessorySlot` (slot 0) và `AccessorySlot2` (slot 1), tự động kích hoạt badge cường hóa.
    + `InventoryUIController.cs` & `InventoryDragDropController.cs`: Nối dây 2 ô trang sức, hỗ trợ đầy đủ Click xem chi tiết, Right-click tháo/mặc nhanh, Kéo thả (Drag & Drop) 2 chiều giữa túi và ô trang bị, phân loại trang sức vào danh mục Tab Armor.
    + `ItemDetailPopupUI.cs`: Hiển thị dòng chính linh hoạt của Trang sức trên MainStats, nút Equip/Unequip với `slotIndex`, tên phân loại `"Accessory"`.
    + `BlacksmithUIController.cs` & `ShopUIController.cs`: Hỗ trợ nạp trang sức vào đe rèn cường hóa (+1..+5), hiển thị xem trước Before/After, mua/bán tại Cửa hàng (tự động roll Affix khi mua).
    + `LootDropper.cs`, `WorldItemPickup.cs` & `AdminCheatUI.cs`: Tự động sinh Procedural Affix khi trang sức rơi từ quái/rương hoặc vứt ra đất; hỗ trợ subtitle và lọc thẻ trong Creative Admin.
  - [x] **Bước 2: Tạo Bộ 11 ScriptableObject Trang Sức (Accessories) (HOÀN THÀNH):**
    + Cấu hình và khởi tạo thành công trọn bộ 11 `.asset` Trang Sức chuẩn hóa tại `Assets/ScriptableObjects/Items/`:
      1. `Item_Acc_Copper_Band` (Common, +12 Max Stamina, giá 20 Gold)
      2. `Item_Acc_Iron_Will` (Common, +4 Defense, giá 35 Gold)
      3. `Item_Acc_Windrunner` (Uncommon, +5% Movement Speed, giá 70 Gold)
      4. `Item_Acc_Quartz_Pendant` (Uncommon, -8% Stamina Cost, giá 80 Gold)
      5. `Item_Acc_Warrior_Crest` (Uncommon, +40 Max Health, giá 90 Gold)
      6. `Item_Acc_Arcane_Ring` (Rare, -10% Spirit Cost, giá 160 Gold)
      7. `Item_Acc_Berserker_Ring` (Rare, +4% Critical Rate, giá 180 Gold)
      8. `Item_Acc_Bloodstone_Choker` (Rare, +2.5% Lifesteal, giá 210 Gold)
      9. `Item_Acc_Frost_Monarch` (Epic, +15% Spirit Gain, giá 325 Gold)
      10. `Item_Acc_Crimson_Dragon_Heart` (Legendary, +12 Attack Damage, giá 550 Gold)
      11. `Item_Acc_Void_Eye_Pendant` (Legendary, +25% Critical Damage, giá 675 Gold)
    + Cập nhật `ItemDatabaseGenerator.cs`: Hỗ trợ tìm kiếm Sprite đệ quy qua các thư mục con `Accessories/`, `Armors/`, `Swords/`, `Potions/`, `Materials/`.
  - [x] **Bước 3: Phân Bổ Vào Hệ Thống Kinh Tế & Thu Thập (Shop, Drop Tables, Crafting) (HOÀN THÀNH):**
    + **Cửa Hàng Haven (`EquipmentShopData.asset` & `ShopSetupEditor.cs`):** Tinh chỉnh chỉ bán 3 Trang Sức cơ bản (Copper Band 40G, Iron Will 70G, Windrunner 140G), toàn bộ trang sức bậc cao đưa vào Rương Dungeon và Lò Rèn.
    + **Ma Trận Rơi Đồ Hầm Ngục (`LootTableSetupEditor.cs` & 7 Prefabs):** Đã nâng cấp toàn diện sang hệ thống phân tầng Floor-Based Loot.
    + **Công Thức Rèn Tại Lò Rèn Haven (`CraftingRecipe`):** Bổ sung trọn bộ 6 công thức chế tạo Trang Sức tại `Assets/ScriptableObjects/Crafting/` (Warrior Crest, Berserker Ring, Bloodstone Choker, Frost Monarch, Crimson Dragon Heart, Void Eye Pendant).

- [x] **RPG-15: Hệ Thống Phân Tầng Chiến Lợi Phẩm (Floor-Based Tiered Loot) & Tái Cấu Trúc Dòng Chính Trang Sức (HOÀN THÀNH):**
  - **Dòng chính Trang Sức Random Theo Pool Phân Cấp (`EquipmentAffixGenerator.cs`):**
    + Thay thế giá trị tĩnh bằng Pool dòng chính phân cấp:
      * *Common:* Sinh tồn cơ bản (`MaxStamina`, `DefenseBonus`, `HealthBonus`).
      * *Uncommon:* Thêm cơ động & thể lực (`MoveSpeedBonus`, `StaminaCostReduction`, `AttackBonus`).
      * *Rare+ / Epic / Legendary:* Mở rộng toàn bộ 11 chỉ số thuộc tính chiến đấu.
    + Bảng giá trị cơ sở (`GetAccessoryBaseStatValue`) tăng tiến theo phẩm cấp (Stamina 15 $\to$ 60, CritRate 4% $\to$ 8.5%, CritDamage 16% $\to$ 38%, Lifesteal 2.5% $\to$ 6.0%) kết hợp biến thiên ngẫu nhiên `mainVariance` ($\pm 8\% \sim 25\%$).
    + Tự động loại trừ dòng chính đã roll khỏi Pool Dòng Phụ (Substats), triệt tiêu 100% trùng lặp chỉ số.
    + **Chuẩn Hóa Hiển Thị Xem Trước (Preview UI):** Khi xem trước Trang Sức chưa sở hữu (tại Shop, Lò Rèn Tab Rèn, Popup hoặc Admin Creative), dòng chính hiển thị cố định nhãn Main Stat: <color=#90A4AE>Random</color> đồng bộ với Substats, triệt tiêu hiện tượng nhảy số ngẫu nhiên mỗi lần bấm chuột và xóa bỏ hành vi canh 're-roll ảo'.
  - **Cơ Chế Phân Tầng Chiến Lợi Phẩm Theo Tầng (`LootData.cs` & `LootDropper.cs`):**
    + `LootEntry`: Bổ sung `minFloor` (mặc định 1) và `maxFloor` (mặc định 999).
    + `LootDropper.DropLoot()`: Nhận diện thời gian thực `GameManager.Instance.CurrentFloor`, lọc bỏ các mục không thuộc tầng hiện tại, tăng nhẹ lượng Vàng rơi $+20\%$ mỗi tầng từ Tầng 2.
    + **Quái thường Tầng 1:** Loại bỏ hoàn toàn việc rơi Gear trực tiếp; chỉ rơi Vàng, Nguyên liệu quái, Đá cường hóa, Bình thuốc và Monster Gem (6-12%).
    + **Quái Tinh Nhuệ (Elite Monsters Tầng 2+):** Bổ sung `eliteGearPool` với tỷ lệ rơi $25\%$ đồ Uncommon/Rare khi bị tiêu diệt.
  - **Tái Cấu Trúc Ma Trận Rơi Đồ Rương Báu & Rương Boss Bục Đá 12m (`LootTableSetupEditor.cs`):**
    + *Rương Thường:* Tầng 1 rơi đồ Uncommon (25%), Trang sức Common/Uncommon (15%); Tầng 2+ rơi đồ Rare (35%), Trang sức Rare (20%).
    * *Rương Hiếm:* Tầng 1 rơi vũ khí Rare (40%), giáp Rare (25%), trang sức Rare (20%); Tầng 2+ rơi đồ Epic (15%), trang sức Epic (30%).
    * *Rương Boss Bục Đá 12m:*
      - **Tầng 1:** $50\%$ rơi Gear Rare, **$15\%$ rơi Gear Epic (chuẩn jackpot cân bằng)**, $0\%$ rơi Legendary (khóa trang bị endgame ở tầng 1); $50\%$ rơi Trang sức Rare, $15\%$ rơi Trang sức Epic (Frost Monarch).
      - **Tầng 2+:** $60\%$ Rare/Epic, $30\%$ Epic cực phẩm, $10\%$ Legendary, $40\%$ Trang sức Epic/Legendary.
  - **Mở Rộng 4 Công Thức Rèn Trang Sức Tại Lò Rèn Haven (`BlacksmithSetupEditor.cs`):**
    + `recipe_acc_warrior_crest`: 4 Huy Hiệu Chiến Binh + 2 Đá Cường Hóa + 120 Vàng.
    + `recipe_acc_berserker`: 4 Mảnh Xương + 1 Ngọc Quái Vật + 3 Đá Cường Hóa + 220 Vàng.
    + `recipe_acc_bloodstone`: 2 Bụi Ma Pháp + 1 Ngọc Quái Vật + 3 Đá Cường Hóa + 260 Vàng.
    + `recipe_acc_dragon_heart`: 1 Lõi Lửa Flame Core + 2 Huy Hiệu Liệt Hỏa + 1 Tinh Thể Hoàn Mỹ + 650 Vàng.

- [x] **RPG-16: Hệ Thống Cường Hóa Đa Dạng (Dynamic 3D Upgrade Formula) & Định Giá Bán Theo Cấp Đập Đồ (HOÀN THÀNH):**
  - **Công Thức Nâng Cấp Linh Hoạt 3 Chiều (`BlacksmithUpgradeConfig.cs`):**
    + Thay thế công thức hardcode tĩnh bằng thuật toán tính động: $\text{Chi Phí} = f(\text{ItemType}) \times f(\text{Rarity}) \times f(\text{UpgradeLevel})$.
    + **Hệ số theo Loại Trang Bị (ItemType):** Vũ khí (Đá $\times 1.0$, Vàng $\times 1.0$); Giáp (Đá $\times 0.8$, Vàng $\times 0.9$); Trang sức (Đá $\times 0.6$, Vàng $\times 0.7$).
    + **Hệ số theo Độ Hiếm (Rarity):** Common ($\times 1.0$), Uncommon ($\times 1.2$), Rare ($\times 1.5$), Epic ($\times 2.0$), Legendary ($\times 2.8$ Vàng, $\times 2.5$ Đá, $\times 1.5$ Tinh thể).
    + **Nguyên Liệu Đặc Thù Chuẩn Lore Từng Trang Bị (`ResolveSpecialMaterial`):**
      * *Common:* Không yêu cầu nguyên liệu phụ.
      * *Uncommon:* Yêu cầu Mảnh Xương Quái (`mat_bone_fragment`) hoặc Huy Hiệu Chiến Binh (`mat_warrior_insignia`).
      * *Rare:* Yêu cầu Bụi Ma Pháp (`mat_arcane_dust`), Huy Hiệu hoặc Monster Gem (`mat_monster_gem`).
      * *Epic:* Tự động nhận diện hệ nguyên tố của trang bị: Hệ Băng dùng Mảnh Cổ Tự Băng (`mat_boss_ice_rune`); Hệ Lửa dùng Huy Hiệu Liệt Hỏa (`mat_boss_fire_crest`); Hệ Hư Không dùng Tinh Chất Vực Thẳm (`mat_boss_void_essence`); Trang sức dùng Monster Gem.
      * *Legendary:* Cấp +1..+2 dùng nguyên liệu tinh hoa; Cấp +3..+5 bắt buộc dùng **Lõi Boss tối thượng** tương ứng (Trái Tim Băng `mat_boss_ice_core`, Lõi Lửa `mat_boss_fire_core`, Con Mắt Hư Không `mat_boss_void_eye`, hoặc Đại Ma Viên Ngọc `mat_boss_gem`).
  - **Đồng Bộ Giao Diện Lò Rèn Haven (`BlacksmithUIController.cs`):**
    + Tự động hiển thị thẻ nguyên liệu đặc thù thứ 3 trên `upgradeMaterialsContainer` kèm màu Rarity, icon và trạng thái đủ/thiếu $\text{Owned/Needed}$.
    + Kiểm tra điều kiện đủ đồ chặt chẽ qua `CanAffordUpgrade` 4 tiêu chí (Vàng, Đá, Tinh thể, Nguyên liệu đặc thù) và khấu trừ chuẩn xác khi nhấn nút UPGRADE.
  - **Cơ Chế Tăng Giá Bán Trang Bị Đã Cường Hóa (+1 đến +5) (`ItemData.cs`, `ShopUIController.cs`, `ItemDetailPopupUI.cs`):**
    + Phương thức `ItemData.GetSellPrice(upgradeLevel)`: Trang bị đã đập đồ bán lại cho Shop với giá cao vượt trội: $\text{SellPrice} = \text{BaseSell} \times (1 + 0.35 \times \text{Level}) + (\text{Level} \times 25\text{ Gold})$, hoàn vốn và tôn vinh công sức đập đồ của người chơi.
    + `ShopUIController.cs`: Tự động nhận diện `slot.UpgradeLevel` khi bán trang bị từ túi đồ, cộng đủ số Vàng lũy tiến vào túi người chơi.
    + `ItemDetailPopupUI.cs`: Nút bán Shop giữ nguyên chữ `Sell` tinh gọn chuẩn UI không tràn viền nút; giá bán thực nhận lũy tiến được đồng bộ thể hiện ở dòng `Sell Value: X Gold (+N)` trong nội dung chi tiết.

- [x] **RPG-17: Hoàn Thiện & Cân Bằng Toàn Diện Hệ Thống Vật Phẩm Tiêu Hao (Consumables & Potions System) (HOÀN THÀNH):**
  - **Triển Khai Đầy Đủ Hiệu Ứng Toàn Bộ 6 Bình Thuốc (`InventoryManager.cs`, `PlayerCombat.cs`, `PlayerStats.cs`, `PlayerController.cs`):**
    + *Bình Máu Nhỏ (`potion_health_small`):* Tăng lượng hồi phục từ $40 \to 50\text{ HP}$ (tương đương $50\%$ thanh máu gốc 100 HP).
    + *Bình Máu Lớn (`potion_health_large`):* Tăng lượng hồi phục từ $100 \to 120\text{ HP}$ (bảo đảm giá trị sinh tồn giữa các trận chiến khốc liệt).
    + *Thuốc Da Sắt (`potion_ironbark_brew`):* Tăng từ $+15 \to +20\text{ DEF}$ trong thời gian **30 giây** (giảm trực tiếp $\sim 17\% - 25\%$ sát thương nhận vào).
    + *Rượu Cuồng Nộ (`potion_berserker`):* Kích hoạt buff tấn công bộc phát: $+20\text{ Sát Thương Đòn Đánh}$ (Flat Attack) và $+15\%\text{ Tốc Độ Đánh}$ (Attack Speed) trong **25 giây**; hỗ trợ đầy đủ thanh tiến trình thời gian và Icon trên `PlayerBuffHUD.cs`.
    + *Tiên Dược Thể Lực (`potion_stamina_elixir`):* Hồi tức thì **80 Thể Lực** + Kích hoạt buff tăng tốc hồi thể lực **$+50\%$ Stamina Recovery** và **$+15\%$ Tốc Độ Di Chuyển** trong **15 giây**; hỗ trợ hồi sức cấp bách khi né đòn/chém liên hoàn.
    + *Mật Năng Lượng (`potion_spirit_nectar`):* Nạp tức thì **+120 Điểm Tinh Thần** (`GainSpirit(120f)`), đủ tài nguyên để tung ngay 2 lần Kỹ năng Lướt Kiếm (Skill E - 60 Spirit) hoặc 1 lần Trảm Phong (Skill Q - 100 Spirit).
  - **Cơ Chế Bảo Vệ Chống Lãng Phí Tiêu Hao (`ApplyConsumableEffects`):**
    + Tự động kiểm tra điều kiện sinh tồn trước khi sử dụng: chặn uống bình máu khi HP đã đầy $100\%$, chặn dùng Mật Năng Lượng khi Spirit đã đầy max $200/200$, hiển thị thông báo NotiFeed sinh động và hoàn lại vật phẩm.
    + Gom chung logic xử lý giữa `UseItem()` (dùng từ túi đồ) và `UseEquippedUsable()` (dùng từ phím tắt F / Quick Slot) qua phương thức dùng chung `ApplyConsumableEffects()`, triệt tiêu hoàn toàn code trùng lặp.
  - **Đồng Bộ Dữ Liệu ScriptableObject, Tooltip & Giao Diện:**
    + Cập nhật chuẩn xác thông số và văn bản miêu tả lore/chỉ số trong 6 file `.asset` tại `Assets/ScriptableObjects/Items/`.
    + Cập nhật hiển thị tooltip `ItemDetailPopupUI.cs` phản ánh chân thực các chỉ số mở rộng của bình thuốc.

---

## 🚩 GIAI ĐOẠN 4: Điểm Nhấn Đồ Án - Cặp Trùm Souls-like & Trùm Học Máy (Boss ML-Agents)

- [x] **BOSS-01: Hoàn thiện Bộ Kỹ Năng, VFX & Động Cơ Di Chuyển Trùm Ice Golem (`Boss_IceGolem.prefab`)**
  - **Thông số sinh tồn Inspector:** Máu `bossMaxHealth = 1500 HP`, Thanh chịu đòn `maxPoise = 500`, Suy yếu `WeakenIG` 1 lần duy nhất, Phase 2 Cuồng Nộ tại `<= 50% HP` (chao đảo, sóng đẩy văng 5m, gầm thét phun lửa, phóng liên tiếp 3 cầu tím ma thuật, rút ngắn nhịp thở giao tranh từ 6-7s xuống 4-5s).
  - **Hệ thống Chiếu sáng Tự Thân & Standby Bục Đá:** Đèn hào quang băng xanh tự thân (`Boss_Aura_Light` range 16m), cố định Standby trên đỉnh bục đá 12m chờ người chơi mở cửa.
  - **Chuỗi Mở Màn JumpDown Lao Dốc Chuẩn Xác:** Quét tầm nhìn toàn phòng (100-300m); Bật nhún đà giữ nguyên độ cao bục đá (0.4s đầu) rồi phóng mình lao dốc cắm xuống sàn theo gia tốc rơi trọng lực $u^2$; Tiếp đất chính xác ở frame 55 (1.80s) kích nổ shockwave và rung chấn màn hình, khóa vĩnh viễn chiêu sau lần đầu tiếp đất.
  - **Trọn bộ 7 chiêu thức chiến đấu:** `Attack1` (đấm thẳng cận chiến), `GumoGumo Slam` (5 nhịp dộng sàn chính xác: 1.00s Phải, 1.67s Trái, 2.50s Phải, 3.20s Trái, 3.85s Hai tay kết liễu kèm `Attack1 Effect`), `FlameBreath` (phun lửa nón 15.5m), `JumpAttack` (lao bổ 20m), `RunAttack` (chạy húc 12m/s), `AttackLT_IG` (combo 3 đòn liên hoàn), `IceBallIG` (tụ cầu tím ma lực giữa hai tay trên cao phóng xa 16m nổ diện rộng).
  - **Động cơ Di Chuyển Mượt Mà 4 Hướng & Chiến Thuật Spacing (Approach on Distance):**
    + Bổ sung 12 transitions 2 chiều giữa 4 trạng thái đi bộ (`Walk`, `WalkBackIG`, `WalkLeftIG`, `WalkRightIG`) trong Animator Controller, triệt tiêu khựng bước chân.
    + Khi ở xa Player (> 8.0m): Khóa đi ngang và lùi, ép Boss tiến thẳng rút ngắn khoảng cách.
    + Khi vào cự ly chuẩn (3.5m - 8.0m): Mở khóa di chuyển ngang vờn quanh đối thủ chuẩn phong cách Souls-like.
    + Khi áp sát quá gần (< 3.0m): Khóa tiến, lùi lại hoặc ra đòn cận chiến.
  - **Bảo Toàn Monolithic Controller Thống Nhất (`IceGolemController.cs`):** Duy trì cấu trúc file nguyên khối ổn định tuyệt đối 100% Serialization trong Unity Inspector, bảo toàn toàn bộ VFX Prefabs và tham chiếu xương.
  - **Phản Hồi Sát Thương Nháy Trắng Chuẩn Souls-like & Chống Xuyên Cửa Đấu Trường:**
    + **Nháy trắng phát quang (Solid White Flash):** Đổi màu chớp nhận đòn từ đỏ sang trắng tinh khiết (hitFlashColor = Color.white), ghi đè Texture2D.whiteTexture (_BaseMap, _MainTex) và kích hoạt _EmissionColor cường độ 2.5 trực tiếp trên GPU.
    + **Khắc phục lỗi đòn Tung tới xuyên Cửa Đại Môn:** Tích hợp ClampToArenaSafeBounds (khóa cứng điểm đáp và hành lang di chuyển cách Cửa Đại Môn $\ge 2.5), nâng cấp kiểm tra va chạm bằng Physics.SphereCast 1.2m dày dặn thay cho Raycast mỏng, bổ sung Continuous Collision Sweep giữa các frame bay trên không của JumpAttack, và kích hoạt cơ chế tự cứu Failsafe EnforceArenaContainmentFailsafe trong LateUpdate nếu Boss bị glitch văng ra ngoài khi cửa đã đóng.
  - **Bảo Toàn Thông Số Inspector & Non-Destructive Tooling (`IceGolemSetupEditor.cs`):**
    + Gỡ bỏ hoàn toàn `[InitializeOnLoadMethod]` và phương thức tự chạy ngầm `AutoCheckAndSetup()`, chấm dứt triệt để lỗi reset toàn bộ Cooldowns về 15s và đè chỉ số người dùng mỗi khi Unity reload/compile.
    + Chuyển đổi `ExecuteSetup()` sang mô hình Safe-Guard Non-Destructive: chỉ bổ sung component, xương và VFX nếu bị null; bảo lưu 100% các biến Cooldown, Damage, Range, Pacing, Speed mà người dùng đã cân chỉnh trong Inspector.
    + **Đồng Bộ Chu Kỳ Hoạt Ảnh RunAttack Với Quãng Đường Tùy Chỉnh (30m):** Loại bỏ transition tự ngắt `ExitTime = 0.9` cứng trong `BossController.controller`, cho phép hoạt ảnh chạy lặp vô hạn (Looping Charge) bám theo toàn bộ hành trình lao tới của Boss; kết thúc bằng `CrossFadeInFixedTime("Idle", 0.2f)` ngay khi đạt đủ cự ly hoặc va chạm vật cản, triệt tiêu hoàn toàn hiện tượng Boss bị khựng động tác chạy và trượt patin về đích.
  - Cấu hình hoàn thiện Prefab Boss, Nối dây Animator và bảo vệ 100% dữ liệu tùy chỉnh trong Inspector.

- [x] **BOSS-02: Chuẩn Hóa Khung Xương, Vật Lý Áo Choàng & Vũ Khí Trùm Red Ignis (`Boss_RedIgnis.prefab`)**
  - Nâng cấp toàn diện vật lý tóc đuôi mũ (cố định đốt gốc `Bone`, rũ mượt `Bone.002..Bone.006`, `hatTailForceScale = 0.22`) & áo choàng 3 dải Trái/Giữa/Phải (`14 SpringBones` dùng `stiffnessForce` thấp `5.0→1.5` chống xoắn vai, tắt `lengthLimitTargets`/`enableAngleLimits`, **16 anatomical colliders** gồm 4 Sphere + 9 Capsule + 3 Back Panel bù scale chống xuyên người); `RedIgnisClothMotion.cs` bước cố định `60Hz`, chống lộn ngược (`ClampUpwardDrape`), xử lý va chạm đa điểm dọc xương/vạt lá (`EnforcePostStepSegmentCollisions`), hãm rung khi xoay/đi ngang (`ApplyDynamicTurnDamping`), tạo dáng xòe nhẹ chữ A (`capeHemFlare`, `wingSpreadStrength = 1.65f`), đồng bộ nhịp bước `WalkSpeed` trên 4 state `Walk*RI`, và gắn đủ 4 `[Header]` + 17 `[Tooltip]` tiếng Việt trên Inspector.
  - Khắc phục lỗi lún đất & co ngắn chiều cao: Ánh xạ chuẩn xương `Hips -> mixamorig:Hips` trong `RedIgnis.fbx`, chuẩn hóa hoạt ảnh bước đi `Ignis_Walk.fbx` với `Based Upon = Feet / Center of Mass` và bù trừ cao độ Offset Y.
  - Tích hợp Vũ khí Kiếm Siu Nhân Đỏ (`KiemSiuNhanDo.fbx`): Import Settings chuẩn vật thể tĩnh, gắn vào lòng bàn tay phải qua `RightHand_Socket`.
  - Tool cân chỉnh kiếm & chuẩn hóa T-Pose (`IgnisWeaponAligner.cs`): Giải quyết góc lệch -45.8 độ xương cổ tay, chuẩn hóa T-Pose qua `HumanPoseHandler`, cố định vị trí socket `Hand_R_Weapon` (Scale 0.8x, 0.8x, 1.0x).

- [x] **BOSS-03: Bộ Điều Khiển Chiến Đấu Trùm Red Ignis (`RedIgnisController.cs`, `Ignis_animator.controller` & Bộ VFX Độc Lập)**
  - Bảng thông số sinh tồn: Máu `bossMaxHealth = 1200`, Poise `maxPoise = 400` (Prefab `Boss_RedIgnis.prefab`: `500`) kèm trạng thái choáng vỡ thế `Weaken`.
  - Động cơ di chuyển 4 hướng mượt mà qua phím Mũi Tên và API `Move(h, v)` cho AI: tách riêng tốc độ đi tới (`moveSpeed = 4.2m/s`), tốc độ đi lùi chậm (`backwardSpeed = 1.8m/s`) để Player dễ áp sát đổi đòn và giảm tốc dạt ngang (`strafeSpeed = 1.9m/s`, đồng bộ `WalkSpeed` theo tốc độ thực tế `referenceSpeed`: tiến `3.8`, lùi `2.4`, ngang `2.2`, clamp `0.60..1.55`).
  - Trọn bộ 4 kỹ năng chiến đấu (Phím 1-4): `AttackSlashRI` (chém dọc phóng đạn kiếm 90 độ), `HorizontalSlashRI` (chém ngang phóng đạn kiếm bay ngang), `JumpAttackRI` (nhảy tới đáp ngay trước mặt Player và dậm đất nổ lan AoE), `ComboAttackRI` (chém liên hoàn 4 nhát lướt kiếm).
  - Tham số tầm bay & tốc độ chỉnh trực tiếp trên Inspector cho chiêu 1, 2, 3: `attackSlashMaxDistance` (18m) & `horizontalSlashMaxDistance` (16m) giới hạn tầm bay thực tế qua `RedIgnisSlashProjectile.cs` (`maxDistance`); JumpAttack bỏ sàn cứng 25m và hỗ trợ `jumpLeapDistance` (25m), `jumpStopOffset` (1.3m), `jumpLeapSpeed` (12m/s) + `jumpAttackLeapDuration` (0.85s) giúp Boss bay chậm, dễ quan sát né và đáp sát mặt Player.
  - Hệ thống VFX độc lập `IgnisDo/VFX/`: Script đạn `RedIgnisSlashProjectile.cs` quét raycast liên tục chống xuyên tường và tự hủy khi chạm giới hạn `maxDistance`, không can thiệp thư mục VFX gốc.
  - Hệ thống Scene View Gizmos (`OnDrawGizmosSelected` & `DrawGroundCircle`): Vẽ đường ngắm Player, quỹ đạo/tầm tối đa sóng kiếm 1 & 2, tầm nhảy tối đa & điểm đáp + vòng nổ AoE JumpAttack, và quãng lướt + hitbox 4 nhát ComboAttack trực quan theo thông số Inspector.
  - Animator Controller chuẩn mực đặt `IdleRI` làm Entry; Cấu hình hoàn thiện Prefab và Animator.

- [x] **BOSS-04: Hệ Thống Vệt Kiếm IgnisSwordTrail.cs, Chuẩn Hóa Combo 4 Nhát & Cơ Chế Gồng Kiếm Lửa Phase 2** *(HOÀN THÀNH)*
  - **Hệ Thống Vệt Kiếm Độc Quyền Trực Tiếp Trên Kiếm (IgnisSwordTrail.cs):**
    + Loại bỏ cách spawn vệt particle tách rời ngoài không gian; thay vào đó gắn trực tiếp bộ tạo Mesh Trail động (Dynamic Ribbon Mesh) trên lưỡi kiếm (Ignis_Sword_Flame.prefab) với 2 điểm neo `tipTransform` (mũi kiếm) và `baseTransform` (gốc kiếm).
    + Sử dụng thuật toán nội suy Catmull-Rom Spline (3 subdivisions), khử hiện tượng gãy khúc khi Boss vung kiếm ở tốc độ cao.
    + Tích hợp bộ lọc khử giật rung lắc (`verticalJitterDamping` = 0.35f) và làm mượt chuyển động tay (motionSmoothing = 0.45f).
    + Bảng màu Gradient đỏ thẫm/đen khói (Dark Crimson to Deep Red/Black), độ mờ dần và tan nhanh trong 0.16s (`trailDuration` = 0.16s), hòa trộn Alpha Blended chuẩn URP.
    + Tự động kích hoạt vệt kiếm ngay từ đầu nhịp vung kiếm ở cả 4 kỹ năng (Skill 1..4), tự động thu hồi/tắt khi kết thúc chiêu hoặc khi Boss rơi vào trạng thái suy yếu (Weaken) / tử trận (Dead).
  - **Chuẩn Hóa Hoạt Ảnh & Động Học Combo 4 Nhát (ComboAttackRI.anim & RedIgnisController.cs):**
    + *Khắc phục lỗi lệch hướng Root Motion Yaw:* Sửa triệt để góc xoay ban đầu trong ComboAttackRI.anim bị lệch trái +57.3° đến +70.7°. Reset các keyframes góc quay về 0.0° ở đầu hoạt ảnh (t = 0.0s -> 0.40s) và cuối hoạt ảnh (t = 3.10s -> 3.63s).
    + *Cơ chế Snap & Bám mục tiêu mượt mà:* Ngay khi kích hoạt đòn đánh, Boss lập tức hướng về phía Player qua Quaternion.LookRotation, đồng thời duy trì xoay bám theo Player mượt mà trong nhịp lấy đà.
    + *Kiểm soát khoảng cách lướt (comboLungeDistance):* Bổ sung tham số tùy chỉnh khoảng cách lướt tới, mặc định comboLungeDistance = 0.0f để Boss đứng yên chém tại chỗ theo yêu cầu, loại bỏ hiện tượng bước chân trôi giật hoặc bị giật lùi vị trí sau khi chém.
    + *Đồng bộ 4 nhịp gây sát thương:* Chuẩn hóa mảng comboHitTimers = { 0.40f, 0.95f, 1.55f, 2.20f } khớp tuyệt đối với 4 nhát chém kiếm trên khung hình hoạt ảnh, sát thương mỗi nhát 35 HP.
  - **Cơ Chế Gồng Kiếm Lửa Thức Tỉnh Phase 2 (IgnisSwordFlame.cs & SwordCastingRI.anim):**
    + Khi máu Boss tụt xuống dưới 50% (swordCastingHealthThreshold = 0.50f), Boss tạm ngưng di chuyển và kích hoạt hoạt ảnh gồng kiếm niệm hoả SwordCastingRI (2.0s).
    + Kích hoạt hệ thống hiệu ứng ngọn lửa ma thuật IgnisSwordFlame.cs rực cháy dọc theo sống kiếm đến mũi kiếm (đã dọn sạch quầng lửa thô ở chuôi).
    + Gia tăng vĩnh viễn +10 sát thương cuồng nộ (swordEnrageBonusDamage = 10.0f) cho toàn bộ các đòn đánh sau đó đến hết trận đấu.

- [x] **BOSS-05: Tối Ưu Hóa Bộ Công Cụ Setup Editor & Bảo Toàn Thông Số Inspector Tùy Chỉnh (Non-Destructive Tooling)** *(HOÀN THÀNH)*
  - **Triệt tiêu tự động chạy ngầm đè thông số ([InitializeOnLoadMethod]):** Gỡ bỏ thuộc tính [InitializeOnLoadMethod] khỏi SetupRedIgnisAnimatorAndPrefabs.cs và InspectAndFixRedIgnis.cs. Chỉ thực thi khi người dùng chủ động click menu trên thanh công cụ Unity.
  - **Bảo toàn dữ liệu Inspector người dùng tùy chỉnh (SetDefaultFloatIfUnset):** Thay thế toàn bộ các lệnh gán cứng (như `attackSlashDelay` = 0.42f) bằng cơ chế kiểm tra giá trị hiện tại. Nếu người dùng đã điều chỉnh bất kỳ thông số nào (`attackSlashDelay`, comboLungeDistance, damage, cooldown...), script sẽ bảo toàn 100% giá trị tùy chỉnh, không bao giờ tự ý khôi phục về giá trị mặc định.
  - **Khắc phục lỗi biên dịch CS0136:** Sửa triệt để lỗi khai báo biến cục bộ trùng tên clipSwordCasting và stateSwordCasting, bảo đảm dự án 100% sạch lỗi biên dịch và sẵn sàng vào Play Mode.

- [x] **ML-01: Tích hợp Unity ML-Agents Package & Môi Trường Huấn Luyện**
  - Tích hợp gói chính thức `com.unity.ml-agents: 4.1.0` (khớp Unity 6 và Unity AI Inference 2.6.1).
  - Cấu hình môi trường Python 3.10 với `mlagents: 1.1.0`, `torch: 2.14.1`, và `setuptools: 69.5.1`.
  - File cấu hình huấn luyện PPO: `MLAgents/Config/IceGolem_PPO.yaml` (batch_size: 256, buffer_size: 2048, hidden_units: 256, num_layers: 3).

- [x] **ML-02: Thiết kế Agent Trùm Băng Khống Chế & Souls-like (`IceGolemAgent.cs` & `IceGolemBattleArena.cs`)**
  - Kiến trúc Brain - Body tách biệt; Read-Only 100% đối với thông tin Player, bảo toàn tuyệt đối mã nguồn nhân vật.
  - Vector Observations 29 chiều toàn diện: Cự ly, hướng, góc quay, máu Boss, máu & thể lực Player, trạng thái Roll I-Frame, Roll-Recovery, Cooldown 7 chiêu, 4 tia raycast cản tường.
  - Action Space: 3 Discrete Branches (Branch 0: Di chuyển & Vờn quanh 5 lựa chọn; Branch 1: Kỹ năng chiến đấu 8 lựa chọn; Branch 2: Timing Mixup 2 lựa chọn hoãn đòn bắt bài roll).
  - Souls-like Reward Shaping: Thưởng Roll-Catching (+1.5), Thưởng Heal-Punish (+2.0), Thưởng hạ gục (+5.0), Phạt đánh vào I-Frame (-0.5), Phạt chém trượt (-0.4), Phạt bị parry (-1.5).
  - Đấu trường hiệp đấu liên hoàn không Game Over (`IceGolemBattleArena.cs`): Tự hồi phục và reset cự ly khi máu <= 5 HP để tập luyện không cần reload scene.
  - Tích hợp Sparring Partner Bot AI cho Player (`PlayerBotAI.cs` phím B bật/tắt) phục vụ tự luyện; Đóng gói model huấn luyện Run 3: `IceGolemSoulsAI-12955.onnx`.

- [x] **ML-03: Thiết kế Agent Kiếm Thuật Cơ Động & Đấu Trường Liên Hoàn (`RedIgnisAgent.cs` & `RedIgnisBattleArena.cs`)** *(ĐÃ TRIỂN KHAI)*
  - Observations 27 chiều chuẩn hóa (tọa độ tương đối, cự ly, cos/sin góc mặt, máu & `IsBusy` Boss, cooldown 4 kỹ năng, cờ `IsPhase2`, máu/stamina/trạng thái Player bao gồm `IsRolling` & cửa sổ Roll-Recovery 0.4s, vận tốc Player, 4 raycast tường 12m, vị trí tới tâm Arena).
  - Action Space 3 Discrete Branches `[5, 5, 2]`: Di chuyển 4 hướng (có Move Persistence 0.6s & Strafe Commitment), 4 kỹ năng chiến đấu, Timing Mixup (`0.35s` trễ bắt bài roll) và Action Masking (`WriteDiscreteActionMask`) kết hợp `GetSkillEffectiveMaxRange` đồng bộ trực tiếp với thông số Inspector trên `RedIgnisController`.
  - Chống đi lùi câu giờ (Anti-Backward Kiting): Thu hẹp cự ly giữ thế xuống `1.0m - 2.0m`, khóa nút lùi từ ngưỡng `backwardLockDistance = 1.5m` (ở cả Action Mask, `OnActionReceived` và `Update`) kết hợp `backwardSpeed = 1.8m/s` trên Controller.
  - Trọng tài Đấu trường (`RedIgnisBattleArena.cs` & cờ `isManagedByArena`): Tránh trùng lặp cộng/trừ điểm & gọi `EndEpisode()` kép; phục hồi đúng `BossMaxHealth` (`1200 HP`) thay vì cố định sai, hồi 100% HP/Stamina/Spirit Player, reset animation/cooldowns và giữ vị trí hiệp mới mượt mà.
  - Gizmos Debug trong Scene View (`OnDrawGizmosSelected`): Hiển thị vòng `optimalDistanceMin` (`1m`), `backwardLockDistance` (`1.5m`), `optimalDistanceMax` (`2m`), `arenaRadius` (`25m`) và 4 tia cảm biến tường `12m`.

- [ ] **ML-04: Huấn Luyện Đa Sàn Đấu & Đóng Gói Model ONNX Thời Gian Thực** *(ĐANG HUẤN LUYỆN)*
  - Cấu hình `MLAgents/Config/RedIgnis_PPO.yaml` (behavior `RedIgnisSoulsAI`: PPO, `batch_size: 256`, `buffer_size: 2048`, `hidden_units: 256`, `num_layers: 3`, `max_steps: 1000000`); đã chạy thử nghiệm đến Run 03 (`Assets/TrainingAI/RedIgnis_Run03/RedIgnisSoulsAI/RedIgnisSoulsAI-33411.onnx`) và gắn test trong Scene `IceGolem.unity`.
  - Tiếp tục huấn luyện tinh chỉnh sau đợt nâng cấp cự ly `1-2m`, chống đi lùi và tầm bay/tốc độ chiêu 1, 2, 3; nhân bản 8-16 sàn đấu Arena song song để tăng tốc hội tụ (`--time-scale=10`).
  - Đóng gói file `.onnx` xuất xưởng nạp vào `Behavior Parameters` (chế độ `Inference Only`) cho cả `Boss_IceGolem` và `Boss_RedIgnis` chạy mượt mà 100% không phụ thuộc Python.

---

## 🚩 GIAI ĐOẠN 5: Giao Diện Hoàn Chỉnh & Âm Thanh (UI & Polish)

- [ ] **POL-01: Hệ thống Menu** (MainMenu, Settings đồ họa & âm lượng, PauseMenu phím Esc).
- [x] **POL-02: Hệ thống Âm thanh Toàn diện (SFX & Dynamic BGM System)**
  - [x] **POL-02A: Bộ Não Điều Hành Âm Thanh & BGM Pacing (`AudioManager.cs`, `AudioSetupEditor.cs`):**
    - Singleton `AudioManager` (`DontDestroyOnLoad`) tự phục hồi xuyên scene, điều phối 3 kênh BGM riêng biệt (`exploreSource`, `combatSource`, `bossSource`).
    - **Thuật toán BGM Shuffle & Khoảng Lặng (Silence Gap 5-10s):** Chọn ngẫu nhiên bài tiếp theo không trùng bài trước, dừng nghỉ 5-10s giữa hai bài thám hiểm chống mỏi thính giác.
    - **Hệ thống Fade Out giữa bài & Dual Crossfade:** Coroutine nội suy âm lượng bằng `Time.unscaledDeltaTime` (độc lập với Hitlag/Pause), chuyển đổi êm dịu giữa nhạc Khám phá, Chiến đấu và Trùm.
    - **Bể Âm Thanh SFX Pools:** 8 kênh 2D SFX (UI, Grunts, Stamina) và 12 kênh 3D Spatial Audio (xa nghe nhỏ, gần nghe to, linear rolloff 2-25m).
    - **Đóng gói 40+ AudioClips:** Toàn bộ BGM, đòn chém, giọng kêu, quái vật, môi trường, UI đã được nạp và đóng gói thành Prefab tại `Assets/Prefabs/Audio/AudioManager.prefab` và `Assets/Resources/AudioManager.prefab`.
    - Hỗ trợ Custom Inspector `AudioManagerEditor.cs` với 40+ thanh trượt Live Tuning.
  - [x] **POL-02B: Tích hợp Combat BGM theo quái Aggro & Fade Out giữa bài (`EnemyAIBase.cs`, `AudioManager.cs`):**
    - **Cơ chế Báo cáo Aggro Tự Động (`EnemyAIBase.CheckAndReportAggro`):** Mỗi khi quái vật Skeleton chuyển sang trạng thái `Chase`, `Circling` hoặc `Attack` $\to$ tự động báo cáo trạng thái aggro lên `AudioManager.ReportEnemyAggro(this, true)`.
    - **Quản lý Tập Hợp Quái Aggro (`activeAggroEnemies`):** Con quái đầu tiên phát hiện người chơi $\to$ kích hoạt chuyển sang Combat BGM ngẫu nhiên. Khi quái tử trận (`OnDeath`), bị tiêu biến (`OnDisable`), hoặc ngủ đông (`SetHibernation`) $\to$ tự động hủy aggro.
    - **Khoảng Đệm An Toàn Grace Period (2.0s):** Khi quái cuối cùng chết hoặc bỏ truy đuổi, hệ thống chờ 2.0s. Nếu không có quái mới tiếp cận $\to$ Fade Out nhạc Combat mượt mà trong 1.8s và đưa nhạc khám phá trở lại.
    - **Đồng Bộ Nhạc Boss Tự Động:** Lắng nghe trực tiếp `BossArenaTrigger.OnPlayerEnteredArena` để tự động bật Boss BGM khi bước vào đấu trường, và lắng nghe `BossVictoryDirector.OnVictorySequenceStarted` / `IceGolemController.OnBossDefeated` / `RedIgnisController.OnBossDefeated` để Fade Out nhạc Boss khi giành chiến thắng.
  - [x] **POL-02C: Gắn SFX vào Player, Quái Skeleton, Môi Trường & UI (`PlayerCombat`, `PlayerFeedback`, `PlayerStats`, `ShopUI`, `BlacksmithUI`, `InventoryManager`, `BreakableProp`):**
    - **Âm thanh Player Hành Động & Phản Ứng:**
      * `PlayerCombat.cs`: 4 tiếng chém ngẫu nhiên (`Slash1..4`) cho đòn đánh thường 1-3, đòn tụ lực Charge 1-2, và 3 kỹ năng E, Q, R. Tỷ lệ ~40% phát giọng nữ ("huh" grunt `PlayerAttack1..4`); riêng đòn tụ lực 2 nhát chém chỉ cho phép nhát 1 có tỷ lệ kêu giọng, nhát 2 im lặng. Tiếng gạt đòn kim loại đanh thép (`Parry.wav`) và nổ bộc phát phản đòn (`CounterAttack.ogg`).
      * `PlayerFeedback.cs`: Khi vỡ thế Poise / choáng khựng $\to$ phát ngẫu nhiên 1 trong 5 tiếng dính đòn (`PlayerHurt1..5`); khi cạn sạch máu tử trận $\to$ phát tiếng ngã gục gãy đổ (`PlayerDeath.wav`).
      * `PlayerStats.cs`: Tiếng thở dốc kiệt sức (`PlayerOutOfStamina.wav`) ngay khi thể lực chạm 0; âm thanh tít trầm (`PressDeep.wav`) khi người chơi cố bấm hành động trong trạng thái kiệt thể lực.
      * `PlayerController.cs`: Tiếng bước chân phân biệt theo môi trường (`footstepsDirt` cho Làng Haven, `footstepsRock` cho Hầm ngục) theo nhịp sải chân vận tốc và âm thanh tiếp đất sau khi rơi.
    - **Âm thanh Quái Vật Skeleton (3D Spatial Audio):**
      * Cận chiến (`SkeletonWarriorAI.cs` & `WeaponHitbox.cs`): Tiếng quái vung đao chém gió (`SkeMeeleAttack.wav`) và tiếng chém trúng da thịt người chơi (`SkeMeeleHit.wav`).
      * Cung thủ (`SkeletonRogueAI.cs` & `EnemyProjectile.cs`): Tiếng giương buông cung tên (`SkeArrowShoot.wav`) và tiếng mũi tên găm trúng người chơi (`SkeArrowHit.wav`).
      * Pháp sư (`SkeletonMageAI.cs` & `MageGroundSpell.cs`): Tiếng gồng tụ ma pháp trên đầu trượng (`SkeSpellCast.wav`) và tiếng nổ bộc phát phép thuật mặt đất (`SkeSpellImpact.wav`, kích hoạt dù trúng hay trượt người chơi).
      * Phản ứng chung (`EnemyFeedback.cs`): Cả 4 loại quái đều chung tiếng rắc xương khi dính sát thương (`SkeletonGetHit.mp3`) và tiếng xương sụp đổ vỡ vụn khi chết (`SkeletonDeath.mp3`).
    - **Âm thanh Môi Trường & Hầm Ngục (Environment SFX):**
      * Thùng gỗ vỡ (`BreakableProp.cs`): Phát ngẫu nhiên 1 trong 2 tiếng vỡ vụn gỗ (`BarrelBreak.wav` / `BarrelBreak2.wav`).
      * Rương báu (`ChestInteractable.cs`): Tiếng cót két mở nắp rương báu (`ChestOpen.wav`).
      * Cánh cửa (`DoorInteractable.cs` & `BossGateController.cs`): Tiếng kẽo kẹt mở cửa phòng hầm ngục (`DoorOpen.wav`) và tiếng mở rền vang của Đại Môn phòng Boss (`BossDoorOpen.wav`).
      * Tiền vàng (`WorldItemPickup.cs`): Phát ngẫu nhiên 1 trong 2 tiếng keng leng keng khi nhặt vàng (`Coin.wav` / `Coin2.mp3`).
      * Chuông Thánh Làng Haven (`VillageBellInteractable.cs`): Tiếng chuông ngân vang thiêng liêng (`BellSFX.wav`) khi cầu nguyện hồi đầy 100% máu và thần lực.
      * Cổng không gian (`PortalController.cs`): Âm thanh ma thuật dịch chuyển tức thời (`PortalSFX.wav`).
      * Ngọn đuốc (`SpatialTorchAudio.cs`): Vòng lặp âm thanh lửa cháy lách tách 3D Spatial Audio tự động gắn lên các prefab ngọn đuốc.
      * Âm hưởng Hầm ngục (`AudioManager.cs`): Vòng lặp phát ngẫu nhiên các đoạn âm thanh rùng rợn (`AmbientSound.wav` / `AmbientSound2.wav`) mỗi 25-45 giây quanh người chơi.
    - **Âm thanh Giao Diện Người Dùng (UI SFX):**
      * Lò rèn (`BlacksmithUIController.cs`): Tiếng búa đe rèn đanh thép (`AnvilSFX.wav`) khi cường hóa hoặc chế tạo trang bị thành công.
      * Cửa hàng (`ShopUIController.cs`): Tiếng tiền vàng xủng xoảng (`ShopSFX.wav`) khi giao dịch mua hoặc bán vật phẩm.
      * Kho đồ (`InventoryManager.cs`): Tiếng mặc/tháo trang bị (`Equip.mp3`) và tiếng uống bình thuốc dược liệu (`PotionUse.wav`).
      * Thao tác click (`UIButtonAudio.cs`): Tiếng click dày dặn cho các nút hoạt động và tiếng tít trầm (`PressDeep.wav`) khi bấm vào các nút bị khóa/disable hoặc không đủ điều kiện.
  - [x] **POL-02D: Hệ thống Âm thanh Kỹ năng (Charge/Impact) & Động tác Idle của Player (`AudioManager.cs`, `PlayerCombat.cs`, `ProjectileSlash.cs`, `AudioSetupEditor.cs`):**
    - **Âm thanh Tụ Lực Kỹ Năng (Charge SFX):**
      * Chiêu E: `SmallCharge.wav` (0.60s) khớp chuẩn giai đoạn gồng kiếm khí (`Skill Slash.anim`).
      * Chiêu Q: `MediumCharge.wav` (0.89s) khớp chuẩn giai đoạn nén khí chấn địa (`Skill AOE.anim`).
      * Chiêu R: `BigCharge.wav` (1.21s) khớp chuẩn giai đoạn tụ lực tuyệt kỹ tối thượng (`Skill Ult.anim`).
      * Tích hợp các Animation Event Receiver trên `PlayerCombat.cs`: `PlaySkillEChargeSound()`, `PlaySkillQChargeSound()`, `PlaySkillRChargeSound()`.
    - **Âm thanh Va Chạm Kỹ Năng (Impact SFX):**
      * Chiêu E: `EImpact.wav` (1.28s, 3D Spatial Audio) tự động kích hoạt tại `hitPoint` va chạm trong `ProjectileSlash.cs` khi sóng kiếm đâm trúng quái vật, chướng ngại vật hoặc đập vào tường đá hầm ngục.
      * Chiêu Q: `QImpact.wav` (1.49s) phát âm thanh chấn địa nổ mặt đất qua Animation Event `PlaySkillQImpactSound()`.
      * Chiêu R: `RImpact.wav` (0.28s) đanh thép, kích hoạt tự động trong `ExecuteUltGiganticHitbox()` khi nhát chém quét trúng ít nhất một kẻ địch (`damagedEntities.Count > 0`), hòa quyện cùng Hitlag 0.22s và tia lửa va chạm. Cung cấp thêm Animation Event `PlaySkillRImpactSound()`.
    - **Âm thanh Động Tác Idle (Idle Reaction SFX):**
      * Cắt nhỏ và gắn trực tiếp vào Animation Clips trên `MainModel` (cùng GameObject chứa `Animator`) giúp khớp 100% từng khung hình, triệt tiêu hoàn toàn lỗi lệch pha (desync).
      * `IdleLookAround` (Idle Action 1): `PlayIdleCheckingSound(int index = 0)` (Checking1..5) và `PlayIdleHumsSound(int index = 0)` (Hums1..2).
      * `IdleWarmup` (Idle Action 3): `PlayIdleWarmupSound(int index = 0)` (Warmup1..6).
      * `IdleYawn` (Idle Action 4): `PlayIdleStretchingSound()` (`Streching.mp3`).
      * Cung cấp cả hàm có tham số `intParameter` và hàm không tham số trực quan (`PlayIdleWarmup1()`..`PlayIdleWarmup6()`, `PlayIdleChecking1()`..`PlayIdleChecking5()`, `PlayIdleHums1()`, `PlayIdleHums2()`).
    - **Đồng Bộ Dữ Liệu Âm Thanh:** Đã liên kết toàn bộ AudioClips mới vào `AudioManager.prefab` và đồng bộ sang `CoreSystems.prefab` trong `Assets/Prefabs/Core/` và `Assets/Resources/`.
    - **Tinh Chỉnh & Hoàn Thiện Âm Thanh (Polish & Spatial Audio Fixes):**
      * *Phân Biệt Âm Thanh Đi Bộ (Walk) và Chạy (Run) Toàn Diện (`AudioManager.cs`, `PlayerController.cs`):*
        + **Tách biệt Clip âm thanh:** Tách mảng âm thanh đi bộ riêng (`footstepsDirtWalk`, `footstepsRockWalk`) từ thư mục `_Walk` (bước êm, tiếp đất nhẹ nhàng) và mảng chạy (`footstepsDirt`, `footstepsRock`) từ `_Run` (bước dậm dứt khoát, lực nảy mạnh).
        + **Cân bằng Âm lượng (Volume Scale):** Bổ sung thanh trượt `volPlayerWalkRatio` (mặc định `0.55` = 55% âm lượng chạy), cho phép đi bộ êm ái, không lấn át không gian âm thanh xung quanh.
        + **Biến điệu Tần số (Pitch Modulation):** Đi bộ áp dụng Pitch trầm ấm (`0.88 - 0.94`), chạy áp dụng Pitch đanh giòn (`0.98 - 1.06`). Nhờ đó, dù nhịp bước chân (`0.32s` vs `0.30s`) rất sát nhau theo animation, người chơi vẫn phân biệt ngay lập tức giữa đi bộ và chạy.
        + **Tích hợp Inspector Live Tuning:** Thêm thanh trượt `Tỷ Lệ Âm Đi Bộ / Chạy (Walk Ratio)` vào Custom Inspector `AudioManagerEditor.cs`.
      * *Bảng Cân Bằng Âm Lượng Toàn Diện (Sound Balance Matrix & Custom Editor):* Bổ sung 40+ thanh trượt điều chỉnh âm lượng và nhịp độ riêng biệt trong `AudioManager.cs` bao quát toàn bộ 6 nhóm âm thanh: Combat Người Chơi, Kỹ Năng, Bước Chân & Động Tác Idle, Quái Vật Skeleton, Môi Trường & Hầm Ngục, và Giao Diện UI. Xây dựng Custom Inspector `AudioManagerEditor.cs` hỗ trợ **Live Tuning thời gian thực lúc Play Mode**, kèm nút **"Lưu Thiết Lập Vào Prefabs"** để lưu vĩnh viễn các tinh chỉnh.
      * *Âm Thanh Bước Chân Quái Vật Trên Đá (`EnemyAIBase.cs`, `AudioManager.cs`):* Tích hợp 6 âm thanh bước chân trên đá riêng biệt (`Footsteps_Rock_Walk_01..06`, khác biệt với bước chân Player) vào `EnemyAIBase.cs` phát 3D Spatial Audio tự động cho cả 4 quái Skeleton (Warrior, Minion, Rogue, Mage) khi di chuyển tuần tra hoặc truy đuổi.
      * *Tùy Chỉnh Nhịp Độ Bước Chân Player & Quái (Footstep Cadence):* Bổ sung các thanh trượt kiểm soát khoảng cách giữa 2 bước chân khi đi bộ/chạy cho Player (`playerWalkFootstepInterval`, `playerRunFootstepInterval`) và Quái vật (`monsterWalkFootstepInterval`, `monsterRunFootstepInterval`) trên `AudioManager` và `PlayerController.cs`. Nhịp bước quái nội suy mượt mà theo vận tốc thực tế (đi bộ chậm ~0.65s, chạy áp sát ~0.42s).
      * *Đồng Bộ Âm Lượng Thời Gian Thực Cho Đuốc & Cổng Dịch Chuyển (`SpatialTorchAudio.cs`, `PortalController.cs`):* Bổ sung `volTorch` vào Ma Trận Âm Lượng; kết nối `PortalController` và `SpatialTorchAudio` liên tục lắng nghe `VolPortal` và `VolTorch` từ `AudioManager` để khi kéo thanh trượt trong Play Mode, âm lượng vòng lặp 3D Loop của Cổng và Đuốc thay đổi ngay lập tức.
      * *Đồng bộ cấu hình mặc định AudioManager:* Chuẩn hóa Master Volume = 1.0, BGM Volume = 0.1, SFX Volume = 0.5, số lượng đòn chém cơ bản `slashClips` cố định 2 âm thanh (`Slash1`, `Slash2`). Cân chỉnh trực tiếp qua Inspector của `AudioManager.prefab`.
      * *Hợp nhất âm thanh UI Click vào `UIInteract.wav`:* Loại bỏ biến `uiClickClip` thừa trong `AudioManager.cs`, cập nhật các controller (`BlacksmithUIController`, `ShopUIController`, `InventoryManager`, `UIButtonAudio`) đồng bộ sử dụng `PlayUIInteract()`.
      * *Âm thanh vầng hào quang mở rương (`ChestAura.wav`):* Tích hợp vào `ChestInteractable.cs` và `AudioManager.PlayChestAura()` phát đồng thời cùng tiếng mở rương `ChestOpen.wav`. Phân cấp âm lượng theo Tier: Rương Boss (`1.0`), Rương Hiếm (`0.70`), Rương Thường (`0.35`). Tự động nhận diện cấp rương theo tên hoặc cấu hình Inspector `ChestTier`.
      * *Loại bỏ âm giọng hú khi xuất chiêu:* Xóa bỏ lệnh gọi `PlayPlayerAttackVoice` trong `PlaySkillESlash()`, `PlaySkillQSlash()`, `OnUltSlashRelease()` để nhường chỗ hoàn toàn cho âm gồng tụ lực và âm va chạm uy lực.
      * *Âm thanh nhặt đồ (`ItemPickup.wav`):* Tích hợp vào `WorldItemPickup.cs` phát âm thanh 2D `PlayUIItemPickup()` mỗi khi người chơi bấm F nhặt trang bị/vật phẩm dưới đất.
      * *Âm thanh tương tác giao diện (`UIInteract.wav`):* Tích hợp `PlayUIInteract()` khi mở Shop (`ShopUIController`), mở Túi đồ (`InventoryUIController`), mở Bảng cộng điểm tiềm năng (`AttributeAllocationUI`) và mở Bản đồ (`DungeonMapManager`, `VillageMapManager`).
      * *Âm thanh ngọn đuốc Mono 3D:* Khuếch đại `Torch.wav` (nâng đỉnh sóng từ 0.032 lên 0.880, chuẩn 48kHz Mono, bật `preloadAudioData: 1`); nâng cự ly nghe trong `SpatialTorchAudio.cs` lên 3m-18m để camera góc nhìn thứ 3 nghe rõ âm thanh lửa cháy lách tách tự nhiên.
      * *Chống ngắt quãng nhạc Làng Haven:* Bảo vệ `HandleSceneBgm` không ngắt nhạc khi vẫn ở trong `LandScene`; bổ sung FadeOut êm ái 2.5s ở cuối mỗi bài nhạc khám phá trước khi chuyển sang khoảng lặng.
      * *Đồng bộ BGM Hầm ngục khi Loading 90%:* Tạm dừng phát nhạc hầm ngục ở mốc 40% (khi Scene nạp vào RAM) và kích hoạt `PlayDungeonBGM()` tại mốc 90% khi quá trình PCG hầm ngục chuẩn bị hoàn tất.
      * *Aura âm thanh Cổng dịch chuyển (Portal Aura Loop):* Chuyển đổi âm thanh `PortalSFX.wav` thành nguồn phát 3D Spatial Audio lặp vô tận (Loop) bám quanh cổng dịch chuyển (bán kính 2m-16m) để người chơi lại gần là nghe thấy tiếng ma lực cổng rung chuyển; gỡ bỏ âm thanh one-shot khi bấm F.
      * *Âm Thanh Rương & Cổng Giáng Thế Bục Đá 12m (`PortalAppearSFX.mp3`, Task D02-5C):* Tích hợp clip âm thanh `PortalAppearSFX.mp3` vào `AudioManager.cs` (`portalAppearClip`, `PlayPortalAppear`) và `BossVictoryDirector.cs` (`pedestalSpawnSound`). Kích hoạt 3D Spatial Audio (tầm 4m–40m) ngay khoảnh khắc vòng tròn ma thuật bừng sáng trên đài cao 12m khi Rương Boss và Cổng Dịch Chuyển hiện ra. Hỗ trợ thanh trượt `volPortalAppear` trong Ma Trận Âm Lượng Inspector.
      * *Khắc Phục Lỗi Chuyển Nhạc BGM Sau Khi Diệt Boss & Khoảng Lặng Ngẫu Nhiên Chống Mỏi Tai:* Sửa lỗi nghiêm trọng sau khi diệt Boss nhạc bị tắt ngúm (do cờ `currentBgmMode` giữ nguyên `Boss` khiến `PlayDungeonBGM()` bị chặn sớm). `StopBossMusic` giờ đây đặt `currentBgmMode = BgmMode.None;`, fade out êm ái 2.0s và lắng nghe `BossVictoryDirector.OnVictorySequenceComplete` (kèm timer dự phòng an toàn) để tự động đưa nhạc khám phá Hầm ngục (`PlayDungeonBGM`) trở lại ngay khi cutscene bục đá kết thúc. Tích hợp khoảng lặng ngẫu nhiên giữa 2 số `silenceGapMin` – `silenceGapMax` (mặc định 5s – 10s) xuất hiện cả khi chuyển bài trong playlist và khi đổi loại nhạc sau khi fade (Combat -> Khám phá, Boss -> Khám phá), loại bỏ hoàn toàn mỏi thính giác, kèm thanh trượt Live Tuning trong `AudioManagerEditor.cs`. Đồng bộ âm lượng `TargetBgmVolume` chuẩn xác cho cả 3 kênh Explore, Combat và Boss.
- [x] **POL-03: Bản đồ Hầm ngục Toàn màn hình & Khám phá Sương mù (`DungeonMapManager.cs`)**
  - Bật/tắt bằng phím nóng `M`, hỗ trợ phím `Esc` để đóng nhanh. Bản đồ nằm ở đáy Canvas bên dưới HUD.
  - Tự động đặt zoom 2.0x và căn giữa vị trí người chơi khi mở, hỗ trợ lăn chuột zoom (1.0x - 3.5x) và kéo chuột Pan.
  - Dựng hình Phòng & Hành lang chuẩn BSP: Ghép nối góc L, ngã 3 chữ T và ngã 4 bằng 9-slice; Thu nhẹ đầu hành lang `corridorLengthTrim` kết hợp đệm đáy `FloorBase` xóa sổ 100% mấu nhô thừa; Đại Lộ Boss 40m nối liền lạc không đứt gãy.
  - Cơ chế Sương mù Fog of War: 3 trạng thái Chưa khám phá, Lân cận và Đã khám phá sáng rực vàng gold; Luôn hiển thị vị trí Icon Boss, Icon Key Tế đàn và Icon Phòng Kho Báu.
  - Cân bằng Phòng Kho Báu: 75% phòng ngách cụt thành kho báu (3-4 phòng/dungeon), luôn có ít nhất 4 quái tinh nhuệ canh giữ.

- [x] **POL-04: Bản Đồ Toàn Cảnh & Minimap Làng Haven (`VillageMapManager.cs`)**
  - Kích hoạt bằng phím nóng `M` trong `LandScene`, hỗ trợ phím `Esc` để đóng. Bố trí ở tầng đáy Canvas bên dưới HUD và Inventory.
  - Phân tách rành mạch (Scene Awareness): Phím `M` ở `LandScene` mở bản đồ Làng Haven; phím `M` ở `DungeonScene` mở bản đồ Hầm ngục PCG.
  - Khai thác ảnh chụp trực giao chất lượng cao `Assets/UI RPG/GameImage/VillageMap.png` ($2624 \times 1632$) làm nền bản đồ.
  - Hiển thị 5 điểm mốc (Landmarks/POI) với icon đặc trưng trong `Assets/UI RPG/Icon/Map/` kèm nhãn Text Outline nổi bật:
    + 🔔 Chuông Thánh Haven (`Bell.png` - Tâm làng $X=186.89, Z=127.47$, hồi máu & respawn).
    + ⚔️ Tiệm Trang Bị & Rèn Binh (`EquipmentShop.png` - $X=183.30, Z=114.10$).
    + 🧪 Tiệm Dược Liệu & Tạp Hóa (`SuppliesShop.png` - $X=149.71, Z=144.10$).
    + 🔨 Lò Rèn Haven (`BlackSmithShop.png` - $X=210.05, Z=119.76$, cường hóa $+1\dots+5$ & rèn trang bị thần binh).
    + 🌀 Cổng Dịch Chuyển Dungeon (`Portal.png` - $X=235.17, Z=98.45$).
  - Vị trí & Hướng nhìn Người chơi: Icon `Player_Icon.png` bám sát tọa độ thế giới 3D và xoay mượt mà theo góc quay nhân vật thời gian thực.
  - Trải nghiệm Pan & Zoom hoàn hảo: Lăn chuột zoom ($0.6\times \dots 3.5\times$), kéo chuột trái Pan, tự động căn giữa Người chơi (`CenterMapOnPlayer`) khi vừa mở.
  - Cơ chế Tự Phục Hồi (`EnsureInstance()` & `[RuntimeInitializeOnLoadMethod]`): Tự động nạp sprite, dựng khung UI và liên kết trong Runtime mà không cần setup thủ công.

- [x] **POL-05: Hệ Thống Tự Do Cử Động 2 Tay & Thu/Phóng Kiếm Cho Các Động Tác Idle Player (`PlayerController.cs`, `PlayerCombat.cs`, `PlayerWeaponVisualSync.cs`, `RHandAdjust.cs`)**
  - **Bảng Cấu Hình Danh Sách Trong Inspector (`IdleActionConfig`):** Cung cấp danh sách trực quan trên `PlayerController.cs`, cho phép người phát triển chủ động tích chọn/bỏ chọn tính năng thu kiếm & giải phóng tay phải (`hideWeaponAndFreeHands`) cho từng animation Idle cụ thể (vươn vai, khởi động...). Tương thích ngược tự động qua `OnValidate()` và `Awake()`.
  - **Hiệu Ứng Thu Nhỏ & Búng Nở Kiếm (Elastic Shrink & Pop-in):**
    + *Pha chuẩn bị Idle:* Kiếm thu nhỏ dần về 0 theo đường cong mượt mà trong 0.22s (`weaponShrinkDuration`), đồng thời hạ Layer tay phải (`Weapon_Layer`) và `RHandAdjust` về 0 để cánh tay xuôi tự nhiên trước khi phát animation clip.
    + *Pha kết thúc Idle:* Bật lại Layer tay phải, kiếm búng nở vọt ra tới 1.12x rồi nảy nhẹ về 1.0x trong 0.25s (`weaponGrowDuration` qua `EaseOutBack`) tạo cảm giác triệu hồi vũ khí cực kỳ đã mắt.
  - **Phản Xạ Chiến Đấu Tức Thì (Zero-Delay Responsiveness):** Nếu người chơi bấm phím bất kỳ (WASD, Chuột Trái tấn công, Chuột Phải đỡ đòn, Shift né, Space nhảy...) trong khi đang thu kiếm hoặc đang diễn hoạt Idle, hệ thống lập tức ngắt Coroutine và Snap toàn bộ Layer tay phải + Scale kiếm về 100% trong 1 frame, bảo đảm 0% input lag.

---

## 🚩 GIAI ĐOẠN 6: Công Cụ Kiểm Thử & Quản Trị Viên (Admin & Debug Tooling)

- [x] **ADM-01: Lập trình Bộ Não Điều Hành Cheat, Safe Teleport & ReGenerate Hầm Ngục (`AdminCheatManager.cs`)**
  - Singleton `AdminCheatManager.Instance` hỗ trợ toàn cục, tự phục hồi xuyên cảnh (`EnsureInstance()`).
  - Ma trận Dịch chuyển tức thời thích ứng Scene động (Dynamic Scene Awareness):
    + **LandScene (Làng Haven):** Teleport về Chuông Làng (`bell`), Cổng Hầm Ngục (`Portal`), Tiệm Binh Khí (`EquipmentShop`), Tiệm Dược Liệu (`SuppliesShop`), Lò Rèn Haven (`BlackSmith`), Cối Xay Gió (`windmill`); Nút Fast Travel sang Hầm Ngục Tầng 1.
    + **DungeonScene (Hầm Ngục PCG):** Teleport về Start Room, Đại Môn Boss, Đấu Trường Boss (Center), Key Shrine, Phòng Kho Báu (xoay vòng), Gác lửng tầng 2; Nút Về Làng Haven bảo toàn kho đồ.
  - Quản lý Vòng Lặp & Bản Đồ: Quản lý Ngày (`AdvanceDay()` -> Day +1, `ResetDayTo1()`), Mở khóa 100% sương mù Bản đồ hầm ngục (`RevealDungeonMap()`), Mở toang Đại Môn Boss tức thì (`UnlockBossGate()`), Tái sinh hầm ngục trong Play Mode (`RegenerateDungeon`).

- [x] **ADM-02: Bộ Cheats Chiến Đấu, Sinh Tồn & Bia Tập Đánh (Damage Dummy 10,000 HP)**
  - Player God Mode (bất tử 100%), Vô hạn Thể lực Stamina, Vô hạn Spirit (4 sao năng lượng / 200 Spirit), Hồi phục toàn diện Máu/Stamina/Spirit.
  - **No Cooldown Cheat (Hồi Chiêu 0s):** Ép timer hồi chiêu kỹ năng E, Q, R và bình máu UsableSlot về 0s, xả chiêu liên hoàn không độ trễ.
  - **Bia Tập Đánh Thử Sát Thương (Damage Dummy 10,000 HP):** Sinh quái đứng yên trước mặt, tắt hoàn toàn AI (`EnemyAIBase.enabled = false`), khóa NavMeshAgent, cài đặt 10.000 HP & 0 DEF để test combo, sát thương và Floating Numbers; Nút hồi đầy máu bia và xóa sạch toàn bộ bia.
  - Tăng tốc độ di chuyển siêu tốc (1.0x -> 1.8x -> 2.5x -> 3.5x); Đóng băng toàn bộ AI quái vật; Sinh quái thử nghiệm 1v1.

- [x] **ADM-03: Giao Diện Người Dùng Admin Console UI (`AdminCheatUI.cs`) & Chế Độ Sáng Tạo (Creative Mode 51 Items)**
  - Chuẩn hóa 100% giao diện Dark RPG sang trọng (500x660px) với 5 Tab: Teleport (Scene-aware), World (Day & Cheats), Player (Stats & No CD), Monsters (10k Dummy & AI), Creative (Kho Sáng Tạo).
  - **Cửa Sổ Sáng Tạo (Creative Mode - Toàn bộ 51 Items Game):** Ô tìm kiếm thời gian thực (`TMP_InputField`), 6 nút lọc phân loại nhanh (`ALL`, `WEAPON`, `ARMOR`, `POTION`, `MATERIAL`, `KEY/GOLD`), danh sách ScrollView hiển thị toàn bộ 51 items (bao gồm cả `MonsterGem` và `BossGem` mới thêm) kèm Icon, Tên theo màu Rarity, chỉ số, nút `[ +1 ]` và `[ +Max ]` nhận đồ thẳng vào túi.
  - Mở/đóng đồng bộ với Mini Debug Overlay góc trên-phải (FPS, tọa độ, location, cheat badges), Toast Notifications phản hồi tức thì.

- [x] **ADM-04: Đóng Gói Hoàn Thiện Prefab Admin Cheat Console**
  - Tự động dựng toàn bộ Canvas UI, cài đặt EventSystem, nối dây 100% nút bấm, tự động nạp danh mục 51 items và xuất thành Prefab tái sử dụng: `Assets/Prefabs/Admin/AdminCheatCanvas.prefab`.

- [x] **DEV-01: Tái Cấu Trúc Toàn Diện Hệ Thống Editor & Master Dashboard (`ProjectDashboardEditor.cs`)**
  - Bảng điều khiển trung tâm: `ProjectDashboardEditor` (phím tắt `Ctrl + Alt + D` hoặc menu `Infinite Labyrinth -> 🚀 Master Control Center (Dashboard)`).
  - Thiết kế chuẩn Non-Destructive: Điều hướng Scene nhanh (`LandScene`, `DungeonScene`), truy cập công cụ an toàn, bảo vệ 100% dữ liệu Inspector do người dùng cân chỉnh mà không có nút setup nào gây reset dữ liệu.
  - Triệt tiêu 100% menu rác, trùng lặp trên thanh công cụ Unity: Lưu trữ toàn bộ các script setup cũ vào thư mục `Assets/Scripts/Editor/Archive/` và vô hiệu hóa MenuItems.

---

## 🚩 GIAI ĐOẠN 7: Tối Ưu Hệ Thống Inventory, UI & Vòng Đời Ứng Dụng (Lifecycle & Cleanup)

- [x] **INV-01: Hoạt ảnh chọn Tab phân loại & Phím tắt kỹ năng / UsableSlot**
  - Hiệu ứng nảy phồng (Punch scale animation) khi chuyển tab đồ trong Inventory (TabBar).
  - Phím tắt C dùng bình máu trên màn hình có hoạt ảnh nảy phồng đồng bộ chuột và phím bấm.
  - Áp dụng hoạt ảnh nảy phồng cho 3 icon kỹ năng góc dưới phải (`SkillIconUI`).

- [x] **INV-02: Ô trang bị dược phẩm UsableSlot & Tự động cộng dồn (Auto-Refill On Pickup)**
  - Thêm ô trang bị UsableSlot ở LeftPanel và slot ngoài màn hình (`UsableSlotUI`) có cooldown 2s chung (CDFill).
  - Tự động cộng dồn số lượng dược phẩm nhặt được vào ô UsableSlot đang trang bị trước khi tràn vào túi đồ 30 ô.
  - Sửa lỗi khi tháo đồ (Unequip) không còn kích hoạt nhầm thông báo nhặt đồ (PickupNotification).
  - Nâng cấp cơ chế vứt đồ (Drop): vật phẩm rơi theo quỹ đạo cung parabol, visual 3D vũ khí tương ứng (tỉ lệ scale gọn gàng 0.6x = 75% kích thước ban đầu qua thuộc tính `weaponDropScale`) và ánh sáng glow theo phẩm cấp (Rarity Point Light).
  - Tự động đóng popup thông tin chi tiết (`ItemDetailPopupUI`) khi click chuột ra ngoài khung.

- [x] **FIX-04: Khắc phục lỗi Scene Cleanup Error khi dừng Play Mode (`[LoadingScreenManager]` & `LoadingScreenCanvas`)**
  - Bổ sung cờ `isApplicationQuitting` và bắt sự kiện `Application.quitting` sớm trong `LoadingScreenManager.cs`.
  - Thêm thuộc tính kiểm tra an toàn `HasInstance => !isApplicationQuitting && instance != null`.
  - Trong `LoadingScreenManager.Instance`, `EnsureInstance()` và `EnsureDependencies()`: chặn lập tức việc sinh GameObject nếu `isApplicationQuitting == true`.
  - Trong `InfoUIController.cs`: Thay thế lệnh gọi `.Instance != null` bằng `.HasInstance` trong `OnDisable()` và `Start()`, triệt tiêu hoàn toàn việc sinh GameObject ma khi dừng Play Mode.

- [x] **UI-07: Đồng bộ CanvasGroup cho AdminCheatCanvas & Rarity Visuals cho ItemDetailPopupUI**
  - **AdminCheatUI CanvasGroup Control:** Tự động phát hiện và đồng bộ điều khiển thuộc tính alpha, interactable, blocksRaycasts của rootCanvasGroup khi mở/đóng bằng phím ~ hoặc nút [✕]. Khắc phục triệt để hiện tượng gán CanvasGroup(alpha = 0) lên AdminCheatCanvas khiến menu bị tàng hình khi bật.
  - **ItemDetailPopup Rarity Visuals:** Tự động kết nối RarityBG, RarityBar và container Icon trong ItemDetailPopupUI.cs. Đồng bộ hiển thị dải màu phẩm cấp thời gian thực theo Rarity của vật phẩm đang xem; tự động vô hiệu hóa (SetActive(false)) icon và rarity khi chưa có vật phẩm hoặc khi đóng popup, tránh hiển thị ô vuông trắng rỗng trong Scene.

- [x] **VFX-03: Hiệu Ứng Hồi Máu Healing VFX Khi Uống Máu & Cầu Nguyện Chuông Làng (`PlayerFeedback.cs`, `Healing.prefab`)**
  - Chuẩn hóa cao độ xuất hiện ngang hông `healingVfxOffset: (0, 0.9, 0)` trong `PlayerFeedback.cs`, `Player.prefab` và `CombatVfxSetupEditor.cs` để hiệu ứng ôm trọn vẹn phần thân trên người chơi (thắt lưng, ngực, vai), thay vì bắt đầu ở sát mặt đất bàn chân.
  - Tích hợp `PlayHealingVfx()` trên `PlayerFeedback.cs`: Sinh instance bám theo thân Player, phát hiệu ứng hạt 1.0s, tự động ngắt emission mượt mà và tự dọn dẹp sau 1.4s; tự động fallback `Resources/Healing.prefab`.
  - Kết nối đồng bộ khi người chơi uống bình máu (`InventoryManager.UseItem` / `UseEquippedUsable`) và khi tương tác cầu nguyện hồi phục trước Chuông Thánh Haven (`VillageBellInteractable.OnInteract`).

- [x] **FIX-05: Khắc Phục Lỗi Tháo/Gắn Trang Bị Làm Tăng Máu Hiện Tại (`Health.cs` & `PlayerStats.cs`)**
  - Khắc phục triệt để bug `currentHealth += (maxHealth - oldMax)` trong `Health.SetBonusMaxHealth`: Khi người chơi tháo/gắn trang bị thay đổi Max Health, máu hiện tại được bảo toàn nguyên vẹn (`currentHealth = Mathf.Min(currentHealth, maxHealth)`).
  - Triệt tiêu 100% hiện tượng tháo ra gắn vào vài lần để hồi đầy cây máu miễn phí.
  - Đồng bộ logic bảo toàn thể lực hiện tại trong `PlayerStats.SetBonusMaxStamina`.


---

## 🚩 BỔ SUNG LỊCH SỬ KỸ THUẬT (Cập nhật ngày 26/11/2026)

### GIAI ĐOẠN 4 (Bổ sung & Hoàn thiện Bộ Ba Boss AI)

- [x] **BOSS-06: Thiết Kế & Triển Khai Boss Darkness Ignis (`Boss_DarknessIgnis.prefab`, `DarknessIgnisController.cs`, `IgnisTim`)** *(HOÀN THÀNH)*
  - **Mô Hình & Động Tác (`IgnisTim`):** Sử dụng model `IgnisTim` (`Assets/Characters/Boss/IgnisTim/`) với vũ khí `KiemTim` (`KiemIgnisTim.fbx`) gắn trên `mixamorig:RightHand`; dựng hoạt ảnh `IdleDI.anim` kế thừa từ `IdleRI.anim`.
  - **Animator Controller (`DarkNightAnimator.controller`):** 10 Parameters (`MoveType`, `Speed`, `WalkSpeed`, `MoveX`, `MoveZ`, `HorizontalSlash`, `JumpAttack`, `ComboAttack`, `TeleportSlash`, `Dead`) và 10 States (`IdleDI`, `WalkDN`, `WalkBackDI`, `WalkLeftDI`, `WalkRightDI`, `HorizontalSlashDI`, `JumpAttackDI`, `ComboAttackDI`, `TeleportSlashDI`, `DeadDI`), cross-fade 4 hướng 0.15s.
  - **Bộ Điều Khiển Chiến Đấu (`DarknessIgnisController.cs`):**
    + Sinh tồn: `1200 HP`, `25 DEF`, **không** có cơ chế hóa cuồng Phase 2 ở 50% HP; gỡ bỏ thanh máu World Space theo yêu cầu; giữ nhịp đòn `attackPacingInterval = 4.5s` và Timing Mixup (loại trừ `JumpAttackDI` & `TeleportSlashDI`).
    + *Skill 1 - `HorizontalSlashDI`:* Phóng sóng kiếm ngang `SlashSkill1.prefab` (`DarknessIgnisSlashProjectile.cs`), xuyên mục tiêu 1 lần hit, dmg 50, delay 0.40s.
    + *Skill 2 - `JumpAttackDI`:* Nhảy bổ dậm đất AoE bán kính `2.4m`, dmg 80, khóa pha bay trên không đồng bộ hoàn hảo với `anim.speed` và nổ `Ignis_Jump_Impact.prefab`.
    + *Skill 3 - `ComboAttackDI`:* Chém 4 nhát liên hoàn bám sát Player với `SmoothFaceTarget(p, 180f)` khớp mốc `[0.40s, 0.95s, 1.55s, 2.20s]`, dmg 35/nhát.
    + *Skill 4 - `TeleportSlashDI`:* Chuỗi 5 pha dịch chuyển (`Purple Explosion.prefab` ẩn thân 0.45s $\to$ tái hiện trước mặt Player 1.8m tránh tường $\to$ cắm kiếm nổ AoE bán kính `3.0m`, dmg 85, cd 12s).
  - **Vật Lý Áo Choàng & Đuôi Tóc (`DarknessIgnisClothMotion.cs`):** 11 SpringBones Verlet và 16 Colliders giải phẫu chống xuyên thân.

- [x] **ML-03 & ML-04 (Cập nhật Hoàn thiện Red Ignis & Darkness Ignis ML-Agents ONNX):**
  - **Red Ignis (`RedIgnisAgent.cs`, `RedIgnisBattleArena.cs`):**
    + Chuẩn hóa Spacing `3.5m - 6.5m` và `minStrafeDistance = 2.5m`, `minStrafeDuration = 1.2s`; thêm `jumpAttackMinDistance = 7.0f` (khóa & phạt `-0.8f` nếu dùng JumpAttack ở cự ly gần).
    + Sóng kiếm Chiêu 1 (`35m`) & Chiêu 2 (`32m`) xuyên mục tiêu (`pierceTargets = true`, dùng `HashSet` tránh hit kép).
    + Endless Sparring Rounds: Tự khởi tạo `RedIgnisBattleArena`, tạm ngắt `CharacterController` khi reset tọa độ, đặt `loopTime = false` trên `DeadRI.anim`/`DeadDI.anim`, `BossVictoryDirector.cs` bỏ qua cutscene khi ở chế độ `BattleArena`.
    + Huấn luyện & đóng gói mô hình `Assets/TrainingAI/RedIgnis_Run06/RedIgnisSoulsAI.onnx` (`52,580` steps) gắn lên `Boss_RedIgnis.prefab`.
  - **Darkness Ignis (`DarknessIgnisAgent.cs`, `DarknessIgnisBattleArena.cs`, `DarknessIgnis_PPO.yaml`):**
    + 29 Vector Observations (tọa độ, cự ly, cos/sin, máu & `IsBusy`, 5 slot cooldown, máu/stamina/5 trạng thái/vận tốc Player, 4 raycast tường 12m, tâm sàn, `isPlayerHealingWindow`, `lastUsedSkillIndex` chống spam chiêu).
    + Action Space `[5, 5, 2]` + Action Masking đồng bộ tầm hiệu quả từng kỹ năng (`HorizontalSlash`, `JumpAttack`, `ComboAttack`, `TeleportSlash`) & Timing Mixup `0.35s`.
    + Huấn luyện & đóng gói mô hình `Assets/TrainingAI/DarknessIgnis_Run01/DarknessIgnisSoulsAI.onnx` (`38,272` steps) gắn lên `Boss_DarknessIgnis.prefab`.

---

### GIAI ĐOẠN 5 (Bổ sung Menu, Save System, Quest System, Story Comic & Aggro UI)

- [x] **POL-01: Hệ Thống Menu Hoàn Chỉnh (`MainMenuController.cs`, `SettingsUIController.cs`, `PauseMenuController.cs`):**
  - Hoàn thiện MainMenu (kèm video background động `MainMenuVideoBackground.cs` & truyện tranh mở màn 10 panel `NewGameStoryComicController.cs` + SFX `Assets/Audio/Story/`), Settings URP (RenderScale `0.75-1.0`, ShadowDistance, FXAA/SMAA, Volume Sliders), và PauseMenu phím Esc.
- [x] **SAVE-01: Hệ Thống Lưu & Nạp Tiến Trình Game (`SaveManager.cs`, `SaveData.cs`):**
  - Lưu trữ JSON an toàn dữ liệu `CurrentDay`, `CurrentFloor`, EXP/Level/Điểm Tiềm Năng, Vàng, Túi đồ 30 ô & Trang bị, Trạng thái Quest.
- [x] **QUEST-01: Hệ Thống Nhiệm Vụ & Bia Tập Đánh Làng Haven (`QuestManager.cs`, `QuestData.cs`, `QuestGiverInteractable.cs`):**
  - Hệ thống nhận/trả nhiệm vụ qua NPC (`QuestListUI.cs`, `QuestSelectedDetailsUI.cs`, `QuestWaypointMarkerUI.cs`, `QuestLocationTrigger.cs`, icon bản đồ `Quest.png`/`QuestCompleted.png`), kèm SFX nhận/hoàn thành quest và `training_dummy.prefab` tại làng để thử sát thương.
- [x] **POL-06: Chỉ Báo Quái Aggro & Thanh Poise Boss (`EnemyAggroIndicatorUI.cs`, `BossHUDController.cs`):**
  - Hiển thị biểu tượng cảnh báo khi quái phát hiện truy đuổi (`MonsterAgro.png`); nâng cấp `BossHUDController` (`BossCanvas.prefab`) hiển thị thanh chịu đòn Poise Boss (`Boss_Poise_Fill.png`).

---

### GIAI ĐOẠN 8: Xuất Bản Nền Tảng Android & Tối Ưu Di Động (Hoàn thành 100%)

- [x] **AND-01: Hệ Thống Điều Khiển Cảm Ứng Di Động (`FloatingJoystick.cs`, `MobileActionButton.cs`, `MobileCameraTouchZone.cs`, `MobileControlsManager.cs`):**
  - Floating Joystick góc trái; Cụm nút Attack (Tap combo / Hold gồng), Roll/Sprint (Hold > 0.25s tự giữ Sprint Lock miễn là còn đẩy Joystick), Parry, Jump, Target Lock; Vùng xoay Camera đa điểm nửa phải; Đóng gói `MobileControlsCanvas.prefab` tự ẩn/hiện theo nền tảng.
- [x] **AND-02: Thích Ứng Giao Diện & Tương Tác Di Động (`SafeAreaFitter.cs`, `MobileTopToggles.cs`, `InteractionSlotClickHandler.cs`):**
  - Tương tác chạm trực tiếp danh sách `InteractionListUI` (SortingOrder 20, tách Tap nhặt đồ/nói chuyện NPC vs Hold cổng 2.0s); Cụm nút góc trên (Inventory, Map với Pinch-Zoom & 1-finger Pan, Pause); Nút `[X]` đóng 4 cửa sổ chính & khử lỗi dính màu nút; `SafeAreaFitter.cs` thích ứng tai thỏ/nốt ruồi và `ResetAllStates()` chống trôi nhân vật khi mở modal.
- [x] **AND-03: Cấu Hình Môi Trường & Thiết Lập Android Player Settings:**
  - Unity 6 `AndroidPlayer`, Package `com.tapcodedienloan.infinitelabyrinth`, Min SDK API 26 (Android 8.0+), `IL2CPP`, `ARM64`, Khóa xoay ngang (`LandscapeLeft`/`LandscapeRight`), URP `Mobile_RPAsset` (RenderScale 0.8, 1 shadow cascade), `Assets/Plugins/Android/AndroidManifest.xml`.
- [x] **AND-04: Xuất Bản File APK & Hiệu Chỉnh Trải Nghiệm Thiết Bị Thật:**
  - Đồng bộ anchor tâm `(0.5, 0.5)` cho `FloatingJoystick` sửa lỗi trôi visual; Cố định tỷ lệ 16:9 (`androidMaxAspectRatio: 1.777778`, Viewport Rect Pillarbox trên `ThirdPersonCamera.cs`, Canvas Match Height = 1.0) chống bẹp UI trên màn hình 20:9 (`2400x1080`).
