using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using InfiniteLabyrinth.Progression;
using InfiniteLabyrinth.Inventory;

namespace InfiniteLabyrinth.UI
{
  /// <summary>
  /// Quản lý Modal giao diện Phân Bổ Điểm Tiềm Năng (RPG-05).
  /// Cho phép người chơi tăng/giảm điểm xem trước (Preview), Xác nhận lưu điểm vĩnh viễn,
  /// hoặc Tẩy điểm tiềm năng với chi phí X Vàng (cấu hình trong PlayerProgression Inspector).
  /// </summary>
  public class AttributeAllocationUI : MonoBehaviour
  {
    public static AttributeAllocationUI Instance { get; private set; }

    [Header("=== GIAO DIỆN CHÍNH (MODAL ROOT) ===")]
    [Tooltip("Panel gốc hoặc CanvasGroup của Modal")]
    [SerializeField] private CanvasGroup modalCanvasGroup;
    [Tooltip("GameObject gốc của Modal (dùng để SetActive nếu không dùng CanvasGroup)")]
    [SerializeField] private GameObject modalRoot;
    [Tooltip("Nút đóng [X] ở góc trên-phải")]
    [SerializeField] private Button closeButton;

    [Header("=== HIỂN THỊ ĐIỂM KHẢ DỤNG ===")]
    [Tooltip("Text hiển thị số điểm chưa dùng")]
    [SerializeField] private TextMeshProUGUI availablePointsText;

    [Header("=== HÀNG 1: SỨC TẤN CÔNG (ATK) ===")]
    [Tooltip("Placeholder Icon cho Sức Tấn Công")]
    [SerializeField] private Image atkIcon;
    [Tooltip("Text hiển thị chỉ số ATK hiện tại và xem trước")]
    [SerializeField] private TextMeshProUGUI atkValueText;
    [Tooltip("Text hiển thị số điểm đang cộng tạm (+X)")]
    [SerializeField] private TextMeshProUGUI atkPointsAddedText;
    [Tooltip("Nút giảm điểm tạm thời [-]")]
    [SerializeField] private Button atkMinusButton;
    [Tooltip("Nút tăng điểm tạm thời [+]")]
    [SerializeField] private Button atkPlusButton;

    [Header("=== HÀNG 2: MÁU TỐI ĐA (HP) ===")]
    [Tooltip("Placeholder Icon cho Máu Tối Đa")]
    [SerializeField] private Image hpIcon;
    [Tooltip("Text hiển thị chỉ số HP hiện tại và xem trước")]
    [SerializeField] private TextMeshProUGUI hpValueText;
    [Tooltip("Text hiển thị số điểm đang cộng tạm (+X)")]
    [SerializeField] private TextMeshProUGUI hpPointsAddedText;
    [Tooltip("Nút giảm điểm tạm thời [-]")]
    [SerializeField] private Button hpMinusButton;
    [Tooltip("Nút tăng điểm tạm thời [+]")]
    [SerializeField] private Button hpPlusButton;

    [Header("=== HÀNG 3: THỂ LỰC TỐI ĐA (STAMINA) ===")]
    [Tooltip("Placeholder Icon cho Thể Lực Tối Đa")]
    [SerializeField] private Image staminaIcon;
    [Tooltip("Text hiển thị chỉ số Stamina hiện tại và xem trước")]
    [SerializeField] private TextMeshProUGUI staminaValueText;
    [Tooltip("Text hiển thị số điểm đang cộng tạm (+X)")]
    [SerializeField] private TextMeshProUGUI staminaPointsAddedText;
    [Tooltip("Nút giảm điểm tạm thời [-]")]
    [SerializeField] private Button staminaMinusButton;
    [Tooltip("Nút tăng điểm tạm thời [+]")]
    [SerializeField] private Button staminaPlusButton;

