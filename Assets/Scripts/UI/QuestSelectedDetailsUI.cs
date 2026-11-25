using UnityEngine;
using UnityEngine.UI;
using TMPro;
using InfiniteLabyrinth.Quest;

namespace InfiniteLabyrinth.UI
{
  /// <summary>
  /// Hiển thị thông tin nhiệm vụ đang theo dõi (Tracked Quest) ở góc màn hình gameplay (QuestSelectedDetails trong Canvas).
  /// Tự động cập nhật tiến độ thời gian thực và ẩn mượt mà khi chưa có nhiệm vụ nào được theo dõi.
  /// </summary>
  public class QuestSelectedDetailsUI : MonoBehaviour
  {
    public static QuestSelectedDetailsUI Instance { get; private set; }

    [Header("=== THAM CHIẾU UI ===")]
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private TextMeshProUGUI questNameText;
    [SerializeField] private TextMeshProUGUI questDetailsText;
    [SerializeField] private TextMeshProUGUI progressText;

    [Header("=== MÀU TIẾN ĐỘ ===")]
    [SerializeField] private Color inProgressColor = Color.white;
    [SerializeField] private Color readyToTurnInColor = new Color(1f, 0.85f, 0.3f, 1f);

    [Header("=== VỊ TRÍ THEO NỀN TẢNG ===")]
    [Tooltip("Vị trí X của QuestSelectedDetails khi chơi trên PC (không có nút túi đồ Mobile)")]
    [SerializeField] private float pcAnchoredX = 293f;
    [Tooltip("Vị trí X của QuestSelectedDetails khi chơi trên Android / Mobile (tránh đè nút túi đồ)")]
    [SerializeField] private float mobileAnchoredX = 405f;

    private bool isSubscribed = false;

    private void Awake()
    {
      if (Instance != null && Instance != this)
      {
        Destroy(gameObject);
        return;
      }
      Instance = this;

      AutoFindReferences();
      if (canvasGroup != null)
      {
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
      }
      ApplyPlatformPosition();
    }

    private void OnEnable()
    {
      SubscribeEvents();
      ApplyPlatformPosition();
      RefreshDisplay();
    }

    private void Start()
    {
      SubscribeEvents();
      ApplyPlatformPosition();
      RefreshDisplay();
    }

    private void OnDisable()
    {
      UnsubscribeEvents();
    }

    private void OnDestroy()
    {
      UnsubscribeEvents();
      if (Instance == this) Instance = null;
    }

    [ContextMenu("Auto Find References")]
    public void AutoFindReferences()
    {
      if (canvasGroup == null)
      {
        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();
      }

      if (questNameText == null) questNameText = transform.Find("QuestName")?.GetComponent<TextMeshProUGUI>();
      if (questDetailsText == null) questDetailsText = transform.Find("QuestDetails")?.GetComponent<TextMeshProUGUI>();
      if (progressText == null) progressText = transform.Find("Progress")?.GetComponent<TextMeshProUGUI>();
    }

    private void SubscribeEvents()
    {
      if (isSubscribed || !QuestManager.HasInstance) return;
      var qm = QuestManager.Instance;
      qm.OnQuestListChanged += RefreshDisplay;
      qm.OnTrackedQuestChanged += HandleTrackedQuestChanged;
      qm.OnQuestProgressUpdated += HandleQuestProgressUpdated;
      isSubscribed = true;
    }

    private void UnsubscribeEvents()
    {
      if (!isSubscribed) return;
      if (QuestManager.HasInstance)
      {
        var qm = QuestManager.Instance;
        qm.OnQuestListChanged -= RefreshDisplay;
        qm.OnTrackedQuestChanged -= HandleTrackedQuestChanged;
        qm.OnQuestProgressUpdated -= HandleQuestProgressUpdated;
      }
      isSubscribed = false;
    }

    private void HandleTrackedQuestChanged(QuestData quest)
    {
      RefreshDisplay();
    }

    private void HandleQuestProgressUpdated(QuestData quest, int current, int target)
    {
      RefreshDisplay();
    }

    private bool IsMobileLayoutActive()
    {
      if (MobileControlsManager.Instance != null)
      {
        return MobileControlsManager.Instance.IsMobileActive;
      }
      return Application.isMobilePlatform;
    }

    public void ApplyPlatformPosition()
    {
      if (!(transform is RectTransform rectTransform)) return;
      Vector2 pos = rectTransform.anchoredPosition;
      pos.x = IsMobileLayoutActive() ? mobileAnchoredX : pcAnchoredX;
      rectTransform.anchoredPosition = pos;
    }

    public void RefreshDisplay()
    {
      AutoFindReferences();
      ApplyPlatformPosition();
      if (!isSubscribed) SubscribeEvents();

      QuestRuntimeState state = QuestManager.HasInstance ? QuestManager.Instance.GetTrackedQuestState() : null;
      if (state == null || state.quest == null)
      {
        if (canvasGroup != null)
        {
          canvasGroup.alpha = 0f;
          canvasGroup.interactable = false;
          canvasGroup.blocksRaycasts = false;
        }
        return;
      }

      QuestData quest = state.quest;
      int effectiveTarget = state.EffectiveTargetAmount;
      bool isReady = state.status == QuestStatus.ReadyToTurnIn;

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

      if (canvasGroup != null)
      {
        canvasGroup.alpha = 1f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
      }
    }
  }
}
