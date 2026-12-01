using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using InfiniteLabyrinth.Interaction;
using InfiniteLabyrinth.Inventory;
using InfiniteLabyrinth.Progression;
using InfiniteLabyrinth.Save;

namespace InfiniteLabyrinth.Quest
{
  /// <summary>
  /// Trạng thái runtime của một nhiệm vụ đang được theo dõi trong phiên chơi.
  /// </summary>
  [Serializable]
  public class QuestRuntimeState
  {
    public QuestData quest;
    public QuestStatus status;
    public int currentAmount;
    public int customTargetAmount;

    public int EffectiveTargetAmount => customTargetAmount > 0
      ? customTargetAmount
      : (quest != null ? quest.TargetAmount : 1);

    public QuestRuntimeState(QuestData questData, QuestStatus initialStatus, int initialAmount, int targetOverride = 0)
    {
      quest = questData;
      status = initialStatus;
      currentAmount = initialAmount;
      customTargetAmount = targetOverride;
    }
  }

  /// <summary>
  /// Trình Quản Lý Nhiệm Vụ Toàn Cục (Singleton DontDestroyOnLoad):
  /// - Theo dõi tiến độ nhiệm vụ xuyên suốt giữa LandScene và DungeonScene.
  /// - Hỗ trợ cả nhiệm vụ NPC và nhiệm vụ chính tự động nối tiếp (EquipItem, ReachLocation, ClearFloor vô hạn).
  /// - Lưu trữ trạng thái nhặt vũ khí khởi đầu và tiến độ nhiệm vụ qua SaveManager / SaveData.
  /// </summary>
  public class QuestManager : MonoBehaviour
  {
    private const string DefaultInitialMainQuestResourcePath = "Quests/MainQuest_01_WoodenSword";

    private static QuestManager instance;
    private static bool isApplicationQuitting = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
      instance = null;
      isApplicationQuitting = false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoBootstrap()
    {
      if (isApplicationQuitting) return;
      EnsureInstance();
    }

    public static QuestManager Instance
    {
      get
      {
        if (isApplicationQuitting) return instance;
        if (instance == null) EnsureInstance();
        return instance;
      }
    }

    public static bool HasInstance
    {
      get
      {
        if (isApplicationQuitting) return false;
        if (instance != null) return true;
        instance = FindAnyObjectByType<QuestManager>();
        return instance != null;
      }
    }

    [Header("=== NHIỆM VỤ CHÍNH MỞ ĐẦU ===")]
    [Tooltip("Nhiệm vụ chính tự động nhận ngay khi vào New Game")]
    [SerializeField] private QuestData initialMainQuest;

    [Header("=== DANH MỤC NHIỆM VỤ (TÙY CHỌN) ===")]
    [Tooltip("Danh sách QuestData đăng ký sẵn để Save/Load tra cứu trên mọi nền tảng (PC & Android)")]
    [SerializeField] private List<QuestData> allQuests = new List<QuestData>();

