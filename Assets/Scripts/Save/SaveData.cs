using System;
using System.Collections.Generic;
using UnityEngine;
using InfiniteLabyrinth.Inventory;

namespace InfiniteLabyrinth.Save
{
  /// <summary>
  /// Đại diện cho 1 trang bị được lưu trữ trong file Save
  /// </summary>
  [Serializable]
  public class SavedItemEntry
  {
    public string itemId = "";
    public int upgradeLevel = 0;
    public EquipmentAffixData affixData = null;

    public SavedItemEntry() { }

    public SavedItemEntry(string id, int upgrade, EquipmentAffixData affix)
    {
      itemId = id;
      upgradeLevel = upgrade;
      affixData = affix;
    }
  }

  /// <summary>
  /// Đại diện cho 1 ô đồ trong túi đồ được lưu trữ
  /// </summary>
  [Serializable]
  public class SavedSlotEntry
  {
    public int slotIndex = 0;
    public string itemId = "";
    public int quantity = 0;
    public int upgradeLevel = 0;
    public EquipmentAffixData affixData = null;

    public SavedSlotEntry() { }

    public SavedSlotEntry(int index, string id, int count, int upgrade, EquipmentAffixData affix)
    {
      slotIndex = index;
      itemId = id;
      quantity = count;
      upgradeLevel = upgrade;
      affixData = affix;
    }
  }

  /// <summary>
  /// Đại diện cho tiến độ 1 nhiệm vụ được lưu trữ trong file Save
  /// </summary>
  [Serializable]
  public class SavedQuestEntry
  {
    public string questId = "";
    public int status = 0;
    public int currentAmount = 0;
    public int customTargetAmount = 0;

    public SavedQuestEntry() { }

    public SavedQuestEntry(string id, int questStatus, int amount, int targetOverride = 0)
    {
      questId = id;
      status = questStatus;
      currentAmount = amount;
      customTargetAmount = targetOverride;
    }
  }

  /// <summary>
  /// Cấu trúc toàn bộ dữ liệu lưu trữ tiến trình trò chơi (savegame.json)
  /// </summary>
  [Serializable]
  public class SaveData
  {
    [Header("=== THÔNG TIN META ===")]
    public string saveVersion = "1.0";
    public string saveTimestamp = ""; // VD: "23/11/2026 14:45"
    public float playTimeSeconds = 0f;

    [Header("=== TIẾN TRÌNH THẾ GIỚI ===")]
    public int currentDay = 1;
    public int currentFloor = 1;
    public string lastSceneName = "LandScene";

    [Header("=== CẤP ĐỘ & ĐIỂM TIỀM NĂNG ===")]
    public int currentLevel = 1;
    public int currentExp = 0;
    public int unallocatedPoints = 0;
    public int allocatedAttackPoints = 0;
    public int allocatedHealthPoints = 0;
    public int allocatedStaminaPoints = 0;

    [Header("=== SINH TỒN & CHIẾN ĐẤU ===")]
    public float currentHealth = -1f; // -1: đầy máu
    public float savedSpirit = 0f;

    [Header("=== KINH TẾ & KHO ĐỒ ===")]
    public int currentGold = 50;
    public SavedItemEntry equippedWeapon = null;
    public SavedItemEntry equippedArmor = null;
    public SavedItemEntry equippedAccessory1 = null;
    public SavedItemEntry equippedAccessory2 = null;
    public SavedItemEntry equippedUsable = null;
    public int equippedUsableCount = 0;

    public List<SavedSlotEntry> inventorySlots = new List<SavedSlotEntry>();

    [Header("=== NHIỆM VỤ (QUESTS) ===")]
    public bool hasCollectedStarterSword = false;
    public string trackedQuestId = "";
    public bool isTrackingDisabledByUser = false;
    public List<string> visitedLocations = new List<string>();
    public List<SavedQuestEntry> questStates = new List<SavedQuestEntry>();
  }

  /// <summary>
  /// Cấu trúc đọc nhanh thông số hiển thị lên thẻ ContinueUI ở MainMenu
  /// </summary>
  [Serializable]
  public struct SavePreviewInfo
  {
    public bool hasSave;
    public int currentDay;
    public int currentFloor;
    public int currentLevel;
    public int currentGold;
    public float playTimeSeconds;
    public string timestamp;

    public string PlayTimeFormatted
    {
      get
      {
        int totalSec = Mathf.FloorToInt(playTimeSeconds);
        int hours = totalSec / 3600;
        int minutes = (totalSec % 3600) / 60;
        int seconds = totalSec % 60;
        return $"{hours:D2}:{minutes:D2}:{seconds:D2}";
      }
    }

    public static SavePreviewInfo Empty => new SavePreviewInfo
    {
      hasSave = false,
      currentDay = 1,
      currentFloor = 1,
      currentLevel = 1,
      currentGold = 0,
      playTimeSeconds = 0f,
      timestamp = ""
    };
  }
}
