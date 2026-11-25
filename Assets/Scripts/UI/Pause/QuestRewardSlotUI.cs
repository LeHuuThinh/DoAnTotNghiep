using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using InfiniteLabyrinth.Inventory;

namespace InfiniteLabyrinth.UI
{
  /// <summary>
  /// Ô hiển thị vật phẩm phần thưởng nhiệm vụ: tái tạo đúng visual rarity của InventorySlotUI
  /// và hỗ trợ bấm vào để mở ItemDetailPopup xem thông tin chi tiết vật phẩm.
  /// </summary>
  public class QuestRewardSlotUI : MonoBehaviour
  {
    [SerializeField] private Image itemIcon;
    [SerializeField] private Image rarityBg;
    [SerializeField] private Image rarityBar;
    [SerializeField] private Image borderImage;
    [SerializeField] private TextMeshProUGUI stackCountText;
    [SerializeField] private Button slotButton;

    private ItemData boundItem;
    private Action<ItemData, RectTransform> onClickedCallback;

    private static readonly Color SlotNormalTint = new Color(0.078431375f, 0.08235294f, 0.0627451f, 0.88235295f);
    private static readonly Color SlotHighlightTint = new Color(0.20784314f, 0.1764706f, 0.11764706f, 0.88235295f);

    private void Awake()
    {
      AutoFindReferences();
      ConfigureSlotButton();
    }

    public void AutoFindReferences()
    {
      if (itemIcon == null) itemIcon = transform.Find("ItemIcon")?.GetComponent<Image>();
      if (rarityBg == null) rarityBg = transform.Find("RarityBG")?.GetComponent<Image>();
      if (rarityBar == null) rarityBar = transform.Find("RarityBar")?.GetComponent<Image>();
      if (borderImage == null) borderImage = transform.Find("Border")?.GetComponent<Image>();
      if (stackCountText == null) stackCountText = transform.Find("StackCountText")?.GetComponent<TextMeshProUGUI>();
      if (slotButton == null) slotButton = GetComponent<Button>();

      // Để raycast tập trung vào Button gốc của RewardItem giống InventorySlot
      if (rarityBg != null) rarityBg.raycastTarget = false;
      if (rarityBar != null) rarityBar.raycastTarget = false;
      if (borderImage != null) borderImage.raycastTarget = false;
      if (itemIcon != null) itemIcon.raycastTarget = false;
      if (stackCountText != null) stackCountText.raycastTarget = false;
    }

    private void ConfigureSlotButton()
    {
      if (slotButton == null) slotButton = GetComponent<Button>();
      if (slotButton == null) return;

      Image rootImg = GetComponent<Image>();
      if (rootImg != null)
      {
        rootImg.color = Color.white;
        rootImg.raycastTarget = true;
        if (slotButton.targetGraphic == null)
        {
          slotButton.targetGraphic = rootImg;
        }
      }

      ColorBlock colors = slotButton.colors;
      colors.normalColor = SlotNormalTint;
      colors.highlightedColor = SlotHighlightTint;
      colors.pressedColor = SlotHighlightTint;
      colors.selectedColor = SlotNormalTint;
      colors.disabledColor = SlotNormalTint;
      colors.colorMultiplier = 1f;
      colors.fadeDuration = 0.1f;
      slotButton.colors = colors;

      slotButton.onClick.RemoveListener(HandleClick);
      slotButton.onClick.AddListener(HandleClick);
    }

    private void HandleClick()
    {
      if (boundItem == null) return;
      onClickedCallback?.Invoke(boundItem, transform as RectTransform);
    }

    public void Bind(ItemData item, int quantity, Action<ItemData, RectTransform> onClicked = null)
    {
      AutoFindReferences();
      ConfigureSlotButton();

      if (item == null || quantity <= 0)
      {
        boundItem = null;
        onClickedCallback = null;
        gameObject.SetActive(false);
        return;
      }

      boundItem = item;
      onClickedCallback = onClicked;
      gameObject.SetActive(true);

      if (itemIcon != null)
      {
        if (item.Icon != null)
        {
          itemIcon.gameObject.SetActive(true);
          itemIcon.enabled = true;
          itemIcon.sprite = item.Icon;
          itemIcon.color = Color.white;
        }
        else
        {
          itemIcon.gameObject.SetActive(false);
        }
      }

      Color rarityColor = item.Rarity.GetRarityColor();
      if (rarityBg != null)
      {
        rarityBg.gameObject.SetActive(true);
        rarityBg.enabled = true;
        rarityBg.color = rarityColor;
      }

      if (rarityBar != null)
      {
        rarityBar.gameObject.SetActive(true);
        rarityBar.enabled = true;
        rarityBar.color = rarityColor;
      }

      if (stackCountText != null)
      {
        if (quantity > 1)
        {
          stackCountText.gameObject.SetActive(true);
          stackCountText.text = quantity.ToString();
        }
        else
        {
          stackCountText.gameObject.SetActive(false);
        }
      }
    }
  }
}