    private readonly Dictionary<string, QuestData> questRegistry = new Dictionary<string, QuestData>(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, QuestRuntimeState> questStates = new Dictionary<string, QuestRuntimeState>(StringComparer.OrdinalIgnoreCase);
    private readonly List<string> questOrder = new List<string>();
    private readonly HashSet<string> visitedLocations = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    private bool hasCollectedStarterSword = false;
    private bool hasInitializedSessionQuests = false;
    private bool tookDamageInCurrentBossFight = false;
    private string trackedQuestId = "";
    private bool isTrackingDisabledByUser = false;
    private bool isSubscribedToInventory = false;
    private bool isSubscribedToGameManager = false;
    private bool hasBuiltRegistry = false;

    public bool HasCollectedStarterSword => hasCollectedStarterSword;
    public string TrackedQuestId => trackedQuestId;
    public bool IsTrackingDisabledByUser => isTrackingDisabledByUser;

    // Events cho UI & NPC
    public event Action OnQuestListChanged;
    public event Action<QuestData> OnTrackedQuestChanged;
    public event Action<QuestData> OnQuestAccepted;
    public event Action<QuestData, int, int> OnQuestProgressUpdated;
    public event Action<QuestData> OnQuestReadyToTurnIn;
    public event Action<QuestData> OnQuestTurnedIn;

    public static void EnsureInstance()
    {
      if (isApplicationQuitting || instance != null) return;

      instance = FindAnyObjectByType<QuestManager>();
      if (instance != null)
      {
        if (instance.transform.parent == null) DontDestroyOnLoad(instance.gameObject);
        return;
      }

      var core = Core.CoreSystems.Instance;
      if (core == null) core = FindAnyObjectByType<Core.CoreSystems>();
      if (core != null)
      {
        instance = core.GetComponentInChildren<QuestManager>(true);
        if (instance != null) return;

        GameObject childGo = new GameObject("QuestManager");
        childGo.transform.SetParent(core.transform, false);
        instance = childGo.AddComponent<QuestManager>();
        return;
      }

      GameObject go = new GameObject("[QuestManager]");
      instance = go.AddComponent<QuestManager>();
      DontDestroyOnLoad(go);
    }

    private void Awake()
    {
      if (instance != null && instance != this)
      {
        Destroy(gameObject);
        return;
      }

      instance = this;
      if (transform.parent == null)
      {
        DontDestroyOnLoad(gameObject);
      }

      EnsureQuestRegistry();
    }

    private void OnEnable()
    {
      IceGolemController.OnBossDefeated -= HandleIceGolemDefeated;
      IceGolemController.OnBossDefeated += HandleIceGolemDefeated;

      RedIgnisController.OnBossDefeated -= HandleRedIgnisDefeated;
      RedIgnisController.OnBossDefeated += HandleRedIgnisDefeated;

      DarknessIgnisController.OnBossDefeated -= HandleDarknessIgnisDefeated;
      DarknessIgnisController.OnBossDefeated += HandleDarknessIgnisDefeated;

      BossArenaTrigger.OnPlayerEnteredArena -= HandleEnteredBossArena;
      BossArenaTrigger.OnPlayerEnteredArena += HandleEnteredBossArena;

      Health.OnPlayerDamaged -= HandlePlayerDamaged;
      Health.OnPlayerDamaged += HandlePlayerDamaged;

      SceneManager.sceneLoaded -= HandleSceneLoaded;
      SceneManager.sceneLoaded += HandleSceneLoaded;

      TrySubscribeDynamicManagers();
    }

    private void Start()
    {
      TrySubscribeDynamicManagers();
      EnsureInitialMainQuestStartedIfNeeded();
    }

    private void OnDisable()
    {
      IceGolemController.OnBossDefeated -= HandleIceGolemDefeated;
      RedIgnisController.OnBossDefeated -= HandleRedIgnisDefeated;
      DarknessIgnisController.OnBossDefeated -= HandleDarknessIgnisDefeated;
      BossArenaTrigger.OnPlayerEnteredArena -= HandleEnteredBossArena;
      Health.OnPlayerDamaged -= HandlePlayerDamaged;
      SceneManager.sceneLoaded -= HandleSceneLoaded;
      UnsubscribeDynamicManagers();
    }

    private void OnApplicationQuit()
    {
      isApplicationQuitting = true;
    }

    private void OnDestroy()
    {
      if (instance == this)
      {
        instance = null;
      }
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
      tookDamageInCurrentBossFight = false;
      TrySubscribeDynamicManagers();
      EnsureInitialMainQuestStartedIfNeeded();
      RefreshInventoryAndEquipQuests(notifyIfChanged: false);
      CheckReachFloorQuests(GameManager.HasInstance ? GameManager.Instance.CurrentFloor : 1);
    }

    private void TrySubscribeDynamicManagers()
    {
      if (!isSubscribedToInventory && InventoryManager.HasInstance)
      {
        InventoryManager.Instance.OnInventoryChanged += HandleInventoryChanged;
        InventoryManager.Instance.OnUsableChanged += HandleUsableChanged;
        InventoryManager.Instance.OnEquipmentChanged += HandleEquipmentChanged;
        isSubscribedToInventory = true;
      }

      if (!isSubscribedToGameManager && GameManager.HasInstance)
      {
        GameManager.Instance.OnFloorChanged += HandleFloorChanged;
        GameManager.Instance.OnDayChanged += HandleDayChanged;
        isSubscribedToGameManager = true;
      }
    }

    private void UnsubscribeDynamicManagers()
    {
      if (isSubscribedToInventory && InventoryManager.HasInstance)
      {
        InventoryManager.Instance.OnInventoryChanged -= HandleInventoryChanged;
        InventoryManager.Instance.OnUsableChanged -= HandleUsableChanged;
        InventoryManager.Instance.OnEquipmentChanged -= HandleEquipmentChanged;
      }
      isSubscribedToInventory = false;

      if (isSubscribedToGameManager && GameManager.HasInstance)
      {
        GameManager.Instance.OnFloorChanged -= HandleFloorChanged;
        GameManager.Instance.OnDayChanged -= HandleDayChanged;
      }
      isSubscribedToGameManager = false;
    }

    private void HandleEnteredBossArena()
    {
      tookDamageInCurrentBossFight = false;
    }

    private void HandlePlayerDamaged(float damageTaken)
    {
      if (damageTaken > 0f)
      {
        tookDamageInCurrentBossFight = true;
      }
    }

    private void HandleDayChanged(int newDay)
    {
      OnQuestListChanged?.Invoke();
    }

    // =========================================================================
    // 1. ĐĂNG KÝ & TRA CỨU QUEST DATA
    // =========================================================================

    public void RegisterQuest(QuestData quest)
    {
      if (quest == null || string.IsNullOrEmpty(quest.QuestId)) return;
      questRegistry[quest.QuestId] = quest;
    }

    public QuestData FindQuestById(string questId)
    {
      if (string.IsNullOrEmpty(questId)) return null;
      EnsureQuestRegistry();
      return questRegistry.TryGetValue(questId, out var quest) ? quest : null;
    }

    private void EnsureQuestRegistry(bool forceReload = false)
    {
      if (hasBuiltRegistry && !forceReload) return;
      hasBuiltRegistry = true;

      if (initialMainQuest == null)
      {
        initialMainQuest = Resources.Load<QuestData>(DefaultInitialMainQuestResourcePath);
      }
      RegisterQuest(initialMainQuest);

      if (allQuests != null)
      {
        for (int i = 0; i < allQuests.Count; i++)
        {
          RegisterQuest(allQuests[i]);
        }
      }

      var resourceQuests = Resources.LoadAll<QuestData>("");
      for (int i = 0; i < resourceQuests.Length; i++)
      {
        RegisterQuest(resourceQuests[i]);
      }

#if UNITY_EDITOR
      string[] guids = UnityEditor.AssetDatabase.FindAssets("t:QuestData");
      for (int i = 0; i < guids.Length; i++)
      {
        string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[i]);
        var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<QuestData>(path);
        RegisterQuest(asset);
      }
#endif
    }

