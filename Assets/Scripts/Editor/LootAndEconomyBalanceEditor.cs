#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using InfiniteLabyrinth.Blacksmith;
using InfiniteLabyrinth.Inventory;
using InfiniteLabyrinth.Shop;
using InfiniteLabyrinth.UI;

namespace InfiniteLabyrinth.Editor
{
  /// <summary>
  /// Công cụ cân bằng đồng bộ toàn bộ Ma Trận Rơi Đồ, Shop Làng Haven và Lò Rèn (Non-Destructive: chỉ chạy khi bấm Menu).
  /// - Tối ưu hóa cho mật độ thực tế ~100 quái/tầng, tăng tiến Rarity chậm theo từng tầng (F1 / F2 / F3 / F4+).
  /// - Đồng bộ phần thưởng riêng biệt cho Bộ Ba Trùm (Ice Golem, Red Ignis, Darkness Ignis).
  /// - Cập nhật ShopData, CraftingRecipe (18 công thức) và BlackSmithCanvas.prefab.
  /// </summary>
  public static class LootAndEconomyBalanceEditor
  {
    private const string ItemsFolder = "Assets/ScriptableObjects/Items";
    private const string ShopFolder = "Assets/ScriptableObjects/Shop";
    private const string CraftingFolder = "Assets/ScriptableObjects/Crafting";
    private const string WorldPickupPrefabPath = "Assets/Prefabs/RPG/WorldItemPickup.prefab";
    private const string GoldConfigPath = "Assets/Resources/GoldDropVisualConfig.asset";
    private const string BlacksmithCanvasPath = "Assets/UI RPG/BlackSmithCanvas.prefab";

    private const string MinionPrefabPath = "Assets/Characters/Monsters/SkeletonMinion.prefab";
    private const string WarriorPrefabPath = "Assets/Characters/Monsters/SkeletonWarrior.prefab";
    private const string RoguePrefabPath = "Assets/Characters/Monsters/SkeletonRogue.prefab";
    private const string MagePrefabPath = "Assets/Characters/Monsters/SkeletonMage.prefab";

    private const string BarrelSmallPrefabPath = "Assets/Prefabs/RPG/Breakable_Barrel_Small.prefab";
    private const string BarrelMediumPrefabPath = "Assets/Prefabs/RPG/Breakable_Barrel_Medium.prefab";
    private const string BarrelLargePrefabPath = "Assets/Prefabs/RPG/Breakable_Barrel_Large.prefab";

    private const string ChestNormalPrefabPath = "Assets/Prefabs/RPG/Interactive_Chest.prefab";
    private const string ChestRarePrefabPath = "Assets/Prefabs/RPG/Interactive_Chest_Rare.prefab";
    private const string ChestBossPrefabPath = "Assets/Prefabs/RPG/Interactive_Chest_Boss.prefab";

    [MenuItem("Infinite Labyrinth/RPG/Cân Bằng Ma Trận Rơi Đồ, Shop & Lò Rèn (Apply Balance)", false, 20)]
    public static void ApplyFullBalanceMenu()
    {
      ApplyFullBalance(showDialog: false);
    }

    public static void ApplyFullBalance(bool showDialog = true)
    {
      GameObject worldPickup = AssetDatabase.LoadAssetAtPath<GameObject>(WorldPickupPrefabPath);
      GoldDropVisualConfig goldConfig = AssetDatabase.LoadAssetAtPath<GoldDropVisualConfig>(GoldConfigPath);
      ItemData goldItem = LoadItem("Item_Gold_Coin.asset");

      if (worldPickup == null || goldItem == null)
      {
        Debug.LogError("[LootAndEconomyBalanceEditor] Thiếu WorldItemPickup hoặc Item_Gold_Coin.asset!");
        return;
      }

      int updatedPrefabs = ApplyAllLootTables(worldPickup, goldConfig, goldItem);
      int updatedShops = ApplyShopBalance();
      List<CraftingRecipe> recipes = ApplyCraftingRecipes();
      bool updatedBlacksmithCanvas = SyncBlacksmithCanvasPrefab(recipes);

      AssetDatabase.SaveAssets();
      AssetDatabase.Refresh();

      string summary =
        $"[LootAndEconomyBalanceEditor] Hoàn tất cân bằng: " +
        $"Prefabs={updatedPrefabs}/10, Shops={updatedShops}/2, Recipes={recipes.Count}, BlackSmithCanvas={(updatedBlacksmithCanvas ? "OK" : "Skipped")}";
      Debug.Log($"<color=#59F259><b>{summary}</b></color>");

      if (showDialog)
      {
        EditorUtility.DisplayDialog("Infinite Labyrinth - Balance Applied", summary, "OK");
      }
    }

