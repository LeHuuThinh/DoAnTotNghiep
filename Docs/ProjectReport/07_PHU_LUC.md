# PHỤ LỤC

> Phụ lục tổng hợp danh mục tài sản dữ liệu thực tế (`ScriptableObject`), ma trận rơi đồ, thông số cân bằng độ khó, cấu trúc mã nguồn, danh sách Scene, sơ đồ điều khiển đa nền tảng và công cụ kiểm thử được trích xuất trực tiếp từ dự án **Infinite Labyrinth**.

---

## PHỤ LỤC A: DANH MỤC 62 VẬT PHẨM (`ItemData`) VÀ 18 CÔNG THỨC CHẾ TẠO (`CraftingRecipe`)

Kết quả kiểm tra trực tiếp thư mục `Assets/ScriptableObjects/Items/` và `Assets/ScriptableObjects/Crafting/` xác nhận dự án hiện sở hữu **62 tài sản `ItemData`** (20 Vũ khí, 8 Giáp, 11 Trang sức, 15 Nguyên liệu, 6 Dược phẩm tiêu hao, 1 Tiền tệ, 1 Chìa khóa) và **18 tài sản `CraftingRecipe`**. Theo quy ước trong `ItemData.cs`, giá bán lại tại cửa hàng được tính theo công thức:

$$\text{SellPrice} = \max\left(1,\ \text{round}(\text{GoldValue} \times 0.4)\right)$$

Đối với trang bị đã cường hóa cấp $L \in \{1..5\}$, giá bán lại tăng thêm theo công thức $\text{round}(\text{SellPrice} \times (1 + 0.35L)) + 25L$.

### A.1. Danh mục 20 Vũ khí (`ItemType.Weapon`)

> **Ghi chú đối chiếu dữ liệu thực tế:** Toàn bộ 20 file `.asset` vũ khí hiện lưu thuộc tính cơ bản `bonusAttack` (`+6` đến `+105`) và `maxStack = 1`; các dòng phụ (Crit, Lifesteal, HP, DEF, Stamina, Spirit, MoveSpeed) được sinh ngẫu nhiên khi nhặt/mua/rèn thông qua `EquipmentAffixGenerator.cs`.

**Bảng A.1:** Danh mục 20 tài sản Vũ khí (`ItemData`) trong `Assets/ScriptableObjects/Items/`

| STT | Mã định danh (`id`) | Tên hiển thị (`itemName`) | Phẩm cấp (`rarity`) | Giá trị gốc (`goldValue`) | Giá bán cơ bản | Chỉ số gốc (`bonusAttack`) |
| :---: | :--- | :--- | :---: | :---: | :---: | :---: |
| 1 | `weapon_sword_wooden` | Apprentice Wooden Sword | Common | 15 | 6 | +6 ATK |
| 2 | `weapon_sword_rusty_iron` | Rusty Iron Blade | Common | 50 | 20 | +9 ATK |
| 3 | `weapon_sword_novice` | Novice Knight Sword | Uncommon | 110 | 44 | +14 ATK |
| 4 | `weapon_sword_broad_iron` | Broad Iron Blade | Uncommon | 175 | 70 | +18 ATK |
| 5 | `weapon_sword_darkiron` | Dark Iron Sword | Uncommon | 240 | 96 | +22 ATK |
| 6 | `weapon_sword_vanguard` | Vanguard Broadsword | Rare | 320 | 128 | +27 ATK |
| 7 | `weapon_sword_punk` | Barbed Punk Blade | Rare | 380 | 152 | +31 ATK |
| 8 | `weapon_sword_bone` | Bonecleaver Blade | Rare | 430 | 172 | +34 ATK |
| 9 | `weapon_sword_equilibrium` | Equilibrium Blade | Rare | 480 | 192 | +37 ATK |
| 10 | `weapon_sword_dead` | Deathbringer Sword | Rare | 520 | 208 | +40 ATK |
| 11 | `weapon_sword_emerald` | Emerald Jade Edge | Epic | 620 | 248 | +45 ATK |
| 12 | `weapon_sword_rose` | Crimson Rose Rapier | Epic | 680 | 272 | +49 ATK |
| 13 | `weapon_sword_katsunesi` | Kitsune Spirit Katana | Epic | 750 | 300 | +53 ATK |
| 14 | `weapon_sword_titan` | Titan Heavy Cleaver | Epic | 820 | 328 | +58 ATK |
| 15 | `weapon_sword_demonic` | Nether Demonic Blade | Epic | 900 | 360 | +63 ATK |
| 16 | `weapon_sword_ice` | Frostfang Glacial Sword | Epic | 1000 | 400 | +68 ATK |
| 17 | `weapon_sword_sunblade` | Radiant Sunblade | Legendary | 1250 | 500 | +75 ATK |
| 18 | `weapon_sword_excalibur` | Excalibur Sovereign | Legendary | 1500 | 600 | +84 ATK |
| 19 | `weapon_sword_artifact` | Ancient Artifact Blade | Legendary | 1800 | 720 | +92 ATK |
| 20 | `weapon_sword_dragonic` | Dragonfire Apocalypse | Legendary | 2200 | 880 | +105 ATK |

### A.2. Danh mục 8 Giáp bảo hộ (`ItemType.Armor`) và 11 Trang sức (`ItemType.Accessory`)

**Bảng A.2:** Danh mục 8 Giáp bảo hộ (`ItemData`) trong `Assets/ScriptableObjects/Items/`

