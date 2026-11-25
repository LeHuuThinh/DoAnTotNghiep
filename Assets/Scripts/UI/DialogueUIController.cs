using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using TMPro;
using InfiniteLabyrinth.Interaction;
using InfiniteLabyrinth.Quest;

namespace InfiniteLabyrinth.UI
{
  /// <summary>
  /// Điều khiển hộp thoại NPC ở cạnh dưới màn hình (DialogueUI):
  /// - Chạy chữ từng ký tự (Typewriter) không cấp phát rác bằng TMP maxVisibleCharacters.
  /// - Nhấp nhô mũi tên InteractArrow khi câu thoại chạy xong.
  /// - Bấm/chạm vào bất kỳ đâu trên hộp thoại (hoặc F/Space/Enter) để tua nhanh hoặc qua câu tiếp theo.
  /// - Ở câu cuối cùng (nếu cần quyết định), bật cụm lựa chọn kiểu Interact (Nhận / Từ chối hoặc Hoàn thành / Đóng).
  /// </summary>
  public class DialogueUIController : MonoBehaviour, IPointerClickHandler
  {
    private enum DialogueActionMode
    {
      None,
      OfferQuest,
      CompleteQuest
    }

    public static DialogueUIController Instance { get; private set; }
    public static bool IsOpen { get; private set; } = false;
    public static int LastClosedFrame { get; private set; } = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
      Instance = null;
      IsOpen = false;
      LastClosedFrame = -1;
    }

    [Header("=== THAM CHIẾU UI ===")]
    [SerializeField] private CanvasGroup rootCanvasGroup;
    [SerializeField] private TextMeshProUGUI npcNameText;
    [SerializeField] private TextMeshProUGUI dialogueText;
    [SerializeField] private RectTransform interactArrow;

    [Header("=== CỤM LỰA CHỌN INTERACT (NHẬN / TỪ CHỐI / HOÀN THÀNH) ===")]
    [SerializeField] private GameObject choiceContainer;
    [SerializeField] private Button primaryChoiceButton;
    [SerializeField] private TextMeshProUGUI primaryChoiceLabel;
    [SerializeField] private TextMeshProUGUI primaryChoiceKeyText;
    [SerializeField] private Button secondaryChoiceButton;
    [SerializeField] private TextMeshProUGUI secondaryChoiceLabel;
    [SerializeField] private TextMeshProUGUI secondaryChoiceKeyText;

    [Header("=== HIỆU ỨNG CHỮ & MŨI TÊN ===")]
    [Tooltip("Số ký tự hiện ra mỗi giây")]
    [SerializeField] private float charsPerSecond = 45f;
    [Tooltip("Biên độ nhấp nhô lên xuống của InteractArrow (pixel)")]
    [SerializeField] private float arrowBobAmplitude = 6f;
    [Tooltip("Tốc độ nhấp nhô của InteractArrow")]
    [SerializeField] private float arrowBobSpeed = 5f;
    [Tooltip("Thời gian Fade In / Out khung hội thoại")]
    [SerializeField] private float fadeDuration = 0.14f;

    private readonly List<string> currentLines = new List<string>();
    private int currentLineIndex = 0;
    private bool isTyping = false;
    private bool isShowingChoices = false;
    private int openedFrame = -1;

    private QuestGiverInteractable currentNpc;
    private QuestData currentQuest;
    private DialogueActionMode actionMode = DialogueActionMode.None;

    private Coroutine typeRoutine;
    private Coroutine fadeRoutine;
    private PlayerController cachedPlayerController;
    private Vector2 arrowBaseAnchoredPos;
    private bool hasCachedArrowPos = false;

