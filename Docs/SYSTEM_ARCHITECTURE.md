# Kiến Trúc Hệ Thống (System Architecture) - Infinite Labyrinth

> **Dự án:** Infinite Labyrinth (Game 3D Action RPG Roguelite - Đồ Án Tốt Nghiệp)  
> **Engine:** Unity (Universal Render Pipeline - URP) | **Ngôn ngữ:** C#  
> **Phong cách nghệ thuật:** Faceted Low-poly  
> **Tài liệu tham chiếu:** [ACTIVE_TASKS.md](file:///c:/2.tapcodedienloan/DoAnTotNghiep/Infinite%20Labyrinth/Docs/ACTIVE_TASKS.md) (Roadmap) | [ML_AGENTS_SPECIFICATION.md](file:///c:/2.tapcodedienloan/DoAnTotNghiep/Infinite%20Labyrinth/Docs/ML_AGENTS_SPECIFICATION.md) (Đặc tả AI) | [TASK_HISTORY_ARCHIVE.md](file:///c:/2.tapcodedienloan/DoAnTotNghiep/Infinite%20Labyrinth/Docs/TASK_HISTORY_ARCHIVE.md) (Lưu trữ kỹ thuật)

---

## 1. Vòng Lặp Trò Chơi Cốt Lõi (Core Game Loop & Day System)

```mermaid
flowchart TD
    Spawn["Khởi Đầu: LandScene (Làng Haven)<br/>Day N - Respawn tại Chuông Làng"] --> VillageActions["Chuẩn bị tại Làng:<br/>- Hồi máu tại Chuông Thánh & Nhận Quest<br/>- Cường hóa & Rèn vũ khí (Blacksmith)<br/>- Mua vật phẩm / Dược liệu (Shop)<br/>- Test sát thương (Training Dummy)"]
    VillageActions --> EnterPortal["Cổng Dịch Chuyển (Hold F 2.0s)"]
    EnterPortal --> GenDungeon["DungeonScene: PCG Sinh Hầm Ngục<br/>(BSP + Poisson + BFS Boss Room)"]
    GenDungeon --> Explore["Khám phá Hầm Ngục:<br/>- Đánh quái Skeleton & Quái Tinh Nhuệ<br/>- Leo gác lửng tầng 2, Mở rương loot & Bí mật"]
    
    Explore -->|Player Tử Trận| DieState["Kết thúc Run: Qua Day N+1<br/>Màn hình YOU DIED -> Respawn tại Chuông Làng"]
    DieState --> Spawn
    
    Explore --> BossFight["Phòng Trùm: Đấu Boss Ice Golem / Red Ignis / Darkness Ignis (ML-Agents AI)"]
    BossFight -->|Chiến Thắng| VictoryChoice{"Lựa chọn sau khi diệt Boss"}
    
    VictoryChoice -->|Về Làng| ReturnVillage["Về Làng cất đồ, Save & Qua Day N+1"]
    ReturnVillage --> Spawn
    
    VictoryChoice -->|Đi tiếp| DescendNextFloor["Xuống Tầng Kế (Floor N+1)<br/>(Quái scale mạnh hơn, loot giá trị hơn)"]
    DescendNextFloor --> GenDungeon
```

---

## 2. Kiến Trúc Các Phân Hệ Cốt Lõi (System Modules)

### A. Phân Hệ Dungeon PCG (Procedural Content Generation)
Hầm ngục được sinh tự động hoàn toàn mỗi khi người chơi bước qua cổng:
1. **Phân chia không gian (`BSPGenerator.cs`, `BSPNode.cs`):** Thuật toán Binary Space Partitioning chia khối không gian, tạo các phòng và kết nối bằng mạng lưới hành lang. Tích hợp vùng đệm an toàn `startRoomMinGapTiles` chống sinh phòng đè cửa khởi đầu.
2. **Phân tích hình học & Phòng Boss (`DungeonRoomAnalyzer.cs`):** Dùng BFS từ phòng khởi đầu để đo độ dài đường đi ngắn nhất. Phòng xa nhất có diện tích lớn được chọn làm Boss Room (vòm trần 16m). Phân loại các phòng: Start Room, Boss Room, Mezzanine (gác lửng tầng 2), Treasure Room, Normal Room.
3. **Dựng hình học 3D (`DungeonRenderer.cs`):** Dựng sàn, tường, cửa mở, và cầu thang 3D nối sàn tầng 1 lên gác lửng tầng 2.
4. **Trang trí & Phân bổ Đạo cụ (`DungeonPropDecorator.cs` & Sub-modules):** Cấu trúc theo mô hình **Facade Orchestrator**:
   * `Templates`: 8 mẫu tường vỡ/cổng vòm và 5 mẫu tiểu cảnh (trại, tiệc tàn, giả kim, kho đổ nát).
   * `Lighting`: Đuốc sàn (nâng offset Y 0.5m chống lún) và đuốc tường kiểm tra tường đặc chống lơ lửng.
   * `Mezzanine`: Trang trí gác lửng tầng 2 khớp chuẩn cao độ 8m (cờ hiệu, khiên kiếm, bàn ghế).
   * `Spatial`: Thuật toán lưới, tính toán `forbiddenTiles` chống đè đồ.
   * `Furniture`: Trang trí nội thất áp tường, bàn ghế, rương báu và rải cụm thùng gỗ đập được (`DecorateBreakableBarrels`) bằng thuật toán **Poisson Disk Sampling** (`PoissonDiskSampler`, bán kính `barrelClusterMinDistance = 4.0m`) kết hợp vùng cấm `forbiddenTiles`.
   * `DungeonStaticPropCombiner.cs`: Gộp toàn bộ đồ tĩnh trong mỗi phòng theo Material thành 1 Draw Call duy nhất, lọc bỏ MeshCollider thừa.
5. **Tối ưu hóa Ánh sáng & Hiệu ứng Hạt (`DungeonLightOptimizer.cs`):** Culling kép cả Light và ParticleSystem của đuốc theo cự ly người chơi, có đệm 6m Hysteresis chống chớp nháy. Triệt tiêu Shadow Caster của Directional Light cường độ 0 (duy trì 110+ FPS).
6. **Khóa cứng Prefabs Build Preprocessing (`DungeonPropSetupEditor.cs`):** `IPreprocessBuildWithReport` tự động nhúng 80+ Prefabs, Pool 3 Boss (`DungeonPropDecorator`) và 6 nguyên liệu phần thưởng Boss (`BossVictoryDirector`) vào `DungeonScene.unity` trước khi build Player, đảm bảo bản build hoạt động đồng nhất 100% với Editor.

---

### B. Phân Hệ Chiến Đấu Souls-like (Player & Combat System)
* **Giao Diện Tài Nguyên Souls-like (`PlayerHUD.cs`):**
  * **Thanh Máu (Health Bar):** MainFill đỏ kèm **Ghost Bar** vàng nhạt tụt đuổi từ từ sau độ trễ 0.5s khi dính đòn.
  * **Thanh Thể Lực (Stamina Bar):** Tiêu hao và hồi phục mượt mà khi Lăn né (Roll), Chạy nhanh (Sprint), Chém kiếm (Attack).
  * **Cụm 4 Ngôi Sao Năng Lượng (Spirit Stars):** Tích lũy khi chém trúng quái hoặc parry chuẩn; tiêu hao khi dùng chiêu E (60), Q (90), R (175).
* **Giao Diện Kỹ Năng & Cooldown (`SkillIconUI.cs`):** Quản lý 3 ô chiêu thức E, Q, R với phản hồi 2 tầng: Viền góc sáng khi đủ Spirit; Lớp phủ tối `CDFill` đếm ngược thời gian hồi chiêu.
* **Giao Diện Thanh Máu Quái Vật World Space (`EnemyHealthBarUI.cs`) & Cảnh Báo Aggro (`EnemyAggroIndicatorUI.cs`):** Billboard 3D vuông góc 100% Camera, tô màu đỏ tươi Souls-like từ sprite grayscale, Ghost Bar trễ 0.45s; hiển thị icon cảnh báo khi quái phát hiện truy đuổi. Tự động ẩn khi 100% HP và tắt Canvas khi quái ở xa/ngủ đông.
* **Hệ Thống Thanh Chịu Đòn Poise (`PlayerFeedback.cs`, `EnemyFeedback.cs`, `PlayerCombat.cs`):**
  * **Super Armor khi còn Poise:** Khi `currentPoise > 0`, quái vật giữ vững thế đứng chịu đòn, nháy trắng nhận sát thương nhưng KHÔNG bị giật hoạt ảnh GetHit và không bị ngắt chiêu.
  * **Vỡ Thế (Poise Break):** Khi Poise về 0, quái bị ngắt chiêu lập tức, kích hoạt hoạt ảnh GetHit, bị đẩy lùi (knockback), và sau đó hồi phục lại maxPoise.
* **Chuẩn Hóa Sát Thương ARPG & Số Bay 3D (`Health.cs`, `DamageNumberManager.cs`):**
  * Công thức giảm sát thương: $\text{Sát Thương Thực} = \text{Sát Thương Gốc} \times \frac{100}{100 + \text{DEF}}$.
  * Hệ thống số sát thương bay 3D Pop & Physics Arc (Object Pool 40 TextMeshPro 3D) phân màu theo loại đòn (Trắng, Vàng, Xanh, Cam, Đỏ).

---

### C. Phân Hệ Quái Vật (Monsters & Spawner System)
* **Sinh Quái Tự Động Theo Biệt Đội (`ProceduralEnemySpawner.cs`):**
  * Phối hợp quái cận chiến & tầm xa theo 4 cấp đội hình (Nhóm 4, Nhóm 3, Nhóm 2, Quái lẻ).
  * Phân bổ thông minh: Sàn trệt 1-3 nhóm, gác lửng tầng 2 1-2 nhóm; Boss Room tuyệt đối 0 quái thường (các phòng còn lại bao gồm Start Room vẫn sinh quái theo đội hình để tạo giao tranh sớm).
  * Định vị cụm (Spatial Clustering): Mỗi nhóm neo bán kính 3m, các nhóm cách nhau tối thiểu 8.5m, nắn chuẩn lên NavMesh.
* **Bộ Não Đạo Diễn Lượt Đánh (`AttackTokenDirector.cs`):** Quản lý Dual-Pool Token (Melee & Ranged). Quái bao vây chỉ giữ cự ly vờn; chỉ quái xin được Attack Token mới được lao vào đánh. Tự động mở rộng số vé theo độ sâu tầng (Tầng 1–3: 1 Melee / 1 Ranged; Tầng 4–5: 2 Melee / 1 Ranged; Tầng 6+: 2 Melee / 2 Ranged) kèm rút ngắn nhẹ thời gian chờ giữa các đợt đánh.
* **Tối Ưu Hóa Ngủ Đông Quái Vật (`DungeonEnemyOptimizer.cs`):**
  * 3 Vùng LOD: <40m thức tỉnh hoàn toàn; 40-48m đệm Hysteresis; >48m ngủ đông triệt để (tắt Animator, NavMesh, AI Update -> 0% CPU/GPU cho 200 quái).
  * Time-slicing chia 4 batches (0.12s) quét cự ly luân phiên, triệt tiêu Frame Spike. Đánh thức tức thì khi dính đòn từ xa.
* **4 Loại Quái Thường (Bộ Xương Skeleton):**
  1. `SkeletonWarriorAI`: Chiến binh cận chiến, biết leo cầu thang lên/xuống tầng 2 truy sát.
  2. `SkeletonMinion`: Cận chiến số đông, máu yếu nhưng đánh bọc lót.
  3. `SkeletonRogue`: Cung thủ tầm xa, bắn tên và biết lùi giữ cự ly.
  4. `SkeletonMage`: Pháp sư bắn ma pháp cầu đuổi, tạo vùng đất bốc cháy và cột sáng trừng phạt.
* **Cân Bằng Độ Khó & Quái Tinh Nhuệ (`DungeonDifficultyScaler.cs`):** Quái thường scale $+35\%$ HP (cộng thêm $+10\%$/tầng từ Tầng 4+), $+18\%$ ATK, $+3$ DEF, $+25\%$ EXP và nhịp ra đòn nhanh dần nhẹ (`+3%` anim speed, `-3%` cooldown/tầng); giữ nguyên tỷ lệ spawn ở `ProceduralEnemySpawner.cs` và không scale Poise theo tầng. Boss scale $+40\%$ HP (cộng thêm $+15\%$/tầng từ Tầng 4+), $+18\%$ ATK, $+4$ DEF, $350 + 125\times(\text{floor}-1)$ EXP. Quái Tinh Nhuệ (Elite) xuất hiện từ Tầng 2 (`12%` đến trần `40%` ở Tầng 9+, HP x1.5, ATK x1.25, EXP x2.0, Poise x1.5, viền vàng kim Souls-like, rơi x2 Vàng).

---

### D. Bộ Ba Trùm Souls-like & Trí Tuệ Nhân Tạo ML-Agents

#### 1. Kiến Trúc Body - Brain Tách Biệt
* **Body (Controller):** Quản lý hoạt ảnh, di chuyển 4 hướng, hitbox, VFX, thanh máu và Poise. Cung cấp API sạch (`Move`, `CastAttack`, `CanCastAttack`, `GetCooldownNormalized`, `IsBusy`).
* **Brain (Agent):** Mạng nơ-ron ML-Agents (thuật toán PPO), đọc Vector Observations, đưa ra Discrete Actions qua Action Masking, hoàn toàn Read-Only với Player.
* **Non-Destructive Tooling:** Toàn bộ công cụ biên tập Editor tuyệt đối không dùng `[InitializeOnLoadMethod]` để đè thông số (ngoại trừ kiểm tra `loopTime = false` trên clip chết), bảo toàn 100% dữ liệu tùy chỉnh của người dùng trong Inspector.

#### 2. Bộ Ba Trùm Hầm Ngục
* **Trùm Băng: Ice Golem (`Boss_IceGolem.prefab`, `IceGolemController.cs`):**
  * 1500 HP, giáp 35 DEF, 500 Poise (không tự hồi phục), thưởng 350 EXP (scale +100/tầng), trạng thái suy yếu `WeakenIG` 1 lần duy nhất khi vỡ Poise.
  * 7 Kỹ năng chiến đấu: Đấm thẳng, GumoGumo Slam đập sàn liên hoàn 2 tay, Phun lửa nón, JumpAttack lao bổ 20m, RunAttack chạy húc 22m/s (khởi tốc 6m/s), Combo 3 đòn, IceBall tụ cầu tím ma lực ném nổ xa 16m.
  * Cutscene mở màn JumpDown lao dốc từ bục đá 12m; Phase 2 Cuồng Nộ tại $\le 50\%$ HP (sóng đẩy lùi 5m, gầm thét, xả liên hoàn 3 cầu tím, nhịp độ combat tăng tốc).
  * Chống xuyên Cửa Đại Môn bằng `ClampToArenaSafeBounds` và `SphereCast` 1.2m dày dặn.
* **Trùm Lửa: Red Ignis (`Boss_RedIgnis.prefab`, `RedIgnisController.cs`):**
  * 1200 HP, giáp 25 DEF, 400 Poise (Prefab 500), vỡ Poise kích hoạt `Weaken`.
  * Tách tốc độ đi tới 4.2m/s, **tốc độ đi lùi riêng biệt 1.8m/s** (chống lùi câu giờ), dạt ngang 1.9m/s (khớp `WalkSpeed` đi ngang `1.08f` chống trượt sàn).
  * 5 Kỹ năng chiến đấu: Attack Slash (chém dọc phóng đạn xuyên mục tiêu 35m), Horizontal Slash (chém ngang phóng sóng 32m), Jump Attack (nhảy áp sát từ cự ly $\ge$ `jumpAttackMinDistance = 7.0m`, đáp cách Player 1.3m nổ AoE), Combo Attack (chém 4 nhát liên hoàn), và **Attack 5** (`Attack5RI`: tua nhanh pha đưa tay lên, xoay bám bù góc `+55°`, chém bổ cận chiến nổ AoE bán kính `3.2m`).
  * Vệt kiếm độc quyền `IgnisSwordTrail.cs` (Dynamic Ribbon Mesh Catmull-Rom trên lưỡi kiếm).
  * Gồng kiếm lửa thức tỉnh Phase 2 (`SwordCastingRI`) tại $\le 50\%$ HP: kiếm bốc cháy rực rỡ, tăng vĩnh viễn sát thương cho toàn bộ chiêu thức (`+10` gốc, đồng thời nhân theo `dmgMult` tầng hầm ngục).
  * Mô phỏng vật lý tóc & áo choàng 3 dải bằng 14 `SpringBone` + 16 Colliders giải phẫu chống xuyên thân (`RedIgnisClothMotion.cs`).
* **Trùm Bóng Tối: Darkness Ignis (`Boss_DarknessIgnis.prefab`, `DarknessIgnisController.cs`, `IgnisTim`):**
  * 1200 HP, giáp 25 DEF, **500 Poise** (vỡ thế kích hoạt chuỗi `WeakenFrontDI` $\to$ `WeakenBackDI` với góc bù hướng mặt $+20^\circ$ sang phải, đồng bộ thanh Poise trên `BossHUDController`), sử dụng bộ xương `IgnisTim` cùng vũ khí `KiemTim` và Animator `DarkNightAnimator.controller`.
  * 5 Kỹ năng chiến đấu cân bằng cooldown (`HorizontalSlashDI` 10s, `JumpAttackDI` 20s chỉ dùng ngoài `10.0m`, `ComboAttackDI` 10s tầm `4.6m`, `TeleportSlashDI` 20s, `AttackSlashDI` 8s) kết hợp xoay vòng công bằng (`enforceBalancedSkillRotation`, `maxSkillUsageLead = 1`): `HorizontalSlashDI` (phóng sóng kiếm ngang xuyên mục tiêu), `JumpAttackDI` (nhảy dậm đất AoE bán kính `2.4m`), `ComboAttackDI` (combo 4 nhát bám sát Player), `TeleportSlashDI` (dịch chuyển áp sát `1.8m` trước mặt Player và cắm kiếm nổ AoE bán kính `3.0m`), và `AttackSlashDI` (chém ngang tạo vệt kiếm).
  * Đồng bộ tốc độ bước chân đi ngang (`referenceSpeed = 1.08f`, `WalkSpeed` `[0.55f, 2.00f]`) chống trượt sàn, áp dụng cơ chế Timing Mixup (loại trừ `JumpAttackDI`, `TeleportSlashDI` & `AttackSlashDI`, tùy chọn `applyTimingMixupToHorizontalSlash`), giãn cách nhịp đòn `3.0s - 3.5s`, **không** hóa cuồng Phase 2 ở 50% HP.
  * Mô phỏng vật lý áo choàng & đuôi tóc với 11 `SpringBone` + 16 Colliders giải phẫu (`DarknessIgnisClothMotion.cs`).
  * Cả 3 Boss đều mặc định tắt phím test debug (`enableDebugHotkeys = false`) khi chiến đấu.

#### 3. Điều Phối Ngẫu Nhiên 3 Boss Trong Hầm Ngục (`IBossEncounter`), Triết Lý AI & Huấn Luyện ML-Agents
* **Hệ thống xoay vòng ngẫu nhiên 3 Boss (`DungeonPropDecorator.cs`, `BossEncounterTypes.cs`):**
  * Mỗi tầng hầm ngục chọn ngẫu nhiên 1 trong 3 Boss (`Ice Golem`, `Red Ignis`, `Darkness Ignis`) từ `bossCharacterPrefabs` kèm `avoidConsecutiveDuplicateBoss` chống lặp tầng liền kề, tách vị trí khởi đầu (`[Boss_Socket]` cho Ice Golem; `[Ignis_Start_Socket]`/`[Ignis_Landing_Socket]` trên `BossPedestal` cho hai Ignis).
  * Giao diện thống nhất `IBossEncounter` + `BossEncounterEvents` + `BossArenaBoundsHelper` liên kết đồng bộ: 2 kịch bản cắt cảnh mở màn (`BossIntroDirector.cs`: JumpDown cho Ice Golem vs đi bộ xuống cầu thang từ bục 6m cho Ignis), nhạc chiến đấu riêng (`AudioManager.PlayBossMusic`), thanh máu/Poise/tên thích ứng (`BossHUDController.cs`), nhiệm vụ (`QuestEnemyType`), và rương thưởng nguyên liệu đặc thù theo Boss (`LootDropper.ConfigureBossSpecificLoot` do `BossVictoryDirector.cs` cấp phát).
* **5 Nguyên lý cốt lõi:** Báo hiệu đòn đánh (Telegraphing) $\to$ Vờn đối thủ (Pacing & Strafing) $\to$ Bắt nhịp lộn (Roll-Catching bằng Timing Mixup 0.35s) $\to$ Trừng phạt dùng bình thuốc (Heal-Punish) $\to$ Thức tỉnh Phase 2 tại 50% HP (Ice Golem & Red Ignis).
* **Đấu Trường Hiệp Đấu Liên Hoàn (`IceGolemBattleArena`, `RedIgnisBattleArena`, `DarknessIgnisBattleArena`):** Trọng tài tự động hồi phục máu/stamina và reset vị trí giữa các hiệp đấu mà không cần reload scene (trong chế độ Chiến dịch hầm ngục `HasDungeonCampaign()`, Agent tự động bỏ qua bước hồi phục Player khi khởi tạo); `BossVictoryDirector.cs` tự bỏ qua cutscene chiến thắng khi phát hiện đang ở chế độ `BattleArena`.
* **Giao Diện Boss (`BossHUDController.cs`):** Hiển thị thanh Máu (tự đổi màu Frost Cyan / Inferno Red / Void Purple), banner tên riêng (`IceGolemName` / `RedIgnisName` / `DarknessIgnisName`) và thanh chịu đòn Poise của Boss trên `BossCanvas.prefab`.
* **Bot Đối Luyện & Mô Hình ONNX Xuất Xưởng:** `PlayerBotAI.cs` (FSM 9 trạng thái qua Reflection) hỗ trợ huấn luyện cả 3 Boss. Bộ ba Boss đều đã hoàn tất huấn luyện PPO và gắn file `.onnx` trên Prefab ở chế độ `Default` (tự chạy Inference Only khi không nối Trainer): Ice Golem `IceGolem_Run12/IceGolemSoulsAI/IceGolemSoulsAI-1000103.onnx` (`1,000,103` steps, `31` obs, `[5, 8, 2]`), Red Ignis `RedIgnis_Run03/RedIgnisSoulsAI/RedIgnisSoulsAI-716002.onnx` (`716,002` steps, `30` obs, `[5, 6, 2]`), Darkness Ignis `DarknessIgnis_Run04/DarknessIgnisSoulsAI/DarknessIgnisSoulsAI-510845.onnx` (`510,845` steps, `29` obs, `[5, 6, 2]`).
* *(Xem toàn bộ bảng Vector Observations, Discrete Branches và công thức Reward tại [Docs/ML_AGENTS_SPECIFICATION.md](file:///c:/2.tapcodedienloan/DoAnTotNghiep/Infinite%20Labyrinth/Docs/ML_AGENTS_SPECIFICATION.md))*.

---

### E. Phân Hệ Tiến Trình RPG, Kinh Tế Làng Haven, Quest & Save
1. **Rơi Đồ Thế Giới & Danh Sách Tương Tác (`LootDropper.cs`, `InteractionListUI.cs`):**
   * Vật phẩm văng theo hình parabol nhẹ Arc Pop; Rương 3 cấp độ (Thường, Hiếm, Boss) với chùm tia sáng mở nắp đa tầng; Tự động hút Vàng nam châm 3.8m.
   * Danh sách tương tác dọc tập trung bên phải tâm màn hình: người chơi **lăn chuột hoặc bấm phím mũi tên** (hoặc chạm trực tiếp trên Mobile) để chọn món đồ/NPC muốn tương tác.
2. **Giao Diện Túi Đồ 2 Cửa Sổ (`InventoryUIController.cs` - Phím Tab):**
   * **Cửa sổ Trái:** Khung xem trước nhân vật 3D xoay 360° qua RenderTexture (tự động tắt khi đóng túi để tiết kiệm 100% GPU); 5 Ô trang bị (Vũ khí, Giáp, UsableSlot, 2 Ô Trang sức); Bảng chỉ số thời gian thực (ATK, DEF, HP, Stamina).
   * **Ô Phím Tắt UsableSlot (`UsableSlotUI.cs`):** Đặt ở HUD phím [C], hiển thị số lượng dồn stack, tự động cộng dồn khi nhặt, dùng chung cooldown 2.0s chống spam.
   * **Cửa sổ Phải:** 4 Tab phân loại (Tất cả, Vũ khí, Giáp, Vật phẩm) có hoạt ảnh nảy phồng Punch scale; Lưới 30 ô túi đồ; Popup thông tin chi tiết bám theo ô tự đảo góc chống tràn màn hình.
3. **Cấp Độ, EXP & Điểm Tiềm Năng (`PlayerProgression.cs`, `AttributeAllocationUI.cs`):**
   * Level 1-50, vòng tròn EXP chữ C trên HUD, thưởng 3 điểm/cấp cộng vào ATK, HP, Stamina. Nút Tẩy Điểm (Reset Stats) tiêu tốn Vàng.
4. **Làng Haven, Lò Rèn, Nhiệm Vụ & Bia Tập Đánh:**
   * **Chuông Thánh Haven:** Điểm linh hồn hồi phục 100% máu và Respawn sau khi tử trận.
   * **Cường Hóa $+1\dots+5$ (`BlacksmithUIController.cs`):** Công thức lai (Flat + %) tăng ATK, DEF, HP và mở khóa 10 Phù Phép Thần Binh thức tỉnh tại mốc +1, +3, +5; 18 công thức chế tạo (từ nguyên liệu quái thường đến bộ trang bị Lõi của cả 3 Boss) kết hợp sinh chỉ số ngẫu nhiên theo trọng số (`EquipmentAffixGenerator.cs`).
   * **Cửa Hàng (Shop NPC):** Mua/bán trang bị, dược phẩm hồi máu, thể lực và nguyên liệu.
   * **Hệ Thống Nhiệm Vụ & Bia Tập Đánh (`QuestManager.cs`, `QuestData.cs`):** 19 nhiệm vụ (3 Main Quests, 16 Side Quests), NPC giao/trả nhiệm vụ (`QuestGiverInteractable.cs`), HUD chi tiết (`QuestListUI.cs`), Waypoint dẫn đường (`QuestWaypointMarkerUI.cs`) và bia tập đánh (`training_dummy.prefab`) tại Làng Haven.
   * **Tối Ưu Hóa Làng Haven:** Distance LOD & Hibernation cho 61+ NPC (>48m ngủ đông 0% CPU), gộp 94 viên sỏi thành 1 Draw Call, Static batching 214 đối tượng.
5. **Hệ Thống Menu, Cốt Truyện & Lưu Tiến Trình (`MainMenuController`, `SaveManager.cs`):**
   * **MainMenu & Story Comic:** Nền video động (`MainMenuVideoBackground.cs`), truyện tranh mở màn 10 panel kèm âm thanh (`NewGameStoryComicController.cs`), Settings URP (`SettingsUIController.cs`) và PauseMenu phím Esc.
   * **Save System (`SaveManager.cs`, `SaveData.cs`):** Lưu trữ JSON toàn bộ Ngày/Tầng, Level/EXP/Điểm Tiềm Năng, Vàng, Túi đồ 30 ô, Trang bị và Trạng thái Quest.

---

### F. Màn Hình Tải Bất Đồng Bộ & Sinh Hầm Ngục Theo Chặng
* **Bộ Điều Phối Toàn Cục (`LoadingScreenManager.cs` - Singleton DontDestroyOnLoad):**
  * Tự động khởi tạo an toàn qua `EnsureInstance()`.
  * **Pha 1 (0% -> 40%):** Tải Scene từ đĩa vào RAM bất đồng bộ qua `LoadSceneAsync`.
  * **Pha 2 (40% -> 100%):** Liên kết với Coroutine `GenerateWorldRoutine` của `DungeonManager` sinh PCG theo từng chặng (Time-Sliced) rải đều các khung hình, triệt tiêu 100% hiện tượng đơ giật.
  * Giữ màn hình tối thiểu 1.6s chống chớp nháy, hiển thị 21 mẹo chơi ngẫu nhiên và thanh tiến trình Souls-like.

---

### G. Bảng Điều Khiển Quản Trị & Thử Nghiệm (Admin Cheat Console)
* **Dịch Vụ Quản Trị Trung Tâm (`AdminCheatManager.cs` - Phím `~`, `F1`, `F2`):**
  * Singleton tự phục hồi xuyên Scene, khóa chuột và tạm dừng di chuyển khi mở menu.
  * **Teleport Matrix Thích Ứng Scene:** 6 địa danh Làng Haven (Chuông, Cổng, Shop, Lò rèn, Cối xay gió) và 6 địa danh Hầm ngục (Start, Đại Môn Boss, Đấu Trường Boss, Key Shrine, Kho báu, Gác lửng).
  * **Kho Sáng Tạo (Creative Mode):** Tìm kiếm và lấy tức thì toàn bộ 62 `ItemData` trong `Assets/ScriptableObjects/Items/`.
  * **Công Cụ Thử Nghiệm:** Bia tập đánh Dummy 10,000 HP (0 DEF) để test combo sát thương, God Mode, Vô hạn Stamina/Spirit, No Cooldown 0s, Quản lý ngày đêm.
* **Master Dashboard (`ProjectDashboardEditor.cs` - Phím `Ctrl + Alt + D`):** Bảng điều khiển trung tâm trong Editor giúp chuyển cảnh nhanh và truy cập công cụ an toàn.

---

### H. Hệ Thống Bản Đồ Thích Ứng Ngữ Cảnh (Dual Map System - Phím M)
* **Bản Đồ Hầm Ngục PCG (`DungeonMapManager.cs` - DungeonScene):**
  * Vẽ hình học phòng và hành lang 9-slice chuẩn xác từ dữ liệu BSP thời gian thực.
  * Sương mù khám phá (Fog of War) 3 trạng thái: Chưa khám phá, Lân cận, Đã khám phá (sáng vàng gold); Luôn hiển thị Icon Boss, Key Tế Đàn, Phòng Kho Báu.
  * Hỗ trợ lăn chuột / Pinch-Zoom ($1.0\times - 3.5\times$) và kéo chuột / 1-finger Pan.
* **Bản Đồ Toàn Cảnh Làng Haven (`VillageMapManager.cs` - LandScene):**
  * Sử dụng ảnh chụp trực giao $2624 \times 1632$ làm nền bản đồ thế giới.
  * Hiển thị 5 điểm mốc Landmark (Chuông Làng, Cửa Hàng Trang Bị, Tiệm Dược Liệu, Lò Rèn, Cổng Hầm Ngục), Icon Quest/Dummy kèm nhãn nổi bật và Icon xoay theo hướng nhìn người chơi.

---

### I. Hệ Thống Âm Thanh & Nhạc Nền Động Toàn Cục (AudioManager)
* **Kiến Trúc Điều Hành Toàn Cục (`AudioManager.cs` - Singleton DontDestroyOnLoad):**
  * **3 Kênh BGM Độc Lập:** `exploreSource` (Khám phá), `combatSource` (Chiến đấu quái thường), `bossSource` (Đấu Boss ưu tiên cao nhất).
  * **BGM Shuffle & Khoảng Lặng Ngẫu Nhiên (Silence Gap 5-10s):** Chọn ngẫu nhiên bài tiếp theo không trùng bài cũ, chèn khoảng nghỉ 5-10s giữa hai bài để chống mỏi thính giác và tôn vinh âm thanh môi trường.
  * **Combat Grace Period (2.0s):** Chờ 2 giây sau khi quái cuối cùng mất aggro trước khi Fade Out nhạc chiến đấu, tránh ngắt quãng giật cục.
  * **Bể Âm Thanh SFX Pools:** 8 kênh 2D SFX (UI, chém kiếm, tiếng thở thể lực, Story/Quest) và 12 kênh 3D Spatial Audio (xa nghe nhỏ, gần nghe to, linear rolloff 2-25m) cho quái vật, tiếng vỡ thùng gỗ, mở rương báu, chuông thánh.
  * **Live Tuning:** Hỗ trợ điều chỉnh âm lượng trực tiếp lúc Play Mode qua `AudioManagerEditor.cs` và lưu vĩnh viễn vào Prefabs.

---

### J. Nền Tảng Di Động & Điều Khiển Cảm Ứng (Android Mobile Architecture - Đã Hoàn Thành)
* **Cơ Chế Trừu Tượng Hóa Đầu Vào (`MobileControlsManager.cs`, `FloatingJoystick.cs`, `MobileActionButton.cs`, `MobileCameraTouchZone.cs`):**
  * Hỗ trợ đồng thời 2 nguồn Input: Bàn phím/Chuột (PC Standalone) và Virtual Touch Controls (`MobileControlsCanvas.prefab` trên Android).
  * Tự động nhận diện nền tảng (`Application.isMobilePlatform`): Bật Floating Joystick (WASD góc dưới-trái), cụm nút cảm ứng hành động bên phải (Attack, Roll/Sprint Lock giữ > 0.25s, Parry, Jump, Target Lock), cụm phím tắt trên (`MobileTopToggles.cs`: Inventory, Map, Pause) và vùng xoay Camera đa điểm nửa phải; tự động reset trạng thái chạm (`ResetAllStates`) khi mở modal.
* **Thích Ứng Màn Hình & Vùng An Toàn (`SafeAreaFitter.cs`):**
  * Tự động bù trừ khoảng thụt lề cho màn hình tai thỏ/nốt ruồi (`Screen.safeArea`); Cố định tỷ lệ khung hình chuẩn 16:9 (Viewport Rect Pillarbox trên `ThirdPersonCamera.cs`, Canvas Match Height = 1.0, `androidMaxAspectRatio: 1.777778`) chống kéo dãn UI trên màn hình 20:9.
  * Nâng SortingOrder = 20 cho `InteractionListUI` (`InteractionSlotClickHandler.cs`) tách biệt Tap nhặt đồ/nói chuyện NPC và Hold cổng 2.0s; hỗ trợ vuốt Pan 1 ngón và Pinch-Zoom 2 ngón trên Bản đồ.
* **Hồ Sơ Hiệu Năng & Build Android (`Mobile_RPAsset`, `AndroidManifest.xml`):**
  * Unity 6 `AndroidPlayer`, Scripting Backend `IL2CPP`, `ARM64`, API Level 26+, khóa xoay ngang (`LandscapeLeft`/`LandscapeRight`), RenderScale 0.8 & 1 shadow cascade.

---

### K. Hệ Thống Mạng Chơi Chung 4 Người (4-Player Co-op Host-Client Architecture - Kế Hoạch Giai Đoạn 9)
* **Mô Hình Mạng 1 Máy Chủ 3 Khách (1 Host - 3 Clients Listen Server / P2P):**
  * Một máy người chơi đóng vai trò vừa là Host (Server logic) vừa là Client cục bộ; 3 người chơi còn lại kết nối vào qua mạng LAN hoặc Room Code Relay.
  * Tối đa 4 người chơi cùng khám phá Làng Haven và Hầm Ngục PCG.
* **Cơ Chế Tái Lập Hầm Ngục Qua Hạt Giống (Seed-based PCG Replication):**
  * Host sinh ngẫu nhiên số nguyên `dungeonSeed` và đồng bộ tới 3 Clients khi chuyển cảnh.
  * Cả 4 máy tự thực thi thuật toán sinh BSP, Room Analyzer và Decorator cục bộ theo seed chung, bảo đảm 100% hình học 3D, phòng gác lửng và đạo cụ trùng khớp hoàn hảo mà không tốn băng thông truyền tải mesh mạng.
* **Điều Hành Quái & Trùm Tập Trung Tại Host (Host-Authoritative AI):**
  * Máy Host nắm quyền điều khiển toàn bộ logic AI quái Skeleton, Token Director và Bộ Ba Trùm (Ice Golem, Red Ignis, Darkness Ignis, bao gồm cả ML-Agents model inference).
  * Trạng thái vị trí, hoạt ảnh, thanh máu và hitbox tấn công của quái/boss được Host đồng bộ một chiều xuống 3 Clients.
  * Cân bằng độ khó Co-op động: Tự động scale lượng máu và sát thương quái/boss theo số lượng người chơi trong phòng ($1\dots 4$ người).
* **Cơ Chế Rơi Đồ Độc Lập & Cứu Đồng Đội (Instanced Loot & Team Revive):**
  * **Instanced Loot:** Khi quái chết hoặc mở rương, hệ thống roll rơi đồ riêng biệt cho từng Client, tránh tranh giành đồ.
  * **Team Revive:** Người chơi hết máu không chết ngay mà rơi vào trạng thái gục ngã (Downed); đồng đội có thể lại gần giữ phím tương tác để cứu sống. Chỉ kết thúc ván đấu (YOU DIED) khi toàn bộ 4 thành viên cùng gục ngã.

---

## 3. Quản Lý Trạng Thái Toàn Cục & Chuẩn Mực Thiết Kế

### A. Quản Lý Dữ Liệu Xuyên Cảnh (Persistence & Routing)
* **`GameManager.cs` & `SaveManager.cs` (DontDestroyOnLoad):** Lưu trữ trạng thái toàn cục `CurrentDay`, `CurrentFloor`, dữ liệu Save JSON (`SaveData.cs`) và điều phối chuyển cảnh:
  * `MainMenuScene` $\to$ `LandScene` (qua Story Comic khi New Game hoặc nạp Save khi Continue).
  * `LandScene` $\to$ `DungeonScene` (qua Cổng Dịch Chuyển).
  * `DungeonScene` (hạ Boss) $\to$ Popup lựa chọn: Về Làng (bảo toàn đồ, qua ngày mới) hoặc Đi tiếp (tăng tầng, sinh hầm ngục mới).
  * `DungeonScene` (tử trận) $\to$ Tự động chuyển về `LandScene` tại vị trí Chuông Làng, qua ngày mới.
* **Kiến Trúc Hướng Dữ Liệu (Data-Driven with ScriptableObjects):** Toàn bộ dữ liệu vật phẩm (`ItemData`), công thức rèn (`CraftingRecipe`), nâng cấp (`BlacksmithUpgradeConfig`), và nhiệm vụ (`QuestData`) được lưu trữ thành các assets độc lập, dễ dàng mở rộng mà không cần sửa mã nguồn.

### B. Quy Chuẩn Layer, Tag & Non-Destructive Tooling
* **Quy ước Layers:**
  * Layer 3: `Player` (dùng riêng cho Culling Mask của Character Preview Camera).
  * Layer 7: `Obstacle` (Vật cản tĩnh).
  * Layer 8: `Damageable` (Thùng gỗ đập được, quái vật, đối tượng nhận đòn).
  * Layer 10: `DungeonFloor` (Bề mặt sàn hầm ngục phục vụ Bake NavMesh).
* **Nguyên tắc Non-Destructive Tooling:**
  * Tuyệt đối không sử dụng `[InitializeOnLoadMethod]` trong các tool Editor để đè thông số (ngoại trừ kiểm tra `loopTime = false` trên clip chết), bảo toàn 100% dữ liệu cân chỉnh của người dùng trong Inspector.
