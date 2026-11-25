using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using InfiniteLabyrinth.Blacksmith;

namespace InfiniteLabyrinth.Inventory
{
  /// <summary>
  /// Quản lý toàn bộ hệ thống Túi đồ (Inventory), Tiền tệ (Gold) và Trang bị (Equipment)
  /// </summary>
  public class InventoryManager : MonoBehaviour
  {
    public static InventoryManager Instance { get; private set; }
    public static bool HasInstance => Instance != null;

    [Header("=== CẤU HÌNH KHO ĐỒ ===")]
    [Tooltip("Số lượng ô chứa tối đa của túi đồ")]
    [SerializeField] private int maxCapacity = 30;
    [Tooltip("Số vàng ban đầu")]
    [SerializeField] private int initialGold = 50;

    [Header("=== TRANG BỊ MẶC ĐỊNH CHO TÂN BINH ===")]
    [Tooltip("Vật phẩm tiêu hao ban đầu (Tùy chọn)")]
    [SerializeField] private ItemData starterUsable;
    [SerializeField] private int starterUsableCount = 0;
    [Tooltip("Vũ khí mặc định ban đầu (Kiếm gỗ tập sự)")]
    [SerializeField] private ItemData starterWeapon;
    [Tooltip("Giáp mặc định ban đầu (Áo vải tân binh)")]
    [SerializeField] private ItemData starterArmor;
    [Tooltip("Trang sức 1 mặc định ban đầu")]
    [SerializeField] private ItemData starterAccessory1;
    [Tooltip("Trang sức 2 mặc định ban đầu")]
    [SerializeField] private ItemData starterAccessory2;

    [Header("=== DỮ LIỆU THỜI GIAN THỰC (READ-ONLY INSPECTOR) ===")]
    [SerializeField] private int currentGold = 0;
    [SerializeField] private ItemData equippedWeapon;
    [SerializeField] private int equippedWeaponUpgradeLevel = 0;
    [SerializeField] private EquipmentAffixData equippedWeaponAffix;
    [SerializeField] private ItemData equippedArmor;
    [SerializeField] private int equippedArmorUpgradeLevel = 0;
    [SerializeField] private EquipmentAffixData equippedArmorAffix;
    [SerializeField] private ItemData equippedAccessory1;
    [SerializeField] private int equippedAccessory1UpgradeLevel = 0;
    [SerializeField] private EquipmentAffixData equippedAccessory1Affix;
    [SerializeField] private ItemData equippedAccessory2;
    [SerializeField] private int equippedAccessory2UpgradeLevel = 0;
    [SerializeField] private EquipmentAffixData equippedAccessory2Affix;
    [SerializeField] private ItemData equippedUsable;
    [SerializeField] private int equippedUsableCount = 0;

    [Header("=== COOLDOWN DÙNG THUỐC (GLOBAL CONSUMABLE COOLDOWN) ===")]
    [Tooltip("Thời gian hồi chiêu dùng chung giữa các loại bình máu/thuốc (giây)")]
    [SerializeField] private float consumableGlobalCooldown = 2.0f;
    [SerializeField] private float consumableCooldownTimer = 0f;
    [SerializeField] private List<InventorySlot> slots = new List<InventorySlot>();

    // Events để UI và các hệ thống khác đăng ký lắng nghe
    public event Action OnInventoryChanged;
    public event Action<int> OnGoldChanged;
    public event Action<ItemType, ItemData> OnEquipmentChanged;
    public event Action<ItemType, int> OnEquipmentUpgradeChanged;
    public event Action<ItemData, int> OnItemAdded; // Phục vụ Notification Feed bên trái màn hình
    public event Action<ItemData, int> OnUsableChanged;
    public event Action<float, float> OnConsumableCooldownUpdated; // (currentTimer, maxCooldown)
    public event Action OnUsableUsed;

    // Properties
    public int CurrentGold => currentGold;
    public int MaxCapacity => maxCapacity;
    public IReadOnlyList<InventorySlot> Slots => slots;
    public ItemData EquippedWeapon => equippedWeapon;
    public int EquippedWeaponUpgradeLevel => equippedWeaponUpgradeLevel;
    public EquipmentAffixData EquippedWeaponAffix => equippedWeaponAffix;
    public ItemData EquippedArmor => equippedArmor;
    public int EquippedArmorUpgradeLevel => equippedArmorUpgradeLevel;
    public EquipmentAffixData EquippedArmorAffix => equippedArmorAffix;
    public ItemData EquippedAccessory1 => equippedAccessory1;
    public int EquippedAccessory1UpgradeLevel => equippedAccessory1UpgradeLevel;
    public EquipmentAffixData EquippedAccessory1Affix => equippedAccessory1Affix;
    public ItemData EquippedAccessory2 => equippedAccessory2;
    public int EquippedAccessory2UpgradeLevel => equippedAccessory2UpgradeLevel;
    public EquipmentAffixData EquippedAccessory2Affix => equippedAccessory2Affix;
    public ItemData EquippedUsable => equippedUsable;
    public int EquippedUsableCount => equippedUsableCount;
    public float ConsumableGlobalCooldown => consumableGlobalCooldown;
    public float ConsumableCooldownTimer => consumableCooldownTimer;
    public bool IsConsumableOnCooldown => !AdminCheatManager.IsNoCooldown && consumableCooldownTimer > 0f;
    public float ConsumableCooldownNormalized => consumableGlobalCooldown > 0f ? Mathf.Clamp01(consumableCooldownTimer / consumableGlobalCooldown) : 0f;

    private Health cachedPlayerHealth;
    private PlayerFeedback cachedPlayerFeedback;
    private Transform cachedPlayerTransform;
    private PlayerStats cachedPlayerStats;
    private PlayerCombat cachedPlayerCombat;
    private PlayerController cachedPlayerController;

    private void Awake()
    {
      if (Instance != null && Instance != this)
      {
        Destroy(gameObject);
        return;
      }

      Instance = this;
      if (transform.parent == null)
      {
        DontDestroyOnLoad(gameObject);
      }

      InitializeInventory();
    }

    private void Start()
    {
      CachePlayerReferences();
      if (equippedWeapon != null)
      {
        OnEquipmentChanged?.Invoke(ItemType.Weapon, equippedWeapon);
      }
      if (equippedArmor != null)
      {
        OnEquipmentChanged?.Invoke(ItemType.Armor, equippedArmor);
      }
      if (equippedAccessory1 != null)
      {
        OnEquipmentChanged?.Invoke(ItemType.Accessory, equippedAccessory1);
      }
      if (equippedAccessory2 != null)
      {
        OnEquipmentChanged?.Invoke(ItemType.Accessory, equippedAccessory2);
      }
      if (equippedUsable != null && equippedUsableCount > 0)
      {
        OnUsableChanged?.Invoke(equippedUsable, equippedUsableCount);
        OnEquipmentChanged?.Invoke(ItemType.Consumable, equippedUsable);
      }
    }

    private void InitializeInventory()
    {
      currentGold = initialGold;
      if (slots == null || slots.Count == 0)
      {
        slots = new List<InventorySlot>(maxCapacity);
        for (int i = 0; i < maxCapacity; i++)
        {
          slots.Add(new InventorySlot());
        }
      }

      if (equippedWeapon == null && starterWeapon != null)
      {
        equippedWeapon = starterWeapon;
        equippedWeaponUpgradeLevel = 0;
        equippedWeaponAffix = EquipmentAffixGenerator.Generate(starterWeapon, equippedWeaponUpgradeLevel);
      }
      else if (equippedWeapon != null)
      {
        if (equippedWeaponAffix == null)
        {
          equippedWeaponAffix = EquipmentAffixGenerator.Generate(equippedWeapon, equippedWeaponUpgradeLevel);
        }
        else
        {
          equippedWeaponAffix.UpdateEnchantmentUnlocks(equippedWeaponUpgradeLevel);
        }
      }

      if (equippedArmor == null && starterArmor != null)
      {
        equippedArmor = starterArmor;
        equippedArmorUpgradeLevel = 0;
        equippedArmorAffix = EquipmentAffixGenerator.Generate(starterArmor, equippedArmorUpgradeLevel);
      }
      else if (equippedArmor != null)
      {
        if (equippedArmorAffix == null)
        {
          equippedArmorAffix = EquipmentAffixGenerator.Generate(equippedArmor, equippedArmorUpgradeLevel);
        }
        else
        {
          equippedArmorAffix.UpdateEnchantmentUnlocks(equippedArmorUpgradeLevel);
        }
      }

      if (equippedAccessory1 == null && starterAccessory1 != null)
      {
        equippedAccessory1 = starterAccessory1;
        equippedAccessory1UpgradeLevel = 0;
        equippedAccessory1Affix = EquipmentAffixGenerator.Generate(starterAccessory1, equippedAccessory1UpgradeLevel);
      }
      else if (equippedAccessory1 != null)
      {
        if (equippedAccessory1Affix == null)
        {
          equippedAccessory1Affix = EquipmentAffixGenerator.Generate(equippedAccessory1, equippedAccessory1UpgradeLevel);
        }
        else
        {
          equippedAccessory1Affix.UpdateEnchantmentUnlocks(equippedAccessory1UpgradeLevel);
        }
      }

      if (equippedAccessory2 == null && starterAccessory2 != null)
      {
        equippedAccessory2 = starterAccessory2;
        equippedAccessory2UpgradeLevel = 0;
        equippedAccessory2Affix = EquipmentAffixGenerator.Generate(starterAccessory2, equippedAccessory2UpgradeLevel);
      }
      else if (equippedAccessory2 != null)
      {
        if (equippedAccessory2Affix == null)
        {
          equippedAccessory2Affix = EquipmentAffixGenerator.Generate(equippedAccessory2, equippedAccessory2UpgradeLevel);
        }
        else
        {
          equippedAccessory2Affix.UpdateEnchantmentUnlocks(equippedAccessory2UpgradeLevel);
        }
      }

      if (equippedUsable == null && starterUsable != null && starterUsableCount > 0)
      {
        equippedUsable = starterUsable;
        equippedUsableCount = starterUsableCount;
      }
    }