    public void EnsureInitialMainQuestStartedIfNeeded()
    {
      if (hasInitializedSessionQuests) return;

      string activeScene = SceneManager.GetActiveScene().name;
      if (activeScene.IndexOf("MainMenu", StringComparison.OrdinalIgnoreCase) >= 0) return;

      hasInitializedSessionQuests = true;
      EnsureQuestRegistry();

      if (questStates.Count == 0 && initialMainQuest != null)
      {
        AcceptQuest(initialMainQuest, playAudio: false);
      }
    }

    public void SetTrackedQuest(QuestData quest)
    {
      if (quest == null || string.IsNullOrEmpty(quest.QuestId))
      {
        ClearTrackedQuest();
        return;
      }

      isTrackingDisabledByUser = false;
      string newId = quest.QuestId;
      if (string.Equals(trackedQuestId, newId, StringComparison.OrdinalIgnoreCase)) return;

      trackedQuestId = newId;
      OnTrackedQuestChanged?.Invoke(quest);
    }

    public void ClearTrackedQuest()
    {
      bool hadTracked = !string.IsNullOrEmpty(trackedQuestId) || !isTrackingDisabledByUser;
      trackedQuestId = "";
      isTrackingDisabledByUser = true;
      if (hadTracked)
      {
        OnTrackedQuestChanged?.Invoke(null);
      }
    }

    public void ToggleTrackedQuest(QuestData quest)
    {
      if (quest == null || string.IsNullOrEmpty(quest.QuestId)) return;

      if (string.Equals(trackedQuestId, quest.QuestId, StringComparison.OrdinalIgnoreCase))
      {
        ClearTrackedQuest();
      }
      else
      {
        SetTrackedQuest(quest);
      }
    }

    public QuestRuntimeState GetTrackedQuestState()
    {
      RefreshInventoryAndEquipQuests(notifyIfChanged: false);

      if (!string.IsNullOrEmpty(trackedQuestId) &&
          questStates.TryGetValue(trackedQuestId, out var trackedState) &&
          trackedState.quest != null &&
          (trackedState.status == QuestStatus.InProgress || trackedState.status == QuestStatus.ReadyToTurnIn))
      {
        return trackedState;
      }

      if (isTrackingDisabledByUser)
      {
        trackedQuestId = "";
        return null;
      }

      // Fallback: tự chọn nhiệm vụ đang hoạt động đầu tiên nếu chưa có hoặc nhiệm vụ cũ đã xong
      var active = GetActiveAndReadyQuests();
      if (active.Count > 0)
      {
        trackedQuestId = active[0].quest.QuestId;
        return active[0];
      }

      trackedQuestId = "";
      return null;
    }

    public void MarkStarterSwordCollected()
    {
      hasCollectedStarterSword = true;
    }

    public void SetHasCollectedStarterSword(bool collected)
    {
      hasCollectedStarterSword = collected;
    }

    // =========================================================================
    // 2. TRUY VẤN TRẠNG THÁI & DANH SÁCH NHIỆM VỤ
    // =========================================================================

    public QuestStatus GetQuestStatus(QuestData quest)
    {
      if (quest == null || string.IsNullOrEmpty(quest.QuestId)) return QuestStatus.NotStarted;
      RegisterQuest(quest);

      if (questStates.TryGetValue(quest.QuestId, out var state))
      {
        return state.status;
      }

      return QuestStatus.NotStarted;
    }

    public int GetQuestProgress(QuestData quest)
    {
      if (quest == null || string.IsNullOrEmpty(quest.QuestId)) return 0;
      RegisterQuest(quest);

      if (!questStates.TryGetValue(quest.QuestId, out var state))
      {
        return 0;
      }

      if (quest.ObjectiveType == QuestObjectiveType.CollectItem &&
          state.status != QuestStatus.TurnedIn &&
          quest.TargetItem != null &&
          InventoryManager.HasInstance)
      {
        return InventoryManager.Instance.GetItemCount(quest.TargetItem);
      }

      return state.currentAmount;
    }

    public QuestRuntimeState GetQuestState(QuestData quest)
    {
      if (quest == null || string.IsNullOrEmpty(quest.QuestId)) return null;
      RegisterQuest(quest);
      return questStates.TryGetValue(quest.QuestId, out var state) ? state : null;
    }

    public bool CanAcceptQuest(QuestData quest)
    {
      if (quest == null || string.IsNullOrEmpty(quest.QuestId)) return false;

      QuestStatus status = GetQuestStatus(quest);
      if (status != QuestStatus.NotStarted) return false;

      int currentDay = GameManager.HasInstance ? GameManager.Instance.CurrentDay : 1;
      if (currentDay < quest.MinRequiredDay) return false;
      if (quest.MaxAvailableDay > 0 && currentDay > quest.MaxAvailableDay) return false;

      if (quest.RequiredCompletedQuest != null)
      {
        if (GetQuestStatus(quest.RequiredCompletedQuest) != QuestStatus.TurnedIn)
        {
          return false;
        }
      }

      return true;
    }

