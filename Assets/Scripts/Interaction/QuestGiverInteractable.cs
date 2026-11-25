using System;
using System.Collections.Generic;
using UnityEngine;
using InfiniteLabyrinth.Quest;
using InfiniteLabyrinth.UI;

namespace InfiniteLabyrinth.Interaction
{
  /// <summary>
  /// Trạng thái icon hiển thị trên đầu NPC giao nhiệm vụ.
  /// </summary>
  public enum QuestHeadIconState
  {
    None,
    Available,   // Có nhiệm vụ mới có thể nhận (Icon Quest)
    InProgress,  // Đang thực hiện nhiệm vụ của NPC này
    Completed    // Đã hoàn thành mục tiêu, chờ trả nhiệm vụ (Icon QuestCompleted)
  }

  /// <summary>
  /// Component gắn lên các NPC tĩnh tại Làng Haven để giao và trả nhiệm vụ:
  /// - Implement IInteractable để tự động tích hợp vào InteractionListUI (PC & Android).
  /// - Hỗ trợ 1 hoặc nhiều nhiệm vụ theo thứ tự trên cùng 1 NPC.
  /// - Phát sự kiện mở DialogueUI khi người chơi tương tác.
  /// </summary>
  public class QuestGiverInteractable : MonoBehaviour, IInteractable
  {
    /// <summary>
    /// Sự kiện được phát khi người chơi bấm tương tác nói chuyện với NPC này.
    /// DialogueUIController sẽ đăng ký lắng nghe để mở khung hội thoại.
    /// </summary>
    public static event Action<QuestGiverInteractable, QuestData> OnQuestDialogueRequested;

    [Header("=== THÔNG TIN NPC ===")]
    [Tooltip("Tên NPC hiển thị trên InteractionListUI, trên đầu NPC và trong DialogueUI")]
    [SerializeField] private string targetName = "Villager";

    [Tooltip("Câu nhắc mặc định khi lại gần nếu chưa có nhiệm vụ đặc biệt")]
    [SerializeField] private string defaultPrompt = "Talk";

    [Tooltip("Bán kính có thể tương tác (mét)")]
    [SerializeField] private float interactionRadius = 2.8f;

    [Header("=== DANH SÁCH NHIỆM VỤ CỦA NPC ===")]
    [Tooltip("Các nhiệm vụ NPC này giao (ưu tiên hiện nhiệm vụ chờ trả -> có thể nhận -> đang làm)")]
    [SerializeField] private List<QuestData> quests = new List<QuestData>();

    [Header("=== THOẠI MẶC ĐỊNH KHI HẾT NHIỆM VỤ ===")]
    [TextArea(2, 4)]
    [Tooltip("Các câu thoại nếu NPC hiện tại không có nhiệm vụ nào để nhận/trả")]
    [SerializeField] private List<string> idleDialogueLines = new List<string>
    {
      "Be careful inside the Labyrinth, adventurer."
    };

    public string TargetName => targetName;
    public IReadOnlyList<QuestData> Quests => quests;
    public IReadOnlyList<string> IdleDialogueLines => idleDialogueLines;

    public string InteractionPrompt
    {
      get
      {
        switch (GetHeadIconState())
        {
          case QuestHeadIconState.Completed: return "Complete Quest";
          case QuestHeadIconState.Available: return "Accept Quest";
          case QuestHeadIconState.InProgress: return "Quest In Progress";
          default: return string.IsNullOrEmpty(defaultPrompt) ? "Talk" : defaultPrompt;
        }
      }
    }

    public bool RequiresHold => false;
    public float HoldDuration => 0f;
    public float InteractionRadius => interactionRadius;
    public Transform InteractionTransform => transform;

    private void Awake()
    {
      RegisterQuestsWithManager();
    }

    private void OnEnable()
    {
      InteractableRegistry.Register(this);
      RegisterQuestsWithManager();
    }

    private void OnDisable()
    {
      InteractableRegistry.Unregister(this);
    }

    private void RegisterQuestsWithManager()
    {
      if (!QuestManager.HasInstance || quests == null) return;
      for (int i = 0; i < quests.Count; i++)
      {
        if (quests[i] != null)
        {
          QuestManager.Instance.RegisterQuest(quests[i]);
        }
      }
    }

    public void Configure(string npcName, string prompt = "Talk", float radius = 2.8f)
    {
      targetName = npcName;
      defaultPrompt = prompt;
      interactionRadius = radius;
    }

    /// <summary>
    /// Lấy nhiệm vụ ưu tiên hiện tại của NPC này từ QuestManager.
    /// </summary>
    public QuestData GetCurrentPrimaryQuest()
    {
      if (quests == null || quests.Count == 0) return null;
      QuestManager.EnsureInstance();
      return QuestManager.Instance.GetPrimaryQuestForNpc(quests);
    }

    /// <summary>
    /// Xác định icon trạng thái cần hiển thị trên đầu NPC.
    /// </summary>
    public QuestHeadIconState GetHeadIconState()
    {
      if (quests == null || quests.Count == 0)
      {
        return QuestHeadIconState.None;
      }

      if (Application.isPlaying && !QuestManager.HasInstance)
      {
        QuestManager.EnsureInstance();
      }

      if (!QuestManager.HasInstance)
      {
        return QuestHeadIconState.Available;
      }

      var qm = QuestManager.Instance;
      bool hasAvailable = false;
      bool hasInProgress = false;

      for (int i = 0; i < quests.Count; i++)
      {
        var q = quests[i];
        if (q == null) continue;

        QuestStatus status = qm.GetQuestStatus(q);
        if (status == QuestStatus.ReadyToTurnIn)
        {
          return QuestHeadIconState.Completed;
        }
        if (qm.CanAcceptQuest(q))
        {
          hasAvailable = true;
        }
        else if (status == QuestStatus.InProgress)
        {
          hasInProgress = true;
        }
      }

      if (hasAvailable) return QuestHeadIconState.Available;
      if (hasInProgress) return QuestHeadIconState.InProgress;
      return QuestHeadIconState.None;
    }

    public bool CanInteract(GameObject player)
    {
      if (!enabled || !gameObject.activeInHierarchy) return false;
      if (BlacksmithUIController.IsOpen || ShopUIController.IsOpen || InventoryUIController.IsOpen || DialogueUIController.IsOpen) return false;
      return true;
    }

    public void OnInteract(GameObject player)
    {
      if (!CanInteract(player)) return;

      QuestData primaryQuest = GetCurrentPrimaryQuest();
      if (OnQuestDialogueRequested != null)
      {
        OnQuestDialogueRequested.Invoke(this, primaryQuest);
      }
      else
      {
        Debug.Log($"[QuestGiverInteractable] Tương tác với '{targetName}' (Quest: {(primaryQuest != null ? primaryQuest.QuestName : "None")}) — chờ DialogueUIController (Bước 3).");
      }
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
      Gizmos.color = new Color(0.25f, 0.85f, 1f, 1f);
      Gizmos.DrawWireSphere(transform.position, interactionRadius);
    }
#endif
  }
}