    private void CachePlayerReferences()
    {
      var playerObj = GameObject.FindWithTag("Player");
      if (playerObj != null)
      {
        cachedPlayerTransform = playerObj.transform;
        cachedPlayerHealth = playerObj.GetComponent<Health>();
        cachedPlayerFeedback = playerObj.GetComponent<PlayerFeedback>();
        cachedPlayerStats = playerObj.GetComponent<PlayerStats>();
        cachedPlayerCombat = playerObj.GetComponent<PlayerCombat>();
        cachedPlayerController = playerObj.GetComponent<PlayerController>();
      }
      else
      {
        var playerCtrl = FindObjectOfType<PlayerController>();
        if (playerCtrl != null)
        {
          cachedPlayerTransform = playerCtrl.transform;
          cachedPlayerHealth = playerCtrl.GetComponent<Health>();
          cachedPlayerFeedback = playerCtrl.GetComponent<PlayerFeedback>();
          cachedPlayerStats = playerCtrl.GetComponent<PlayerStats>();
          cachedPlayerCombat = playerCtrl.GetComponent<PlayerCombat>();
          cachedPlayerController = playerCtrl;
        }
      }
    }

    private void Update()
    {
      UpdateConsumableCooldown();
      HandleQuickSlotInput();
    }

    private void UpdateConsumableCooldown()
    {
      if (AdminCheatManager.IsNoCooldown)
      {
        if (consumableCooldownTimer > 0f)
        {
          consumableCooldownTimer = 0f;
          OnConsumableCooldownUpdated?.Invoke(0f, consumableGlobalCooldown);
        }
        return;
      }

      if (consumableCooldownTimer > 0f)
      {
        consumableCooldownTimer -= Time.unscaledDeltaTime;
        if (consumableCooldownTimer < 0f)
        {
          consumableCooldownTimer = 0f;
        }
        OnConsumableCooldownUpdated?.Invoke(consumableCooldownTimer, consumableGlobalCooldown);
      }
    }

    private void HandleQuickSlotInput()
    {
      if (Keyboard.current == null) return;

      // Nhấn C để sử dụng bình thuốc đang trang bị
      if (Keyboard.current.cKey.wasPressedThisFrame)
      {
        // Tránh kích hoạt khi đang mở bảng Inventory UI
        if (UI.InventoryUIController.IsOpen) return;

        UseEquippedUsable();
      }
    }

    // =========================================================================
    // 1. THÊM / BỚT VẬT PHẨM (ADD / REMOVE ITEMS)
    // =========================================================================

    /// <summary>
    /// Thêm vật phẩm vào túi đồ
    /// </summary>
    /// <param name="item">Vật phẩm</param>
    /// <param name="quantity">Số lượng cần thêm</param>
    /// <param name="remainder">Số lượng còn dư chưa nhặt được nếu túi đầy</param>
    /// <returns>True nếu nhặt được ít nhất 1 cái, False nếu hoàn toàn không chứa được</returns>
    public bool AddItem(ItemData item, int quantity, out int remainder, bool notifyPickup = true, bool allowRefillEquippedUsable = true, int upgradeLevel = 0, EquipmentAffixData affixData = null)
    {
      remainder = quantity;
      if (item == null || quantity <= 0) return false;

      // 1. Nếu là Tiền vàng -> Cộng thẳng vào ví tiền
      if (item.ItemType == ItemType.Currency)
      {
        int totalGoldEarned = item.GoldValue * quantity;
        AddGold(totalGoldEarned);
        remainder = 0;
        if (notifyPickup)
        {
          OnItemAdded?.Invoke(item, quantity);
        }
        return true;
      }

      int originalQuantity = quantity;

      // 1.5. Nếu là vật phẩm Tiêu hao (Consumable) và đang được trang bị trên ô Usable -> Ưu tiên nạp đầy ô Usable trước
      if (allowRefillEquippedUsable && item.ItemType == ItemType.Consumable && equippedUsable != null && equippedUsable.Id == item.Id)
      {
        int maxStack = item.MaxStack > 0 ? item.MaxStack : 99;
        int spaceLeft = Mathf.Max(0, maxStack - equippedUsableCount);
        if (spaceLeft > 0)
        {
          int toAdd = Mathf.Min(remainder, spaceLeft);
          equippedUsableCount += toAdd;
          remainder -= toAdd;
          OnUsableChanged?.Invoke(equippedUsable, equippedUsableCount);
          OnEquipmentChanged?.Invoke(ItemType.Consumable, equippedUsable);
        }
      }

      // 2. Nếu là vật phẩm có thể cộng dồn (Stackable) -> Ưu tiên lấp đầy các ô đã có trong túi
      if (item.IsStackable && remainder > 0)
      {
        for (int i = 0; i < slots.Count; i++)
        {
          if (!slots[i].IsEmpty && slots[i].ItemData.Id == item.Id)
          {
            remainder = slots[i].AddQuantity(remainder);
            if (remainder <= 0) break;
          }
        }
      }

      // 3. Nếu vẫn còn dư -> Tìm các ô trống đầu tiên để thêm mới
      if (remainder > 0)
      {
        for (int i = 0; i < slots.Count; i++)
        {
          if (slots[i].IsEmpty)
          {
            int toPut = Mathf.Min(remainder, item.MaxStack);
            EquipmentAffixData toAssignAffix = affixData;
            if (toAssignAffix == null && (item.ItemType == ItemType.Weapon || item.ItemType == ItemType.Armor || item.ItemType == ItemType.Accessory))
            {
              toAssignAffix = EquipmentAffixGenerator.Generate(item, upgradeLevel);
            }
            slots[i].SetItem(item, toPut, upgradeLevel, toAssignAffix);
            remainder -= toPut;
            if (remainder <= 0) break;
          }
        }
      }

      int itemsAdded = originalQuantity - remainder;
      if (itemsAdded > 0)
      {
        OnInventoryChanged?.Invoke();
        if (notifyPickup)
        {
          OnItemAdded?.Invoke(item, itemsAdded);
        }
        return true;
      }

      return false; // Túi đầy hoàn toàn
    }

    public bool AddItem(ItemData item, int quantity = 1, bool notifyPickup = true, bool allowRefillEquippedUsable = true, int upgradeLevel = 0, EquipmentAffixData affixData = null)
    {
      return AddItem(item, quantity, out _, notifyPickup, allowRefillEquippedUsable, upgradeLevel, affixData);
    }

    /// <summary>
    /// Xóa một lượng vật phẩm khỏi túi đồ theo ItemData
    /// </summary>
    public bool RemoveItem(ItemData item, int quantity = 1)
    {
      if (item == null || quantity <= 0) return false;

      // Kiểm tra xem có đủ số lượng trong túi không
      int totalOwned = GetItemCount(item);
      if (totalOwned < quantity) return false;

      int neededToRemove = quantity;
      for (int i = slots.Count - 1; i >= 0; i--)
      {
        if (!slots[i].IsEmpty && slots[i].ItemData.Id == item.Id)
        {
          if (slots[i].Quantity <= neededToRemove)
          {
            neededToRemove -= slots[i].Quantity;
            slots[i].Clear();
          }
          else
          {
            slots[i].RemoveQuantity(neededToRemove);
            neededToRemove = 0;
          }

          if (neededToRemove <= 0) break;
        }
      }

      OnInventoryChanged?.Invoke();
      return true;
    }

    /// <summary>
    /// Xóa vật phẩm tại 1 ô cụ thể
    /// </summary>
    public bool RemoveItemAt(int slotIndex, int quantity = 1)
    {
      if (slotIndex < 0 || slotIndex >= slots.Count) return false;
      if (slots[slotIndex].IsEmpty) return false;

      bool success = slots[slotIndex].RemoveQuantity(quantity);
      if (success)
      {
        OnInventoryChanged?.Invoke();
      }
      return success;
    }

    /// <summary>
    /// Đếm tổng số lượng một vật phẩm đang có trong túi
    /// </summary>
    public int GetItemCount(ItemData item)
    {
      if (item == null) return 0;
      int count = 0;
      for (int i = 0; i < slots.Count; i++)
      {
        if (!slots[i].IsEmpty && slots[i].ItemData.Id == item.Id)
        {
          count += slots[i].Quantity;
        }
      }
      return count;
    }

    /// <summary>
    /// Kiểm tra người chơi có sở hữu vật phẩm theo ID không
    /// </summary>
    public bool HasItem(string itemId)
    {
      if (string.IsNullOrEmpty(itemId)) return false;
      for (int i = 0; i < slots.Count; i++)
      {
        if (!slots[i].IsEmpty && slots[i].ItemData != null && slots[i].ItemData.Id.Equals(itemId, System.StringComparison.OrdinalIgnoreCase))
        {
          return true;
        }
      }
      return false;
    }

    /// <summary>
    /// Đếm tổng số lượng một vật phẩm đang có trong túi theo ID
    /// </summary>
    public int GetItemCount(string itemId)
    {
      if (string.IsNullOrEmpty(itemId)) return 0;
      int count = 0;
      for (int i = 0; i < slots.Count; i++)
      {
        if (!slots[i].IsEmpty && slots[i].ItemData != null && slots[i].ItemData.Id.Equals(itemId, System.StringComparison.OrdinalIgnoreCase))
        {
          count += slots[i].Quantity;
        }
      }
      return count;
    }

    /// <summary>
    /// Xóa vật phẩm theo ID khỏi túi đồ
    /// </summary>
    public bool RemoveItem(string itemId, int quantity = 1)
    {
      if (string.IsNullOrEmpty(itemId) || quantity <= 0) return false;
      int totalOwned = GetItemCount(itemId);
      if (totalOwned < quantity) return false;

      int neededToRemove = quantity;
      for (int i = slots.Count - 1; i >= 0; i--)
      {
        if (!slots[i].IsEmpty && slots[i].ItemData != null && slots[i].ItemData.Id.Equals(itemId, System.StringComparison.OrdinalIgnoreCase))
        {
          int currentSlotQty = slots[i].Quantity;
          if (currentSlotQty <= neededToRemove)
          {
            neededToRemove -= currentSlotQty;
            slots[i].Clear();
          }
          else
          {
            slots[i].RemoveQuantity(neededToRemove);
            neededToRemove = 0;
          }
          if (neededToRemove <= 0) break;
        }
      }

      OnInventoryChanged?.Invoke();
      return true;
    }