    [Header("=== CÁC NÚT THAO TÁC (FOOTER) ===")]
    [Tooltip("Nút Xác Nhận chính thức lưu điểm")]
    [SerializeField] private Button confirmButton;
    [Tooltip("Nút Hủy Bỏ các điểm vừa chọn")]
    [SerializeField] private Button cancelButton;
    [Tooltip("Nút Tẩy Điểm Tiềm Năng (Tốn X Vàng)")]
    [SerializeField] private Button resetStatsButton;
    [Tooltip("Text hiển thị trên nút Tẩy Điểm (Ví dụ: 'Reset All')")]
    [SerializeField] private TextMeshProUGUI resetStatsButtonText;
    [Tooltip("Text hiển thị giá vàng để tẩy điểm (ResetPrice/Text)")]
    [SerializeField] private TextMeshProUGUI resetPriceText;
    [Tooltip("Text hiển thị thông báo trạng thái / phản hồi (Ví dụ: 'Không đủ vàng!')")]
    [SerializeField] private TextMeshProUGUI statusMessageText;

    [Header("=== HOẠT ẢNH TRANSITION (SOULS-LIKE) ===")]
    [Tooltip("Thời lượng mở modal (giây)")]
    [SerializeField] private float openDuration = 0.16f;

    [Tooltip("Thời lượng đóng modal (giây)")]
    [SerializeField] private float closeDuration = 0.10f;

    [Tooltip("Độ trượt từ dưới lên (pixel)")]
    [SerializeField] private float slideOffset = 22f;

    // Điểm cộng tạm thời trong phiên mở bảng
    private int tempAtk = 0;
    private int tempHp = 0;
    private int tempStamina = 0;

    private RectTransform modalRect;
    private Vector2 originalAnchoredPosition;
    private bool hasCachedOriginalPos = false;
    private Coroutine activeTransitionRoutine;
    private Coroutine modalPunchRoutine;

    private int TotalTempAdded => tempAtk + tempHp + tempStamina;
    private int RemainingPoints
    {
      get
      {
        if (!PlayerProgression.HasInstance) return 0;
        return Mathf.Max(0, PlayerProgression.Instance.UnallocatedPoints - TotalTempAdded);
      }
    }

    public bool IsVisible
    {
      get
      {
        if (modalCanvasGroup != null) return modalCanvasGroup.alpha > 0.05f;
        return modalRoot != null && modalRoot.activeSelf;
      }
    }

    private void Awake()
    {
      if (Instance != null && Instance != this)
      {
        Destroy(gameObject);
        return;
      }
      Instance = this;

      if (modalRoot == null)
      {
        modalRoot = gameObject;
      }

      if (modalRect == null)
      {
        modalRect = (modalRoot != null ? modalRoot.transform : transform) as RectTransform;
      }

      if (modalCanvasGroup == null)
      {
        modalCanvasGroup = (modalRoot != null ? modalRoot.GetComponent<CanvasGroup>() : null)
                        ?? GetComponent<CanvasGroup>()
                        ?? gameObject.AddComponent<CanvasGroup>();
      }

      CacheOriginalPosition();

      // Tự động dò tìm các GameObject và Component theo cấu trúc Canvas
      if (confirmButton == null || atkPlusButton == null || resetPriceText == null)
      {
        AutoFindUIComponents();
      }

      FixButtonColors();
      SetupButtonListeners();
    }

    private void CacheOriginalPosition()
    {
      if (hasCachedOriginalPos) return;
      if (modalRect == null)
      {
        modalRect = (modalRoot != null ? modalRoot.transform : transform) as RectTransform;
      }
      if (modalRect != null)
      {
        originalAnchoredPosition = modalRect.anchoredPosition;
        hasCachedOriginalPos = true;
      }
    }

    private void OnDisable()
    {
      if (activeTransitionRoutine != null)
      {
        StopCoroutine(activeTransitionRoutine);
        activeTransitionRoutine = null;
      }
      if (modalPunchRoutine != null)
      {
        StopCoroutine(modalPunchRoutine);
        modalPunchRoutine = null;
      }
    }

    private void FixButtonColors()
    {
      FixButtonDisabledColor(confirmButton);
      FixButtonDisabledColor(cancelButton);
      FixButtonDisabledColor(resetStatsButton);
      FixButtonDisabledColor(atkMinusButton);
      FixButtonDisabledColor(atkPlusButton);
      FixButtonDisabledColor(hpMinusButton);
      FixButtonDisabledColor(hpPlusButton);
      FixButtonDisabledColor(staminaMinusButton);
      FixButtonDisabledColor(staminaPlusButton);
    }