    private static int ApplyAllLootTables(GameObject worldPickup, GoldDropVisualConfig goldConfig, ItemData goldItem)
    {
      int count = 0;

      // Nhóm vật phẩm dùng chung
      ItemData potSmall = LoadItem("Item_Potion_Health.asset");
      ItemData potLarge = LoadItem("Item_Potion_Health_Large.asset");
      ItemData potStamina = LoadItem("Item_Potion_Stamina_Elixir.asset");
      ItemData potSpirit = LoadItem("Item_Potion_Spirit_Nectar.asset");
      ItemData potIronbark = LoadItem("Item_Potion_Ironbark_Brew.asset");
      ItemData potBerserker = LoadItem("Item_Potion_Berserker.asset");

      ItemData stone = LoadItem("Item_Stone_Upgrade.asset");
      ItemData crystal = LoadItem("Item_Mat_Flawless_Crystal.asset");
      ItemData monsterGem = LoadItem("Item_Mat_Monster_Gem.asset");
      ItemData bossGem = LoadItem("Item_Mat_Boss_Gem.asset");
      ItemData matBone = LoadItem("Item_Mat_Bone_Fragment.asset");
      ItemData matCrest = LoadItem("Item_Mat_Warrior_Insignia.asset");
      ItemData matArrow = LoadItem("Item_Mat_Dark_Arrowhead.asset");
      ItemData matDust = LoadItem("Item_Mat_Arcane_Dust.asset");
      ItemData matScroll = LoadItem("Item_Mat_Spell_Parchment.asset");

      ItemData iceCore = LoadItem("Item_Mat_Ice_Core.asset");
      ItemData iceRune = LoadItem("Item_Mat_Ice_Rune.asset");
      ItemData fireCore = LoadItem("Item_Mat_Fire_Core.asset");
      ItemData fireCrest = LoadItem("Item_Mat_Fire_Crest.asset");
      ItemData voidEye = LoadItem("Item_Mat_Void_Eye.asset");
      ItemData voidEssence = LoadItem("Item_Mat_Void_Essence.asset");

      ItemData swRusty = LoadItem("Item_Sword_Rusty_Iron.asset");
      ItemData swNovice = LoadItem("Item_Sword_Novice.asset");
      ItemData swBroad = LoadItem("Item_Sword_Broad_Iron.asset");
      ItemData swDark = LoadItem("Item_Sword_DarkIron.asset");
      ItemData swVanguard = LoadItem("Item_Sword_Vanguard.asset");
      ItemData swPunk = LoadItem("Item_Sword_Punk.asset");
      ItemData swBone = LoadItem("Item_Sword_Bone.asset");
      ItemData swEquil = LoadItem("Item_Sword_Equilibrium.asset");
      ItemData swDead = LoadItem("Item_Sword_Dead.asset");
      ItemData swEmerald = LoadItem("Item_Sword_Emerald.asset");
      ItemData swRose = LoadItem("Item_Sword_Rose.asset");
      ItemData swKatsunesi = LoadItem("Item_Sword_Katsunesi.asset");
      ItemData swTitan = LoadItem("Item_Sword_Titan.asset");
      ItemData swDemonic = LoadItem("Item_Sword_Demonic.asset");
      ItemData swIce = LoadItem("Item_Sword_Ice.asset");
      ItemData swSunblade = LoadItem("Item_Sword_Sunblade.asset");
      ItemData swExcalibur = LoadItem("Item_Sword_Excalibur.asset");
      ItemData swArtifact = LoadItem("Item_Sword_Artifact.asset");
      ItemData swDragonic = LoadItem("Item_Sword_Dragonic.asset");

      ItemData arCloth = LoadItem("Item_Armor_Cloth_Novice.asset");
      ItemData arScout = LoadItem("Item_Armor_Leather_Scout.asset");
      ItemData arLeather = LoadItem("Item_Armor_Leather.asset");
      ItemData arIron = LoadItem("Item_Armor_Iron_Cuirass.asset");
      ItemData arBone = LoadItem("Item_Armor_Bone_Carapace.asset");
      ItemData arFrost = LoadItem("Item_Armor_Frost_Guardian.asset");
      ItemData arCrimson = LoadItem("Item_Armor_Crimson_Scale.asset");
      ItemData arVoid = LoadItem("Item_Armor_Void_Shroud.asset");

      ItemData accCopper = LoadItem("Item_Acc_Copper_Band.asset");
      ItemData accIronWill = LoadItem("Item_Acc_Iron_Will.asset");
      ItemData accQuartz = LoadItem("Item_Acc_Quartz_Pendant.asset");
      ItemData accWind = LoadItem("Item_Acc_Windrunner.asset");
      ItemData accWarrior = LoadItem("Item_Acc_Warrior_Crest.asset");
      ItemData accArcane = LoadItem("Item_Acc_Arcane_Ring.asset");
      ItemData accBerserker = LoadItem("Item_Acc_Berserker_Ring.asset");
      ItemData accBlood = LoadItem("Item_Acc_Bloodstone_Choker.asset");
      ItemData accFrost = LoadItem("Item_Acc_Frost_Monarch.asset");
      ItemData accDragonHeart = LoadItem("Item_Acc_Crimson_Dragon_Heart.asset");
      ItemData accVoidEye = LoadItem("Item_Acc_Void_Eye_Pendant.asset");

      // =========================================================
      // 1. THÙNG GỖ ĐẬP ĐƯỢC (3 LOẠI)
      // =========================================================
      count += ConfigurePrefab(BarrelSmallPrefabPath, worldPickup, goldConfig, goldItem,
        goldChance: 0.40f, minGold: 1, maxGold: 2,
        entries: new List<LootEntry>
        {
          Entry(potSmall, 0.18f, 1, 1)
        });

      count += ConfigurePrefab(BarrelMediumPrefabPath, worldPickup, goldConfig, goldItem,
        goldChance: 0.65f, minGold: 2, maxGold: 4,
        entries: new List<LootEntry>
        {
          Pool(new[] { potSmall, potStamina, potIronbark }, 0.25f, 1, 1),
          Entry(matArrow, 0.06f, 1, 1)
        });

      count += ConfigurePrefab(BarrelLargePrefabPath, worldPickup, goldConfig, goldItem,
        goldChance: 1.00f, minGold: 5, maxGold: 9,
        entries: new List<LootEntry>
        {
          Entry(potLarge, 0.30f, 1, 1),
          Pool(new[] { potIronbark, potBerserker }, 0.10f, 1, 1),
          Entry(stone, 0.12f, 1, 1),
          Entry(swRusty, 0.06f, 1, 1, minFloor: 1, maxFloor: 1),
          Entry(monsterGem, 0.10f, 1, 1, minFloor: 2, maxFloor: 999)
        });

      // =========================================================
      // 2. 4 QUÁI SKELETON & BẢNG ELITE PHÂN TẦNG (~100 QUÁI/TẦNG)
      // =========================================================
      var eliteFallbackPool = new List<ItemData>
      {
        swDark, swVanguard, swPunk, arLeather, arIron, accWind, accQuartz, accWarrior
      };

      List<LootEntry> BuildEliteTable(float f23GearChance, float f4GearChance) => new List<LootEntry>
      {
        // Tầng 2-3: Uncommon/Rare đầu + 25% Stone
        Pool(new[] { swDark, swVanguard, swPunk, arLeather, arIron, accWind, accQuartz, accWarrior },
          f23GearChance, 1, 1, minFloor: 2, maxFloor: 3, exclusiveGroup: "EliteGear"),
        Entry(stone, 0.25f, 1, 1, minFloor: 2, maxFloor: 3),

        // Tầng 4+: Rare/Epic thấp + 35% Stone + 10% Flawless Crystal
        Pool(new[] { swBone, swDead, swEquil, arBone, accBerserker, accBlood, swEmerald },
          f4GearChance, 1, 1, minFloor: 4, maxFloor: 999, exclusiveGroup: "EliteGear"),
        Entry(stone, 0.35f, 1, 1, minFloor: 4, maxFloor: 999),
        Entry(crystal, 0.10f, 1, 1, minFloor: 4, maxFloor: 999)
      };

      count += ConfigurePrefab(MinionPrefabPath, worldPickup, goldConfig, goldItem,
        goldChance: 0.50f, minGold: 1, maxGold: 2,
        entries: new List<LootEntry>
        {
          Entry(matBone, 0.25f, 1, 1),
          Entry(monsterGem, 0.04f, 1, 1)
        },
        eliteGearFallback: eliteFallbackPool, eliteFallbackChance: 0.20f,
        eliteBonusEntries: BuildEliteTable(0.20f, 0.25f));

      count += ConfigurePrefab(WarriorPrefabPath, worldPickup, goldConfig, goldItem,
        goldChance: 0.65f, minGold: 2, maxGold: 4,
        entries: new List<LootEntry>
        {
          Entry(matBone, 0.35f, 1, 1),
          Entry(matCrest, 0.22f, 1, 1),
          Entry(monsterGem, 0.06f, 1, 1)
        },
        eliteGearFallback: eliteFallbackPool, eliteFallbackChance: 0.22f,
        eliteBonusEntries: BuildEliteTable(0.22f, 0.28f));

      count += ConfigurePrefab(RoguePrefabPath, worldPickup, goldConfig, goldItem,
        goldChance: 0.65f, minGold: 2, maxGold: 4,
        entries: new List<LootEntry>
        {
          Entry(matArrow, 0.35f, 1, 1),
          Entry(potSmall, 0.12f, 1, 1),
          Entry(potStamina, 0.08f, 1, 1),
          Entry(monsterGem, 0.06f, 1, 1)
        },
        eliteGearFallback: eliteFallbackPool, eliteFallbackChance: 0.22f,
        eliteBonusEntries: BuildEliteTable(0.22f, 0.28f));

      count += ConfigurePrefab(MagePrefabPath, worldPickup, goldConfig, goldItem,
        goldChance: 0.80f, minGold: 4, maxGold: 7,
        entries: new List<LootEntry>
        {
          Entry(matDust, 0.40f, 1, 2),
          Entry(matScroll, 0.08f, 1, 1),
          Entry(stone, 0.08f, 1, 1),
          Entry(monsterGem, 0.10f, 1, 1)
        },
        eliteGearFallback: eliteFallbackPool, eliteFallbackChance: 0.25f,
        eliteBonusEntries: BuildEliteTable(0.25f, 0.30f));

      // =========================================================
      // 3. RƯƠNG THƯỜNG & RƯƠNG HIẾM (PHÂN CẤP F1 / F2 / F3 / F4+)
      // =========================================================
      count += ConfigurePrefab(ChestNormalPrefabPath, worldPickup, goldConfig, goldItem,
        goldChance: 1.00f, minGold: 15, maxGold: 25,
        entries: new List<LootEntry>
        {
          Entry(potSmall, 1.00f, 1, 1),
          Entry(stone, 0.25f, 1, 1, minFloor: 1, maxFloor: 2),
          Entry(stone, 0.40f, 1, 2, minFloor: 3, maxFloor: 999),
          Entry(monsterGem, 0.12f, 1, 1),

          // Tầng 1: Common/Uncommon khởi đầu
          Pool(new[] { swNovice, swBroad, arCloth, arScout }, 0.35f, 1, 1, minFloor: 1, maxFloor: 1, exclusiveGroup: "ChestGear"),
          Pool(new[] { accCopper, accIronWill }, 0.15f, 1, 1, minFloor: 1, maxFloor: 1, exclusiveGroup: "ChestAcc"),

          // Tầng 2: Uncommon
          Pool(new[] { swBroad, swDark, arLeather, arIron }, 0.40f, 1, 1, minFloor: 2, maxFloor: 2, exclusiveGroup: "ChestGear"),
          Pool(new[] { accQuartz, accWind, accWarrior }, 0.20f, 1, 1, minFloor: 2, maxFloor: 2, exclusiveGroup: "ChestAcc"),

          // Tầng 3+: Uncommon/Rare
          Pool(new[] { swDark, swVanguard, swPunk, arIron }, 0.45f, 1, 1, minFloor: 3, maxFloor: 999, exclusiveGroup: "ChestGear"),
          Pool(new[] { accWarrior, accArcane, accBerserker }, 0.25f, 1, 1, minFloor: 3, maxFloor: 999, exclusiveGroup: "ChestAcc")
        },
        forwardCone: true, coneAngle: 130f, minR: 1.0f, maxR: 2.4f);

      count += ConfigurePrefab(ChestRarePrefabPath, worldPickup, goldConfig, goldItem,
        goldChance: 1.00f, minGold: 35, maxGold: 55,
        entries: new List<LootEntry>
        {
          Entry(potLarge, 1.00f, 1, 2),
          Pool(new[] { potIronbark, potBerserker }, 0.25f, 1, 1),
          Entry(stone, 1.00f, 1, 2, minFloor: 1, maxFloor: 2),
          Entry(stone, 1.00f, 2, 3, minFloor: 3, maxFloor: 999),
          Entry(monsterGem, 0.25f, 1, 1),
          Entry(crystal, 0.25f, 1, 1, minFloor: 2, maxFloor: 2),
          Entry(crystal, 0.55f, 1, 1, minFloor: 3, maxFloor: 999),

          // Bảo đảm 100% đúng 1 món trang bị/trang sức (sum = 1.0f mỗi tầng)
          // Tầng 1: 70% Uncommon / 30% Rare đầu (0% Epic)
          Pool(new[] { swDark, arLeather, arIron, accWind, accQuartz }, 0.70f, 1, 1, minFloor: 1, maxFloor: 1, exclusiveGroup: "RareMainSlot"),
          Pool(new[] { swVanguard, swPunk, accWarrior, accArcane }, 0.30f, 1, 1, minFloor: 1, maxFloor: 1, exclusiveGroup: "RareMainSlot"),

          // Tầng 2: 80% Rare / 20% Epic đầu
          Pool(new[] { swVanguard, swPunk, swBone, swEquil, swDead, arBone, accArcane, accBerserker, accBlood },
            0.80f, 1, 1, minFloor: 2, maxFloor: 2, exclusiveGroup: "RareMainSlot"),
          Pool(new[] { swEmerald, swRose }, 0.20f, 1, 1, minFloor: 2, maxFloor: 2, exclusiveGroup: "RareMainSlot"),

          // Tầng 3: 55% Rare cao / 45% Epic
          Pool(new[] { swBone, swEquil, swDead, arBone, accBerserker, accBlood },
            0.55f, 1, 1, minFloor: 3, maxFloor: 3, exclusiveGroup: "RareMainSlot"),
          Pool(new[] { swEmerald, swRose, swKatsunesi, accFrost },
            0.45f, 1, 1, minFloor: 3, maxFloor: 3, exclusiveGroup: "RareMainSlot"),

          // Tầng 4+: 25% Rare / 65% Epic / 10% Legendary
          Pool(new[] { swDead, swEquil, arBone, accBlood },
            0.25f, 1, 1, minFloor: 4, maxFloor: 999, exclusiveGroup: "RareMainSlot"),
          Pool(new[] { swEmerald, swRose, swKatsunesi, swTitan, swDemonic, accFrost },
            0.65f, 1, 1, minFloor: 4, maxFloor: 999, exclusiveGroup: "RareMainSlot"),
          Pool(new[] { swSunblade, swArtifact },
            0.10f, 1, 1, minFloor: 4, maxFloor: 999, exclusiveGroup: "RareMainSlot")
        },
        forwardCone: true, coneAngle: 130f, minR: 1.0f, maxR: 2.4f);

      // =========================================================
      // 4. RƯƠNG BOSS BỤC ĐÁ 12M (ĐÚNG 3 BOSS & KHÓA RARITY THEO TẦNG)
      // =========================================================
      count += ConfigurePrefab(ChestBossPrefabPath, worldPickup, goldConfig, goldItem,
        goldChance: 1.00f, minGold: 100, maxGold: 160,
        entries: new List<LootEntry>
        {
          // Phần thưởng tài nguyên chung
          Entry(bossGem, 1.00f, 1, 1),
          Entry(potLarge, 1.00f, 2, 2),
          Entry(potSpirit, 1.00f, 1, 2),
          Entry(stone, 1.00f, 2, 3, minFloor: 1, maxFloor: 1),
          Entry(stone, 1.00f, 3, 4, minFloor: 2, maxFloor: 2),
          Entry(stone, 1.00f, 4, 5, minFloor: 3, maxFloor: 999),
          Entry(crystal, 0.25f, 1, 1, minFloor: 1, maxFloor: 1),
          Entry(crystal, 1.00f, 1, 1, minFloor: 2, maxFloor: 2),
          Entry(crystal, 1.00f, 1, 2, minFloor: 3, maxFloor: 999),

          // Nguyên liệu đặc thù theo Boss vừa hạ
          Entry(iceCore, 1.00f, 1, 1, boss: BossLootFilter.IceGolemOnly),
          Entry(iceRune, 1.00f, 2, 3, boss: BossLootFilter.IceGolemOnly),
          Entry(fireCore, 1.00f, 1, 1, boss: BossLootFilter.RedIgnisOnly),
          Entry(fireCrest, 1.00f, 2, 3, boss: BossLootFilter.RedIgnisOnly),
          Entry(voidEye, 1.00f, 1, 1, boss: BossLootFilter.DarknessIgnisOnly),
          Entry(voidEssence, 1.00f, 2, 3, boss: BossLootFilter.DarknessIgnisOnly),

          // --- SLOT GEAR CHÍNH BẢO ĐẢM 100% (exclusiveGroup: "BossMainGear") ---
          // Tầng 1: 100% Rare (tuyệt đối KHÔNG rơi Epic/Legendary)
          Pool(new[] { swVanguard, swPunk, swBone, swEquil, swDead, arBone },
            1.00f, 1, 1, minFloor: 1, maxFloor: 1, exclusiveGroup: "BossMainGear"),

          // Tầng 2: 70% Rare / 30% Epic theo Boss (KHÔNG Legendary)
          Pool(new[] { swBone, swEquil, swDead, arBone },
            0.70f, 1, 1, minFloor: 2, maxFloor: 2, exclusiveGroup: "BossMainGear"),
          Pool(new[] { swTitan, swIce, arFrost },
            0.30f, 1, 1, minFloor: 2, maxFloor: 2, exclusiveGroup: "BossMainGear", boss: BossLootFilter.IceGolemOnly),
          Pool(new[] { swEmerald, swRose, swDemonic },
            0.30f, 1, 1, minFloor: 2, maxFloor: 2, exclusiveGroup: "BossMainGear", boss: BossLootFilter.RedIgnisOnly),
          Pool(new[] { swKatsunesi, swDemonic, swEmerald },
            0.30f, 1, 1, minFloor: 2, maxFloor: 2, exclusiveGroup: "BossMainGear", boss: BossLootFilter.DarknessIgnisOnly),

          // Tầng 3: 25% Rare / 65% Epic theo Boss / 10% Legendary theo Boss
          Pool(new[] { swBone, swEquil, swDead, arBone },
            0.25f, 1, 1, minFloor: 3, maxFloor: 3, exclusiveGroup: "BossMainGear"),
          Pool(new[] { swTitan, swIce, arFrost },
            0.65f, 1, 1, minFloor: 3, maxFloor: 3, exclusiveGroup: "BossMainGear", boss: BossLootFilter.IceGolemOnly),
          Pool(new[] { swArtifact, swSunblade },
            0.10f, 1, 1, minFloor: 3, maxFloor: 3, exclusiveGroup: "BossMainGear", boss: BossLootFilter.IceGolemOnly),
          Pool(new[] { swEmerald, swRose, swDemonic },
            0.65f, 1, 1, minFloor: 3, maxFloor: 3, exclusiveGroup: "BossMainGear", boss: BossLootFilter.RedIgnisOnly),
          Pool(new[] { swSunblade, arCrimson },
            0.10f, 1, 1, minFloor: 3, maxFloor: 3, exclusiveGroup: "BossMainGear", boss: BossLootFilter.RedIgnisOnly),
          Pool(new[] { swKatsunesi, swDemonic, swEmerald },
            0.65f, 1, 1, minFloor: 3, maxFloor: 3, exclusiveGroup: "BossMainGear", boss: BossLootFilter.DarknessIgnisOnly),
          Pool(new[] { swExcalibur, arVoid },
            0.10f, 1, 1, minFloor: 3, maxFloor: 3, exclusiveGroup: "BossMainGear", boss: BossLootFilter.DarknessIgnisOnly),

          // Tầng 4+: 65% Epic theo Boss / 35% Legendary theo Boss
          Pool(new[] { swTitan, swIce, arFrost },
            0.65f, 1, 1, minFloor: 4, maxFloor: 999, exclusiveGroup: "BossMainGear", boss: BossLootFilter.IceGolemOnly),
          Pool(new[] { swArtifact, swSunblade },
            0.35f, 1, 1, minFloor: 4, maxFloor: 999, exclusiveGroup: "BossMainGear", boss: BossLootFilter.IceGolemOnly),
          Pool(new[] { swRose, swDemonic, swEmerald },
            0.65f, 1, 1, minFloor: 4, maxFloor: 999, exclusiveGroup: "BossMainGear", boss: BossLootFilter.RedIgnisOnly),
          Pool(new[] { swSunblade, arCrimson, swDragonic },
            0.35f, 1, 1, minFloor: 4, maxFloor: 999, exclusiveGroup: "BossMainGear", boss: BossLootFilter.RedIgnisOnly),
          Pool(new[] { swKatsunesi, swDemonic, swEmerald },
            0.65f, 1, 1, minFloor: 4, maxFloor: 999, exclusiveGroup: "BossMainGear", boss: BossLootFilter.DarknessIgnisOnly),
          Pool(new[] { swExcalibur, arVoid, swArtifact },
            0.35f, 1, 1, minFloor: 4, maxFloor: 999, exclusiveGroup: "BossMainGear", boss: BossLootFilter.DarknessIgnisOnly),

          // --- SLOT TRANG SỨC PHỤ (exclusiveGroup: "BossAcc") ---
          // Tầng 1: 50% Uncommon/Rare
          Pool(new[] { accWarrior, accArcane, accBerserker, accBlood },
            0.50f, 1, 1, minFloor: 1, maxFloor: 1, exclusiveGroup: "BossAcc"),

          // Tầng 2: 45% Rare + 15% Epic
          Pool(new[] { accArcane, accBerserker, accBlood },
            0.45f, 1, 1, minFloor: 2, maxFloor: 2, exclusiveGroup: "BossAcc"),
          Entry(accFrost, 0.15f, 1, 1, minFloor: 2, maxFloor: 2, exclusiveGroup: "BossAcc"),

          // Tầng 3: 50-55% Epic + 15-20% Legendary theo Boss
          Entry(accFrost, 0.55f, 1, 1, minFloor: 3, maxFloor: 3, exclusiveGroup: "BossAcc", boss: BossLootFilter.IceGolemOnly),
          Pool(new[] { accDragonHeart, accVoidEye },
            0.15f, 1, 1, minFloor: 3, maxFloor: 3, exclusiveGroup: "BossAcc", boss: BossLootFilter.IceGolemOnly),
          Pool(new[] { accBlood, accBerserker, accFrost },
            0.50f, 1, 1, minFloor: 3, maxFloor: 3, exclusiveGroup: "BossAcc", boss: BossLootFilter.RedIgnisOnly),
          Entry(accDragonHeart, 0.20f, 1, 1, minFloor: 3, maxFloor: 3, exclusiveGroup: "BossAcc", boss: BossLootFilter.RedIgnisOnly),
          Pool(new[] { accArcane, accBerserker, accFrost },
            0.50f, 1, 1, minFloor: 3, maxFloor: 3, exclusiveGroup: "BossAcc", boss: BossLootFilter.DarknessIgnisOnly),
          Entry(accVoidEye, 0.20f, 1, 1, minFloor: 3, maxFloor: 3, exclusiveGroup: "BossAcc", boss: BossLootFilter.DarknessIgnisOnly),

          // Tầng 4+: 45% Epic + 35% Legendary theo Boss
          Entry(accFrost, 0.45f, 1, 1, minFloor: 4, maxFloor: 999, exclusiveGroup: "BossAcc", boss: BossLootFilter.IceGolemOnly),
          Pool(new[] { accDragonHeart, accVoidEye },
            0.35f, 1, 1, minFloor: 4, maxFloor: 999, exclusiveGroup: "BossAcc", boss: BossLootFilter.IceGolemOnly),
          Entry(accFrost, 0.45f, 1, 1, minFloor: 4, maxFloor: 999, exclusiveGroup: "BossAcc", boss: BossLootFilter.RedIgnisOnly),
          Entry(accDragonHeart, 0.35f, 1, 1, minFloor: 4, maxFloor: 999, exclusiveGroup: "BossAcc", boss: BossLootFilter.RedIgnisOnly),
          Entry(accFrost, 0.45f, 1, 1, minFloor: 4, maxFloor: 999, exclusiveGroup: "BossAcc", boss: BossLootFilter.DarknessIgnisOnly),
          Entry(accVoidEye, 0.35f, 1, 1, minFloor: 4, maxFloor: 999, exclusiveGroup: "BossAcc", boss: BossLootFilter.DarknessIgnisOnly)
        },
        forwardCone: true, coneAngle: 130f, minR: 1.0f, maxR: 2.8f,
        filterByBoss: true, defaultBoss: BossKind.IceGolem);

      return count;
    }