    // =========================================================================
    // 2. TRANG BỊ & THÁO ĐỒ (EQUIPMENT)
    // =========================================================================

    /// <summary>
    /// Hoán đổi vị trí hoặc gộp stack giữa 2 ô trong túi đồ (hỗ trợ kéo thả)
    /// </summary>
    public bool SwapOrMergeSlots(int fromIndex, int toIndex)
    {
      if (fromIndex < 0 || fromIndex >= slots.Count) return false;
      if (toIndex < 0 || toIndex >= slots.Count) return false;
      if (fromIndex == toIndex) return false;

      var slotA = slots[fromIndex];
      var slotB = slots[toIndex];

      if (slotA.IsEmpty) return false;

      // 1. Nếu ô B đang trống -> Chuyển toàn bộ sang B
      if (slotB.IsEmpty)
      {
        slotB.SetItem(slotA.ItemData, slotA.Quantity, slotA.UpgradeLevel, slotA.AffixData);
        slotA.Clear();
        OnInventoryChanged?.Invoke();
        return true;
      }

      // 2. Nếu ô B có cùng loại vật phẩm và cho phép xếp chồng -> Gộp stack
      if (slotA.ItemData.Id == slotB.ItemData.Id && slotA.ItemData.IsStackable)
      {
        int remainder = slotB.AddQuantity(slotA.Quantity);
        if (remainder > 0)
        {
          slotA.SetItem(slotA.ItemData, remainder, slotA.UpgradeLevel, slotA.AffixData);
        }
        else
        {
          slotA.Clear();
        }
        OnInventoryChanged?.Invoke();
        return true;
      }

      // 3. Nếu là 2 vật phẩm khác nhau (hoặc ô B đã đầy stack) -> Hoán đổi (Swap)
      ItemData tempItem = slotB.ItemData;
      int tempQty = slotB.Quantity;
      int tempUpgrade = slotB.UpgradeLevel;
      EquipmentAffixData tempAffix = slotB.AffixData;

      slotB.SetItem(slotA.ItemData, slotA.Quantity, slotA.UpgradeLevel, slotA.AffixData);
      slotA.SetItem(tempItem, tempQty, tempUpgrade, tempAffix);

      OnInventoryChanged?.Invoke();
      AudioManager.Instance?.PlayUIInteract();
      return true;
    }

    /// <summary>
    /// Trang bị một món đồ từ ô cụ thể trong túi đồ (nếu đã có trang bị cũ thì hoán đổi về đúng ô đó)
    /// </summary>
    public bool EquipFromSlot(int slotIndex, int preferredAccessorySlot = -1)
    {
      if (slotIndex < 0 || slotIndex >= slots.Count) return false;
      var slot = slots[slotIndex];
      if (slot.IsEmpty) return false;

      ItemData item = slot.ItemData;
      if (item.ItemType != ItemType.Weapon && item.ItemType != ItemType.Armor && item.ItemType != ItemType.Consumable && item.ItemType != ItemType.Accessory) return false;

      if (item.ItemType == ItemType.Weapon)
      {
        ItemData oldWeapon = equippedWeapon;
        int oldUpgrade = equippedWeaponUpgradeLevel;
        EquipmentAffixData oldAffix = equippedWeaponAffix;

        slot.EnsureAffixData();
        equippedWeapon = item;
        equippedWeaponUpgradeLevel = slot.UpgradeLevel;
        equippedWeaponAffix = slot.AffixData;
        slot.Clear();

        if (oldWeapon != null)
        {
          slot.SetItem(oldWeapon, 1, oldUpgrade, oldAffix);
        }

        OnEquipmentChanged?.Invoke(ItemType.Weapon, equippedWeapon);
        OnEquipmentUpgradeChanged?.Invoke(ItemType.Weapon, equippedWeaponUpgradeLevel);
      }
      else if (item.ItemType == ItemType.Armor)
      {
        ItemData oldArmor = equippedArmor;
        int oldUpgrade = equippedArmorUpgradeLevel;
        EquipmentAffixData oldAffix = equippedArmorAffix;

        slot.EnsureAffixData();
        equippedArmor = item;
        equippedArmorUpgradeLevel = slot.UpgradeLevel;
        equippedArmorAffix = slot.AffixData;
        slot.Clear();

        if (oldArmor != null)
        {
          slot.SetItem(oldArmor, 1, oldUpgrade, oldAffix);
        }

        OnEquipmentChanged?.Invoke(ItemType.Armor, equippedArmor);
        OnEquipmentUpgradeChanged?.Invoke(ItemType.Armor, equippedArmorUpgradeLevel);
      }
      else if (item.ItemType == ItemType.Accessory)
      {
        int targetSlot = preferredAccessorySlot;
        if (targetSlot < 0 || targetSlot > 1)
        {
          if (equippedAccessory1 == null) targetSlot = 0;
          else if (equippedAccessory2 == null) targetSlot = 1;
          else targetSlot = 0;
        }

        slot.EnsureAffixData();
        if (targetSlot == 0)
        {
          ItemData oldAcc = equippedAccessory1;
          int oldUpgrade = equippedAccessory1UpgradeLevel;
          EquipmentAffixData oldAffix = equippedAccessory1Affix;

          equippedAccessory1 = item;
          equippedAccessory1UpgradeLevel = slot.UpgradeLevel;
          equippedAccessory1Affix = slot.AffixData;
          slot.Clear();

          if (oldAcc != null)
          {
            slot.SetItem(oldAcc, 1, oldUpgrade, oldAffix);
          }
        }
        else
        {
          ItemData oldAcc = equippedAccessory2;
          int oldUpgrade = equippedAccessory2UpgradeLevel;
          EquipmentAffixData oldAffix = equippedAccessory2Affix;

          equippedAccessory2 = item;
          equippedAccessory2UpgradeLevel = slot.UpgradeLevel;
          equippedAccessory2Affix = slot.AffixData;
          slot.Clear();

          if (oldAcc != null)
          {
            slot.SetItem(oldAcc, 1, oldUpgrade, oldAffix);
          }
        }

        OnEquipmentChanged?.Invoke(ItemType.Accessory, item);
        OnEquipmentUpgradeChanged?.Invoke(ItemType.Accessory, slot.UpgradeLevel);
      }
      else if (item.ItemType == ItemType.Consumable)
      {
        ItemData oldUsable = equippedUsable;
        int oldUsableCount = equippedUsableCount;

        equippedUsable = item;
        equippedUsableCount = slot.Quantity;
        slot.Clear();

        if (oldUsable != null && oldUsableCount > 0)
        {
          slot.SetItem(oldUsable, oldUsableCount);
        }

        OnUsableChanged?.Invoke(equippedUsable, equippedUsableCount);
        OnEquipmentChanged?.Invoke(ItemType.Consumable, equippedUsable);
      }

      OnInventoryChanged?.Invoke();
      AudioManager.Instance?.PlayUIEquip();
      return true;
    }