    private void FixButtonDisabledColor(Button btn)
    {
      if (btn == null) return;
      ColorBlock cb = btn.colors;
      // Nếu disabledColor quá sáng (mặc định của Unity là 0.784 trắng mờ), làm nút tối bị biến thành hộp trắng
      if (cb.disabledColor.r > 0.5f)
      {
        cb.disabledColor = new Color(cb.normalColor.r * 0.75f, cb.normalColor.g * 0.75f, cb.normalColor.b * 0.75f, 0.45f);
        btn.colors = cb;
      }
    }

    [ContextMenu("Auto Find UI Components")]
    public void AutoFindUIComponents()
    {
      if (modalRoot == null) modalRoot = gameObject;
      if (modalCanvasGroup == null) modalCanvasGroup = GetComponent<CanvasGroup>();

      // Available Points
      if (availablePointsText == null)
      {
        Transform t = transform.Find("Available Points/Points");
        if (t == null) t = transform.Find("Available Points/Text");
        if (t == null) t = transform.Find("AvailablePointsText");
        if (t != null) availablePointsText = t.GetComponent<TextMeshProUGUI>();
      }

      // Status Msg
      if (statusMessageText == null)
      {
        Transform t = transform.Find("AttributePanel/StatusMsg/Text");
        if (t == null) t = transform.Find("StatusMessageText");
        if (t != null) statusMessageText = t.GetComponent<TextMeshProUGUI>();
      }

      // Footer Buttons
      if (confirmButton == null)
      {
        Transform t = transform.Find("FooterRow/BtnConfirm");
        if (t == null) t = transform.Find("Footer/BtnConfirm");
        if (t != null) confirmButton = t.GetComponent<Button>();
      }

      if (cancelButton == null)
      {
        Transform t = transform.Find("FooterRow/BtnCancel");
        if (t == null) t = transform.Find("Footer/BtnCancel");
        if (t != null) cancelButton = t.GetComponent<Button>();
      }

      if (resetStatsButton == null)
      {
        Transform t = transform.Find("FooterRow/BtnResetPoints");
        if (t == null) t = transform.Find("FooterRow/BtnResetStats");
        if (t == null) t = transform.Find("Footer/BtnResetStats");
        if (t != null) resetStatsButton = t.GetComponent<Button>();
      }

      if (resetPriceText == null)
      {
        Transform t = transform.Find("FooterRow/ResetPrice/Text");
        if (t == null) t = transform.Find("ResetPrice/Text");
        if (t != null)
        {
          resetPriceText = t.GetComponent<TextMeshProUGUI>();
        }
        else
        {
          var tmps = GetComponentsInChildren<TextMeshProUGUI>(true);
          foreach (var tmp in tmps)
          {
            if (tmp.transform.parent != null && tmp.transform.parent.name.Equals("ResetPrice", StringComparison.OrdinalIgnoreCase))
            {
              resetPriceText = tmp;
              break;
            }
          }
        }
      }

      if (resetStatsButtonText == null && resetStatsButton != null)
      {
        resetStatsButtonText = resetStatsButton.GetComponentInChildren<TextMeshProUGUI>();
      }

      // Hàng Attack
      AutoFindRow("AttributePanel/RowContainer/Attack", ref atkIcon, ref atkValueText, ref atkPointsAddedText, ref atkMinusButton, ref atkPlusButton);
      if (atkValueText == null) AutoFindRow("RowsContainer/Row_ATK", ref atkIcon, ref atkValueText, ref atkPointsAddedText, ref atkMinusButton, ref atkPlusButton);

      // Hàng Health
      AutoFindRow("AttributePanel/RowContainer/Health", ref hpIcon, ref hpValueText, ref hpPointsAddedText, ref hpMinusButton, ref hpPlusButton);
      if (hpValueText == null) AutoFindRow("RowsContainer/Row_HP", ref hpIcon, ref hpValueText, ref hpPointsAddedText, ref hpMinusButton, ref hpPlusButton);

      // Hàng Stamina
      AutoFindRow("AttributePanel/RowContainer/Stamina", ref staminaIcon, ref staminaValueText, ref staminaPointsAddedText, ref staminaMinusButton, ref staminaPlusButton);
      if (staminaValueText == null) AutoFindRow("RowsContainer/Row_Stamina", ref staminaIcon, ref staminaValueText, ref staminaPointsAddedText, ref staminaMinusButton, ref staminaPlusButton);
    }

