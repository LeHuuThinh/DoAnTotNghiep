using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using InfiniteLabyrinth.Inventory;
using InfiniteLabyrinth.Quest;

namespace InfiniteLabyrinth.UI
{
  /// <summary>
  /// Điều khiển 1 thẻ Nhiệm Vụ (QuestItem) trong danh sách nhiệm vụ ở PauseMenu.
  /// Hiển thị: Tên, Icon trạng thái (Quest / QuestCompleted), Mô tả, Tiến độ, Phần thưởng Item, Vàng và khung CurrentSelectedQuest.
  /// </summary>
  public class QuestItemUI : MonoBehaviour
  {
    [Header("=== THÔNG TIN NHIỆM VỤ ===")]
    [SerializeField] private TextMeshProUGUI questNameText;
    [SerializeField] private Image iconStateImage;
    [SerializeField] private TextMeshProUGUI questDetailsText;
    [SerializeField] private TextMeshProUGUI progressText;

    [Header("=== CHỌN THEO DÕI NHIỆM VỤ ===")]
    [SerializeField] private GameObject currentSelectedQuestFrame;
    [SerializeField] private Button selectButton;

    [Header("=== PHẦN THƯỞNG ===")]
    [SerializeField] private Transform rewardHorizontalContainer;
    [SerializeField] private QuestRewardSlotUI rewardItemTemplate;
    [SerializeField] private GameObject goldRewardRoot;
    [SerializeField] private TextMeshProUGUI goldValueText;
    [SerializeField] private bool hideGoldWhenZero = true;

    [Header("=== MÀU TIẾN ĐỘ ===")]
    [SerializeField] private Color inProgressColor = Color.white;
    [SerializeField] private Color readyToTurnInColor = new Color(1f, 0.85f, 0.3f, 1f);

    private readonly List<QuestRewardSlotUI> rewardPool = new List<QuestRewardSlotUI>();
    private QuestData boundQuest;
    private Action<QuestData> onSelectedCallback;
    private Action<ItemData, RectTransform> onRewardClickedCallback;

    private void Awake()
    {
      AutoFindReferences();
      BindSelectButton();
      if (rewardItemTemplate != null)
      {
        rewardItemTemplate.gameObject.SetActive(false);
      }
      SetSelected(false);
    }

    public void AutoFindReferences()
    {
      if (questNameText == null) questNameText = transform.Find("QuestName")?.GetComponent<TextMeshProUGUI>();
      if (iconStateImage == null) iconStateImage = transform.Find("IconState")?.GetComponent<Image>();
      if (questDetailsText == null) questDetailsText = transform.Find("QuestDetails")?.GetComponent<TextMeshProUGUI>();
      if (progressText == null) progressText = transform.Find("Progress")?.GetComponent<TextMeshProUGUI>();
      if (currentSelectedQuestFrame == null) currentSelectedQuestFrame = transform.Find("CurrentSelectedQuest")?.gameObject;
      if (selectButton == null)
      {
        selectButton = GetComponent<Button>();
        if (selectButton == null && questNameText != null)
        {
          selectButton = questNameText.GetComponent<Button>();
        }
      }

      Transform rewardList = transform.Find("RewardList");
      if (rewardList != null)
      {
        if (rewardHorizontalContainer == null)
        {
          rewardHorizontalContainer = rewardList.Find("RewardHorizontalView");
        }
        if (rewardItemTemplate == null && rewardHorizontalContainer != null)
        {
          Transform itemTr = rewardHorizontalContainer.Find("RewardItem");
          if (itemTr != null)
          {
            rewardItemTemplate = itemTr.GetComponent<QuestRewardSlotUI>();
          }
        }
        if (goldRewardRoot == null)
        {
          goldRewardRoot = rewardList.Find("GoldReward")?.gameObject;
        }
        if (goldValueText == null && goldRewardRoot != null)
        {
          goldValueText = goldRewardRoot.transform.Find("Value")?.GetComponent<TextMeshProUGUI>();
        }
      }
    }

    public QuestData BoundQuest => boundQuest;

    private void BindSelectButton()
    {
      if (selectButton != null)
      {
        selectButton.onClick.RemoveListener(HandleClick);
        selectButton.onClick.AddListener(HandleClick);
      }
    }