    private static int ApplyShopBalance()
    {
      int updated = 0;

      // 1. EquipmentShopData: Chỉ bán Common & Uncommon, gỡ bỏ Vanguard (Rare) khỏi Shop
      ShopData equipShop = AssetDatabase.LoadAssetAtPath<ShopData>($"{ShopFolder}/EquipmentShopData.asset");
      if (equipShop != null)
      {
        var items = new List<ShopItemEntry>();
        AddShopEntry(items, "Item_Sword_Rusty_Iron", 90, -1);
        AddShopEntry(items, "Item_Sword_Novice", 200, -1);
        AddShopEntry(items, "Item_Sword_Broad_Iron", 360, -1);
        AddShopEntry(items, "Item_Sword_DarkIron", 580, -1);
        AddShopEntry(items, "Item_Armor_Cloth_Novice", 70, -1);
        AddShopEntry(items, "Item_Armor_Leather_Scout", 170, -1);
        AddShopEntry(items, "Item_Armor_Leather", 350, -1);
        AddShopEntry(items, "Item_Armor_Iron_Cuirass", 680, -1);
        AddShopEntry(items, "Item_Acc_Copper_Band", 90, -1);
        AddShopEntry(items, "Item_Acc_Iron_Will", 150, -1);
        AddShopEntry(items, "Item_Acc_Windrunner", 300, -1);
        equipShop.SetItems(items);
        EditorUtility.SetDirty(equipShop);
        updated++;
      }

      // 2. SuppliesShopData: Cân đối lại giá dược phẩm & Đá Cường Hóa (140g, tối đa 6/ngày)
      ShopData suppliesShop = AssetDatabase.LoadAssetAtPath<ShopData>($"{ShopFolder}/SuppliesShopData.asset");
      if (suppliesShop != null)
      {
        var items = new List<ShopItemEntry>();
        AddShopEntry(items, "Item_Potion_Health", 30, -1);
        AddShopEntry(items, "Item_Potion_Health_Large", 95, -1);
        AddShopEntry(items, "Item_Potion_Stamina_Elixir", 65, -1);
        AddShopEntry(items, "Item_Potion_Spirit_Nectar", 110, -1);
        AddShopEntry(items, "Item_Potion_Ironbark_Brew", 85, 8);
        AddShopEntry(items, "Item_Potion_Berserker", 120, 6);
        AddShopEntry(items, "Item_Stone_Upgrade", 140, 6);
        suppliesShop.SetItems(items);
        EditorUtility.SetDirty(suppliesShop);
        updated++;
      }

      return updated;
    }