    private void AutoFindRow(string rowPath, ref Image icon, ref TextMeshProUGUI valText, ref TextMeshProUGUI addedText, ref Button minusBtn, ref Button plusBtn)
    {
      Transform row = transform.Find(rowPath);
      if (row == null) return;

      if (icon == null)
      {
        Transform t = row.Find("Icon");
        if (t == null) t = row.Find("IconPlaceholder");
        if (t != null) icon = t.GetComponent<Image>();
      }
      if (valText == null)
      {
        Transform t = row.Find("PreviewValue");
        if (t == null) t = row.Find("ValueText");
        if (t != null) valText = t.GetComponent<TextMeshProUGUI>();
      }
      if (addedText == null)
      {
        Transform t = row.Find("PointAddedValue");
        if (t == null) t = row.Find("AddedPointsText");
        if (t != null) addedText = t.GetComponent<TextMeshProUGUI>();
      }
      if (minusBtn == null)
      {
        Transform t = row.Find("BtnMinus");
        if (t != null) minusBtn = t.GetComponent<Button>();
      }
      if (plusBtn == null)
      {
        Transform t = row.Find("BtnPlus");
        if (t != null) plusBtn = t.GetComponent<Button>();
      }
    }

    private void Start()
    {
      if (PlayerProgression.HasInstance)
      {
        PlayerProgression.Instance.OnPointsChanged += HandlePointsChanged;
        PlayerProgression.Instance.OnStatsAllocated += HandleStatsAllocated;
      }

      if (InventoryManager.HasInstance)
      {
        InventoryManager.Instance.OnGoldChanged += HandleGoldChanged;
      }
    }

    private void OnDestroy()
    {
      if (PlayerProgression.HasInstance)
      {
        PlayerProgression.Instance.OnPointsChanged -= HandlePointsChanged;
        PlayerProgression.Instance.OnStatsAllocated -= HandleStatsAllocated;
      }

      if (InventoryManager.HasInstance)
      {
        InventoryManager.Instance.OnGoldChanged -= HandleGoldChanged;
      }
    }

    private void HandlePointsChanged(int points)
    {
      if (IsVisible) RefreshUI();
    }

    private void HandleStatsAllocated()
    {
      if (IsVisible) RefreshUI();
    }

    private void HandleGoldChanged(int newGold)
    {
      if (IsVisible) RefreshResetButtonState();
    }

    private void SetupButtonListeners()
    {
      if (closeButton != null) closeButton.onClick.AddListener(Hide);
      if (cancelButton != null) cancelButton.onClick.AddListener(HandleCancelClicked);
      if (confirmButton != null) confirmButton.onClick.AddListener(HandleConfirmClicked);
      if (resetStatsButton != null) resetStatsButton.onClick.AddListener(HandleResetStatsClicked);

      if (atkPlusButton != null) atkPlusButton.onClick.AddListener(() => ChangePoint(ref tempAtk, 1, atkPointsAddedText, atkValueText));
      if (atkMinusButton != null) atkMinusButton.onClick.AddListener(() => ChangePoint(ref tempAtk, -1, atkPointsAddedText, atkValueText));

      if (hpPlusButton != null) hpPlusButton.onClick.AddListener(() => ChangePoint(ref tempHp, 1, hpPointsAddedText, hpValueText));
      if (hpMinusButton != null) hpMinusButton.onClick.AddListener(() => ChangePoint(ref tempHp, -1, hpPointsAddedText, hpValueText));

      if (staminaPlusButton != null) staminaPlusButton.onClick.AddListener(() => ChangePoint(ref tempStamina, 1, staminaPointsAddedText, staminaValueText));
      if (staminaMinusButton != null) staminaMinusButton.onClick.AddListener(() => ChangePoint(ref tempStamina, -1, staminaPointsAddedText, staminaValueText));
    }