    private void Awake()
    {
      if (Instance != null && Instance != this)
      {
        Destroy(gameObject);
        return;
      }
      Instance = this;

      AutoFindReferences();
      CacheArrowBasePosition();
      BindChoiceButtons();

      // Đảm bảo DialogueUI luôn active để nhận event, ẩn bằng CanvasGroup giống ShopUIController
      if (rootCanvasGroup != null)
      {
        rootCanvasGroup.alpha = 0f;
        rootCanvasGroup.interactable = false;
        rootCanvasGroup.blocksRaycasts = false;
      }

      if (interactArrow != null) interactArrow.gameObject.SetActive(false);
      if (choiceContainer != null) choiceContainer.SetActive(false);

      IsOpen = false;

      QuestGiverInteractable.OnQuestDialogueRequested -= HandleQuestDialogueRequested;
      QuestGiverInteractable.OnQuestDialogueRequested += HandleQuestDialogueRequested;
    }

    private void OnDestroy()
    {
      QuestGiverInteractable.OnQuestDialogueRequested -= HandleQuestDialogueRequested;
      if (Instance == this)
      {
        Instance = null;
        IsOpen = false;
      }
    }

    [ContextMenu("Auto Find References")]
    public void AutoFindReferences()
    {
      if (rootCanvasGroup == null)
      {
        rootCanvasGroup = GetComponent<CanvasGroup>();
        if (rootCanvasGroup == null) rootCanvasGroup = gameObject.AddComponent<CanvasGroup>();
      }

      if (npcNameText == null)
      {
        npcNameText = transform.Find("NpcName")?.GetComponent<TextMeshProUGUI>();
      }

      if (dialogueText == null)
      {
        dialogueText = transform.Find("DialogueText")?.GetComponent<TextMeshProUGUI>();
      }

      if (interactArrow == null)
      {
        interactArrow = transform.Find("InteractArrow") as RectTransform;
      }

      if (choiceContainer == null)
      {
        choiceContainer = transform.Find("ChoiceContainer")?.gameObject;
      }

      if (choiceContainer != null)
      {
        Transform primaryTr = choiceContainer.transform.Find("ChoicePrimary");
        if (primaryTr != null)
        {
          if (primaryChoiceButton == null) primaryChoiceButton = primaryTr.GetComponent<Button>();
          if (primaryChoiceLabel == null)
          {
            primaryChoiceLabel = primaryTr.Find("PickupText")?.GetComponent<TextMeshProUGUI>()
                              ?? primaryTr.Find("Label")?.GetComponent<TextMeshProUGUI>();
          }
          if (primaryChoiceKeyText == null)
          {
            primaryChoiceKeyText = primaryTr.Find("KeyIcon/Text")?.GetComponent<TextMeshProUGUI>();
          }
        }

        Transform secondaryTr = choiceContainer.transform.Find("ChoiceSecondary");
        if (secondaryTr != null)
        {
          if (secondaryChoiceButton == null) secondaryChoiceButton = secondaryTr.GetComponent<Button>();
          if (secondaryChoiceLabel == null)
          {
            secondaryChoiceLabel = secondaryTr.Find("PickupText")?.GetComponent<TextMeshProUGUI>()
                                ?? secondaryTr.Find("Label")?.GetComponent<TextMeshProUGUI>();
          }
          if (secondaryChoiceKeyText == null)
          {
            secondaryChoiceKeyText = secondaryTr.Find("KeyIcon/Text")?.GetComponent<TextMeshProUGUI>();
          }
        }
      }
    }

    private void CacheArrowBasePosition()
    {
      if (interactArrow != null && !hasCachedArrowPos)
      {
        arrowBaseAnchoredPos = interactArrow.anchoredPosition;
        hasCachedArrowPos = true;
      }
    }

    private void BindChoiceButtons()
    {
      if (primaryChoiceButton != null)
      {
        primaryChoiceButton.onClick.RemoveListener(OnPrimaryChoiceClicked);
        primaryChoiceButton.onClick.AddListener(OnPrimaryChoiceClicked);
      }

      if (secondaryChoiceButton != null)
      {
        secondaryChoiceButton.onClick.RemoveListener(OnSecondaryChoiceClicked);
        secondaryChoiceButton.onClick.AddListener(OnSecondaryChoiceClicked);
      }
    }