| STT | Mã định danh (`id`) | Tên hiển thị (`itemName`) | Phẩm cấp | Giá trị gốc | Giá bán cơ bản | Chỉ số gốc (`DEF`, `HP`) |
| :---: | :--- | :--- | :---: | :---: | :---: | :--- |
| 1 | `armor_cloth_novice` | Novice Cloth Tunic | Common | 20 | 8 | +2 DEF, +10 Max HP |
| 2 | `armor_leather_scout` | Scout Leather Armor | Common | 80 | 32 | +5 DEF, +25 Max HP |
| 3 | `armor_leather_explorer` | Explorer Leather Vest | Uncommon | 160 | 64 | +9 DEF, +45 Max HP |
| 4 | `armor_iron_cuirass` | Reinforced Iron Cuirass | Uncommon | 280 | 112 | +15 DEF, +70 Max HP |
| 5 | `armor_bone_carapace` | Bone Carapace Plate | Rare | 420 | 168 | +22 DEF, +110 Max HP |
| 6 | `armor_frost_guardian` | Frostborne Platemail | Epic | 650 | 260 | +32 DEF, +170 Max HP |
| 7 | `armor_crimson_scale` | Crimson Dragon Scale | Legendary | 950 | 380 | +45 DEF, +240 Max HP |
| 8 | `armor_void_shroud` | Voidwalker Mantle | Legendary | 1400 | 560 | +58 DEF, +320 Max HP |

**Bảng A.3:** Danh mục 11 Trang sức (`ItemData`) trong `Assets/ScriptableObjects/Items/`

| STT | Mã định danh (`id`) | Tên hiển thị (`itemName`) | Phẩm cấp | Giá trị gốc | Giá bán cơ bản | Chỉ số gốc |
| :---: | :--- | :--- | :---: | :---: | :---: | :--- |
| 1 | `acc_copper_band` | Copper Band | Common | 20 | 8 | +12 Max Stamina |
| 2 | `acc_iron_will` | Iron Will Ring | Common | 35 | 14 | +4 DEF |
| 3 | `acc_windrunner` | Windrunner Band | Uncommon | 70 | 28 | +5% Move Speed |
| 4 | `acc_quartz_pendant` | Quartz Pendant | Uncommon | 80 | 32 | -8% Stamina Cost |
| 5 | `acc_warrior_crest` | Warrior's Crest | Uncommon | 90 | 36 | +40 Max HP |
| 6 | `acc_arcane_ring` | Arcane Conduit Ring | Rare | 160 | 64 | -10% Spirit Cost |
| 7 | `acc_berserker_ring` | Berserker Ring | Rare | 180 | 72 | +4% Crit Rate |
| 8 | `acc_bloodstone_choker` | Bloodstone Choker | Rare | 210 | 84 | +2.5% Lifesteal |
| 9 | `acc_frost_monarch` | Frost Monarch Signet | Epic | 325 | 130 | +15% Spirit Gain |
| 10 | `acc_crimson_dragon_heart` | Crimson Dragon Heart | Legendary | 550 | 220 | +12 ATK |
| 11 | `acc_void_eye_pendant` | Void Eye Pendant | Legendary | 675 | 270 | +25% Crit Damage |

### A.3. Danh mục 15 Nguyên liệu (`ItemType.Material`), 6 Dược phẩm (`ItemType.Consumable`), Tiền tệ và Chìa khóa

**Bảng A.4:** Danh mục 23 tài sản Nguyên liệu, Dược phẩm, Tiền tệ và Chìa khóa (`ItemData`)

| STT | Nhóm (`ItemType`) | Mã định danh (`id`) | Tên hiển thị (`itemName`) | Phẩm cấp | Stack | Giá trị gốc | Chỉ số / Công dụng |
| :---: | :---: | :--- | :--- | :---: | :---: | :---: | :--- |
| 1 | Material | `mat_bone_fragment` | Bone Fragment | Common | 99 | 12 | Nguyên liệu từ Skeleton Minion/Warrior |
| 2 | Material | `mat_warrior_insignia` | Warrior Crest | Uncommon | 99 | 28 | Nguyên liệu từ Skeleton Warrior |
| 3 | Material | `mat_dark_arrowhead` | Dark Arrowhead | Uncommon | 99 | 35 | Nguyên liệu từ Skeleton Rogue & thùng vừa |
| 4 | Material | `mat_monster_gem` | Monster Gem | Uncommon | 99 | 35 | Đá quý bán Vàng (14 Vàng) & nguyên liệu |
| 5 | Material | `mat_arcane_dust` | Arcane Dust | Rare | 99 | 55 | Bụi ma pháp từ Skeleton Mage |
| 6 | Material | `mat_upgrade_stone` | Enhancement Stone | Rare | 99 | 60 | Đá cường hóa trang bị `+1` đến `+5` |
| 7 | Material | `mat_spell_parchment` | Ancient Scroll | Epic | 20 | 160 | Cuộn cổ từ Skeleton Mage (8%) |
| 8 | Material | `mat_boss_ice_rune` | Glacial Rune | Epic | 20 | 180 | Mảnh cổ tự từ Boss `Ice Golem` |
| 9 | Material | `mat_upgrade_crystal` | Flawless Crystal | Epic | 99 | 200 | Tinh thể đột phá cường hóa bậc cao |
| 10 | Material | `mat_boss_fire_crest` | Blazing Crest | Epic | 20 | 220 | Huy hiệu lửa từ Boss `Red Ignis` |
| 11 | Material | `mat_boss_void_essence` | Abyssal Essence | Epic | 20 | 260 | Tinh chất vực thẳm từ Boss `Darkness Ignis` |
| 12 | Material | `mat_boss_gem` | Boss Gem | Epic | 99 | 400 | Đại ma ngọc bán Vàng (160 Vàng) & chế tạo |
| 13 | Material | `mat_boss_ice_core` | Eternal Frost Core | Legendary | 10 | 450 | Lõi đặc thù 100% từ `Ice Golem` |
| 14 | Material | `mat_boss_fire_core` | True Flame Core | Legendary | 10 | 550 | Lõi đặc thù 100% từ `Red Ignis` |
| 15 | Material | `mat_boss_void_eye` | Void Singularity Eye | Legendary | 10 | 700 | Lõi đặc thù 100% từ `Darkness Ignis` |
| 16 | Consumable | `potion_health_small` | Small Health Potion | Common | 10 | 25 | Hồi tức thì `50 HP` |
| 17 | Consumable | `potion_stamina_elixir` | Stamina Elixir | Uncommon | 5 | 45 | Hồi `80 Stamina`, +50% hồi thể lực & +15% tốc chạy (15s) |
| 18 | Consumable | `potion_ironbark_brew` | Ironbark Brew | Uncommon | 5 | 50 | Buff `+20 DEF` trong `30s` |
| 19 | Consumable | `potion_health_large` | Large Health Potion | Rare | 5 | 65 | Hồi tức thì `120 HP` |
| 20 | Consumable | `potion_berserker` | Berserker Draught | Rare | 3 | 85 | Buff `+20 ATK` và `+15%` tốc đánh trong `25s` |
| 21 | Consumable | `potion_spirit_nectar` | Spirit Nectar | Rare | 3 | 90 | Nạp tức thì `+120 Spirit` |
| 22 | Currency | `currency_gold` | Gold Coin | Common | 9999 | 1 | Tiền tệ lưu hành chung (tự hút nam châm `3.8m`) |
| 23 | Key | `dungeon_key` | Dungeon Boss Key | Legendary | 1 | 0 | Chìa khóa mở Đại Môn Boss |