    private void ChangePoint(ref int pointVar, int delta, TextMeshProUGUI addedText, TextMeshProUGUI valueText)
    {
      if (delta > 0 && RemainingPoints <= 0) return;
      if (delta < 0 && pointVar <= 0) return;

      pointVar += delta;
      if (statusMessageText != null) statusMessageText.text = "";
      RefreshUI();

      // Hiệu ứng Micro Punch cho text tăng/giảm điểm
      if (addedText != null) StartCoroutine(PunchTextRoutine(addedText, 1.25f, 0.10f));
      if (valueText != null) StartCoroutine(PunchTextRoutine(valueText, 1.15f, 0.08f));
      if (availablePointsText != null) StartCoroutine(PunchTextRoutine(availablePointsText, 1.15f, 0.08f));
    }

    /// <summary>
    /// Mở Modal phân bổ điểm tiềm năng với hoạt ảnh trượt nhẹ từ dưới lên + mờ dần
    /// </summary>
    public void Show()
    {
      AudioManager.Instance?.PlayUIInteract();

      tempAtk = 0;
      tempHp = 0;
      tempStamina = 0;

      if (statusMessageText != null) statusMessageText.text = "";

      CacheOriginalPosition();

      if (modalRoot != null) modalRoot.SetActive(true);

      if (modalCanvasGroup != null)
      {
        modalCanvasGroup.blocksRaycasts = true;
        modalCanvasGroup.interactable = true;
      }

      RefreshUI();

      if (activeTransitionRoutine != null)
      {
        StopCoroutine(activeTransitionRoutine);
      }
      activeTransitionRoutine = StartCoroutine(AnimateModalOpenRoutine());
    }

    /// <summary>
    /// Đóng Modal với hoạt ảnh mờ dần và trượt nhẹ xuống
    /// </summary>
    public void Hide()
    {
      AudioManager.Instance?.PlayUIInteract3();
      tempAtk = 0;
      tempHp = 0;
      tempStamina = 0;

      if (UnityEngine.EventSystems.EventSystem.current != null)
      {
        UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
      }

      if (modalCanvasGroup != null)
      {
        modalCanvasGroup.interactable = false;
        modalCanvasGroup.blocksRaycasts = false;
      }

      if (activeTransitionRoutine != null)
      {
        StopCoroutine(activeTransitionRoutine);
      }

      if (gameObject.activeSelf && (modalCanvasGroup != null ? modalCanvasGroup.alpha > 0.05f : true))
      {
        activeTransitionRoutine = StartCoroutine(AnimateModalCloseRoutine());
      }
      else
      {
        HideImmediate();
      }
    }

    /// <summary>
    /// Đóng Modal tức thì không qua hoạt ảnh (khi đóng Inventory)
    /// </summary>
    public void HideImmediate()
    {
      tempAtk = 0;
      tempHp = 0;
      tempStamina = 0;

      if (activeTransitionRoutine != null)
      {
        StopCoroutine(activeTransitionRoutine);
        activeTransitionRoutine = null;
      }

      if (modalCanvasGroup != null)
      {
        modalCanvasGroup.alpha = 0f;
        modalCanvasGroup.blocksRaycasts = false;
        modalCanvasGroup.interactable = false;
      }

      if (modalRect != null && hasCachedOriginalPos)
      {
        modalRect.anchoredPosition = originalAnchoredPosition;
        modalRect.localScale = Vector3.one;
      }

      if (modalRoot != null)
      {
        modalRoot.SetActive(false);
      }
    }

    private System.Collections.IEnumerator AnimateModalOpenRoutine()
    {
      CacheOriginalPosition();

      Vector2 startPos = originalAnchoredPosition + new Vector2(0f, -slideOffset);
      Vector3 startScale = Vector3.one * 0.94f;

      if (modalRect != null)
      {
        modalRect.anchoredPosition = startPos;
        modalRect.localScale = startScale;
      }

      if (modalCanvasGroup != null)
      {
        modalCanvasGroup.alpha = 0f;
      }

      float elapsed = 0f;
      while (elapsed < openDuration)
      {
        elapsed += Time.unscaledDeltaTime;
        float t = Mathf.Clamp01(elapsed / openDuration);
        float e = UITransitionHelper.EaseOutCubic(t);

        if (modalRect != null)
        {
          modalRect.anchoredPosition = Vector2.LerpUnclamped(startPos, originalAnchoredPosition, e);
          modalRect.localScale = Vector3.LerpUnclamped(startScale, Vector3.one, e);
        }

        if (modalCanvasGroup != null)
        {
          modalCanvasGroup.alpha = Mathf.Lerp(0f, 1f, e);
        }

        yield return null;
      }

      if (modalRect != null)
      {
        modalRect.anchoredPosition = originalAnchoredPosition;
        modalRect.localScale = Vector3.one;
      }
      if (modalCanvasGroup != null)
      {
        modalCanvasGroup.alpha = 1f;
      }

      activeTransitionRoutine = null;
    }