    private void Update()
    {
      if (!IsOpen) return;

      // Nhấp nhô InteractArrow khi câu thoại đã chạy xong và chưa hiện Choice
      if (interactArrow != null && interactArrow.gameObject.activeSelf && hasCachedArrowPos)
      {
        float yOffset = Mathf.Sin(Time.unscaledTime * arrowBobSpeed) * arrowBobAmplitude;
        interactArrow.anchoredPosition = new Vector2(arrowBaseAnchoredPos.x, arrowBaseAnchoredPos.y + yOffset);
      }

      if (Keyboard.current == null || Time.frameCount == openedFrame) return;

      if (Keyboard.current.escapeKey.wasPressedThisFrame)
      {
        if (isShowingChoices)
        {
          OnSecondaryChoiceClicked();
        }
        else
        {
          CloseDialogue();
        }
        return;
      }

      if (isShowingChoices)
      {
        if (Keyboard.current.fKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.digit1Key.wasPressedThisFrame)
        {
          OnPrimaryChoiceClicked();
        }
        else if (Keyboard.current.digit2Key.wasPressedThisFrame)
        {
          OnSecondaryChoiceClicked();
        }
        return;
      }

      if (Keyboard.current.fKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame)
      {
        AdvanceOrCompleteLine();
      }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
      if (!IsOpen) return;
      if (isShowingChoices) return; // Khi đang hiện lựa chọn, người chơi phải bấm vào nút lựa chọn
      AdvanceOrCompleteLine();
    }

    private void HandleQuestDialogueRequested(QuestGiverInteractable npc, QuestData primaryQuest)
    {
      OpenQuestDialogue(npc, primaryQuest);
    }

    public void OpenQuestDialogue(QuestGiverInteractable npc, QuestData quest)
    {
      if (npc == null) return;

      QuestManager.EnsureInstance();
      var qm = QuestManager.Instance;

      currentNpc = npc;
      currentQuest = quest;
      currentLines.Clear();
      actionMode = DialogueActionMode.None;

      if (quest == null)
      {
        CopyOrFallbackLines(npc.IdleDialogueLines, "Be careful inside the Labyrinth, adventurer.");
      }
      else
      {
        QuestStatus status = qm.GetQuestStatus(quest);
        if (status == QuestStatus.ReadyToTurnIn)
        {
          actionMode = DialogueActionMode.CompleteQuest;
          CopyOrFallbackLines(
            quest.CompletedDialogueLines,
            $"Splendid work! You have completed '{quest.QuestName}'. Claim your reward?"
          );
        }
        else if (qm.CanAcceptQuest(quest))
        {
          actionMode = DialogueActionMode.OfferQuest;
          if (quest.OfferDialogueLines != null && quest.OfferDialogueLines.Count > 0)
          {
            CopyOrFallbackLines(quest.OfferDialogueLines, "");
          }
          else
          {
            currentLines.Add($"Greetings, adventurer. Would you help me with '{quest.QuestName}'?");
            if (!string.IsNullOrWhiteSpace(quest.Description))
            {
              currentLines.Add(quest.Description);
            }
          }
        }
        else if (status == QuestStatus.InProgress)
        {
          int progress = qm.GetQuestProgress(quest);
          CopyOrFallbackLines(
            quest.InProgressDialogueLines,
            $"Have you finished '{quest.QuestName}' yet? ({quest.FormatProgressText(progress, status)})"
          );
        }
        else
        {
          if (quest.TurnedInDialogueLines != null && quest.TurnedInDialogueLines.Count > 0)
          {
            CopyOrFallbackLines(quest.TurnedInDialogueLines, "");
          }
          else
          {
            CopyOrFallbackLines(npc.IdleDialogueLines, "Thank you again for your help!");
          }
        }
      }

      OpenInternal(npc.TargetName);
    }

    private void CopyOrFallbackLines(IReadOnlyList<string> source, string fallback)
    {
      if (source != null)
      {
        for (int i = 0; i < source.Count; i++)
        {
          if (!string.IsNullOrWhiteSpace(source[i]))
          {
            currentLines.Add(source[i]);
          }
        }
      }

      if (currentLines.Count == 0 && !string.IsNullOrEmpty(fallback))
      {
        currentLines.Add(fallback);
      }
    }