### A.4. Danh mục 18 Công thức Chế tạo (`CraftingRecipe`), Quy tắc Cường hóa và 10 Phù phép

**Bảng A.5:** Danh mục 18 công thức chế tạo thực tế trong `Assets/ScriptableObjects/Crafting/`

| STT | Mã công thức (`recipeId`) | Tên công thức | Thành phẩm (`resultItem`) | Vàng | Nguyên liệu yêu cầu |
| :---: | :--- | :--- | :--- | :---: | :--- |
| 1 | `recipe_acc_warrior_crest` | Warrior Crest Insignia | `Warrior's Crest` x1 | 150 | `Warrior Crest` x4, `Enhancement Stone` x2 |
| 2 | `recipe_sword_vanguard` | Vanguard Broadsword | `Vanguard Broadsword` x1 | 220 | `Warrior Crest` x2, `Dark Arrowhead` x3, `Enhancement Stone` x2 |
| 3 | `recipe_sword_punk` | Barbed Punk Blade | `Barbed Punk Blade` x1 | 260 | `Dark Arrowhead` x5, `Bone Fragment` x4, `Enhancement Stone` x3 |
| 4 | `recipe_sword_bone` | Bone Greatsword | `Bonecleaver Blade` x1 | 200 | `Bone Fragment` x6, `Warrior Crest` x2 |
| 5 | `recipe_armor_bone` | Bone Carapace | `Bone Carapace Plate` x1 | 250 | `Bone Fragment` x6, `Warrior Crest` x2 |
| 6 | `recipe_acc_berserker` | Berserker Rage Ring | `Berserker Ring` x1 | 280 | `Bone Fragment` x5, `Monster Gem` x1, `Enhancement Stone` x3 |
| 7 | `recipe_acc_bloodstone` | Bloodstone Choker | `Bloodstone Choker` x1 | 300 | `Arcane Dust` x3, `Monster Gem` x1, `Enhancement Stone` x3 |
| 8 | `recipe_sword_katsunesi` | Kitsune Katana | `Kitsune Spirit Katana` x1 | 400 | `Bone Fragment` x4, `Arcane Dust` x3, `Ancient Scroll` x1, `Enhancement Stone` x3 |
| 9 | `recipe_sword_titan` | Titan Heavy Cleaver | `Titan Heavy Cleaver` x1 | 500 | `Glacial Rune` x2, `Warrior Crest` x3, `Enhancement Stone` x4 |
| 10 | `recipe_sword_ice` | Frostfang Claymore | `Frostfang Glacial Sword` x1 | 600 | `Eternal Frost Core` x1, `Glacial Rune` x2, `Enhancement Stone` x5 |
| 11 | `recipe_armor_frost` | Frost Guardian Armor | `Frostborne Platemail` x1 | 650 | `Eternal Frost Core` x1, `Glacial Rune` x2, `Flawless Crystal` x1 |
| 12 | `recipe_acc_frost_monarch` | Frost Monarch Signet | `Frost Monarch Signet` x1 | 500 | `Eternal Frost Core` x1, `Glacial Rune` x2, `Monster Gem` x2 |
| 13 | `recipe_acc_dragon_heart` | Crimson Dragon Heart | `Crimson Dragon Heart` x1 | 850 | `True Flame Core` x1, `Blazing Crest` x2, `Flawless Crystal` x1 |
| 14 | `recipe_armor_crimson` | Crimson Dragon Scale | `Crimson Dragon Scale` x1 | 950 | `True Flame Core` x1, `Blazing Crest` x2, `Flawless Crystal` x2, `Boss Gem` x1 |
| 15 | `recipe_sword_dragonic` | Draconic Flameblade | `Dragonfire Apocalypse` x1 | 1200 | `True Flame Core` x1, `Blazing Crest` x3, `Flawless Crystal` x3, `Boss Gem` x1 |
| 16 | `recipe_acc_void_eye` | Void Eye Pendant | `Void Eye Pendant` x1 | 850 | `Void Singularity Eye` x1, `Abyssal Essence` x3, `Boss Gem` x1 |
| 17 | `recipe_armor_void` | Voidwalker Mantle | `Voidwalker Mantle` x1 | 1100 | `Void Singularity Eye` x1, `Abyssal Essence` x2, `Flawless Crystal` x2, `Boss Gem` x1 |
| 18 | `recipe_sword_excalibur` | Excalibur Sovereign | `Excalibur Sovereign` x1 | 1050 | `Void Singularity Eye` x1, `Abyssal Essence` x3, `Flawless Crystal` x2, `Boss Gem` x1 |

**Quy chuẩn Cường hóa (`BlacksmithUpgradeConfig.cs`):**
* **Tăng tiến chỉ số theo cấp $L \in \{1..5\}$:**
  * Vũ khí: $\text{ATK}(L) = \text{BaseATK} \times (1 + 0.08L) + 4L$.
  * Giáp: $\text{DEF}(L) = \text{BaseDEF} \times (1 + 0.08L) + 2L$.
  * Máu cộng thêm: $\text{HP}(L) = \text{BaseHP} \times (1 + 0.08L) + 12L$.
  * Dòng phụ (`SubStat`): $\text{Sub}(L) = \text{BaseSub} \times (1 + 0.03L)$.
