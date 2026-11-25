using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using InfiniteLabyrinth.Inventory;
using InfiniteLabyrinth.Quest;

namespace InfiniteLabyrinth.UI
{
  /// <summary>
  /// Quản lý danh sách Nhiệm vụ đang nhận / đã hoàn thành bên phải PauseMenu (QuestListVerticalView).
  /// Tự động sinh các QuestItemUI từ mẫu, cập nhật ScrollRect và ẩn template gốc.
  /// </summary>
  public class QuestListUI : MonoBehaviour
  {
    [Header("=== THAM CHIẾU UI ===")]
    [SerializeField] private ScrollRect scrollRect;
    [SerializeField] private Transform contentContainer;
    [SerializeField] private QuestItemUI questItemTemplate;
    [SerializeField] private ItemDetailPopupUI itemDetailPopup;

    [Header("=== ICON TRẠNG THÁI NHIỆM VỤ ===")]
    [SerializeField] private Sprite questInProgressIcon;
    [SerializeField] private Sprite questCompletedIcon;

    [Header("=== TÙY CHỌN HIỂN THỊ ===")]
    [Tooltip("GameObject thông báo tùy chọn khi chưa có nhiệm vụ nào (có thể để trống)")]
    [SerializeField] private GameObject emptyStateObject;

    private readonly List<QuestItemUI> itemPool = new List<QuestItemUI>();
    private bool isInitialized = false;

    private void Awake()
    {
      EnsureInitialized();
    }

    private void OnEnable()
    {
      if (QuestManager.HasInstance)
      {
        QuestManager.Instance.OnQuestListChanged += RefreshList;
      }
      RefreshList();
    }

    private void OnDisable()
    {
      if (QuestManager.HasInstance)
      {
        QuestManager.Instance.OnQuestListChanged -= RefreshList;
      }
      HideItemDetailPopup();
    }

    public void AutoFindReferences()
    {
      if (contentContainer == null) contentContainer = transform;
      if (scrollRect == null) scrollRect = GetComponentInParent<ScrollRect>();

      if (questItemTemplate == null && contentContainer != null)
      {
        Transform itemTr = contentContainer.Find("QuestItem");
        if (itemTr != null)
        {
          questItemTemplate = itemTr.GetComponent<QuestItemUI>();
        }
      }

      if (itemDetailPopup == null)
      {
        itemDetailPopup = transform.root.GetComponentInChildren<ItemDetailPopupUI>(true);
      }
    }

    public void HideItemDetailPopup()
    {
      if (itemDetailPopup != null)
      {
        itemDetailPopup.HideImmediate();
      }
    }

    private void EnsureInitialized()
    {
      if (isInitialized) return;
      isInitialized = true;

      AutoFindReferences();

      if (questItemTemplate != null)
      {
        questItemTemplate.gameObject.SetActive(false);
      }
    }

    public void RefreshList()
    {
      EnsureInitialized();

      for (int i = 0; i < itemPool.Count; i++)
      {
        if (itemPool[i] != null)
        {
          itemPool[i].gameObject.SetActive(false);
        }
      }

      if (questItemTemplate != null)
      {
        questItemTemplate.gameObject.SetActive(false);
      }

      if (!QuestManager.HasInstance || contentContainer == null || questItemTemplate == null)
      {
        if (emptyStateObject != null) emptyStateObject.SetActive(true);
        return;
      }

      var quests = QuestManager.Instance.GetActiveAndReadyQuests();
      if (emptyStateObject != null)
      {
        emptyStateObject.SetActive(quests.Count == 0);
      }

      var trackedState = QuestManager.Instance.GetTrackedQuestState();
      string trackedId = (trackedState != null && trackedState.quest != null) ? trackedState.quest.QuestId : "";

      for (int i = 0; i < quests.Count; i++)
      {
        QuestItemUI itemUI = GetOrCreateQuestItem(i);
        itemUI.transform.SetAsLastSibling();
        bool isSelected = quests[i].quest != null &&
                          !string.IsNullOrEmpty(trackedId) &&
                          string.Equals(quests[i].quest.QuestId, trackedId, System.StringComparison.OrdinalIgnoreCase);
        itemUI.Bind(quests[i], questInProgressIcon, questCompletedIcon, isSelected, HandleQuestItemSelected, HandleRewardItemClicked);
      }

      // Cập nhật lại Layout và đưa thanh cuộn lên đầu
      if (contentContainer is RectTransform contentRect)
      {
        LayoutRebuilder.ForceRebuildLayoutImmediate(contentRect);
      }

      if (scrollRect != null)
      {
        scrollRect.verticalNormalizedPosition = 1f;
      }
    }

    private void HandleRewardItemClicked(ItemData item, RectTransform slotRect)
    {
      if (item == null) return;
      if (itemDetailPopup == null) AutoFindReferences();
      if (itemDetailPopup == null) return;

      AudioManager.Instance?.PlayUIInteract3();
      itemDetailPopup.ShowPreview(item, slotRect, null, true);
    }

    private void HandleQuestItemSelected(QuestData selectedQuest)
    {
      if (selectedQuest == null || !QuestManager.HasInstance) return;

      QuestManager.Instance.ToggleTrackedQuest(selectedQuest);
      AudioManager.Instance?.PlayUIInteract3();

      string trackedId = QuestManager.Instance.TrackedQuestId;
      for (int i = 0; i < itemPool.Count; i++)
      {
        var item = itemPool[i];
        if (item == null || !item.gameObject.activeSelf) continue;
        bool isSelected = item.BoundQuest != null &&
                          string.Equals(item.BoundQuest.QuestId, trackedId, System.StringComparison.OrdinalIgnoreCase);
        item.SetSelected(isSelected);
      }
    }

    private QuestItemUI GetOrCreateQuestItem(int poolIndex)
    {
      while (itemPool.Count <= poolIndex)
      {
        GameObject clone = Instantiate(questItemTemplate.gameObject, contentContainer);
        clone.name = $"QuestItem_{itemPool.Count}";
        var ui = clone.GetComponent<QuestItemUI>();
        if (ui == null)
        {
          ui = clone.AddComponent<QuestItemUI>();
        }
        itemPool.Add(ui);
      }
      return itemPool[poolIndex];
    }
  }
}
