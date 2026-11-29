# CHƯƠNG 3: PHÂN TÍCH VÀ THIẾT KẾ HỆ THỐNG

Chương này trình bày toàn diện quá trình phân tích yêu cầu, kiến trúc tổng thể và thiết kế chi tiết các phân hệ cốt lõi của trò chơi hành động nhập vai *Infinite Labyrinth*. Trên cơ sở nền tảng lý thuyết đã trình bày ở Chương 2, hệ thống được thiết kế theo nguyên tắc phân tách trách nhiệm (Separation of Concerns) và hướng dữ liệu (Data-Driven Design), bảo đảm sự liên kết chặt chẽ giữa ba trụ cột: vòng lặp trò chơi Roguelite xuyên cảnh, phân hệ sinh hầm ngục tự động (PCG) đa tầng không xung đột hình học, và phân hệ trí tuệ nhân tạo Trùm ứng dụng học tăng cường sâu (PPO) theo kiến trúc *Body – Brain* tách biệt.

---

## 3.1. Đặc tả yêu cầu và Vòng lặp trò chơi cốt lõi (Core Game Loop)

### 3.1.1. Đặc tả yêu cầu và luồng trải nghiệm tổng thể

*Infinite Labyrinth* được thiết kế dưới dạng trò chơi hành động nhập vai 3D góc nhìn thứ ba (3D Action RPG Roguelite) hỗ trợ đa nền tảng (Windows PC và Android). Yêu cầu chức năng và phi chức năng của hệ thống được xác định nhằm giải quyết đồng thời tính tái chơi của nội dung hầm ngục, chiều sâu chiến thuật chiến đấu kiểu Souls-like và khả năng vận hành ổn định theo thời gian thực:

* **Yêu cầu chức năng:** Hệ thống phải cung cấp chu trình chơi khép kín gồm màn hình khởi động (`MainMenuScene`), khu vực chuẩn bị an toàn tại Làng Haven (`LandScene`), và khu vực chinh phạt hầm ngục sinh tự động (`DungeonScene`). Người chơi có thể nhận và trả nhiệm vụ, giao dịch với NPC Cửa hàng, cường hóa và chế tạo trang bị tại Lò rèn, thám hiểm hầm ngục đa tầng, chiến đấu với quái vật theo đội hình cùng bộ ba Trùm ngẫu nhiên được điều khiển bởi mô hình học tăng cường `.onnx`, cũng như lưu và nạp toàn bộ tiến trình nhân vật dưới dạng JSON.
* **Yêu cầu phi chức năng:** Pipeline sinh hầm ngục phải bảo đảm tính liên thông $100\%$ từ điểm xuất phát đến phòng Tế Đàn chứa chìa khóa và Đấu trường Boss, không phát sinh vật cản chồng lấn lối đi hay lỗi lưới dẫn đường (NavMesh). Trò chơi cần duy trì tốc độ khung hình ổn định trên PC và tương thích giao diện cảm ứng, vùng an toàn màn hình (Safe Area) cùng tỷ lệ chuẩn 16:9 trên thiết bị di động Android.

Luồng trải nghiệm tổng thể của người chơi được phân tách thành ba Scene chính, được tóm tắt trong Bảng 3.1.

**Bảng 3.1.** *Phân bổ chức năng và thành phần kiến trúc qua ba Scene chính của hệ thống*

| Tên Scene | Vai trò trong luồng trải nghiệm | Thành phần điều phối chính | Dữ liệu & Tiện ích cốt lõi |
| :--- | :--- | :--- | :--- |
| `MainMenuScene` | Điểm khởi đầu ứng dụng; chọn New Game, Continue, cài đặt đồ họa/âm thanh và thoát game | `MainMenuController`, `MainMenuVideoBackground`, `SettingsUIController`, `NewGameStoryComicController` | Video nền động, xem trước tệp lưu (`SavePreviewInfo`), chuỗi truyện tranh mở màn 10 khung (`Panel1` – `Panel10`), thiết lập URP |
| `LandScene` | Khu vực trung tâm an toàn (Làng Haven) để chuẩn bị trước và sau mỗi chuyến thám hiểm | `VillageBellInteractable`, `ShopUIController`, `BlacksmithUIController`, `QuestGiverInteractable`, `TrainingDummyController`, `PortalController` | Chuông Thánh hồi $100\%$ HP/Stamina/Spirit, 2 NPC Shop, Thợ rèn cường hóa/chế tạo, NPC giao nhiệm vụ, Bia tập đánh, Cổng dịch chuyển, `VillageMapManager` |
| `DungeonScene` | Khu vực chiến đấu chính với bản đồ hầm ngục PCG đa tầng và Đấu trường Trùm | `DungeonManager`, `BSPGenerator`, `DungeonRenderer`, `DungeonPropDecorator`, `ProceduralEnemySpawner`, `AttackTokenDirector`, `BossIntroDirector`, `BossVictoryDirector` | Hầm ngục nhiều tầng (sàn trệt 8m, gác lửng 16m, phòng Boss 24m), rương báu/thùng gỗ tương tác, bẫy nhịp độ chiến đấu và xoay vòng 3 Boss ML-Agents |

Trong `MainMenuScene`, khi người chơi chọn bắt đầu mới (*New Game*), `NewGameStoryComicController` kích hoạt chuỗi truyện tranh mở màn gồm 10 khung tranh (`steps` với 10 `ComicPanelStep`) kết hợp hiệu ứng chuyển cảnh, rung khung ở khung va chạm (`Panel 4`) và âm thanh đồng bộ qua `AudioManager` trước khi chuyển sang `LandScene` thông qua màn hình tải bất đồng bộ `LoadingScreenManager`. Nếu người chơi chọn tiếp tục (*Continue*), `SaveManager.LoadAndApplySave()` đọc tệp `savegame.json` để khôi phục toàn bộ trạng thái trước khi nạp Scene mục tiêu.

### 3.1.2. Thiết kế vòng lặp Ngày/Tầng (`GameManager`)

Trạng thái tiến trình toàn cục của *Infinite Labyrinth* được điều hành bởi lớp Singleton tồn tại xuyên suốt vòng đời ứng dụng là `GameManager` (`DontDestroyOnLoad`). Hai biến trạng thái trung tâm là `currentDay` (số ngày thế giới, khởi điểm bằng $1$) và `currentFloor` (số tầng hầm ngục đang chinh phục, khởi điểm bằng $1$). Ngoài ra, `GameManager` còn bảo lưu `savedHealth`, `savedSpirit` và `playTimeSeconds` để duy trì sự liên tục sinh tồn của người chơi khi dịch chuyển giữa các tầng hầm ngục hoặc chuyển đổi Scene.

```mermaid
flowchart TD
    Menu["MainMenuScene<br/>New Game (10 Panel Comic) / Continue (SaveData)"] --> Haven["LandScene: Làng Haven (Day N)<br/>Chuông Thánh, 2 Shop, Lò Rèn, Quest, Dummy"]
    Haven -->|"Giữ tương tác Cổng Dịch Chuyển"| Loading["LoadingScreenManager (2 Pha)<br/>Nạp DungeonScene & Sinh PCG Time-Slicing"]
    Loading --> Explore["DungeonScene (Floor K)<br/>Khám phá phòng BSP, Gác lửng, Shrine Key, Mở rương"]
    Explore -->|"Mở Đại Môn Boss (BossGateController)"| BossFight["Đấu trường Bắc: Đối đầu 1 trong 3 Boss<br/>(Ice Golem / Red Ignis / Darkness Ignis)"]
    Explore -->|"HP <= 0 (Tử trận)"| Dead["DeadScreenUIController (YOU DIED)<br/>AdvanceDay() -> Day N+1"]
    BossFight -->|"HP <= 0 (Tử trận)"| Dead
    Dead -->|"RespawnAtVillage()"| BellRespawn["Hồi sinh tại Chuông Thánh Làng Haven<br/>Hồi 100% HP/Stamina/Spirit & Lưu Save"]
    BellRespawn --> Haven
    BossFight -->|"Hạ Boss -> BossVictoryDirector"| VictoryChoice["VictoryPortalUI: Chọn hướng đi"]
    VictoryChoice -->|"Về Làng (Bảo toàn tài sản)"| ReturnTown["Quay về Cổng Làng, AdvanceDay() -> Day N+1<br/>Tự động Auto-Save"]
    ReturnTown --> Haven
    VictoryChoice -->|"Xuống Tầng Kế (AdvanceFloor)"| NextFloor["Tăng Floor K -> K+1<br/>Giữ nguyên HP & Spirit hiện tại"]
    NextFloor --> Loading
```

**Hình 3.1.** *Sơ đồ vòng lặp trò chơi cốt lõi (Core Game Loop) và chuyển trạng thái Ngày/Tầng qua `GameManager`*

Cơ chế điều phối vòng lặp Ngày/Tầng trên Hình 3.1 vận hành theo hai nhánh hệ quả rõ ràng:

1. **Nhánh tiến tầng trong hầm ngục (`AdvanceFloor()`):** Khi đánh bại Boss ở tầng $K$, `BossVictoryDirector` sinh rương phần thưởng đặc thù và Cổng Chiến Thắng trên Bục Đá. Nếu người chơi chọn đi tiếp qua `VictoryPortalUI`, `GameManager.AdvanceFloor()` tăng `currentFloor` lên $K+1$ và kích hoạt lại `LoadingScreenManager` để nạp `DungeonScene` mới. Lúc này, máu và thần lực (Spirit) hiện tại của người chơi được giữ nguyên xuyên tầng thông qua `savedHealth` và `savedSpirit`, buộc người chơi phải quản lý tài nguyên dược phẩm hợp lý qua nhiều tầng liên tiếp.
2. **Nhánh quay về Làng Haven hoặc tử trận (`AdvanceDay()`):** Khi người chơi chọn quay về làng qua cổng hoặc tử trận (`RespawnAtVillage()`), hệ thống giữ nguyên trang bị, vàng, cấp độ và kinh nghiệm đã thu thập, đồng thời gọi `AdvanceDay()` (chống trùng lặp qua cờ `dayAdvancedForCurrentTrip`) để tăng `currentDay` lên $N+1$ và tự động gọi `SaveManager.SaveGame()`. Riêng trong trường hợp tử trận, `RespawnAtVillageRoutine()` đưa nhân vật về đứng trước Chuông Thánh (`bell`), hồi phục $100\%$ HP, Stamina, Spirit và tái kích hoạt toàn bộ thành phần điều khiển. Việc bảo lưu số tầng `currentFloor` khi trở về làng giúp người chơi chuẩn bị trang bị tại Lò rèn hoặc Cửa hàng trước khi tiếp tục thử thách ở tầng sâu đã mở. Ngoài ra, trên thiết bị di động, `OnApplicationPause(bool)` cũng kích hoạt lưu tiến trình an toàn nhằm tránh mất dữ liệu khi hệ điều hành thu hồi tiến trình nền.