    private static List<CraftingRecipe> ApplyCraftingRecipes()
    {
      if (!AssetDatabase.IsValidFolder(CraftingFolder))
      {
        AssetDatabase.CreateFolder("Assets/ScriptableObjects", "Crafting");
      }

      var recipes = new List<CraftingRecipe>
      {
        // --- BẬC 1: UNCOMMON / RARE (NGUYÊN LIỆU QUÁI THƯỜNG + ĐÁ) ---
        UpsertRecipe("recipe_acc_warrior_crest", "Warrior Crest Insignia",
          "Honored badge of Haven frontline champions. Bolsters maximum Health.",
          "Item_Acc_Warrior_Crest", 1, 150,
          ("Item_Mat_Warrior_Insignia", 4), ("Item_Stone_Upgrade", 2)),

        UpsertRecipe("recipe_sword_vanguard", "Vanguard Broadsword",
          "Forged for Haven's vanguard from dark steel arrowheads and fallen knight crests.",
          "Item_Sword_Vanguard", 1, 220,
          ("Item_Mat_Warrior_Insignia", 2), ("Item_Mat_Dark_Arrowhead", 3), ("Item_Stone_Upgrade", 2)),

        UpsertRecipe("recipe_sword_punk", "Barbed Punk Blade",
          "Jagged skirmisher blade tempered with shadowy arrowheads and hardened bones.",
          "Item_Sword_Punk", 1, 260,
          ("Item_Mat_Dark_Arrowhead", 5), ("Item_Mat_Bone_Fragment", 4), ("Item_Stone_Upgrade", 3)),

        UpsertRecipe("recipe_sword_bone", "Bone Greatsword",
          "Forged from dense monster skeletal fragments. Brutal heavy cleaving edge.",
          "Item_Sword_Bone", 1, 200,
          ("Item_Mat_Bone_Fragment", 6), ("Item_Mat_Warrior_Insignia", 2)),

        UpsertRecipe("recipe_armor_bone", "Bone Carapace",
          "Hardened skeletal armor reinforced with warrior crests. Sturdy physical defense.",
          "Item_Armor_Bone_Carapace", 1, 250,
          ("Item_Mat_Bone_Fragment", 6), ("Item_Mat_Warrior_Insignia", 2)),

        UpsertRecipe("recipe_acc_berserker", "Berserker Rage Ring",
          "Forged from hardened monster bones and glowing monster gems. Awakens lethal precision.",
          "Item_Acc_Berserker_Ring", 1, 280,
          ("Item_Mat_Bone_Fragment", 5), ("Item_Mat_Monster_Gem", 1), ("Item_Stone_Upgrade", 3)),

        UpsertRecipe("recipe_acc_bloodstone", "Bloodstone Choker",
          "Mystical choker inlaid with monster gem and arcane dust. Feasts on the lifeforce of foes.",
          "Item_Acc_Bloodstone_Choker", 1, 300,
          ("Item_Mat_Arcane_Dust", 3), ("Item_Mat_Monster_Gem", 1), ("Item_Stone_Upgrade", 3)),

        // --- BẬC 2: EPIC ---
        UpsertRecipe("recipe_sword_katsunesi", "Kitsune Katana",
          "Elegantly folded spiritual steel enchanted with arcane dust and ancient parchment.",
          "Item_Sword_Katsunesi", 1, 400,
          ("Item_Mat_Bone_Fragment", 4), ("Item_Mat_Arcane_Dust", 3), ("Item_Mat_Spell_Parchment", 1), ("Item_Stone_Upgrade", 3)),

        UpsertRecipe("recipe_sword_titan", "Titan Heavy Cleaver",
          "Colossal cleaver sealed with glacial runes and frontline crests.",
          "Item_Sword_Titan", 1, 500,
          ("Item_Mat_Ice_Rune", 2), ("Item_Mat_Warrior_Insignia", 3), ("Item_Stone_Upgrade", 4)),

        // --- BẬC 3: ĐỒ BOSS ICE GOLEM ---
        UpsertRecipe("recipe_sword_ice", "Frostfang Claymore",
          "Legendary blade infused with the glacial core of the Ice Golem. Chills targets to the bone.",
          "Item_Sword_Ice", 1, 600,
          ("Item_Mat_Ice_Core", 1), ("Item_Mat_Ice_Rune", 2), ("Item_Stone_Upgrade", 5)),

        UpsertRecipe("recipe_armor_frost", "Frost Guardian Armor",
          "Divine mail crafted from ancient ice runes and flawless crystal. Exceptional defense.",
          "Item_Armor_Frost_Guardian", 1, 650,
          ("Item_Mat_Ice_Core", 1), ("Item_Mat_Ice_Rune", 2), ("Item_Mat_Flawless_Crystal", 1)),

        UpsertRecipe("recipe_acc_frost_monarch", "Frost Monarch Signet",
          "Peerless ice signet that condenses frosty aura to amplify spirit gain.",
          "Item_Acc_Frost_Monarch", 1, 500,
          ("Item_Mat_Ice_Core", 1), ("Item_Mat_Ice_Rune", 2), ("Item_Mat_Monster_Gem", 2)),

        // --- BẬC 4: ĐỒ BOSS RED IGNIS (LEGENDARY) ---
        UpsertRecipe("recipe_acc_dragon_heart", "Crimson Dragon Heart",
          "Supreme draconic relic pulsating with the molten heart of Red Ignis.",
          "Item_Acc_Crimson_Dragon_Heart", 1, 850,
          ("Item_Mat_Fire_Core", 1), ("Item_Mat_Fire_Crest", 2), ("Item_Mat_Flawless_Crystal", 1)),

        UpsertRecipe("recipe_armor_crimson", "Crimson Dragon Scale",
          "Impenetrable battle armor forged from Red Ignis's blazing crests and true flame core.",
          "Item_Armor_Crimson_Scale", 1, 950,
          ("Item_Mat_Fire_Core", 1), ("Item_Mat_Fire_Crest", 2), ("Item_Mat_Flawless_Crystal", 2), ("Item_Mat_Boss_Gem", 1)),

        UpsertRecipe("recipe_sword_dragonic", "Draconic Flameblade",
          "Peerless greatsword forged with the blazing flame core of Red Ignis.",
          "Item_Sword_Dragonic", 1, 1200,
          ("Item_Mat_Fire_Core", 1), ("Item_Mat_Fire_Crest", 3), ("Item_Mat_Flawless_Crystal", 3), ("Item_Mat_Boss_Gem", 1)),

        // --- BẬC 5: ĐỒ BOSS DARKNESS IGNIS (LEGENDARY) ---
        UpsertRecipe("recipe_acc_void_eye", "Void Eye Pendant",
          "A relic from the abyssal cosmic eye that catastrophically magnifies critical strike impact.",
          "Item_Acc_Void_Eye_Pendant", 1, 850,
          ("Item_Mat_Void_Eye", 1), ("Item_Mat_Void_Essence", 3), ("Item_Mat_Boss_Gem", 1)),

        UpsertRecipe("recipe_armor_void", "Voidwalker Mantle",
          "Ethereal mantle woven from the abyssal void of Darkness Ignis.",
          "Item_Armor_Void_Shroud", 1, 1100,
          ("Item_Mat_Void_Eye", 1), ("Item_Mat_Void_Essence", 2), ("Item_Mat_Flawless_Crystal", 2), ("Item_Mat_Boss_Gem", 1)),

        UpsertRecipe("recipe_sword_excalibur", "Excalibur Sovereign",
          "The sovereign holy blade reforged using the Void Singularity Eye and Abyssal Essence.",
          "Item_Sword_Excalibur", 1, 1050,
          ("Item_Mat_Void_Eye", 1), ("Item_Mat_Void_Essence", 3), ("Item_Mat_Flawless_Crystal", 2), ("Item_Mat_Boss_Gem", 1))
      };

      recipes.RemoveAll(r => r == null);
      return recipes;
    }