    /// <summary>
    /// Tháo trang bị (Vũ khí / Giáp / Trang sức) và đặt vào một ô cụ thể trong túi đồ.
    /// Nếu ô đích có trang bị cùng loại -> Hoán đổi (trang bị món trong ô đó và đưa món cũ vào ô đó).
    /// </summary>
    public bool UnequipToSlot(ItemType type, int targetSlotIndex, int equipSlotIndex = 0)
    {
      if (targetSlotIndex < 0 || targetSlotIndex >= slots.Count) return false;
      ItemData toUnequip = null;
      int toUnequipCount = 1;

      switch (type)
      {
        case ItemType.Weapon:
          toUnequip = equippedWeapon;
          break;
        case ItemType.Armor:
          toUnequip = equippedArmor;
          break;
        case ItemType.Accessory:
          toUnequip = (equipSlotIndex == 1) ? equippedAccessory2 : equippedAccessory1;
          break;
        case ItemType.Consumable:
          toUnequip = equippedUsable;
          toUnequipCount = equippedUsableCount;
          break;
      }

      if (toUnequip == null || toUnequipCount <= 0) return false;

      var targetSlot = slots[targetSlotIndex];
      int unequipUpgrade = (type == ItemType.Weapon) ? equippedWeaponUpgradeLevel :
                           (type == ItemType.Armor ? equippedArmorUpgradeLevel :
                           (type == ItemType.Accessory ? (equipSlotIndex == 1 ? equippedAccessory2UpgradeLevel : equippedAccessory1UpgradeLevel) : 0));
      EquipmentAffixData unequipAffix = (type == ItemType.Weapon) ? equippedWeaponAffix :
                                        (type == ItemType.Armor ? equippedArmorAffix :
                                        (type == ItemType.Accessory ? (equipSlotIndex == 1 ? equippedAccessory2Affix : equippedAccessory1Affix) : null));

      // 1. Ô đích đang trống -> Đặt đồ tháo vào ô đó
      if (targetSlot.IsEmpty)
      {
        targetSlot.SetItem(toUnequip, toUnequipCount, unequipUpgrade, unequipAffix);

        if (type == ItemType.Weapon)
        {
          equippedWeapon = null;
          equippedWeaponUpgradeLevel = 0;
          equippedWeaponAffix = null;
          OnEquipmentChanged?.Invoke(ItemType.Weapon, null);
          OnEquipmentUpgradeChanged?.Invoke(ItemType.Weapon, 0);
        }
        else if (type == ItemType.Armor)
        {
          equippedArmor = null;
          equippedArmorUpgradeLevel = 0;
          equippedArmorAffix = null;
          OnEquipmentChanged?.Invoke(ItemType.Armor, null);
          OnEquipmentUpgradeChanged?.Invoke(ItemType.Armor, 0);
        }
        else if (type == ItemType.Accessory)
        {
          if (equipSlotIndex == 1)
          {
            equippedAccessory2 = null;
            equippedAccessory2UpgradeLevel = 0;
            equippedAccessory2Affix = null;
          }
          else
          {
            equippedAccessory1 = null;
            equippedAccessory1UpgradeLevel = 0;
            equippedAccessory1Affix = null;
          }
          OnEquipmentChanged?.Invoke(ItemType.Accessory, null);
          OnEquipmentUpgradeChanged?.Invoke(ItemType.Accessory, 0);
        }
        else if (type == ItemType.Consumable)
        {
          equippedUsable = null;
          equippedUsableCount = 0;
          OnUsableChanged?.Invoke(null, 0);
          OnEquipmentChanged?.Invoke(ItemType.Consumable, null);
        }

        OnInventoryChanged?.Invoke();
        return true;
      }

      // 2. Nếu là Consumable và cùng loại item -> Gộp stack
      if (type == ItemType.Consumable && targetSlot.ItemData != null && targetSlot.ItemData.Id == toUnequip.Id && toUnequip.IsStackable)
      {
        int remainder = targetSlot.AddQuantity(toUnequipCount);
        if (remainder > 0)
        {
          equippedUsableCount = remainder;
        }
        else
        {
          equippedUsable = null;
          equippedUsableCount = 0;
        }

        OnUsableChanged?.Invoke(equippedUsable, equippedUsableCount);
        OnEquipmentChanged?.Invoke(ItemType.Consumable, equippedUsable);
        OnInventoryChanged?.Invoke();
        return true;
      }

      // 3. Ô đích có một trang bị cùng loại -> Hoán đổi trang bị!
      if (targetSlot.ItemData != null && targetSlot.ItemData.ItemType == type)
      {
        ItemData newEquip = targetSlot.ItemData;
        int newQty = targetSlot.Quantity;
        int newUpgrade = targetSlot.UpgradeLevel;
        targetSlot.EnsureAffixData();
        EquipmentAffixData newAffix = targetSlot.AffixData;

        targetSlot.SetItem(toUnequip, toUnequipCount, unequipUpgrade, unequipAffix);

        if (type == ItemType.Weapon)
        {
          equippedWeapon = newEquip;
          equippedWeaponUpgradeLevel = newUpgrade;
          equippedWeaponAffix = newAffix;
          OnEquipmentChanged?.Invoke(ItemType.Weapon, equippedWeapon);
          OnEquipmentUpgradeChanged?.Invoke(ItemType.Weapon, equippedWeaponUpgradeLevel);
        }
        else if (type == ItemType.Armor)
        {
          equippedArmor = newEquip;
          equippedArmorUpgradeLevel = newUpgrade;
          equippedArmorAffix = newAffix;
          OnEquipmentChanged?.Invoke(ItemType.Armor, equippedArmor);
          OnEquipmentUpgradeChanged?.Invoke(ItemType.Armor, equippedArmorUpgradeLevel);
        }
        else if (type == ItemType.Accessory)
        {
          if (equipSlotIndex == 1)
          {
            equippedAccessory2 = newEquip;
            equippedAccessory2UpgradeLevel = newUpgrade;
            equippedAccessory2Affix = newAffix;
          }
          else
          {
            equippedAccessory1 = newEquip;
            equippedAccessory1UpgradeLevel = newUpgrade;
            equippedAccessory1Affix = newAffix;
          }
          OnEquipmentChanged?.Invoke(ItemType.Accessory, newEquip);
          OnEquipmentUpgradeChanged?.Invoke(ItemType.Accessory, newUpgrade);
        }
        else if (type == ItemType.Consumable)
        {
          equippedUsable = newEquip;
          equippedUsableCount = newQty;
          OnUsableChanged?.Invoke(equippedUsable, equippedUsableCount);
          OnEquipmentChanged?.Invoke(ItemType.Consumable, equippedUsable);
        }

        OnInventoryChanged?.Invoke();
        AudioManager.Instance?.PlayUIEquip();
        return true;
      }

      // 4. Ô đích chứa vật phẩm không phù hợp (Potion, Material...) -> Báo không thể hoán đổi vào ô đó
      Debug.LogWarning($"[Inventory] Không thể tháo {type} vào ô chứa {targetSlot.ItemData?.ItemName}!");
      return false;
    }

    /// <summary>
    /// Trang bị một món đồ từ túi đồ
    /// </summary>
    public bool Equip(ItemData item, int preferredAccessorySlot = -1)
    {
      if (item == null) return false;
      if (item.ItemType != ItemType.Weapon && item.ItemType != ItemType.Armor && item.ItemType != ItemType.Consumable && item.ItemType != ItemType.Accessory) return false;

      // Tìm vị trí món đồ trong túi
      int slotIdx = -1;
      for (int i = 0; i < slots.Count; i++)
      {
        if (!slots[i].IsEmpty && slots[i].ItemData == item)
        {
          slotIdx = i;
          break;
        }
      }

      if (slotIdx == -1) return false;

      return EquipFromSlot(slotIdx, preferredAccessorySlot);
    }

    /// <summary>
    /// Tháo trang bị đưa về túi đồ
    /// </summary>
    public bool Unequip(ItemType type, int equipSlotIndex = 0)
    {
      ItemData toUnequip = null;
      int toUnequipCount = 1;

      switch (type)
      {
        case ItemType.Weapon:
          toUnequip = equippedWeapon;
          break;
        case ItemType.Armor:
          toUnequip = equippedArmor;
          break;
        case ItemType.Accessory:
          toUnequip = (equipSlotIndex == 1) ? equippedAccessory2 : equippedAccessory1;
          break;
        case ItemType.Consumable:
          toUnequip = equippedUsable;
          toUnequipCount = equippedUsableCount;
          break;
      }

      if (toUnequip == null || toUnequipCount <= 0) return false;

      int unequipUpgrade = (type == ItemType.Weapon) ? equippedWeaponUpgradeLevel :
                           (type == ItemType.Armor ? equippedArmorUpgradeLevel :
                           (type == ItemType.Accessory ? (equipSlotIndex == 1 ? equippedAccessory2UpgradeLevel : equippedAccessory1UpgradeLevel) : 0));
      EquipmentAffixData unequipAffix = (type == ItemType.Weapon) ? equippedWeaponAffix :
                                        (type == ItemType.Armor ? equippedArmorAffix :
                                        (type == ItemType.Accessory ? (equipSlotIndex == 1 ? equippedAccessory2Affix : equippedAccessory1Affix) : null));

      // Thử thêm vào túi đồ (tự động gộp stack nếu là consumable stackable hoặc tìm ô trống, bảo tồn cấp và affix)
      if (AddItem(toUnequip, toUnequipCount, out int remainder, notifyPickup: false, allowRefillEquippedUsable: false, upgradeLevel: unequipUpgrade, affixData: unequipAffix))
      {
        if (remainder <= 0)
        {
          if (type == ItemType.Weapon)
          {
            equippedWeapon = null;
            equippedWeaponUpgradeLevel = 0;
            equippedWeaponAffix = null;
            OnEquipmentChanged?.Invoke(ItemType.Weapon, null);
            OnEquipmentUpgradeChanged?.Invoke(ItemType.Weapon, 0);
          }
          else if (type == ItemType.Armor)
          {
            equippedArmor = null;
            equippedArmorUpgradeLevel = 0;
            equippedArmorAffix = null;
            OnEquipmentChanged?.Invoke(ItemType.Armor, null);
            OnEquipmentUpgradeChanged?.Invoke(ItemType.Armor, 0);
          }
          else if (type == ItemType.Accessory)
          {
            if (equipSlotIndex == 1)
            {
              equippedAccessory2 = null;
              equippedAccessory2UpgradeLevel = 0;
              equippedAccessory2Affix = null;
            }
            else
            {
              equippedAccessory1 = null;
              equippedAccessory1UpgradeLevel = 0;
              equippedAccessory1Affix = null;
            }
            OnEquipmentChanged?.Invoke(ItemType.Accessory, null);
            OnEquipmentUpgradeChanged?.Invoke(ItemType.Accessory, 0);
          }
          else if (type == ItemType.Consumable)
          {
            equippedUsable = null;
            equippedUsableCount = 0;
            OnUsableChanged?.Invoke(null, 0);
            OnEquipmentChanged?.Invoke(ItemType.Consumable, null);
          }

          OnInventoryChanged?.Invoke();
          AudioManager.Instance?.PlayUIEquip();
          return true;
        }
        else
        {
          if (type == ItemType.Consumable)
          {
            equippedUsableCount = remainder;
            OnUsableChanged?.Invoke(equippedUsable, equippedUsableCount);
            OnEquipmentChanged?.Invoke(ItemType.Consumable, equippedUsable);
          }
          Debug.LogWarning("[Inventory] Túi đồ không đủ chỗ chứa toàn bộ!");
          return false;
        }
      }

      Debug.LogWarning("[Inventory] Túi đồ đã đầy, không thể tháo trang bị!");
      return false;
    }

    // =========================================================================
    // 3. SỬ DỤNG VẬT PHẨM TIÊU HAO (USE CONSUMABLES)
    // =========================================================================

