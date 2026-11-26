#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace InfiniteLabyrinth.Utils
{
  /// <summary>
  /// Công cụ hỗ trợ quay video nền & chụp ảnh Loading Screen trong Play Mode (chỉ biên dịch trong Unity Editor).
  /// - F8: Ẩn / Hiện toàn bộ UI Canvas.
  /// - F9: Đóng băng thế giới (Time.timeScale = 0) + Tự quay camera mượt 360 độ quanh Player (dùng unscaledDeltaTime).
  /// - F7: Chỉ đóng băng Quái & NPC (giữ nguyên Player & Camera điều khiển tự do).
  /// - F10: Chụp ảnh sạch 100% không UI từ Main Camera lưu thành PNG vào Assets/UI RPG/Screenshots/.
  /// </summary>
  public class CinematicCaptureHelper : MonoBehaviour
  {
    private const string ScreenshotFolder = "Assets/UI RPG/Screenshots";

    private static CinematicCaptureHelper instance;
    private static bool isApplicationQuitting;

    public static CinematicCaptureHelper Instance => instance;
    public static bool HasInstance => !isApplicationQuitting && instance != null;

    // Cấu hình quay Orbit (có thể chỉnh trực tiếp từ CinematicCaptureWindow)
    public float orbitSpeedDegPerSec = 12f;
    public float orbitDistance = 5.5f;
    public float orbitHeightOffset = 1.8f;
    public float orbitLookHeight = 1.4f;
    public bool orbitPaused = false;
    public int screenshotWidth = 1920;
    public int screenshotHeight = 1080;

    private bool isUiHidden;
    private bool isWorldFrozenOrbit;
    private bool isActorsFrozenOnly;

    private readonly List<Canvas> hiddenCanvases = new List<Canvas>();
    private readonly List<Behaviour> frozenActorBehaviours = new List<Behaviour>();
    private readonly List<NavMeshAgent> frozenAgents = new List<NavMeshAgent>();
    private readonly List<(Animator animator, float prevSpeed)> frozenAnimators = new List<(Animator, float)>();

    private float savedTimeScale = 1f;
    private CursorLockMode savedCursorLockMode = CursorLockMode.None;
    private bool savedCursorVisible = true;
    private Camera savedUiMaskCamera;
    private int savedCameraCullingMask;
    private bool hasSavedCameraCullingMask;
    private ThirdPersonCamera cachedThirdPersonCam;
    private bool wasThirdPersonCamEnabled;
    private PlayerController cachedPlayerController;
    private bool wasPlayerControllerEnabled;

    private Vector3 orbitPivot;
    private float currentOrbitYaw;

    public bool IsUiHidden => isUiHidden;
    public bool IsWorldFrozenOrbit => isWorldFrozenOrbit;
    public bool IsActorsFrozenOnly => isActorsFrozenOnly;
    public string LastSavedScreenshotPath { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
      instance = null;
      isApplicationQuitting = false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoCreateInEditorPlayMode()
    {
      if (isApplicationQuitting || instance != null) return;

      GameObject go = new GameObject("[Editor_CinematicCaptureHelper]");
      go.hideFlags = HideFlags.HideInHierarchy;
      instance = go.AddComponent<CinematicCaptureHelper>();
      DontDestroyOnLoad(go);
    }

    private void Awake()
    {
      if (instance != null && instance != this)
      {
        Destroy(gameObject);
        return;
      }
      instance = this;
    }

    private void OnApplicationQuit()
    {
      isApplicationQuitting = true;
      RestoreAllStates();
    }

    private void OnDestroy()
    {
      if (instance == this)
      {
        RestoreAllStates();
        instance = null;
      }
    }

    private void Update()
    {
      Keyboard kb = Keyboard.current;
      if (kb != null)
      {
        if (kb.f8Key.wasPressedThisFrame) ToggleHideUI();
        if (kb.f9Key.wasPressedThisFrame) ToggleWorldFreezeOrbit();
        if (kb.f7Key.wasPressedThisFrame) ToggleFreezeActorsOnly();
        if (kb.f10Key.wasPressedThisFrame) CaptureCleanScreenshot();

        if (isWorldFrozenOrbit)
        {
          if (kb.spaceKey.wasPressedThisFrame)
          {
            orbitPaused = !orbitPaused;
          }

          float dt = Time.unscaledDeltaTime;
          if (kb.upArrowKey.isPressed) orbitHeightOffset = Mathf.Clamp(orbitHeightOffset + 2.0f * dt, -1f, 12f);
          if (kb.downArrowKey.isPressed) orbitHeightOffset = Mathf.Clamp(orbitHeightOffset - 2.0f * dt, -1f, 12f);
          if (kb.leftArrowKey.isPressed) orbitSpeedDegPerSec = Mathf.Clamp(orbitSpeedDegPerSec - 12f * dt, -60f, 60f);
          if (kb.rightArrowKey.isPressed) orbitSpeedDegPerSec = Mathf.Clamp(orbitSpeedDegPerSec + 12f * dt, -60f, 60f);
        }
      }

      if (isWorldFrozenOrbit)
      {
        Mouse mouse = Mouse.current;
        if (mouse != null)
        {
          float scroll = mouse.scroll.ReadValue().y;
          if (Mathf.Abs(scroll) > 0.01f)
          {
            orbitDistance = Mathf.Clamp(orbitDistance - Mathf.Sign(scroll) * 0.45f, 1.5f, 20f);
          }
        }
      }
    }

    private void LateUpdate()
    {
      if (!isWorldFrozenOrbit) return;

      Camera cam = Camera.main;
      if (cam == null) return;

      if (!orbitPaused)
      {
        // Khi Unity Recorder đang chạy (Time.captureFramerate > 0), Time.unscaledDeltaTime vẫn đo thời gian thực
        // (bao gồm thời gian encode MP4) nên sẽ làm camera quay nhanh hơn và không đều.
        // Dùng bước thời gian cố định 1 / captureFramerate để khớp chính xác tuyệt đối số frame.
        float orbitDt = Time.captureFramerate > 0 ? (1f / Time.captureFramerate) : Time.unscaledDeltaTime;
        currentOrbitYaw += orbitSpeedDegPerSec * orbitDt;
      }

      Quaternion yawRot = Quaternion.Euler(0f, currentOrbitYaw, 0f);
      Vector3 offset = yawRot * new Vector3(0f, orbitHeightOffset, -orbitDistance);
      cam.transform.position = orbitPivot + offset;
      cam.transform.LookAt(orbitPivot + Vector3.up * (orbitLookHeight * 0.1f));
    }

    public void ToggleHideUI()
    {
      if (!isUiHidden)
      {
        hiddenCanvases.Clear();
        Canvas[] allCanvases = FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int i = 0; i < allCanvases.Length; i++)
        {
          Canvas c = allCanvases[i];
          if (c == null || !c.enabled) continue;
          hiddenCanvases.Add(c);
          c.enabled = false;
        }
        isUiHidden = true;

        Camera cam = Camera.main;
        int uiLayer = LayerMask.NameToLayer("UI");
        if (cam != null && uiLayer >= 0)
        {
          savedUiMaskCamera = cam;
          savedCameraCullingMask = cam.cullingMask;
          hasSavedCameraCullingMask = true;
          cam.cullingMask &= ~(1 << uiLayer);
        }

        Debug.Log($"[CinematicCapture] Đã ẩn {hiddenCanvases.Count} UI Canvas + World Space UI (bấm F8 để hiện lại).");
      }
      else
      {
        for (int i = 0; i < hiddenCanvases.Count; i++)
        {
          if (hiddenCanvases[i] != null)
          {
            hiddenCanvases[i].enabled = true;
          }
        }
        hiddenCanvases.Clear();

        if (hasSavedCameraCullingMask && savedUiMaskCamera != null)
        {
          savedUiMaskCamera.cullingMask = savedCameraCullingMask;
        }
        hasSavedCameraCullingMask = false;
        savedUiMaskCamera = null;

        isUiHidden = false;
        Debug.Log("[CinematicCapture] Đã hiện lại toàn bộ UI.");
      }
    }

    public void ToggleWorldFreezeOrbit()
    {
      if (!isWorldFrozenOrbit)
      {
        Camera cam = Camera.main;
        if (cam == null)
        {
          Debug.LogWarning("[CinematicCapture] Không tìm thấy Main Camera trong Scene.");
          return;
        }

        savedTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
        Time.timeScale = 0f;

        savedCursorLockMode = Cursor.lockState;
        savedCursorVisible = Cursor.visible;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        cachedThirdPersonCam = cam.GetComponent<ThirdPersonCamera>();
        if (cachedThirdPersonCam != null)
        {
          wasThirdPersonCamEnabled = cachedThirdPersonCam.enabled;
          cachedThirdPersonCam.enabled = false;
        }

        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj != null)
        {
          cachedPlayerController = playerObj.GetComponent<PlayerController>();
          if (cachedPlayerController != null)
          {
            wasPlayerControllerEnabled = cachedPlayerController.enabled;
            cachedPlayerController.enabled = false;
          }
          orbitPivot = playerObj.transform.position + Vector3.up * orbitLookHeight;
        }
        else
        {
          orbitPivot = cam.transform.position + cam.transform.forward * orbitDistance;
        }

        Vector3 toCam = cam.transform.position - orbitPivot;
        Vector3 flat = new Vector3(toCam.x, 0f, toCam.z);
        if (flat.sqrMagnitude > 0.01f)
        {
          orbitDistance = Mathf.Clamp(flat.magnitude, 2f, 20f);
          orbitHeightOffset = toCam.y;
          currentOrbitYaw = Quaternion.LookRotation(-flat.normalized, Vector3.up).eulerAngles.y;
        }
        else
        {
          currentOrbitYaw = cam.transform.eulerAngles.y;
        }

        orbitPaused = false;
        isWorldFrozenOrbit = true;
        Debug.Log($"[CinematicCapture] ĐÃ ĐÓNG BĂNG & BẬT QUAY CAM 360° ({orbitSpeedDegPerSec:F1}°/s). Cuộn chuột: Zoom | Lên/Xuống: Độ cao | Trái/Phải: Tốc độ | Space: Tạm dừng quay | F9: Thoát.");
      }
      else
      {
        ExitWorldFreezeOrbit();
      }
    }

    private void ExitWorldFreezeOrbit()
    {
      if (!isWorldFrozenOrbit) return;

      Time.timeScale = savedTimeScale;
      Cursor.lockState = savedCursorLockMode;
      Cursor.visible = savedCursorVisible;

      if (cachedThirdPersonCam != null)
      {
        cachedThirdPersonCam.enabled = wasThirdPersonCamEnabled;
      }
      if (cachedPlayerController != null)
      {
        cachedPlayerController.enabled = wasPlayerControllerEnabled;
      }

      isWorldFrozenOrbit = false;
      Debug.Log("[CinematicCapture] Đã tắt Freeze & Quay Cam, trả điều khiển bình thường.");
    }

    public void ToggleFreezeActorsOnly()
    {
      if (!isActorsFrozenOnly)
      {
        frozenActorBehaviours.Clear();
        frozenAgents.Clear();
        frozenAnimators.Clear();

        GameObject playerObj = GameObject.FindWithTag("Player");

        EnemyAIBase[] enemies = FindObjectsByType<EnemyAIBase>(FindObjectsSortMode.None);
        for (int i = 0; i < enemies.Length; i++)
        {
          if (enemies[i] != null && enemies[i].enabled)
          {
            enemies[i].enabled = false;
            frozenActorBehaviours.Add(enemies[i]);
          }
        }

        var iceGolem = FindFirstObjectByType<IceGolemController>();
        if (iceGolem != null && iceGolem.enabled)
        {
          iceGolem.enabled = false;
          frozenActorBehaviours.Add(iceGolem);
        }

        var redIgnis = FindFirstObjectByType<RedIgnisController>();
        if (redIgnis != null && redIgnis.enabled)
        {
          redIgnis.enabled = false;
          frozenActorBehaviours.Add(redIgnis);
        }

        NavMeshAgent[] agents = FindObjectsByType<NavMeshAgent>(FindObjectsSortMode.None);
        for (int i = 0; i < agents.Length; i++)
        {
          if (agents[i] != null && agents[i].isOnNavMesh && !agents[i].isStopped)
          {
            agents[i].isStopped = true;
            frozenAgents.Add(agents[i]);
          }
        }

        Animator[] animators = FindObjectsByType<Animator>(FindObjectsSortMode.None);
        for (int i = 0; i < animators.Length; i++)
        {
          Animator anim = animators[i];
          if (anim == null) continue;
          if (playerObj != null && anim.transform.IsChildOf(playerObj.transform)) continue;
          if (anim.speed > 0f)
          {
            frozenAnimators.Add((anim, anim.speed));
            anim.speed = 0f;
          }
        }

        isActorsFrozenOnly = true;
        Debug.Log("[CinematicCapture] Đã đóng băng toàn bộ Quái & NPC (Player & Camera vẫn điều khiển bình thường). Bấm F7 để mở lại.");
      }
      else
      {
        ExitFreezeActorsOnly();
      }
    }

    private void ExitFreezeActorsOnly()
    {
      if (!isActorsFrozenOnly) return;

      for (int i = 0; i < frozenActorBehaviours.Count; i++)
      {
        if (frozenActorBehaviours[i] != null) frozenActorBehaviours[i].enabled = true;
      }
      for (int i = 0; i < frozenAgents.Count; i++)
      {
        if (frozenAgents[i] != null && frozenAgents[i].isOnNavMesh) frozenAgents[i].isStopped = false;
      }
      for (int i = 0; i < frozenAnimators.Count; i++)
      {
        if (frozenAnimators[i].animator != null) frozenAnimators[i].animator.speed = frozenAnimators[i].prevSpeed;
      }

      frozenActorBehaviours.Clear();
      frozenAgents.Clear();
      frozenAnimators.Clear();
      isActorsFrozenOnly = false;
      Debug.Log("[CinematicCapture] Đã mở lại Quái & NPC.");
    }

    public string CaptureCleanScreenshot()
    {
      Camera cam = Camera.main;
      if (cam == null)
      {
        Debug.LogWarning("[CinematicCapture] Không tìm thấy Main Camera để chụp ảnh.");
        return null;
      }

      if (!Directory.Exists(ScreenshotFolder))
      {
        Directory.CreateDirectory(ScreenshotFolder);
      }

      int w = Mathf.Max(640, screenshotWidth);
      int h = Mathf.Max(360, screenshotHeight);

      RenderTexture rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
      RenderTexture prevTarget = cam.targetTexture;
      RenderTexture prevActive = RenderTexture.active;
      Rect prevRect = cam.rect;
      int prevCullingMask = cam.cullingMask;
      int uiLayer = LayerMask.NameToLayer("UI");

      Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);
      try
      {
        if (uiLayer >= 0)
        {
          cam.cullingMask &= ~(1 << uiLayer);
        }
        cam.rect = new Rect(0f, 0f, 1f, 1f);
        cam.targetTexture = rt;
        cam.Render();

        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();

        string sceneName = SceneManager.GetActiveScene().name;
        string fileName = $"Shot_{sceneName}_{DateTime.Now:yyyyMMdd_HHmmss}.png";
        string fullAssetPath = $"{ScreenshotFolder}/{fileName}";
        File.WriteAllBytes(fullAssetPath, tex.EncodeToPNG());
        AssetDatabase.ImportAsset(fullAssetPath);

        LastSavedScreenshotPath = fullAssetPath;
        Debug.Log($"[CinematicCapture] Đã chụp ảnh Loading Screen sạch không UI ({w}x{h}): {fullAssetPath}");
        return fullAssetPath;
      }
      finally
      {
        cam.cullingMask = prevCullingMask;
        cam.rect = prevRect;
        cam.targetTexture = prevTarget;
        RenderTexture.active = prevActive;
        rt.Release();
        Destroy(rt);
        Destroy(tex);
      }
    }

    private void RestoreAllStates()
    {
      if (isUiHidden) ToggleHideUI();
      if (isWorldFrozenOrbit) ExitWorldFreezeOrbit();
      if (isActorsFrozenOnly) ExitFreezeActorsOnly();
    }
  }
}
#endif