* **Chi phí cơ sở (nhân hệ số `ItemType × Rarity` và cộng nguyên liệu đặc thù `ResolveSpecialMaterial`):**
  * Cấp `+1`..`+5` có `BaseStones = {3, 5, 8, 12, 16}`, `BaseCrystals = {0, 0, 0, 1, 2}`, `BaseGold = {100, 220, 400, 700, 1100}`.
  * Hệ số loại trang bị: `Weapon` (`Stone x1.0`, `Gold x1.0`), `Armor` (`Stone x0.8`, `Gold x0.9`), `Accessory` (`Stone x0.6`, `Gold x0.7`).
  * Hệ số độ hiếm: `Common` (`Stone x1.0`, `Crystal x0`, `Gold x1.0`), `Uncommon` (`Stone x1.0`, `Crystal x0`, `Gold x1.2`), `Rare` (`Stone x1.25`, `Crystal x1.0` từ `+4`, `Gold x1.5`), `Epic` (`Stone x1.5`, `Crystal x1.0`, `Gold x1.9`), `Legendary` (`Stone x1.75`, `Crystal x1.5` từ `+3` với tối thiểu 1 ở `+3`, `Gold x2.4`).
* **10 Phù phép thức tỉnh tại mốc `+1, +3, +5` (`EnchantmentType`):** `BleedingCrit` (xuất huyết 30% dmg qua 3s), `SkillECostReduction` (-30% Spirit cho E), `SkillQCostReduction` (-30% Spirit cho Q), `SkillRCostReduction` (-25% Spirit cho R), `LowHealthBloodthirst` (+8% Hút máu khi < 50% HP), `TitanCharge` (+25% sát thương đòn Charge), `ParryStaminaRestore` (Parry thành công hồi 25 Stamina), `SprintWind` (+20% tốc chạy 2.5s sau Roll), `CritFrenzy` (+15% tốc đánh 3.5s khi chí mạng), `SoulSiphon` (diệt địch hồi 15 Spirit và 15 HP).

---

## PHỤ LỤC B: MA TRẬN RƠI ĐỒ PHÂN TẦNG & BẢNG CÂN BẰNG ĐỘ KHÓ

### B.1. Ma trận Rơi đồ Phân tầng (`LootAndEconomyBalanceEditor.cs` & `LootDropper.cs`)

Trong `LootDropper.cs`, lượng Vàng rơi ở Tầng $f \ge 2$ được nhân theo hệ số `1 + 0.20 * (f - 1)`, còn Quái Tinh Nhuệ (Elite) có tỷ lệ rơi vàng `100%` với khoảng $\text{minGold} \times 2$ đến $\text{maxGold} \times 2 + 5$ và nhân `1.5x` tỷ lệ rơi vật phẩm thường (trừ mục gắn `ignoreEliteDropBonus`). Các mục có cùng `exclusiveGroup` được bốc thăm loại trừ lẫn nhau theo trọng số xác suất.

**Bảng B.1:** Ma trận rơi đồ từ 3 loại Thùng gỗ đập được (`DungeonPropDecorator` & `LootAndEconomyBalanceEditor`)

| Đối tượng (Tỷ lệ sinh) | Vàng cơ bản (`+20%/tầng` từ T2) | Bảng rơi vật phẩm & phân tầng |
| :--- | :--- | :--- |
| `Breakable_Barrel_Small` (`58%`) | `40%`: `1–2` Vàng | `18%`: `Small Health Potion` (x1) |
| `Breakable_Barrel_Medium` (`30%`) | `65%`: `2–4` Vàng | `25%`: Pool ngẫu nhiên (`Small Health`, `Stamina Elixir`, `Ironbark Brew`); `6%`: `Dark Arrowhead` (x1) |
| `Breakable_Barrel_Large` (`12%`) | `100%`: `5–9` Vàng | `30%`: `Large Health Potion`; `10%`: Pool (`Ironbark Brew`, `Berserker Draught`); `12%`: `Enhancement Stone`; Tầng 1 `6%`: `Rusty Iron Blade`; Tầng 2+ `10%`: `Monster Gem` |

**Bảng B.2:** Ma trận rơi đồ từ 4 loại Quái Skeleton và Bảng Elite phân tầng

| Đối tượng | Vàng cơ bản | Rơi thường (theo từng loại quái) | Bảng Elite Bonus (Tầng 2–3 vs Tầng 4+) |
| :--- | :--- | :--- | :--- |
| `SkeletonMinion` | `50%`: `1–2` Vàng | `25%`: `Bone Fragment`; `4%`: `Monster Gem` | **Tầng 2–3:** `20%` `EliteGear` (8 món Uncommon/Rare đầu) + `25%` `Enhancement Stone`<br>**Tầng 4+:** `25%` `EliteGear` (7 món Rare/Epic thấp) + `35%` `Enhancement Stone` + `10%` `Flawless Crystal` |
| `SkeletonWarrior` | `65%`: `2–4` Vàng | `35%`: `Bone Fragment`; `22%`: `Warrior Crest`; `6%`: `Monster Gem` | **Tầng 2–3:** `22%` `EliteGear` + `25%` `Enhancement Stone`<br>**Tầng 4+:** `28%` `EliteGear` + `35%` `Enhancement Stone` + `10%` `Flawless Crystal` |
| `SkeletonRogue` | `65%`: `2–4` Vàng | `35%`: `Dark Arrowhead`; `12%`: `Small Health`; `8%`: `Stamina Elixir`; `6%`: `Monster Gem` | **Tầng 2–3:** `22%` `EliteGear` + `25%` `Enhancement Stone`<br>**Tầng 4+:** `28%` `EliteGear` + `35%` `Enhancement Stone` + `10%` `Flawless Crystal` |
| `SkeletonMage` | `80%`: `4–7` Vàng | `40%`: `1–2` `Arcane Dust`; `8%`: `Ancient Scroll`; `8%`: `Enhancement Stone`; `10%`: `Monster Gem` | **Tầng 2–3:** `25%` `EliteGear` + `25%` `Enhancement Stone`<br>**Tầng 4+:** `30%` `EliteGear` + `35%` `Enhancement Stone` + `10%` `Flawless Crystal` |