    private bool ApplyConsumableEffects(ItemData item, out string failureReason)
    {
      failureReason = string.Empty;
      if (item == null || item.ItemType != ItemType.Consumable) return false;

      if (cachedPlayerHealth == null || cachedPlayerStats == null || cachedPlayerCombat == null)
      {
        CachePlayerReferences();
      }

      bool hasAppliedAnyEffect = false;

      // 1. Bình hồi máu (Small Health Potion 50 HP, Large Health Potion 120 HP)
      if (item.HealAmount > 0f)
      {
        if (cachedPlayerHealth != null)
        {
          if (cachedPlayerHealth.CurrentHealth >= cachedPlayerHealth.MaxHealth)
          {
            failureReason = "Máu của bạn đã đầy!";
            return false;
          }
          cachedPlayerHealth.Heal(item.HealAmount);
          if (cachedPlayerFeedback != null) cachedPlayerFeedback.PlayHealingVfx();
          else cachedPlayerHealth.GetComponent<PlayerFeedback>()?.PlayHealingVfx();
          hasAppliedAnyEffect = true;
          Debug.Log($"[Inventory] Đã dùng {item.ItemName}, hồi phục {item.HealAmount} HP!");
        }
      }

      // 2. Thuốc Tăng Giáp Phòng Thủ (Ironbark Brew: +20 DEF trong 30s)
      if (item.BonusDefense > 0f && cachedPlayerHealth != null)
      {
        cachedPlayerHealth.TriggerTemporaryDefenseBoost(item.BonusDefense, 30f);
        hasAppliedAnyEffect = true;
        Debug.Log($"[Inventory] Đã dùng {item.ItemName}, tăng +{item.BonusDefense} DEF trong 30s!");
      }

      // 3. Rượu Cuồng Nộ (Berserker Draught: +20 ATK & +15% Tốc Đánh trong 25s)
      if (item.BonusAttack > 0f && cachedPlayerCombat != null)
      {
        cachedPlayerCombat.TriggerTemporaryAttackBoost(item.BonusAttack, 25f, 15f);
        hasAppliedAnyEffect = true;
        Debug.Log($"[Inventory] Đã dùng {item.ItemName}, tăng +{item.BonusAttack} ATK & +15% Tốc Đánh trong 25s!");
      }

      // 4. Tiên Dược Thể Lực (Stamina Elixir: Hồi tức thì 80 Thể lực, +50% Tốc độ hồi & +15% Tốc chạy trong 15s)
      if (item.BonusStamina > 0f || (!string.IsNullOrEmpty(item.Id) && item.Id.Contains("stamina")))
      {
        if (cachedPlayerStats != null)
        {
          bool isStaminaFull = cachedPlayerStats.CurrentStamina >= cachedPlayerStats.MaxStamina;
          bool hasSpeedBoost = cachedPlayerController != null && cachedPlayerController.HasTemporarySpeedBoost;
          if (isStaminaFull && hasSpeedBoost)
          {
            failureReason = "Thể lực và tốc độ của bạn đang ở mức tối đa!";
            return false;
          }

          cachedPlayerStats.RestoreStamina(80f);
          cachedPlayerStats.TriggerTemporaryStaminaRegenBoost(1.5f, 15f);
          if (cachedPlayerController != null)
          {
            cachedPlayerController.TriggerTemporarySpeedBoost(15f, 15f);
          }
          hasAppliedAnyEffect = true;
          Debug.Log($"[Inventory] Đã dùng {item.ItemName}, hồi +80 Thể Lực & tăng tốc độ di chuyển/hồi phục trong 15s!");
        }
      }

      // 5. Mật Năng Lượng (Spirit Nectar: Nạp tức thì +120 Spirit - đủ dùng 2 lần chiêu E hoặc 1 lần chiêu AOE Q)
      if (!string.IsNullOrEmpty(item.Id) && item.Id.Contains("spirit"))
      {
        if (cachedPlayerStats != null)
        {
          if (cachedPlayerStats.CurrentSpirit >= cachedPlayerStats.MaxSpirit)
          {
            failureReason = "Thần lực (Spirit) của bạn đã đầy (200/200)!";
            return false;
          }

          cachedPlayerStats.GainSpirit(120f);
          hasAppliedAnyEffect = true;
          Debug.Log($"[Inventory] Đã dùng {item.ItemName}, nạp tức thì +120 Thần Lực (Spirit)!");
        }
      }

      return hasAppliedAnyEffect;
    }

    public bool UseItem(ItemData item)
    {
      if (item == null || item.ItemType != ItemType.Consumable) return false;

      if (IsConsumableOnCooldown)
      {
        AudioManager.Instance?.PlayUIDisabledClick();
        Debug.Log("[Inventory] Bình thuốc đang trong thời gian hồi chiêu!");
        return false;
      }

      if (!ApplyConsumableEffects(item, out string failReason))
      {
        AudioManager.Instance?.PlayUIDisabledClick();
        if (!string.IsNullOrEmpty(failReason)) Debug.Log($"[Inventory] {failReason}");
        return false;
      }

      // Trừ 1 vật phẩm khỏi túi đồ
      RemoveItem(item, 1);
      TriggerConsumableCooldown();
      AudioManager.Instance?.PlayUIPotionUse();
      return true;
    }

    /// <summary>
    /// Sử dụng bình thuốc đang trang bị ở ô UsableSlot (qua phím tắt C hoặc click UI)
    /// </summary>
    public bool UseEquippedUsable()
    {
      if (equippedUsable == null || equippedUsableCount <= 0)
      {
        AudioManager.Instance?.PlayUIDisabledClick();
        Debug.Log("[Inventory] Chưa trang bị bình thuốc vào ô UsableSlot!");
        return false;
      }

      if (IsConsumableOnCooldown)
      {
        AudioManager.Instance?.PlayUIDisabledClick();
        Debug.Log("[Inventory] Bình thuốc đang trong thời gian hồi chiêu!");
        return false;
      }

      if (!ApplyConsumableEffects(equippedUsable, out string failReason))
      {
        AudioManager.Instance?.PlayUIDisabledClick();
        if (!string.IsNullOrEmpty(failReason)) Debug.Log($"[Inventory] {failReason}");
        return false;
      }

      equippedUsableCount--;
      if (equippedUsableCount <= 0)
      {
        equippedUsable = null;
        equippedUsableCount = 0;
      }

      TriggerConsumableCooldown();
      OnUsableChanged?.Invoke(equippedUsable, equippedUsableCount);
      OnEquipmentChanged?.Invoke(ItemType.Consumable, equippedUsable);
      OnUsableUsed?.Invoke();
      AudioManager.Instance?.PlayUIPotionUse();
      return true;
    }

    public void TriggerConsumableCooldown()
    {
      consumableCooldownTimer = consumableGlobalCooldown;
      OnConsumableCooldownUpdated?.Invoke(consumableCooldownTimer, consumableGlobalCooldown);
    }

    // =========================================================================
    // 4. VỨT ĐỒ RA THẾ GIỚI (DROP ITEM)
    // =========================================================================

    public bool DropItem(int slotIndex, int count = 1)
    {
      if (slotIndex < 0 || slotIndex >= slots.Count) return false;
      if (slots[slotIndex].IsEmpty) return false;

      ItemData item = slots[slotIndex].ItemData;
      int dropCount = Mathf.Min(count, slots[slotIndex].Quantity);
      int upLevel = slots[slotIndex].UpgradeLevel;
      EquipmentAffixData affix = slots[slotIndex].AffixData;

      // Trừ số lượng trong túi
      slots[slotIndex].RemoveQuantity(dropCount);
      OnInventoryChanged?.Invoke();

      // Sinh model rơi ra đất trước mặt nhân vật nếu có prefab
      SpawnWorldDrop(item, dropCount, upLevel, affix);
      return true;
    }

    private void SpawnWorldDrop(ItemData item, int count, int upgradeLevel = 0, EquipmentAffixData affix = null)
    {
      if (item == null || count <= 0) return;

      if (cachedPlayerTransform == null)
      {
        CachePlayerReferences();
      }

      Vector3 spawnOrigin = Vector3.zero;
      Vector3 forward = Vector3.forward;

      if (cachedPlayerTransform != null)
      {
        forward = cachedPlayerTransform.forward;
        // Xuất phát từ tầm ngực người chơi (1.0m) hơi chếch về trước (0.4m)
        spawnOrigin = cachedPlayerTransform.position + Vector3.up * 1.0f + forward * 0.4f;
      }
      else
      {
        spawnOrigin = transform.position + Vector3.up * 1.0f + Vector3.forward * 0.4f;
      }

      // Xác định Prefab rơi đồ: Ưu tiên WorldModelPrefab
      GameObject prefabToSpawn = item.WorldModelPrefab;
      if (prefabToSpawn == null)
      {
        prefabToSpawn = Resources.Load<GameObject>("WorldItemPickup");
      }
#if UNITY_EDITOR
      if (prefabToSpawn == null)
      {
        prefabToSpawn = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/RPG/WorldItemPickup.prefab");
      }
#endif

      if (prefabToSpawn == null)
      {
        Debug.LogWarning($"[Inventory] Không tìm thấy prefab rơi đồ cho {item.ItemName}!");
        return;
      }

      // Tính điểm tiếp đất an toàn ở phía trước mặt Player (quét cản tường và sàn)
      Vector3 targetGroundPos = CalculateDropLandingPosition(spawnOrigin, forward);

      // Sinh GameObject tại điểm xuất phát
      GameObject dropObj = Instantiate(prefabToSpawn, spawnOrigin, Quaternion.identity);

      // Đảm bảo có component WorldItemPickup
      var pickup = dropObj.GetComponent<WorldItemPickup>();
      if (pickup == null)
      {
        pickup = dropObj.AddComponent<WorldItemPickup>();
      }

      // Khởi tạo quỹ đạo búng nảy Parabol, hào quang Rarity và tương tác nhặt đồ
      pickup.Initialize(item, count, targetGroundPos, arcHeight: 0.95f, duration: 0.45f, upgrade: upgradeLevel, affix: affix);
    }

