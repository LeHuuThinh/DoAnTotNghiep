using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace InfiniteLabyrinth.UI
{
  /// <summary>
  /// Quản lý UI Thanh Máu Boss (BossHP) và Diễn Hoạt Tên Trùm Souls-like (Task D02-4):
  /// - Ban đầu ẩn hoàn toàn.
  /// - Khi cutscene bắt đầu: Hiện thanh máu Boss trên đỉnh màn hình với màu xanh băng tuyết (chưa có tên).
  /// - Khi Boss tiếp đất & chuẩn bị phun băng: Banner & Tên xuất hiện từ từ ở giữa màn hình.
  /// - Sau 1.2s: Banner mờ dần biến mất, dòng Tên vừa bay lên phía trên thanh máu vừa thu nhỏ lại vừa vặn.
  /// - Trong trận chiến: Cập nhật fillAmount theo máu Boss thời gian thực.
  /// </summary>
  public class BossHUDController : MonoBehaviour
  {
    public static BossHUDController Instance { get; private set; }

    [Header("=== THAM CHIẾU CÂY UI ENEMYCANVAS ===")]
    [Tooltip("Khung chứa toàn bộ thanh máu Boss (BossHP)")]
    [SerializeField] private RectTransform bossHPRoot;
    [Tooltip("Thanh Fill máu của Boss")]
    [SerializeField] private Image hpFillImage;
    [Tooltip("Thanh bóng mờ máu Boss (GhostFill) tụt đuổi theo sau khi dính đòn")]
    [SerializeField] private Image hpGhostFillImage;
    [Tooltip("Thanh Poise chịu đòn của Boss bên dưới thanh máu")]
    [SerializeField] private Image poiseFillImage;
    [Tooltip("Vạch chia 50% máu")]
    [SerializeField] private GameObject divide50Marker;
    [Tooltip("Khung viền trang trí thanh máu")]
    [SerializeField] private Image hpBorderImage;

    [Header("=== BANNER & TÊN TRÙM ===")]
    [Tooltip("Nhóm chứa Banner và Tên của Ice Golem (IceGolemName)")]
    [SerializeField] private RectTransform iceGolemNameGroup;
    [Tooltip("Nhóm chứa Banner và Tên của Red Ignis (RedIgnisName)")]
    [SerializeField] private RectTransform redIgnisNameGroup;
    [Tooltip("Nhóm chứa Banner và Tên của Darkness Ignis (DarknessIgnisName)")]
    [SerializeField] private RectTransform darknessIgnisNameGroup;
    [Tooltip("Nhóm chứa Banner và Tên hiện tại đang sử dụng")]
    [SerializeField] private RectTransform nameGroupRoot;
    [Tooltip("Ảnh nền Banner trang trí phong cách Dark Souls")]
    [SerializeField] private Image bannerImage;
    [Tooltip("Text TextMeshPro hiển thị danh xưng & tên trùm")]
    [SerializeField] private TextMeshProUGUI bossNameText;

    [Header("=== CÀI ĐẶT MÀU SẮC ===")]
    [Tooltip("Màu xanh băng giá cho thanh máu Boss Ice Golem")]
    [SerializeField] private Color frostHpColor = new Color(0.25f, 0.82f, 1.0f, 1.0f);
    [Tooltip("Màu đỏ rực cho thanh máu Boss Red Ignis")]
    [SerializeField] private Color redIgnisHpColor = new Color(0.95f, 0.22f, 0.18f, 1.0f);
    [Tooltip("Màu tím hắc ám cho thanh máu Boss Darkness Ignis")]
    [SerializeField] private Color darknessIgnisHpColor = new Color(0.66f, 0.24f, 0.96f, 1.0f);

    [Header("=== HIỆU ỨNG TRẠNG THÁI XUẤT HUYẾT (BLEED) ===")]
    [Tooltip("Icon Giọt Máu báo hiệu trạng thái Xuất Huyết của Boss (BleedIcon)")]
    [SerializeField] private GameObject bleedIcon;
    private Coroutine bleedPulseRoutine = null;
    private Vector3 bleedIconInitialScale = Vector3.one;
    private Coroutine fadeInBarCoroutine = null;
    private Coroutine nameSequenceCoroutine = null;
    private Coroutine fadeOutDeathCoroutine = null;

    [Header("=== CÀI ĐẶT BANNER TÊN XUẤT HIỆN BÊN PHẢI (RULE OF THIRDS) ===")]
    [Tooltip("Tọa độ xuất hiện ban đầu của Banner Tên ở nửa PHẢI màn hình (X dương = lệch phải; mặc định 420px lệch sang phải đối trọng với Boss bên trái)")]
    [SerializeField] private Vector2 bannerIntroAnchoredPos = new Vector2(420f, -540f);
    [Tooltip("Tỉ lệ kích thước của Banner khi xuất hiện ban đầu ở bên phải")]
    [Range(0.5f, 1.5f)]
    [SerializeField] private float bannerIntroScale = 0.95f;
    [Tooltip("Thời gian Banner mờ dần hiện rõ (Fade-in, giây)")]
    [SerializeField] private float bannerFadeInDuration = 0.6f;
    [Tooltip("Thời gian giữ Banner ở bên phải để người chơi đọc tên (giây)")]
    [SerializeField] private float bannerHoldDuration = 1.2f;
    [Tooltip("Thời gian Tên trùm bay từ bên phải lên neo vào thanh máu góc trên phải (giây)")]
    [SerializeField] private float nameTransitionDuration = 1.1f;

    [Header("=== ĐIỂM ĐẾN CỦA TÊN TRÙM TRÊN THANH MÁU (GÓC TRÊN PHẢI) ===")]
    [Tooltip("TÙY CHỌN: Kéo RectTransform slot trống trên thanh máu vào đây để tên bay chính xác vào đó. Nếu để trống, script sẽ tự lấy BossHP làm tâm đích")]
    [SerializeField] private RectTransform nameTargetSlot;
    [Tooltip("Tọa độ offset (X, Y) để bạn tự do căn chỉnh tên Boss nằm chuẩn xác trên thanh máu (Pixel)")]
    [SerializeField] private Vector2 nameOffsetOnBar = new Vector2(0f, 38f);
    [Tooltip("Tỉ lệ thu nhỏ (Scale) của Tên khi bay về thanh máu")]
    [Range(0.2f, 1.5f)]
    [SerializeField] private float targetNameScale = 0.55f;

    [Header("=== THỜI LƯỢNG THANH MÁU ===")]
    [SerializeField] private float barFadeInDuration = 0.8f;

    [Header("=== HIỆU ỨNG GHOST BAR & POISE ===")]
    [Tooltip("Tốc độ trượt của thanh máu chính khi Boss nhận sát thương / hồi máu")]
    [SerializeField] private float hpFillSmoothSpeed = 3.5f;
    [Tooltip("Thời gian trễ (giây) trước khi thanh Ghost máu Boss bắt đầu tụt")]
    [SerializeField] private float ghostShrinkDelay = 0.45f;
    [Tooltip("Tốc độ tụt của thanh Ghost máu Boss (fraction/giây)")]
    [SerializeField] private float ghostShrinkSpeed = 0.65f;
    [Tooltip("Tốc độ chuyển động mượt của thanh Poise Boss")]
    [SerializeField] private float poiseSmoothSpeed = 8f;

    private CanvasGroup bossHPCanvasGroup;
    private CanvasGroup nameGroupCanvasGroup;
    private CanvasGroup bannerCanvasGroup;

    private Transform originalTextParent;
    private Vector3 originalTextLocalPos;
    private Vector3 originalTextLocalScale;

    private Health targetBossHealth;
    private IBossEncounter targetBossEncounter;
    private float targetHpPct = 1f;
    private float targetPoisePct = 1f;
    private float ghostDelayTimer = 0f;
    private bool isNameAnchoredOnBar = false;
    private bool isNameSequencePlaying = false;

    public bool IsNameAnchoredOnBar => isNameAnchoredOnBar;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsureHUDControllerInstance()
    {
      if (FindFirstObjectByType<BossHUDController>() == null)
      {
        GameObject canvasObj = GameObject.Find("BossCanvas") ?? GameObject.Find("EnemyCanvas");
        if (canvasObj != null)
        {
          canvasObj.AddComponent<BossHUDController>();
          Debug.Log("<color=cyan>[BossHUDController]</color> 👑 Tự động gắn BossHUDController lên BossCanvas tại runtime.");
        }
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

      AutoFindReferencesIfMissing();
      SetupCanvasGroups();
      InitializeState();
    }

    /// <summary>
    /// Tự động tìm kiếm các phần tử con theo đúng cấu trúc BossCanvas / EnemyCanvas đã dựng sẵn
    /// </summary>
    private void AutoFindReferencesIfMissing()
    {
      if (bossHPRoot == null)
      {
        Transform hp = transform.Find("BossHP") ?? FindInParentsOrChildren(transform, "BossHP");
        if (hp != null) bossHPRoot = hp as RectTransform;
      }

      if (bossHPRoot != null)
      {
        if (hpFillImage == null)
        {
          Transform fill = bossHPRoot.Find("Fill");
          if (fill != null) hpFillImage = fill.GetComponent<Image>();
        }
        if (hpGhostFillImage == null)
        {
          Transform ghost = bossHPRoot.Find("GhostFill");
          if (ghost != null) hpGhostFillImage = ghost.GetComponent<Image>();
        }
        if (poiseFillImage == null)
        {
          Transform poise = bossHPRoot.Find("PoiseFill") ?? bossHPRoot.Find("Fill (1)");
          if (poise != null) poiseFillImage = poise.GetComponent<Image>();
        }
        if (divide50Marker == null)
        {
          Transform div = bossHPRoot.Find("50%Divide");
          if (div != null) divide50Marker = div.gameObject;
        }
        if (hpBorderImage == null)
        {
          Transform border = bossHPRoot.Find("Border");
          if (border != null) hpBorderImage = border.GetComponent<Image>();
        }
        if (bleedIcon == null)
        {
          Transform bIcon = bossHPRoot.Find("BleedIcon");
          if (bIcon != null) bleedIcon = bIcon.gameObject;
        }
        if (nameTargetSlot == null)
        {
          Transform slot = bossHPRoot.Find("NameSlot");
          if (slot != null) nameTargetSlot = slot as RectTransform;
        }
      }

      if (iceGolemNameGroup == null)
      {
        Transform g = transform.Find("IceGolemName") ?? FindInParentsOrChildren(transform, "IceGolemName");
        if (g != null) iceGolemNameGroup = g as RectTransform;
      }
      if (redIgnisNameGroup == null)
      {
        Transform g = transform.Find("RedIgnisName") ?? FindInParentsOrChildren(transform, "RedIgnisName");
        if (g != null) redIgnisNameGroup = g as RectTransform;
      }
      if (darknessIgnisNameGroup == null)
      {
        Transform g = transform.Find("DarknessIgnisName") ?? FindInParentsOrChildren(transform, "DarknessIgnisName");
        if (g != null) darknessIgnisNameGroup = g as RectTransform;
      }

      if (nameGroupRoot == null)
      {
        nameGroupRoot = iceGolemNameGroup;
      }

      CacheNameGroupComponents(nameGroupRoot);
    }

    private void CacheNameGroupComponents(RectTransform group)
    {
      if (group == null) return;

      Transform b = group.Find("Banner");
      bannerImage = b != null ? b.GetComponent<Image>() : null;

      Transform t = group.Find("Text");
      if (t != null)
      {
        bossNameText = t.GetComponent<TextMeshProUGUI>();
      }
      else
      {
        bossNameText = null;
      }

      if (bossNameText != null)
      {
        originalTextParent = bossNameText.transform.parent;
        originalTextLocalPos = bossNameText.transform.localPosition;
        originalTextLocalScale = bossNameText.transform.localScale;
      }

      nameGroupCanvasGroup = group.GetComponent<CanvasGroup>();
      if (nameGroupCanvasGroup == null) nameGroupCanvasGroup = group.gameObject.AddComponent<CanvasGroup>();

      if (bannerImage != null)
      {
        bannerCanvasGroup = bannerImage.GetComponent<CanvasGroup>();
        if (bannerCanvasGroup == null) bannerCanvasGroup = bannerImage.gameObject.AddComponent<CanvasGroup>();
      }
      else
      {
        bannerCanvasGroup = null;
      }
    }

    private void RestoreNameTextToOriginalParent()
    {
      if (bossNameText != null && originalTextParent != null && bossNameText.transform.parent != originalTextParent)
      {
        bossNameText.transform.SetParent(originalTextParent, false);
        bossNameText.transform.localPosition = originalTextLocalPos;
        bossNameText.transform.localScale = originalTextLocalScale;
      }
    }

    private void HideAllNameGroups()
    {
      RestoreNameTextToOriginalParent();

      RectTransform[] groups = { iceGolemNameGroup, redIgnisNameGroup, darknessIgnisNameGroup, nameGroupRoot };
      foreach (var g in groups)
      {
        if (g == null) continue;
        var cg = g.GetComponent<CanvasGroup>();
        if (cg != null) cg.alpha = 0f;
        g.gameObject.SetActive(false);
      }

      isNameAnchoredOnBar = false;
      isNameSequencePlaying = false;
    }

    private Transform FindInParentsOrChildren(Transform root, string targetName)
    {
      Transform curr = root;
      while (curr != null)
      {
        Transform res = curr.Find(targetName);
        if (res != null) return res;
        curr = curr.parent;
      }

      // Quét các con
      foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
      {
        if (child.name == targetName) return child;
      }
      return null;
    }

    private void SetupCanvasGroups()
    {
      if (bossHPRoot != null)
      {
        bossHPCanvasGroup = bossHPRoot.GetComponent<CanvasGroup>();
        if (bossHPCanvasGroup == null) bossHPCanvasGroup = bossHPRoot.gameObject.AddComponent<CanvasGroup>();
      }

      RectTransform[] groups = { iceGolemNameGroup, redIgnisNameGroup, darknessIgnisNameGroup, nameGroupRoot };
      foreach (var g in groups)
      {
        if (g == null) continue;
        if (g.GetComponent<CanvasGroup>() == null) g.gameObject.AddComponent<CanvasGroup>();
      }

      CacheNameGroupComponents(nameGroupRoot);
    }

    private void InitializeState()
    {
      // Ẩn thanh máu ban đầu
      if (bossHPCanvasGroup != null)
      {
        bossHPCanvasGroup.alpha = 0f;
        bossHPRoot.gameObject.SetActive(false);
      }

      // Ẩn toàn bộ nhóm tên ban đầu
      HideAllNameGroups();

      // Màu mặc định
      if (hpFillImage != null)
      {
        hpFillImage.color = frostHpColor;
        hpFillImage.fillAmount = 1.0f;
      }

      if (hpGhostFillImage != null)
      {
        hpGhostFillImage.fillAmount = 1.0f;
      }

      if (poiseFillImage != null)
      {
        poiseFillImage.fillAmount = 1.0f;
      }

      targetHpPct = 1f;
      targetPoisePct = 1f;
      ghostDelayTimer = 0f;

      if (bleedIcon != null)
      {
        bleedIconInitialScale = bleedIcon.transform.localScale;
        bleedIcon.SetActive(false);
      }

      isNameAnchoredOnBar = false;
    }

    /// <summary>
    /// Kích hoạt thanh máu Boss (chưa có tên) xuất hiện trên đỉnh màn hình
    /// </summary>
    public void ShowHealthBarOnly()
    {
      if (bossHPRoot == null) return;
      bossHPRoot.gameObject.SetActive(true);
      if (fadeInBarCoroutine != null) StopCoroutine(fadeInBarCoroutine);
      fadeInBarCoroutine = StartCoroutine(FadeInHealthBarRoutine());
    }

    private IEnumerator FadeInHealthBarRoutine()
    {
      if (bossHPCanvasGroup == null)
      {
        fadeInBarCoroutine = null;
        yield break;
      }

      float timer = 0f;
      while (timer < barFadeInDuration)
      {
        timer += Time.deltaTime;
        bossHPCanvasGroup.alpha = Mathf.Clamp01(timer / barFadeInDuration);
        yield return null;
      }
      bossHPCanvasGroup.alpha = 1f;
      fadeInBarCoroutine = null;
    }

    /// <summary>
    /// Bắt đầu chuỗi diễn hoạt Tên trùm: Hiện ở giữa màn hình -> Banner mờ đi -> Tên bay lên đỉnh thanh máu và thu nhỏ
    /// </summary>
    public void PlayNameSequence()
    {
      // Bảo vệ chống kích hoạt trùng lặp hoặc khi Tên đã neo trên thanh máu
      if (isNameSequencePlaying || isNameAnchoredOnBar) return;
      isNameSequencePlaying = true;
      if (nameSequenceCoroutine != null) StopCoroutine(nameSequenceCoroutine);
      nameSequenceCoroutine = StartCoroutine(NameIntroSequenceRoutine());
    }

    private IEnumerator NameIntroSequenceRoutine()
    {
      if (nameGroupRoot == null || bossNameText == null)
      {
        isNameSequencePlaying = false;
        nameSequenceCoroutine = null;
        yield break;
      }

      // Đặt Banner xuất hiện ở nửa bên PHẢI màn hình theo cài đặt Inspector
      nameGroupRoot.anchoredPosition = bannerIntroAnchoredPos;
      nameGroupRoot.localScale = Vector3.one * bannerIntroScale;
      nameGroupRoot.gameObject.SetActive(true);

      if (bannerImage != null) bannerImage.gameObject.SetActive(true);
      if (bannerCanvasGroup != null) bannerCanvasGroup.alpha = 1f;

      // 1. Banner & Tên hiện từ từ lên ở giữa màn hình (Fade In)
      float timer = 0f;
      while (timer < bannerFadeInDuration)
      {
        timer += Time.deltaTime;
        float t = Mathf.Clamp01(timer / bannerFadeInDuration);
        if (nameGroupCanvasGroup != null) nameGroupCanvasGroup.alpha = t;
        yield return null;
      }
      if (nameGroupCanvasGroup != null) nameGroupCanvasGroup.alpha = 1f;

      // 2. Giữ nguyên ở giữa màn hình để người chơi kịp đọc tên và cảm nhận sự uy nghiêm
      if (bannerHoldDuration > 0f)
      {
        yield return new WaitForSeconds(bannerHoldDuration);
      }

      // 3. Banner dần biến mất, Tên trùm bay chính xác về phía thanh máu (dù thanh máu ở bất kỳ vị trí nào)
      Transform textTransform = bossNameText.transform;
      Vector3 startWorldPos = textTransform.position;
      Vector3 startScale = textTransform.localScale;
      Vector3 endScale = new Vector3(targetNameScale, targetNameScale, targetNameScale);

      Canvas rootCanvas = GetComponentInParent<Canvas>();
      float scaleFactor = rootCanvas != null ? rootCanvas.scaleFactor : 1f;

      Transform targetDest = nameTargetSlot != null ? (Transform)nameTargetSlot : (Transform)bossHPRoot;

      timer = 0f;
      while (timer < nameTransitionDuration)
      {
        timer += Time.deltaTime;
        float t = Mathf.Clamp01(timer / nameTransitionDuration);
        float smoothT = Mathf.SmoothStep(0f, 1f, t);

        // Banner mờ dần
        if (bannerCanvasGroup != null)
        {
          bannerCanvasGroup.alpha = 1f - smoothT;
        }

        // Tính đích đến động theo vị trí thực tế của thanh máu + offset
        Vector3 currentTargetWorldPos = targetDest != null
          ? targetDest.position + new Vector3(nameOffsetOnBar.x * scaleFactor, nameOffsetOnBar.y * scaleFactor, 0f)
          : startWorldPos;

        textTransform.position = Vector3.Lerp(startWorldPos, currentTargetWorldPos, smoothT);
        textTransform.localScale = Vector3.Lerp(startScale, endScale, smoothT);

        yield return null;
      }

      if (bannerCanvasGroup != null)
      {
        bannerCanvasGroup.alpha = 0f;
        if (bannerImage != null) bannerImage.gameObject.SetActive(false);
      }

      // Reparent Tên vào làm con của thanh máu để khi thanh máu di chuyển hay rung thì Tên luôn đi theo!
      if (targetDest != null)
      {
        textTransform.SetParent(targetDest, true);
      }

      textTransform.localScale = endScale;
      isNameAnchoredOnBar = true;
      isNameSequencePlaying = false;
      nameSequenceCoroutine = null;

      Debug.Log($"<color=cyan>[BossHUDController]</color> 👑 Boss Title sequence complete! Tên trùm đã neo chuẩn xác trên thanh máu tại {textTransform.position}");
    }

    /// <summary>
    /// Liên kết trực tiếp theo giao diện IBossEncounter (hỗ trợ cả 3 Boss: Ice Golem, Red Ignis, Darkness Ignis)
    /// </summary>
    public void BindBoss(IBossEncounter boss)
    {
      if (boss == null)
      {
        BindBossHealth(null);
        return;
      }

      BindBossHealthInternal(boss.BossHealthComponent, boss);
    }

    /// <summary>
    /// Liên kết thanh máu và thanh Poise với Boss (tự động nhận diện Ice Golem / Red Ignis / Darkness Ignis)
    /// </summary>
    public void BindBossHealth(Health bossHealth)
    {
      IBossEncounter boss = bossHealth != null
        ? (bossHealth.GetComponent<IBossEncounter>() ?? bossHealth.GetComponentInParent<IBossEncounter>())
        : null;
      BindBossHealthInternal(bossHealth, boss);
    }

    private void BindBossHealthInternal(Health bossHealth, IBossEncounter boss)
    {
      StopHUDAnimations();
      UnbindCurrentBoss();

      if (bleedIcon != null)
      {
        bleedIcon.transform.localScale = bleedIconInitialScale;
        bleedIcon.SetActive(false);
      }

      if (bossHPCanvasGroup != null && (bossHPRoot == null || !bossHPRoot.gameObject.activeSelf))
      {
        bossHPCanvasGroup.alpha = 0f;
      }

      targetBossHealth = bossHealth;
      targetBossEncounter = boss;

      BossKind kind = boss != null ? boss.Kind : BossKind.IceGolem;
      ApplyBossVisualProfile(kind, boss);

      if (targetBossHealth != null)
      {
        targetBossHealth.onHealthChanged.AddListener(OnBossHealthChanged);
        targetBossHealth.onDeath.AddListener(OnBossDefeated);
        targetBossHealth.onBleedStateChanged.AddListener(OnBossBleedStateChanged);

        if (targetBossHealth.IsBleeding)
        {
          OnBossBleedStateChanged(true);
        }

        float initHpRatio = targetBossHealth.MaxHealth > 0f
          ? Mathf.Clamp01(targetBossHealth.CurrentHealth / targetBossHealth.MaxHealth)
          : 1f;
        targetHpPct = initHpRatio;
        ghostDelayTimer = 0f;
        if (hpFillImage != null) hpFillImage.fillAmount = initHpRatio;
        if (hpGhostFillImage != null) hpGhostFillImage.fillAmount = initHpRatio;

        float initPoiseRatio = 1f;
        if (boss != null && boss.HasPoiseSystem && boss.OnPoiseChangedEvent != null)
        {
          boss.OnPoiseChangedEvent.AddListener(OnBossPoiseChanged);
          initPoiseRatio = boss.MaxPoise > 0f ? Mathf.Clamp01(boss.CurrentPoise / boss.MaxPoise) : 1f;
        }

        targetPoisePct = initPoiseRatio;
        if (poiseFillImage != null) poiseFillImage.fillAmount = initPoiseRatio;

        Debug.Log($"<color=cyan>[BossHUDController]</color> 🩸 Đã liên kết Boss {kind} Health ({targetBossHealth.CurrentHealth}/{targetBossHealth.MaxHealth} HP) & Poise ({(boss != null && boss.HasPoiseSystem ? $"{initPoiseRatio * 100f:0}%" : "N/A")})");
      }
    }

    private void ApplyBossVisualProfile(BossKind kind, IBossEncounter boss)
    {
      if (hpFillImage != null)
      {
        hpFillImage.color = kind switch
        {
          BossKind.RedIgnis => redIgnisHpColor,
          BossKind.DarknessIgnis => darknessIgnisHpColor,
          _ => frostHpColor
        };
      }

      if (divide50Marker != null)
      {
        divide50Marker.SetActive(boss == null || boss.HasPhase2Marker);
      }

      if (poiseFillImage != null)
      {
        poiseFillImage.gameObject.SetActive(boss == null || boss.HasPoiseSystem);
      }

      RectTransform selectedGroup = kind switch
      {
        BossKind.RedIgnis => redIgnisNameGroup != null ? redIgnisNameGroup : iceGolemNameGroup,
        BossKind.DarknessIgnis => darknessIgnisNameGroup != null ? darknessIgnisNameGroup : iceGolemNameGroup,
        _ => iceGolemNameGroup
      };

      HideAllNameGroups();
      if (selectedGroup != null)
      {
        nameGroupRoot = selectedGroup;
      }

      if (nameGroupRoot != null)
      {
        CacheNameGroupComponents(nameGroupRoot);
        if (nameGroupCanvasGroup != null) nameGroupCanvasGroup.alpha = 0f;
        nameGroupRoot.gameObject.SetActive(false);
      }
    }

    private void StopHUDAnimations()
    {
      if (fadeInBarCoroutine != null)
      {
        StopCoroutine(fadeInBarCoroutine);
        fadeInBarCoroutine = null;
      }
      if (nameSequenceCoroutine != null)
      {
        StopCoroutine(nameSequenceCoroutine);
        nameSequenceCoroutine = null;
      }
      if (fadeOutDeathCoroutine != null)
      {
        StopCoroutine(fadeOutDeathCoroutine);
        fadeOutDeathCoroutine = null;
      }
      if (bleedPulseRoutine != null)
      {
        StopCoroutine(bleedPulseRoutine);
        bleedPulseRoutine = null;
      }
      isNameSequencePlaying = false;
    }

    private void UnbindCurrentBoss()
    {
      if (targetBossHealth != null)
      {
        targetBossHealth.onHealthChanged.RemoveListener(OnBossHealthChanged);
        targetBossHealth.onDeath.RemoveListener(OnBossDefeated);
        targetBossHealth.onBleedStateChanged.RemoveListener(OnBossBleedStateChanged);
      }
      if (targetBossEncounter != null && targetBossEncounter.OnPoiseChangedEvent != null)
      {
        targetBossEncounter.OnPoiseChangedEvent.RemoveListener(OnBossPoiseChanged);
      }
      targetBossEncounter = null;
    }

    private void Update()
    {
      UpdateBossHealthVisual();
      UpdateBossPoiseVisual();
    }

    private void UpdateBossHealthVisual()
    {
      if (hpFillImage != null && Mathf.Abs(hpFillImage.fillAmount - targetHpPct) > 0.0001f)
      {
        hpFillImage.fillAmount = Mathf.MoveTowards(hpFillImage.fillAmount, targetHpPct, hpFillSmoothSpeed * Time.deltaTime);
      }

      if (hpGhostFillImage == null) return;

      if (ghostDelayTimer > 0f)
      {
        ghostDelayTimer -= Time.deltaTime;
      }
      else if (hpGhostFillImage.fillAmount > targetHpPct)
      {
        float floorTarget = hpFillImage != null ? Mathf.Max(targetHpPct, hpFillImage.fillAmount) : targetHpPct;
        hpGhostFillImage.fillAmount = Mathf.MoveTowards(hpGhostFillImage.fillAmount, floorTarget, ghostShrinkSpeed * Time.deltaTime);
      }
      else
      {
        hpGhostFillImage.fillAmount = hpFillImage != null ? hpFillImage.fillAmount : targetHpPct;
      }
    }

    private void UpdateBossPoiseVisual()
    {
      if (poiseFillImage == null) return;

      if (Mathf.Abs(poiseFillImage.fillAmount - targetPoisePct) > 0.0001f)
      {
        poiseFillImage.fillAmount = Mathf.MoveTowards(poiseFillImage.fillAmount, targetPoisePct, poiseSmoothSpeed * Time.deltaTime);
      }
    }

    public void OnBossPoiseChanged(float current, float max)
    {
      targetPoisePct = max > 0f ? Mathf.Clamp01(current / max) : 0f;
    }

    private void OnBossBleedStateChanged(bool isBleeding)
    {
      if (bleedIcon == null) return;

      if (isBleeding)
      {
        bleedIcon.SetActive(true);
        if (bleedPulseRoutine != null) StopCoroutine(bleedPulseRoutine);
        bleedPulseRoutine = StartCoroutine(BleedIconPulseRoutine());
      }
      else
      {
        if (bleedPulseRoutine != null)
        {
          StopCoroutine(bleedPulseRoutine);
          bleedPulseRoutine = null;
        }
        bleedIcon.transform.localScale = bleedIconInitialScale;
        bleedIcon.SetActive(false);
      }
    }

    private IEnumerator BleedIconPulseRoutine()
    {
      while (true)
      {
        float pulseSpeed = 4.5f;
        float scaleFactor = 1.0f + 0.35f * Mathf.Abs(Mathf.Sin(Time.time * pulseSpeed));
        if (bleedIcon != null)
        {
          bleedIcon.transform.localScale = bleedIconInitialScale * scaleFactor;
        }
        yield return null;
      }
    }

    private void OnBossHealthChanged(float current, float max)
    {
      if (hpFillImage == null || max <= 0f) return;

      float newPct = Mathf.Clamp01(current / max);
      if (newPct < targetHpPct)
      {
        ghostDelayTimer = ghostShrinkDelay;
      }
      else
      {
        ghostDelayTimer = 0f;
      }
      targetHpPct = newPct;
    }

    private void OnBossDefeated()
    {
      if (bleedPulseRoutine != null)
      {
        StopCoroutine(bleedPulseRoutine);
        bleedPulseRoutine = null;
      }
      if (bleedIcon != null)
      {
        bleedIcon.SetActive(false);
      }
      if (fadeOutDeathCoroutine != null) StopCoroutine(fadeOutDeathCoroutine);
      fadeOutDeathCoroutine = StartCoroutine(FadeOutOnDeathRoutine());
    }

    private IEnumerator FadeOutOnDeathRoutine()
    {
      yield return new WaitForSeconds(1.5f);

      float timer = 0f;
      float duration = 1.5f;

      while (timer < duration)
      {
        timer += Time.deltaTime;
        float alpha = 1f - (timer / duration);
        if (bossHPCanvasGroup != null) bossHPCanvasGroup.alpha = alpha;
        if (nameGroupCanvasGroup != null) nameGroupCanvasGroup.alpha = alpha;
        yield return null;
      }

      if (bossHPRoot != null) bossHPRoot.gameObject.SetActive(false);
      if (nameGroupRoot != null) nameGroupRoot.gameObject.SetActive(false);
      fadeOutDeathCoroutine = null;
    }

    private void OnDestroy()
    {
      StopHUDAnimations();
      UnbindCurrentBoss();
    }
  }
}