**Bảng B.3:** Ma trận rơi đồ từ 3 cấp độ Rương báu theo tầng (`ChestInteractable` & `ConfigureBossSpecificLoot`)

| Loại Rương (Vàng cơ bản) | Tài nguyên đảm bảo / theo tầng | Trang bị chính & Trang sức theo tầng |
| :--- | :--- | :--- |
| `Interactive_Chest` (Thường, `100%`: `15–25` Vàng) | `100%` 1 `Small Health`; `12%` `Monster Gem`; `Enhancement Stone`: T1–T2 `25%` (x1), T3+ `40%` (x1–2) | **Tầng 1:** `35%` `ChestGear` (Novice, Broad Iron, Cloth Novice, Leather Scout), `15%` `ChestAcc` (Copper, Iron Will)<br>**Tầng 2:** `40%` `ChestGear` (Broad Iron, Dark Iron, Explorer Leather, Iron Cuirass), `20%` `ChestAcc` (Quartz, Windrunner, Warrior Crest)<br>**Tầng 3+:** `45%` `ChestGear` (Dark Iron, Vanguard, Punk, Iron Cuirass), `25%` `ChestAcc` (Warrior Crest, Arcane Ring, Berserker Ring) |
| `Interactive_Chest_Rare` (Hiếm, `100%`: `35–55` Vàng) | `100%` `1–2` `Large Health`; `25%` Buff (`Ironbark`/`Berserker`); `25%` `Monster Gem`; `Stone`: T1–T2 `100%` (x1–2), T3+ `100%` (x2–3); `Crystal`: T2 `25%`, T3+ `55%` | **Bảo đảm 100% đúng 1 món (`RareMainSlot`):**<br>**Tầng 1:** `70%` Uncommon / `30%` Rare đầu (`0%` Epic)<br>**Tầng 2:** `80%` Rare / `20%` Epic (`Emerald`, `Rose`)<br>**Tầng 3:** `55%` Rare cao / `45%` Epic (`Emerald`, `Rose`, `Kitsune`, `Frost Monarch`)<br>**Tầng 4+:** `25%` Rare / `65%` Epic / `10%` Legendary (`Sunblade`, `Artifact`) |
| `Interactive_Chest_Boss` (Rương Boss, `100%`: `100–160` Vàng) | `100%` 1 `Boss Gem`, 2 `Large Health`, `1–2` `Spirit Nectar`, `100%` 1 Lõi chính + `2–3` Mảnh phụ đúng Boss (`Ice Core/Rune`, `Fire Core/Crest`, `Void Eye/Essence`); `Stone`: T1 `2–3`, T2 `3–4`, T3+ `4–5`; `Crystal`: T1 `25%`, T2 `100%` (x1), T3+ `100%` (x1–2) | **`BossMainGear` (`100%`) & `BossAcc`:**<br>**Tầng 1:** `100%` Rare (`0%` Epic/Legendary); `50%` Acc Uncommon/Rare<br>**Tầng 2:** `70%` Rare / `30%` Epic đúng hệ Boss; `60%` Acc (`45%` Rare, `15%` Epic)<br>**Tầng 3:** `25%` Rare / `65%` Epic đúng hệ / `10%` Legendary đúng hệ; `70%` Acc (`50–55%` Epic, `15–20%` Legendary đúng hệ)<br>**Tầng 4+:** `65%` Epic đúng hệ / `35%` Legendary đúng hệ; `80%` Acc (`45%` Epic, `35%` Legendary đúng hệ) |

**Bảng B.4:** Danh mục hàng hóa tại 2 Cửa hàng Làng Haven (`EquipmentShopData.asset` & `SuppliesShopData.asset`)

| Cửa hàng | Mặt hàng và Giá bán (Vàng) / Giới hạn tồn kho |
| :--- | :--- |
| **Equipment Shop** | Chỉ bán Common & Uncommon (không giới hạn số lượng): `Rusty Iron Blade` (90), `Novice Knight Sword` (200), `Broad Iron Blade` (360), `Dark Iron Sword` (580), `Novice Cloth Tunic` (70), `Scout Leather Armor` (170), `Explorer Leather Vest` (350), `Reinforced Iron Cuirass` (680), `Copper Band` (90), `Iron Will Ring` (150), `Windrunner Band` (300) |
| **Supplies Shop** | `Small Health Potion` (30, vô hạn), `Large Health Potion` (95, vô hạn), `Stamina Elixir` (65, vô hạn), `Spirit Nectar` (110, vô hạn), `Ironbark Brew` (85, tối đa 8/ngày), `Berserker Draught` (120, tối đa 6/ngày), `Enhancement Stone` (140, tối đa 6/ngày) |

### B.2. Bảng Cân bằng Độ khó theo Tầng (`DungeonDifficultyScaler.cs` & `AttackTokenDirector.cs`)

Các công thức tăng tiến theo tầng $f \ge 1$ trong `DungeonDifficultyScaler.cs` được cài đặt tường minh như sau (riêng chỉ số Poise của Quái thường và Boss **không** scale theo tầng):

