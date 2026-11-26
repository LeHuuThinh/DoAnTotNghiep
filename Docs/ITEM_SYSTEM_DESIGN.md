# Bản Thiết Kế Hệ Thống Vật Phẩm (Item & Economy System) - Infinite Labyrinth

> **Dự án:** Infinite Labyrinth (Game 3D Action RPG Roguelite - Đồ Án Tốt Nghiệp)  
> **Phiên bản:** v2.0 - Core RPG Progression System  
> **Tài liệu liên quan:** [SYSTEM_ARCHITECTURE.md](file:///c:/2.tapcodedienloan/!%20Đồ%20án%20tốt%20nghiệp/Infinite%20Labyrinth/Docs/SYSTEM_ARCHITECTURE.md), [ACTIVE_TASKS.md](file:///c:/2.tapcodedienloan/!%20Đồ%20án%20tốt%20nghiệp/Infinite%20Labyrinth/Docs/ACTIVE_TASKS.md)

---

## 1. Triết Lý Thiết Kế Hệ Thống (Design Philosophy)

Hệ thống Item của *Infinite Labyrinth* đóng vai trò là chiếc cầu nối tuần hoàn khép kín giữa **Hành Trình Chinh Phạt Hầm Ngục (`DungeonScene`)** và **Sự Phát Triển Vững Chắc Tại Ngôi Làng (`LandScene`)**:

```mermaid
flowchart LR
    subgraph Dungeon ["Hầm Ngục (DungeonScene)"]
        Drop["Đánh 4 Quái Skeleton<br/>Đập 3 Thùng Gỗ<br/>Mở 3 Rương Báu & Diệt 3 Boss"] --> Gather["Thu thập: Vàng, Đá Cường Hóa,<br/>Nguyên Liệu Quái, Phôi Trang Bị"]
    end
    
    Gather --> ReturnVillage["Chiến Thắng / Tử Trận<br/>Mang tài sản về Làng"]
    
    subgraph Village ["Ngôi Làng (LandScene)"]
        ReturnVillage --> Shop["Cửa Hàng (Shop NPC):<br/>- Bán đồ thừa lấy Vàng<br/>- Mua nhu yếu phẩm & trang bị cơ bản"]
        ReturnVillage --> Blacksmith["Lò Rèn (Blacksmith NPC):<br/>- Cường hóa vũ khí (+1 -> +5)<br/>- Chế tạo Thần Binh từ Lõi Boss"]
    end
    
    Shop & Blacksmith --> NextRun["Trang bị mạnh mẽ hơn<br/>Bước vào Cổng Dịch Chuyển Tầng Kế"]
    NextRun --> Drop
```

---

## 2. Bảng Danh Mục 20 Vũ Khí (20 Weapons Catalog)

Toàn bộ 20 vũ khí đều sở hữu model 3D cầm tay trực quan, gắn vào `WeaponSocket` của Player và tự động nhận Hitbox, Slash Trail và Hitlag chuẩn Souls-like:

### Nhóm 1: Kiếm Khởi Đầu & Cơ Bản (Tier 1 - Common & Uncommon)
| STT | ID Vật Phẩm | Tên Hiển Thị (Display Name) | Phẩm Cấp | Model Asset | Nguồn Gốc (Source) | Chỉ Số Cơ Bản (+0) | Cốt Truyện / Đặc Tính |
| :---: | :--- | :--- | :---: | :--- | :--- | :---: | :--- |
| **01** | `weapon_sword_wooden` | **Apprentice Wooden Sword** *(Kiếm Gỗ Tập Sự)* | Common | `WoodenSword.prefab` | **Khởi đầu game (Free)** | ATK: +6 | Kiếm gỗ luyện tập được phát cho mọi tân binh trước khi bước qua cánh cổng ma thuật. |
| **02** | `weapon_sword_rusty_iron` | **Rusty Iron Blade** *(Thiết Kiếm Rỉ Sét)* | Common | `RustyIronSword.prefab` | Mua Shop Làng (50 Vàng) / Thùng gỗ | ATK: +9 | Thanh đoản kiếm sắt đã hoen rỉ do bị bỏ lại nhiều năm trong hầm ngục ẩm ướt. |
| **03** | `weapon_sword_novice` | **Novice Knight Sword** *(Tân Binh Đoản Kiếm)* | Uncommon | `NoviceSword.prefab` | Mua Shop Làng (110 Vàng) / Rương Thường | ATK: +14 | Kiếm chuẩn hiệp sĩ xứ Haven, chuôi bọc da chắc chắn, lưỡi kiếm sáng bóng. |
| **04** | `weapon_sword_broad_iron` | **Broad Iron Blade** *(Thiết Kiếm Bản Rộng)* | Uncommon | `IronBoardSword.prefab` | Mua Shop Làng (175 Vàng) / Rương Thường | ATK: +18 | Thiết kiếm lưỡi dày bản to, nhát chém đầm tay và tạo lực đẩy lùi nhẹ. |
| **05** | `weapon_sword_darkiron` | **Dark Iron Sword** *(Hắc Thiết Kiếm)* | Uncommon | `DarkIronSword.prefab` | Mua Shop (240 Vàng) / Rèn từ Quặng | ATK: +22 | Đúc từ quặng sắt đen khai thác ở tầng ngầm, độ cứng vượt trội so với sắt thường. |

---

### Nhóm 2: Kiếm Phiêu Lưu & Tinh Nhuệ (Tier 2 - Rare)
| STT | ID Vật Phẩm | Tên Hiển Thị (Display Name) | Phẩm Cấp | Model Asset | Nguồn Gốc (Source) | Chỉ Số Cơ Bản (+0) | Cốt Truyện / Đặc Tính |
| :---: | :--- | :--- | :---: | :--- | :--- | :---: | :--- |
| **06** | `weapon_sword_vanguard` | **Vanguard Broadsword** *(Tiên Phong Đại Kiếm)* | Rare | `VanguardSword.prefab` | Rèn Lò Rèn / Rương Hiếm | ATK: +27, Max HP: +20 | Vũ khí của đội quân tiên phong, ban phát thêm sinh mệnh cho người cầm lái. |
| **07** | `weapon_sword_punk` | **Barbed Punk Blade** *(Gai Thép Cuồng Đao)* | Rare | `PunkSword.prefab` | Mua Shop (380 Vàng) / Rương Hiếm | ATK: +31, Stamina: +10 | Thanh kiếm hầm hố với sống kiếm gắn gai sắc nhọn, tối ưu tốc độ chém lướt. |
| **08** | `weapon_sword_bone` | **Bonecleaver Blade** *(Cốt Ma Đoản Đao)* | Rare | `BoneSword.prefab` | **Rèn Lò Rèn** (Cần Xương Skeleton) / Rương Hiếm | ATK: +34, **+40% Poise Damage** | Đẽo gọt từ xương quái Skeleton tinh nhuệ, khiến quái vật cực kỳ nhanh bị vỡ thế (Stagger). |
| **09** | `weapon_sword_equilibrium` | **Equilibrium Blade** *(Kiếm Âm Dương / Cân Bằng)* | Rare | `EquilibriumSword.prefab` | Rương Hiếm phòng ngách cụt | ATK: +37, Max HP: +25 | Lưỡi kiếm nửa sáng nửa tối, cân bằng hoàn hảo giữa sức tấn công và phòng thủ. |
| **10** | `weapon_sword_dead` | **Deathbringer Sword** *(Tử Thần Kiếm)* | Rare | `DeadSword.prefab` | Rơi từ Rương Hiếm Tầng 1 & 2 | ATK: +40, **Hồi +5 HP khi diệt địch** | Thanh kiếm thấm nhuần tử khí, hút lấy sinh lực tàn dư của kẻ thù vừa ngã xuống. |

---

### Nhóm 3: Kiếm Ma Pháp & Tinh Hoa (Tier 3 - Epic)
| STT | ID Vật Phẩm | Tên Hiển Thị (Display Name) | Phẩm Cấp | Model Asset | Nguồn Gốc (Source) | Chỉ Số Cơ Bản (+0) | Cốt Truyện / Đặc Tính |
| :---: | :--- | :--- | :---: | :--- | :--- | :---: | :--- |
| **11** | `weapon_sword_emerald` | **Emerald Jade Edge** *(Bích Ngọc Kiếm)* | Epic | `EmeraldSword.prefab` | Mua Thương Nhân Bí Ẩn / Rương Hiếm Tầng 2 | ATK: +45, DEF: +6 | Chế tác từ khối ngọc bích nguyên khối ngàn năm, tỏa ánh sáng xanh bảo hộ chủ nhân. |
| **12** | `weapon_sword_rose` | **Crimson Rose Rapier** *(Huyết Hồng Kiếm)* | Epic | `RoseSword.prefab` | Rèn Lò Rèn / Rương Boss Tầng 1 | ATK: +49, Stamina: +20 | Lưỡi kiếm đỏ thắm hình dáng nụ hồng gai góc, ra đòn chớp nhoáng tiêu hao ít thể lực. |
| **13** | `weapon_sword_katsunesi` | **Kitsune Spirit Katana** *(Hồ Ly Ma Kiếm)* | Epic | `KatsunesiSword.prefab` | **Rèn Lò Rèn** (Cần Tinh Hoa Ma Pháp Mage) | ATK: +53, **Tăng 30% Sát thương Chiêu E & Q** | Thanh kiếm Katana mang linh hồn cửu vĩ hồ, cường hóa mạnh mẽ kiếm khí và phép nổ. |
| **14** | `weapon_sword_titan` | **Titan Heavy Cleaver** *(Titan Trọng Đại Kiếm)* | Epic | `TitanSword.prefab` | Rương Boss Ice Golem / Rèn | ATK: +58, Max HP: +45 | Đại kiếm đồ sộ chỉ những chiến binh sở hữu sức mạnh phi thường mới có thể vung nhát chém. |
| **15** | `weapon_sword_demonic` | **Nether Demonic Blade** *(Minh Phủ Hắc Kiếm)* | Epic | `DemonicSword.prefab` | **Rương Boss Ice Golem (Tầng 1)** | ATK: +63, Max HP: +30 | Rèn từ hắc kim loại dưới đáy địa ngục, tỏa ra luồng sát khí đen ngòm đáng sợ. |
| **16** | `weapon_sword_ice` | **Frostfang Glacial Sword** *(Băng Nha Cực Kiếm)* | Epic | `IceSword.prefab` | **Rèn Lò Rèn** (Cần Lõi Băng Ice Golem) | ATK: +68, **Hiệu ứng làm chậm tốc độ quái** | Lưỡi kiếm băng tinh giá lạnh không bao giờ tan chảy, làm tê cóng cơ bắp kẻ dính đòn. |

---

### Nhóm 4: Thần Binh Tối Thượng (Tier 4 - Legendary)
| STT | ID Vật Phẩm | Tên Hiển Thị (Display Name) | Phẩm Cấp | Model Asset | Nguồn Gốc (Source) | Chỉ Số Cơ Bản (+0) | Cốt Truyện / Đặc Tính |
| :---: | :--- | :--- | :---: | :--- | :--- | :---: | :--- |
| **17** | `weapon_sword_sunblade` | **Radiant Sunblade** *(Thái Dương Thánh Kiếm)* | Legendary | `RadiantSword.prefab` | Rương Boss Red Ignis / Mở khóa Day 10 | ATK: +75, Stamina: +30 | Thanh hoàng kim kiếm mang ánh sáng mặt trời rực rỡ, xua tan bóng tối hầm ngục. |
| **18** | `weapon_sword_excalibur` | **Excalibur Sovereign** *(Vương Quyền Thánh Kiếm)* | Legendary | `ExcaliburSword.prefab` | Rương Boss Purple Ignis (Tầng 3) | ATK: +84, DEF: +12, Max HP: +60 | Thánh kiếm của các bậc đế vương cổ đại, sở hữu uy lực điều khiển cả vận mệnh. |
| **19** | `weapon_sword_artifact` | **Ancient Artifact Blade** *(Cổ Kiếm Thất Truyền)* | Legendary | `ArtifactSword.prefab` | Rương Hiếm Tầng Sâu / Đền Thờ Cổ | ATK: +92, Max HP: +70, Stamina: +35 | Cổ vật bí ẩn được khai quật từ kỷ nguyên trước, mang sức mạnh vượt ngoài hiểu biết. |
| **20** | `weapon_sword_dragonic` | **Dragonfire Apocalypse** *(Hỏa Long Diệt Thế Kiếm)* | Legendary | `DragonicSword.prefab` | **Tuyệt phẩm Rèn Lò Rèn** (Cần Lõi Lửa Ignis) | ATK: +105, **Hiệu ứng Thiêu Đốt DOT (Burn)** | Thanh kiếm tối thượng của trò chơi, mang linh hồn Hỏa Long đốt cháy mọi sinh linh cản bước. |

---

## 3. Hệ Thống Giáp Bảo Hộ (8 Armors)

Giáp là thẻ thuộc tính mang Icon và chỉ số phòng hộ toàn diện (không cần 3D model để tối ưu hiệu năng và độ ổn định nhân vật):

| STT | ID Vật Phẩm | Tên Giáp (Armor Name) | Phẩm Cấp | Nguồn Gốc | Chỉ Số Buff (Stats) |
| :---: | :--- | :--- | :---: | :--- | :--- |
| **1** | `armor_cloth_novice` | **Novice Cloth Tunic** *(Áo Vải Tân Binh)* | Common | Mua Shop Làng (25 Vàng) / Rương Thường / Thùng gỗ | DEF: +2, Max HP: +10 |
| **2** | `armor_leather_scout` | **Scout Leather Armor** *(Giáp Da Trinh Sát)* | Common | Mua Shop Làng (80 Vàng) / Thùng gỗ | DEF: +5, Max HP: +25, Stamina: +10 |
| **3** | `armor_leather_explorer` | **Explorer Leather Vest** *(Giáp Da Thám Hiểm)* | Uncommon | Mua Shop Làng (160 Vàng) / Rương Thường | DEF: +9, Max HP: +45, Stamina: +15 |
| **4** | `armor_iron_cuirass` | **Reinforced Iron Cuirass** *(Thiết Giáp Cường Hóa)* | Uncommon | Mua Shop (280 Vàng) / Rương Thường | DEF: +15, Max HP: +70 |
| **5** | `armor_bone_carapace` | **Bone Carapace Plate** *(Giáp Xương Quái Hiệp Sĩ)* | Rare | **Chế tạo Lò Rèn** (Xương Skeleton + Vàng) | DEF: +22, Max HP: +110, Stamina: +20 |
| **6** | `armor_frost_guardian` | **Frostborne Platemail** *(Băng Giáp Cực Bắc)* | Epic | **Chế tạo Lò Rèn** (Lõi Băng Boss Golem) | DEF: +32, Max HP: +170, Kháng làm chậm |
| **7** | `armor_crimson_scale` | **Crimson Dragon Scale** *(Hỏa Long Chiến Giáp)* | Legendary | **Chế tạo Lò Rèn** (Lõi Lửa Boss Ignis) | DEF: +45, Max HP: +240, Stamina: +30 |
| **8** | `armor_void_shroud` | **Voidwalker Mantle** *(Hư Không Thần Giáp)* | Legendary | **Rương Boss Purple Ignis** (Tầng 3) | DEF: +58, Max HP: +320, Hồi phục Stamina +25% |

---

## 4. Hệ Thống Nguyên Liệu Rèn & Cường Hóa (Materials)

| Nhóm | ID Vật Phẩm | Tên Nguyên Liệu | Phẩm Cấp | Max Stack | Nguồn Rơi (Source) | Ứng Dụng Chính |
| :--- | :--- | :--- | :---: | :---: | :--- | :--- |
| **Nâng Cấp** | `mat_upgrade_stone` | **Đá Cường Hóa (Enhance Stone)** | Rare | 99 | Rương, Thùng gỗ lớn, Quái tinh nhuệ | Cường hóa mọi vũ khí từ `+1` đến `+5` tại Lò rèn. |
| **Nâng Cấp** | `mat_upgrade_crystal` | **Tinh Thể Hoàn Mỹ (Flawless Crystal)** | Epic | 99 | Rương Boss, Rương Hiếm tầng 2+ | Đột phá vũ khí lên cấp tối thượng (`+4`, `+5`). |
| **Quái Thường** | `mat_bone_fragment` | **Mảnh Xương Quái (Bone Fragment)** | Common | 99 | Skeleton Minion, Skeleton Warrior | Nguyên liệu rèn *Bone Sword* và *Bone Armor*. |
| **Quái Thường** | `mat_warrior_insignia` | **Huy Hiệu Chiến Binh (Warrior Crest)** | Uncommon | 99 | Skeleton Warrior | Rèn giáp sắt và đổi Vàng giá cao tại Shop. |
| **Quái Thường** | `mat_dark_arrowhead` | **Mũi Tên Đen (Dark Arrowhead)** | Uncommon | 99 | Skeleton Rogue | Chế tạo vũ khí cơ động hoặc bán Shop. |
| **Quái Thường** | `mat_arcane_dust` | **Bụi Tinh Hoa Ma Pháp (Arcane Dust)** | Rare | 99 | Skeleton Mage | Chế tạo kiếm phép *Kitsune Katana*. |
| **Quái Thường** | `mat_spell_parchment` | **Giấy Da Cổ Ma Thuật (Ancient Scroll)** | Epic | 20 | Skeleton Mage (Tỉ lệ hiếm 8%) | Nguyên liệu phụ trợ rèn trang bị Epic. |
| **Boss Ice Golem** | `mat_boss_ice_rune` | **Mảnh Cổ Tự Băng (Glacial Rune)** | Epic | 20 | **Rương Boss Ice Golem** (Rơi 2-3 mảnh) | Rèn *Titan Heavy Cleaver* và nâng cấp Băng. |
| **Boss Ice Golem** | `mat_boss_ice_core` | **Trái Tim Băng Giá (Eternal Frost Core)** | Legendary | 10 | **Rương Boss Ice Golem** (Rơi 100% 1 lõi) | Chế tạo *Frostfang Glacial Sword* & *Băng Giáp*. |
| **Boss Red Ignis** | `mat_boss_fire_crest` | **Huy Hiệu Liệt Hỏa (Blazing Crest)** | Epic | 20 | **Rương Boss Red Ignis** (Rơi 2-3 huy hiệu) | Rèn giáp lửa và nâng cấp thuộc tính Hỏa. |
| **Boss Red Ignis** | `mat_boss_fire_core` | **Lõi Lửa Nguyên Thủy (True Flame Core)** | Legendary | 10 | **Rương Boss Red Ignis** (Rơi 100% 1 lõi) | Chế tạo *Dragonfire Apocalypse* & *Giáp Hỏa Long*. |
| **Boss Purple Ignis**| `mat_boss_void_essence`| **Tinh Chất Vực Thẳm (Abyssal Essence)** | Epic | 20 | **Rương Boss Purple Ignis** | Chế tạo trang bị bóng tối và tẩy điểm miễn phí. |
| **Boss Purple Ignis**| `mat_boss_void_eye` | **Con Mắt Hư Không (Void Singularity)** | Legendary | 10 | **Rương Boss Purple Ignis** (Rơi 100% 1 lõi) | Chế tạo *Excalibur Sovereign* & *Hư Không Giáp*. |
| **Đá Quý Bán Vàng** | `mat_monster_gem` | **Ngọc Quái Vật (Monster Gem)** | Uncommon | 99 | 4 Quái Skeleton (Tỉ lệ 6 - 12%) | Bán vào Shop lấy Vàng ổn định (+14 Vàng/viên, giá gốc 35). |
| **Đá Quý Bán Vàng** | `mat_boss_gem` | **Đại Ma Viên Ngọc (Boss Gem)** | Epic | 99 | **Rương Boss Bục Đá 12m** (Rơi 100% 1 viên) | Bán vào Shop nhận khoản tài sản chiến công lớn (+160 Vàng/viên, giá gốc 400). |

---

## 5. Vật Phẩm Tiêu Hao Sinh Tồn (Consumables)

| ID Vật Phẩm | Tên Tiêu Hao | Phẩm Cấp | Max Stack | Giá Bán Shop | Hiệu Quả Tức Thời & Buff |
| :--- | :--- | :---: | :---: | :---: | :--- |
| `potion_health_small` | **Bình Máu Nhỏ (Small Health Potion)** | Common | 10 | 25 Vàng | Hồi phục tức thì **50 HP** (50% lượng máu cơ bản 100). |
| `potion_health_large` | **Bình Máu Lớn (Large Health Potion)** | Rare | 5 | 65 Vàng | Hồi phục tức thì **120 HP** (bảo đảm sinh tồn giữa trận boss). |
| `potion_stamina_elixir`| **Tiên Dược Thể Lực (Stamina Elixir)** | Uncommon | 5 | 45 Vàng | Hồi tức thì **80 Thể lực**, tăng **+50% tốc độ hồi thể lực** và **+15% tốc chạy** trong **15s**. |
| `potion_spirit_nectar` | **Mật Năng Lượng (Spirit Nectar)** | Rare | 3 | 90 Vàng | Tức thì nạp **+120 Spirit** (đủ cast 2 lần Skill E hoặc 1 lần Skill Q). |
| `potion_ironbark_brew` | **Thuốc Da Sắt (Ironbark Brew)** | Uncommon | 5 | 50 Vàng | Tăng **+20 DEF** trong thời gian **30 giây** (giảm 17% - 25% sát thương nhận vào). |
| `potion_berserker` | **Rượu Cuồng Nộ (Berserker Draught)** | Rare | 3 | 85 Vàng | Tăng **+20 ATK** và **+15% Tốc độ đánh** trong **25s**. |

---

## 6. Ma Trận Phân Bổ Rơi Đồ Phân Tầng (Floor-Based Tiered Loot Tables)
*(Cân bằng cho quy mô thực tế ~100 quái/tầng + ~75 thùng gỗ + rương + 1 Boss, tiến độ Rarity tăng chậm theo tầng F1 $\to$ F2 $\to$ F3 $\to$ F4+ để giữ độ thử thách)*

### A. 3 Loại Thùng Gỗ Đập Được (`BreakableProp.cs` & `DungeonPropDecorator.cs`):
*(Tỷ lệ sinh có trọng số: Thùng Nhỏ 58%, Thùng Vừa 30%, Thùng Lớn 12%)*

* **Thùng Nhỏ (`Breakable_Barrel_Small` - 58%):**
  * 40%: Rơi 1 – 2 Tiền Vàng.
  * 18%: Rơi 1 Bình Máu Nhỏ.
* **Thùng Vừa (`Breakable_Barrel_Medium` - 30%):**
  * 65%: Rơi 2 – 4 Tiền Vàng.
  * 25%: Rơi 1 Bình Máu Nhỏ / Tiên Dược Thể Lực / Thuốc Da Sắt (`Ironbark Brew`).
  * 6%: Rơi 1 Mũi Tên Đen (`mat_dark_arrowhead`).
* **Thùng Lớn (`Breakable_Barrel_Large` - 12%):**
  * 100%: Rơi 5 – 9 Tiền Vàng.
  * 30%: Rơi 1 Bình Máu Lớn.
  * 10%: Rơi 1 Thuốc Da Sắt (`Ironbark Brew`) hoặc Rượu Cuồng Nộ (`Berserker Draught`).
  * 12%: Rơi 1 Đá Cường Hóa (`mat_upgrade_stone`).
  * **Tầng 1:** 6% Rơi Thiết Kiếm Rỉ Sét (`weapon_sword_rusty_iron`).
  * **Tầng 2+:** 10% Rơi 1 Ngọc Quái Vật (`mat_monster_gem`).

---

### B. 4 Quái Vật Skeleton & Quái Tinh Nhuệ (`EnemyAIBase.cs` & `LootDropper.cs`):
*(Quái thường KHÔNG rơi Gear trực tiếp. Chỉ Pháp sư có tỷ lệ thấp rơi Đá Cường Hóa để tránh lạm phát đá trên 100 quái/tầng)*

* **Skeleton Minion:** 50% 1–2 Vàng | 25% 1 Mảnh Xương Quái | 4% Ngọc Quái Vật (`mat_monster_gem`).
* **Skeleton Warrior:** 65% 2–4 Vàng | 35% 1 Mảnh Xương Quái | 22% 1 Huy Hiệu Chiến Binh (`mat_warrior_insignia`) | 6% Ngọc Quái Vật.
* **Skeleton Rogue:** 65% 2–4 Vàng | 35% 1 Mũi Tên Đen (`mat_dark_arrowhead`) | 12% Bình Máu Nhỏ | 8% Tiên Dược Thể Lực | 6% Ngọc Quái Vật.
* **Skeleton Mage:** 80% 4–7 Vàng | 40% 1–2 Bụi Ma Pháp (`mat_arcane_dust`) | 8% Giấy Da Cổ (`mat_spell_parchment`) | 8% Đá Cường Hóa | 10% Ngọc Quái Vật.
* **Quái Tinh Nhuệ (Elite - từ Tầng 2+, vàng x2, nguyên liệu x1.5):**
  * **Tầng 2–3:** 20–25% (Exclusive) Trang bị Uncommon/Rare đầu (*Dark Iron*, *Vanguard*, *Punk*, *Explorer Leather*, *Iron Cuirass*, *Windrunner*, *Quartz*, *Warrior Crest*) + 25% 1 Đá Cường Hóa.
  * **Tầng 4+:** 25–30% (Exclusive) Trang bị Rare/Epic (*Bonecleaver*, *Deathbringer*, *Equilibrium*, *Bone Carapace*, *Berserker*, *Bloodstone*, *Emerald Jade*) + 35% 1 Đá Cường Hóa + 10% 1 Tinh Thể Hoàn Mỹ.

---

### C. 3 Cấp Độ Rương Kho Báu Theo Tầng (`ChestInteractable.cs` & `LootDropper.cs`):
* **Rương Thường (`Interactive_Chest`):**
  * 100%: 15 – 25 Vàng (+20%/tầng từ Tầng 2), 100%: 1 Bình Máu Nhỏ, 12%: Ngọc Quái Vật.
  * Đá Cường Hóa: Tầng 1–2 `25%` 1 viên; Tầng 3+ `40%` 1–2 viên.
  * **Tầng 1 (Common/Uncommon):** 35% Gear (*Novice*, *Broad Iron*, *Cloth Novice*, *Leather Scout*); 15% Acc (*Copper Band*, *Iron Will*).
  * **Tầng 2 (Uncommon):** 40% Gear (*Broad Iron*, *Dark Iron*, *Explorer Leather*, *Iron Cuirass*); 20% Acc (*Quartz*, *Windrunner*, *Warrior Crest*).
  * **Tầng 3+ (Uncommon/Rare):** 45% Gear (*Dark Iron*, *Vanguard*, *Punk*, *Iron Cuirass*); 25% Acc (*Warrior Crest*, *Arcane Ring*, *Berserker Ring*).
* **Rương Hiếm (`Interactive_Chest_Rare` — Bảo đảm 100% đúng 1 Gear/Acc từ `RareMainSlot`):**
  * 100%: 35 – 55 Vàng (+20%/tầng), 100%: 1–2 Bình Máu Lớn, 25%: Thuốc Buff (*Ironbark* / *Berserker*), 25%: Ngọc Quái Vật.
  * Đá & Tinh Thể: Tầng 1–2 `100%` 1–2 Đá (`Tầng 2`: 25% 1 Tinh Thể); Tầng 3+ `100%` 2–3 Đá (`Tầng 3+`: 55% 1 Tinh Thể).
  * **Tầng 1:** 70% Uncommon / 30% Rare đầu (0% Epic).
  * **Tầng 2:** 80% Rare / 20% Epic đầu (*Emerald Jade*, *Rose Rapier*).
  * **Tầng 3:** 55% Rare cao / 45% Epic (*Emerald*, *Rose*, *Kitsune*, *Frost Monarch*).
  * **Tầng 4+:** 25% Rare / 65% Epic / 10% Legendary (*Radiant Sunblade*, *Artifact Blade*).
* **Rương Boss Bục Đá 12m (`Interactive_Chest_Boss` — Lọc theo đúng `BossKind` & Khóa Rarity theo Tầng):**
  * Chung: 100% **100 – 160 Vàng** (+20%/tầng), **1 `Boss Gem`**, 2 Bình Máu Lớn, 1–2 Mật Năng Lượng, **100% 1 Lõi chính + 2–3 Mảnh phụ đúng hệ Boss** (`Ice Golem` / `Red Ignis` / `Darkness Ignis`).
  * Đá & Tinh Thể: Tầng 1 (`2–3 Đá`, `25%` 1 Tinh Thể) $\to$ Tầng 2 (`3–4 Đá`, `100%` 1 Tinh Thể) $\to$ Tầng 3+ (`4–5 Đá`, `100%` 1–2 Tinh Thể).
  * **Tầng 1:** `BossMainGear` **100% Rare** (tuyệt đối **0% Epic, 0% Legendary**); `BossAcc` **50%** Uncommon/Rare.
  * **Tầng 2:** `BossMainGear` **70% Rare / 30% Epic đúng hệ Boss** (0% Legendary); `BossAcc` **60%** (45% Rare / 15% Epic).
  * **Tầng 3:** `BossMainGear` **25% Rare / 65% Epic đúng hệ / 10% Legendary đúng hệ**; `BossAcc` **70%** (50–55% Epic / 15–20% Legendary đúng hệ).
  * **Tầng 4+:** `BossMainGear` **65% Epic đúng hệ / 35% Legendary đúng hệ** (*Artifact/Sunblade* cho Ice; *Sunblade/Crimson Scale/Dragonic* cho Red; *Excalibur/Void Shroud/Artifact* cho Darkness); `BossAcc` **80%** (45% Epic / 35% Legendary đúng hệ).
---

## 7. Quy Tắc Hoạt Động Của Cửa Hàng & Lò Rèn

### A. Cửa Hàng Làng Haven (`ShopNPC`):
* **Equipment Shop (`EquipmentShopData`):** Chỉ bán trang bị **Common & Uncommon** (đã gỡ *Vanguard Broadsword* sang Rương/Lò Rèn): *Rusty Iron* (90g), *Novice Sword* (200g), *Broad Iron* (360g), *Dark Iron* (580g), *Cloth Novice* (70g), *Leather Scout* (170g), *Explorer Leather* (350g), *Iron Cuirass* (680g), *Copper Band* (90g), *Iron Will* (150g), *Windrunner* (300g).
* **Supplies Shop (`SuppliesShopData`):** *Small Health* (30g), *Large Health* (95g), *Stamina Elixir* (65g), *Ironbark Brew* (85g, stock 8), *Spirit Nectar* (110g), *Berserker* (120g, stock 6), *Enhancement Stone* (**140g**, stock **6/ngày**).
* **Cơ chế Bán (`ItemData.SellPrice`):** Bán lại với giá bằng **40% `GoldValue`** (cộng thêm thưởng theo cấp cường hóa `+1..+5`).

### B. Lò Rèn Thợ Rèn Haven (`BlacksmithNPC`):
* **Chức Năng 1: Cường Hóa (`BlacksmithUpgradeConfig.cs`):**
  * Mọi trang bị nâng từ `+0` lên `+5` (nhân hệ số theo loại & độ hiếm).
  * Chi phí cơ bản: `+1`: 3 Đá + 100g | `+2`: 5 Đá + 220g | `+3`: 8 Đá + 400g | `+4`: 12 Đá + 1 Tinh Thể + 700g | `+5`: 16 Đá + 2 Tinh Thể + 1100g (kèm nguyên liệu đặc thù theo lore, trong đó Giáp Uncommon dùng `mat_dark_arrowhead`).
* **Chức Năng 2: Chế Tạo (`18 CraftingRecipes`):**
  * **Tier 1 (Rare):** *Warrior Crest*, *Vanguard Broadsword*, *Barbed Punk Blade*, *Bone Greatsword*, *Bone Carapace*, *Berserker Ring*, *Bloodstone Choker*.
  * **Tier 2 (Epic):** *Kitsune Katana*, *Titan Heavy Cleaver* (dùng *Glacial Rune*).
  * **Bộ 3 Boss (đủ 3 món/Boss):** *Ice Golem* (*Frostfang*, *Frost Guardian Armor*, *Frost Monarch*), *Red Ignis* (*Crimson Dragon Heart*, *Crimson Dragon Scale*, *Dragonfire Apocalypse*), *Darkness Ignis* (*Void Eye Pendant* — 1 `Void Eye`, *Voidwalker Mantle*, *Excalibur Sovereign*).
