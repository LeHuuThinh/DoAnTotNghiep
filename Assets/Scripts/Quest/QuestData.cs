using System;
using System.Collections.Generic;
using UnityEngine;
using InfiniteLabyrinth.Inventory;

namespace InfiniteLabyrinth.Quest
{
  /// <summary>
  /// Loại mục tiêu của nhiệm vụ đơn giản
  /// </summary>
  public enum QuestObjectiveType
  {
    KillEnemy,     // Tiêu diệt X quái vật hoặc Boss
    CollectItem,   // Thu thập X vật phẩm về trả NPC
    ClearFloor,    // Vượt qua tầng hầm ngục X (hạ Boss ở tầng >= X)
    ReachFloor,    // Tiến tới tầng hầm ngục X (CurrentFloor >= X)
    EquipItem,     // Nhặt và trang bị vật phẩm (hoặc trang bị vũ khí bất kỳ)
    ReachLocation  // Đi tới khu vực / điểm đánh dấu trong thế giới
  }

  /// <summary>
  /// Phân loại quái vật / Boss dùng để lọc mục tiêu nhiệm vụ KillEnemy
  /// </summary>
  public enum QuestEnemyType
  {
    AnySkeleton,
    SkeletonWarrior,
    SkeletonMinion,
    SkeletonRogue,
    SkeletonMage,
    AnyBoss,
    IceGolem,
    RedIgnis,
    DarknessIgnis
  }

  /// <summary>
  /// Trạng thái hiện tại của một nhiệm vụ đối với người chơi
  /// </summary>
  public enum QuestStatus
  {
    NotStarted,     // Chưa nhận (hiện icon Quest)
    InProgress,     // Đang thực hiện
    ReadyToTurnIn,  // Đã đạt điều kiện, chờ về trả NPC (hiện icon QuestCompleted)
    TurnedIn        // Đã trả và nhận thưởng
  }

  /// <summary>
  /// Một phần thưởng vật phẩm khi hoàn thành nhiệm vụ
  /// </summary>
  [Serializable]
  public class QuestItemReward
  {
    [Tooltip("Vật phẩm phần thưởng (Vũ khí, Giáp, Dược phẩm, Nguyên liệu...)")]
    public ItemData item;

    [Min(1)]
    [Tooltip("Số lượng vật phẩm nhận được")]
    public int quantity = 1;
  }

  /// <summary>
  /// ScriptableObject định nghĩa dữ liệu cho một Nhiệm Vụ (Data-Driven).
  /// Hỗ trợ cả nhiệm vụ NPC (nhận/trả qua hội thoại) và nhiệm vụ chính tự động nối tiếp.
  /// </summary>
  [CreateAssetMenu(fileName = "New_Quest", menuName = "Infinite Labyrinth/RPG/Quest Data")]
  public class QuestData : ScriptableObject
  {
    [Header("=== THÔNG TIN CƠ BẢN ===")]
    [Tooltip("Mã định danh duy nhất dùng cho Save/Load (VD: quest_kill_skeleton_01)")]
    [SerializeField] private string questId = "";

    [Tooltip("Tên nhiệm vụ hiển thị trên UI")]
    [SerializeField] private string questName = "Nhiệm Vụ Mới";

    [TextArea(2, 5)]
    [Tooltip("Mô tả chi tiết nhiệm vụ hiển thị trong PauseMenu (QuestDetails)")]
    [SerializeField] private string description = "Mô tả nhiệm vụ...";

    [Tooltip("Tên NPC giao nhiệm vụ (tùy chọn, dùng làm thông tin tham chiếu)")]
    [SerializeField] private string questGiverName = "Dân Làng";

    [Tooltip("Đánh dấu đây là nhiệm vụ chính tuyến")]
    [SerializeField] private bool isMainQuest = false;

    [Header("=== MỤC TIÊU NHIỆM VỤ ===")]
    [Tooltip("Loại điều kiện hoàn thành nhiệm vụ")]
    [SerializeField] private QuestObjectiveType objectiveType = QuestObjectiveType.KillEnemy;

    [Tooltip("Loại quái vật / Boss mục tiêu (chỉ dùng khi Objective Type = KillEnemy)")]
    [SerializeField] private QuestEnemyType targetEnemyType = QuestEnemyType.AnySkeleton;

    [Tooltip("Vật phẩm cần thu thập hoặc trang bị (dùng cho CollectItem / EquipItem)")]
    [SerializeField] private ItemData targetItem;

    [Tooltip("Tự động trừ vật phẩm khỏi túi đồ khi trả nhiệm vụ CollectItem")]
    [SerializeField] private bool consumeItemOnTurnIn = true;