### 3.1.3. Kiến trúc dữ liệu xuyên cảnh và ScriptableObject

Để tách biệt hoàn toàn logic xử lý khỏi dữ liệu thiết kế game (Data-Driven Architecture), toàn bộ thực thể cấu hình tĩnh của *Infinite Labyrinth* được đóng gói thành các tài sản `ScriptableObject` độc lập. Cách tổ chức này cho phép cân chỉnh thông số kinh tế, công thức chế tạo hay nhiệm vụ trực tiếp trong Unity Inspector mà không cần chỉnh sửa mã nguồn C#:

* **`ItemData` (`Assets/ScriptableObjects/Items/`):** Lưu trữ 62 tài sản định danh vật phẩm (`id`, `itemName`, `itemType`, `rarity`, `icon`, `worldModelPrefab`, chỉ số cơ bản `bonusAttack`, `bonusDefense`, `bonusHealth`, `bonusStamina`, `goldValue`, `maxStackSize`).
* **`CraftingRecipe` (`Assets/ScriptableObjects/Crafting/`):** Lưu trữ 18 công thức chế tạo trang bị tại Lò rèn gồm vật phẩm đầu ra, chi phí vàng và danh sách nguyên liệu yêu cầu.
* **`ShopData` (`Assets/ScriptableObjects/Shop/`):** Lưu trữ 2 danh mục hàng hóa độc lập cho hai NPC Cửa hàng tại Làng Haven (`EquipmentShopData` và `SuppliesShopData`) kèm giới hạn tồn kho theo ngày.
* **`QuestData` (`Assets/Resources/Quests/`):** Lưu trữ 19 tài sản nhiệm vụ (3 nhiệm vụ chính tuyến và 16 nhiệm vụ phụ) định nghĩa loại mục tiêu (`QuestObjectiveType`), đối tượng tiêu diệt (`QuestEnemyType`), điều kiện ngày/nhiệm vụ tiền đề, thoại NPC và phần thưởng.
* **`BlacksmithUpgradeConfig`:** Lớp cấu hình tĩnh quy định hệ số cường hóa đa chiều từ cấp $+0$ đến $+5$ và quy tắc ánh xạ nguyên liệu đặc thù theo phẩm cấp.
* **`LoadingScreenData` (`Assets/Resources/LoadingScreenData.asset`):** Chứa danh sách các mẹo chơi ngẫu nhiên hiển thị trong lúc tải hầm ngục.

---

## 3.2. Thiết kế phân hệ Sinh hầm ngục tự động (Dungeon PCG Architecture)

Hệ thống sinh hầm ngục trong *Infinite Labyrinth* được tổ chức thành một dây chuyền (Pipeline) bốn pha tuần tự, kết hợp chặt chẽ giữa lý thuyết phân chia không gian, phân tích đồ thị và tối ưu hóa kết xuất thời gian thực.

```mermaid
flowchart LR
    P1["Pha 1: BSPGenerator<br/>- Neo Boss Room (26..30 tiles) & Đại lộ 40m<br/>- Vùng đệm startRoomMinGapTiles<br/>- Đệ quy SplitMainDungeon & ConnectCorridors"] --> P2["Pha 2: DungeonRoomAnalyzer<br/>- BuildRoomAdjacency (thẳng, L, Z)<br/>- RunBFS tính graphDistance<br/>- Gán Start, Shrine, Treasure, Boss, Mezzanine (8m/16m/24m)"]
    P2 --> P3["Pha 3: DungeonRenderer & DungeonPropDecorator<br/>- Perlin Noise sàn & tường cao độ<br/>- Facade 6 RoomTheme, 8 Wall & 5 Prop Templates<br/>- forbiddenTiles, PoissonDiskSampler & Chọn ngẫu nhiên 3 Boss<br/>- DungeonStaticPropCombiner + NavMeshModifier"]
    P3 --> P4["Pha 4: NavMesh & ProceduralEnemySpawner<br/>- BakeAndValidateNavMesh() đồng bộ<br/>- Sinh biệt đội 4 cấp (Solo..Quad)<br/>- Nắn NavMesh.SamplePosition & AttackTokenDirector"]
```

**Hình 3.2.** *Pipeline sinh hầm ngục PCG bốn pha từ phân chia không gian đến sinh quái vật*

### 3.2.1. Thiết kế sinh cấu trúc không gian (`BSPGenerator`)

Dựa trên cơ sở lý thuyết về phân chia không gian nhị phân đã trình bày ở Mục 2.1.1 [7], `BSPGenerator` quy hoạch không gian hầm ngục trên lưới rời rạc có kích thước vùng chính $50 \times 50$ ô (`mapWidth = 50`, `mapHeight = 50`) kết hợp vùng đệm phòng khởi đầu phía Nam `startRoomHeight = 15` với kích thước mỗi ô `tileSize = 2m` (tương ứng kích thước thế giới thực $100\text{m} \times 130\text{m}$). Thiết kế này giải quyết triệt để hai bài toán kinh điển của thuật toán BSP thuần túy là kiểm soát vị trí phòng Trùm và tránh xung đột tại điểm xuất phát của người chơi:

1. **Neo Đấu trường Boss và Đại lộ Boss ở cực Bắc:** Thay vì để phòng Boss xuất hiện ngẫu nhiên tại một nút lá có diện tích bất định, `Generate()` trực tiếp khởi tạo `bossRoomBounds` nằm chính giữa theo trục $X$ và neo sát biên Bắc của bản đồ, với kích thước `bRoomW` và `bRoomH` nằm trong khoảng $26 \dots 30$ ô ($52\text{m} \times 52\text{m}$ đến $60\text{m} \times 60\text{m}$). Phía Nam phòng Boss là Đại lộ Boss (`bossCorridor`) có độ dày `bossCorridorThickness = 6` ô ($12\text{m}$) và chiều dài `minBossCorridorLength = 20` ô (giới hạn trong $[16, 22]$ ô, mặc định $40\text{m}$), cắm lấn vào lòng phòng Boss $2$ ô (`avenueBossOverlap = 2`) để triệt tiêu khe hở hình học và khe hở hiển thị trên bản đồ.
2. **Bảo vệ vùng đệm cửa khởi đầu và tách nhánh Main Dungeon:** Toàn bộ cây BSP cho các phòng thường (`mainDungeonRoot`) bị giới hạn tung độ từ `minDungeonY` đến biên Nam của Đại lộ Boss (`aveY`). Trong đó, `minDungeonY` được tính từ tọa độ cửa khởi đầu `startDoorMarker` cộng thêm vùng đệm an toàn `startRoomMinGapTiles = 4` (tối thiểu $8\text{m}$), bảo đảm không có phòng nào sinh chồng lên hoặc quá sát cửa vào. Nhánh `mainDungeonRoot` được chia đệ quy bởi `SplitMainDungeon()` với `minNodeSize = 11`, tỷ lệ cắt `cutChance = 0.95` và ràng buộc tỷ lệ khung hình ($width / height \ge 1.25$ thì ưu tiên cắt dọc và ngược lại) để tránh sinh ra các phòng quá dẹt. Kích thước mỗi phòng lá nằm trong khoảng `minRoomSize = 6` đến `maxNormalRoomSize = 16` với khoảng lề `roomPadding = 1`.
3. **Chiến lược nối hành lang thông minh (`FindClosestRoomToSplit`):** Các cài đặt BSP cổ điển thường nối tâm hình học của hai nút con anh em, dễ tạo ra các hành lang dài xuyên qua nhiều phòng khác. Để khắc phục, `CreateCorridors()` gọi `FindClosestRoomToSplit()` tìm hai phòng lá nằm gần đường biên cắt `splitVal` nhất từ hai nhánh trái/phải. Nếu hai phòng có khoảng giao thoa tọa độ theo trục vuông góc với đường cắt (`overlapMin <= overlapMax`), hệ thống ép sinh một đoạn hành lang thẳng nối trực tiếp qua trung điểm phần giao thoa đó. Ngược lại, hệ thống sinh hành lang gấp khúc chữ L/Z gồm 3 đoạn qua đường biên `splitVal` với khoảng tách tối thiểu giữa hai điểm bẻ góc là `minSep = corridorThickness + 2` ($4$ ô), loại bỏ hiện tượng chồng đè khối nối. Sau cùng, `ConnectGrandBossAvenue()` nối Đại lộ Boss vào phòng gần nhất phía Bắc của Main Dungeon, và `ConnectStartRoom()` nối cửa khởi đầu vào mép dưới của phòng `startRoomBounds` (ưu tiên phòng gần và thẳng trục $X$ nhất).

### 3.2.2. Thiết kế phân tích đồ thị và kiến trúc đa tầng (`DungeonRoomAnalyzer`)

Sau khi `BSPGenerator` hoàn tất lưới `mapGrid`, lớp tĩnh `DungeonRoomAnalyzer` tiếp nhận `DungeonData` để chuyển đổi dữ liệu hình học phẳng thành đồ thị cấu trúc và thiết kế không gian 3D nhiều tầng:

* **Xây dựng đồ thị kề (`BuildRoomAdjacency`) và duyệt BFS (`RunBFS`):** Khác với đồ thị cây thuần túy, hành lang nối giữa các phòng có thể ở dạng thẳng 1 đoạn, chữ L 2 đoạn, hoặc chữ Z 3 đoạn. Do đó, `BuildRoomAdjacency()` lập đồ thị giao tiếp giữa các đoạn hành lang mở rộng 1 ô (`expandedCorridors`), sau đó dùng phép duyệt BFS cục bộ trên chuỗi hành lang trung gian để xác định chính xác tập cạnh nối hai phòng $G = (V, E)$, đồng thời bổ sung cạnh nối trực tiếp giữa `bossRoom` và `bossPrevRoom`. Tiếp theo, thuật toán `RunBFS()` [7] xuất phát từ `startRoom` (`graphDistance = 0`) lan truyền khoảng cách bước nhảy tối thiểu đến mọi phòng trong hầm ngục, xác định `bossPrevRoom` (tiền sảnh Đấu trường có trần cao `8f`, không sinh gác lửng để giữ tầm nhìn thoáng hướng vào Đại lộ Boss), gán trần `ceilingHeight = 24f` ($24\text{m}$) cho `bossRoom` và bố trí 4 cột chống trời cách tường 4 ô (`8m`) làm vật che chắn chiến thuật.
* **Phân bổ phòng chức năng (`SetupRoomArchetypes`):** Từ bảng khoảng cách `graphDistance` và bậc đỉnh $deg(v)$ trong `adjacency`, các phòng được phân loại theo thứ tự ưu tiên:
  1. **Phòng Tế Đàn Chìa Khóa (`RoomType.Shrine`):** Ưu tiên tuyệt đối phòng nhánh cụt ($deg(v) \le 1$) có `graphDistance` lớn nhất (khuyến khích người chơi thám hiểm sâu vào mê cung trước khi quay lại mở Đại Môn Boss).
  2. **Phòng Kho Báu (`RoomType.Treasure`):** Duyệt qua các phòng nhánh cụt còn lại theo xác suất `deadEndTreasureChance = 0.75` ($75\%$); nếu chưa đạt ngưỡng tối thiểu `minTreasureRooms = 3`, hệ thống bổ sung từ tập nhánh cụt dự phòng (`failedDeadEnds`).
  3. **Phòng Gác Lửng (`RoomType.Mezzanine`) và Phòng Thường (`RoomType.Normal`):** Các phòng đạt kích thước tối thiểu `minRoomSize = 10` (trong `MezzanineSettings`) có xác suất `spawnChance = 0.55` được nâng trần lên `ceilingHeight = 16f` ($16\text{m}$) và bổ sung sàn gác lửng tầng 2 ở cao độ `mezzanineHeight = 8f` ($8\text{m}$). Phòng `Shrine` và `Treasure` đủ kích thước cũng có thể sinh kèm gác lửng.
