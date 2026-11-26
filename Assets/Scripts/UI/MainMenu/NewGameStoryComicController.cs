using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace InfiniteLabyrinth.UI
{
  /// <summary>
  /// Điều khiển chuỗi truyện tranh mở đầu (NewGameStoryComicLayoutUI) khi bấm New Game.
  /// Ẩn toàn bộ 10 tấm tranh và nút BtnNext ban đầu; mỗi lần người chơi bấm màn hình sẽ cho 1 tấm
  /// bay vào đúng vị trí đã thiết kế theo kiểu chuyển động và âm thanh riêng cho từng phân đoạn.
  /// Sau tấm thứ 10, bấm thêm một lần nữa để hiện BtnNext và chuyển vào LandScene.
  /// </summary>
  [DisallowMultipleComponent]
  public class NewGameStoryComicController : MonoBehaviour, IPointerClickHandler
  {
    public enum ComicEntranceStyle
    {
      SlideFromLeft,
      DropFromTop,
      ZoomRush,
      ImpactSlamShake,
      DriftDownTilt,
      EyelidCloseSqueeze,
      BlackoutFade,
      EyelidOpenExpand,
      PushUpFromBottom,
      SlideFromRightZoom
    }

    [Serializable]
    public struct ComicPanelStep
    {
      [Tooltip("RectTransform của tấm tranh (Panel1..Panel10)")]
      public RectTransform panelRect;

      [Tooltip("Kiểu bay vào tương ứng với nhịp truyện của tấm tranh")]
      public ComicEntranceStyle entranceStyle;

      [Tooltip("Thời lượng hiệu ứng bay vào (giây)")]
      [Range(0.1f, 1.5f)]
      public float duration;

      [Tooltip("Âm thanh phát khi tấm tranh này xuất hiện (để trống nếu không có hoặc dùng bước chân)")]
      public AudioClip soundClip;

      [Tooltip("Âm lượng riêng cho âm thanh của tấm này")]
      [Range(0f, 1.5f)]
      public float soundVolume;

      [Tooltip("Nhóm âm lượng trong AudioManager (Voice / SFX / UI)")]
      public AudioManager.AudioCategory audioCategory;

      [Tooltip("Bật để phát chuỗi bước chân đi bộ trên đường (~1s) thay cho 1 clip đơn")]
      public bool playRoadFootsteps;

      [Tooltip("Rung khung StoryComic khi tấm tranh đập vào (dùng cho Baam!)")]
      public bool triggerComicShake;
    }

    private struct CachedPose
    {
      public Vector2 anchoredPosition;
      public Vector3 localScale;
      public Vector3 localEulerAngles;
      public bool isValid;
    }

    [Header("=== LAYOUT REFERENCES ===")]
    [SerializeField] private RectTransform storyComicRoot;
    [SerializeField] private UnityEngine.UI.Button btnNext;

    [Header("=== FLOW SETTINGS ===")]
    [Tooltip("Nếu bật, tấm đầu tiên (Panel 1) tự bay vào ngay khi mở truyện; mỗi lần bấm tiếp theo sẽ mở tấm kế tiếp.")]
    [SerializeField] private bool autoRevealFirstPanel = true;

    [Tooltip("Độ trễ nhẹ trước khi tấm 1 tự bay vào lúc mở màn hình truyện (giây)")]
    [SerializeField] private float firstPanelAutoDelay = 0.15f;

    [Tooltip("Khoảng đệm tối thiểu giữa hai lần bấm để tránh double-click vô ý (giây)")]
    [SerializeField] private float minClickCooldown = 0.08f;

    [Header("=== PANEL STEPS (1 -> 10) ===")]
    [SerializeField] private ComicPanelStep[] steps = new ComicPanelStep[10];

    [Header("=== PANEL 2 ROAD FOOTSTEPS (~1s) ===")]
    [SerializeField] private AudioClip[] roadFootstepClips;
    [SerializeField] private int footstepCount = 2;
    [SerializeField] private float footstepInterval = 0.45f;
    [Range(0f, 1.5f)]
    [SerializeField] private float footstepVolume = 1.0f;

    [Header("=== IMPACT SHAKE (PANEL 4 BAAM) ===")]
    [SerializeField] private float impactShakeDuration = 0.30f;
    [SerializeField] private float impactShakeMagnitude = 18f;

    private CachedPose[] cachedPanelPoses;
    private CanvasGroup[] panelCanvasGroups;
    private CachedPose cachedStoryComicPose;
    private CachedPose cachedNextButtonPose;
    private CanvasGroup rootCanvasGroup;
    private CanvasGroup nextButtonCanvasGroup;
    private AudioSource fallbackAudioSource;

    private Action onStoryCompleted;
    private Coroutine activePanelRoutine;
    private Coroutine activeShakeRoutine;
    private Coroutine activeFootstepsRoutine;
    private Coroutine activeOpenRoutine;
    private Coroutine activeNextBtnRoutine;

    private bool posesCached;
    private bool eventsBound;
    private bool isStoryActive;
    private int currentRevealedIndex = -1;
    private bool isAnimatingCurrentPanel;
    private bool hasShownNextButton;
    private bool isTransitioningOut;
    private float lastAdvanceTime = -10f;

    public bool IsStoryActive => isStoryActive && gameObject.activeInHierarchy;

    private void Awake()
    {
      AutoFindReferences();
      CacheInitialPoses();
      EnsureHelperComponents();
      BindEvents();
    }

    private void OnValidate()
    {
      AutoFindReferences();
    }

    private void Update()
    {
      if (!isStoryActive || isTransitioningOut) return;

      var kb = UnityEngine.InputSystem.Keyboard.current;
      if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
      {
        if (hasShownNextButton)
        {
          if (btnNext != null && btnNext.interactable && activeNextBtnRoutine == null)
          {
            OnNextButtonClicked();
          }
        }
        else
        {
          TryAdvanceFromInput();
        }
      }
    }

    /// <summary>
    /// Tự động tìm tham chiếu con trong NewGameStoryComicLayoutUI và khởi tạo cấu hình mặc định cho 10 tấm.
    /// </summary>
    public void AutoFindReferences()
    {
      if (storyComicRoot == null)
      {
        Transform comicT = transform.Find("StoryComic");
        if (comicT != null) storyComicRoot = comicT as RectTransform;
      }

      if (storyComicRoot != null && btnNext == null)
      {
        Transform nextT = storyComicRoot.Find("BtnNext");
        if (nextT != null) btnNext = nextT.GetComponent<UnityEngine.UI.Button>();
      }

      if (steps == null || steps.Length != 10)
      {
        steps = new ComicPanelStep[10];
      }

      if (storyComicRoot != null)
      {
        for (int i = 0; i < 10; i++)
        {
          if (steps[i].panelRect == null)
          {
            Transform panelT = storyComicRoot.Find($"Panel{i + 1}");
            if (panelT != null)
            {
              steps[i].panelRect = panelT as RectTransform;
            }
          }

          if (steps[i].duration <= 0.01f)
          {
            ApplyDefaultStepPreset(i, ref steps[i]);
          }
        }
      }
    }

    private static void ApplyDefaultStepPreset(int index, ref ComicPanelStep step)
    {
      step.soundVolume = 1.0f;
      step.audioCategory = AudioManager.AudioCategory.SFX;
      step.playRoadFootsteps = false;
      step.triggerComicShake = false;

      switch (index)
      {
        case 0: // Đoạn 1: Đi qua đường thành phố Nhật Bản, góc ngang + Hums1 (SFX)
          step.entranceStyle = ComicEntranceStyle.SlideFromLeft;
          step.duration = 0.42f;
          break;
        case 1: // Đoạn 2: Zoom cận cảnh chân chạm vạch qua đường + bước chân ~1s
          step.entranceStyle = ComicEntranceStyle.DropFromTop;
          step.duration = 0.36f;
          step.playRoadFootsteps = true;
          break;
        case 2: // Đoạn 3: Xe bán tải lao tới, cam trực diện + TruckHorn
          step.entranceStyle = ComicEntranceStyle.ZoomRush;
          step.duration = 0.36f;
          break;
        case 3: // Đoạn 4: Ảnh "Baam!" effect bị đụng + Baam + rung khung
          step.entranceStyle = ComicEntranceStyle.ImpactSlamShake;
          step.duration = 0.26f;
          step.triggerComicShake = true;
          break;
        case 4: // Đoạn 5: NV nằm dưới đất, cam 3/4 trên xuống + Dizzy
          step.entranceStyle = ComicEntranceStyle.DriftDownTilt;
          step.duration = 0.46f;
          break;
        case 5: // Đoạn 6: POV mắt nhắm lại (còn khung cảnh thành phố)
          step.entranceStyle = ComicEntranceStyle.EyelidCloseSqueeze;
          step.duration = 0.44f;
          break;
        case 6: // Đoạn 7: POV nhắm lại hoàn toàn, màu đen
          step.entranceStyle = ComicEntranceStyle.BlackoutFade;
          step.duration = 0.48f;
          break;
        case 7: // Đoạn 8: POV mở mắt ra, khung cảnh đổi thành trong game
          step.entranceStyle = ComicEntranceStyle.EyelidOpenExpand;
          step.duration = 0.50f;
          break;
        case 8: // Đoạn 9: NV chống tay chuẩn bị đứng dậy, cam ngang + Confused
          step.entranceStyle = ComicEntranceStyle.PushUpFromBottom;
          step.duration = 0.44f;
          break;
        default: // Đoạn 10: NV nhìn về phía ngôi làng, cam sau lưng
          step.entranceStyle = ComicEntranceStyle.SlideFromRightZoom;
          step.duration = 0.48f;
          break;
      }
    }

    private void CacheInitialPoses()
    {
      if (posesCached) return;

      if (storyComicRoot != null)
      {
        cachedStoryComicPose = new CachedPose
        {
          anchoredPosition = storyComicRoot.anchoredPosition,
          localScale = storyComicRoot.localScale,
          localEulerAngles = storyComicRoot.localEulerAngles,
          isValid = true
        };
      }

      cachedPanelPoses = new CachedPose[steps.Length];
      for (int i = 0; i < steps.Length; i++)
      {
        RectTransform rt = steps[i].panelRect;
        if (rt == null) continue;
        cachedPanelPoses[i] = new CachedPose
        {
          anchoredPosition = rt.anchoredPosition,
          localScale = rt.localScale,
          localEulerAngles = rt.localEulerAngles,
          isValid = true
        };
      }

      if (btnNext != null)
      {
        RectTransform nextRt = btnNext.transform as RectTransform;
        if (nextRt != null)
        {
          cachedNextButtonPose = new CachedPose
          {
            anchoredPosition = nextRt.anchoredPosition,
            localScale = nextRt.localScale,
            localEulerAngles = nextRt.localEulerAngles,
            isValid = true
          };
        }
      }

      posesCached = true;
    }

    private void EnsureHelperComponents()
    {
      rootCanvasGroup = GetComponent<CanvasGroup>() ?? gameObject.AddComponent<CanvasGroup>();

      panelCanvasGroups = new CanvasGroup[steps.Length];
      for (int i = 0; i < steps.Length; i++)
      {
        RectTransform rt = steps[i].panelRect;
        if (rt == null) continue;
        panelCanvasGroups[i] = rt.GetComponent<CanvasGroup>() ?? rt.gameObject.AddComponent<CanvasGroup>();
      }

      if (btnNext != null)
      {
        nextButtonCanvasGroup = btnNext.GetComponent<CanvasGroup>() ?? btnNext.gameObject.AddComponent<CanvasGroup>();
      }
    }

    private void BindEvents()
    {
      if (eventsBound) return;
      if (btnNext != null)
      {
        btnNext.onClick.AddListener(OnNextButtonClicked);
      }
      eventsBound = true;
    }

    /// <summary>
    /// Bắt đầu trình diễn chuỗi truyện tranh trước khi vào LandScene.
    /// </summary>
    public void BeginStory(Action onComplete)
    {
      gameObject.SetActive(true);
      AutoFindReferences();
      CacheInitialPoses();
      EnsureHelperComponents();
      BindEvents();

      StopAllStoryCoroutines();

      onStoryCompleted = onComplete;
      isStoryActive = true;
      currentRevealedIndex = -1;
      isAnimatingCurrentPanel = false;
      hasShownNextButton = false;
      isTransitioningOut = false;
      lastAdvanceTime = Time.unscaledTime;

      ResetVisualsToHidden();

      activeOpenRoutine = StartCoroutine(OpenStoryRoutine());
    }

    /// <summary>
    /// Ẩn ngay toàn bộ layout truyện tranh và đưa các tấm về trạng thái sạch ban đầu.
    /// </summary>
    public void HideImmediate()
    {
      StopAllStoryCoroutines();
      isStoryActive = false;
      isAnimatingCurrentPanel = false;
      hasShownNextButton = false;
      isTransitioningOut = false;
      currentRevealedIndex = -1;

      if (posesCached)
      {
        ResetVisualsToHidden();
      }

      gameObject.SetActive(false);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
      if (!isStoryActive || isTransitioningOut || hasShownNextButton) return;
      if (eventData != null && eventData.button != PointerEventData.InputButton.Left && eventData.pointerId < 0) return;

      TryAdvanceFromInput();
    }

    private void TryAdvanceFromInput()
    {
      if (Time.unscaledTime - lastAdvanceTime < minClickCooldown) return;
      lastAdvanceTime = Time.unscaledTime;

      if (activeOpenRoutine != null)
      {
        StopCoroutine(activeOpenRoutine);
        activeOpenRoutine = null;
        if (rootCanvasGroup != null) rootCanvasGroup.alpha = 1f;
      }

      // Nếu tấm hiện tại đang bay dở -> hoàn tất ngay vị trí nghỉ trước khi mở tấm kế tiếp
      if (isAnimatingCurrentPanel && currentRevealedIndex >= 0 && currentRevealedIndex < steps.Length)
      {
        CompleteCurrentPanelImmediate();
      }

      int nextIndex = currentRevealedIndex + 1;
      if (nextIndex < steps.Length)
      {
        RevealPanel(nextIndex);
      }
      else if (!hasShownNextButton)
      {
        ShowNextButton();
      }
    }

    private IEnumerator OpenStoryRoutine()
    {
      if (rootCanvasGroup != null)
      {
        rootCanvasGroup.alpha = 0f;
        float elapsed = 0f;
        const float openFadeDuration = 0.22f;
        while (elapsed < openFadeDuration)
        {
          elapsed += Time.unscaledDeltaTime;
          rootCanvasGroup.alpha = UITransitionHelper.EaseOutQuad(elapsed / openFadeDuration);
          yield return null;
        }
        rootCanvasGroup.alpha = 1f;
      }

      if (autoRevealFirstPanel)
      {
        if (firstPanelAutoDelay > 0f)
        {
          yield return new WaitForSecondsRealtime(firstPanelAutoDelay);
        }

        if (isStoryActive && currentRevealedIndex < 0)
        {
          RevealPanel(0);
        }
      }

      activeOpenRoutine = null;
    }

    private void RevealPanel(int index)
    {
      if (index < 0 || index >= steps.Length) return;

      if (activeFootstepsRoutine != null)
      {
        StopCoroutine(activeFootstepsRoutine);
        activeFootstepsRoutine = null;
      }

      currentRevealedIndex = index;
      ComicPanelStep step = steps[index];

      PlayStepAudio(step, index);

      if (step.triggerComicShake)
      {
        if (activeShakeRoutine != null) StopCoroutine(activeShakeRoutine);
        activeShakeRoutine = StartCoroutine(ShakeComicRootRoutine(impactShakeDuration, impactShakeMagnitude));
      }

      if (step.panelRect != null)
      {
        if (activePanelRoutine != null) StopCoroutine(activePanelRoutine);
        activePanelRoutine = StartCoroutine(AnimatePanelRoutine(index, step));
      }
    }

    private void CompleteCurrentPanelImmediate()
    {
      if (activePanelRoutine != null)
      {
        StopCoroutine(activePanelRoutine);
        activePanelRoutine = null;
      }

      if (activeShakeRoutine != null)
      {
        StopCoroutine(activeShakeRoutine);
        activeShakeRoutine = null;
      }

      if (storyComicRoot != null && cachedStoryComicPose.isValid)
      {
        storyComicRoot.anchoredPosition = cachedStoryComicPose.anchoredPosition;
      }

      SnapPanelToRestingPose(currentRevealedIndex);
      isAnimatingCurrentPanel = false;
    }

    private IEnumerator AnimatePanelRoutine(int index, ComicPanelStep step)
    {
      isAnimatingCurrentPanel = true;

      RectTransform rt = step.panelRect;
      CanvasGroup cg = panelCanvasGroups[index];
      CachedPose target = cachedPanelPoses[index];

      GetEntranceStartState(
        step.entranceStyle,
        target,
        out Vector2 startPos,
        out Vector3 startScale,
        out float startRotZ,
        out float startAlpha,
        out float overshootScale
      );

      rt.gameObject.SetActive(true);
      rt.anchoredPosition = startPos;
      rt.localScale = startScale;
      rt.localEulerAngles = new Vector3(target.localEulerAngles.x, target.localEulerAngles.y, startRotZ);
      if (cg != null) cg.alpha = startAlpha;

      float duration = Mathf.Max(0.1f, step.duration);
      float elapsed = 0f;

      while (elapsed < duration)
      {
        elapsed += Time.unscaledDeltaTime;
        float t = Mathf.Clamp01(elapsed / duration);
        float eased = EvaluateStyleProgress(step.entranceStyle, t);

        rt.anchoredPosition = Vector2.LerpUnclamped(startPos, target.anchoredPosition, eased);

        if (overshootScale > 1.001f || overshootScale < 0.999f)
        {
          rt.localScale = EvaluateScaleWithOvershoot(startScale, target.localScale, overshootScale, t);
        }
        else
        {
          rt.localScale = Vector3.LerpUnclamped(startScale, target.localScale, eased);
        }

        float currentRotZ = Mathf.LerpAngle(startRotZ, target.localEulerAngles.z, eased);
        rt.localEulerAngles = new Vector3(target.localEulerAngles.x, target.localEulerAngles.y, currentRotZ);

        if (cg != null)
        {
          float alphaT = UITransitionHelper.EaseOutQuad(Mathf.Clamp01(t * 1.45f));
          cg.alpha = Mathf.Lerp(startAlpha, 1f, alphaT);
        }

        yield return null;
      }

      SnapPanelToRestingPose(index);
      isAnimatingCurrentPanel = false;
      activePanelRoutine = null;
    }

    private static void GetEntranceStartState(
      ComicEntranceStyle style,
      CachedPose target,
      out Vector2 startPos,
      out Vector3 startScale,
      out float startRotZ,
      out float startAlpha,
      out float overshootScale)
    {
      startPos = target.anchoredPosition;
      startScale = target.localScale;
      startRotZ = target.localEulerAngles.z;
      startAlpha = 0f;
      overshootScale = 1f;

      switch (style)
      {
        case ComicEntranceStyle.SlideFromLeft:
          startPos = target.anchoredPosition + new Vector2(-560f, 0f);
          startScale = target.localScale * 0.94f;
          break;

        case ComicEntranceStyle.DropFromTop:
          startPos = target.anchoredPosition + new Vector2(0f, 260f);
          startScale = target.localScale * 1.12f;
          break;

        case ComicEntranceStyle.ZoomRush:
          startPos = target.anchoredPosition + new Vector2(70f, -25f);
          startScale = target.localScale * 0.24f;
          startRotZ = target.localEulerAngles.z - 6f;
          overshootScale = 1.08f;
          break;

        case ComicEntranceStyle.ImpactSlamShake:
          startPos = target.anchoredPosition;
          startScale = target.localScale * 2.15f;
          startRotZ = target.localEulerAngles.z - 10f;
          startAlpha = 0.25f;
          overshootScale = 0.93f;
          break;

        case ComicEntranceStyle.DriftDownTilt:
          startPos = target.anchoredPosition + new Vector2(-170f, 220f);
          startScale = target.localScale * 1.06f;
          startRotZ = target.localEulerAngles.z + 7f;
          break;

        case ComicEntranceStyle.EyelidCloseSqueeze:
          startScale = new Vector3(target.localScale.x * 1.06f, target.localScale.y * 1.38f, target.localScale.z);
          break;

        case ComicEntranceStyle.BlackoutFade:
          startScale = target.localScale * 1.04f;
          break;

        case ComicEntranceStyle.EyelidOpenExpand:
          startScale = new Vector3(target.localScale.x * 1.02f, target.localScale.y * 0.18f, target.localScale.z);
          break;

        case ComicEntranceStyle.PushUpFromBottom:
          startPos = target.anchoredPosition + new Vector2(0f, -300f);
          startScale = target.localScale * 0.95f;
          startRotZ = target.localEulerAngles.z - 4f;
          break;

        case ComicEntranceStyle.SlideFromRightZoom:
          startPos = target.anchoredPosition + new Vector2(540f, 0f);
          startScale = target.localScale * 1.08f;
          break;
      }
    }

    private static float EvaluateStyleProgress(ComicEntranceStyle style, float t)
    {
      switch (style)
      {
        case ComicEntranceStyle.DriftDownTilt:
          return UITransitionHelper.EaseOutQuad(t);
        case ComicEntranceStyle.EyelidCloseSqueeze:
        case ComicEntranceStyle.BlackoutFade:
        case ComicEntranceStyle.EyelidOpenExpand:
          return UITransitionHelper.SmoothStep(t);
        default:
          return UITransitionHelper.EaseOutCubic(t);
      }
    }

    private static Vector3 EvaluateScaleWithOvershoot(Vector3 startScale, Vector3 targetScale, float overshootMultiplier, float t)
    {
      const float peakT = 0.72f;
      Vector3 peakScale = targetScale * overshootMultiplier;
      if (t <= peakT)
      {
        float localT = UITransitionHelper.EaseOutCubic(t / peakT);
        return Vector3.LerpUnclamped(startScale, peakScale, localT);
      }
      else
      {
        float localT = UITransitionHelper.SmoothStep((t - peakT) / (1f - peakT));
        return Vector3.LerpUnclamped(peakScale, targetScale, localT);
      }
    }

    private void SnapPanelToRestingPose(int index)
    {
      if (index < 0 || index >= steps.Length) return;

      RectTransform rt = steps[index].panelRect;
      if (rt != null && cachedPanelPoses != null && cachedPanelPoses[index].isValid)
      {
        rt.gameObject.SetActive(true);
        rt.anchoredPosition = cachedPanelPoses[index].anchoredPosition;
        rt.localScale = cachedPanelPoses[index].localScale;
        rt.localEulerAngles = cachedPanelPoses[index].localEulerAngles;
      }

      if (panelCanvasGroups != null && panelCanvasGroups[index] != null)
      {
        panelCanvasGroups[index].alpha = 1f;
      }
    }

    private IEnumerator ShakeComicRootRoutine(float duration, float magnitude)
    {
      if (storyComicRoot == null || !cachedStoryComicPose.isValid) yield break;

      float elapsed = 0f;
      while (elapsed < duration)
      {
        elapsed += Time.unscaledDeltaTime;
        float decay = 1f - Mathf.Clamp01(elapsed / duration);
        float offsetX = UnityEngine.Random.Range(-1f, 1f) * magnitude * decay;
        float offsetY = UnityEngine.Random.Range(-1f, 1f) * magnitude * decay;
        storyComicRoot.anchoredPosition = cachedStoryComicPose.anchoredPosition + new Vector2(offsetX, offsetY);
        yield return null;
      }

      storyComicRoot.anchoredPosition = cachedStoryComicPose.anchoredPosition;
      activeShakeRoutine = null;
    }

    private void ShowNextButton()
    {
      hasShownNextButton = true;
      if (btnNext == null)
      {
        OnNextButtonClicked();
        return;
      }

      if (activeNextBtnRoutine != null) StopCoroutine(activeNextBtnRoutine);
      activeNextBtnRoutine = StartCoroutine(RevealNextButtonRoutine());
    }

    private IEnumerator RevealNextButtonRoutine()
    {
      btnNext.gameObject.SetActive(true);
      btnNext.interactable = true;

      Play2DAudio(null, 0f, AudioManager.AudioCategory.UI, fallbackUseUIInteract2: true);

      RectTransform nextRt = btnNext.transform as RectTransform;
      Vector3 targetScale = cachedNextButtonPose.isValid ? cachedNextButtonPose.localScale : Vector3.one;
      Vector3 startScale = targetScale * 0.72f;

      if (nextRt != null) nextRt.localScale = startScale;
      if (nextButtonCanvasGroup != null) nextButtonCanvasGroup.alpha = 0f;

      const float duration = 0.30f;
      float elapsed = 0f;

      while (elapsed < duration)
      {
        elapsed += Time.unscaledDeltaTime;
        float t = Mathf.Clamp01(elapsed / duration);

        if (nextRt != null)
        {
          nextRt.localScale = EvaluateScaleWithOvershoot(startScale, targetScale, 1.07f, t);
        }
        if (nextButtonCanvasGroup != null)
        {
          nextButtonCanvasGroup.alpha = UITransitionHelper.EaseOutQuad(t);
        }

        yield return null;
      }

      if (nextRt != null) nextRt.localScale = targetScale;
      if (nextButtonCanvasGroup != null) nextButtonCanvasGroup.alpha = 1f;
      activeNextBtnRoutine = null;
    }

    private void OnNextButtonClicked()
    {
      if (isTransitioningOut) return;
      isTransitioningOut = true;

      if (btnNext != null)
      {
        btnNext.interactable = false;
      }

      if (AudioManager.HasInstance || AudioManager.Instance != null)
      {
        AudioManager.Instance?.PlayUIInteract3();
      }

      StopAllStoryCoroutines();
      isStoryActive = false;

      onStoryCompleted?.Invoke();
    }

    private void PlayStepAudio(ComicPanelStep step, int index)
    {
      float managerVol = (AudioManager.HasInstance || AudioManager.Instance != null)
        ? AudioManager.Instance.GetStoryPanelVolume(index)
        : 1.0f;

      if (step.playRoadFootsteps)
      {
        activeFootstepsRoutine = StartCoroutine(PlayRoadFootstepsRoutine(footstepVolume * managerVol));
        return;
      }

      if (step.soundClip != null)
      {
        Play2DAudio(step.soundClip, step.soundVolume * managerVol, AudioManager.AudioCategory.SFX);
      }
      else if (index == 0)
      {
        // Dự phòng nếu chưa gán clip Hums1 trực tiếp
        AudioManager.Instance?.PlayIdleHums(1);
      }
    }

    private IEnumerator PlayRoadFootstepsRoutine(float finalVolume)
    {
      int count = Mathf.Max(1, footstepCount);
      for (int i = 0; i < count; i++)
      {
        AudioClip clip = GetFootstepClip(i);
        if (clip != null)
        {
          Play2DAudio(clip, finalVolume, AudioManager.AudioCategory.SFX, pitchMin: 0.94f, pitchMax: 1.04f);
        }
        else
        {
          AudioManager.Instance?.PlayPlayerFootstep(isDungeon: true, isRunning: false, volumeMultiplier: 1.2f);
        }

        if (i < count - 1)
        {
          yield return new WaitForSecondsRealtime(footstepInterval);
        }
      }
      activeFootstepsRoutine = null;
    }

    private AudioClip GetFootstepClip(int stepIndex)
    {
      if (roadFootstepClips == null || roadFootstepClips.Length == 0) return null;
      return roadFootstepClips[stepIndex % roadFootstepClips.Length];
    }

    private void Play2DAudio(
      AudioClip clip,
      float volume,
      AudioManager.AudioCategory category,
      float pitchMin = 1.0f,
      float pitchMax = 1.0f,
      bool fallbackUseUIInteract2 = false)
    {
      if (fallbackUseUIInteract2)
      {
        if (AudioManager.HasInstance || AudioManager.Instance != null)
        {
          AudioManager.Instance?.PlayUIInteract2();
        }
        return;
      }

      if (clip == null) return;

      if (AudioManager.HasInstance || AudioManager.Instance != null)
      {
        AudioManager.Instance?.Play2D(clip, volume: volume, pitchMin: pitchMin, pitchMax: pitchMax, category: category);
        return;
      }

      if (fallbackAudioSource == null)
      {
        fallbackAudioSource = gameObject.AddComponent<AudioSource>();
        fallbackAudioSource.playOnAwake = false;
        fallbackAudioSource.spatialBlend = 0f;
      }
      fallbackAudioSource.pitch = UnityEngine.Random.Range(pitchMin, pitchMax);
      fallbackAudioSource.PlayOneShot(clip, Mathf.Clamp01(volume));
    }

    private void ResetVisualsToHidden()
    {
      if (storyComicRoot != null && cachedStoryComicPose.isValid)
      {
        storyComicRoot.anchoredPosition = cachedStoryComicPose.anchoredPosition;
        storyComicRoot.localScale = cachedStoryComicPose.localScale;
        storyComicRoot.localEulerAngles = cachedStoryComicPose.localEulerAngles;
      }

      for (int i = 0; i < steps.Length; i++)
      {
        RectTransform rt = steps[i].panelRect;
        if (rt == null) continue;

        if (cachedPanelPoses != null && cachedPanelPoses[i].isValid)
        {
          rt.anchoredPosition = cachedPanelPoses[i].anchoredPosition;
          rt.localScale = cachedPanelPoses[i].localScale;
          rt.localEulerAngles = cachedPanelPoses[i].localEulerAngles;
        }

        if (panelCanvasGroups != null && panelCanvasGroups[i] != null)
        {
          panelCanvasGroups[i].alpha = 0f;
        }

        rt.gameObject.SetActive(false);
      }

      if (btnNext != null)
      {
        RectTransform nextRt = btnNext.transform as RectTransform;
        if (nextRt != null && cachedNextButtonPose.isValid)
        {
          nextRt.anchoredPosition = cachedNextButtonPose.anchoredPosition;
          nextRt.localScale = cachedNextButtonPose.localScale;
          nextRt.localEulerAngles = cachedNextButtonPose.localEulerAngles;
        }

        if (nextButtonCanvasGroup != null)
        {
          nextButtonCanvasGroup.alpha = 0f;
        }

        btnNext.gameObject.SetActive(false);
      }

      if (rootCanvasGroup != null)
      {
        rootCanvasGroup.alpha = 1f;
      }
    }

    private void StopAllStoryCoroutines()
    {
      if (activePanelRoutine != null) { StopCoroutine(activePanelRoutine); activePanelRoutine = null; }
      if (activeShakeRoutine != null) { StopCoroutine(activeShakeRoutine); activeShakeRoutine = null; }
      if (activeFootstepsRoutine != null) { StopCoroutine(activeFootstepsRoutine); activeFootstepsRoutine = null; }
      if (activeOpenRoutine != null) { StopCoroutine(activeOpenRoutine); activeOpenRoutine = null; }
      if (activeNextBtnRoutine != null) { StopCoroutine(activeNextBtnRoutine); activeNextBtnRoutine = null; }
    }
  }
}
