using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using InfiniteLabyrinth.Inventory;
using InfiniteLabyrinth.Progression;
using InfiniteLabyrinth.Quest;

namespace InfiniteLabyrinth.Save
{
  /// <summary>
  /// Trình Quản Lý Lưu & Nạp Tiến Trình Trò Chơi Toàn Cục (Save/Load System):
  /// - Lưu trữ file savegame.json an toàn vào Application.persistentDataPath.
  /// - Điều phối thu thập và khôi phục dữ liệu từ GameManager, PlayerProgression, InventoryManager.
  /// - Cung cấp hàm lấy nhanh thông tin SavePreviewInfo cho ContinueUI ở MainMenu.
  /// </summary>
  public static class SaveManager
  {
    public const string SAVE_FILE_NAME = "savegame.json";
    private static string cachedSavePath = null;
    private static Dictionary<string, ItemData> itemCache = null;

    public static string SaveFilePath
    {
      get
      {
        if (string.IsNullOrEmpty(cachedSavePath))
        {
          cachedSavePath = Path.Combine(Application.persistentDataPath, SAVE_FILE_NAME);
        }
        return cachedSavePath;
      }
    }

    /// <summary>
    /// Kiểm tra xem người chơi đã có file lưu tiến trình hợp lệ và có dữ liệu chơi thực tế hay chưa.
    /// </summary>
    public static bool HasSaveFile()
    {
      return TryLoadValidSaveData(out _);
    }

    private static bool HasSavedItem(SavedItemEntry entry)
    {
      return entry != null && !string.IsNullOrEmpty(entry.itemId);
    }

    /// <summary>
    /// Phân biệt file save thực sự đã chơi/tiến triển với file mẫu mặc định (Day 1, Floor 1, Lvl 1, PlayTime 0s).
    /// </summary>
    private static bool HasMeaningfulProgress(SaveData data)
    {
      if (data == null) return false;

      if (data.playTimeSeconds >= 1f) return true;
      if (data.currentDay > 1 || data.currentFloor > 1) return true;
      if (data.currentLevel > 1 || data.currentExp > 0) return true;
      if (data.unallocatedPoints > 0 ||
          data.allocatedAttackPoints > 0 ||
          data.allocatedHealthPoints > 0 ||
          data.allocatedStaminaPoints > 0) return true;

      if (data.currentGold != 50) return true;
      if (data.hasCollectedStarterSword) return true;

      if (HasSavedItem(data.equippedWeapon) ||
          HasSavedItem(data.equippedArmor) ||
          HasSavedItem(data.equippedAccessory1) ||
          HasSavedItem(data.equippedAccessory2) ||
          (HasSavedItem(data.equippedUsable) && data.equippedUsableCount > 0)) return true;

      if (data.inventorySlots != null)
      {
        for (int i = 0; i < data.inventorySlots.Count; i++)
        {
          var slot = data.inventorySlots[i];
          if (slot != null && !string.IsNullOrEmpty(slot.itemId) && slot.quantity > 0)
          {
            return true;
          }
        }
      }

      if (data.visitedLocations != null && data.visitedLocations.Count > 0) return true;

      if (data.questStates != null)
      {
        for (int i = 0; i < data.questStates.Count; i++)
        {
          var q = data.questStates[i];
          if (q == null || string.IsNullOrEmpty(q.questId)) continue;
          if (q.currentAmount > 0 || q.status != (int)QuestStatus.InProgress) return true;
          if (!string.Equals(q.questId, "main_01_wooden_sword", StringComparison.OrdinalIgnoreCase)) return true;
        }
      }

      return false;
    }

    private static bool TryLoadValidSaveData(out SaveData data)
    {
      data = null;
      try
      {
        if (!File.Exists(SaveFilePath)) return false;

        string json = File.ReadAllText(SaveFilePath);
        if (string.IsNullOrWhiteSpace(json)) return false;

        data = JsonUtility.FromJson<SaveData>(json);
        return HasMeaningfulProgress(data);
      }
      catch (Exception ex)
      {
        Debug.LogError($"[SaveManager] Lỗi khi đọc kiểm tra file Save: {ex.Message}");
        data = null;
        return false;
      }
    }