    private System.Collections.IEnumerator AnimateModalCloseRoutine()
    {
      CacheOriginalPosition();

      Vector2 startPos = modalRect != null ? modalRect.anchoredPosition : originalAnchoredPosition;
      Vector2 targetPos = originalAnchoredPosition + new Vector2(0f, -slideOffset * 0.6f);
      Vector3 startScale = modalRect != null ? modalRect.localScale : Vector3.one;
      Vector3 endScale = Vector3.one * 0.96f;
      float startAlpha = modalCanvasGroup != null ? modalCanvasGroup.alpha : 1f;

      float elapsed = 0f;
      while (elapsed < closeDuration)
      {
        elapsed += Time.unscaledDeltaTime;
        float t = Mathf.Clamp01(elapsed / closeDuration);
        float e = UITransitionHelper.EaseInQuad(t);

        if (modalRect != null)
        {
          modalRect.anchoredPosition = Vector2.LerpUnclamped(startPos, targetPos, e);
          modalRect.localScale = Vector3.LerpUnclamped(startScale, endScale, e);
        }

        if (modalCanvasGroup != null)
        {
          modalCanvasGroup.alpha = Mathf.Lerp(startAlpha, 0f, e);
        }

        yield return null;
      }

      if (modalCanvasGroup != null) modalCanvasGroup.alpha = 0f;
      if (modalRect != null)
      {
        modalRect.anchoredPosition = originalAnchoredPosition;
        modalRect.localScale = Vector3.one;
      }

      if (modalRoot != null) modalRoot.SetActive(false);
      activeTransitionRoutine = null;
    }

    private System.Collections.IEnumerator PunchTextRoutine(TextMeshProUGUI text, float punchScale, float duration)
    {
      if (text == null) yield break;

      Transform tr = text.transform;
      Vector3 startScale = Vector3.one * punchScale;
      float elapsed = 0f;

      tr.localScale = startScale;

      while (elapsed < duration)
      {
        elapsed += Time.unscaledDeltaTime;
        float t = Mathf.Clamp01(elapsed / duration);
        float e = UITransitionHelper.EaseOutQuad(t);

        tr.localScale = Vector3.LerpUnclamped(startScale, Vector3.one, e);
        yield return null;
      }

      tr.localScale = Vector3.one;
    }

    private void TriggerSuccessPunch()
    {
      if (modalPunchRoutine != null) StopCoroutine(modalPunchRoutine);
      modalPunchRoutine = StartCoroutine(ModalSuccessPunchRoutine());
    }

    private System.Collections.IEnumerator ModalSuccessPunchRoutine()
    {
      if (modalRect == null) yield break;

      Vector3 punchScale = Vector3.one * 1.025f;
      float punchDuration = 0.16f;
      float elapsed = 0f;

      while (elapsed < punchDuration)
      {
        elapsed += Time.unscaledDeltaTime;
        float t = Mathf.Clamp01(elapsed / punchDuration);
        float e = UITransitionHelper.EaseOutQuad(t);

        modalRect.localScale = Vector3.LerpUnclamped(punchScale, Vector3.one, e);
        yield return null;
      }

      modalRect.localScale = Vector3.one;
      modalPunchRoutine = null;
    }

    public void Toggle()
    {
      if (IsVisible) Hide();
      else Show();
    }

    private void HandleCancelClicked()
    {
      if (TotalTempAdded > 0)
      {
        tempAtk = 0;
        tempHp = 0;
        tempStamina = 0;
        if (statusMessageText != null) statusMessageText.text = "<color=#B0BEC5>Cancelled pending attribute points.</color>";
        RefreshUI();
      }
      else
      {
        Hide();
      }
    }