    /// <summary>
    /// Tính toán điểm tiếp đất an toàn ở phía trước mặt Player (quét cản tường và sàn)
    /// </summary>
    private Vector3 CalculateDropLandingPosition(Vector3 spawnOrigin, Vector3 forward)
    {
      Vector3 playerPos = cachedPlayerTransform != null ? cachedPlayerTransform.position : transform.position;
      float dropDist = 1.5f;

      // 1. Quét cản tường ngang bằng Raycast để không rơi xuyên qua hoặc kẹt vào trong tường
      int defaultLayer = LayerMask.NameToLayer("Default");
      int obstacleLayer = LayerMask.NameToLayer("Obstacle");
      int wallMask = (1 << defaultLayer);
      if (obstacleLayer >= 0) wallMask |= (1 << obstacleLayer);

      Vector3 rayStart = playerPos + Vector3.up * 0.6f;
      if (Physics.Raycast(rayStart, forward, out RaycastHit wallHit, dropDist + 0.35f, wallMask, QueryTriggerInteraction.Ignore))
      {
        dropDist = Mathf.Max(0.5f, wallHit.distance - 0.35f);
      }

      // Thêm độ lệch ngang nhẹ ngẫu nhiên (±0.15m) để nếu vứt liên tiếp nhiều món thì không đè khít lên nhau
      Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
      float sideOffset = UnityEngine.Random.Range(-0.15f, 0.15f);
      Vector3 targetPos = playerPos + forward * dropDist + right * sideOffset;

      // 2. Raycast kiểm tra mặt sàn thực tế
      int navFloorLayer = LayerMask.NameToLayer("NavMessFloor");
      int terrainLayer = LayerMask.NameToLayer("Terrain");
      int groundMask = (1 << defaultLayer);
      if (navFloorLayer >= 0) groundMask |= (1 << navFloorLayer);
      if (terrainLayer >= 0) groundMask |= (1 << terrainLayer);

      RaycastHit[] hits = Physics.RaycastAll(targetPos + Vector3.up * 1.5f, Vector3.down, 4.0f, groundMask, QueryTriggerInteraction.Ignore);
      float bestFloorY = playerPos.y;
      bool foundGround = false;
      float closestDist = float.MaxValue;

      for (int i = 0; i < hits.Length; i++)
      {
        var h = hits[i];
        if (h.collider == null) continue;
        if (h.collider.CompareTag("Player") || h.collider.CompareTag("Enemy")) continue;
        if (h.normal.y >= 0.55f && h.distance < closestDist)
        {
          closestDist = h.distance;
          bestFloorY = h.point.y;
          foundGround = true;
        }
      }

      if (foundGround)
      {
        targetPos.y = bestFloorY + 0.12f;
      }
      else
      {
        targetPos.y = playerPos.y + 0.12f;
      }

      return targetPos;
    }

    // =========================================================================
    // 5. TIỀN TỆ (GOLD)
    // =========================================================================

    public void AddGold(int amount)
    {
      if (amount <= 0) return;
      currentGold += amount;
      OnGoldChanged?.Invoke(currentGold);
    }

    public bool SpendGold(int amount)
    {
      if (amount <= 0) return true;
      if (currentGold < amount) return false;

      currentGold -= amount;
      OnGoldChanged?.Invoke(currentGold);
      return true;
    }

    public void SetGold(int amount)
    {
      currentGold = Mathf.Max(0, amount);
      OnGoldChanged?.Invoke(currentGold);
    }

    private static EquipmentAffixData NormalizeLoadedAffix(EquipmentAffixData affix, ItemData item)
    {
      if (affix == null || item == null || !item.IsEquipment) return null;

      bool hasMainStat = affix.rolledAttack > 0f || affix.rolledDefense > 0f || affix.rolledHealth > 0f || affix.rolledMainStat > 0f;
      bool hasSubStats = affix.subStats != null && affix.subStats.Count > 0;
      bool hasEnchantments = affix.enchantments != null && affix.enchantments.Count > 0;

      // JsonUtility biến các field reference null trong JSON thành object rỗng; trả về null để không ghi đè chỉ số gốc
      return (hasMainStat || hasSubStats || hasEnchantments) ? affix : null;
    }

    /// <summary>
    /// Khôi phục toàn bộ trạng thái túi đồ và trang bị từ dữ liệu SaveData
    /// </summary>
    public void RestoreInventoryFromSave(InfiniteLabyrinth.Save.SaveData data, Func<string, ItemData> itemResolver)
    {
      if (data == null) return;

      currentGold = Mathf.Max(0, data.currentGold);
      OnGoldChanged?.Invoke(currentGold);

      // 1. Khôi phục các ô trang bị
      equippedWeapon = (data.equippedWeapon != null && !string.IsNullOrEmpty(data.equippedWeapon.itemId)) 
        ? itemResolver(data.equippedWeapon.itemId) : null;
      equippedWeaponUpgradeLevel = (equippedWeapon != null && data.equippedWeapon != null) ? data.equippedWeapon.upgradeLevel : 0;
      equippedWeaponAffix = (equippedWeapon != null && data.equippedWeapon != null)
        ? NormalizeLoadedAffix(data.equippedWeapon.affixData, equippedWeapon) : null;

      equippedArmor = (data.equippedArmor != null && !string.IsNullOrEmpty(data.equippedArmor.itemId)) 
        ? itemResolver(data.equippedArmor.itemId) : null;
      equippedArmorUpgradeLevel = (equippedArmor != null && data.equippedArmor != null) ? data.equippedArmor.upgradeLevel : 0;
      equippedArmorAffix = (equippedArmor != null && data.equippedArmor != null)
        ? NormalizeLoadedAffix(data.equippedArmor.affixData, equippedArmor) : null;

      equippedAccessory1 = (data.equippedAccessory1 != null && !string.IsNullOrEmpty(data.equippedAccessory1.itemId)) 
        ? itemResolver(data.equippedAccessory1.itemId) : null;
      equippedAccessory1UpgradeLevel = (equippedAccessory1 != null && data.equippedAccessory1 != null) ? data.equippedAccessory1.upgradeLevel : 0;
      equippedAccessory1Affix = (equippedAccessory1 != null && data.equippedAccessory1 != null)
        ? NormalizeLoadedAffix(data.equippedAccessory1.affixData, equippedAccessory1) : null;

      equippedAccessory2 = (data.equippedAccessory2 != null && !string.IsNullOrEmpty(data.equippedAccessory2.itemId)) 
        ? itemResolver(data.equippedAccessory2.itemId) : null;
      equippedAccessory2UpgradeLevel = (equippedAccessory2 != null && data.equippedAccessory2 != null) ? data.equippedAccessory2.upgradeLevel : 0;
      equippedAccessory2Affix = (equippedAccessory2 != null && data.equippedAccessory2 != null)
        ? NormalizeLoadedAffix(data.equippedAccessory2.affixData, equippedAccessory2) : null;

      equippedUsable = (data.equippedUsable != null && !string.IsNullOrEmpty(data.equippedUsable.itemId)) 
        ? itemResolver(data.equippedUsable.itemId) : null;
      equippedUsableCount = Mathf.Max(0, data.equippedUsableCount);

      // 2. Khôi phục danh sách ô chứa đồ (Slots)
      if (slots == null || slots.Count < maxCapacity)
      {
        slots = new List<InventorySlot>(maxCapacity);
        for (int i = 0; i < maxCapacity; i++) slots.Add(new InventorySlot());
      }
      else
      {
        for (int i = 0; i < slots.Count; i++) slots[i].Clear();
      }

      if (data.inventorySlots != null)
      {
        foreach (var savedSlot in data.inventorySlots)
        {
          if (savedSlot.slotIndex >= 0 && savedSlot.slotIndex < slots.Count && !string.IsNullOrEmpty(savedSlot.itemId))
          {
            ItemData it = itemResolver(savedSlot.itemId);
            if (it != null && savedSlot.quantity > 0)
            {
              EquipmentAffixData normalizedAffix = NormalizeLoadedAffix(savedSlot.affixData, it);
              slots[savedSlot.slotIndex].SetItem(it, savedSlot.quantity, savedSlot.upgradeLevel, normalizedAffix);
            }
          }
        }
      }

      // 3. Thông báo cho UI và các hệ thống liên quan
      OnEquipmentChanged?.Invoke(ItemType.Weapon, equippedWeapon);
      OnEquipmentUpgradeChanged?.Invoke(ItemType.Weapon, equippedWeaponUpgradeLevel);
      OnEquipmentChanged?.Invoke(ItemType.Armor, equippedArmor);
      OnEquipmentUpgradeChanged?.Invoke(ItemType.Armor, equippedArmorUpgradeLevel);
      OnEquipmentChanged?.Invoke(ItemType.Accessory, equippedAccessory1);
      OnEquipmentChanged?.Invoke(ItemType.Accessory, equippedAccessory2);
      OnUsableChanged?.Invoke(equippedUsable, equippedUsableCount);
      OnEquipmentChanged?.Invoke(ItemType.Consumable, equippedUsable);

      OnInventoryChanged?.Invoke();

      // Cập nhật máu / thể lực tối đa từ trang bị mới nạp
      if (InfiniteLabyrinth.Progression.PlayerProgression.HasInstance)
      {
        InfiniteLabyrinth.Progression.PlayerProgression.Instance.ApplyStatsToPlayer();
      }
    }

    /// <summary>
    /// Đặt lại toàn bộ túi đồ về trạng thái ban đầu của Tân Binh khi bắt đầu New Game
    /// </summary>
    public void ResetToDefault()
    {
      currentGold = initialGold;
      OnGoldChanged?.Invoke(currentGold);

      equippedWeapon = null;
      equippedWeaponUpgradeLevel = 0;
      equippedWeaponAffix = null;

      equippedArmor = null;
      equippedArmorUpgradeLevel = 0;
      equippedArmorAffix = null;

      equippedAccessory1 = null;
      equippedAccessory1UpgradeLevel = 0;
      equippedAccessory1Affix = null;

      equippedAccessory2 = null;
      equippedAccessory2UpgradeLevel = 0;
      equippedAccessory2Affix = null;

      equippedUsable = null;
      equippedUsableCount = 0;

      if (slots == null) slots = new List<InventorySlot>(maxCapacity);
      for (int i = 0; i < slots.Count; i++) slots[i].Clear();

      InitializeInventory();

      OnEquipmentChanged?.Invoke(ItemType.Weapon, equippedWeapon);
      OnEquipmentUpgradeChanged?.Invoke(ItemType.Weapon, equippedWeaponUpgradeLevel);
      OnEquipmentChanged?.Invoke(ItemType.Armor, equippedArmor);
      OnEquipmentUpgradeChanged?.Invoke(ItemType.Armor, equippedArmorUpgradeLevel);
      OnEquipmentChanged?.Invoke(ItemType.Accessory, equippedAccessory1);
      OnEquipmentChanged?.Invoke(ItemType.Accessory, equippedAccessory2);
      OnUsableChanged?.Invoke(equippedUsable, equippedUsableCount);
      OnEquipmentChanged?.Invoke(ItemType.Consumable, equippedUsable);

      OnInventoryChanged?.Invoke();

      if (InfiniteLabyrinth.Progression.PlayerProgression.HasInstance)
      {
        InfiniteLabyrinth.Progression.PlayerProgression.Instance.ApplyStatsToPlayer();
      }
    }