    public List<QuestRuntimeState> GetActiveAndReadyQuests()
    {
      RefreshInventoryAndEquipQuests(notifyIfChanged: false);

      var result = new List<QuestRuntimeState>();
      for (int i = 0; i < questOrder.Count; i++)
      {
        string id = questOrder[i];
        if (questStates.TryGetValue(id, out var state) && state.quest != null)
        {
          if (state.status == QuestStatus.InProgress || state.status == QuestStatus.ReadyToTurnIn)
          {
            result.Add(state);
          }
        }
      }

      return result;
    }

    public QuestData GetPrimaryQuestForNpc(IReadOnlyList<QuestData> npcQuests)
    {
      if (npcQuests == null || npcQuests.Count == 0) return null;

      for (int i = 0; i < npcQuests.Count; i++)
      {
        var q = npcQuests[i];
        if (q != null && GetQuestStatus(q) == QuestStatus.ReadyToTurnIn) return q;
      }

      for (int i = 0; i < npcQuests.Count; i++)
      {
        var q = npcQuests[i];
        if (q != null && CanAcceptQuest(q)) return q;
      }

      for (int i = 0; i < npcQuests.Count; i++)
      {
        var q = npcQuests[i];
        if (q != null && GetQuestStatus(q) == QuestStatus.InProgress) return q;
      }

      for (int i = npcQuests.Count - 1; i >= 0; i--)
      {
        var q = npcQuests[i];
        if (q != null && GetQuestStatus(q) == QuestStatus.TurnedIn) return q;
      }

      return null;
    }

    // =========================================================================
    // 3. NHẬN & TRẢ NHIỆM VỤ
    // =========================================================================

    public bool AcceptQuest(QuestData quest, bool playAudio = true)
    {
      if (!CanAcceptQuest(quest)) return false;

      RegisterQuest(quest);
      TrySubscribeDynamicManagers();

      int initialAmount = 0;
      int targetAmount = quest.TargetAmount;
      QuestStatus initialStatus = QuestStatus.InProgress;

      switch (quest.ObjectiveType)
      {
        case QuestObjectiveType.CollectItem:
          if (quest.TargetItem != null && InventoryManager.HasInstance)
          {
            initialAmount = InventoryManager.Instance.GetItemCount(quest.TargetItem);
            if (initialAmount >= targetAmount) initialStatus = QuestStatus.ReadyToTurnIn;
          }
          break;

        case QuestObjectiveType.EquipItem:
          if (IsEquipObjectiveSatisfied(quest))
          {
            initialAmount = 1;
            initialStatus = QuestStatus.ReadyToTurnIn;
          }
          break;

        case QuestObjectiveType.ReachLocation:
          if (!string.IsNullOrEmpty(quest.TargetLocationId) && visitedLocations.Contains(quest.TargetLocationId))
          {
            initialAmount = 1;
            initialStatus = QuestStatus.ReadyToTurnIn;
          }
          break;

        case QuestObjectiveType.ReachFloor:
          if (GameManager.HasInstance)
          {
            initialAmount = Mathf.Max(0, GameManager.Instance.CurrentFloor);
            if (initialAmount >= targetAmount) initialStatus = QuestStatus.ReadyToTurnIn;
          }
          break;

        case QuestObjectiveType.ClearFloor:
          if (GameManager.HasInstance)
          {
            int clearedFloor = Mathf.Max(0, GameManager.Instance.CurrentFloor - 1);
            initialAmount = clearedFloor;
            if (!quest.IsEndlessFloorQuest && clearedFloor >= targetAmount)
            {
              initialStatus = QuestStatus.ReadyToTurnIn;
            }
          }
          break;
      }

      var state = new QuestRuntimeState(quest, initialStatus, initialAmount, targetAmount);
      questStates[quest.QuestId] = state;
      if (!questOrder.Contains(quest.QuestId))
      {
        questOrder.Add(quest.QuestId);
      }

      if ((!isTrackingDisabledByUser && string.IsNullOrEmpty(trackedQuestId)) || quest.IsMainQuest)
      {
        isTrackingDisabledByUser = false;
        trackedQuestId = quest.QuestId;
        OnTrackedQuestChanged?.Invoke(quest);
      }

      if (playAudio)
      {
        AudioManager.Instance?.PlayUIQuestReceived();
      }

      Debug.Log($"<color=yellow>[QuestManager]</color> 📜 Đã nhận nhiệm vụ: <b>{quest.GetDisplayName(state.EffectiveTargetAmount)}</b> ({state.currentAmount}/{state.EffectiveTargetAmount})");

      OnQuestAccepted?.Invoke(quest);
      if (initialStatus == QuestStatus.ReadyToTurnIn)
      {
        HandleObjectiveReachedTarget(state);
      }
      OnQuestListChanged?.Invoke();
      return true;
    }