    private void HandleConfirmClicked()
    {
      if (TotalTempAdded <= 0 || !PlayerProgression.HasInstance) return;

      int addedTotal = TotalTempAdded;
      bool success = PlayerProgression.Instance.AllocatePoints(tempAtk, tempHp, tempStamina);
      if (success)
      {
        tempAtk = 0;
        tempHp = 0;
        tempStamina = 0;
        if (statusMessageText != null)
        {
          statusMessageText.text = $"<color=#A5D6A7>Successfully allocated +{addedTotal} points!</color>";
          StartCoroutine(PunchTextRoutine(statusMessageText, 1.15f, 0.12f));
        }
        RefreshUI();
        TriggerSuccessPunch();

        // Punch các giá trị chỉ số để ăn mừng chỉ số vĩnh viễn tăng
        if (atkValueText != null) StartCoroutine(PunchTextRoutine(atkValueText, 1.2f, 0.12f));
        if (hpValueText != null) StartCoroutine(PunchTextRoutine(hpValueText, 1.2f, 0.12f));
        if (staminaValueText != null) StartCoroutine(PunchTextRoutine(staminaValueText, 1.2f, 0.12f));
      }
      else
      {
        if (statusMessageText != null)
        {
          statusMessageText.text = "<color=#EF9A9A>Failed to allocate points, please try again!</color>";
        }
      }
    }

    private void HandleResetStatsClicked()
    {
      if (!PlayerProgression.HasInstance) return;

      if (!PlayerProgression.Instance.CanResetStats(out string reason))
      {
        if (statusMessageText != null)
        {
          statusMessageText.text = $"<color=#EF9A9A>{reason}</color>";
        }
        return;
      }

      int pointsRefunded = PlayerProgression.Instance.TotalAllocatedPoints;
      bool success = PlayerProgression.Instance.ResetStats();
      if (success)
      {
        tempAtk = 0;
        tempHp = 0;
        tempStamina = 0;
        if (statusMessageText != null)
        {
          statusMessageText.text = $"<color=#A5D6A7>Reset stats successful! Refunded {pointsRefunded} points.</color>";
          StartCoroutine(PunchTextRoutine(statusMessageText, 1.15f, 0.12f));
        }
        RefreshUI();
        TriggerSuccessPunch();
        if (availablePointsText != null) StartCoroutine(PunchTextRoutine(availablePointsText, 1.3f, 0.15f));
      }
    }