    /// <summary>
    /// Đọc nhanh thông tin tóm tắt của file save mà không cần nạp toàn bộ scene.
    /// </summary>
    public static SavePreviewInfo GetSavePreview()
    {
      if (TryLoadValidSaveData(out SaveData data))
      {
        return new SavePreviewInfo
        {
          hasSave = true,
          currentDay = Mathf.Max(1, data.currentDay),
          currentFloor = Mathf.Max(1, data.currentFloor),
          currentLevel = Mathf.Max(1, data.currentLevel),
          currentGold = Mathf.Max(0, data.currentGold),
          playTimeSeconds = Mathf.Max(0f, data.playTimeSeconds),
          timestamp = data.saveTimestamp
        };
      }

      return SavePreviewInfo.Empty;
    }

    /// <summary>
    /// Thu thập toàn bộ dữ liệu hiện tại từ các hệ thống game và ghi vào savegame.json.
    /// </summary>
    public static bool SaveGame()
    {
      try
      {
        SaveData data = new SaveData();
        data.saveTimestamp = DateTime.Now.ToString("dd/MM/yyyy HH:mm");

        // 1. Tiến trình GameManager
        if (GameManager.HasInstance)
        {
          data.currentDay = GameManager.Instance.CurrentDay;
          data.currentFloor = GameManager.Instance.CurrentFloor;
          data.lastSceneName = GameManager.Instance.IsInDungeon ? GameManager.Instance.DungeonSceneName : GameManager.Instance.TownSceneName;
          data.savedSpirit = GameManager.Instance.SavedSpirit;
          data.currentHealth = GameManager.Instance.SavedHealth;
          data.playTimeSeconds = GameManager.Instance.PlayTimeSeconds;
        }

        // Lấy máu và thần lực (Spirit) thực tế của Player nếu đang có Player trong scene
        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj != null)
        {
          Health hp = playerObj.GetComponent<Health>();
          if (hp != null && !hp.IsDead)
          {
            data.currentHealth = hp.CurrentHealth;
          }

          PlayerStats stats = playerObj.GetComponent<PlayerStats>();
          if (stats != null)
          {
            data.savedSpirit = stats.CurrentSpirit;
          }
        }

        // 2. Điểm tiềm năng & Cấp độ PlayerProgression
        if (PlayerProgression.HasInstance)
        {
          PlayerProgression prog = PlayerProgression.Instance;
          data.currentLevel = prog.CurrentLevel;
          data.currentExp = prog.CurrentExp;
          data.unallocatedPoints = prog.UnallocatedPoints;
          data.allocatedAttackPoints = prog.AllocatedAttackPoints;
          data.allocatedHealthPoints = prog.AllocatedHealthPoints;
          data.allocatedStaminaPoints = prog.AllocatedStaminaPoints;
        }

        // 3. Kho đồ & Kinh tế InventoryManager
        if (InventoryManager.HasInstance)
        {
          InventoryManager inv = InventoryManager.Instance;
          data.currentGold = inv.CurrentGold;

          if (inv.EquippedWeapon != null)
            data.equippedWeapon = new SavedItemEntry(inv.EquippedWeapon.Id, inv.EquippedWeaponUpgradeLevel, inv.EquippedWeaponAffix);

          if (inv.EquippedArmor != null)
            data.equippedArmor = new SavedItemEntry(inv.EquippedArmor.Id, inv.EquippedArmorUpgradeLevel, inv.EquippedArmorAffix);

          if (inv.EquippedAccessory1 != null)
            data.equippedAccessory1 = new SavedItemEntry(inv.EquippedAccessory1.Id, inv.EquippedAccessory1UpgradeLevel, inv.EquippedAccessory1Affix);

          if (inv.EquippedAccessory2 != null)
            data.equippedAccessory2 = new SavedItemEntry(inv.EquippedAccessory2.Id, inv.EquippedAccessory2UpgradeLevel, inv.EquippedAccessory2Affix);

          if (inv.EquippedUsable != null && inv.EquippedUsableCount > 0)
          {
            data.equippedUsable = new SavedItemEntry(inv.EquippedUsable.Id, 0, null);
            data.equippedUsableCount = inv.EquippedUsableCount;
          }

          data.inventorySlots.Clear();
          for (int i = 0; i < inv.Slots.Count; i++)
          {
            var slot = inv.Slots[i];
            if (!slot.IsEmpty && slot.ItemData != null)
            {
              data.inventorySlots.Add(new SavedSlotEntry(i, slot.ItemData.Id, slot.Quantity, slot.UpgradeLevel, slot.AffixData));
            }
          }
        }

        // 4. Tiến trình Nhiệm vụ QuestManager
        if (QuestManager.HasInstance)
        {
          data.hasCollectedStarterSword = QuestManager.Instance.HasCollectedStarterSword;
          data.trackedQuestId = QuestManager.Instance.TrackedQuestId;
          data.isTrackingDisabledByUser = QuestManager.Instance.IsTrackingDisabledByUser;
          data.visitedLocations = QuestManager.Instance.ExportVisitedLocations();
          data.questStates = QuestManager.Instance.ExportSaveData();
        }

        string json = JsonUtility.ToJson(data, true);
        string tempPath = SaveFilePath + ".tmp";
        File.WriteAllText(tempPath, json);

        if (File.Exists(SaveFilePath))
        {
          File.Delete(SaveFilePath);
        }
        File.Move(tempPath, SaveFilePath);

        Debug.Log($"<color=green>[SaveManager]</color> ✅ Đã lưu game thành công: Day {data.currentDay}, Floor {data.currentFloor}, Level {data.currentLevel}, Gold {data.currentGold}");
        return true;
      }
      catch (Exception ex)
      {
        Debug.LogError($"[SaveManager] ❌ Lỗi khi lưu game: {ex.Message}\n{ex.StackTrace}");
        return false;
      }
    }

