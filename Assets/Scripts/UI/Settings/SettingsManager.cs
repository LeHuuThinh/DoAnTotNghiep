using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace InfiniteLabyrinth.UI
{
  /// <summary>
  /// Quản lý toàn bộ thiết lập hệ thống trò chơi (Graphics, Audio, Display, Controls).
  /// Singleton DontDestroyOnLoad, lưu trữ cấu hình qua PlayerPrefs JSON, tự động áp dụng khi chuyển Scene.
  /// </summary>
  public class SettingsManager : MonoBehaviour
  {
    private static SettingsManager instance;
    private static bool isApplicationQuitting = false;

    public static SettingsManager Instance
    {
      get
      {
        if (isApplicationQuitting) return null;
        if (instance == null)
        {
          EnsureInstance();
        }
        return instance;
      }
    }

    public static bool HasInstance
    {
      get
      {
        if (isApplicationQuitting) return false;
        return Instance != null;
      }
    }

    private const string SETTINGS_PREF_KEY = "InfiniteLabyrinth_Settings_v1";

    [Header("=== CURRENT SETTINGS DATA ===")]
    [SerializeField] private SettingsData currentData = new SettingsData();

    public SettingsData CurrentData => currentData;

    // Events thông báo khi có thay đổi thiết lập
    public event Action OnSettingsChanged;
    public event Action<float> OnMasterVolumeChanged;
    public event Action<float> OnMusicVolumeChanged;
    public event Action<float> OnSfxVolumeChanged;
    public event Action<float> OnVoiceVolumeChanged;
    public event Action<float> OnUiVolumeChanged;
    public event Action<float> OnBrightnessChanged;
    public event Action<bool> OnScreenShakeToggled;
    public event Action<bool> OnDamageNumbersToggled;
    public event Action<int> OnLanguageChanged;

    // Fast-access properties cho các hệ thống Gameplay
    public bool ScreenShakeEnabled => currentData.screenShake;
    public bool DamageNumbersEnabled => currentData.damageNumbers;
    public float MouseSensitivity => currentData.mouseSensitivity;
    public bool MouseInvertY => currentData.mouseInvertY;
    public float MasterVolume => currentData.masterVolume;
    public float MusicVolume => currentData.musicVolume;
    public float SfxVolume => currentData.sfxVolume;
    public float VoiceVolume => currentData.voiceVolume;
    public float UiVolume => currentData.uiVolume;
    public float Brightness => currentData.brightness;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    public static void InitializeBeforeSceneLoad()
    {
      EnsureInstance();
    }

    public static void EnsureInstance()
    {
      if (isApplicationQuitting) return;
      if (instance != null) return;

      instance = FindAnyObjectByType<SettingsManager>();
      if (instance != null)
      {
        if (Application.isPlaying) DontDestroyOnLoad(instance.gameObject);
        return;
      }

      GameObject go = new GameObject("[SettingsManager]");
      instance = go.AddComponent<SettingsManager>();
      if (Application.isPlaying) DontDestroyOnLoad(go);
    }

    private void Awake()
    {
      if (instance != null && instance != this)
      {
        Destroy(gameObject);
        return;
      }

      instance = this;
      if (Application.isPlaying) DontDestroyOnLoad(gameObject);

      LoadSettings();
      ApplyAllSettings();

      SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
      SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnApplicationQuit()
    {
      isApplicationQuitting = true;
#if UNITY_EDITOR
      // Khôi phục giá trị mặc định cho URP Asset trong Editor để không làm bẩn file git asset
      UniversalRenderPipelineAsset urp = GetActiveUrpAsset();
      if (urp != null)
      {
        urp.renderScale = 1.0f;
        urp.shadowDistance = 50.0f;
        urp.shadowCascadeCount = 2;
      }
#endif
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
      // Tự động áp dụng lại đồ họa, độ sáng và camera cho scene mới nạp
      ApplyGraphics();
      ApplyBrightness();
      ApplyControls();

      // Đảm bảo chạy lại sau 1 frame để ghi đè các cấu hình mặc định nếu Start() của scene nạp muộn
      if (gameObject.activeInHierarchy)
      {
        StopCoroutine("ApplySceneLoadedNextFrameRoutine");
        StartCoroutine(ApplySceneLoadedNextFrameRoutine());
      }
    }

    private IEnumerator ApplySceneLoadedNextFrameRoutine()
    {
      yield return null;
      ApplyGraphics();
      ApplyBrightness();
    }

    /// <summary>
    /// Nạp cấu hình đã lưu từ PlayerPrefs. Nếu chưa có, giữ nguyên giá trị mặc định.
    /// </summary>
    public void LoadSettings()
    {
      if (PlayerPrefs.HasKey(SETTINGS_PREF_KEY))
      {
        try
        {
          string json = PlayerPrefs.GetString(SETTINGS_PREF_KEY);
          currentData = JsonUtility.FromJson<SettingsData>(json);
          if (currentData == null) currentData = new SettingsData();
        }
        catch (Exception ex)
        {
          Debug.LogWarning($"[SettingsManager] Lỗi nạp Settings JSON: {ex.Message}. Khôi phục mặc định.");
          currentData = new SettingsData();
        }
      }
      else
      {
        currentData = new SettingsData();
      }
    }

    /// <summary>
    /// Lưu cấu hình hiện tại vào PlayerPrefs.
    /// </summary>
    public void SaveSettings()
    {
      try
      {
        string json = JsonUtility.ToJson(currentData, true);
        PlayerPrefs.SetString(SETTINGS_PREF_KEY, json);
        PlayerPrefs.Save();
        OnSettingsChanged?.Invoke();
      }
      catch (Exception ex)
      {
        Debug.LogError($"[SettingsManager] Không thể lưu Settings: {ex.Message}");
      }
    }

    /// <summary>
    /// Khôi phục toàn bộ cài đặt về mặc định của nhà phát triển.
    /// </summary>
    public void ResetToDefaults()
    {
      currentData = new SettingsData();
      SaveSettings();
      ApplyAllSettings();
    }

    /// <summary>
    /// Áp dụng toàn bộ thiết lập vào engine.
    /// </summary>
    public void ApplyAllSettings()
    {
      ApplyGraphics();
      ApplyAudio();
      ApplyDisplay();
      ApplyControls();
      OnSettingsChanged?.Invoke();
    }

    public void ApplyGraphics()
    {
      UniversalRenderPipelineAsset urpAsset = GetActiveUrpAsset();

      // 1. Game Quality (Low, Medium, High, Ultra)
      ApplyGameQuality(urpAsset);

      // 2. Shadows (Off, Low, High)
      ApplyShadowQuality(urpAsset);

      // 3. Post-Processing & Volumes (OPT-D4: Tắt hoàn toàn ở Low để giải phóng GPU)
      ApplyPostProcessingQuality(currentData.qualityLevel);

      // 4. Anti-Aliasing (Off, FXAA, SMAA) (OPT-D4: Tự động tắt ở Low)
      ApplyAntiAliasing();

      // 4. FPS Limit
      int targetFps = 60;
      switch (currentData.fpsLimitIndex)
      {
        case 0: targetFps = 30; break;
        case 1: targetFps = 60; break;
        case 2: targetFps = 120; break;
        case 3: targetFps = 144; break;
        case 4: targetFps = -1; break; // Unlimited
        default: targetFps = 60; break;
      }
      Application.targetFrameRate = targetFps;

      // 5. V-Sync (Lưu ý: vSync > 0 sẽ ghi đè targetFrameRate)
      QualitySettings.vSyncCount = currentData.vSync ? 1 : 0;
    }

    /// <summary>
    /// Lấy UniversalRenderPipelineAsset đang hoạt động (GraphicsSettings hoặc QualitySettings).
    /// </summary>
    public UniversalRenderPipelineAsset GetActiveUrpAsset()
    {
      if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
        return urp;
      if (QualitySettings.renderPipeline is UniversalRenderPipelineAsset qUrp)
        return qUrp;
      if (GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset dUrp)
        return dUrp;
      return null;
    }

    /// <summary>
    /// Áp dụng mức chất lượng tổng thể: Render Scale, LOD Bias, Texture Quality và Anisotropic Filtering.
    /// </summary>
    private void ApplyGameQuality(UniversalRenderPipelineAsset urpAsset)
    {
      int q = Mathf.Clamp(currentData.qualityLevel, 0, 3);

      // 1.1 Render Scale: Tác động trực quan và hiệu năng FPS mạnh mẽ nhất (OPT-D5)
      if (urpAsset != null)
      {
        bool isMobile = Application.isMobilePlatform;
        switch (q)
        {
          case 0:
            // Low: Mobile hạ xuống 0.60 (tiết kiệm ~40% pixel fillrate màn FHD+ 2400x1080), PC để 0.70
            urpAsset.renderScale = isMobile ? 0.60f : 0.70f;
            break;
          case 1:
            // Medium: Mobile 0.75, PC 0.85
            urpAsset.renderScale = isMobile ? 0.75f : 0.85f;
            break;
          case 2:
            // High: Mobile 0.85, PC 1.0
            urpAsset.renderScale = isMobile ? 0.85f : 1.0f;
            break;
          case 3:
            // Ultra: 100% Native resolution
            urpAsset.renderScale = 1.0f;
            break;
          default:
            urpAsset.renderScale = 1.0f;
            break;
        }
      }

      // 1.2 LOD Bias: Cự ly chuyển đổi chi tiết mô hình
      switch (q)
      {
        case 0: QualitySettings.lodBias = 0.7f; break;
        case 1: QualitySettings.lodBias = 1.0f; break;
        case 2: QualitySettings.lodBias = 1.5f; break;
        case 3: QualitySettings.lodBias = 2.0f; break;
        default: QualitySettings.lodBias = 1.5f; break;
      }

      // 1.3 Texture Quality: Giảm 1 nửa độ phân giải texture ở mức Low để tiết kiệm VRAM
      QualitySettings.globalTextureMipmapLimit = (q == 0) ? 1 : 0;

      // 1.4 Anisotropic Filtering
      switch (q)
      {
        case 0: QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable; break;
        case 1: QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable; break;
        case 2:
        case 3: QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable; break;
      }

      // 1.5 Đồng bộ QualityLevel nếu nền tảng hỗ trợ nhiều profile
      int maxPlatformLevels = QualitySettings.names.Length;
      if (maxPlatformLevels > 1)
      {
        int safeIndex = Mathf.Clamp(q, 0, maxPlatformLevels - 1);
        if (safeIndex != QualitySettings.GetQualityLevel())
        {
          QualitySettings.SetQualityLevel(safeIndex, false);
        }
      }

      // 1.6 Đồng bộ mức chất lượng đồ họa xuống các bộ tối ưu hóa cự ly hầm ngục (OPT-D1 & OPT-D2)
      ApplyDungeonOptimizersQuality(q);

      // 1.7 Đồng bộ mức chất lượng đồ họa cho LandScene (OPT-L1: Terrain & OPT-L2: Dân làng NPC)
      ApplyTerrainQuality(q);
      ApplyNpcQuality(q);
    }

    /// <summary>
    /// Đồng bộ mức chất lượng đồ họa xuống các bộ tối ưu hóa cự ly hầm ngục (OPT-D1: DungeonEnemyOptimizer & OPT-D2: DungeonLightOptimizer).
    /// </summary>
    private void ApplyDungeonOptimizersQuality(int q)
    {
      // 1. Tối ưu hóa tầm hoạt động quái vật (OPT-D1)
      DungeonEnemyOptimizer enemyOpt = DungeonEnemyOptimizer.Instance != null
        ? DungeonEnemyOptimizer.Instance
        : FindAnyObjectByType<DungeonEnemyOptimizer>();
      if (enemyOpt != null)
      {
        enemyOpt.ApplyQualitySettings(q);
      }

      // 2. Tối ưu hóa tầm ánh sáng đuốc & hạt (OPT-D2)
      DungeonLightOptimizer lightOpt = FindAnyObjectByType<DungeonLightOptimizer>();
      if (lightOpt != null)
      {
        lightOpt.ApplyQualitySettings(q);
      }
    }

    /// <summary>
    /// Tối ưu hóa cự ly hiển thị chi tiết địa hình (Terrain Details, Grass, Trees) theo mức đồ họa (OPT-L1).
    /// Giảm tải mạnh mẽ cho GPU khi ở LandScene (Làng Haven).
    /// </summary>
    private void ApplyTerrainQuality(int q)
    {
      Terrain terrain = Terrain.activeTerrain;
      if (terrain == null) return;

      bool isMobile = Application.isMobilePlatform;
      switch (q)
      {
        case 0: // Low (Mobile / Máy yếu)
          terrain.drawInstanced = true;
          terrain.detailObjectDistance = isMobile ? 25f : 35f; // Cỏ và hoa nhỏ chỉ vẽ trong 25m
          terrain.detailObjectDensity = isMobile ? 0.5f : 0.7f;
          terrain.treeDistance = isMobile ? 120f : 160f;
          terrain.treeBillboardDistance = isMobile ? 50f : 75f;
          terrain.heightmapPixelError = isMobile ? 15f : 12f;
          break;
        case 1: // Medium
          terrain.drawInstanced = true;
          terrain.detailObjectDistance = isMobile ? 45f : 60f;
          terrain.detailObjectDensity = 0.8f;
          terrain.treeDistance = isMobile ? 160f : 200f;
          terrain.treeBillboardDistance = isMobile ? 70f : 100f;
          terrain.heightmapPixelError = 10f;
          break;
        case 2: // High
        case 3: // Ultra
          terrain.drawInstanced = true;
          terrain.detailObjectDistance = 80f;
          terrain.detailObjectDensity = 1.0f;
          terrain.treeDistance = 200f;
          terrain.treeBillboardDistance = 120f;
          terrain.heightmapPixelError = 10f;
          break;
      }
    }

    /// <summary>
    /// Đồng bộ cự ly ngủ đông của NPC Làng Haven theo mức đồ họa (OPT-L2).
    /// </summary>
    private void ApplyNpcQuality(int q)
    {
      NpcPatrol[] npcs = FindObjectsByType<NpcPatrol>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
      for (int i = 0; i < npcs.Length; i++)
      {
        if (npcs[i] != null)
        {
          npcs[i].ApplyQualitySettings(q);
        }
      }
    }

    /// <summary>
    /// Áp dụng thiết lập bóng đổ: Camera renderShadows, URP shadowDistance, Directional Light và Dungeon Optimizer.
    /// </summary>
    private void ApplyShadowQuality(UniversalRenderPipelineAsset urpAsset)
    {
      int s = Mathf.Clamp(currentData.shadowQuality, 0, 2);
      bool shadowsEnabled = (s > 0);

      // 2.1 Cấu hình ShadowDistance và ShadowCascades trên URP Asset (OPT-M1)
      if (urpAsset != null)
      {
        bool isMobile = Application.isMobilePlatform;
        switch (s)
        {
          case 0:
            urpAsset.shadowDistance = 0f;
            urpAsset.shadowCascadeCount = 1;
            break; // Tắt hoàn toàn shadow pass -> FPS tăng vọt
          case 1:
            urpAsset.shadowDistance = isMobile ? 18f : 25f; // Bóng cự ly gần
            urpAsset.shadowCascadeCount = 1; // 1 cascade giúp giảm 50% shadow map pass trên mobile
            break;
          case 2:
            urpAsset.shadowDistance = isMobile ? 35f : 50f; // Bóng cự ly xa
            urpAsset.shadowCascadeCount = (isMobile || currentData.qualityLevel <= 1) ? 1 : 2;
            break;
          default:
            urpAsset.shadowDistance = 50f;
            urpAsset.shadowCascadeCount = 2;
            break;
        }
      }

      // 2.2 Cấu hình trên Cameras trong Scene
      ApplyCameraShadows(Camera.main, shadowsEnabled);
      foreach (Camera cam in Camera.allCameras)
      {
        if (cam != null && cam != Camera.main)
        {
          ApplyCameraShadows(cam, shadowsEnabled);
        }
      }

      // 2.3 Cấu hình Directional Light chính (Sun / Môi trường)
      Light sun = RenderSettings.sun;
      if (sun == null)
      {
        Light[] allLights = FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (Light l in allLights)
        {
          if (l.type == LightType.Directional && l.enabled)
          {
            sun = l;
            break;
          }
        }
      }
      if (sun != null)
      {
        switch (s)
        {
          case 0: sun.shadows = LightShadows.None; break;
          case 1: sun.shadows = LightShadows.Hard; break;
          case 2: sun.shadows = LightShadows.Soft; break;
        }
      }

      // 2.4 Tích hợp với DungeonLightOptimizer nếu đang ở trong DungeonScene
      DungeonLightOptimizer dungeonOpt = FindAnyObjectByType<DungeonLightOptimizer>();
      if (dungeonOpt != null)
      {
        int q = Mathf.Clamp(currentData.qualityLevel, 0, 3);
        switch (s)
        {
          case 0:
            dungeonOpt.enableShadowCulling = false;
            dungeonOpt.enableStaticPropsShadowCulling = false;
            dungeonOpt.maxActiveShadowLights = 0;
            break;
          case 1:
            dungeonOpt.enableShadowCulling = true;
            dungeonOpt.enableStaticPropsShadowCulling = true;
            // Ở Low (q == 0) chỉ cho phép tối đa 1 shadow light, thu hẹp cự ly
            dungeonOpt.maxActiveShadowLights = (q == 0) ? 1 : 2;
            dungeonOpt.maxShadowDistance = (q == 0) ? 15f : 22f;
            dungeonOpt.maxPropShadowDistance = (q == 0) ? 18f : 24f;
            break;
          case 2:
            dungeonOpt.enableShadowCulling = true;
            dungeonOpt.enableStaticPropsShadowCulling = true;
            dungeonOpt.maxActiveShadowLights = (q == 0) ? 1 : (q == 1 ? 2 : 4);
            dungeonOpt.maxShadowDistance = (q == 0) ? 18f : 36f;
            dungeonOpt.maxPropShadowDistance = (q == 0) ? 20f : 38f;
            break;
        }
        dungeonOpt.UpdateLightsImmediate(true);
      }
    }

    private void ApplyCameraShadows(Camera cam, bool enabled)
    {
      if (cam == null || cam.gameObject.name == "CharacterPreviewCamera") return;
      var camData = cam.GetUniversalAdditionalCameraData();
      if (camData != null)
      {
        camData.renderShadows = enabled;
      }
    }

    /// <summary>
    /// Áp dụng cấu hình Post-Processing và Volume theo mức chất lượng đồ họa (OPT-D4).
    /// Ở mức Low (q == 0), tắt hoàn toàn Post-Processing pass trên Camera và tắt các Volume hiệu ứng
    /// để loại bỏ triệt để các pass Blit/UberPost tốn kém trên GPU di động.
    /// </summary>
    private void ApplyPostProcessingQuality(int qualityLevel)
    {
      int q = Mathf.Clamp(qualityLevel, 0, 3);
      bool enablePostProcessing = (q > 0);

      // 1. Điều khiển renderPostProcessing trên Camera URP
      ApplyCameraPostProcessing(Camera.main, enablePostProcessing);
      foreach (Camera cam in Camera.allCameras)
      {
        if (cam != null && cam != Camera.main)
        {
          ApplyCameraPostProcessing(cam, enablePostProcessing);
        }
      }

      // 2. Điều khiển bật/tắt các Volume hiệu ứng trong Scene
      Volume[] volumes = FindObjectsByType<Volume>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
      foreach (var vol in volumes)
      {
        if (vol == null) continue;
        vol.enabled = enablePostProcessing;
      }
    }

    private void ApplyCameraPostProcessing(Camera cam, bool enabled)
    {
      if (cam == null || cam.gameObject.name == "CharacterPreviewCamera") return;
      var camData = cam.GetUniversalAdditionalCameraData();
      if (camData != null)
      {
        camData.renderPostProcessing = enabled;
      }
    }

    /// <summary>
    /// Áp dụng khử răng cưa hậu kỳ (Post-Processing Anti-Aliasing: Off, FXAA, SMAA) trên Camera URP.
    /// Ở mức Low (q == 0), tự động ép tắt AA (AntialiasingMode.None) để tiết kiệm GPU (OPT-D4).
    /// </summary>
    private void ApplyAntiAliasing()
    {
      int q = Mathf.Clamp(currentData.qualityLevel, 0, 3);
      int aa = (q == 0) ? 0 : Mathf.Clamp(currentData.antiAliasing, 0, 2);

      ApplyCameraAA(Camera.main, aa);
      foreach (Camera cam in Camera.allCameras)
      {
        if (cam != null && cam != Camera.main)
        {
          ApplyCameraAA(cam, aa);
        }
      }
    }

    private void ApplyCameraAA(Camera cam, int aaMode)
    {
      if (cam == null || cam.gameObject.name == "CharacterPreviewCamera") return;
      var camData = cam.GetUniversalAdditionalCameraData();
      if (camData == null) return;

      switch (aaMode)
      {
        case 0: // Off
          camData.antialiasing = AntialiasingMode.None;
          break;
        case 1: // FXAA
          camData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
          break;
        case 2: // SMAA
          camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
          camData.antialiasingQuality = AntialiasingQuality.High;
          break;
        default:
          camData.antialiasing = AntialiasingMode.None;
          break;
      }
    }

    public void ApplyAudio()
    {
      // Master Volume điều khiển AudioListener toàn cục
      AudioListener.volume = Mathf.Clamp01(currentData.masterVolume);

      // Cập nhật ma trận âm lượng calibrated trong AudioManager nếu có
      if (AudioManager.HasInstance)
      {
        AudioManager.Instance.ApplySettingsVolumes(
          currentData.masterVolume,
          currentData.musicVolume,
          currentData.voiceVolume,
          currentData.sfxVolume,
          currentData.uiVolume
        );
      }

      OnMasterVolumeChanged?.Invoke(currentData.masterVolume);
      OnMusicVolumeChanged?.Invoke(currentData.musicVolume);
      OnSfxVolumeChanged?.Invoke(currentData.sfxVolume);
      OnVoiceVolumeChanged?.Invoke(currentData.voiceVolume);
      OnUiVolumeChanged?.Invoke(currentData.uiVolume);
    }

    /// <summary>
    /// Khôi phục dữ liệu cấu hình từ một bản sao snapshot (khi người chơi hủy / thoát mà không Apply).
    /// </summary>
    public void RestoreData(SettingsData snapshot)
    {
      if (snapshot != null)
      {
        currentData = snapshot.Clone();
        ApplyAllSettings();
      }
    }

    public void ApplyDisplay()
    {
      // 1. Resolution & Display Mode
      ParseAndApplyResolution(currentData.resolutionString, currentData.displayMode);

      // 2. Brightness
      ApplyBrightness();

      // 3. Toggles
      OnScreenShakeToggled?.Invoke(currentData.screenShake);
      OnDamageNumbersToggled?.Invoke(currentData.damageNumbers);

      // 4. Language
      OnLanguageChanged?.Invoke(currentData.language);
    }

    public void ApplyBrightness()
    {
      float b = Mathf.Clamp(currentData.brightness, 0f, 2f);
      OnBrightnessChanged?.Invoke(b);

      string activeScene = SceneManager.GetActiveScene().name;
      if (!string.IsNullOrEmpty(activeScene) && activeScene.Contains("Dungeon"))
      {
        // DungeonScene: Điều khiển trực tiếp màu Ambient Color trong Environment Lighting
        // Baseline mặc định b = 1.0f tương ứng với RGB(0.23, 0.23, 0.23)
        // b = 0.0f -> RGB(0.05, 0.05, 0.05) (tối huyền bí)
        // b = 2.0f -> RGB(0.46, 0.46, 0.46) (sáng rõ các ngóc ngách và lối đi)
        float gray = b <= 1.0f ? Mathf.Lerp(0.05f, 0.23f, b) : Mathf.Lerp(0.23f, 0.46f, b - 1.0f);
        Color dungeonAmbient = new Color(gray, gray, gray, 1.0f);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = dungeonAmbient;
        RenderSettings.ambientSkyColor = dungeonAmbient;
      }
      else
      {
        // LandScene / MainMenuScene: Giữ nguyên màu sắc môi trường tự nhiên ban ngày.
        // Hỗ trợ nếu Scene có ColorAdjustments (postExposure)
        Volume[] volumes = FindObjectsByType<Volume>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (var vol in volumes)
        {
          if (vol != null && vol.profile != null)
          {
            if (vol.profile.TryGet<ColorAdjustments>(out var colorAdjustments))
            {
              float exposureOffset = (b - 1.0f) * 1.5f;
              colorAdjustments.postExposure.Override(exposureOffset);
            }
          }
        }
      }
    }

    public void ApplyControls()
    {
      // ThirdPersonCamera sẽ tự đọc MouseSensitivity và MouseInvertY từ SettingsManager
    }

    private void ParseAndApplyResolution(string resString, int displayModeIndex)
    {
      FullScreenMode mode = FullScreenMode.ExclusiveFullScreen;
      switch (displayModeIndex)
      {
        case 0: mode = FullScreenMode.ExclusiveFullScreen; break;
        case 1: mode = FullScreenMode.Windowed; break;
        case 2: mode = FullScreenMode.FullScreenWindow; break;
      }

      int width = Screen.width;
      int height = Screen.height;

      if (!string.IsNullOrEmpty(resString))
      {
        // Làm sạch chuỗi, ví dụ: "'1280 x 720 '" -> "1280 x 720"
        string clean = resString.Replace("'", "").Trim();
        string[] parts = clean.Split('x');
        if (parts.Length == 2)
        {
          if (int.TryParse(parts[0].Trim(), out int w) && int.TryParse(parts[1].Trim(), out int h))
          {
            width = w;
            height = h;
          }
        }
      }

      if (width > 0 && height > 0)
      {
        Screen.SetResolution(width, height, mode);
      }
    }
  }
}