    private void OpenInternal(string speakerName)
    {
      AutoFindReferences();
      CacheArrowBasePosition();
      BindChoiceButtons();

      IsOpen = true;
      openedFrame = Time.frameCount;
      isShowingChoices = false;
      currentLineIndex = 0;

      if (npcNameText != null)
      {
        npcNameText.text = string.IsNullOrEmpty(speakerName) ? "Villager" : speakerName;
      }

      if (choiceContainer != null) choiceContainer.SetActive(false);
      if (interactArrow != null) interactArrow.gameObject.SetActive(false);

      if (cachedPlayerController == null)
      {
        cachedPlayerController = FindAnyObjectByType<PlayerController>();
      }
      if (cachedPlayerController != null)
      {
        cachedPlayerController.LockMovement();
      }

      Cursor.lockState = CursorLockMode.None;
      Cursor.visible = true;

      if (EventSystem.current != null)
      {
        EventSystem.current.SetSelectedGameObject(null);
      }

      AudioManager.Instance?.PlayUIInteract1();

      if (fadeRoutine != null) StopCoroutine(fadeRoutine);
      fadeRoutine = StartCoroutine(FadeCanvasRoutine(1f, true));

      ShowLine(0);
    }

    public void CloseDialogue()
    {
      if (!IsOpen) return;

      IsOpen = false;
      LastClosedFrame = Time.frameCount;
      isTyping = false;
      isShowingChoices = false;

      if (typeRoutine != null)
      {
        StopCoroutine(typeRoutine);
        typeRoutine = null;
      }

      if (interactArrow != null) interactArrow.gameObject.SetActive(false);
      if (choiceContainer != null) choiceContainer.SetActive(false);

      if (EventSystem.current != null)
      {
        EventSystem.current.SetSelectedGameObject(null);
      }

      if (cachedPlayerController != null)
      {
        cachedPlayerController.UnlockMovement();
      }

      Cursor.lockState = CursorLockMode.Locked;
      Cursor.visible = false;

      if (fadeRoutine != null) StopCoroutine(fadeRoutine);
      fadeRoutine = StartCoroutine(FadeCanvasRoutine(0f, false));
    }

    private void ShowLine(int index)
    {
      if (index < 0 || index >= currentLines.Count)
      {
        CloseDialogue();
        return;
      }

      currentLineIndex = index;
      isShowingChoices = false;

      if (interactArrow != null) interactArrow.gameObject.SetActive(false);
      if (choiceContainer != null) choiceContainer.SetActive(false);

      if (typeRoutine != null) StopCoroutine(typeRoutine);
      typeRoutine = StartCoroutine(TypeLineRoutine(currentLines[currentLineIndex]));
    }

    private IEnumerator TypeLineRoutine(string line)
    {
      isTyping = true;

      if (dialogueText != null)
      {
        dialogueText.text = line;
        dialogueText.maxVisibleCharacters = 0;
        dialogueText.ForceMeshUpdate();

        int totalVisible = dialogueText.textInfo.characterCount;
        float speed = Mathf.Max(5f, charsPerSecond);
        float visibleCount = 0f;

        while (dialogueText.maxVisibleCharacters < totalVisible)
        {
          visibleCount += Time.unscaledDeltaTime * speed;
          dialogueText.maxVisibleCharacters = Mathf.Min(totalVisible, Mathf.FloorToInt(visibleCount));
          yield return null;
        }

        dialogueText.maxVisibleCharacters = int.MaxValue;
      }

      isTyping = false;
      typeRoutine = null;
      OnLineFinished();
    }