    private static bool SyncBlacksmithCanvasPrefab(List<CraftingRecipe> recipes)
    {
      if (!File.Exists(BlacksmithCanvasPath)) return false;

      GameObject contents = PrefabUtility.LoadPrefabContents(BlacksmithCanvasPath);
      if (contents == null) return false;

      try
      {
        var controller = contents.GetComponent<BlacksmithUIController>();
        if (controller == null) return false;

        SerializedObject so = new SerializedObject(controller);
        SerializedProperty spRecipes = so.FindProperty("craftingRecipes");
        if (spRecipes != null)
        {
          spRecipes.ClearArray();
          for (int i = 0; i < recipes.Count; i++)
          {
            spRecipes.InsertArrayElementAtIndex(i);
            spRecipes.GetArrayElementAtIndex(i).objectReferenceValue = recipes[i];
          }
        }

        SerializedProperty spItems = so.FindProperty("itemDatabase");
        if (spItems != null)
        {
          var existing = new HashSet<ItemData>();
          for (int i = 0; i < spItems.arraySize; i++)
          {
            var it = spItems.GetArrayElementAtIndex(i).objectReferenceValue as ItemData;
            if (it != null) existing.Add(it);
          }

          string[] guids = AssetDatabase.FindAssets("t:ItemData", new[] { ItemsFolder });
          foreach (string g in guids)
          {
            var it = AssetDatabase.LoadAssetAtPath<ItemData>(AssetDatabase.GUIDToAssetPath(g));
            if (it != null && !existing.Contains(it))
            {
              int idx = spItems.arraySize;
              spItems.InsertArrayElementAtIndex(idx);
              spItems.GetArrayElementAtIndex(idx).objectReferenceValue = it;
              existing.Add(it);
            }
          }
        }

        so.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.SaveAsPrefabAsset(contents, BlacksmithCanvasPath);
        return true;
      }
      finally
      {
        PrefabUtility.UnloadPrefabContents(contents);
      }
    }