* **Thiết kế gác lửng 3 hình thái và thuật toán đặt cầu thang né cửa:** Đối với các phòng có `hasMezzanine = true`, phương thức `CalculateMezzanineLayout()` luôn neo sàn gác lửng áp sát tường Bắc (`MezzanineWallSide.North`) và lựa chọn một trong ba hình thái kiến trúc theo trọng số: chữ nhật (`Rectangle`, `rectangleChance = 0.25`), chữ L (`LShape`, `lShapeChance = 0.45`) hoặc chữ U (`UShape`, `uShapeChance = 0.30`). Để bảo đảm nhân vật và quái vật không bị kẹt cầu thang trước cửa ra vào, `AddCandidateIfValid()` kiểm tra hai ô chiếu nghỉ trên gác lửng, bảo đảm chân thang cách tường Nam ít nhất $1$ ô (`candLandingY - 5 >= b.y`), loại bỏ vị trí đối diện trực tiếp cửa tường Bắc, và tính khoảng cách Manhattan nhỏ nhất tới mọi cửa phòng qua `GetMinDoorDistance()`. Cuối cùng, `PickBestStairCandidate()` lọc các ứng viên đạt ngưỡng an toàn `dist >= 3` ô ($6\text{m}$) và ưu tiên đặt cầu thang đứng độc lập tách khỏi tường bên (`isFreestanding`) với xác suất `freestandingStairChance = 0.80`. Cầu thang được bố trí gồm 2 nhịp chuẩn tỷ lệ nhân vật (nhịp dưới từ $0\text{m} \to 4\text{m}$ và nhịp trên từ $4\text{m} \to 8\text{m}$), đồng thời xóa 4 ô sàn gác lửng phía trên khoảng không thang và đặt các cột đỡ cách nhau tối thiểu `minPillarDistance = 6` ô ($12\text{m}$).

### 3.2.3. Thiết kế hệ thống trang trí, bố trí Boss ngẫu nhiên và vật thể tương tác (`DungeonPropDecorator`)

Để tránh tình trạng một lớp đơn lẻ phình to khó bảo trì (God Class), phân hệ trang trí đạo cụ `DungeonPropDecorator` được thiết kế theo mẫu kiến trúc **Facade Orchestrator**, phân tách trách nhiệm thành 6 tệp `partial class` phối hợp cùng 1 lớp tiện ích gộp Mesh tĩnh (tổng cộng 7 thành phần mã nguồn):

1. `DungeonPropDecorator.cs`: Lớp điều phối trung tâm, quản lý 6 chủ đề phòng, hàm `DecorateDungeonRoutine()` (phân mảnh thời gian theo từng phòng), quy trình trang trí Đấu trường Boss (`DecorateBossRoom()`), dựng Đại Môn Boss (`SpawnBossGate()`), Bục Đá và xoay vòng ngẫu nhiên Bộ ba Boss (`SpawnBossArenaEntities()`, `SelectRandomBossPrefab()`).
2. `DungeonPropDecorator.Spatial.cs`: Thực thi `BuildForbiddenTiles()` đánh dấu vùng cấm đặt đồ (vùng quanh cửa bán kính 1 ô, đường dẫn Manhattan từ mọi cửa về tâm phòng, vùng cầu thang và 2 ô chiếu nghỉ tầng 2), hàm `HasSolidWall()` kiểm tra vách tường đặc trước khi gắn đuốc/cờ, và chọn bộ cờ đồng màu theo `room.id`.
3. `DungeonPropDecorator.Templates.cs`: Quản lý 8 cụm tường tàn tích (`Assets/Prefabs/Dungeon/Templates/Walls`) và 5 cụm tiểu cảnh đạo cụ (`Assets/Prefabs/Dungeon/Templates/Props`), tính toán hộp bao xoay theo 4 góc $0^\circ, 90^\circ, 180^\circ, 270^\circ$ (`TryPlaceTemplate()`), tách các nguồn sáng/hạt lửa sang `lightsGroup` để không bị xóa khi gộp Mesh, kích hoạt sinh vật thể tại các Socket gắn sẵn (`[Loot_Barrel_Socket]`, `[Loot_Chest_Socket]`, `[Key_Socket]`) và khóa cứng vùng chiếm dụng vào `forbiddenTiles`. Ngoài ra, phòng `Shrine` luôn được ép sinh cụm tế đàn `wallset_shrine` chứa Chìa Khóa Hầm Ngục (`dungeon_key`).
4. `DungeonPropDecorator.Lighting.cs`: Bố trí đuốc tường, đuốc sàn (có độ nâng `floorTorchYOffset = 0.5f` chống lún chân đế) và đuốc hành lang mỗi `corridorTorchSpacing = 8` ô, gắn `DungeonLightOptimizer` để cắt giảm ánh sáng/bóng đổ theo cự ly.
5. `DungeonPropDecorator.Mezzanine.cs`: Trang trí đồng bộ nội thất, cờ hiệu, khiên kiếm và rương trên gác lửng tại đúng cao độ sàn `8.0m`.
6. `DungeonPropDecorator.Furniture.cs`: Bố trí nội thất áp tường, bàn ghế trung tâm, tiểu cảnh góc phòng, rác sàn theo mật độ cấu hình, rương báu tầng trệt và hệ thống cụm thùng gỗ đập được (`DecorateBreakableBarrels`). Khi sinh cụm thùng gỗ trên mặt sàn tầng 1, hệ thống áp dụng thuật toán Bridson qua `PoissonDiskSampler` [1] với khoảng cách tối thiểu `barrelClusterMinDistance = 4.0m` và hàm ràng buộc `isPositionAllowed` (loại trừ `forbiddenTiles` và vùng gác lửng `IsInMezzanine`), sau đó sinh ngẫu nhiên dạng cụm (`Solo` $30\%$, `Pair` $50\%$, `Trio` $20\%$) cùng trọng số loại thùng (`Small` $58\%$, `Medium` $30\%$, `Large` $12\%$).
7. `DungeonStaticPropCombiner.cs`: Gộp toàn bộ `MeshFilter` của đồ tĩnh trong từng phòng theo từng `Material` thành một Mesh 32-bit duy nhất (`IndexFormat.UInt32`), tắt `shadowCastingMode` cho các nhóm đồ tĩnh không cần đổ bóng riêng và tự động lọc bỏ `MeshCollider` đối với cờ vải, chai lọ, đĩa chén và đá vụn nhỏ nhằm giảm tải PhysX. Những khối tĩnh có va chạm được gắn `NavMeshModifier` với `area = 1` (*Not Walkable*). Các đối tượng tương tác (`Interactables`: thùng gỗ, rương báu, chìa khóa, bục Boss) được tách riêng khỏi nhóm gộp Mesh nhưng vẫn được gắn `NavMeshModifier (Not Walkable)` qua `EnsureNavMeshObstacleModifier()` trước bước `BakeAndValidateNavMesh()`, bảo đảm quái vật đi vòng qua vật cản tự nhiên thay vì xuyên qua bàn ghế hay thùng gỗ.

Hệ thống trang trí áp dụng 6 chủ đề phòng (`RoomTheme`) luân phiên theo công thức `room.id % 6` (riêng `startRoom`, `keyRoom` và `bossRoom` cố định dùng `GrandHall`): *Barracks* (trại lính), *ArmoryStorage* (kho quân nhu), *LibraryStudy* (thư viện nghiên cứu), *RuinsAbandoned* (phế tích hoang tàn), *GrandHall* (đại sảnh nghi lễ) và *DiningQuarters* (phòng ăn).

Tại Đấu trường Boss phía Bắc, `DecorateBossRoom()` giữ trống $100\%$ lòng sàn chiến đấu, bố trí nguồn sáng giếng trời `BossArena_Moonlight` chiếu từ độ cao `24m`, 4 vạc lửa `Cauldron_Fire` đặt lệch tâm $2.8\text{m}$ trước 4 cột trụ, hai hàng đuốc dọc Đại lộ Boss và Đại Môn Phong Ấn (`BossGate` phóng đại `2.5x`, khóa bằng chìa khóa từ phòng `Shrine`). Để tạo sự đa dạng giữa các tầng hầm ngục, hàm `SelectRandomBossPrefab()` lựa chọn ngẫu nhiên một trong ba Boss (`Boss_IceGolem`, `Boss_RedIgnis`, `Boss_DarknessIgnis`) từ danh sách `bossCharacterPrefabs`. Khi cờ `avoidConsecutiveDuplicateBoss = true`, hàm đối chiếu tên Boss vừa sinh ở tầng trước (`lastSpawnedBossName`) và loại bỏ khỏi danh sách ứng viên ở tầng kế tiếp (khi bể Boss có nhiều hơn 1 phần tử). Tiếp đó, `SpawnBossAtPedestal()` định vị thực thể Boss theo từng dòng nhân vật trên `BossPedestal`: `Ice Golem` được đặt trên đỉnh bục cao $12\text{m}$ thông qua `[Boss_Socket]`, trong khi hai biến thể kiếm sĩ `Red Ignis` và `Darkness Ignis` được đặt trên đầu cầu thang bên trái bục qua `[Ignis_Start_Socket]` và hướng mặt về `[Ignis_Landing_Socket]`, đồng thời gọi `SetStandbyOnPedestal(true)` để chờ cắt cảnh mở màn.

### 3.2.4. Thiết kế sinh quái theo biệt đội và điều phối lượt đánh

