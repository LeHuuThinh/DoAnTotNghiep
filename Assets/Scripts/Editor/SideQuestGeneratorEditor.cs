#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TMPro;
using InfiniteLabyrinth.Interaction;
using InfiniteLabyrinth.Inventory;
using InfiniteLabyrinth.Quest;
using InfiniteLabyrinth.UI;

namespace InfiniteLabyrinth.Editor
{
  /// <summary>
  /// Công cụ Editor tạo & cân bằng bộ 16 Nhiệm Vụ Phụ cho đủ 3 Boss (IceGolem, RedIgnis, DarknessIgnis),
  /// phân bổ cho 7 NPC (gồm cả NPC ở xa Static NPC/MageFar) trong LandScene và đăng ký vào CoreSystems.
  /// </summary>
  public static class SideQuestGeneratorEditor
  {
    private const string QuestFolder = "Assets/Resources/Quests";
    private const string ItemFolder = "Assets/ScriptableObjects/Items";

    [MenuItem("Infinite Labyrinth/Quest/6. Generate 16 Side Quests & Assign to Village NPCs")]
    public static void GenerateAndAssignSideQuests()
    {
      EnsureQuestFolder();

      // Nạp ItemData tham chiếu
      var potSmall = LoadItem("Item_Potion_Health.asset");
      var potLarge = LoadItem("Item_Potion_Health_Large.asset");
      var potStamina = LoadItem("Item_Potion_Stamina_Elixir.asset");
      var potIronbark = LoadItem("Item_Potion_Ironbark_Brew.asset");
      var potSpirit = LoadItem("Item_Potion_Spirit_Nectar.asset");
      var potBerserker = LoadItem("Item_Potion_Berserker.asset");

      var stoneUpgrade = LoadItem("Item_Stone_Upgrade.asset");
      var flawlessCrystal = LoadItem("Item_Mat_Flawless_Crystal.asset");
      var bossGem = LoadItem("Item_Mat_Boss_Gem.asset");
      var matBone = LoadItem("Item_Mat_Bone_Fragment.asset");
      var matCrest = LoadItem("Item_Mat_Warrior_Insignia.asset");
      var matArrow = LoadItem("Item_Mat_Dark_Arrowhead.asset");
      var matDust = LoadItem("Item_Mat_Arcane_Dust.asset");
      var matMonsterGem = LoadItem("Item_Mat_Monster_Gem.asset");
      var matIceCore = LoadItem("Item_Mat_Ice_Core.asset");
      var matFireCrest = LoadItem("Item_Mat_Fire_Crest.asset");

      var swordNovice = LoadItem("Item_Sword_Novice.asset");
      var swordBone = LoadItem("Item_Sword_Bone.asset");
      var swordVanguard = LoadItem("Item_Sword_Vanguard.asset");
      var swordKatsunesi = LoadItem("Item_Sword_Katsunesi.asset");
      var swordDemonic = LoadItem("Item_Sword_Demonic.asset");
      var swordExcalibur = LoadItem("Item_Sword_Excalibur.asset");
      var swordDragonic = LoadItem("Item_Sword_Dragonic.asset");
      var swordArtifact = LoadItem("Item_Sword_Artifact.asset");
      var swordSunblade = LoadItem("Item_Sword_Sunblade.asset");

      var armorLeather = LoadItem("Item_Armor_Leather.asset");
      var armorIron = LoadItem("Item_Armor_Iron_Cuirass.asset");
      var armorFrost = LoadItem("Item_Armor_Frost_Guardian.asset");
      var armorCrimson = LoadItem("Item_Armor_Crimson_Scale.asset");
      var armorVoidShroud = LoadItem("Item_Armor_Void_Shroud.asset");

      var accQuartz = LoadItem("Item_Acc_Quartz_Pendant.asset");
      var accWarrior = LoadItem("Item_Acc_Warrior_Crest.asset");
      var accWindrunner = LoadItem("Item_Acc_Windrunner.asset");
      var accArcane = LoadItem("Item_Acc_Arcane_Ring.asset");
      var accFrostMonarch = LoadItem("Item_Acc_Frost_Monarch.asset");
      var accCrimsonHeart = LoadItem("Item_Acc_Crimson_Dragon_Heart.asset");
      var accVoidEye = LoadItem("Item_Acc_Void_Eye_Pendant.asset");

      var generatedQuests = new List<QuestData>();

      // =====================================================================
      // 1. CAPTAIN ROWAN (Knight (1)) — Chuỗi 3 nhiệm vụ Chiến Binh & Tinh Nhuệ
      // =====================================================================
      var sq01 = CreateSideQuest(
        "SideQuest_01_PerimeterSweep.asset",
        id: "side_01_perimeter_sweep",
        questName: "Clear the Bone Vanguard",
        desc: "Skeleton Warriors have been spotted near the upper halls. Defeat 6 Skeleton Warriors in the Labyrinth.",
        giver: "Captain Rowan",
        objType: QuestObjectiveType.KillEnemy,
        enemyType: QuestEnemyType.SkeletonWarrior,
        targetItem: null,
        consumeItem: false,
        targetAmount: 6,
        requireElite: false,
        requireNoHit: false,
        minDay: 1,
        prereq: null,
        gold: 120,
        exp: 60,
        rewards: new[] { R(potSmall, 2), R(swordNovice, 1) },
        offerLines: new[]
        {
          "Good timing, recruit. Our scouts report Skeleton Warriors marching through the first halls.",
          "Thin their ranks before they spill out near the portal. Bring down 6 Skeleton Warriors and I will outfit you properly."
        },
        inProgressLines: new[]
        {
          "Hold your guard up against those Skeleton Warriors. Defeat 6 of them and report back."
        },
        completedLines: new[]
        {
          "Clean swordwork! That ought to keep the vanguard in check. Take this blade and some potions."
        },
        turnedInLines: new[]
        {
          "Keep training out there. If you prove yourself further, I will have a deeper task for you."
        }
      );

      var sq02 = CreateSideQuest(
        "SideQuest_02_WarriorsCrests.asset",
        id: "side_02_warriors_crests",
        questName: "Proof of Valor",
        desc: "Collect 4 Warrior Crests dropped by fallen Skeleton Warriors and deliver them to Captain Rowan.",
        giver: "Captain Rowan",
        objType: QuestObjectiveType.CollectItem,
        enemyType: QuestEnemyType.SkeletonWarrior,
        targetItem: matCrest,
        consumeItem: true,
        targetAmount: 4,
        requireElite: false,
        requireNoHit: false,
        minDay: 1,
        prereq: sq01,
        gold: 220,
        exp: 100,
        rewards: new[] { R(armorIron, 1), R(accWarrior, 1) },
        offerLines: new[]
        {
          "You handled the frontline well, yet stronger knights still roam the ruins.",
          "Bring me 4 Warrior Crests from their fallen commanders so we can chart their legions."
        },
        inProgressLines: new[]
        {
          "I need 4 Warrior Crests. Skeleton Warriors carry them deep inside the Labyrinth."
        },
        completedLines: new[]
        {
          "Four crests intact! You fight like a true knight of Haven. Wear this iron cuirass with pride."
        },
        turnedInLines: new[]
        {
          "Return on Day 2—rumor says gilded Elite monsters have begun stirring on Floor 2."
        }
      );

      var sq03 = CreateSideQuest(
        "SideQuest_03_ElitePurge.asset",
        id: "side_03_elite_purge",
        questName: "Slay the Golden Champions",
        desc: "Starting from Floor 2, golden Elite skeletons prowl the halls. Slay 3 Elite Skeletons.",
        giver: "Captain Rowan",
        objType: QuestObjectiveType.KillEnemy,
        enemyType: QuestEnemyType.AnySkeleton,
        targetItem: null,
        consumeItem: false,
        targetAmount: 3,
        requireElite: true,
        requireNoHit: false,
        minDay: 2,
        prereq: sq02,
        gold: 500,
        exp: 240,
        rewards: new[] { R(swordVanguard, 1), R(stoneUpgrade, 3) },
        offerLines: new[]
        {
          "A grim report just arrived: gilded Elite monsters are spawning from Floor 2 onward.",
          "They hit harder and refuse to stagger easily. Hunt down 3 Elite Skeletons for the guard."
        },
        inProgressLines: new[]
        {
          "Remember: Elite monsters glow in golden aura starting at Floor 2. Watch their Poise before committing."
        },
        completedLines: new[]
        {
          "Three Elite champions felled! Take this Vanguard Broadsword and upgrade stones to forge it further."
        },
        turnedInLines: new[]
        {
          "Haven owes you a great debt, warrior."
        }
      );

      // =====================================================================
      // 2. RANGER LYRA (Ranger) — Chuỗi 3 nhiệm vụ Cung Thủ & Thám Hiểm Tầng
      // =====================================================================
      var sq04 = CreateSideQuest(
        "SideQuest_04_SilenceTheBows.asset",
        id: "side_04_silence_the_bows",
        questName: "Silence the Skeleton Archers",
        desc: "Skeleton Rogues ambush adventurers from dark corridors. Defeat 5 Skeleton Rogues.",
        giver: "Ranger Lyra",
        objType: QuestObjectiveType.KillEnemy,
        enemyType: QuestEnemyType.SkeletonRogue,
        targetItem: null,
        consumeItem: false,
        targetAmount: 5,
        requireElite: false,
        requireNoHit: false,
        minDay: 1,
        prereq: null,
        gold: 140,
        exp: 70,
        rewards: new[] { R(potStamina, 2), R(armorLeather, 1) },
        offerLines: new[]
        {
          "Watch the shadows up on the balconies—Skeleton Rogues love to kite from afar.",
          "Eliminate 5 Skeleton Rogues so our scouts can move safely."
        },
        inProgressLines: new[]
        {
          "Close the distance with a roll when Skeleton Rogues pull back. 5 of them should clear the lane."
        },
        completedLines: new[]
        {
          "Sharp reflexes! Here is some light explorer gear and stamina elixirs for the road."
        },
        turnedInLines: new[]
        {
          "Come back tomorrow—I want to inspect the arrowheads they have been firing."
        }
      );

      var sq05 = CreateSideQuest(
        "SideQuest_05_DarkArrowheads.asset",
        id: "side_05_dark_arrowheads",
        questName: "Fletching from the Abyss",
        desc: "Gather 5 Dark Arrowheads from Skeleton Rogues and bring them to Ranger Lyra.",
        giver: "Ranger Lyra",
        objType: QuestObjectiveType.CollectItem,
        enemyType: QuestEnemyType.SkeletonRogue,
        targetItem: matArrow,
        consumeItem: true,
        targetAmount: 5,
        requireElite: false,
        requireNoHit: false,
        minDay: 2,
        prereq: sq04,
        gold: 240,
        exp: 110,
        rewards: new[] { R(accWindrunner, 1), R(potLarge, 2) },
        offerLines: new[]
        {
          "Those arrows they shoot aren't ordinary iron—they carry dark Labyrinth steel.",
          "Collect 5 Dark Arrowheads for me so I can study how they pierce armor."
        },
        inProgressLines: new[]
        {
          "Still looking for 5 Dark Arrowheads. Check crates and fallen Skeleton Rogues."
        },
        completedLines: new[]
        {
          "Fascinating craftsmanship... Take this Windrunner Band to keep you swift on your feet."
        },
        turnedInLines: new[]
        {
          "The deeper floors still hold uncharted rooms waiting for someone fast enough."
        }
      );

      var sq06 = CreateSideQuest(
        "SideQuest_06_DepthsExplorer.asset",
        id: "side_06_depths_explorer",
        questName: "Chart the Third Depth",
        desc: "Descend through the Victory Portals until you reach Floor 3 of the Labyrinth.",
        giver: "Ranger Lyra",
        objType: QuestObjectiveType.ReachFloor,
        enemyType: QuestEnemyType.AnySkeleton,
        targetItem: null,
        consumeItem: false,
        targetAmount: 3,
        requireElite: false,
        requireNoHit: false,
        minDay: 2,
        prereq: sq05,
        gold: 400,
        exp: 190,
        rewards: new[] { R(swordKatsunesi, 1), R(stoneUpgrade, 2) },
        offerLines: new[]
        {
          "Very few villagers have ever survived past the second guardian.",
          "Push onward through the Labyrinth portals and reach Floor 3. Prove the path is still open!"
        },
        inProgressLines: new[]
        {
          "Once you defeat a floor Boss, choose to descend deeper at the Victory Portal until Floor 3."
        },
        completedLines: new[]
        {
          "You made it all the way to the third depth! Take this Kitsune Spirit Katana I salvaged long ago."
        },
        turnedInLines: new[]
        {
          "Safe hunting, pathfinder."
        }
      );

      // =====================================================================
      // 3. ARCHMAGE ALDRIN (Mage) — Chuỗi 3 nhiệm vụ Phép Thuật & ICE GOLEM NO-HIT
      // =====================================================================
      var sq07 = CreateSideQuest(
        "SideQuest_07_ArcaneSuppression.asset",
        id: "side_07_arcane_suppression",
        questName: "Shatter the Bone Casters",
        desc: "Skeleton Mages warp the Labyrinth's mana with fiery ground runes. Defeat 4 Skeleton Mages.",
        giver: "Archmage Aldrin",
        objType: QuestObjectiveType.KillEnemy,
        enemyType: QuestEnemyType.SkeletonMage,
        targetItem: null,
        consumeItem: false,
        targetAmount: 4,
        requireElite: false,
        requireNoHit: false,
        minDay: 1,
        prereq: null,
        gold: 180,
        exp: 90,
        rewards: new[] { R(potSpirit, 2), R(accArcane, 1) },
        offerLines: new[]
        {
          "Can you feel that tremor in the ether? Undead mages are channeling unstable sigils below.",
          "Defeat 4 Skeleton Mages before their wards destabilize Haven's portal."
        },
        inProgressLines: new[]
        {
          "Wait for their staff glow to finish charging, dodge the rune circle, and strike! 4 Mages remain."
        },
        completedLines: new[]
        {
          "The mana currents are calmer already. Accept this Arcane Conduit Ring and Spirit Nectar."
        },
        turnedInLines: new[]
        {
          "Return on Day 2—I will need raw Arcane Dust to divine the Frost Titan's weakness."
        }
      );

      var sq08 = CreateSideQuest(
        "SideQuest_08_FrozenRelics.asset",
        id: "side_08_frozen_relics",
        questName: "Whispers of Eternal Frost",
        desc: "Bring 4 Arcane Dust to Archmage Aldrin to forge frost-resistant wards.",
        giver: "Archmage Aldrin",
        objType: QuestObjectiveType.CollectItem,
        enemyType: QuestEnemyType.SkeletonMage,
        targetItem: matDust,
        consumeItem: true,
        targetAmount: 4,
        requireElite: false,
        requireNoHit: false,
        minDay: 2,
        prereq: sq07,
        gold: 320,
        exp: 150,
        rewards: new[] { R(armorFrost, 1) },
        offerLines: new[]
        {
          "Three Sanctum Guardians now terrorize the Boss Sanctums—Ice Golem, Red Ignis, and Darkness Ignis.",
          "Gather 4 Arcane Dust for me and I will gift you enchanted Frostborne Platemail to endure their frost and spells."
        },
        inProgressLines: new[]
        {
          "Arcane Dust drops from Skeleton Mages and treasure chests. Bring me 4 samples."
        },
        completedLines: new[]
        {
          "Magnificent purity! Take this Frostborne Platemail—and return on Day 3 if you dare face the Frost Titan's trial."
        },
        turnedInLines: new[]
        {
          "Come speak to me on Day 3 if you dare face a legend's test."
        }
      );

      var sq09 = CreateSideQuest(
        "SideQuest_09_UntouchedByFrost.asset",
        id: "side_09_untouched_by_frost",
        questName: "Trial: Untouched by Frost",
        desc: "[HARD] Enter the Boss Arena and defeat Ice Golem WITHOUT taking any HP damage during the fight!",
        giver: "Archmage Aldrin",
        objType: QuestObjectiveType.KillEnemy,
        enemyType: QuestEnemyType.IceGolem,
        targetItem: null,
        consumeItem: false,
        targetAmount: 1,
        requireElite: false,
        requireNoHit: true,
        minDay: 3,
        prereq: sq08,
        gold: 850,
        exp: 420,
        rewards: new[] { R(swordExcalibur, 1), R(accFrostMonarch, 1), R(matIceCore, 1) },
        offerLines: new[]
        {
          "Only once in a century does a blade like Excalibur Sovereign recognize a mortal.",
          "Defeat the Ice Golem inside its Boss Arena WITHOUT taking a single point of damage. Parry or dodge everything—and the Legendary blade is yours!"
        },
        inProgressLines: new[]
        {
          "Remember: once you cross the Boss Gate fog, you cannot lose even 1 HP until Ice Golem falls. Clean parries still count!"
        },
        completedLines: new[]
        {
          "Unbelievable... Not a single scratch against the Frost Titan! Excalibur Sovereign bows to its true master!"
        },
        turnedInLines: new[]
        {
          "Wield Excalibur Sovereign with honor, hero of Haven."
        }
      );

      // =====================================================================
      // 4. SCHOLAR VAEL (Mage (1)) — Chuỗi 2 nhiệm vụ Sưu Tầm Cổ Vật & Đá Quý
      // =====================================================================
      var sq10 = CreateSideQuest(
        "SideQuest_10_BoneCollection.asset",
        id: "side_10_bone_collection",
        questName: "Relics of the Fallen",
        desc: "Collect 6 Bone Fragments from Skeletons and bring them to Scholar Vael.",
        giver: "Scholar Vael",
        objType: QuestObjectiveType.CollectItem,
        enemyType: QuestEnemyType.AnySkeleton,
        targetItem: matBone,
        consumeItem: true,
        targetAmount: 6,
        requireElite: false,
        requireNoHit: false,
        minDay: 1,
        prereq: null,
        gold: 100,
        exp: 55,
        rewards: new[] { R(potSmall, 2), R(accQuartz, 1) },
        offerLines: new[]
        {
          "Greetings, traveler! I am cataloging what curse binds the skeletons of the Labyrinth.",
          "Could you bring me 6 Bone Fragments? Any skeleton you defeat should leave some behind."
        },
        inProgressLines: new[]
        {
          "I just need 6 Bone Fragments for my runes. No rush—stay alive down there."
        },
        completedLines: new[]
        {
          "Splendid! Look at the faint scorch marks on these bones... Here is a Quartz Pendant for your trouble."
        },
        turnedInLines: new[]
        {
          "Visit me again on Day 2 when you've gathered rarer Monster Gems!"
        }
      );

      var sq11 = CreateSideQuest(
        "SideQuest_11_CrystallineResonance.asset",
        id: "side_11_crystalline_resonance",
        questName: "Heart of the Monsters",
        desc: "Collect 3 Monster Gems from Dungeon chests or Elite monsters for Scholar Vael.",
        giver: "Scholar Vael",
        objType: QuestObjectiveType.CollectItem,
        enemyType: QuestEnemyType.AnySkeleton,
        targetItem: matMonsterGem,
        consumeItem: true,
        targetAmount: 3,
        requireElite: false,
        requireNoHit: false,
        minDay: 2,
        prereq: sq10,
        gold: 350,
        exp: 160,
        rewards: new[] { R(flawlessCrystal, 1), R(stoneUpgrade, 2) },
        offerLines: new[]
        {
          "My research led to an astonishing discovery: Monster Gems crystallize directly from Labyrinth malice!",
          "Bring me 3 Monster Gems and I will trade you a Flawless Crystal and Enhancement Stones for the Blacksmith."
        },
        inProgressLines: new[]
        {
          "Treasure rooms and tough monsters often carry Monster Gems. Three will complete my study."
        },
        completedLines: new[]
        {
          "Marvelous resonance! Take this Flawless Crystal to Master Blacksmith—it will empower your finest gear."
        },
        turnedInLines: new[]
        {
          "Knowledge and steel together shall conquer the Labyrinth."
        }
      );

      // =====================================================================
      // 5. SCOUT GARETH (Rogue_Hooded) — Chuỗi 2 nhiệm vụ Diệt Minion & Săn Red Ignis
      // =====================================================================
      var sq12 = CreateSideQuest(
        "SideQuest_12_SwarmControl.asset",
        id: "side_12_swarm_control",
        questName: "Thin the Horde",
        desc: "Skeleton Minions swarm in packs through the ruins. Defeat 8 Skeleton Minions.",
        giver: "Scout Gareth",
        objType: QuestObjectiveType.KillEnemy,
        enemyType: QuestEnemyType.SkeletonMinion,
        targetItem: null,
        consumeItem: false,
        targetAmount: 8,
        requireElite: false,
        requireNoHit: false,
        minDay: 1,
        prereq: null,
        gold: 130,
        exp: 65,
        rewards: new[] { R(potIronbark, 2), R(swordBone, 1) },
        offerLines: new[]
        {
          "Hey there! Those scrappy Skeleton Minions aren't strong alone, yet they flank like wolves.",
          "Cut down 8 Skeleton Minions and I will hook you up with a solid Bonecleaver Blade."
        },
        inProgressLines: new[]
        {
          "Keep an eye out for flankers while fighting Skeleton Minions—8 kills and we're good."
        },
        completedLines: new[]
        {
          "Nice cleanup! Enjoy the Bonecleaver Blade and Ironbark Brews. Come back tomorrow for a real bounty."
        },
        turnedInLines: new[]
        {
          "Check back on Day 2—I spotted a crimson swordsman prowling the Boss Sanctum."
        }
      );

      var sq13 = CreateSideQuest(
        "SideQuest_13_LabyrinthBreaker.asset",
        id: "side_13_labyrinth_breaker",
        questName: "Fall of the Crimson Knight",
        desc: "Enter the Boss Sanctum and defeat the blazing swordsman Red Ignis.",
        giver: "Scout Gareth",
        objType: QuestObjectiveType.KillEnemy,
        enemyType: QuestEnemyType.RedIgnis,
        targetItem: null,
        consumeItem: false,
        targetAmount: 1,
        requireElite: false,
        requireNoHit: false,
        minDay: 2,
        prereq: sq12,
        gold: 450,
        exp: 220,
        rewards: new[] { R(swordDemonic, 1), R(potBerserker, 2), R(matFireCrest, 1) },
        offerLines: new[]
        {
          "That crimson swordsman, Red Ignis, is ruthless—he charges straight through cautious dodges and ignites his blade at half health!",
          "Take him down once and I'll hand over a Nether Demonic Blade from my secret stash."
        },
        inProgressLines: new[]
        {
          "Don't panic-roll away from Red Ignis—he punishes healing and retreat. Strike when his combo ends!"
        },
        completedLines: new[]
        {
          "You actually bested Red Ignis?! Here's your Nether Demonic Blade—you earned every ounce of it!"
        },
        turnedInLines: new[]
        {
          "Word spreads fast in Haven. Even Shadow Wren has taken notice of you."
        }
      );

      // =====================================================================
      // 6. SHADOW WREN (Rogue (1)) — Chuỗi 2 nhiệm vụ Cao Cấp & RED IGNIS NO-HIT (LEGENDARY)
      // =====================================================================
      var sq14 = CreateSideQuest(
        "SideQuest_14_SovereignDescent.asset",
        id: "side_14_sovereign_descent",
        questName: "Conqueror of the Deep",
        desc: "[HARD] Clear Floor 4 of the Labyrinth by defeating whichever Sanctum Guardian (Ice Golem, Red Ignis, or Darkness Ignis) rules Floor 4.",
        giver: "Shadow Wren",
        objType: QuestObjectiveType.ClearFloor,
        enemyType: QuestEnemyType.AnyBoss,
        targetItem: null,
        consumeItem: false,
        targetAmount: 4,
        requireElite: false,
        requireNoHit: false,
        minDay: 2,
        prereq: null,
        gold: 600,
        exp: 300,
        rewards: new[] { R(armorCrimson, 1), R(swordSunblade, 1), R(bossGem, 2) },
        offerLines: new[]
        {
          "So you think you're ready for the deep floors? Down on Floor 4, Ice Golem, Red Ignis, and Darkness Ignis strike with devastating fury.",
          "Conquer Floor 4 by slaying its Boss, and I will reward you with Legendary Crimson Dragon Scale and Radiant Sunblade."
        },
        inProgressLines: new[]
        {
          "Keep descending via the Victory Portal after each Boss until you clear Floor 4."
        },
        completedLines: new[]
        {
          "Impressive. Floor 4 lies broken beneath your boots. Take Crimson Dragon Scale and Radiant Sunblade—prepare for my final duel!"
        },
        turnedInLines: new[]
        {
          "Return on Day 3 if you want to prove absolute perfection against Red Ignis."
        }
      );

      var sq15 = CreateSideQuest(
        "SideQuest_15_FlawlessDuel.asset",
        id: "side_15_flawless_duel",
        questName: "Trial: Perfection in Flames",
        desc: "[EXTREME] Defeat Red Ignis in the Boss Arena WITHOUT taking any HP damage!",
        giver: "Shadow Wren",
        objType: QuestObjectiveType.KillEnemy,
        enemyType: QuestEnemyType.RedIgnis,
        targetItem: null,
        consumeItem: false,
        targetAmount: 1,
        requireElite: false,
        requireNoHit: true,
        minDay: 3,
        prereq: sq14,
        gold: 1000,
        exp: 500,
        rewards: new[] { R(swordDragonic, 1), R(accCrimsonHeart, 1), R(bossGem, 2) },
        offerLines: new[]
        {
          "You've survived the depths, yet true mastery means dancing through flames untouched.",
          "Step into Red Ignis's arena and defeat him WITHOUT losing a single point of HP. Succeed, and Dragonfire Apocalypse is yours!"
        },
        inProgressLines: new[]
        {
          "Time your parries and rolls inside Red Ignis's arena. Zero HP lost until he falls!"
        },
        completedLines: new[]
        {
          "Flawless... Not even his Phase 2 flame blade could touch you. Dragonfire Apocalypse and the Crimson Dragon Heart belong to you!"
        },
        turnedInLines: new[]
        {
          "Have you heard whispers of an exiled Void Hermit far outside Haven? Seek Malakor beyond the outskirts if you crave one final abyssal trial."
        }
      );

      // =====================================================================
      // 7. VOID HERMIT MALAKOR (Static NPC/MageFar) — THỬ THÁCH DARKNESS IGNIS NO-HIT (VOID LEGENDARY SET)
      // =====================================================================
      var sq16 = CreateSideQuest(
        "SideQuest_16_EclipseOfTheVoid.asset",
        id: "side_16_eclipse_of_the_void",
        questName: "Trial: Eclipse of the Void",
        desc: "[EXTREME] Defeat Darkness Ignis in the Boss Arena WITHOUT taking any HP damage!",
        giver: "Void Hermit Malakor",
        objType: QuestObjectiveType.KillEnemy,
        enemyType: QuestEnemyType.DarknessIgnis,
        targetItem: null,
        consumeItem: false,
        targetAmount: 1,
        requireElite: false,
        requireNoHit: true,
        minDay: 1,
        prereq: null,
        gold: 1500,
        exp: 800,
        rewards: new[] { R(swordArtifact, 1), R(armorVoidShroud, 1), R(accVoidEye, 1) },
        offerLines: new[]
        {
          "Few souls ever wander this far beyond Haven's walls... You carry the scent of Labyrinth ash upon your blade.",
          "Within the Boss Sanctum walks my darkest omen: Darkness Ignis, sovereign of voidflame slashes and teleporting phantoms.",
          "Best Darkness Ignis in single combat WITHOUT losing a single point of HP, and I shall bestow the Void's forbidden treasures upon you!"
        },
        inProgressLines: new[]
        {
          "Beware Darkness Ignis's phase-two void waves and blinking strikes. Not a single scratch—return only when the eclipse is shattered!"
        },
        completedLines: new[]
        {
          "Impossible... You stood before Darkness Ignis untouched by the Abyss itself! Claim Ancient Artifact Blade, Voidwalker Mantle, and Void Eye Pendant!"
        },
        turnedInLines: new[]
        {
          "The Void itself remembers your blade, champion. Even Darkness Ignis bows to your precision."
        }
      );

      generatedQuests.AddRange(new[]
      {
        sq01, sq02, sq03,
        sq04, sq05, sq06,
        sq07, sq08, sq09,
        sq10, sq11,
        sq12, sq13,
        sq14, sq15,
        sq16
      });

      AssetDatabase.SaveAssets();

      // Phân bổ vào 7 NPC trong LandScene ("Static NPC")
      AssignQuestsToSceneNpc("Static NPC/Knight (1)", "Captain Rowan", null, sq01, sq02, sq03);
      AssignQuestsToSceneNpc("Static NPC/Ranger", "Ranger Lyra", null, sq04, sq05, sq06);
      AssignQuestsToSceneNpc("Static NPC/Mage", "Archmage Aldrin", null, sq07, sq08, sq09);
      AssignQuestsToSceneNpc("Static NPC/Mage (1)", "Scholar Vael", null, sq10, sq11);
      AssignQuestsToSceneNpc("Static NPC/Rogue_Hooded", "Scout Gareth", null, sq12, sq13);
      AssignQuestsToSceneNpc("Static NPC/Rogue (1)", "Shadow Wren", null, sq14, sq15);
      AssignQuestsToSceneNpc(
        "Static NPC/MageFar",
        "Void Hermit Malakor",
        new[] { "The void gazes back into Haven... Walk lightly when shadows gather." },
        sq16
      );

      // Đăng ký toàn bộ Quest vào CoreSystems.prefab -> QuestManager.allQuests để bản build tra cứu được 100%
      RegisterAllQuestsInCoreSystems(generatedQuests);

      EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
      EditorSceneManager.SaveOpenScenes();
      AssetDatabase.SaveAssets();

      Debug.Log($"<color=green>[SideQuestGenerator]</color> ✅ Đã tạo & cập nhật {generatedQuests.Count} nhiệm vụ phụ (gồm đủ 3 Boss & quest khó cho MageFar) và phân bổ cho 7 NPC tại LandScene!");
    }

