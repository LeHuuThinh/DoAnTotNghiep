using UnityEngine;
using UnityEngine.UI;
using TMPro;
using InfiniteLabyrinth.Interaction;
using InfiniteLabyrinth.Quest;

namespace InfiniteLabyrinth.UI
{
  public enum NpcHeadIconMode
  {
    FixedIcon,   // Luôn hiện 1 icon cố định (Blacksmith, EquipmentShop, SuppliesShop)
    QuestState   // Tự động đổi icon theo trạng thái nhiệm vụ (Quest / Ẩn / QuestCompleted)
  }

  /// <summary>
  /// Giao diện World-Space trên đầu NPC tại Làng Haven:
  /// - Hiển thị Tên NPC ngay trên đầu và Icon cao hơn một chút phía trên Tên.
  /// - Hỗ trợ 2 chế độ: FixedIcon (NPC dịch vụ) và QuestState (NPC giao nhiệm vụ).
  /// - Billboard xoay song song Camera và tự tắt Canvas khi ở xa để giữ 110+ FPS.
  /// </summary>
  public class NpcHeadUI : MonoBehaviour
  {
    [Header("=== THAM CHIẾU UI ===")]
    [SerializeField] private Canvas worldSpaceCanvas;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private Image iconImage;
    [SerializeField] private TextMeshProUGUI nameText;

    [Header("=== CHẾ ĐỘ & NỘI DUNG ===")]
    [SerializeField] private NpcHeadIconMode iconMode = NpcHeadIconMode.QuestState;
    [Tooltip("Tên NPC hiển thị. Nếu để trống sẽ tự lấy từ QuestGiver / Blacksmith / Shop")]
    [SerializeField] private string npcDisplayName = "";

    [Header("=== ICON DỊCH VỤ (CHẾ ĐỘ FIXED ICON) ===")]
    [SerializeField] private Sprite fixedIconSprite;

    [Header("=== ICON NHIỆM VỤ (CHẾ ĐỘ QUEST STATE) ===")]
    [SerializeField] private Sprite questAvailableSprite;
    [SerializeField] private Sprite questCompletedSprite;
    [Tooltip("Nếu bật, khi đang làm dở nhiệm vụ sẽ ẩn icon trên đầu (chỉ giữ tên NPC)")]
    [SerializeField] private bool hideIconWhileInProgress = true;
    [Tooltip("Sprite tùy chọn hiển thị mờ nếu tắt Hide Icon While In Progress")]
    [SerializeField] private Sprite questInProgressSprite;

    [Header("=== THAM CHIẾU QUEST GIVER (TỰ TÌM TRÊN CHA) ===")]
    [SerializeField] private Interaction.QuestGiverInteractable questGiver;

    [Header("=== HIỆU ỨNG NHẤP NHÔ ICON ===")]
    [SerializeField] private bool animateQuestIconBob = true;
    [SerializeField] private float bobAmplitude = 4f;
    [SerializeField] private float bobSpeed = 2.8f;

    [Header("=== BILLBOARD & TỐI ƯU HIỆU NĂNG ===")]
    [SerializeField] private bool lockYAxis = false;
    [SerializeField] private float maxVisibleDistance = 28f;
    [SerializeField] private float fadeStartDistance = 22f;

    private Transform cameraTransform;
    private Vector2 iconBaseAnchoredPos;
    private bool hasCachedIconPos = false;
    private bool isQuestIconAnimating = false;
    private bool isSubscribedToQuestManager = false;

    private void Awake()
    {
      ResolveReferences();
      CacheIconBasePos();
    }

    private void OnEnable()
    {
      SubscribeQuestEvents();
      RefreshDisplay();
    }

    private void Start()
    {
      CacheCamera();
      SubscribeQuestEvents();
      RefreshDisplay();
    }

    private void OnDisable()
    {
      UnsubscribeQuestEvents();
    }

    private void ResolveReferences()
    {
      if (worldSpaceCanvas == null) worldSpaceCanvas = GetComponent<Canvas>();
      if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();

      if (iconImage == null)
      {
        Transform iconTr = transform.Find("Icon");
        if (iconTr != null) iconImage = iconTr.GetComponent<Image>();
      }

      if (nameText == null)
      {
        Transform nameTr = transform.Find("NameText");
        if (nameTr != null) nameText = nameTr.GetComponent<TextMeshProUGUI>();
      }

      if (questGiver == null)
      {
        questGiver = GetComponentInParent<Interaction.QuestGiverInteractable>();
      }

      if (string.IsNullOrEmpty(npcDisplayName))
      {
        if (questGiver != null)
        {
          npcDisplayName = questGiver.TargetName;
        }
        else
        {
          var blacksmith = GetComponentInParent<Interaction.BlacksmithInteractable>();
          if (blacksmith != null)
          {
            npcDisplayName = blacksmith.TargetName;
          }
          else
          {
            var shop = GetComponentInParent<Interaction.ShopInteractable>();
            if (shop != null)
            {
              npcDisplayName = shop.TargetName;
            }
          }
        }
      }
    }

    private void CacheIconBasePos()
    {
      if (iconImage != null && !hasCachedIconPos)
      {
        iconBaseAnchoredPos = iconImage.rectTransform.anchoredPosition;
        hasCachedIconPos = true;
      }
    }

    private void CacheCamera()
    {
      if (Camera.main != null)
      {
        cameraTransform = Camera.main.transform;
      }
    }