    /// <summary>
    /// Đọc dữ liệu từ file savegame.json và khôi phục vào các hệ thống game.
    /// </summary>
    public static bool LoadAndApplySave()
    {
      if (!HasSaveFile())
      {
        Debug.LogWarning("[SaveManager] Không tìm thấy file save để tải!");
        return false;
      }

      try
      {
        string json = File.ReadAllText(SaveFilePath);
        SaveData data = JsonUtility.FromJson<SaveData>(json);
        if (data == null) return false;

        // Đảm bảo các hệ thống cốt lõi đã khởi tạo
        if (!GameManager.HasInstance || !InventoryManager.HasInstance || !PlayerProgression.HasInstance)
        {
          Core.CoreSystems.AutoBootstrap();
          GameManager.EnsureInstance();
        }

        // 1. Áp dụng GameManager
        if (GameManager.HasInstance)
        {
          GameManager.Instance.LoadGameState(data.currentDay, data.currentFloor);
          GameManager.Instance.SetPlayTime(data.playTimeSeconds);
          if (data.savedSpirit >= 0f) GameManager.Instance.SavePlayerSpirit(data.savedSpirit);
          if (data.currentHealth > 0f) GameManager.Instance.SavePlayerHealth(data.currentHealth);
          else GameManager.Instance.ClearSavedHealth();
        }

        // 2. Đồng bộ static cache cho Player khi spawn vào Scene mới
        if (data.currentHealth > 0f) Health.SetPersistentPlayerHealth(data.currentHealth);
        else Health.ResetPersistentPlayerHealth();

        PlayerStats.SetPersistentSpirit(data.savedSpirit);

        // 3. Áp dụng PlayerProgression
        if (PlayerProgression.HasInstance)
        {
          PlayerProgression.Instance.LoadProgressionState(
            data.currentLevel,
            data.currentExp,
            data.unallocatedPoints,
            data.allocatedAttackPoints,
            data.allocatedHealthPoints,
            data.allocatedStaminaPoints
          );
        }

        // 4. Áp dụng InventoryManager
        if (InventoryManager.HasInstance)
        {
          InventoryManager.Instance.RestoreInventoryFromSave(data, FindItemById);
        }

        // 5. Áp dụng QuestManager
        QuestManager.EnsureInstance();
        if (QuestManager.HasInstance)
        {
          QuestManager.Instance.SetHasCollectedStarterSword(data.hasCollectedStarterSword);
          QuestManager.Instance.RestoreFromSave(
            data.questStates,
            data.trackedQuestId,
            data.isTrackingDisabledByUser,
            data.visitedLocations
          );
        }

        Debug.Log($"<color=cyan>[SaveManager]</color> 📂 Đã nạp thành công tiến trình: Day {data.currentDay}, Floor {data.currentFloor}, Level {data.currentLevel}");
        return true;
      }
      catch (Exception ex)
      {
        Debug.LogError($"[SaveManager] ❌ Lỗi khi nạp file save: {ex.Message}\n{ex.StackTrace}");
        return false;
      }
    }