    private void HandleClick()
    {
      if (boundQuest != null)
      {
        onSelectedCallback?.Invoke(boundQuest);
      }
    }

    public void SetSelected(bool selected)
    {
      if (currentSelectedQuestFrame != null)
      {
        currentSelectedQuestFrame.SetActive(selected);
      }
    }

    public void Bind(
      QuestRuntimeState state,
      Sprite inProgressIcon,
      Sprite completedIcon,
      bool isSelected = false,
      Action<QuestData> onSelected = null,
      Action<ItemData, RectTransform> onRewardClicked = null)
    {
      AutoFindReferences();
      BindSelectButton();

      if (state == null || state.quest == null)
      {
        boundQuest = null;
        onSelectedCallback = null;
        onRewardClickedCallback = null;
        SetSelected(false);
        gameObject.SetActive(false);
        return;
      }

      gameObject.SetActive(true);
      QuestData quest = state.quest;
      boundQuest = quest;
      onSelectedCallback = onSelected;
      onRewardClickedCallback = onRewardClicked;
      SetSelected(isSelected);
      bool isReady = state.status == QuestStatus.ReadyToTurnIn;
      int effectiveTarget = state.EffectiveTargetAmount;

      if (questNameText != null)
      {
        questNameText.text = quest.GetDisplayName(effectiveTarget);
      }

      if (questDetailsText != null)
      {
        questDetailsText.text = quest.GetDisplayDescription(effectiveTarget);
      }

      if (progressText != null)
      {
        int clamped = Mathf.Clamp(state.currentAmount, 0, effectiveTarget);
        progressText.text = $"{clamped}/{effectiveTarget}";
        progressText.color = isReady ? readyToTurnInColor : inProgressColor;
      }

      if (iconStateImage != null)
      {
        Sprite targetSprite = isReady ? completedIcon : inProgressIcon;
        iconStateImage.enabled = targetSprite != null;
        if (targetSprite != null)
        {
          iconStateImage.sprite = targetSprite;
        }
      }

      // Phần thưởng Vàng
      if (goldRewardRoot != null)
      {
        bool showGold = !hideGoldWhenZero || quest.GoldReward > 0;
        goldRewardRoot.SetActive(showGold);
        if (showGold && goldValueText != null)
        {
          goldValueText.text = quest.GoldReward.ToString();
        }
      }

      // Phần thưởng Vật phẩm (Horizontal List)
      BindItemRewards(quest.ItemRewards);
    }

    private void BindItemRewards(IReadOnlyList<QuestItemReward> rewards)
    {
      for (int i = 0; i < rewardPool.Count; i++)
      {
        if (rewardPool[i] != null)
        {
          rewardPool[i].gameObject.SetActive(false);
        }
      }

      if (rewardItemTemplate != null)
      {
        rewardItemTemplate.gameObject.SetActive(false);
      }

      if (rewardHorizontalContainer == null || rewardItemTemplate == null) return;

      if (rewards == null || rewards.Count == 0)
      {
        rewardHorizontalContainer.gameObject.SetActive(false);
        return;
      }

      rewardHorizontalContainer.gameObject.SetActive(true);

      int activeIdx = 0;
      for (int i = 0; i < rewards.Count; i++)
      {
        var r = rewards[i];
        if (r == null || r.item == null || r.quantity <= 0) continue;

        QuestRewardSlotUI slot = GetOrCreateRewardSlot(activeIdx);
        slot.transform.SetAsLastSibling();
        slot.Bind(r.item, r.quantity, onRewardClickedCallback);
        activeIdx++;
      }

      if (activeIdx == 0)
      {
        rewardHorizontalContainer.gameObject.SetActive(false);
      }
    }

    private QuestRewardSlotUI GetOrCreateRewardSlot(int poolIndex)
    {
      while (rewardPool.Count <= poolIndex)
      {
        GameObject clone = Instantiate(rewardItemTemplate.gameObject, rewardHorizontalContainer);
        clone.name = $"RewardItem_{rewardPool.Count}";
        var slot = clone.GetComponent<QuestRewardSlotUI>();
        if (slot == null)
        {
          slot = clone.AddComponent<QuestRewardSlotUI>();
        }
        rewardPool.Add(slot);
      }
      return rewardPool[poolIndex];
    }
  }
}