    public bool CanTurnInQuest(QuestData quest, out string failReason)
    {
      failReason = string.Empty;
      if (quest == null || string.IsNullOrEmpty(quest.QuestId))
      {
        failReason = "Invalid quest.";
        return false;
      }

      if (quest.ObjectiveType == QuestObjectiveType.CollectItem || quest.ObjectiveType == QuestObjectiveType.EquipItem)
      {
        RefreshInventoryAndEquipQuests(notifyIfChanged: false);
      }

      if (!questStates.TryGetValue(quest.QuestId, out var state) || state.status != QuestStatus.ReadyToTurnIn)
      {
        failReason = "Quest objectives are not yet complete.";
        return false;
      }

      if (quest.ObjectiveType == QuestObjectiveType.CollectItem && quest.ConsumeItemOnTurnIn && quest.TargetItem != null)
      {
        if (!InventoryManager.HasInstance || InventoryManager.Instance.GetItemCount(quest.TargetItem) < state.EffectiveTargetAmount)
        {
          failReason = "Not enough required items in bag.";
          return false;
        }
      }

      if (!HasInventorySpaceForRewards(quest))
      {
        failReason = "Inventory is full! Free up space before claiming rewards.";
        return false;
      }

      return true;
    }

    public bool TurnInQuest(QuestData quest, out string failReason)
    {
      if (!CanTurnInQuest(quest, out failReason))
      {
        return false;
      }

      var state = questStates[quest.QuestId];

      if (quest.ObjectiveType == QuestObjectiveType.CollectItem && quest.ConsumeItemOnTurnIn && quest.TargetItem != null && InventoryManager.HasInstance)
      {
        if (!InventoryManager.Instance.RemoveItem(quest.TargetItem, state.EffectiveTargetAmount))
        {
          failReason = "Failed to remove quest items from bag.";
          return false;
        }
      }

      GrantQuestRewards(quest);

      if (quest.IsRepeatable)
      {
        questStates.Remove(quest.QuestId);
        questOrder.Remove(quest.QuestId);
      }
      else
      {
        state.status = QuestStatus.TurnedIn;
        state.currentAmount = state.EffectiveTargetAmount;
      }

      Debug.Log($"<color=green>[QuestManager]</color> ✅ Hoàn thành nhiệm vụ: <b>{quest.QuestName}</b> (+{quest.GoldReward} Gold)");
      AudioManager.Instance?.PlayUIQuestCompleted();

      bool wasTracked = string.Equals(trackedQuestId, quest.QuestId, StringComparison.OrdinalIgnoreCase);
      if (wasTracked)
      {
        trackedQuestId = "";
      }

      OnQuestTurnedIn?.Invoke(quest);

      if (quest.NextAutoQuest != null)
      {
        AcceptQuest(quest.NextAutoQuest, playAudio: false);
      }

      if (wasTracked && string.IsNullOrEmpty(trackedQuestId))
      {
        var remaining = GetActiveAndReadyQuests();
        if (remaining.Count > 0)
        {
          trackedQuestId = remaining[0].quest.QuestId;
          OnTrackedQuestChanged?.Invoke(remaining[0].quest);
        }
        else
        {
          OnTrackedQuestChanged?.Invoke(null);
        }
      }

      OnQuestListChanged?.Invoke();
      return true;
    }

    private void GrantQuestRewards(QuestData quest)
    {
      if (quest == null) return;

      if (InventoryManager.HasInstance)
      {
        if (quest.GoldReward > 0)
        {
          InventoryManager.Instance.AddGold(quest.GoldReward);
        }

        if (quest.ItemRewards != null)
        {
          for (int i = 0; i < quest.ItemRewards.Count; i++)
          {
            var reward = quest.ItemRewards[i];
            if (reward != null && reward.item != null && reward.quantity > 0)
            {
              InventoryManager.Instance.AddItem(reward.item, reward.quantity, notifyPickup: true);
            }
          }
        }
      }

      if (quest.ExpReward > 0 && PlayerProgression.HasInstance)
      {
        PlayerProgression.Instance.GainExp(quest.ExpReward);
      }
    }

    private void HandleObjectiveReachedTarget(QuestRuntimeState state)
    {
      if (state == null || state.quest == null) return;

      // Nhiệm vụ vượt tầng vô hạn (Clear Floor 1 -> 2 -> 3 -> 4...)
      if (state.quest.IsEndlessFloorQuest && state.quest.ObjectiveType == QuestObjectiveType.ClearFloor)
      {
        int clearedTarget = state.EffectiveTargetAmount;
        GrantQuestRewards(state.quest);
        AudioManager.Instance?.PlayUIQuestCompleted();

        state.customTargetAmount = clearedTarget + 1;
        state.currentAmount = clearedTarget;
        state.status = QuestStatus.InProgress;

        Debug.Log($"<color=cyan>[QuestManager]</color> 🏆 Vượt qua Tầng {clearedTarget}! Tự động nâng mục tiêu lên: <b>Floor {state.customTargetAmount}</b>");
        OnQuestTurnedIn?.Invoke(state.quest);
        OnQuestProgressUpdated?.Invoke(state.quest, state.currentAmount, state.EffectiveTargetAmount);
        return;
      }

      state.status = QuestStatus.ReadyToTurnIn;
      Debug.Log($"<color=cyan>[QuestManager]</color> 🎯 Hoàn thành mục tiêu: <b>{state.quest.QuestName}</b>!");
      OnQuestReadyToTurnIn?.Invoke(state.quest);

      if (state.quest.AutoCompleteOnObjectivesMet)
      {
        TurnInQuest(state.quest, out _);
      }
    }