    private static void EnsureQuestFolder()
    {
      if (!AssetDatabase.IsValidFolder("Assets/Resources"))
        AssetDatabase.CreateFolder("Assets", "Resources");
      if (!AssetDatabase.IsValidFolder(QuestFolder))
        AssetDatabase.CreateFolder("Assets/Resources", "Quests");
    }

    private static ItemData LoadItem(string fileName)
    {
      var item = AssetDatabase.LoadAssetAtPath<ItemData>($"{ItemFolder}/{fileName}");
      if (item == null)
      {
        Debug.LogWarning($"[SideQuestGenerator] Không tìm thấy item: {ItemFolder}/{fileName}");
      }
      return item;
    }

    private static QuestItemReward R(ItemData item, int qty)
    {
      return new QuestItemReward { item = item, quantity = Mathf.Max(1, qty) };
    }

    private static QuestData CreateSideQuest(
      string fileName,
      string id,
      string questName,
      string desc,
      string giver,
      QuestObjectiveType objType,
      QuestEnemyType enemyType,
      ItemData targetItem,
      bool consumeItem,
      int targetAmount,
      bool requireElite,
      bool requireNoHit,
      int minDay,
      QuestData prereq,
      int gold,
      int exp,
      QuestItemReward[] rewards,
      string[] offerLines,
      string[] inProgressLines,
      string[] completedLines,
      string[] turnedInLines)
    {
      string path = $"{QuestFolder}/{fileName}";
      QuestData quest = AssetDatabase.LoadAssetAtPath<QuestData>(path);
      if (quest == null)
      {
        quest = ScriptableObject.CreateInstance<QuestData>();
        AssetDatabase.CreateAsset(quest, path);
      }

      SerializedObject so = new SerializedObject(quest);
      so.FindProperty("questId").stringValue = id;
      so.FindProperty("questName").stringValue = questName;
      so.FindProperty("description").stringValue = desc;
      so.FindProperty("questGiverName").stringValue = giver;
      so.FindProperty("isMainQuest").boolValue = false;
      so.FindProperty("objectiveType").enumValueIndex = (int)objType;
      so.FindProperty("targetEnemyType").enumValueIndex = (int)enemyType;
      so.FindProperty("targetItem").objectReferenceValue = targetItem;
      so.FindProperty("consumeItemOnTurnIn").boolValue = consumeItem;
      so.FindProperty("targetLocationId").stringValue = "";
      so.FindProperty("targetAmount").intValue = Mathf.Max(1, targetAmount);
      so.FindProperty("requireEliteKill").boolValue = requireElite;
      so.FindProperty("requireNoDamageTaken").boolValue = requireNoHit;
      so.FindProperty("minRequiredDay").intValue = Mathf.Max(1, minDay);
      so.FindProperty("maxAvailableDay").intValue = 0;
      so.FindProperty("requiredCompletedQuest").objectReferenceValue = prereq;
      so.FindProperty("isRepeatable").boolValue = false;
      so.FindProperty("autoCompleteOnObjectivesMet").boolValue = false;
      so.FindProperty("nextAutoQuest").objectReferenceValue = null;
      so.FindProperty("isEndlessFloorQuest").boolValue = false;
      so.FindProperty("goldReward").intValue = Mathf.Max(0, gold);
      so.FindProperty("expReward").intValue = Mathf.Max(0, exp);

      var rewardsProp = so.FindProperty("itemRewards");
      rewardsProp.ClearArray();
      if (rewards != null)
      {
        int idx = 0;
        for (int i = 0; i < rewards.Length; i++)
        {
          if (rewards[i] == null || rewards[i].item == null) continue;
          rewardsProp.InsertArrayElementAtIndex(idx);
          var elem = rewardsProp.GetArrayElementAtIndex(idx);
          elem.FindPropertyRelative("item").objectReferenceValue = rewards[i].item;
          elem.FindPropertyRelative("quantity").intValue = rewards[i].quantity;
          idx++;
        }
      }

      WriteStringList(so.FindProperty("offerDialogueLines"), offerLines);
      WriteStringList(so.FindProperty("inProgressDialogueLines"), inProgressLines);
      WriteStringList(so.FindProperty("completedDialogueLines"), completedLines);
      WriteStringList(so.FindProperty("turnedInDialogueLines"), turnedInLines);

      so.ApplyModifiedPropertiesWithoutUndo();
      EditorUtility.SetDirty(quest);
      return quest;
    }