Phân hệ sinh quái `ProceduralEnemySpawner` tổ chức các điểm đụng độ dựa trên mô hình biệt đội chiến thuật (Squad-based Spawning) nhằm tránh việc rải quái đơn lẻ rời rạc:

* **Phân tầng và loại bỏ vùng an toàn:** `SpawnSquadsInRoom()` tuyệt đối không sinh quái trong phòng Trùm (`data.bossRoom` / `RoomType.Boss`). Đối với các phòng còn lại (bao gồm cả `Start Room` nhằm tạo nhịp giao tranh sớm ngay khi người chơi bước vào hầm ngục), số lượng đội hình được quyết định theo diện tích phòng (ngưỡng `largeRoomTileThreshold = 160` ô hoặc kích thước $\ge 13 \times 13$): sàn trệt phòng thường sinh $1 \dots 2$ đội (`minGroundSquadsStandard..maxGroundSquadsStandard`), phòng lớn sinh $2 \dots 3$ đội; trên gác lửng tầng 2 sinh $1$ đội (phòng thường) hoặc $1 \dots 2$ đội (phòng lớn). Phòng `Treasure` luôn có đội bảo vệ mặc định cỡ `Quad` (4 quái, kèm $1 \dots 2$ xạ thủ trên gác lửng nếu có), và phòng `Shrine` có đội bảo vệ `Trio` hoặc `Quad`.
* **4 cấp đội hình và 4 loại quái Skeleton:** Kích thước đội hình `SquadSize` được bốc theo phân phối trọng số (`Solo` $15\%$, `Duo` $40\%$, `Trio` $30\%$, `Quad` $15\%$), phối hợp 4 loại quái gồm 2 cận chiến (`SkeletonWarriorAI` mang khiên kiếm biết đỡ đòn/phản công, `SkeletonMinion` cơ động số đông) và 2 tầm xa (`SkeletonRogue` bắn cung giữ cự ly, `SkeletonMage` phóng cầu phép thuật, vùng lửa và cột sáng):
  * `Quad` (4 quái): Bảo đảm cân bằng $2$ Melee ($1$ Warrior + $1$ Minion) và $2$ Ranged ($1$ Rogue + $1$ Mage).
  * `Trio` (3 quái): $50\%$ tổ hợp $2$ Melee + $1$ Ranged hoặc $50\%$ tổ hợp $1$ Melee + $2$ Ranged.
  * `Duo` (2 quái): $50\%$ cặp $2$ Melee hoặc $50\%$ cặp $1$ Melee + $1$ Ranged.
  * `Solo` (1 quái): Chọn ngẫu nhiên 1 trong 4 loại quái.
* **Định vị cụm không gian (`Spatial Clustering`):** Các thành viên trong cùng đội tụ tập quanh một điểm neo trong bán kính `squadClusterRadius = 3.0m`, giãn cách nhau tối thiểu `minDistanceBetweenMembers = 1.7m`, trong khi tâm các đội khác nhau trong cùng một phòng cách nhau tối thiểu `minDistanceBetweenSquads = 8.5m`. Mọi tọa độ sinh quái đều giữ khoảng hở cửa `doorClearanceTiles = 2` ô, lề tường `wallPaddingTiles = 1` ô, kiểm tra va chạm lớp vật cản và được hiệu chỉnh bám mặt phẳng đi được bằng `NavMesh.SamplePosition` (`navMeshSampleRadius = 2.5m`). Để tránh giật khung hình khi sinh số lượng lớn quái vật ở các tầng rộng, `SpawnEnemiesRoutine()` áp dụng phân mảnh thời gian (*time-slicing*) xử lý từng phòng trên mỗi khung hình.

Nhằm ngăn chặn hiện tượng tất cả quái vật lao vào tấn công hội đồng người chơi cùng một tích tắc (gây ức chế và mất công bằng trong chiến đấu Souls-like), hệ thống sử dụng bộ điều phối `AttackTokenDirector` theo kiến trúc **bể vé kép (Dual-Pool Token)**: tách biệt bể vé cận chiến (`meleeTokenHolders`, mặc định `maxMeleeTokens = 1`, thời gian nghỉ giữa hai đòn `minTimeBetweenMeleeAttacks = 0.8s`) và bể vé tầm xa (`rangedTokenHolders`, mặc định `maxRangedTokens = 1`, `minTimeBetweenRangedAttacks = 1.2s`). Nhờ đó, tại Tầng 1 tối đa chỉ có 1 quái cận chiến áp sát vung đòn đồng thời với 1 quái tầm xa bắn yểm trợ, trong khi các quái còn lại chỉ đi vòng giữ cự ly. Khi người chơi xuống các tầng sâu hơn, `ApplyFloorTokenScaling(floor)` tự động mở rộng áp lực chiến đấu: từ Tầng 4 tăng lên $2$ Melee / $1$ Ranged (giảm độ trễ cận chiến còn $0.85\times$), và từ Tầng 6 trở đi tăng lên $2$ Melee / $2$ Ranged (độ trễ cận chiến $0.75\times$, tầm xa $0.80\times$). Cơ chế bảo hiểm `tokenHoldTimeout = 4.0s` liên tục kiểm tra và tự động thu hồi vé (`RevokeAttackToken()`) nếu một quái vật bị kẹt đường dẫn hoặc không hoàn tất đòn đánh đúng hạn.

---

## 3.3. Thiết kế hệ thống AI Trùm ứng dụng Học máy (ML-Agents Boss AI)

### 3.3.1. Triết lý thiết kế hành vi Souls-like (5 nguyên lý)

Thay vì huấn luyện một tác tử học tăng cường tối ưu hóa thuần túy chỉ số sát thương gây ra (dễ dẫn đến hành vi lặp một chiêu có sát thương cao nhất hoặc chạy lùi kéo giãn cự ly thụ động vô tận), bộ ba Trùm trong *Infinite Labyrinth* được thiết kế xoay quanh **5 nguyên lý chiến đấu Souls-like**:

1. **Báo hiệu đòn đánh rõ ràng (*Telegraphing & Punish Window*):** Mỗi kỹ năng của Boss được chia thành 3 pha tường minh: gồng chiêu báo hiệu (*Wind-up*), vung đòn gây sát thương (*Active*) và khoảng khựng hồi phục (*Recovery* kéo dài khoảng $0.8\text{s} - 1.5\text{s}$), tạo cơ hội công bằng để người chơi đọc chiêu, lăn né hoặc phản công.
2. **Vờn giữ cự ly (*Pacing & Strafing*):** Boss không liên tục chạy thẳng áp sát hay đứng yên cứng nhắc; ở khoảng cách chiến đấu vàng ($3.5\text{m} - 6.5\text{m}$ đối với hai biến thể Ignis và $3.5\text{m} - 8.0\text{m}$ đối với Ice Golem), tác tử chủ động bước dạt ngang sang trái hoặc phải (*Circling/Strafing*) kết hợp khoảng giãn nhịp giữa các đòn đánh (`attackPacingInterval` / `specialSkillGlobalCooldown`) để tạo nhịp thở giác đấu.
3. **Bắt nhịp lăn né (*Roll-Catching & Timing Mixup*):** Nếu Boss luôn tung đòn theo cùng một nhịp độ, người chơi có thể né tránh hoàn toàn bằng phản xạ thuộc lòng. Tác tử được bổ sung nhánh hành động *Timing Mixup* cho phép chủ động giữ nhịp lấy đà (*Hold Wind-up* nén cơ chậm ở tốc độ hoạt ảnh `0.02` trong $0.5\text{s} - 0.8\text{s}$, hoặc trễ nhịp `0.35s`) nhằm đón đầu khoảnh khắc người chơi vừa kết thúc khung hình bất tử (*I-frames*, cửa sổ `0.4s`).
4. **Trừng phạt hồi máu (*Heal-Punish*):** Khi phát hiện sinh mệnh người chơi đột ngột tăng lên (`playerHealth.CurrentHealth > lastPlayerHealth + 0.5f`), tác tử mở cửa sổ theo dõi *Heal-Punish* trong `1.5s` và được thưởng điểm lớn nếu đánh trúng người chơi bằng các kỹ năng áp sát nhanh (`JumpAttack`, `RunAttack`, `TeleportSlash`).
5. **Thức tỉnh giai đoạn 2 (*Phase 2 Awakening*):** Tại ngưỡng $\le 50\%$ HP, `Ice Golem` kích hoạt chuỗi cuồng nộ tung sóng đẩy lùi $5\text{m}$, gầm thét và mở khóa kỹ năng phun lửa (`FlameBreath`) cùng ném cầu băng tím (`IceBall`); `Red Ignis` kích hoạt `SwordCastingRI` thắp cháy thanh đại kiếm (`IgnisSwordFlame`), tăng vĩnh viễn $+10$ sát thương gốc cho toàn bộ đòn đánh (`swordEnrageBonusDamage`) và bật cờ `IsPhase2`. Riêng `Darkness Ignis` không có Phase 2 tại $50\%$ HP (`HasPhase2Marker = false`) mà duy trì lối đánh kiếm sĩ áp lực cao liên tục kết hợp `TeleportSlashDI`.

```mermaid
flowchart TD
    Pacing["1. Vờn giữ cự ly (Pacing & Strafing)<br/>Dạt ngang 3.5m - 6.5m (Ignis) / 3.5m - 8.0m (Ice Golem)"] --> Observe{"Đọc trạng thái Player<br/>(Vector Observations)"}
    Observe -->|"HP Player tăng (Uống thuốc)"| HealPunish["2. Heal-Punish Window (1.5s)<br/>Ưu tiên JumpAttack / TeleportSlash áp sát"]
    Observe -->|"Player lăn né (I-frames -> Recovery 0.4s)"| RollCatch["3. Roll-Catching (Timing Mixup)<br/>Giữ nhịp lấy đà đón điểm rơi hết I-frames"]
    Observe -->|"Cự ly hợp lệ & Hết Pacing Cooldown"| CastSkill["4. Ra chiêu báo hiệu (Telegraphing)<br/>Wind-up -> Active -> Recovery (0.8s - 1.5s)"]
    Observe -->|"Boss HP <= 50% (Ice Golem / Red Ignis)"| Phase2["5. Thức tỉnh Phase 2<br/>Mở khóa chiêu mới / Buff +10 DMG"]
    HealPunish --> Punish["Cửa sổ phản công của Player"]
    RollCatch --> Punish
    CastSkill --> Punish
    Phase2 --> Pacing
    Punish --> Pacing
```

**Hình 3.3.** *Vòng lặp ra quyết định chiến thuật theo 5 nguyên lý Souls-like của AI Trùm*