    private bool HasInventorySpaceForRewards(QuestData quest)
    {
      if (quest == null || quest.ItemRewards == null || quest.ItemRewards.Count == 0) return true;
      if (!InventoryManager.HasInstance) return true;

      var inv = InventoryManager.Instance;
      int emptySlots = 0;
      var remainingSpaceByItemId = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

      for (int i = 0; i < inv.Slots.Count; i++)
      {
        var slot = inv.Slots[i];
        if (slot.IsEmpty)
        {
          emptySlots++;
        }
        else if (slot.ItemData != null && slot.ItemData.IsStackable)
        {
          int freeInSlot = Mathf.Max(0, slot.ItemData.MaxStack - slot.Quantity);
          if (freeInSlot > 0)
          {
            remainingSpaceByItemId.TryGetValue(slot.ItemData.Id, out int cur);
            remainingSpaceByItemId[slot.ItemData.Id] = cur + freeInSlot;
          }
        }
      }

      int neededEmptySlots = 0;
      for (int i = 0; i < quest.ItemRewards.Count; i++)
      {
        var reward = quest.ItemRewards[i];
        if (reward == null || reward.item == null || reward.quantity <= 0) continue;
        if (reward.item.ItemType == ItemType.Currency) continue;

        int qty = reward.quantity;

        if (reward.item.ItemType == ItemType.Consumable &&
            inv.EquippedUsable != null &&
            inv.EquippedUsable.Id == reward.item.Id)
        {
          int usableMax = reward.item.MaxStack > 0 ? reward.item.MaxStack : 99;
          int usableFree = Mathf.Max(0, usableMax - inv.EquippedUsableCount);
          qty = Mathf.Max(0, qty - usableFree);
        }

        if (qty <= 0) continue;

        if (reward.item.IsStackable)
        {
          if (remainingSpaceByItemId.TryGetValue(reward.item.Id, out int stackSpace) && stackSpace > 0)
          {
            int used = Mathf.Min(qty, stackSpace);
            qty -= used;
            remainingSpaceByItemId[reward.item.Id] = stackSpace - used;
          }

          if (qty > 0)
          {
            int maxStack = reward.item.MaxStack;
            int slotsNeeded = Mathf.CeilToInt((float)qty / maxStack);
            neededEmptySlots += slotsNeeded;
            int leftoverInLastSlot = (slotsNeeded * maxStack) - qty;
            if (leftoverInLastSlot > 0)
            {
              remainingSpaceByItemId.TryGetValue(reward.item.Id, out int cur);
              remainingSpaceByItemId[reward.item.Id] = cur + leftoverInLastSlot;
            }
          }
        }
        else
        {
          neededEmptySlots += qty;
        }
      }

      return emptySlots >= neededEmptySlots;
    }

    // =========================================================================
    // 4. THEO DÕI TIẾN ĐỘ TỰ ĐỘNG (ENEMY / BOSS / FLOOR / EQUIP / LOCATION)
    // =========================================================================

    public void ReportEnemyKilled(QuestEnemyType enemyType, bool isElite = false, bool noDamageTaken = false)
    {
      bool anyListChange = false;

      for (int i = questOrder.Count - 1; i >= 0; i--)
      {
        if (!questStates.TryGetValue(questOrder[i], out var state) || state.quest == null) continue;
        if (state.status != QuestStatus.InProgress) continue;

        if (!state.quest.MatchesEnemy(enemyType, isElite, noDamageTaken))
        {
          // Ghi log rõ ràng nếu người chơi hạ đúng Boss nhưng bị mất máu trong đấu trường nên chưa qua thử thách No-Hit
          if (state.quest.RequireNoDamageTaken && !noDamageTaken && state.quest.MatchesEnemy(enemyType, isElite, true))
          {
            Debug.Log($"<color=orange>[QuestManager]</color> ⚠️ Hạ được {enemyType} nhưng đã mất máu trong đấu trường — chưa hoàn thành thử thách No-Hit '{state.quest.QuestName}'!");
          }
          continue;
        }

        int target = state.EffectiveTargetAmount;
        state.currentAmount = Mathf.Min(target, state.currentAmount + 1);
        OnQuestProgressUpdated?.Invoke(state.quest, state.currentAmount, target);
        anyListChange = true;

        if (state.currentAmount >= target)
        {
          HandleObjectiveReachedTarget(state);
        }
      }

      if (anyListChange)
      {
        OnQuestListChanged?.Invoke();
      }
    }

    public void ReportLocationReached(string locationId)
    {
      if (string.IsNullOrWhiteSpace(locationId)) return;
      visitedLocations.Add(locationId);

      bool anyListChange = false;
      for (int i = questOrder.Count - 1; i >= 0; i--)
      {
        if (!questStates.TryGetValue(questOrder[i], out var state) || state.quest == null) continue;
        if (state.status != QuestStatus.InProgress) continue;
        if (state.quest.ObjectiveType != QuestObjectiveType.ReachLocation) continue;

        if (string.Equals(state.quest.TargetLocationId, locationId, StringComparison.OrdinalIgnoreCase))
        {
          state.currentAmount = 1;
          OnQuestProgressUpdated?.Invoke(state.quest, 1, 1);
          HandleObjectiveReachedTarget(state);
          anyListChange = true;
        }
      }

      if (anyListChange)
      {
        OnQuestListChanged?.Invoke();
      }
    }