    private static int ConfigurePrefab(
      string prefabPath,
      GameObject worldPickup,
      GoldDropVisualConfig goldConfig,
      ItemData goldItem,
      float goldChance,
      int minGold,
      int maxGold,
      List<LootEntry> entries,
      List<ItemData> eliteGearFallback = null,
      float eliteFallbackChance = 0.25f,
      List<LootEntry> eliteBonusEntries = null,
      bool? forwardCone = null,
      float coneAngle = 360f,
      float minR = 0.8f,
      float maxR = 2.0f,
      bool filterByBoss = false,
      BossKind defaultBoss = BossKind.IceGolem)
    {
      if (!File.Exists(prefabPath))
      {
        Debug.LogWarning($"[LootAndEconomyBalanceEditor] Không tìm thấy Prefab: {prefabPath}");
        return 0;
      }

      GameObject contents = PrefabUtility.LoadPrefabContents(prefabPath);
      if (contents == null) return 0;

      try
      {
        LootDropper dropper = contents.GetComponent<LootDropper>() ?? contents.AddComponent<LootDropper>();
        dropper.SetPrefabs(worldPickup, goldConfig);
        dropper.ConfigureGold(goldItem, goldChance, minGold, maxGold);
        dropper.SetLootTable(entries);
        dropper.ConfigureBossFilter(filterByBoss, defaultBoss);

        if (eliteGearFallback != null)
        {
          dropper.ConfigureEliteGear(eliteGearFallback, eliteFallbackChance);
        }
        if (eliteBonusEntries != null)
        {
          dropper.ConfigureEliteBonusLoot(eliteBonusEntries);
        }
        if (forwardCone.HasValue)
        {
          dropper.ConfigureDropScatter(forwardCone.Value, coneAngle, minR, maxR);
        }

        PrefabUtility.SaveAsPrefabAsset(contents, prefabPath);
        return 1;
      }
      finally
      {
        PrefabUtility.UnloadPrefabContents(contents);
      }
    }