* **Quái thường:** $\text{HP\_Mult} = 1 + 0.35(f-1) + 0.10\max(0, f-3)$; $\text{ATK\_Mult} = 1 + 0.18(f-1)$; $\text{DEF\_Bonus} = 3(f-1)$; $\text{EXP\_Mult} = 1 + 0.25(f-1)$; $\text{AnimSpeed} = \min(1.30,\ 1 + 0.03(f-1))$; $\text{Cooldown} = \max(0.75,\ 1 - 0.03(f-1))$.
* **Quái Tinh Nhuệ (Elite, từ Tầng 2):** Tỷ lệ xuất hiện $\text{clamp}(0.12 + 0.04(f-2),\ 0.12,\ 0.40)$ khi $f \ge 2$, trần `40%` ở Tầng 9+; nhân thêm `HP x1.5`, `ATK x1.25`, `EXP x2.0`, kích thước `Scale x1.3`, `Poise x1.5`.
* **Boss (`Ice Golem`, `Red Ignis`, `Darkness Ignis`):** $\text{HP\_Mult} = 1 + 0.40(f-1) + 0.15\max(0, f-3)$; $\text{ATK\_Mult} = 1 + 0.18(f-1)$ (áp dụng cho cả sát thương cộng thêm Phase 2 của `Red Ignis`); $\text{DEF\_Bonus} = 4(f-1)$; $\text{EXP\_Boss} = 350 + 125(f-1)$.
* **Điều phối Token (`AttackTokenDirector.cs`):** Tầng 1–3 (`1 Melee / 1 Ranged`, delay `1.0x`), Tầng 4–5 (`2 Melee / 1 Ranged`, melee delay `0.85x`), Tầng 6+ (`2 Melee / 2 Ranged`, melee delay `0.75x`, ranged delay `0.80x`).

**Bảng B.5:** Giá trị hệ số cân bằng độ khó tiêu biểu từ Tầng 1 đến Tầng 10

| Tầng ($f$) | Quái HP | Quái ATK / DEF | Quái Speed / CD | Tỷ lệ Elite | Boss HP | Boss ATK / DEF | EXP Boss | Vé Melee / Ranged |
| :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: |
| 1 | `1.00x` | `1.00x` / `+0` | `1.00x` / `1.00x` | `0%` | `1.00x` | `1.00x` / `+0` | `350` | `1 / 1` |
| 2 | `1.35x` | `1.18x` / `+3` | `1.03x` / `0.97x` | `12%` | `1.40x` | `1.18x` / `+4` | `475` | `1 / 1` |
| 3 | `1.70x` | `1.36x` / `+6` | `1.06x` / `0.94x` | `16%` | `1.80x` | `1.36x` / `+8` | `600` | `1 / 1` |
| 4 | `2.15x` | `1.54x` / `+9` | `1.09x` / `0.91x` | `20%` | `2.35x` | `1.54x` / `+12` | `725` | `2 / 1` |
| 5 | `2.60x` | `1.72x` / `+12` | `1.12x` / `0.88x` | `24%` | `2.90x` | `1.72x` / `+16` | `850` | `2 / 1` |
| 6 | `3.05x` | `1.90x` / `+15` | `1.15x` / `0.85x` | `28%` | `3.45x` | `1.90x` / `+20` | `975` | `2 / 2` |
| 9 | `4.40x` | `2.44x` / `+24` | `1.24x` / `0.76x` | `40%` | `5.10x` | `2.44x` / `+32` | `1350` | `2 / 2` |
| 10 | `4.85x` | `2.62x` / `+27` | `1.27x` / `0.75x` | `40%` | `5.65x` | `2.62x` / `+36` | `1475` | `2 / 2` |

---

## PHỤ LỤC C: CẤU TRÚC MÃ NGUỒN, SCENE, ĐIỀU KHIỂN VÀ CÔNG CỤ KIỂM THỬ

### C.1. Cấu trúc thư mục mã nguồn và cấu hình huấn luyện

Cấu trúc mã nguồn thực tế của dự án được phân tách theo từng phân hệ chức năng trong `Assets/Scripts/`, `Assets/Characters/Boss/Script_Boss/` và `MLAgents/Config/`:

```text
Infinite Labyrinth/
├── Assets/
│   ├── Characters/Boss/Script_Boss/
│   │   ├── BossEncounterTypes.cs, BossHandHitbox.cs
│   │   ├── IceGolemController.cs, IceGolemAgent.cs, IceGolemBattleArena.cs
│   │   ├── RedIgnisController.cs, RedIgnisAgent.cs, RedIgnisBattleArena.cs, RedIgnisSlashProjectile.cs, RedIgnisClothMotion.cs
│   │   ├── DarknessIgnisController.cs, DarknessIgnisAgent.cs, DarknessIgnisBattleArena.cs, DarknessIgnisSlashProjectile.cs, DarknessIgnisClothMotion.cs
│   │   └── IgnisClothMotionBase.cs, IgnisSwordFlame.cs, IgnisSwordTrail.cs, SimpleSpringBone.cs
│   ├── Resources/
│   │   ├── GoldDropVisualConfig.asset, LoadingScreenData.asset, CoreSystems.prefab, LoadingScreenCanvas.prefab
│   │   └── Quests/ (MainQuest_01..03, SideQuest_01..16)
│   ├── Scenes/
│   │   ├── MainMenuScene.unity, LandScene.unity, DungeonScene.unity (Build Scenes)
│   │   └── IceGolem.unity, CombatTest.unity (Training & Combat Test Scenes)
│   ├── ScriptableObjects/
│   │   ├── Crafting/ (18 CraftingRecipe assets)
│   │   ├── Items/ (62 ItemData assets)
│   │   └── Shop/ (EquipmentShopData.asset, SuppliesShopData.asset)
│   └── Scripts/
│       ├── GameManager.cs, Health.cs, IDamageable.cs, IParryInterruptible.cs, PortalController.cs, ThirdPersonCamera.cs
│       ├── Admin/ (AdminCheatManager.cs, AdminCheatUI.cs)
│       ├── Audio/ (AudioManager.cs, SpatialTorchAudio.cs, UIButtonAudio.cs)
│       ├── Blacksmith/ (BlacksmithUpgradeConfig.cs, CraftingRecipe.cs)
│       ├── Core/ (CoreSystems.cs, PhotoModeController.cs)
│       ├── DungeonGeneration/ (BSPGenerator.cs, BSPNode.cs, DungeonData.cs, DungeonManager.cs, DungeonRoomAnalyzer.cs, DungeonRenderer.cs, DungeonPropDecorator*.cs, DungeonStaticPropCombiner.cs, DungeonLightOptimizer.cs, DungeonEnemyOptimizer.cs, PoissonDiskSampler.cs, ProceduralEnemySpawner.cs, RoomData.cs)
│       ├── Editor/ (ProjectDashboardEditor.cs, DungeonPropSetupEditor.cs, LootAndEconomyBalanceEditor.cs, LandSceneOptimizerEditor.cs, ... & Archive/)
│       ├── Interaction/ (IInteractable.cs, InteractableRegistry.cs, BossGateController.cs, BossIntroDirector.cs, BossVictoryDirector.cs, BossArenaTrigger.cs, DoorInteractable.cs, ShopInteractable.cs, BlacksmithInteractable.cs, QuestGiverInteractable.cs, VillageBellInteractable.cs)
│       ├── Inventory/ (ItemData.cs, ItemEnums.cs, InventoryManager.cs, InventorySlot.cs, EquipmentAffixData.cs, EquipmentAffixGenerator.cs, LootData.cs, LootDropper.cs, BreakableProp.cs, ChestInteractable.cs, WorldItemPickup.cs)
│       ├── Monsters/ (AttackTokenDirector.cs, EnemyAIBase.cs, EnemyAI.cs, SkeletonWarriorAI.cs, SkeletonRogueAI.cs, SkeletonMageAI.cs, TrainingDummyController.cs, ...)
│       ├── Npc/ (NpcPatrol.cs, RandomIdleOffset.cs)
│       ├── Player/ (PlayerController.cs, PlayerCombat.cs, PlayerInteraction.cs, PlayerStats.cs, PlayerProgression.cs, PlayerFeedback.cs, PlayerBotAI.cs, TargetLockSystem.cs, WeaponHitbox.cs, ...)
│       ├── Progression/ (DungeonDifficultyScaler.cs)
│       ├── Quest/ (QuestData.cs, QuestManager.cs, QuestLocationTrigger.cs)
│       ├── Save/ (SaveData.cs, SaveManager.cs)
│       ├── Shop/ (ShopData.cs)
│       ├── StateMachineBehaviour/ (CombatLayerWeightBehaviour.cs, UnlockMovementBehaviour.cs)
│       ├── UI/ (BossHUDController.cs, PlayerHUD.cs, SkillIconUI.cs, InteractionListUI.cs, InteractionSlotClickHandler.cs, VictoryPortalUI.cs, DeadScreenUIController.cs, DialogueUIController.cs, Blacksmith/, Combat/, DungeonMap/, Inventory/, Loading/, MainMenu/, Mobile/, Pause/, Settings/, Shop/, VillageMap/)
│       └── Utils/ (CinematicCaptureHelper.cs)
└── MLAgents/Config/
    ├── IceGolem_PPO.yaml
    ├── RedIgnis_PPO.yaml
    └── DarknessIgnis_PPO.yaml
```

### C.2. Danh sách các Scene chính

Theo cấu hình tại `ProjectSettings/EditorBuildSettings.asset`, ba Scene chính được đóng gói vào bản dựng phát hành (PC và Android) gồm:
1. `Assets/Scenes/MainMenuScene.unity`: Màn hình chính với nền video động (`MainMenuVideoBackground`), cài đặt đồ họa/âm thanh URP (`SettingsUIController`) và truyện tranh mở màn 10 khung (`NewGameStoryComicController`).
2. `Assets/Scenes/LandScene.unity`: Ngôi làng Haven đóng vai trò Hub trung tâm gồm Chuông Thánh hồi sinh, 2 cửa hàng NPC (`EquipmentShopData`, `SuppliesShopData`), Lò rèn cường hóa/chế tạo, NPC giao nhiệm vụ, Bia tập đánh (`training_dummy.prefab`), 61 NPC tuần tra và Cổng dịch chuyển vào hầm ngục.
3. `Assets/Scenes/DungeonScene.unity`: Scene hầm ngục PCG đa tầng kết hợp Đấu trường Boss ở cực Bắc, tải bất đồng bộ qua `LoadingScreenManager`.

Ngoài 3 Scene phát hành, dự án sử dụng `Assets/Scenes/IceGolem.unity` và `Assets/Scenes/CombatTest.unity` trong quá trình huấn luyện song song ML-Agents (nhiều Arena độc lập) và kiểm thử kỹ năng chiến đấu.

### C.3. Hướng dẫn điều khiển trên PC và Android

Trên PC, dự án kết hợp tài sản `Assets/InputSystem_Actions.inputactions` (Unity Input System `1.20.0`) và kiểm tra trực tiếp `Keyboard.current` / `Mouse.current` trong `PlayerController.cs`, `PlayerCombat.cs`, `PlayerInteraction.cs`, `TargetLockSystem.cs` và các UI Controller. Trên Android, `MobileControlsManager.cs` tự động kích hoạt khi `Application.isMobilePlatform == true` (ẩn các ô `SkillIconUI` và `UsableSlotUI` của PC để tránh trùng lặp, đồng thời làm mờ và reset trạng thái chạm khi mở bảng toàn màn hình).

**Bảng C.1:** Bảng ánh xạ thao tác điều khiển trên PC (Bàn phím / Chuột) và Android (Cảm ứng)