    private void HandleIceGolemDefeated()
    {
      bool noHit = !tookDamageInCurrentBossFight;
      ReportEnemyKilled(QuestEnemyType.IceGolem, false, noHit);
      int currentFloor = GameManager.HasInstance ? GameManager.Instance.CurrentFloor : 1;
      CheckClearFloorQuests(currentFloor);
      tookDamageInCurrentBossFight = false;
    }

    private void HandleRedIgnisDefeated()
    {
      bool noHit = !tookDamageInCurrentBossFight;
      ReportEnemyKilled(QuestEnemyType.RedIgnis, false, noHit);
      int currentFloor = GameManager.HasInstance ? GameManager.Instance.CurrentFloor : 1;
      CheckClearFloorQuests(currentFloor);
      tookDamageInCurrentBossFight = false;
    }

    private void HandleDarknessIgnisDefeated()
    {
      bool noHit = !tookDamageInCurrentBossFight;
      ReportEnemyKilled(QuestEnemyType.DarknessIgnis, false, noHit);
      int currentFloor = GameManager.HasInstance ? GameManager.Instance.CurrentFloor : 1;
      CheckClearFloorQuests(currentFloor);
      tookDamageInCurrentBossFight = false;
    }

    private void HandleFloorChanged(int newFloor)
    {
      CheckReachFloorQuests(newFloor);
      CheckClearFloorQuests(newFloor - 1);
    }

    private void CheckReachFloorQuests(int currentFloor)
    {
      bool anyListChange = false;

      for (int i = questOrder.Count - 1; i >= 0; i--)
      {
        if (!questStates.TryGetValue(questOrder[i], out var state) || state.quest == null) continue;
        if (state.status != QuestStatus.InProgress) continue;
        if (state.quest.ObjectiveType != QuestObjectiveType.ReachFloor) continue;

        int target = state.EffectiveTargetAmount;
        int newProgress = Mathf.Clamp(currentFloor, 0, target);
        if (newProgress > state.currentAmount)
        {
          state.currentAmount = newProgress;
          OnQuestProgressUpdated?.Invoke(state.quest, state.currentAmount, target);
          anyListChange = true;
        }

        if (currentFloor >= target)
        {
          HandleObjectiveReachedTarget(state);
          anyListChange = true;
        }
      }

      if (anyListChange)
      {
        OnQuestListChanged?.Invoke();
      }
    }

    private void CheckClearFloorQuests(int clearedFloor)
    {
      if (clearedFloor <= 0) return;
      bool anyListChange = false;

      for (int i = questOrder.Count - 1; i >= 0; i--)
      {
        if (!questStates.TryGetValue(questOrder[i], out var state) || state.quest == null) continue;
        if (state.status != QuestStatus.InProgress) continue;
        if (state.quest.ObjectiveType != QuestObjectiveType.ClearFloor) continue;

        int target = state.EffectiveTargetAmount;
        int newProgress = Mathf.Clamp(clearedFloor, 0, target);
        if (newProgress > state.currentAmount)
        {
          state.currentAmount = newProgress;
          OnQuestProgressUpdated?.Invoke(state.quest, state.currentAmount, target);
          anyListChange = true;
        }

        if (clearedFloor >= target)
        {
          HandleObjectiveReachedTarget(state);
          anyListChange = true;
        }
      }

      if (anyListChange)
      {
        OnQuestListChanged?.Invoke();
      }
    }

    private void HandleInventoryChanged()
    {
      RefreshInventoryAndEquipQuests(notifyIfChanged: true);
    }

    private void HandleUsableChanged(ItemData item, int count)
    {
      RefreshInventoryAndEquipQuests(notifyIfChanged: true);
    }

    private void HandleEquipmentChanged(ItemType slotType, ItemData item)
    {
      RefreshInventoryAndEquipQuests(notifyIfChanged: true);
    }

    private bool IsEquipObjectiveSatisfied(QuestData quest)
    {
      if (quest == null || !InventoryManager.HasInstance) return false;
      var inv = InventoryManager.Instance;

      if (quest.TargetItem == null)
      {
        return inv.EquippedWeapon != null;
      }

      if (inv.EquippedWeapon == quest.TargetItem) return true;
      if (inv.EquippedArmor == quest.TargetItem) return true;
      if (inv.EquippedAccessory1 == quest.TargetItem) return true;
      if (inv.EquippedAccessory2 == quest.TargetItem) return true;
      if (inv.EquippedUsable == quest.TargetItem && inv.EquippedUsableCount > 0) return true;

      return false;
    }