    private static void AddShopEntry(List<ShopItemEntry> list, string itemAssetName, int price, int stock)
    {
      ItemData item = LoadItem($"{itemAssetName}.asset");
      if (item != null)
      {
        list.Add(new ShopItemEntry(item, price, stock));
      }
    }

    private static CraftingRecipe UpsertRecipe(
      string recipeId,
      string recipeName,
      string desc,
      string resultItemName,
      int resultQty,
      int goldCost,
      params (string matName, int qty)[] materials)
    {
      string path = $"{CraftingFolder}/{recipeId}.asset";
      CraftingRecipe recipe = AssetDatabase.LoadAssetAtPath<CraftingRecipe>(path);
      bool isNew = recipe == null;
      if (isNew)
      {
        recipe = ScriptableObject.CreateInstance<CraftingRecipe>();
      }

      ItemData resultItem = LoadItem($"{resultItemName}.asset");
      if (resultItem == null) return null;

      var matCosts = new List<CraftingMaterialCost>();
      foreach (var (matName, qty) in materials)
      {
        ItemData mat = LoadItem($"{matName}.asset");
        if (mat != null)
        {
          matCosts.Add(new CraftingMaterialCost(mat, qty));
        }
      }

      recipe.Setup(recipeId, recipeName, desc, resultItem, resultQty, goldCost, matCosts);

      if (isNew)
      {
        AssetDatabase.CreateAsset(recipe, path);
      }
      else
      {
        EditorUtility.SetDirty(recipe);
      }

      return recipe;
    }