    [Tooltip("Mã khu vực cần đi tới (chỉ dùng khi Objective Type = ReachLocation)")]
    [SerializeField] private string targetLocationId = "";

    [Min(1)]
    [Tooltip("Số lượng cần đạt (số quái, số vật phẩm, hoặc số tầng đối với ClearFloor / ReachFloor)")]
    [SerializeField] private int targetAmount = 5;

    [Tooltip("Chỉ tính các quái vật Tinh Nhuệ (Elite) khi Objective Type = KillEnemy")]
    [SerializeField] private bool requireEliteKill = false;

    [Tooltip("Thử thách Không Mất Máu (No-Hit): chỉ hoàn thành khi hạ Boss mà Player không mất bất kỳ HP nào trong đấu trường Boss")]
    [SerializeField] private bool requireNoDamageTaken = false;

    [Header("=== ĐIỀU KIỆN & TỰ ĐỘNG NỐI TIẾP ===")]
    [Min(1)]
    [Tooltip("Ngày tối thiểu để nhiệm vụ này xuất hiện tại NPC (VD: Day 2, Day 3, Day 4)")]
    [SerializeField] private int minRequiredDay = 1;

    [Min(0)]
    [Tooltip("Ngày tối đa nhiệm vụ còn xuất hiện (0 = không giới hạn)")]
    [SerializeField] private int maxAvailableDay = 0;

    [Tooltip("Nhiệm vụ tiền đề phải hoàn thành trước khi NPC mở khóa nhiệm vụ này")]
    [SerializeField] private QuestData requiredCompletedQuest;

    [Tooltip("Nếu bật, có thể nhận lại nhiệm vụ sau khi đã trả")]
    [SerializeField] private bool isRepeatable = false;

    [Tooltip("Nếu bật, khi đạt đủ mục tiêu sẽ tự động hoàn thành & nhận thưởng ngay (không cần quay về trả NPC)")]
    [SerializeField] private bool autoCompleteOnObjectivesMet = false;

    [Tooltip("Nhiệm vụ tiếp theo sẽ tự động được nhận ngay sau khi nhiệm vụ này hoàn thành")]
    [SerializeField] private QuestData nextAutoQuest;

    [Tooltip("Nếu bật (cho ClearFloor), mỗi lần vượt tầng X xong sẽ tự động thưởng và tăng mục tiêu lên tầng X+1 vô hạn (1 -> 2 -> 3 -> 4...)")]
    [SerializeField] private bool isEndlessFloorQuest = false;

    [Header("=== PHẦN THƯỞNG ===")]
    [Min(0)]
    [Tooltip("Số vàng thưởng khi trả nhiệm vụ")]
    [SerializeField] private int goldReward = 100;

    [Min(0)]
    [Tooltip("Lượng kinh nghiệm (EXP) thưởng thêm khi trả nhiệm vụ")]
    [SerializeField] private int expReward = 50;

    [Tooltip("Danh sách vật phẩm phần thưởng hiển thị ở RewardHorizontalView")]
    [SerializeField] private List<QuestItemReward> itemRewards = new List<QuestItemReward>();

    [Header("=== HỘI THOẠI NPC (DÙNG CHO DIALOGUE UI) ===")]
    [TextArea(2, 4)]
    [Tooltip("Các câu thoại khi NPC mời nhận nhiệm vụ")]
    [SerializeField] private List<string> offerDialogueLines = new List<string>();

    [TextArea(2, 4)]
    [Tooltip("Các câu thoại khi người chơi quay lại nói chuyện lúc nhiệm vụ chưa xong")]
    [SerializeField] private List<string> inProgressDialogueLines = new List<string>();

    [TextArea(2, 4)]
    [Tooltip("Các câu thoại khi nhiệm vụ đã hoàn thành và chuẩn bị trả thưởng")]
    [SerializeField] private List<string> completedDialogueLines = new List<string>();

    [TextArea(2, 4)]
    [Tooltip("Câu thoại tùy chọn sau khi đã trả nhiệm vụ xong")]
    [SerializeField] private List<string> turnedInDialogueLines = new List<string>();