    private void AdvanceOrCompleteLine()
    {
      if (isTyping)
      {
        if (typeRoutine != null)
        {
          StopCoroutine(typeRoutine);
          typeRoutine = null;
        }
        isTyping = false;
        if (dialogueText != null)
        {
          dialogueText.maxVisibleCharacters = int.MaxValue;
        }
        OnLineFinished();
        return;
      }

      if (currentLineIndex + 1 < currentLines.Count)
      {
        AudioManager.Instance?.PlayUIInteract3();
        ShowLine(currentLineIndex + 1);
      }
      else
      {
        AudioManager.Instance?.PlayUIInteract3();
        CloseDialogue();
      }
    }

    private void OnLineFinished()
    {
      bool isLastLine = currentLineIndex >= currentLines.Count - 1;

      if (isLastLine && actionMode != DialogueActionMode.None && choiceContainer != null)
      {
        ShowChoiceButtons();
      }
      else
      {
        if (interactArrow != null)
        {
          interactArrow.gameObject.SetActive(true);
        }
      }
    }

    private void ShowChoiceButtons()
    {
      isShowingChoices = true;
      if (interactArrow != null) interactArrow.gameObject.SetActive(false);

      if (actionMode == DialogueActionMode.OfferQuest)
      {
        if (primaryChoiceLabel != null) primaryChoiceLabel.text = "Accept Quest";
        if (primaryChoiceKeyText != null) primaryChoiceKeyText.text = "F";
        if (secondaryChoiceLabel != null) secondaryChoiceLabel.text = "Decline";
        if (secondaryChoiceKeyText != null) secondaryChoiceKeyText.text = "Esc";
      }
      else if (actionMode == DialogueActionMode.CompleteQuest)
      {
        if (primaryChoiceLabel != null) primaryChoiceLabel.text = "Complete";
        if (primaryChoiceKeyText != null) primaryChoiceKeyText.text = "F";
        if (secondaryChoiceLabel != null) secondaryChoiceLabel.text = "Later";
        if (secondaryChoiceKeyText != null) secondaryChoiceKeyText.text = "Esc";
      }

      if (choiceContainer != null)
      {
        choiceContainer.SetActive(true);
      }
    }

    private void OnPrimaryChoiceClicked()
    {
      if (!IsOpen || !isShowingChoices) return;

      if (actionMode == DialogueActionMode.OfferQuest && currentQuest != null)
      {
        if (!QuestManager.Instance.AcceptQuest(currentQuest))
        {
          AudioManager.Instance?.PlayUIDisabledClick();
        }
        CloseDialogue();
      }
      else if (actionMode == DialogueActionMode.CompleteQuest && currentQuest != null)
      {
        if (QuestManager.Instance.TurnInQuest(currentQuest, out string failReason))
        {
          CloseDialogue();
        }
        else
        {
          AudioManager.Instance?.PlayUIDisabledClick();
          // Hiển thị thông báo lỗi (VD: túi đồ đầy) ngay trong thoại để người chơi biết
          actionMode = DialogueActionMode.None;
          currentLines.Clear();
          currentLines.Add(string.IsNullOrEmpty(failReason) ? "Cannot complete quest right now." : failReason);
          ShowLine(0);
        }
      }
    }

    private void OnSecondaryChoiceClicked()
    {
      if (!IsOpen) return;
      AudioManager.Instance?.PlayUIInteract3();
      CloseDialogue();
    }

    private IEnumerator FadeCanvasRoutine(float targetAlpha, bool enableInteraction)
    {
      if (rootCanvasGroup == null) yield break;

      if (enableInteraction)
      {
        rootCanvasGroup.blocksRaycasts = true;
        rootCanvasGroup.interactable = true;
      }
      else
      {
        rootCanvasGroup.blocksRaycasts = false;
        rootCanvasGroup.interactable = false;
      }

      float startAlpha = rootCanvasGroup.alpha;
      float elapsed = 0f;

      while (elapsed < fadeDuration)
      {
        elapsed += Time.unscaledDeltaTime;
        float t = fadeDuration > 0f ? Mathf.Clamp01(elapsed / fadeDuration) : 1f;
        rootCanvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, t);
        yield return null;
      }

      rootCanvasGroup.alpha = targetAlpha;
      fadeRoutine = null;
    }
  }
}