    private static LootEntry Entry(
      ItemData item,
      float chance,
      int minQty,
      int maxQty,
      int minFloor = 1,
      int maxFloor = 999,
      string exclusiveGroup = "",
      BossLootFilter boss = BossLootFilter.Any)
    {
      return new LootEntry
      {
        item = item,
        randomItemPool = new List<ItemData>(),
        dropChance = chance,
        minQuantity = minQty,
        maxQuantity = maxQty,
        minFloor = minFloor,
        maxFloor = maxFloor,
        exclusiveGroup = exclusiveGroup ?? "",
        bossFilter = boss
      };
    }

    private static LootEntry Pool(
      ItemData[] items,
      float chance,
      int minQty,
      int maxQty,
      int minFloor = 1,
      int maxFloor = 999,
      string exclusiveGroup = "",
      BossLootFilter boss = BossLootFilter.Any)
    {
      var poolList = new List<ItemData>();
      if (items != null)
      {
        foreach (var it in items)
        {
          if (it != null) poolList.Add(it);
        }
      }

      return new LootEntry
      {
        item = poolList.Count > 0 ? poolList[0] : null,
        randomItemPool = poolList,
        dropChance = chance,
        minQuantity = minQty,
        maxQuantity = maxQty,
        minFloor = minFloor,
        maxFloor = maxFloor,
        exclusiveGroup = exclusiveGroup ?? "",
        bossFilter = boss
      };
    }

    private static ItemData LoadItem(string fileName)
    {
      string fullPath = $"{ItemsFolder}/{fileName}";
      var item = AssetDatabase.LoadAssetAtPath<ItemData>(fullPath);
      if (item == null)
      {
        Debug.LogWarning($"[LootAndEconomyBalanceEditor] Không tìm thấy ItemData: {fullPath}");
      }
      return item;
    }
  }
}
#endif