### 3.3.2. Kiến trúc Body – Brain tách biệt, giao diện `IBossEncounter` và quan sát chỉ đọc

Hệ thống Boss AI được tổ chức theo kiến trúc phân tầng **Body – Brain** tách biệt hoàn toàn giữa tầng điều khiển vật lý/hoạt ảnh và tầng suy luận học tăng cường, kết hợp với hợp đồng giao diện thống nhất `IBossEncounter` để toàn bộ hệ thống hầm ngục giao tiếp đồng bộ với cả ba Boss:

```mermaid
flowchart TB
    subgraph Campaign ["Hệ thống Hầm Ngục & Giao Diện (Uniform Integration)"]
        Decorator["DungeonPropDecorator<br/>SelectRandomBossPrefab()"]
        Intro["BossIntroDirector<br/>JumpDown vs WalkDownStairsRoutine"]
        HUD["BossHUDController<br/>Màu HP, Banner Tên, Poise, 50% Marker"]
        Victory["BossVictoryDirector & AudioManager<br/>LootDropper.ConfigureBossSpecificLoot()"]
    end

    Interface["«interface» IBossEncounter<br/>Kind, BossDisplayName, HasPoiseSystem, HasPhase2Marker<br/>PlayDungeonIntro(), SetStandbyOnPedestal(), BossEncounterEvents"]

    Campaign <--> Interface

    subgraph BossUnit ["Thực thể Boss (Body – Brain Architecture)"]
        Body["Tầng Body (*Controller.cs)<br/>IceGolemController / RedIgnisController / DarknessIgnisController<br/>Move(), CastAttack(), CanCastAttack(), GetCooldownNormalized(), IsBusy()"]
        Brain["Tầng Brain (*Agent.cs - PPO ONNX)<br/>IceGolemAgent / RedIgnisAgent / DarknessIgnisAgent<br/>CollectObservations(), WriteDiscreteActionMask(), OnActionReceived()"]
        Body <-->|"API sạch & Events"| Brain
    end

    Interface <|.. Body

    Player["Player (Read-Only Observation)<br/>Health, PlayerStats, PlayerController, PlayerCombat"] -->|"Chỉ đọc trạng thái"| Brain
    Arena["*BattleArena & PlayerBotAI<br/>HasDungeonCampaign() kiểm soát cô lập reset"] -.->|"Huấn luyện Arena"| Brain
```

**Hình 3.4.** *Kiến trúc Body – Brain tách biệt, giao diện `IBossEncounter` và luồng tích hợp với Hầm ngục / Arena*

Trong thiết kế trên Hình 3.4, mỗi tầng đảm nhiệm vai trò rạch ròi:

* **Tầng Body (`IceGolemController`, `RedIgnisController`, `DarknessIgnisController`):** Triển khai giao diện `IBossEncounter` (`Assets/Characters/Boss/Script_Boss/BossEncounterTypes.cs`), quản lý `Animator`, di chuyển 4 hướng, hệ thống Hitbox/Projectile, hiệu ứng VFX, thanh chịu đòn `Poise`, giới hạn chống xuyên Cửa Đại Môn (`BossArenaBoundsHelper.ClampToArenaSafeBounds`), và phát sự kiện thống nhất `BossEncounterEvents.RaiseBossDefeated(this)` khi gục ngã. Tầng Body cung cấp một bộ API điều khiển trừu tượng sạch gồm `Move(horiz, vert)`, `CastAttack(index, forceMixup)`, `CanCastAttack(index)`, `GetCooldownNormalized(index)` và `IsBusy()`, giúp tầng Brain không cần biết chi tiết hoạt ảnh hay coroutine bên dưới.
* **Tầng Brain (`IceGolemAgent`, `RedIgnisAgent`, `DarknessIgnisAgent`):** Kế thừa lớp `Agent` của Unity ML-Agents [3], chỉ đọc các thuộc tính công khai của người chơi (`Transform`, `Health`, `PlayerStats`, `PlayerController`, `PlayerCombat`) mà tuyệt đối không sửa đổi mã nguồn điều khiển của Player (**Read-Only Player Observation**). Một điểm thiết kế quan trọng là cơ chế cô lập môi trường thông qua `BossArenaBoundsHelper.HasDungeonCampaign()`: khi phát hiện có `DungeonManager` hoặc `BossArenaTrigger` trong Scene, Agent tự động tắt `respawnBossOnDeath` và bỏ qua hàm `RespawnAndResetEntities()` trong `OnEpisodeBegin()`, bảo đảm lượng máu/stamina/spirit của người chơi mang từ các tầng trước không bị đặt lại ngoài ý muốn khi bước vào Đấu trường Boss.
* **Bộ lọc làm mượt di chuyển (*Locomotion Smoothing*):** Để khắc phục nhược điểm mạng nơ-ron ra quyết định rời rạc theo từng bước thời gian gây hiện tượng Boss giật lắc đổi hướng liên tục, tầng Brain áp dụng hai lớp lọc trong `OnActionReceived()`: (i) **Move Persistence** khóa hướng di chuyển tối thiểu trong khoảng `movePersistenceTime` (`0.75s` ở Ice Golem, `0.50s` ở Red/Darkness Ignis, riêng hướng lùi giới hạn ngắn $\le 0.25\text{s}$ ở hai Ignis), và (ii) **Strafe Commitment** bắt buộc tác tử khi đã chọn dạt trái/phải (`3` hoặc `4`) phải di chuyển đủ quãng đường `minStrafeDistance = 2.5m` và thời gian `minStrafeDuration = 1.2s` mới được phép đảo chiều ngược lại (hoặc mở khóa sớm khi tia Raycast phát hiện tường cách `2.0m`). Mọi lệnh cam kết di chuyển được hủy tức thì ngay khi `attackAction > 0` để ưu tiên tung chiêu.

### 3.3.3. Đặc tả không gian quan sát, hành động và hàm thưởng cho bộ ba Trùm

Dựa trên cấu trúc đặc thù của từng Boss, không gian quan sát (*Vector Observations*) và không gian hành động rời rạc (*Discrete Action Branches*) được thiết kế riêng biệt nhưng tuân thủ cấu trúc chuẩn hóa chung về khoảng giá trị $[-1, 1]$ hoặc $[0, 1]$ [3]. Bảng 3.2 tổng hợp so sánh đầy đủ thông số thiết kế của cả ba Boss đã kiểm chứng trên mã nguồn.

**Bảng 3.2.** *Bảng so sánh đặc tả thông số, kỹ năng và mô hình ML-Agents của bộ ba Trùm*

| Tiêu chí thiết kế | Ice Golem (`IceGolemController` / `IceGolemAgent`) | Red Ignis (`RedIgnisController` / `RedIgnisAgent`) | Darkness Ignis (`DarknessIgnisController` / `DarknessIgnisAgent`) |
| :--- | :--- | :--- | :--- |
| **Chỉ số cơ bản (Tầng 1)** | $1500$ HP, $35$ DEF, $500$ Poise (không tự hồi; vỡ thế `WeakenIG` 1 lần) | $1200$ HP, $25$ DEF, $400$ Poise (vỡ thế `WeakenFrontRI` $\to$ `WeakenBackRI`) | $1200$ HP, $25$ DEF, $500$ Poise (vỡ thế `WeakenFrontDI` $\to$ `WeakenBackDI`) |
| **Tốc độ di chuyển** | $3.5\text{m/s}$ (hệ số chung 4 hướng) | Tiến $4.2\text{m/s}$, **Lùi $1.8\text{m/s}$**, Ngang $1.9\text{m/s}$ | Tiến $4.2\text{m/s}$, **Lùi $1.8\text{m/s}$**, Ngang $1.9\text{m/s}$ |
| **Cơ chế Phase 2 (50% HP)** | Có (`HasPhase2Marker = true`): Enrage đẩy lùi $5\text{m}$, mở khóa Chiêu 3 & 7, tăng tốc nhịp đánh | Có (`HasPhase2Marker = true`): `SwordCastingRI` bật lửa kiếm, $+10$ DMG gốc toàn chiêu, cờ `IsPhase2` | **Không** (`HasPhase2Marker = false`): Giữ nguyên bộ chiêu thức áp lực cao xuyên suốt trận |
| **Vật lý & Hiệu ứng riêng** | Hào quang băng tự thân, `ClampToArenaSafeBounds` + `SphereCast` $1.2\text{m}$ | `RedIgnisClothMotion` (14 `SpringBone`, 16 Colliders), `IgnisSwordTrail`, `IgnisSwordFlame` | `DarknessIgnisClothMotion` (11 `SpringBone`, 16 Colliders), `IgnisSwordTrail`, Hắc hỏa kiếm |
| **Cutscene Intro** | `JumpDown` lao từ Bục Đá $12\text{m}$ (`[Boss_Socket]`) | Bước xuống cầu thang bục (`WalkDownStairsRoutine`, `[Ignis_Start_Socket]`) | Bước xuống cầu thang bục (`WalkDownStairsRoutine`, `[Ignis_Start_Socket]`) |
| **Vector Observations** | **29** giá trị thực (`float`) | **27** giá trị thực (`float`) | **29** giá trị thực (`float`) |
| **Discrete Action Branches** | **`[5, 8, 2]`** (5 hướng đi, 0 + 7 kỹ năng, 2 nhịp) | **`[5, 5, 2]`** (5 hướng đi, 0 + 4 kỹ năng, 2 nhịp) | **`[5, 6, 2]`** (5 hướng đi, 0 + 5 kỹ năng, 2 nhịp) |
| **Danh sách kỹ năng (`Branch 1`)** | `1` Attack 1, `2` GumoGumo, `3` FlameBreath, `4` JumpAttack, `5` RunAttack, `6` AttackLT (combo 3 đòn), `7` IceBall | `1` AttackSlash (sóng dọc 35m), `2` HorizontalSlash (sóng ngang 32m), `3` JumpAttack ($\ge 7.0\text{m}$), `4` ComboAttack (4 nhát) | `1` HorizontalSlashDI (sóng ngang 16m), `2` JumpAttackDI, `3` ComboAttackDI, `4` TeleportSlashDI (dịch chuyển 1.8m), `5` AttackSlashDI |
| **Khoảng cách vờn vàng** | $3.5\text{m} - 8.0\text{m}$ (`movePersistence = 0.75s`) | $3.5\text{m} - 6.5\text{m}$ (`movePersistence = 0.50s`) | $3.5\text{m} - 6.5\text{m}$ (`movePersistence = 0.50s`) |
| **Giãn cách nhịp chiêu** | `specialSkillGlobalCooldown = 3.0s` | `attackPacingInterval = 5.0s` | `attackPacingInterval = 4.5s` |
| **Mô hình ONNX xuất xưởng** | `IceGolem_Run11/IceGolemSoulsAI/IceGolemSoulsAI-39888.onnx` | `RedIgnis_Run06/RedIgnisSoulsAI/RedIgnisSoulsAI-52580.onnx` | `DarknessIgnis_Run01/DarknessIgnisSoulsAI/DarknessIgnisSoulsAI-38272.onnx` |