    /// <summary>
    /// Làm mới toàn bộ thông số trên giao diện
    /// </summary>
    public void RefreshUI()
    {
      var prog = PlayerProgression.Instance;
      if (prog == null) return;

      // 1. Điểm khả dụng (chỉ gán số, nhãn 'Available Points' đã được thiết kế sẵn trên Canvas)
      if (availablePointsText != null)
      {
        availablePointsText.text = RemainingPoints.ToString();
      }

      // Đọc chỉ số hiện tại của Player (bao gồm chỉ số gốc, điểm tiềm năng đã cộng và trang bị)
      float currentTotalAtk = 15f;
      float currentTotalHp = 100f;
      float currentTotalStam = 100f;

      var playerObj = GameObject.FindWithTag("Player");
      if (playerObj == null)
      {
        var playerCtrl = FindFirstObjectByType<PlayerController>();
        if (playerCtrl != null) playerObj = playerCtrl.gameObject;
      }

      if (playerObj != null)
      {
        var combat = playerObj.GetComponent<PlayerCombat>();
        if (combat != null)
        {
          currentTotalAtk = combat.TotalAttackDamage;
        }
        else
        {
          float equipAtk = InventoryManager.HasInstance ? InventoryManager.Instance.GetTotalAttackBonus() : 0f;
          currentTotalAtk = 15f + prog.BonusAttack + equipAtk;
        }

        var health = playerObj.GetComponent<Health>();
        if (health != null)
        {
          currentTotalHp = health.MaxHealth;
        }
        else
        {
          float equipHp = InventoryManager.HasInstance ? InventoryManager.Instance.GetTotalHealthBonus() : 0f;
          currentTotalHp = 100f + prog.BonusHealth + equipHp;
        }

        var stats = playerObj.GetComponent<PlayerStats>();
        if (stats != null)
        {
          currentTotalStam = stats.MaxStamina;
        }
        else
        {
          float equipStam = InventoryManager.HasInstance ? InventoryManager.Instance.GetTotalStaminaBonus() : 0f;
          currentTotalStam = 100f + prog.BonusStamina + equipStam;
        }
      }
      else
      {
        float equipAtk = InventoryManager.HasInstance ? InventoryManager.Instance.GetTotalAttackBonus() : 0f;
        float equipHp = InventoryManager.HasInstance ? InventoryManager.Instance.GetTotalHealthBonus() : 0f;
        float equipStam = InventoryManager.HasInstance ? InventoryManager.Instance.GetTotalStaminaBonus() : 0f;

        currentTotalAtk = 15f + prog.BonusAttack + equipAtk;
        currentTotalHp = 100f + prog.BonusHealth + equipHp;
        currentTotalStam = 100f + prog.BonusStamina + equipStam;
      }

      // 2. Hàng Tấn công (ATK)
      if (atkPointsAddedText != null)
      {
        atkPointsAddedText.text = tempAtk > 0 ? $"+{tempAtk}" : "0";
      }
      if (atkValueText != null)
      {
        float bonusPerPoint = prog.AttackPerPoint;
        float previewBonus = tempAtk * bonusPerPoint;
        if (tempAtk > 0)
        {
          atkValueText.text = $"{currentTotalAtk:0.#} <color=#A5D6A7>→ {currentTotalAtk + previewBonus:0.#} (+{previewBonus:0.#})</color>";
        }
        else
        {
          atkValueText.text = $"{currentTotalAtk:0.#}";
        }
      }
      if (atkMinusButton != null) atkMinusButton.interactable = tempAtk > 0;
      if (atkPlusButton != null) atkPlusButton.interactable = RemainingPoints > 0;

      // 3. Hàng Máu tối đa (HP)
      if (hpPointsAddedText != null)
      {
        hpPointsAddedText.text = tempHp > 0 ? $"+{tempHp}" : "0";
      }
      if (hpValueText != null)
      {
        float bonusPerPoint = prog.HealthPerPoint;
        float previewBonus = tempHp * bonusPerPoint;
        if (tempHp > 0)
        {
          hpValueText.text = $"{currentTotalHp:0.#} <color=#A5D6A7>→ {currentTotalHp + previewBonus:0.#} (+{previewBonus:0.#})</color>";
        }
        else
        {
          hpValueText.text = $"{currentTotalHp:0.#}";
        }
      }
      if (hpMinusButton != null) hpMinusButton.interactable = tempHp > 0;
      if (hpPlusButton != null) hpPlusButton.interactable = RemainingPoints > 0;

      // 4. Hàng Thể lực tối đa (Stamina)
      if (staminaPointsAddedText != null)
      {
        staminaPointsAddedText.text = tempStamina > 0 ? $"+{tempStamina}" : "0";
      }
      if (staminaValueText != null)
      {
        float bonusPerPoint = prog.StaminaPerPoint;
        float previewBonus = tempStamina * bonusPerPoint;
        if (tempStamina > 0)
        {
          staminaValueText.text = $"{currentTotalStam:0.#} <color=#A5D6A7>→ {currentTotalStam + previewBonus:0.#} (+{previewBonus:0.#})</color>";
        }
        else
        {
          staminaValueText.text = $"{currentTotalStam:0.#}";
        }
      }
      if (staminaMinusButton != null) staminaMinusButton.interactable = tempStamina > 0;
      if (staminaPlusButton != null) staminaPlusButton.interactable = RemainingPoints > 0;

      // 5. Nút Xác Nhận & Hủy
      if (confirmButton != null) confirmButton.interactable = TotalTempAdded > 0;

      // 6. Nút Tẩy Điểm (Reset Stats)
      RefreshResetButtonState();
    }

    private void RefreshResetButtonState()
    {
      var prog = PlayerProgression.Instance;
      if (prog == null) return;

      int cost = prog.ResetCostGold;

      // Cập nhật text giá vàng nếu có ô ResetPrice riêng biệt
      if (resetPriceText != null)
      {
        resetPriceText.text = cost.ToString("N0");
      }

      if (resetStatsButton != null)
      {
        bool hasAllocated = prog.TotalAllocatedPoints > 0;
        bool hasEnoughGold = !InventoryManager.HasInstance || InventoryManager.Instance.CurrentGold >= cost;
        resetStatsButton.interactable = hasAllocated && hasEnoughGold;
      }
    }
  }
}