    private static void WriteStringList(SerializedProperty prop, string[] lines)
    {
      prop.ClearArray();
      if (lines == null) return;
      for (int i = 0; i < lines.Length; i++)
      {
        prop.InsertArrayElementAtIndex(i);
        prop.GetArrayElementAtIndex(i).stringValue = lines[i];
      }
    }

    private static void AssignQuestsToSceneNpc(string hierarchyPath, string displayName, string[] idleLines, params QuestData[] quests)
    {
      GameObject npcObj = GameObject.Find(hierarchyPath);
      if (npcObj == null)
      {
        Debug.LogWarning($"[SideQuestGenerator] Không tìm thấy NPC '{hierarchyPath}' trong Scene đang mở!");
        return;
      }

      var giver = npcObj.GetComponent<QuestGiverInteractable>();
      if (giver == null) giver = Undo.AddComponent<QuestGiverInteractable>(npcObj);

      SerializedObject so = new SerializedObject(giver);
      so.FindProperty("targetName").stringValue = displayName;
      var qProp = so.FindProperty("quests");
      qProp.ClearArray();
      for (int i = 0; i < quests.Length; i++)
      {
        if (quests[i] == null) continue;
        qProp.InsertArrayElementAtIndex(i);
        qProp.GetArrayElementAtIndex(i).objectReferenceValue = quests[i];
      }
      if (idleLines != null && idleLines.Length > 0)
      {
        WriteStringList(so.FindProperty("idleDialogueLines"), idleLines);
      }
      so.ApplyModifiedPropertiesWithoutUndo();
      EditorUtility.SetDirty(giver);

      // Bảo đảm NPC mới (VD: MageFar) có đầy đủ NpcHeadUI + gradient + icon 136x136
      var headUI = npcObj.GetComponentInChildren<NpcHeadUI>(true);
      if (headUI == null)
      {
        GameObject headPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/RPG/NpcHeadUI.prefab");
        if (headPrefab != null)
        {
          GameObject headObj = (GameObject)PrefabUtility.InstantiatePrefab(headPrefab, npcObj.transform);
          headObj.name = "NpcHeadUI";
          headObj.transform.localPosition = new Vector3(0f, 2.25f, 0f);
          headObj.transform.localRotation = Quaternion.identity;
          headUI = headObj.GetComponent<NpcHeadUI>();
        }
      }

      if (headUI != null)
      {
        Sprite questSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI RPG/Icon/Map/quest.png");
        Sprite questDoneSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI RPG/Icon/Map/questcompleted.png");
        TMP_ColorGradient defaultGradient = AssetDatabase.LoadAssetAtPath<TMP_ColorGradient>("Assets/Resources/Color Gradient Presets/TxtGra_Default.asset");

        SerializedObject soHead = new SerializedObject(headUI);
        soHead.FindProperty("iconMode").enumValueIndex = (int)NpcHeadIconMode.QuestState;
        soHead.FindProperty("npcDisplayName").stringValue = displayName;
        if (questSprite != null) soHead.FindProperty("questAvailableSprite").objectReferenceValue = questSprite;
        if (questDoneSprite != null) soHead.FindProperty("questCompletedSprite").objectReferenceValue = questDoneSprite;
        soHead.FindProperty("questGiver").objectReferenceValue = giver;
        soHead.ApplyModifiedPropertiesWithoutUndo();

        Transform nameTr = headUI.transform.Find("NameText");
        if (nameTr != null)
        {
          var tmp = nameTr.GetComponent<TextMeshProUGUI>();
          if (tmp != null && defaultGradient != null)
          {
            tmp.color = Color.white;
            tmp.enableVertexGradient = true;
            tmp.colorGradientPreset = defaultGradient;
            EditorUtility.SetDirty(tmp);
          }
        }

        Transform iconTr = headUI.transform.Find("Icon");
        if (iconTr != null && iconTr is RectTransform iconRect)
        {
          iconRect.sizeDelta = new Vector2(136f, 136f);
          iconRect.anchoredPosition = new Vector2(0f, 76f);
          EditorUtility.SetDirty(iconRect);
        }

        headUI.RefreshDisplay();
        EditorUtility.SetDirty(headUI);
      }
    }