Chi tiết phân bổ từng chiều trong vector quan sát của ba Boss được mô tả ở Bảng 3.3. Điểm đáng lưu ý là `RedIgnisAgent` dùng 1 chiều cho trạng thái thức tỉnh Phase 2 (`IsPhase2`), trong khi `DarknessIgnisAgent` thay thế phần thông tin Phase 2 bằng 2 chiều quan sát chuyên biệt cho kiếm sĩ cận chiến gồm `isPlayerHealingWindow` (nhận diện trực tiếp cơ hội *Heal-Punish*) và `(lastUsedSkillIndex + 1) / 6.0f` (giúp mạng nơ-ron học tránh spam lặp lại một chiêu).

**Bảng 3.3.** *Cấu trúc Vector Observations cho bộ ba Boss Agent*

| Nhóm quan sát | Ice Golem (29) | Red Ignis (27) | Darkness Ignis (29) | Biểu diễn chuẩn hóa & Ý nghĩa |
| :--- | :---: | :---: | :---: | :--- |
| Vị trí tương đối tới Player ($X, Z$) | 2 | 2 | 2 | `Clamp(toPlayer.x / arenaRadius, -1, 1)` và theo trục $Z$ (`arenaRadius = 25m`) |
| Khoảng cách tới Player | 1 | 1 | 1 | `Clamp01(dist / arenaRadius)` |
| Hướng mặt so với Player | 2 | 2 | 2 | `cosAngle = Dot(forward, dir)`, `sinAngle = Cross(forward, dir).y` |
| Sinh mệnh & trạng thái bận của Boss | 2 | 2 | 2 | `bossHealth / maxHealth` và `controller.IsBusy() ? 1 : 0` |
| Hồi chiêu kỹ năng chuẩn hóa | 7 | 4 | 5 | `GetCooldownNormalized(i)` ($0$: sẵn sàng, $1$: đang hồi hoặc bị khóa nhịp) |
| Cờ thức tỉnh Phase 2 | 0 | 1 | 0 | `controller.IsPhase2 ? 1 : 0` (chỉ có trên `RedIgnisAgent`) |
| Sinh mệnh & Thể lực Player | 2 | 2 | 2 | Tỷ lệ chuẩn hóa $[0, 1]$ của HP và Stamina Player |
| Trạng thái hành động Player | 5 | 5 | 5 | `IsAttacking`, `IsBlockingOrParrying`, `IsRolling`, `isPlayerInRollRecovery`, `IsGrounded` |
| Vận tốc tương đối của Player | 2 | 2 | 2 | Hình chiếu lên `forward` và `right` của Boss, chia $10\text{m/s}$, kẹp $[-1, 1]$ |
| Cảm biến tường đấu trường | 4 | 4 | 4 | 4 tia Raycast tầm $12\text{m}$ (Trước, Sau, Trái, Phải) chuẩn hóa $[0, 1]$ |
| Vị trí Boss so với tâm sàn | 2 | 2 | 2 | `Clamp(toCenter.x / arenaRadius, -1, 1)` và theo trục $Z$ |
| Cửa sổ Heal-Punish & Chiêu vừa dùng | 0 | 0 | 2 | `isPlayerHealingWindow` ($0/1$) và `(lastUsedSkillIndex + 1) / 6.0f` |

Để thu hẹp không gian tìm kiếm hành động và triệt tiêu các quyết định phi lý (như vung đòn cận chiến khi đứng cách đối thủ $15\text{m}$ hoặc đi lùi khi đối thủ đã ở xa), cả ba Agent cài đặt hàm `WriteDiscreteActionMask()` theo quy tắc ở Bảng 3.4.

**Bảng 3.4.** *Quy tắc Action Masking theo ngữ cảnh chiến đấu trên Branch 0 và Branch 1*

| Nhánh / Điều kiện | Hành động bị khóa (Masked) | Lý do thiết kế |
| :--- | :--- | :--- |
| **Đứng chờ / Cutscene / Weaken / Phase 2 Transition** | Toàn bộ di chuyển `1..4` và toàn bộ kỹ năng `1..K` | Bảo toàn diễn hoạt kịch bản và cửa sổ trừng phạt khi vỡ thế |
| **Cự ly xa (`dist > optimalDistanceMax`)** | Khóa Lùi (`2`), Dạt Trái (`3`), Dạt Phải (`4`) | Ngăn hành vi lùi kéo giãn cự ly thụ động (anti-kiting), buộc Boss tiến áp sát |
| **Cự ly quá gần (`dist < optimalDistanceMin = 3.5m`)** | Khóa Tiến tới (`1`) | Tránh đẩy sát chồng đè lên collider của Player |
| **Trong chu kỳ dạt ngang (`activeStrafeDirection`)** | Khóa hướng dạt ngược lại (`3` $\leftrightarrow$ `4`) | Bảo đảm chuyển động vòng cung mượt mà, không giật lắc |
| **Trong nhịp nghỉ (`Time.time < NextAttackAllowedTime`)** | Khóa toàn bộ kỹ năng `1..K` | Ép Boss xen kẽ đi bộ vờn cự ly thay vì thi triển kỹ năng liên tục |
| **Chống lặp chiêu (`lastUsedSkillIndex`)** | Khóa kỹ năng vừa tung ở lượt ngay trước đó (`IceGolem`, `DarknessIgnis`) | Tăng đa dạng chuỗi đòn đánh |
| **Phase 1 trên Ice Golem (`!IsPhase2`)** | Khóa `FlameBreath` (`3`) và `IceBall` (`7`) | Giữ bí ẩn kỹ năng nguyên tố cho pha cuồng nộ $< 50\%$ HP |
| **Tầm đánh hiệu dụng từng kỹ năng** | **Ice Golem:** `1,6` ($>4.8\text{m}$), `2` ($>6.0\text{m}$), `3` ($[4, 15.5]\text{m}$), `4` ($[5.5, 20]\text{m}$), `5` ($[2, 20]\text{m}$), `7` ($[2, 22]\text{m}$)<br>**Red Ignis:** `1` ($\le 35\text{m}$), `2` ($\le 32\text{m}$), `3` ($[7.0, 26.3]\text{m}$), `4` ($\le 3.8\text{m}$)<br>**Darkness Ignis:** `1` ($\le 16\text{m}$), `2` ($[3.5, 28.3]\text{m}$), `3` ($\le 3.6\text{m}$), `4` ($[3.0, 22.0]\text{m}$), `5` ($\le 3.5\text{m}$) | Khớp chặt với tầm hitbox thực tế trên Controller, buộc AI chỉ chọn chiêu hợp cự ly |

Hệ thống định hình phần thưởng (**Reward Shaping**) được thiết kế cân bằng giữa các phần thưởng định hình hành vi nhỏ mỗi bước (*dense rewards*) và các sự kiện chiến đấu trọng yếu (*sparse rewards*) được xác minh trực tiếp trong các tệp `*Agent.cs` như trình bày ở Bảng 3.5.

**Bảng 3.5.** *Hàm thưởng và phạt (Reward Shaping) cho bộ ba Boss AI*

| Nhóm sự kiện / Hành vi | Giá trị thưởng / phạt | Ghi chú & Cơ chế áp dụng |
| :--- | :---: | :--- |
| Đánh trúng Player (cơ bản) | $+1.0$ | `hitPlayerReward` khi `OnPlayerTakeDamage` kích hoạt |
| Bắt nhịp Roll-Catching thành công | $+1.5$ (cộng dồn thành $+2.5$) | Kích hoạt khi `isPlayerInRollRecovery = true` ($0.4\text{s}$ sau I-frames) |
| Trừng phạt hồi máu (Heal-Punish) | $+2.0$ (cộng dồn thành $+3.0$) | Kích hoạt khi `isPlayerHealingWindow = true` ($1.5\text{s}$ sau khi HP Player tăng) |
| Hạ gục Player (`defeatPlayerReward`) | $+5.0$ | Trao bởi Agent hoặc `BattleArena` trước khi `EndEpisode()` |
| Giữ cự ly vàng (`optimalDistanceMin..Max`) | $+0.004$ / bước ($+0.006$ nếu dạt ngang) | Khuyến khích phong cách vờn đối thủ Souls-like |
| Tiến áp sát khi ở xa / Lùi khi bị áp sát $< 2.2\text{m}$–$2.5\text{m}$ | $+0.006$ (tiến khi xa) / $+0.008$ (lùi khi quá gần) | Khuyến khích điều chỉnh khoảng cách hợp lý; phạt $-0.005$ đến $-0.006$ nếu đứng ì hoặc đi sai hướng |
| Chọn chiêu hợp cự ly & Đa dạng hóa chiêu | $+0.30$ đến $+0.45$ (đúng tầm), $+0.25$ (đổi chiêu) | Phạt $-0.4$ đến $-0.8$ nếu tung chiêu sai tầm hoặc $-0.2$ nếu lặp chiêu (trên Ice Golem & Darkness Ignis) |
| Tung đòn vào I-frames của Player | $-0.5$ | `hitIFramePenalty` khi `playerController.IsRolling == true` |
| Bị Player đánh trúng (`takeDamagePenalty`) | $-0.8$ | Kích hoạt qua `OnBossTakeDamage` |
| Boss bị hạ gục (`deathPenalty`) | $-3.0$ | Trao bởi Agent hoặc `BattleArena` khi Boss hết máu |

### 3.3.4. Thiết kế Bot đối luyện (`PlayerBotAI`) và Đấu trường liên hoàn (`*BattleArena`)

Để huấn luyện mô hình PPO hàng trăm nghìn bước mà không cần con người điều khiển thủ công, hệ thống xây dựng tác tử đối luyện `PlayerBotAI` hoạt động theo nguyên tắc **Zero Code Modification**: sử dụng `System.Reflection` để truy cập và kích hoạt các phương thức chiến đấu nội bộ của `PlayerCombat` (`ExecuteNormalAttack`, `AdvanceCombo`, `ExecuteChargeAttack`, `ExecuteParry`, `ExecuteCounterAttack`, `ExecuteSkillE`, `ExecuteSkillQ`) đồng thời đồng bộ hóa hai chiều trường `isRolling` sang `PlayerController` để các Boss Agent nhận diện chính xác trạng thái I-frames và cửa sổ Roll-Catch $0.4\text{s}$.