    // =========================================================================
    // 6. TÍNH TOÁN CHỈ SỐ TỔNG (TOTAL BONUS STATS)
    // =========================================================================

    private float GetAccessoryStat(ItemData item, int upgradeLevel, EquipmentAffixData affix, SubStatType statType)
    {
      if (item == null) return 0f;
      float total = 0f;

      if (affix != null)
      {
        if (affix.mainStatType == statType && affix.rolledMainStat > 0f)
        {
          total += affix.GetMainStatValue(upgradeLevel);
        }
        total += affix.GetSubStatValue(statType, upgradeLevel);
      }
      else
      {
        switch (statType)
        {
          case SubStatType.AttackBonus: total += item.BonusAttack; break;
          case SubStatType.DefenseBonus: total += item.BonusDefense; break;
          case SubStatType.HealthBonus: total += item.BonusHealth; break;
          case SubStatType.MaxStamina: total += item.BonusStamina; break;
          case SubStatType.CritRate: total += item.BonusCritRate; break;
          case SubStatType.CritDamage: total += item.BonusCritDamage; break;
          case SubStatType.Lifesteal: total += item.BonusLifesteal; break;
          case SubStatType.SpiritCostReduction: total += item.SpiritCostReduction; break;
          case SubStatType.StaminaCostReduction: total += item.StaminaCostReduction; break;
          case SubStatType.SpiritGainBonus: total += item.SpiritGainBonus; break;
          case SubStatType.MoveSpeedBonus: total += item.MoveSpeedBonus; break;
        }
        if (upgradeLevel > 0 && total > 0f)
        {
          total = BlacksmithUpgradeConfig.CalculateUpgradedSubStat(total, upgradeLevel);
        }
      }

      return total;
    }

    public float GetTotalAttackBonus()
    {
      float bonus = 0f;
      if (equippedWeapon != null)
      {
        float baseAtk = (equippedWeaponAffix != null && equippedWeaponAffix.rolledAttack > 0f) ? equippedWeaponAffix.rolledAttack : equippedWeapon.BonusAttack;
        bonus += BlacksmithUpgradeConfig.CalculateUpgradedAttack(baseAtk, equippedWeaponUpgradeLevel);
        if (equippedWeaponAffix != null) bonus += equippedWeaponAffix.GetSubStatValue(SubStatType.AttackBonus, equippedWeaponUpgradeLevel);
      }
      if (equippedArmor != null)
      {
        bonus += equippedArmor.BonusAttack;
        if (equippedArmorAffix != null) bonus += equippedArmorAffix.GetSubStatValue(SubStatType.AttackBonus, equippedArmorUpgradeLevel);
      }
      bonus += GetAccessoryStat(equippedAccessory1, equippedAccessory1UpgradeLevel, equippedAccessory1Affix, SubStatType.AttackBonus);
      bonus += GetAccessoryStat(equippedAccessory2, equippedAccessory2UpgradeLevel, equippedAccessory2Affix, SubStatType.AttackBonus);
      return bonus;
    }

    public float GetTotalDefenseBonus()
    {
      float bonus = 0f;
      if (equippedArmor != null)
      {
        float baseDef = (equippedArmorAffix != null && (equippedArmorAffix.rolledDefense > 0f || equippedArmorAffix.rolledHealth > 0f))
          ? equippedArmorAffix.rolledDefense
          : equippedArmor.BonusDefense;
        if (baseDef > 0f)
        {
          bonus += BlacksmithUpgradeConfig.CalculateUpgradedDefense(baseDef, equippedArmorUpgradeLevel);
        }
        if (equippedArmorAffix != null) bonus += equippedArmorAffix.GetSubStatValue(SubStatType.DefenseBonus, equippedArmorUpgradeLevel);
      }
      if (equippedWeapon != null)
      {
        if (equippedWeapon.BonusDefense > 0f)
        {
          bonus += BlacksmithUpgradeConfig.CalculateUpgradedDefense(equippedWeapon.BonusDefense, equippedWeaponUpgradeLevel);
        }
        if (equippedWeaponAffix != null) bonus += equippedWeaponAffix.GetSubStatValue(SubStatType.DefenseBonus, equippedWeaponUpgradeLevel);
      }
      bonus += GetAccessoryStat(equippedAccessory1, equippedAccessory1UpgradeLevel, equippedAccessory1Affix, SubStatType.DefenseBonus);
      bonus += GetAccessoryStat(equippedAccessory2, equippedAccessory2UpgradeLevel, equippedAccessory2Affix, SubStatType.DefenseBonus);
      return bonus;
    }

    public float GetTotalHealthBonus()
    {
      float bonus = 0f;
      if (equippedArmor != null)
      {
        float baseHp = (equippedArmorAffix != null && (equippedArmorAffix.rolledDefense > 0f || equippedArmorAffix.rolledHealth > 0f))
          ? equippedArmorAffix.rolledHealth
          : equippedArmor.BonusHealth;
        if (baseHp > 0f)
        {
          bonus += BlacksmithUpgradeConfig.CalculateUpgradedHealth(baseHp, equippedArmorUpgradeLevel);
        }
        if (equippedArmorAffix != null) bonus += equippedArmorAffix.GetSubStatValue(SubStatType.HealthBonus, equippedArmorUpgradeLevel);
      }
      if (equippedWeapon != null)
      {
        if (equippedWeapon.BonusHealth > 0f)
        {
          bonus += BlacksmithUpgradeConfig.CalculateUpgradedHealth(equippedWeapon.BonusHealth, equippedWeaponUpgradeLevel);
        }
        if (equippedWeaponAffix != null) bonus += equippedWeaponAffix.GetSubStatValue(SubStatType.HealthBonus, equippedWeaponUpgradeLevel);
      }
      bonus += GetAccessoryStat(equippedAccessory1, equippedAccessory1UpgradeLevel, equippedAccessory1Affix, SubStatType.HealthBonus);
      bonus += GetAccessoryStat(equippedAccessory2, equippedAccessory2UpgradeLevel, equippedAccessory2Affix, SubStatType.HealthBonus);
      return bonus;
    }

    public float GetTotalStaminaBonus()
    {
      float bonus = 0f;
      if (equippedArmor != null)
      {
        bonus += equippedArmor.BonusStamina;
        if (equippedArmorAffix != null) bonus += equippedArmorAffix.GetSubStatValue(SubStatType.MaxStamina, equippedArmorUpgradeLevel);
      }
      if (equippedWeapon != null)
      {
        bonus += equippedWeapon.BonusStamina;
        if (equippedWeaponAffix != null) bonus += equippedWeaponAffix.GetSubStatValue(SubStatType.MaxStamina, equippedWeaponUpgradeLevel);
      }
      bonus += GetAccessoryStat(equippedAccessory1, equippedAccessory1UpgradeLevel, equippedAccessory1Affix, SubStatType.MaxStamina);
      bonus += GetAccessoryStat(equippedAccessory2, equippedAccessory2UpgradeLevel, equippedAccessory2Affix, SubStatType.MaxStamina);
      return bonus;
    }

    public float GetTotalCritRateBonus()
    {
      float bonus = 0f;
      if (equippedWeapon != null)
      {
        bonus += BlacksmithUpgradeConfig.CalculateUpgradedSubStat(equippedWeapon.BonusCritRate, equippedWeaponUpgradeLevel);
        if (equippedWeaponAffix != null) bonus += equippedWeaponAffix.GetSubStatValue(SubStatType.CritRate, equippedWeaponUpgradeLevel);
      }
      if (equippedArmor != null)
      {
        bonus += BlacksmithUpgradeConfig.CalculateUpgradedSubStat(equippedArmor.BonusCritRate, equippedArmorUpgradeLevel);
        if (equippedArmorAffix != null) bonus += equippedArmorAffix.GetSubStatValue(SubStatType.CritRate, equippedArmorUpgradeLevel);
      }
      bonus += GetAccessoryStat(equippedAccessory1, equippedAccessory1UpgradeLevel, equippedAccessory1Affix, SubStatType.CritRate);
      bonus += GetAccessoryStat(equippedAccessory2, equippedAccessory2UpgradeLevel, equippedAccessory2Affix, SubStatType.CritRate);
      return bonus;
    }

    public float GetTotalCritDamageBonus()
    {
      float bonus = 0f;
      if (equippedWeapon != null)
      {
        bonus += BlacksmithUpgradeConfig.CalculateUpgradedSubStat(equippedWeapon.BonusCritDamage, equippedWeaponUpgradeLevel);
        if (equippedWeaponAffix != null) bonus += equippedWeaponAffix.GetSubStatValue(SubStatType.CritDamage, equippedWeaponUpgradeLevel);
      }
      if (equippedArmor != null)
      {
        bonus += BlacksmithUpgradeConfig.CalculateUpgradedSubStat(equippedArmor.BonusCritDamage, equippedArmorUpgradeLevel);
        if (equippedArmorAffix != null) bonus += equippedArmorAffix.GetSubStatValue(SubStatType.CritDamage, equippedArmorUpgradeLevel);
      }
      bonus += GetAccessoryStat(equippedAccessory1, equippedAccessory1UpgradeLevel, equippedAccessory1Affix, SubStatType.CritDamage);
      bonus += GetAccessoryStat(equippedAccessory2, equippedAccessory2UpgradeLevel, equippedAccessory2Affix, SubStatType.CritDamage);
      return bonus;
    }

