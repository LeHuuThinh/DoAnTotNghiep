# Danh Sách Nhiệm Vụ Phát Triển (Active Tasks Roadmap) - Infinite Labyrinth

> [!TIP]
> **Hướng dẫn gọi việc cho AI:** Khi mở phiên chat mới, chỉ cần nhắc tên hoặc mã nhiệm vụ cần làm:  
> _Ví dụ:_ `"Đọc Docs/ACTIVE_TASKS.md và Docs/SYSTEM_ARCHITECTURE.md. Hãy cùng tôi làm Task COOP-01: Kiến trúc mạng & Sảnh chờ."`  
> _Lưu ý:_ Toàn bộ ghi chú kỹ thuật sâu và nhật ký sửa lỗi của các task đã xong được lưu trữ tại [Docs/TASK_HISTORY_ARCHIVE.md](file:///c:/2.tapcodedienloan/DoAnTotNghiep/Infinite%20Labyrinth/Docs/TASK_HISTORY_ARCHIVE.md).

---

## 📊 Bảng Tổng Quan Tiến Độ Dự Án (Project Progress Dashboard)

| Giai Đoạn | Tên Phân Hệ | Số Lượng Task | Trạng Thái | Tiến Độ (%) | Ghi Chú |
| :---: | :--- | :---: | :---: | :---: | :--- |
| **Giai đoạn 1** | Hoàn Thiện Trải Nghiệm Hầm Ngục (PCG & Combat) | 24 / 24 | ✅ Hoàn thành | **100%** | PCG, Đồ họa, Combat Souls-like, Boss Arena D-02, ARPG Damage & Floating Numbers |
| **Giai đoạn 2** | Vòng Lặp Trò Chơi & Quản Lý Ngày (Core Loop) | 3 / 3 | ✅ Hoàn thành | **100%** | GameManager, Tử trận chuông làng, Thắng tầng qua cổng |
| **Giai đoạn 3** | Kinh Tế, Tiến Trình RPG & Ngôi Làng Haven | 19 / 19 | ✅ Hoàn thành | **100%** | Shop RPG-07, Lò rèn RPG-08, Ma trận rơi đồ RPG-09, Cân bằng RPG-12, Trang sức RPG-14, RPG-16, Potions RPG-17 |
| **Giai đoạn 4** | Điểm Nhấn Đồ Án - Bộ Ba Trùm Souls-like & ML-Agents | 10 / 10 | ✅ **Hoàn thành** | **100%** | **Hoàn tất 3 Boss (Ice Golem, Red Ignis, Darkness Ignis BOSS-06) & Huấn luyện đóng gói ONNX (ML-01..04)** |
| **Giai đoạn 5** | Giao Diện Hoàn Chỉnh, Cốt Truyện, Quest, Save & Âm Thanh | 8 / 8 | ✅ **Hoàn thành** | **100%** | Menu POL-01, Audio POL-02, Maps POL-03/04, Idle POL-05, Save SAVE-01, Quest QUEST-01, Aggro/Story POL-06 |
| **Giai đoạn 6** | Công Cụ Kiểm Thử & Quản Trị (Admin Debug) | 5 / 5 | ✅ Hoàn thành | **100%** | Admin Console (phím `~`), Master Dashboard (Ctrl+Alt+D), Teleport, God Mode, Cheats RPG |
| **Giai đoạn 7** | Tối Ưu Hệ Thống Inventory, UI & Vòng Đời Ứng Dụng | 6 / 6 | ✅ Hoàn thành | **100%** | UsableSlot, Drag & Drop, Punch scale, Scene Cleanup, Healing VFX |
| **Giai đoạn 8** | Xuất Bản Nền Tảng Android & Tối Ưu Di Động | 4 / 4 | ✅ **Hoàn thành** | **100%** | Touch Controls, Mobile UI, PlayerSettings, Build APK & Tinh chỉnh điện thoại thật |
| **Giai đoạn 9** | Hệ Thống Chơi Chung 4 Người (Co-op Multiplayer) | 0 / 5 | 🟡 **ĐANG THỰC HIỆN** | **0%** | **Giai đoạn cuối cùng còn lại: 1 Host 3 Clients (P2P), Seed PCG, Boss/AI Sync & Team Revive** |

> **🔥 TRỌNG TÂM HIỆN TẠI (CURRENT FOCUS):**  
> 🎯 **Duy nhất còn lại `Giai đoạn 9 (Co-op 4 Người):`** Triển khai hệ thống chơi chung tối đa 4 người (1 Host, 3 Clients) — bắt đầu từ **`COOP-01` đến `COOP-05`**.

---

## 🚩 GIAI ĐOẠN 1: Hoàn Thiện Trải Nghiệm Chơi Hầm Ngục (Dungeon Playability)

- [x] **CH-01: Commit Git Checkpoint** - Lưu trữ mốc phát triển an toàn trước khi đại tu.
- [x] **PCG-01: Templates kiến trúc tàn tích (8 Wall) & Tiểu cảnh đạo cụ (5 Props)** - Bounding box tự động, xoay 4 hướng, cấm đè props (`forbiddenTiles`).
- [x] **PCG-02: Trang trí Gác lửng Tầng 2 & Đuốc sàn tự do** - Khớp cao độ 8m, cờ hiệu treo tường, gộp mesh tĩnh theo Material.
- [x] **REF-01: Tái cấu trúc phân rã `DungeonPropDecorator.cs`** - Phân rã God Class (1.700 dòng) thành 7 sub-modules Facade sạch sẽ.
- [x] **FIX-01: Đồng bộ Bake NavMesh sau Props** - Quái không đi xuyên qua bàn ghế, thùng gỗ và đạo cụ hầm ngục.
- [x] **FIX-02: Cập nhật đường dẫn Prefabs & Triệt tiêu Warning / NRE** - Tự động định vị thư mục Dungeon prefabs thông minh.
- [x] **FIX-03: Vùng đệm an toàn Start Room Min Gap** - Ngăn phòng thường sinh quá sát phòng khởi đầu, dẫn lối hành lang an toàn.
- [x] **FIX-04: Khóa cứng Serialized Prefabs vào Scene** - `IPreprocessBuildWithReport` tự động nhúng 80+ Prefabs vào `DungeonScene.unity` trước khi build `.exe`.
- [x] **PCG-03: Thùng gỗ đập được & Rương báu** - Sinh cụm thùng gỗ (`BreakableProp`) bằng thuật toán Poisson Disk Sampling (`PoissonDiskSampler`, `barrelClusterMinDistance = 4.0m`), rương (`ChestInteractable`), gán socket và NavMeshModifier.
- [x] **OPT-01: Tối ưu hiệu năng URP & Hệ thống Ánh sáng (110+ FPS)** - Culling kép PointLight & Particle, triệt tiêu Shadow Caster vô ích, đệm 6m.
- [x] **OPT-02: Tối ưu hiệu năng LandScene Làng Haven (110+ FPS)** - Gộp 94 viên sỏi, Distance LOD & Hibernation cho 61 NPC, Static batching.
- [x] **UI-01: Cập nhật PlayerHUD 3 thanh tài nguyên Souls-like** - Thanh máu kèm Ghost Bar vàng, thanh thể lực Stamina, cụm 4 sao Spirit.
- [x] **UI-02: Cải tiến thanh máu quái vật World Space** - Billboard 3D vuông góc camera, tô màu đỏ tươi Souls-like từ sprite grayscale, Ghost Bar trễ.
- [x] **UI-03: Tối ưu hóa Canvas quái vật** - Tắt Canvas khi ở xa/ngủ đông, ẩn khi quái 100% HP, tắt GraphicRaycaster.
- [x] **UI-04: Cụm sao năng lượng Spirit Stars** - Nạp đầy khi đánh trúng/parry, tiêu hao khi kích hoạt chiêu E (60), Q (90), R (175).
- [x] **D-01: Cơ chế cửa hầm ngục & Cửa Đại Môn Boss** - Cửa phòng thường mở tự do, Đại Môn Boss khóa cứng, cần Chìa Khóa Tế Đàn để mở.
- [x] **VFX-01: Hiệu ứng chém & Sóng kiếm E** - Particle kiếm khí, nháy sáng va chạm, vệt kiếm cơ bản.
- [x] **VFX-02: Hiệu ứng phép nổ diện rộng Q & Ult R** - Vòng ma pháp chấn địa chiêu Q, cột sáng thiên thạch khổng lồ chiêu R.
- [x] **SKILL-01: Logic thi triển kỹ năng E, Q, R** - Trừ thể lực/spirit, kích hoạt hitbox sát thương, hitlag và rung chấn màn hình.
- [x] **UI-SKILL-01: Giao diện Kỹ năng & Cooldown (`SkillIconUI.cs`)** - Phản hồi 2 tầng: Corner sáng khi đủ Spirit, CDFill phủ mờ đếm ngược giây hồi.
- [x] **COMBAT-02: Thanh chịu đòn Poise (Player & Quái vật)** - Siêu giáp (Super Armor) khi còn Poise, vỡ thế (Stagger) ngắt chiêu khi Poise về 0.
- [x] **COMBAT-DMG-01: Chuẩn hóa công thức phòng thủ ARPG** - Công thức giảm sát thương DR % chuẩn $Damage = Attack \times \frac{100}{100 + DEF}$.
- [x] **COMBAT-DMG-02: Số sát thương bay 3D (Floating Damage Numbers)** - Object Pool 40 TextMeshPro 3D, bay hình vòng cung, đổi màu theo loại đòn.
- [x] **D-02: Đấu trường Boss Arena & Cắt cảnh chiến thắng** - Đấu trường vòm trần 16m, bục đá 12m, cutscene VICTORY ACHIEVED giáng thế rương & cổng.

---

## 🚩 GIAI ĐOẠN 2: Vòng Lặp Trò Chơi & Quản Lý Ngày (Core Game Loop & Day System)

- [x] **GM-01: Bộ Não Vòng Lặp & Quản Lý Ngày/Tầng (`GameManager.cs`)** - Singleton lưu trữ `CurrentDay` & `CurrentFloor`, HUD góc trên, biểu ngữ điện ảnh.
- [x] **GM-02: Cơ Chế Tử Trận & Hồi Sinh Tại Chuông Làng (`DeadScreenUIController.cs`)** - Màn hình YOU DIED, hồi sinh tại Chuông Làng Haven, qua Day N+1.
- [x] **GM-03: Cơ Chế Chiến Thắng & Lựa Chọn Đi Tiếp / Về Làng (`VictoryPortalUI.cs`)** - Rương Boss bục đá, cổng dịch chuyển, UI 2 lựa chọn Về Làng (bảo toàn đồ) hoặc Xuống Tầng Kế.

---

## 🚩 GIAI ĐOẠN 3: Kinh Tế, Tiến Trình RPG & Ngôi Làng Haven (Inventory, Progression, Shop & Blacksmith)

- [x] **RPG-01: Kiến trúc Dữ liệu Vật phẩm & Kho đồ (`ItemData.cs`, `InventoryManager.cs`)** - ScriptableObject, 30 ô túi đồ, Tiền Vàng, Equip/Unequip/Use/Drop.
- [x] **RPG-02: Rơi đồ thế giới từ Quái, Thùng gỗ & Rương (`LootDropper.cs`)** - Hiệu ứng nảy vòng cung Arc Pop, rương 3 cấp độ, tự động hút Vàng.
- [x] **RPG-03: Tương tác Nhặt đồ (Prompt UI & Feed Thông Báo Mép Trái)** - Bảng nổi khi lại gần, feed thông báo nhặt đồ trượt mượt mà mép trái.
- [x] **RPG-04: Giao diện Túi Đồ 2 Cửa Sổ (Dual-Pane Screen - Phím Tab)** - Xem trước 3D nhân vật xoay 360°, lưới 30 ô, tab phân loại, popup chi tiết vật phẩm.
- [x] **RPG-05: Cấp độ, Kinh nghiệm & Phân bổ Điểm Tiềm Năng (`PlayerProgression.cs`)** - Level 1-50, thưởng 3 điểm/cấp cộng vào ATK/HP/Stamina, tẩy điểm bằng Vàng.
- [x] **SYS-01: Hệ Thống Tương Tác Đa Năng Universal Interaction (`IInteractable`, `PlayerInteraction`)** - Chuẩn hóa Tap/Hold phím F, thanh HoldFill dâng dọc.
- [x] **SYS-02: Danh Sách Tương Tác Dọc & Cuộn Chuột Tập Trung (`InteractionListUI.cs`)** - Hợp nhất toàn bộ NPC/Rương/Đồ rơi vào 1 danh sách, lăn chuột chọn mục.
- [x] **RPG-06: Cơ sở dữ liệu vật phẩm mở rộng (hiện tại 62 `ItemData`)** - 20 Vũ khí, 8 Giáp, 11 Trang sức, 15 Nguyên liệu, 6 Dược phẩm, Vàng & Chìa khóa Boss.
- [x] **RPG-07: Hệ Thống Cửa Hàng Làng Haven (Shop NPC - Tiệm Trang Bị & Dược Liệu)** - 2 NPC Shop, mua/bán đa dạng, bộ lọc danh mục, xác nhận số lượng.
- [x] **RPG-08: Thợ Rèn Haven & Cường Hóa / Chế Tạo Thần Binh (`BlacksmithUIController.cs`)** - Cường hóa $+1\dots+5$, 10 Phù phép thức tỉnh, 18 công thức chế tạo (`CraftingRecipe`).
- [x] **RPG-09: Ma Trận Rơi Đồ Toàn Diện & 2 Đá Quý (`MonsterGem`, `BossGem`)** - Bảng tỷ lệ rơi đồ chi tiết theo quái thường, quái tinh nhuệ, thùng và Boss.
- [x] **RPG-10: Cân bằng Kinh tế Vàng & Giá bán Shop** - Tỷ lệ giá bán lại 35% giá gốc, cân bằng giá mua thuốc, nâng cấp và rèn đồ.
- [x] **RPG-11: Cân bằng Rơi Nguyên liệu Lò Rèn theo Tầng** - Phân bổ đá cường hóa và nguyên liệu chế tạo từ tầng 1 đến tầng sâu.
- [x] **RPG-12: Hệ Thống Cân Bằng Độ Khó Hầm Ngục (`DungeonDifficultyScaler.cs`)** - Scale quái $+35\%$ HP ($+10\%$ thêm từ T4+), $+18\%$ ATK, $+3$ DEF, $+25\%$ EXP/tầng, nhịp đánh & Token theo tầng; Boss $+40\%$ HP ($+15\%$ thêm từ T4+), $+18\%$ ATK, $+4$ DEF; Elite trần `40%` ở T9+ (không scale Poise, giữ nguyên tỷ lệ spawn).
- [x] **RPG-14: Hệ Thống Trang Sức Phụ Trợ (2 Ô Accessory Slots)** - Trang sức tăng substat ngẫu nhiên, mở rộng 2 ô trang bị trên giao diện.
- [x] **RPG-15: Cân bằng Thể lực & Tiêu hao Combat** - Cân bằng lượng stamina tiêu hao cho Roll, Sprint, Light Attack, Heavy Attack và Parry.
- [x] **RPG-16: Cơ chế Cường hóa Linh hoạt & Giá bán Động** - Giá bán tăng theo cấp cường hóa $+1\dots+5$ và phẩm cấp trang bị.
- [x] **RPG-17: Hệ Thống Bình Dược Phẩm Tiêu Hao (6 Loại Potions & Buffs)** - Máu, Thể lực, Cuồng nộ, Tinh thần; chống uống lãng phí khi đầy chỉ số.

---

## 🚩 GIAI ĐOẠN 4: Điểm Nhấn Đồ Án - Bộ Ba Trùm Souls-like & ML-Agents

- [x] **BOSS-01: Trùm Băng Ice Golem (`Boss_IceGolem.prefab`, `IceGolemController.cs`)** - 1500 HP, 35 DEF, 500 Poise, 7 kỹ năng (RunAttack 22m/s), Phase 2 Cuồng Nộ 50% HP, JumpDown intro, chống xuyên cửa.
- [x] **BOSS-02: Trùm Lửa Red Ignis - Khung Xương, Áo Choàng & Kiếm (`Boss_RedIgnis.prefab`)** - Vật lý tóc & áo choàng 14 SpringBones + 16 colliders, kiếm Siu Nhân Đỏ chuẩn hóa T-Pose.
- [x] **BOSS-03: Trùm Lửa Red Ignis - Bộ Điều Khiển Chiến Đấu (`RedIgnisController.cs`)** - 1200 HP, 400 Poise (Prefab 500), 5 chiêu thức (bổ sung `Attack5RI` bổ kiếm AoE nặng tua nhanh windup & bù góc xoay `+55°`, tầm 35m/32m xuyên mục tiêu, JumpAttack 17.5m/s), tách tốc độ lùi 1.8m/s, đồng bộ `WalkSpeed` đi ngang `1.08f`.
- [x] **BOSS-04: Hệ Thống Vệt Kiếm `IgnisSwordTrail.cs`, Combo 4 Nhát & Gồng Kiếm Phase 2** - Dynamic ribbon mesh Catmull-Rom, sửa root yaw combo, kiếm lửa bốc cháy $+10$ DMG.
- [x] **BOSS-05: Tối Ưu Hóa Setup Editor Không Phá Hủy (Non-Destructive Tooling)** - Gỡ bỏ ghi đè thông số Inspector, sửa lỗi biên dịch CS0136.
- [x] **BOSS-06: Trùm Bóng Tối Darkness Ignis (`Boss_DarknessIgnis.prefab`, `DarknessIgnisController.cs`)** - Model `IgnisTim` & `KiemTim`, 1200 HP, 25 DEF, 500 Poise (Weaken khi vỡ thế, góc bù $+20^\circ$), 5 chiêu (`HorizontalSlashDI`, `JumpAttackDI`, `ComboAttackDI`, `TeleportSlashDI`, `AttackSlashDI`), xoay vòng chiêu công bằng (`enforceBalancedSkillRotation`), 11 SpringBones.
- [x] **ML-01: Tích hợp Gói Unity ML-Agents 4.1.0 & Môi Trường Huấn Luyện Python** - Cấu hình PPO (`IceGolem_PPO`, `RedIgnis_PPO`, `DarknessIgnis_PPO`), PyTorch `2.2.2+cpu`, chuẩn Unity 6.
- [x] **ML-02: Thiết kế & Huấn luyện Agent Ice Golem (`IceGolemAgent.cs`, `IceGolemBattleArena.cs`)** - 31 Vector Obs, 3 Branches `[5, 8, 2]`, thưởng Roll-Catch & Heal-Punish, model `IceGolem_Run12/IceGolemSoulsAI-1000103.onnx` (`1,000,103` steps).
- [x] **ML-03: Thiết kế Agent Red Ignis & Darkness Ignis (`RedIgnisAgent.cs`, `DarknessIgnisAgent.cs`)** - Spacing `3.5m - 6.5m` (Red Ignis) / `3.2m - 6.0m` (Darkness Ignis), `jumpAttackMinDistance = 7.0f` / `10.0f`, Endless Arena Rounds, tránh lặp chiêu, chống kẹt va chạm; Red Ignis nâng cấp 30 Obs (thêm `isPlayerHealingWindow` & `lastUsedSkillIndex`) & Action `[5, 6, 2]` (5 skill).
- [x] **ML-04: Huấn Luyện Đa Sàn Đấu & Đóng Gói Model ONNX Cho Bộ Ba Trùm** - Hoàn tất train và gắn model trên cả 3 Prefab (`BehaviorType = Default`): `IceGolem_Run12/IceGolemSoulsAI-1000103.onnx` (`1,000,103` steps), `RedIgnis_Run03/RedIgnisSoulsAI-716002.onnx` (`716,002` steps, bản 5 skill) & `DarknessIgnis_Run04/DarknessIgnisSoulsAI-510845.onnx` (`510,845` steps).

---

## 🚩 GIAI ĐOẠN 5: Giao Diện Hoàn Chỉnh, Cốt Truyện, Nhiệm Vụ, Save & Âm Thanh

- [x] **POL-01: Hệ Thống Menu Hoàn Chỉnh (`MainMenuController`, `SettingsUIController`, `PauseMenuController`)** - Hoàn thiện MainMenu (video BG động), Settings URP (RenderScale/Shadows/FXAA/SMAA/Audio), PauseMenu phím Esc.
- [x] **POL-02: Hệ Thống Âm Thanh Toàn Diện (SFX & Dynamic BGM System)** - `AudioManager.cs` 3 kênh BGM, Shuffle & Silence Gap 5-10s, SFX pools 2D/3D cho Player, Quái, Môi trường, UI, Story & Quest.
- [x] **POL-03: Bản Đồ Hầm Ngục Toàn Màn Hình & Sương Mù (`DungeonMapManager.cs` - Phím M)** - Vẽ hình học BSP 9-slice, Fog of War 3 trạng thái, icon Boss/Key/Treasure, Zoom/Pan mượt.
- [x] **POL-04: Bản Đồ Toàn Cảnh Làng Haven (`VillageMapManager.cs` - Phím M)** - Nền trực giao 2624x1632, 5 địa danh cố định + Quest/Dummy icons, theo dõi vị trí Player live.
- [x] **POL-05: Tự Do Cử Động 2 Tay & Thu/Phóng Kiếm Cho Động Tác Idle** - Kiếm thu nhỏ 0.22s giải phóng 2 tay khi vươn vai/khởi động, búng nở 0.25s tức thì khi bấm combat.
- [x] **SAVE-01: Hệ Thống Lưu & Nạp Tiến Trình (`SaveManager.cs`, `SaveData.cs`)** - Lưu trữ JSON toàn bộ Ngày/Tầng, Level/EXP/Stats, Vàng, Túi đồ 30 ô, Trang bị & Tiến độ Quest.
- [x] **QUEST-01: Hệ Thống Nhiệm Vụ & Bia Tập Đánh Làng Haven (`QuestManager.cs`, `QuestData.cs`)** - NPC giao/trả nhiệm vụ, HUD chi tiết & Waypoint dẫn đường, kèm `training_dummy.prefab` tại làng test sát thương.
- [x] **POL-06: Cốt Truyện Mở Màn, Chỉ Báo Aggro Quái & Thanh Poise Boss** - Truyện tranh 10 panel (`NewGameStoryComicController.cs`), icon cảnh báo quái aggro (`EnemyAggroIndicatorUI.cs`), thanh Poise Boss (`BossHUDController.cs`).

---

## 🚩 GIAI ĐOẠN 6: Công Cụ Kiểm Thử & Quản Trị Viên (Admin & Debug Tooling)

- [x] **ADM-01: Bộ Não Điều Hành Cheat & Teleport (`AdminCheatManager.cs`)** - Singleton tự phục hồi, teleport theo Scene (6 điểm làng Haven, 6 điểm hầm ngục), quản lý Ngày.
- [x] **ADM-02: Bộ Cheats Chiến Đấu, Sinh Tồn & Bia Tập Đánh (10,000 HP Dummy)** - God Mode, Vô hạn Stamina/Spirit, No Cooldown 0s, Bia tập combo 10k HP.
- [x] **ADM-03: Giao Diện Admin Console UI (`AdminCheatUI.cs`) & Chế Độ Sáng Tạo** - 5 Tab Dark RPG (phím `~`), Kho Sáng Tạo 62 `ItemData`, Mini Debug Overlay FPS/tọa độ.
- [x] **ADM-04: Đóng Gói Prefab Admin Cheat Console** - Tái sử dụng an toàn: `Assets/Prefabs/Admin/AdminCheatCanvas.prefab`.
- [x] **DEV-01: Master Dashboard Điều Khiển Dự Án (`ProjectDashboardEditor.cs`)** - Bảng điều khiển `Ctrl + Alt + D`, điều hướng Scene nhanh, lưu trữ công cụ cũ vào Archive.

---

## 🚩 GIAI ĐOẠN 7: Tối Ưu Hệ Thống Inventory, UI & Vòng Đời Ứng Dụng (Lifecycle & Cleanup)

- [x] **INV-01: Hoạt ảnh chọn Tab & Phím tắt kỹ năng / UsableSlot** - Hiệu ứng nảy phồng Punch scale cho TabBar, phím dùng thuốc và icon kỹ năng.
- [x] **INV-02: Ô Trang Bị Dược Phẩm UsableSlot & Tự Động Cộng Dồn** - Slot nhanh HUD phím [C], cooldown chung 2s, vứt đồ parabol 3D kèm glow Rarity.
- [x] **FIX-04: Sửa lỗi Scene Cleanup Error khi dừng Play Mode** - Triệt tiêu lỗi sinh GameObject ma của `LoadingScreenManager` khi thoát game.
- [x] **UI-07: Đồng bộ CanvasGroup cho AdminCheatCanvas & Rarity Visuals** - Sửa lỗi menu tàng hình, đổi màu nền phẩm cấp Popup vật phẩm thời gian thực.
- [x] **VFX-03: Hiệu Ứng Hồi Máu Healing VFX** - Hiệu ứng hạt ôm trọn thân người chơi khi uống bình máu hoặc cầu nguyện Chuông Làng.
- [x] **FIX-05: Sửa lỗi tháo/gắn trang bị hồi đầy máu miễn phí** - Bảo toàn máu và thể lực hiện tại khi thay đổi Max HP / Max Stamina.

---

## 🚩 GIAI ĐOẠN 8: Xuất Bản Nền Tảng Android & Tối Ưu Di Động (Android Porting & Mobile Experience)

- [x] **AND-01: Hệ Thống Điều Khiển Cảm Ứng Di Động (`FloatingJoystick`, `MobileActionButton`, `MobileCameraTouchZone`, `MobileControlsManager`)** - Joystick góc trái, cụm nút hành động & Sprint Lock, vùng vuốt camera đa điểm nửa phải, tự ẩn/hiện theo nền tảng.
- [x] **AND-02: Thích Ứng Giao Diện & Tương Tác Di Động (`SafeAreaFitter`, `MobileTopToggles`, `InteractionSlotClickHandler`)** - Chạm trực tiếp danh sách nhặt đồ/NPC (tách Tap vs Hold), nút góc trên, nút `[X]` đóng modal, xử lý vùng an toàn tai thỏ/nốt ruồi.
- [x] **AND-03: Cấu Hình Môi Trường & Thiết Lập Android Player Settings** - Unity 6 Android (`IL2CPP`, `ARM64`, API 26+, `LandscapeLeft/Right`), URP `Mobile_RPAsset`, `AndroidManifest.xml`.
- [x] **AND-04: Xuất Bản File APK & Hiệu Chỉnh Trải Nghiệm Thiết Bị Thật** - Đồng bộ tâm `FloatingJoystick`, khóa tỷ lệ 16:9 Pillarbox chống bẹp UI trên màn hình 20:9, hỗ trợ Pinch-Zoom Map & hoàn thiện tương tác chạm trên điện thoại thật.

---

## 🚩 GIAI ĐOẠN 9: Hệ Thống Chơi Chung 4 Người (4-Player Co-op Multiplayer - 1 Host, 3 Clients)

- [ ] **COOP-01: Kiến Trúc Mạng & Sảnh Chờ Kết Nối (Network Framework & Room Lobby)** *(CHƯA LÀM)*
  - [ ] Tích hợp Framework mạng (Unity Netcode for GameObjects - NGO kết hợp Unity Transport / Relay hoặc LAN IP).
  - [ ] Cơ chế Tạo Phòng (Host Game) & Vào Phòng (Join Game) tối đa 4 người chơi (1 máy làm Host, 3 máy làm Client qua LAN hoặc Room Code).
  - [ ] Giao diện Sảnh chờ (Lobby UI): Danh sách người chơi trong phòng, trạng thái Sẵn sàng (Ready), chọn màu sắc / ngoại trang đại diện.
- [ ] **COOP-02: Đồng Bộ Hóa Người Chơi Mạng (Player Network Synchronization)**
  - [ ] Tách biệt Local Player (nhận Input, điều khiển Camera) và Remote Players (chỉ nhận dữ liệu nội suy chuyển động qua mạng).
  - [ ] Đồng bộ Vị trí & Hướng xoay mượt mà (`NetworkTransform`), Hoạt ảnh chiến đấu & lăn né (`NetworkAnimator`).
  - [ ] Đồng bộ thanh Máu, Thể lực, Poise và trạng thái trang bị của đồng đội qua `NetworkVariable`.
- [ ] **COOP-03: Đồng Bộ Hóa Sinh Hầm Ngục Tự Động (Networked PCG Dungeon Replication)**
  - [ ] Đồng bộ Hạt Giống Sinh Ngẫu Nhiên (Seed-based Replication): Máy Host sinh ngẫu nhiên `dungeonSeed` và gửi cho 3 Clients. Cả 4 máy tự chạy thuật toán BSP/Decorator cục bộ với cùng 1 seed, bảo đảm hình học hầm ngục, phòng gác lửng, đuốc, thùng gỗ trùng khớp 100% với chi phí băng thông cực thấp.
  - [ ] Đồng bộ trạng thái Cửa mở, Đại Môn Boss và Cổng Dịch Chuyển thời gian thực qua Server RPC.
- [ ] **COOP-04: Đồng Bộ Hóa Quái Vật, AI & Trùm Học Máy (Host-Authoritative Monster & Boss AI)**
  - [ ] Mô hình Host-Authoritative: Máy Host chịu trách nhiệm điều phối toàn bộ AI quái vật Skeleton, Token Pool và Bộ Ba Trùm (Ice Golem / Red Ignis / Darkness Ignis, quyết định ML-Agents).
  - [ ] Đồng bộ vị trí, đòn đánh, trạng thái Enrage Phase 2 và lượng máu của Boss sang 3 Clients.
  - [ ] Cân bằng độ khó Co-op động (Dynamic Co-op Scaling): Tự động nhân hệ số máu và sát thương quái/boss theo số lượng người chơi có mặt trong phòng ($1\dots 4$ người).
- [ ] **COOP-05: Hệ Thống Chiến Đấu Mạng, Rơi Đồ & Cứu Đồng Đội (Combat, Loot & Team Revive)**
  - [ ] Server-Authoritative Combat: Máy Host xác thực hitbox sát thương để triệt tiêu hiện tượng lag giật và gian lận.
  - [ ] Cơ chế Rơi Đồ Co-op: Rơi đồ độc lập (Instanced Loot - mỗi người chơi nhìn thấy và nhặt phần đồ riêng của mình) chống tranh giành tài nguyên.
  - [ ] Cơ chế Gục Ngã & Cứu Hồi Sinh (Downed & Revive): Khi 1 người chơi cạn máu, rơi vào trạng thái quỳ gối gục ngã; đồng đội có thể lại gần giữ nút F để cứu sống. Trận đấu chỉ thất bại (Game Over) khi toàn bộ 4 thành viên cùng gục ngã.