    // Public Getters
    public string QuestId => questId;
    public string QuestName => questName;
    public string Description => description;
    public string QuestGiverName => questGiverName;
    public bool IsMainQuest => isMainQuest;
    public QuestObjectiveType ObjectiveType => objectiveType;
    public QuestEnemyType TargetEnemyType => targetEnemyType;
    public ItemData TargetItem => targetItem;
    public bool ConsumeItemOnTurnIn => consumeItemOnTurnIn;
    public string TargetLocationId => targetLocationId;
    public int TargetAmount => Mathf.Max(1, targetAmount);
    public bool RequireEliteKill => requireEliteKill;
    public bool RequireNoDamageTaken => requireNoDamageTaken;
    public int MinRequiredDay => Mathf.Max(1, minRequiredDay);
    public int MaxAvailableDay => Mathf.Max(0, maxAvailableDay);
    public QuestData RequiredCompletedQuest => requiredCompletedQuest;
    public bool IsRepeatable => isRepeatable;
    public bool AutoCompleteOnObjectivesMet => autoCompleteOnObjectivesMet;
    public QuestData NextAutoQuest => nextAutoQuest;
    public bool IsEndlessFloorQuest => isEndlessFloorQuest;
    public int GoldReward => Mathf.Max(0, goldReward);
    public int ExpReward => Mathf.Max(0, expReward);
    public IReadOnlyList<QuestItemReward> ItemRewards => itemRewards;
    public IReadOnlyList<string> OfferDialogueLines => offerDialogueLines;
    public IReadOnlyList<string> InProgressDialogueLines => inProgressDialogueLines;
    public IReadOnlyList<string> CompletedDialogueLines => completedDialogueLines;
    public IReadOnlyList<string> TurnedInDialogueLines => turnedInDialogueLines;

    public string GetDisplayName(int effectiveTarget)
    {
      if (isEndlessFloorQuest && objectiveType == QuestObjectiveType.ClearFloor)
      {
        return $"{questName} - Floor {effectiveTarget}";
      }
      return questName;
    }

    public string GetDisplayDescription(int effectiveTarget)
    {
      if (isEndlessFloorQuest && objectiveType == QuestObjectiveType.ClearFloor)
      {
        if (!string.IsNullOrEmpty(description) && description.Contains("{0}"))
        {
          return string.Format(description, effectiveTarget);
        }
        return $"Enter the Labyrinth Portal and defeat the Boss of Floor {effectiveTarget}.";
      }
      return description;
    }

    public bool MatchesEnemy(QuestEnemyType killedType, bool isElite = false, bool noDamageTaken = false)
    {
      if (objectiveType != QuestObjectiveType.KillEnemy) return false;
      if (requireEliteKill && !isElite) return false;
      if (requireNoDamageTaken && !noDamageTaken) return false;

      switch (targetEnemyType)
      {
        case QuestEnemyType.AnySkeleton:
          return killedType == QuestEnemyType.SkeletonWarrior ||
                 killedType == QuestEnemyType.SkeletonMinion ||
                 killedType == QuestEnemyType.SkeletonRogue ||
                 killedType == QuestEnemyType.SkeletonMage ||
                 killedType == QuestEnemyType.AnySkeleton;

        case QuestEnemyType.AnyBoss:
          return killedType == QuestEnemyType.IceGolem ||
                 killedType == QuestEnemyType.RedIgnis ||
                 killedType == QuestEnemyType.DarknessIgnis ||
                 killedType == QuestEnemyType.AnyBoss;

        default:
          return targetEnemyType == killedType;
      }
    }

    public string FormatProgressText(int currentAmount, QuestStatus status, int? customTarget = null)
    {
      int target = customTarget.HasValue && customTarget.Value > 0 ? customTarget.Value : TargetAmount;
      int clamped = Mathf.Clamp(currentAmount, 0, target);

      if (status == QuestStatus.ReadyToTurnIn || status == QuestStatus.TurnedIn)
      {
        if (objectiveType == QuestObjectiveType.ClearFloor || objectiveType == QuestObjectiveType.ReachFloor)
        {
          return $"Completed (Floor {target})";
        }
        return $"Completed ({target}/{target})";
      }

      if (objectiveType == QuestObjectiveType.ClearFloor || objectiveType == QuestObjectiveType.ReachFloor)
      {
        return $"Floor {clamped}/{target}";
      }

      return $"{clamped}/{target}";
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
      if (string.IsNullOrEmpty(questId))
      {
        questId = name.Trim().ToLower().Replace(" ", "_");
      }

      if (objectiveType == QuestObjectiveType.EquipItem || objectiveType == QuestObjectiveType.ReachLocation)
      {
        targetAmount = 1;
      }

      if (targetAmount < 1) targetAmount = 1;
      if (minRequiredDay < 1) minRequiredDay = 1;
      if (maxAvailableDay < 0) maxAvailableDay = 0;
      if (goldReward < 0) goldReward = 0;
      if (expReward < 0) expReward = 0;

      if (itemRewards != null)
      {
        for (int i = 0; i < itemRewards.Count; i++)
        {
          if (itemRewards[i] != null && itemRewards[i].quantity < 1)
          {
            itemRewards[i].quantity = 1;
          }
        }
      }
    }
#endif
  }
}