    private static void RegisterAllQuestsInCoreSystems(List<QuestData> sideQuests)
    {
      const string corePrefabPath = "Assets/Prefabs/Core/CoreSystems.prefab";
      GameObject coreRoot = PrefabUtility.LoadPrefabContents(corePrefabPath);
      if (coreRoot == null) return;

      try
      {
        var qm = coreRoot.GetComponentInChildren<QuestManager>(true);
        if (qm == null) return;

        var all = new List<QuestData>();
        var m1 = AssetDatabase.LoadAssetAtPath<QuestData>($"{QuestFolder}/MainQuest_01_WoodenSword.asset");
        var m2 = AssetDatabase.LoadAssetAtPath<QuestData>($"{QuestFolder}/MainQuest_02_EnterVillage.asset");
        var m3 = AssetDatabase.LoadAssetAtPath<QuestData>($"{QuestFolder}/MainQuest_03_ConquerLabyrinth.asset");
        if (m1 != null) all.Add(m1);
        if (m2 != null) all.Add(m2);
        if (m3 != null) all.Add(m3);
        all.AddRange(sideQuests);

        SerializedObject so = new SerializedObject(qm);
        var listProp = so.FindProperty("allQuests");
        listProp.ClearArray();
        for (int i = 0; i < all.Count; i++)
        {
          listProp.InsertArrayElementAtIndex(i);
          listProp.GetArrayElementAtIndex(i).objectReferenceValue = all[i];
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(qm);

        PrefabUtility.SaveAsPrefabAsset(coreRoot, corePrefabPath);
      }
      finally
      {
        PrefabUtility.UnloadPrefabContents(coreRoot);
      }
    }
  }
}
#endif