    public float GetTotalLifestealBonus()
    {
      float bonus = 0f;
      if (equippedWeapon != null)
      {
        bonus += BlacksmithUpgradeConfig.CalculateUpgradedSubStat(equippedWeapon.BonusLifesteal, equippedWeaponUpgradeLevel);
        if (equippedWeaponAffix != null) bonus += equippedWeaponAffix.GetSubStatValue(SubStatType.Lifesteal, equippedWeaponUpgradeLevel);
      }
      if (equippedArmor != null)
      {
        bonus += BlacksmithUpgradeConfig.CalculateUpgradedSubStat(equippedArmor.BonusLifesteal, equippedArmorUpgradeLevel);
        if (equippedArmorAffix != null) bonus += equippedArmorAffix.GetSubStatValue(SubStatType.Lifesteal, equippedArmorUpgradeLevel);
      }
      bonus += GetAccessoryStat(equippedAccessory1, equippedAccessory1UpgradeLevel, equippedAccessory1Affix, SubStatType.Lifesteal);
      bonus += GetAccessoryStat(equippedAccessory2, equippedAccessory2UpgradeLevel, equippedAccessory2Affix, SubStatType.Lifesteal);
      return bonus;
    }

    public float GetTotalSpiritCostReductionBonus()
    {
      float bonus = 0f;
      if (equippedWeapon != null)
      {
        bonus += equippedWeapon.SpiritCostReduction;
        if (equippedWeaponAffix != null) bonus += equippedWeaponAffix.GetSubStatValue(SubStatType.SpiritCostReduction, equippedWeaponUpgradeLevel);
      }
      if (equippedArmor != null)
      {
        bonus += equippedArmor.SpiritCostReduction;
        if (equippedArmorAffix != null) bonus += equippedArmorAffix.GetSubStatValue(SubStatType.SpiritCostReduction, equippedArmorUpgradeLevel);
      }
      bonus += GetAccessoryStat(equippedAccessory1, equippedAccessory1UpgradeLevel, equippedAccessory1Affix, SubStatType.SpiritCostReduction);
      bonus += GetAccessoryStat(equippedAccessory2, equippedAccessory2UpgradeLevel, equippedAccessory2Affix, SubStatType.SpiritCostReduction);
      return Mathf.Clamp(bonus, 0f, 60f); // Tối đa giảm 60%
    }

    public float GetTotalStaminaCostReductionBonus()
    {
      float bonus = 0f;
      if (equippedWeapon != null)
      {
        bonus += equippedWeapon.StaminaCostReduction;
        if (equippedWeaponAffix != null) bonus += equippedWeaponAffix.GetSubStatValue(SubStatType.StaminaCostReduction, equippedWeaponUpgradeLevel);
      }
      if (equippedArmor != null)
      {
        bonus += equippedArmor.StaminaCostReduction;
        if (equippedArmorAffix != null) bonus += equippedArmorAffix.GetSubStatValue(SubStatType.StaminaCostReduction, equippedArmorUpgradeLevel);
      }
      bonus += GetAccessoryStat(equippedAccessory1, equippedAccessory1UpgradeLevel, equippedAccessory1Affix, SubStatType.StaminaCostReduction);
      bonus += GetAccessoryStat(equippedAccessory2, equippedAccessory2UpgradeLevel, equippedAccessory2Affix, SubStatType.StaminaCostReduction);
      return Mathf.Clamp(bonus, 0f, 60f); // Tối đa giảm 60%
    }

    public float GetTotalSpiritGainBonus()
    {
      float bonus = 0f;
      if (equippedWeapon != null)
      {
        bonus += equippedWeapon.SpiritGainBonus;
        if (equippedWeaponAffix != null) bonus += equippedWeaponAffix.GetSubStatValue(SubStatType.SpiritGainBonus, equippedWeaponUpgradeLevel);
      }
      if (equippedArmor != null)
      {
        bonus += equippedArmor.SpiritGainBonus;
        if (equippedArmorAffix != null) bonus += equippedArmorAffix.GetSubStatValue(SubStatType.SpiritGainBonus, equippedArmorUpgradeLevel);
      }
      bonus += GetAccessoryStat(equippedAccessory1, equippedAccessory1UpgradeLevel, equippedAccessory1Affix, SubStatType.SpiritGainBonus);
      bonus += GetAccessoryStat(equippedAccessory2, equippedAccessory2UpgradeLevel, equippedAccessory2Affix, SubStatType.SpiritGainBonus);
      return bonus;
    }

    public float GetTotalMoveSpeedBonus()
    {
      float bonus = 0f;
      if (equippedWeapon != null)
      {
        bonus += equippedWeapon.MoveSpeedBonus;
        if (equippedWeaponAffix != null) bonus += equippedWeaponAffix.GetSubStatValue(SubStatType.MoveSpeedBonus, equippedWeaponUpgradeLevel);
      }
      if (equippedArmor != null)
      {
        bonus += equippedArmor.MoveSpeedBonus;
        if (equippedArmorAffix != null) bonus += equippedArmorAffix.GetSubStatValue(SubStatType.MoveSpeedBonus, equippedArmorUpgradeLevel);
      }
      bonus += GetAccessoryStat(equippedAccessory1, equippedAccessory1UpgradeLevel, equippedAccessory1Affix, SubStatType.MoveSpeedBonus);
      bonus += GetAccessoryStat(equippedAccessory2, equippedAccessory2UpgradeLevel, equippedAccessory2Affix, SubStatType.MoveSpeedBonus);
      return Mathf.Clamp(bonus, -50f, 100f);
    }

    public bool HasEnchantment(EnchantmentType type)
    {
      if (equippedWeapon != null && equippedWeaponAffix != null && equippedWeaponAffix.HasEnchantment(type)) return true;
      if (equippedArmor != null && equippedArmorAffix != null && equippedArmorAffix.HasEnchantment(type)) return true;
      if (equippedAccessory1 != null && equippedAccessory1Affix != null && equippedAccessory1Affix.HasEnchantment(type)) return true;
      if (equippedAccessory2 != null && equippedAccessory2Affix != null && equippedAccessory2Affix.HasEnchantment(type)) return true;
      return false;
    }

    public List<InventorySlot> GetSlotsByCategory(ItemType category)
    {
      var result = new List<InventorySlot>();
      for (int i = 0; i < slots.Count; i++)
      {
        if (!slots[i].IsEmpty && slots[i].ItemData.ItemType == category)
        {
          result.Add(slots[i]);
        }
      }
      return result;
    }

    // =========================================================================
    // 7. HỆ THỐNG CƯỜNG HÓA LÒ RÈN (BLACKSMITH UPGRADE)
    // =========================================================================

    /// <summary>
    /// Nâng cấp 1 ô trong túi đồ thêm 1 bậc (+1 đến +5)
    /// </summary>
    public bool UpgradeSlot(int slotIndex)
    {
      if (slotIndex < 0 || slotIndex >= slots.Count) return false;
      var slot = slots[slotIndex];
      if (slot.IsEmpty || slot.UpgradeLevel >= 5) return false;
      if (slot.ItemData.ItemType != ItemType.Weapon && slot.ItemData.ItemType != ItemType.Armor && slot.ItemData.ItemType != ItemType.Accessory) return false;

      slot.SetUpgradeLevel(slot.UpgradeLevel + 1);
      OnInventoryChanged?.Invoke();
      AudioManager.Instance?.PlayUIUpgradeAnvil();
      return true;
    }

    /// <summary>
    /// Nâng cấp trang bị đang mặc trên người (Weapon/Armor/Accessory) thêm 1 bậc (+1 đến +5)
    /// </summary>
    public bool UpgradeEquipped(ItemType type, int slotIndex = 0)
    {
      if (type == ItemType.Weapon && equippedWeapon != null && equippedWeaponUpgradeLevel < 5)
      {
        equippedWeaponUpgradeLevel++;
        equippedWeaponAffix?.UpdateEnchantmentUnlocks(equippedWeaponUpgradeLevel);
        OnEquipmentChanged?.Invoke(ItemType.Weapon, equippedWeapon);
        OnEquipmentUpgradeChanged?.Invoke(ItemType.Weapon, equippedWeaponUpgradeLevel);
        OnInventoryChanged?.Invoke();
        return true;
      }
      if (type == ItemType.Armor && equippedArmor != null && equippedArmorUpgradeLevel < 5)
      {
        equippedArmorUpgradeLevel++;
        equippedArmorAffix?.UpdateEnchantmentUnlocks(equippedArmorUpgradeLevel);
        OnEquipmentChanged?.Invoke(ItemType.Armor, equippedArmor);
        OnEquipmentUpgradeChanged?.Invoke(ItemType.Armor, equippedArmorUpgradeLevel);
        OnInventoryChanged?.Invoke();
        return true;
      }
      if (type == ItemType.Accessory)
      {
        if (slotIndex == 0 && equippedAccessory1 != null && equippedAccessory1UpgradeLevel < 5)
        {
          equippedAccessory1UpgradeLevel++;
          equippedAccessory1Affix?.UpdateEnchantmentUnlocks(equippedAccessory1UpgradeLevel);
          OnEquipmentChanged?.Invoke(ItemType.Accessory, equippedAccessory1);
          OnEquipmentUpgradeChanged?.Invoke(ItemType.Accessory, equippedAccessory1UpgradeLevel);
          OnInventoryChanged?.Invoke();
          return true;
        }
        else if (slotIndex == 1 && equippedAccessory2 != null && equippedAccessory2UpgradeLevel < 5)
        {
          equippedAccessory2UpgradeLevel++;
          equippedAccessory2Affix?.UpdateEnchantmentUnlocks(equippedAccessory2UpgradeLevel);
          OnEquipmentChanged?.Invoke(ItemType.Accessory, equippedAccessory2);
          OnEquipmentUpgradeChanged?.Invoke(ItemType.Accessory, equippedAccessory2UpgradeLevel);
          OnInventoryChanged?.Invoke();
          return true;
        }
      }
      return false;
    }

    /// <summary>
    /// Phát sự kiện cập nhật túi đồ thủ công khi các hệ thống khác (như Lò Rèn) sửa đổi slot
    /// </summary>
    public void NotifyInventoryChanged()
    {
      OnInventoryChanged?.Invoke();
    }

    /// <summary>
    /// Xóa một ô trong túi đồ theo index
    /// </summary>
    public void ClearSlot(int index)
    {
      if (index >= 0 && index < slots.Count)
      {
        slots[index].Clear();
        OnInventoryChanged?.Invoke();
      }
    }
  }
}