    /// <summary>
    /// Xóa file save hiện tại (khi bắt đầu New Game).
    /// </summary>
    public static void DeleteSave()
    {
      try
      {
        if (File.Exists(SaveFilePath))
        {
          File.Delete(SaveFilePath);
          Debug.Log("[SaveManager] 🗑️ Đã xóa file save cũ.");
        }
        itemCache?.Clear();
      }
      catch (Exception ex)
      {
        Debug.LogError($"[SaveManager] Lỗi khi xóa file save: {ex.Message}");
      }
    }

    /// <summary>
    /// Tra cứu ItemData theo Id duy nhất.
    /// </summary>
    public static ItemData FindItemById(string itemId)
    {
      if (string.IsNullOrEmpty(itemId)) return null;

      EnsureItemCache();
      if (itemCache.TryGetValue(itemId, out var item))
      {
        return item;
      }

      // Quét bổ sung từ AdminCheatManager nếu vừa khởi tạo sau
      if (AdminCheatManager.Instance != null && AdminCheatManager.Instance.allGameItems != null)
      {
        foreach (var it in AdminCheatManager.Instance.allGameItems)
        {
          if (it != null && !string.IsNullOrEmpty(it.Id))
          {
            itemCache[it.Id] = it;
            if (string.Equals(it.Id, itemId, StringComparison.OrdinalIgnoreCase))
            {
              return it;
            }
          }
        }
      }

      return null;
    }

    private static void EnsureItemCache()
    {
      if (itemCache != null && itemCache.Count > 0) return;
      itemCache = new Dictionary<string, ItemData>(StringComparer.OrdinalIgnoreCase);

      // 1. Thử lấy từ AdminCheatManager (chứa toàn bộ 62 items của game)
      if (AdminCheatManager.Instance != null && AdminCheatManager.Instance.allGameItems != null)
      {
        foreach (var it in AdminCheatManager.Instance.allGameItems)
        {
          if (it != null && !string.IsNullOrEmpty(it.Id) && !itemCache.ContainsKey(it.Id))
          {
            itemCache[it.Id] = it;
          }
        }
      }

      // 2. Thử Resources.LoadAll<ItemData>
      var loadedResources = Resources.LoadAll<ItemData>("");
      foreach (var it in loadedResources)
      {
        if (it != null && !string.IsNullOrEmpty(it.Id) && !itemCache.ContainsKey(it.Id))
        {
          itemCache[it.Id] = it;
        }
      }

#if UNITY_EDITOR
      // 3. Fallback cho Unity Editor
      if (itemCache.Count == 0)
      {
        string[] guids = UnityEditor.AssetDatabase.FindAssets("t:ItemData", new[] { "Assets/ScriptableObjects/Items" });
        foreach (string guid in guids)
        {
          string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
          var it = UnityEditor.AssetDatabase.LoadAssetAtPath<ItemData>(path);
          if (it != null && !string.IsNullOrEmpty(it.Id) && !itemCache.ContainsKey(it.Id))
          {
            itemCache[it.Id] = it;
          }
        }
      }
#endif
    }
  }
}