| Nhóm thao tác | Điều khiển trên PC (Keyboard & Mouse) | Điều khiển trên Android (Touch UI) |
| :--- | :--- | :--- |
| Di chuyển | `W`, `A`, `S`, `D` | Cần ảo `FloatingJoystick` ở nửa trái màn hình |
| Lăn né / Chạy nhanh | Nhấp `Left Shift` (`< 0.25s`) để Roll; giữ `Left Shift` (`>= 0.25s`) để Sprint | Nút `Dodge`: Nhấp để Roll; giữ `>= 0.25s` để Sprint Lock (vẫn chạy khi đẩy Joystick) |
| Nhảy | `Space` | Nút `Jump` |
| Xoay Camera & Zoom | Di chuyển chuột; Lăn chuột chỉnh cự ly Camera | Vuốt vùng `MobileCameraTouchZone` ở nửa phải màn hình |
| Khóa mục tiêu (Lock-on) | `Middle Mouse`; vẩy chuột trái/phải đổi mục tiêu khi đang khóa | Nút `LockOn` |
| Tấn công thường / Gồng | `Left Mouse` (nhấp nối combo 3 đòn, giữ `>= 0.35s` đánh Charge Attack) | Nút `Attack` (nhấp nối combo, giữ để Charge Attack) |
| Đỡ đòn / Phản công | `Right Mouse` kích hoạt Parry (`0.28s`), sau đó bấm `Left Mouse` tung Counter | Nút `Parry`, sau đó chạm `Attack` để tung Counter |
| Kỹ năng chủ động | `E` (Kiếm khí), `Q` (Nổ AoE), `R` (Tuyệt kỹ Ultimate) | Cụm 3 nút kỹ năng cảm ứng tương ứng E, Q, R |
| Bình dùng nhanh | `C` kích hoạt vật phẩm trong `UsableSlotUI` (cooldown chung `2.0s`) | Chạm ô `UsableSlot` cảm ứng trên HUD |
| Tương tác & Nhặt đồ | `Scroll Wheel` hoặc `Up/Down Arrow` chọn mục; `F` (nhấp/giữ `2.0s` cho Cổng) | Chạm trực tiếp dòng trên `InteractionListUI` (`InteractionSlotClickHandler`) |
| Giao diện hệ thống | `Tab` (Túi đồ), `M` (Bản đồ Làng/Hầm ngục), `Esc` (Tạm dừng / Đóng bảng) | `MobileTopToggles`: `BtnInventory`, `BtnMap`, `BtnPause`, `BtnAdmin` |

### C.4. Công cụ kiểm thử nhanh (`AdminCheatManager` & `ProjectDashboardEditor`)

Công cụ quản trị và kiểm thử trong Runtime được gói tại `AdminCheatManager.cs` và `AdminCheatUI.cs` (`AdminCheatCanvas.prefab`), mở/đóng bằng phím **`~` (Backquote)**, **`F1`** hoặc **`F2`** (đóng bằng `Esc` hoặc nút `[X]`; trên Mobile có nút `BtnAdmin`). Trong Unity Editor, bảng điều phối trung tâm `ProjectDashboardEditor.cs` mở nhanh bằng tổ hợp phím **`Ctrl + Alt + D`**.

> **Lưu ý kiểm chứng mã nguồn:** Trong phần chú thích đầu file của `AdminCheatManager.cs` và `AdminCheatUI.cs` có ghi `"All 51 Game Items"`, tuy nhiên hàm `EnsureItemAndEnemyPrefabs()` (dòng 265–267) nạp toàn bộ tài sản `ItemData` từ `Assets/ScriptableObjects/Items/`, tương ứng **62 vật phẩm** thực tế trong Creative Mode.

**Bảng C.2:** Các phân hệ chức năng trong 5 Tab của `AdminCheatUI` (`~`, `F1`, `F2`)

| Tab chức năng | Các lệnh kiểm thử thực tế được cung cấp |
| :--- | :--- |
| **1. Teleport** *(thích ứng Scene)* | **LandScene (6 điểm + chuyển cảnh):** Chuông Làng (`TeleportToVillageBell`), Cổng Hầm ngục (`TeleportToVillagePortal`), Cửa hàng Trang bị (`TeleportToEquipmentShop`), Cửa hàng Dược liệu (`TeleportToSuppliesShop`), Lò rèn (`TeleportToBlacksmith`), Cối xay gió (`TeleportToWindmill`), Chuyển sang `DungeonScene`.<br>**DungeonScene (6 điểm + chuyển cảnh):** Start Room, Trước Đại Môn Boss, Giữa Đấu trường Boss, Key Shrine, Kho báu (xoay vòng qua các phòng), Tầng gác lửng 2 (xoay vòng qua các phòng Mezzanine), Về `LandScene`. |
| **2. World** | **LandScene:** Tăng Ngày (`AdvanceDay`), Reset về Day 1 (`ResetDayTo1`).<br>**DungeonScene:** Sinh lại hầm ngục mới kèm màn hình tải (`RegenerateDungeon`), Xóa sương mù bản đồ (`RevealDungeonMap`), Mở khóa Đại Môn Boss (`UnlockBossGate`), Xoay vòng đổi Boss trước khi vào đấu trường (`CycleBossAtGate`), Tiêu diệt quái trong bán kính 25m (`KillEnemiesInRadius`), Tiêu diệt toàn bộ quái (`KillAllEnemies`). |
| **3. Player** | Bật/tắt `God Mode` (miễn nhiễm sát thương), `Infinite Stamina`, `Infinite Spirit` (200/200), `No Cooldown` (0s hồi chiêu), Hồi đầy tài nguyên (`FullHealAndRestore`), Xoay vòng tốc độ chạy (`1.0x -> 1.8x -> 2.5x -> 3.5x`), Cộng `+1,000` / `+10,000` Vàng, `+500` EXP, `+10` Điểm tiềm năng. |
| **4. Combat** | Tạo bia tập đánh `10,000 HP` với `0 DEF` và tắt AI (`SpawnDamageDummy`), Hồi máu / Xóa tất cả Dummy, Đóng băng AI toàn bộ quái thường và Boss (`ToggleFreezeEnemies`), Sinh quái kiểm thử 1v1 theo loại (`Warrior`, `Minion`, `Rogue`, `Mage`). |
| **5. Creative** | Tìm kiếm theo tên/ID, lọc theo danh mục (`All`, `Weapon`, `Armor/Accessory`, `Consumable`, `Material`, `Key/Currency`), nhấn thêm `+1` hoặc `+MaxStack` cho bất kỳ vật phẩm nào trong toàn bộ 62 `ItemData`. |

Ngoài ra, cửa sổ Mini Debug Overlay ở góc trên bên phải tự động hiển thị đồng thời khi mở Admin Console để theo dõi chỉ số **FPS**, **tọa độ `(x, y, z)`** và **ID/loại phòng PCG hiện tại** theo thời gian thực.