`PlayerBotAI` tự động nhận diện cả ba Boss (`DarknessIgnisController`, `RedIgnisController`, `IceGolemController`) và vận hành qua **máy trạng thái hữu hạn (FSM) 9 trạng thái**: `Idle`, `Approaching`, `Circling` (duy trì $3.2\text{m} - 5.5\text{m}$), `Attacking` (combo 3 đòn, Skill E/Q), `Retreating`, `Dodging` (lăn né có I-frame `0.35s`), `Healing` (tạo tình huống uống máu giả lập trong $1.2\text{s}$ để huấn luyện Boss phản xạ *Heal-Punish*), `Staggered` và `PunishingWeaken` (lao vào xả sát thương khi Boss bị vỡ Poise). Người phát triển có thể bật/tắt Bot tức thì bằng phím `B` và điều chỉnh tốc độ mô phỏng bằng phím `T` ($1\times \to 2\times \to 5\times$).

Phối hợp với `PlayerBotAI` là bộ trọng tài Đấu trường liên hoàn (`IceGolemBattleArena`, `RedIgnisBattleArena`, `DarknessIgnisBattleArena`). Khi phát hiện HP của Player giảm xuống ngưỡng bảo hiểm (`playerDefeatHpThreshold = 5f`) hoặc HP của Boss $\le 0.1\text{f}$, trọng tài tự động cộng điểm kết thúc hiệp ($+5.0$ hoặc $-3.0$), hồi phục toàn bộ máu, thể lực, thần lực cho hai bên, đặt lại vị trí xuất phát và gọi `EndEpisode()` mà không cần tải lại Scene. Kiến trúc này cho phép nhân bản đồng thời $8$ đến $16$ sàn đấu song song trong một Scene huấn luyện để tăng tốc độ thu thập mẫu trải nghiệm cho thuật toán PPO [6].

---

## 3.4. Thiết kế các phân hệ RPG, Chiến đấu, Kinh tế và Đa nền tảng

### 3.4.1. Hệ thống chiến đấu Souls-like và Giao diện Trùm

Phân hệ chiến đấu của người chơi được thiết kế bám sát nhịp độ hành động chuẩn Souls-like:

* **Quản lý tài nguyên trên `PlayerHUD`:** Gồm ba cụm hiển thị chính: (i) **Thanh Máu (`HealthBar`)** với `MainFill` đỏ và `GhostFill` vàng nhạt trượt đuổi theo sau độ trễ `ghostShrinkDelay = 0.5f` (tốc độ `0.85/s`) giúp người chơi nhận biết lượng sát thương vừa chịu; (ii) **Thanh Thể Lực (`StaminaBar`)** chi phối các hành động chạy nhanh (`15/s`), lăn né (`20`), đánh thường (`15`), tụ lực (`30`) và hụt đỡ đòn (`20`); và (iii) **Cụm 4 Ngôi Sao Thần Lực (`Spirit_StarsGroup`)** đại diện cho lượng Spirit tối đa `maxSpirit = 200f`. Spirit chỉ tích lũy khi đánh trúng hoặc Parry thành công (`+12` đánh thường, `+30` tụ lực, `+35` phản đòn, `+40` Parry) và được tiêu hao để tung ba kỹ năng chủ động qua `SkillIconUI`: `E` (`60` Spirit), `Q` (`90` Spirit) và `R` (`175` Spirit). Giao diện `SkillIconUI` cung cấp phản hồi 2 tầng gồm viền sáng khi đủ năng lượng và lớp phủ `CDFill` đếm ngược thời gian hồi chiêu.
* **Hệ thống chịu đòn Poise và công thức sát thương ARPG:** Người chơi (`PlayerFeedback`) sở hữu `maxPoise = 100f` (tự hồi với tốc độ `35/s` sau `2.5s` không dính đòn); khi `currentPoise > 0` nhân vật giữ vững tư thế (*Super Armor*), chỉ mất Poise ($35$ với đòn nhẹ, $70$ với đòn nặng) và chỉ bị ngắt chiêu (*Stagger*, kèm `0.35s` I-frames bảo vệ chống ép góc) khi Poise về $0$ hoặc lực đẩy `knockbackDistance >= 1.2f`. Cơ chế tương tự áp dụng cho quái vật (`EnemyFeedback`) và Boss (`400 – 500` Poise). Toàn bộ sát thương thực tế trong `Health.TakeDamage()` được chuẩn hóa theo công thức giảm trừ tiệm cận ARPG với hằng số giáp $K = 100$:

$$\text{Damage}_{\text{thực}} = \max\left(1.0,\ \text{round}_{0.1}\left(\text{Damage}_{\text{gốc}} \times \frac{100}{100 + \text{DEF}_{\text{tổng}}}\right)\right)$$

Trong đó $\text{DEF}_{\text{tổng}}$ bao gồm giáp cơ bản, giáp cộng thêm từ trang bị và buff tạm thời. Kết quả sát thương được hiển thị trực quan qua `DamageNumberManager` (bể 40 đối tượng `TextMeshPro` 3D bay theo quỹ đạo vật lý parabol, phân biệt màu sắc theo loại đòn đánh và bạo kích).

* **Giao diện Boss thích ứng (`BossHUDController`):** Tự động liên kết qua `BindBoss(IBossEncounter)` để tùy biến diện mạo theo đúng Boss xuất hiện ở tầng hiện tại: chuyển màu thanh máu chính giữa **Frost Cyan** (`Ice Golem`), **Inferno Red** (`Red Ignis`) và **Void Purple** (`Darkness Ignis`); chọn cụm banner tên riêng (`IceGolemName`, `RedIgnisName`, `DarknessIgnisName`) diễn hoạt từ bên phải màn hình rồi bay lên neo trên thanh máu; tự động bật/tắt vạch chia $50\%$ HP (`50%Divide`) dựa vào `boss.HasPhase2Marker` (bật cho Ice Golem/Red Ignis, ẩn cho Darkness Ignis), hiển thị thanh Poise và icon hiệu ứng chảy máu (`BleedIcon`).

### 3.4.2. Hệ thống 62 vật phẩm, thuộc tính ngẫu nhiên và kinh tế Làng Haven

Hệ thống vật phẩm của *Infinite Labyrinth* gồm **62 `ItemData` ScriptableObjects** (kèm **18 `CraftingRecipe`** và **2 `ShopData`**), đóng vai trò động lực phát triển sức mạnh xuyên suốt giữa Hầm ngục và Làng Haven. Bảng 3.6 tổng hợp cơ cấu phân bổ kho vật phẩm hiện có trong dự án.

**Bảng 3.6.** *Phân bổ cơ sở dữ liệu 62 vật phẩm (`ItemData`) theo phân loại*

| Phân loại (`ItemType`) | Số lượng | Ví dụ tiêu biểu & Đặc điểm thiết kế |
| :--- | :---: | :--- |
| **Vũ khí (`Weapon`)** | 20 | Từ `Apprentice Wooden Sword` (+6 ATK) đến `Excalibur Sovereign` (+84 ATK) và `Dragonfire Apocalypse` (+105 ATK); chia 4 tầng Common/Uncommon, Rare, Epic, Legendary (dòng phụ roll động qua `EquipmentAffixGenerator`) |
| **Giáp (`Armor`)** | 8 | `Novice Cloth Tunic` (+2 DEF, +10 HP) đến `Voidwalker Mantle` (+58 DEF, +320 HP); tối ưu không cần 3D model |
| **Trang sức (`Accessory`)** | 11 | `Copper Band`, `Warrior's Crest`, `Frost Monarch Signet`, `Crimson Dragon Heart`, `Void Eye Pendant`; gắn vào 2 ô trang bị phụ trợ |
| **Nguyên liệu & Đá (`Material`)** | 15 | 2 đá cường hóa (`Enhancement Stone`, `Flawless Crystal`), 5 nguyên liệu quái Skeleton, 6 nguyên liệu/lõi hệ 3 Boss (Ice Rune/Core, Fire Crest/Core, Void Essence/Eye), 2 đá quý bán vàng (`Monster Gem`, `Boss Gem`) |
| **Dược phẩm (`Consumable`)** | 6 | `Small Health Potion`, `Large Health Potion`, `Stamina Elixir`, `Spirit Nectar`, `Ironbark Brew`, `Berserker Draught`; dùng qua phím tắt `[C]` (`UsableSlotUI`) có cooldown chung `2.0s` |
| **Tiền tệ & Chìa khóa (`Currency`, `Key`)** | 2 | `Gold Coin` (tự động hút nam châm bán kính $3.8\text{m}$) và `Dungeon Boss Key` (mở khóa Đại Môn Boss) |
| **Tổng cộng** | **62** | Toàn bộ được quản lý tập trung qua `InventoryManager` (30 ô túi đồ + 5 ô trang bị) |

Để tạo giá trị tìm kiếm trang bị lâu dài (*Loot Chase*), mọi trang bị khi rơi ra, mua tại shop hoặc chế tạo đều đi qua bộ sinh thuộc tính ngẫu nhiên `EquipmentAffixGenerator`:

1. **Biến thiên dòng chính (*Main Stat Variance*):** Nhân chỉ số gốc với hệ số ngẫu nhiên tăng dần theo phẩm cấp: Common $[0.92, 1.08]$, Uncommon $[0.94, 1.12]$, Rare $[0.96, 1.16]$, Epic $[1.00, 1.20]$ và Legendary $[1.05, 1.25]$. Đối với Trang sức, dòng chính được chọn theo tầng phẩm cấp (`CommonAccessoryMainPool`, `UncommonAccessoryMainPool`, `RareAccessoryMainPool`).
2. **Bốc dòng phụ không hoàn lại theo trọng số (*Weighted Random Substats*):** Số lượng dòng phụ tỷ lệ thuận với độ hiếm (Common $0–1$, Uncommon $1–2$, Rare $2$, Epic $3$, Legendary $4$), được chọn theo công thức lấy mẫu có trọng số như Mục 2.1.4. Các chỉ số quý hiếm thuộc **Tier S** (*CritRate, CritDamage, Lifesteal*) có trọng số $10$ trên Vũ khí/Giáp ($15$ trên Trang sức); **Tier A** (*AttackBonus, MoveSpeedBonus*) có trọng số $20$; **Tier B** (*SpiritGain, SpiritCostReduction, StaminaCostReduction, MaxStamina*) có trọng số $25$; và **Tier C** (*HealthBonus, DefenseBonus*) có trọng số $40–45$. Đồng thời, dòng phụ tự động loại trừ chỉ số trùng với dòng chính.
3. **10 Phù phép thức tỉnh (*Awakening Enchantments*):** Trang bị được gán sẵn các ô phù phép tại mốc cường hóa $+1$ (Common/Uncommon), $+1, +3$ (Rare) và $+1, +3, +5$ (Epic/Legendary) rút ngẫu nhiên không trùng từ tập 10 hiệu ứng đặc biệt (như `BleedingCrit` gây chảy máu $30\%$ trong $3\text{s}$, `ParryStaminaRestore` hồi $25$ Stamina, `SoulSiphon` hồi $15$ HP và $15$ Spirit khi hạ địch, `TitanCharge`, `CritFrenzy`, v.v.).