    public void RefreshInventoryAndEquipQuests(bool notifyIfChanged = true)
    {
      if (!InventoryManager.HasInstance) return;

      bool anyListChange = false;

      for (int i = questOrder.Count - 1; i >= 0; i--)
      {
        if (!questStates.TryGetValue(questOrder[i], out var state) || state.quest == null) continue;

        if (state.quest.ObjectiveType == QuestObjectiveType.CollectItem && state.quest.TargetItem != null)
        {
          if (state.status != QuestStatus.InProgress && state.status != QuestStatus.ReadyToTurnIn) continue;

          int target = state.EffectiveTargetAmount;
          int owned = InventoryManager.Instance.GetItemCount(state.quest.TargetItem);
          int clamped = Mathf.Clamp(owned, 0, target);
          QuestStatus newStatus = owned >= target ? QuestStatus.ReadyToTurnIn : QuestStatus.InProgress;

          bool progressChanged = state.currentAmount != clamped;
          bool statusChanged = state.status != newStatus;

          if (progressChanged || statusChanged)
          {
            state.currentAmount = clamped;
            state.status = newStatus;
            anyListChange = true;

            if (notifyIfChanged)
            {
              OnQuestProgressUpdated?.Invoke(state.quest, state.currentAmount, target);
              if (statusChanged && newStatus == QuestStatus.ReadyToTurnIn)
              {
                HandleObjectiveReachedTarget(state);
              }
            }
          }
        }
        else if (state.quest.ObjectiveType == QuestObjectiveType.EquipItem)
        {
          if (state.status != QuestStatus.InProgress) continue;
          if (IsEquipObjectiveSatisfied(state.quest))
          {
            state.currentAmount = 1;
            anyListChange = true;
            if (notifyIfChanged)
            {
              OnQuestProgressUpdated?.Invoke(state.quest, 1, 1);
            }
            HandleObjectiveReachedTarget(state);
          }
        }
      }

      if (anyListChange && notifyIfChanged)
      {
        OnQuestListChanged?.Invoke();
      }
    }

    // =========================================================================
    // 5. LƯU & NẠP TIẾN TRÌNH (SAVE / LOAD & NEW GAME RESET)
    // =========================================================================

    public List<SavedQuestEntry> ExportSaveData()
    {
      var entries = new List<SavedQuestEntry>();
      for (int i = 0; i < questOrder.Count; i++)
      {
        string id = questOrder[i];
        if (questStates.TryGetValue(id, out var state) && state.quest != null && state.status != QuestStatus.NotStarted)
        {
          entries.Add(new SavedQuestEntry(state.quest.QuestId, (int)state.status, state.currentAmount, state.customTargetAmount));
        }
      }
      return entries;
    }

    public List<string> ExportVisitedLocations()
    {
      return new List<string>(visitedLocations);
    }

    public void RestoreFromSave(
      List<SavedQuestEntry> savedEntries,
      string savedTrackedQuestId = "",
      bool trackingDisabledByUser = false,
      List<string> savedVisitedLocations = null)
    {
      EnsureQuestRegistry();
      questStates.Clear();
      questOrder.Clear();
      visitedLocations.Clear();
      if (savedVisitedLocations != null)
      {
        for (int i = 0; i < savedVisitedLocations.Count; i++)
        {
          if (!string.IsNullOrWhiteSpace(savedVisitedLocations[i]))
          {
            visitedLocations.Add(savedVisitedLocations[i]);
          }
        }
      }

      trackedQuestId = savedTrackedQuestId ?? "";
      isTrackingDisabledByUser = trackingDisabledByUser;
      tookDamageInCurrentBossFight = false;
      hasInitializedSessionQuests = true;

      if (savedEntries != null)
      {
        for (int i = 0; i < savedEntries.Count; i++)
        {
          var entry = savedEntries[i];
          if (entry == null || string.IsNullOrEmpty(entry.questId)) continue;

          QuestData quest = FindQuestById(entry.questId);
          if (quest == null)
          {
            Debug.LogWarning($"[QuestManager] Không tìm thấy QuestData cho ID '{entry.questId}' khi nạp Save.");
            continue;
          }

          QuestStatus status = Enum.IsDefined(typeof(QuestStatus), entry.status)
            ? (QuestStatus)entry.status
            : QuestStatus.InProgress;

          int target = entry.customTargetAmount > 0 ? entry.customTargetAmount : quest.TargetAmount;
          int amount = Mathf.Clamp(entry.currentAmount, 0, target);
          if (!questStates.ContainsKey(quest.QuestId))
          {
            questStates[quest.QuestId] = new QuestRuntimeState(quest, status, amount, target);
            questOrder.Add(quest.QuestId);
          }
        }
      }

      // Tương thích với file save cũ (tạo trước khi có hệ thống Nhiệm vụ)
      if (questStates.Count == 0 && initialMainQuest != null)
      {
        AcceptQuest(initialMainQuest, playAudio: false);
      }

      RefreshInventoryAndEquipQuests(notifyIfChanged: false);
      if (GameManager.HasInstance)
      {
        CheckReachFloorQuests(GameManager.Instance.CurrentFloor);
      }

      // Đảm bảo trackedQuestId hợp lệ (hoặc fallback về nhiệm vụ active đầu tiên nếu chưa tắt tracker)
      var trackedState = GetTrackedQuestState();
      OnTrackedQuestChanged?.Invoke(trackedState != null ? trackedState.quest : null);
      OnQuestListChanged?.Invoke();
    }

    public void ResetToDefault()
    {
      EnsureQuestRegistry();
      questStates.Clear();
      questOrder.Clear();
      visitedLocations.Clear();
      trackedQuestId = "";
      isTrackingDisabledByUser = false;
      tookDamageInCurrentBossFight = false;
      hasCollectedStarterSword = false;
      hasInitializedSessionQuests = true;

      if (initialMainQuest != null)
      {
        AcceptQuest(initialMainQuest, playAudio: false);
      }
      else
      {
        OnTrackedQuestChanged?.Invoke(null);
        OnQuestListChanged?.Invoke();
      }
    }
  }
}