    private void SubscribeQuestEvents()
    {
      if (isSubscribedToQuestManager || iconMode != NpcHeadIconMode.QuestState) return;
      if (QuestManager.HasInstance)
      {
        QuestManager.Instance.OnQuestListChanged += RefreshDisplay;
        isSubscribedToQuestManager = true;
      }
    }

    private void UnsubscribeQuestEvents()
    {
      if (!isSubscribedToQuestManager) return;
      if (QuestManager.HasInstance)
      {
        QuestManager.Instance.OnQuestListChanged -= RefreshDisplay;
      }
      isSubscribedToQuestManager = false;
    }

    /// <summary>
    /// Cấu hình nhanh bằng code (hữu ích cho Editor setup hoặc spawn runtime).
    /// </summary>
    public void Configure(NpcHeadIconMode mode, string displayName, Sprite fixedSprite = null, Sprite availableSprite = null, Sprite completedSprite = null)
    {
      iconMode = mode;
      npcDisplayName = displayName;
      if (fixedSprite != null) fixedIconSprite = fixedSprite;
      if (availableSprite != null) questAvailableSprite = availableSprite;
      if (completedSprite != null) questCompletedSprite = completedSprite;
      RefreshDisplay();
    }

    public void RefreshDisplay()
    {
      ResolveReferences();

      if (nameText != null && !string.IsNullOrEmpty(npcDisplayName))
      {
        nameText.text = npcDisplayName;
      }

      if (iconImage == null) return;

      if (iconMode == NpcHeadIconMode.FixedIcon)
      {
        isQuestIconAnimating = false;
        ResetIconPosition();
        bool hasSprite = fixedIconSprite != null;
        iconImage.enabled = hasSprite;
        if (hasSprite)
        {
          iconImage.sprite = fixedIconSprite;
          iconImage.color = Color.white;
        }
        return;
      }

      // QuestState Mode
      if (!isSubscribedToQuestManager) SubscribeQuestEvents();

      if (questGiver == null)
      {
        isQuestIconAnimating = false;
        iconImage.enabled = false;
        return;
      }

      QuestHeadIconState state = questGiver.GetHeadIconState();
      switch (state)
      {
        case QuestHeadIconState.Completed:
          iconImage.enabled = questCompletedSprite != null;
          iconImage.sprite = questCompletedSprite;
          iconImage.color = Color.white;
          isQuestIconAnimating = true;
          break;

        case QuestHeadIconState.Available:
          iconImage.enabled = questAvailableSprite != null;
          iconImage.sprite = questAvailableSprite;
          iconImage.color = Color.white;
          isQuestIconAnimating = true;
          break;

        case QuestHeadIconState.InProgress:
          isQuestIconAnimating = false;
          ResetIconPosition();
          if (hideIconWhileInProgress || questInProgressSprite == null)
          {
            iconImage.enabled = false;
          }
          else
          {
            iconImage.enabled = true;
            iconImage.sprite = questInProgressSprite;
            iconImage.color = new Color(1f, 1f, 1f, 0.55f);
          }
          break;

        default: // None
          isQuestIconAnimating = false;
          ResetIconPosition();
          iconImage.enabled = false;
          break;
      }
    }

    private void ResetIconPosition()
    {
      if (iconImage != null && hasCachedIconPos)
      {
        iconImage.rectTransform.anchoredPosition = iconBaseAnchoredPos;
      }
    }

    private void LateUpdate()
    {
      if (cameraTransform == null)
      {
        CacheCamera();
        if (cameraTransform == null) return;
      }

      float distSqr = (transform.position - cameraTransform.position).sqrMagnitude;
      float maxDistSqr = maxVisibleDistance * maxVisibleDistance;

      if (distSqr > maxDistSqr)
      {
        SetCanvasVisible(false, 0f);
        return;
      }

      float alpha = 1f;
      if (maxVisibleDistance > fadeStartDistance)
      {
        float dist = Mathf.Sqrt(distSqr);
        if (dist > fadeStartDistance)
        {
          alpha = Mathf.Clamp01(1f - (dist - fadeStartDistance) / (maxVisibleDistance - fadeStartDistance));
        }
      }

      SetCanvasVisible(alpha > 0.01f, alpha);
      if (alpha <= 0.01f) return;

      // Xoay Billboard song song Camera
      if (lockYAxis)
      {
        Vector3 camEuler = cameraTransform.rotation.eulerAngles;
        transform.rotation = Quaternion.Euler(0f, camEuler.y, 0f);
      }
      else
      {
        transform.rotation = cameraTransform.rotation;
      }

      // Nhấp nhô nhẹ icon Quest / QuestCompleted
      if (animateQuestIconBob && isQuestIconAnimating && iconImage != null && iconImage.enabled && hasCachedIconPos)
      {
        float offsetY = Mathf.Sin(Time.time * bobSpeed) * bobAmplitude;
        iconImage.rectTransform.anchoredPosition = new Vector2(iconBaseAnchoredPos.x, iconBaseAnchoredPos.y + offsetY);
      }
    }

    private void SetCanvasVisible(bool visible, float alpha)
    {
      if (worldSpaceCanvas != null && worldSpaceCanvas.enabled != visible)
      {
        worldSpaceCanvas.enabled = visible;
      }
      if (canvasGroup != null)
      {
        canvasGroup.alpha = alpha;
      }
    }
  }
}