Về mặt phân bổ rơi đồ (`LootDropper`), trò chơi áp dụng **Ma trận rơi đồ phân tầng (`Floor-Based Tiered Loot`)**: quái thường không rơi trang bị trực tiếp nhằm tránh lạm phát tài nguyên; thùng gỗ 3 cỡ rơi vàng và dược phẩm; quái Tinh Nhuệ từ Tầng 2 trở lên mới có xác suất rơi trang bị độc quyền (`eliteBonusLootTable`); Rương Thường và Rương Hiếm khóa ngưỡng phẩm cấp trang bị theo từng tầng. Đặc biệt, đối với Rương Boss trên Bục Đá (`Interactive_Chest_Boss`), `BossVictoryDirector` gọi phương thức `LootDropper.ConfigureBossSpecificLoot()` để sao chép runtime bảng rơi đồ và ánh xạ chính xác nguyên liệu đặc thù theo Boss vừa bị tiêu diệt: `Ice Golem` rơi *Eternal Frost Core* và *Glacial Rune*, `Red Ignis` rơi *True Flame Core* và *Blazing Crest*, còn `Darkness Ignis` rơi *Void Singularity Eye* và *Abyssal Essence*, đồng thời khóa Tầng 1 chỉ rơi tối đa `Rare` ($0\%$ Epic/Legendary) và mở dần tỷ lệ `Epic`/`Legendary` ở Tầng 2–4+.

Tại Làng Haven, nền kinh tế được cân bằng thông qua hai NPC Cửa hàng (`EquipmentShopData` chỉ bán trang bị Common/Uncommon, `SuppliesShopData` giới hạn $6$ Đá Cường Hóa/ngày và bán lại vật phẩm với giá $40\%$ `GoldValue` cộng thưởng theo cấp cường hóa) và **Lò Rèn (`BlacksmithUIController`, `BlacksmithUpgradeConfig`)**. Tại Lò rèn, chỉ số trang bị từ cấp $L \in [0, 5]$ được nâng cấp theo công thức lai kết hợp tỷ lệ phần trăm và cộng thẳng (ví dụ Vũ khí $+8\%$ và $+4$ ATK mỗi cấp, Giáp $+8\%$ và $+2$ DEF, Máu $+8\%$ và $+12$ HP, Dòng phụ $+3\%$/cấp):

$$S_{\text{nâng}}(L) = S_{\text{gốc}} \cdot (1 + \alpha_{\text{type}} \cdot L) + \beta_{\text{type}} \cdot L$$

Chi phí cường hóa (`BlacksmithUpgradeConfig.GetRequirement()`) được tính động trên 3 chiều $\text{ItemType} \times \text{Rarity} \times \text{TargetLevel}$ từ mức cơ sở (`3..16` Đá Cường Hóa, `0..2` Tinh Thể Hoàn Mỹ và `100..1100` Vàng) nhân với hệ số loại trang bị (Giáp $0.8\times$ đá / $0.9\times$ vàng; Trang sức $0.6\times$ đá / $0.7\times$ vàng) và hệ số phẩm cấp ($1.0\times$ đến $1.75\times$ đá, $1.0\times$ đến $2.4\times$ vàng), kèm nguyên liệu đặc thù theo lore của từng hệ trang bị.

### 3.4.3. Hệ thống cân bằng độ khó, Nhiệm vụ, Bản đồ, Âm thanh và Lưu trữ

Các phân hệ hỗ trợ hoàn chỉnh vòng lặp RPG bao gồm:

* **Thang đo độ khó theo tầng (`DungeonDifficultyScaler`):** Khi người chơi tiến xuống tầng $f \ge 1$, chỉ số quái vật và Trùm tăng tiến phi tuyến nhằm bắt kịp sức mạnh trang bị cường hóa $+1 \dots +5$, đồng thời giữ nguyên Poise để người chơi vẫn có thể phá thế bằng kỹ năng Parry/Charge. Quái Tinh Nhuệ (Elite) bắt đầu xuất hiện từ Tầng 2 với xác suất $P_{\text{Elite}}(f) = \text{clamp}(0.12 + 0.04(f - 2),\ 0.12,\ 0.40)$ (đạt trần $40\%$ ở Tầng 9+), sở hữu $1.5\times$ HP, $1.25\times$ ATK, $2.0\times$ EXP, $1.5\times$ Poise, kích thước $1.3\times$ và rơi gấp đôi Vàng. Công thức chi tiết được tổng hợp trong Bảng 3.7.

**Bảng 3.7.** *Công thức cân bằng chỉ số Quái thường và Trùm theo độ sâu tầng $f$ trong `DungeonDifficultyScaler`*

| Đối tượng | Chỉ số máu (HP Multiplier) | Sát thương (ATK Multiplier) | Giáp cộng thêm (DEF Bonus) | EXP thưởng & Nhịp chiến đấu |
| :--- | :--- | :--- | :--- | :--- |
| **Quái thường** | $1 + 0.35(f - 1) + 0.10\max(0, f - 3)$ | $1 + 0.18(f - 1)$ | $+3(f - 1)$ | EXP: $\times (1 + 0.25(f - 1))$<br>Tốc đánh: $\min(1.30,\ 1 + 0.03(f - 1))$<br>Hồi chiêu: $\max(0.75,\ 1 - 0.03(f - 1))$ |
| **Bộ ba Trùm** | $1 + 0.40(f - 1) + 0.15\max(0, f - 3)$ | $1 + 0.18(f - 1)$ (nhân cả buff Phase 2) | $+4(f - 1)$ | EXP: $350 + 125(f - 1)$ |

* **Hệ thống Nhiệm vụ (`QuestManager`):** Quản lý danh sách **3 nhiệm vụ chính tuyến** và **16 nhiệm vụ phụ** (`19` `QuestData` trong `Assets/Resources/Quests/`), hỗ trợ 6 loại mục tiêu (`KillEnemy`, `CollectItem`, `ClearFloor`, `ReachFloor`, `EquipItem`, `ReachLocation`), phân biệt được cả ba Trùm cũng như điều kiện Quái Tinh Nhuệ hoặc hạ Boss không nhận sát thương, đồng bộ hiển thị qua `QuestListUI` và `QuestWaypointMarkerUI`.
* **Hệ thống Bản đồ kép (`Dual Map System`):** Mở bằng phím `M` theo ngữ cảnh Scene: `DungeonMapManager` dựng bản đồ vector 9-slice trực tiếp từ dữ liệu `BSPGenerator` kèm *Fog of War* 3 trạng thái (`Unexplored`, `Adjacent`, `Explored`) và biểu tượng phòng chức năng; `VillageMapManager` hiển thị bản đồ trực giao Làng Haven, ánh xạ vị trí thế giới 3D sang tọa độ giao diện theo các mốc địa danh (`Bell`, `Equip`, `Supplies`, `Blacksmith`, `Portal`).

* **Hệ thống Âm thanh và Lưu trữ (`AudioManager`, `SaveManager`):** `AudioManager` điều phối 3 kênh BGM độc lập (`exploreSource`, `combatSource`, `bossSource`) có khoảng lặng tự nhiên giữa các bản nhạc khám phá (`5–10s`), độ trễ giữ nhịp chiến đấu (`2.0s`) và bể SFX 2D/3D. `SaveManager` tuần tự hóa toàn bộ tiến trình người chơi (ngày/tầng, chỉ số, cấp độ, vàng, 5 ô trang bị, 30 ô túi đồ kèm `EquipmentAffixData` và trạng thái nhiệm vụ) sang định dạng JSON (`savegame.json`) với cơ chế ghi qua tệp tạm nhằm chống hỏng dữ liệu khi thoát đột ngột.

### 3.4.4. Thiết kế thích ứng đa nền tảng (PC & Android)

Để *Infinite Labyrinth* vận hành trên cả máy tính cá nhân lẫn điện thoại thông minh Android từ cùng một lõi mã nguồn, hệ thống áp dụng hai lớp thích ứng:

* **Trừu tượng hóa điều khiển (`MobileControlsManager`):** Tự động nhận diện nền tảng qua `Application.isMobilePlatform` để bật/tắt cụm điều khiển cảm ứng (`FloatingJoystick`, cụm nút hành động, vùng xoay camera `MobileCameraTouchZone`, thanh phím tắt nhanh), đồng thời tự động dọn sạch trạng thái chạm (`ResetAllStates()`) khi mở các bảng giao diện toàn màn hình nhằm tránh lỗi kẹt hướng di chuyển.
* **Vùng an toàn và khóa tỷ lệ 16:9 (`SafeAreaFitter`, `ThirdPersonCamera`):** Tự động đọc `Screen.safeArea` để co giãn neo giao diện tránh tai thỏ/camera nốt ruồi trên Android, kết hợp chèn dải đen đối xứng hai bên (*Pillarbox*) trên màn hình tỷ lệ siêu dài ($20:9$, $21:9$) nhằm giữ nguyên bố cục chuẩn $16:9$ không biến dạng UI.

---

## Tóm tắt chương

Chương 3 đã trình bày đầy đủ thiết kế kiến trúc của hệ thống *Infinite Labyrinth* trên bốn khía cạnh: (1) Vòng lặp cốt lõi Ngày/Tầng xuyên suốt qua `GameManager` và hệ thống `ScriptableObject`; (2) Dây chuyền PCG bốn pha kết hợp `BSPGenerator`, `DungeonRoomAnalyzer` (BFS và gác lửng 3 hình thái cầu thang né cửa), `DungeonPropDecorator` (mô hình Facade 7 thành phần, `PoissonDiskSampler` phân bố cụm thùng gỗ, xoay vòng ngẫu nhiên 3 Boss), `ProceduralEnemySpawner` và `AttackTokenDirector`; (3) Kiến trúc AI Trùm *Body – Brain* gắn kết qua `IBossEncounter`, áp dụng 5 nguyên lý Souls-like, Action Masking, Reward Shaping, Bot đối luyện `PlayerBotAI` và Đấu trường liên hoàn; cùng (4) Các phân hệ chiến đấu, kinh tế Procedural Affixes, cân bằng độ khó `DungeonDifficultyScaler`, Bản đồ kép, Âm thanh, Lưu trữ JSON và thích ứng di động Android. Những thiết kế này là cơ sở trực tiếp cho quá trình hiện thực hóa mã nguồn và tối ưu hóa hiệu năng ở Chương 4.
