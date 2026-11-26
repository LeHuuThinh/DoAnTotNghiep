using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using InfiniteLabyrinth.Interaction;
using InfiniteLabyrinth.Inventory;

namespace InfiniteLabyrinth.UI
{
  /// <summary>
  /// Hiển thị icon mũi tên đỏ (MonsterAgro) ở mép màn hình chỉ hướng tới các quái vật đang aggro Player
  /// nhưng đang nằm ngoài khung hình camera (bên trái/phải/trên/dưới hoặc phía sau lưng).
  /// Khi quái nằm trong màn hình thì ẩn mũi tên.
  /// </summary>
  [DisallowMultipleComponent]
  public class EnemyAggroIndicatorUI : MonoBehaviour
  {
    [Header("=== THAM CHIẾU TÀI NGUYÊN ===")]
    [Tooltip("Sprite mũi tên đỏ chỉ hướng quái aggro (UI RPG/Icon/Map/MonsterAgro)")]
    [SerializeField] private Sprite arrowSprite;
    [Tooltip("Container chứa các icon mũi tên (mặc định dùng chính RectTransform của object này)")]
    [SerializeField] private RectTransform containerRect;

    [Header("=== KÍCH THƯỚC & VIỀN MÀN HÌNH ===")]
    [Tooltip("Kích thước cơ bản của icon mũi tên (px theo Reference Resolution 1920x1080)")]
    [SerializeField] private Vector2 arrowSize = new Vector2(46f, 46f);
    [Tooltip("Khoảng đệm tính từ mép vùng hiển thị camera vào trong (px)")]
    [SerializeField] private float edgePadding = 52f;
    [Tooltip("Biên độ viewport coi là đang nằm trong màn hình (0.02 = sát mép 2%)")]
    [Range(0f, 0.15f)]
    [SerializeField] private float onScreenViewportMargin = 0.02f;
    [Tooltip("Độ cao tâm quái để chiếu lên màn hình (m)")]
    [SerializeField] private float targetHeightOffset = 1.15f;

    [Header("=== PHẠM VI & HIỆU ỨNG THEO CỰ LY ===")]
    [Tooltip("Số lượng mũi tên tối đa hiển thị cùng lúc")]
    [SerializeField] private int maxIndicators = 12;
    [Tooltip("Khoảng cách tối đa vẫn hiện chỉ hướng (m)")]
    [SerializeField] private float maxIndicatorDistance = 35f;
    [Tooltip("Cự ly gần nhất để scale/alpha đạt mức tối đa (m)")]
    [SerializeField] private float nearDistance = 3.5f;
    [Tooltip("Cự ly xa nhất để scale/alpha thu nhỏ dần (m)")]
    [SerializeField] private float farDistance = 16f;
    [Tooltip("Cự ly cảnh báo nhấp nháy khi quái ở sát ngoài màn hình / sau lưng (m)")]
    [SerializeField] private float urgentPulseDistance = 6.5f;
    [SerializeField] private float minScale = 0.72f;
    [SerializeField] private float maxScale = 1.05f;
    [Range(0.1f, 1f)]
    [SerializeField] private float minAlpha = 0.7f;
    [Range(0.1f, 1f)]
    [SerializeField] private float maxAlpha = 1.0f;
    [SerializeField] private Color arrowTint = Color.white;

    private readonly List<Image> indicatorPool = new List<Image>();
    private readonly List<EnemyAIBase> fallbackEnemyCache = new List<EnemyAIBase>();

    private Camera cachedMainCamera;
    private Canvas parentCanvas;
    private Transform playerTransform;
    private Health playerHealth;
    private float nextFallbackScanTime = -1f;

    private void Awake()
    {
      if (containerRect == null) containerRect = transform as RectTransform;
      parentCanvas = GetComponentInParent<Canvas>();
      EnsurePoolSize(Mathf.Min(6, maxIndicators));
      HideAllIndicators(0);
    }

    private void OnEnable()
    {
      SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void OnDisable()
    {
      SceneManager.sceneLoaded -= HandleSceneLoaded;
      HideAllIndicators(0);
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
      cachedMainCamera = null;
      playerTransform = null;
      playerHealth = null;
      fallbackEnemyCache.Clear();
      nextFallbackScanTime = -1f;
      HideAllIndicators(0);
    }

    private void LateUpdate()
    {
      if (arrowSprite == null || ShouldHideForBlockingUI())
      {
        HideAllIndicators(0);
        return;
      }

      if (cachedMainCamera == null || !cachedMainCamera.isActiveAndEnabled)
      {
        cachedMainCamera = Camera.main;
        if (cachedMainCamera == null)
        {
          HideAllIndicators(0);
          return;
        }
      }

      if (playerTransform == null)
      {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
          playerTransform = playerObj.transform;
          playerHealth = playerObj.GetComponentInChildren<Health>();
        }
      }

      if (playerTransform == null || (playerHealth != null && playerHealth.IsDead))
      {
        HideAllIndicators(0);
        return;
      }

      if (containerRect == null)
      {
        containerRect = transform as RectTransform;
        if (containerRect == null) return;
      }

      if (parentCanvas == null)
      {
        parentCanvas = GetComponentInParent<Canvas>();
      }

      Rect pixelRect = cachedMainCamera.pixelRect;
      Camera uiCam = (parentCanvas != null && parentCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
        ? parentCanvas.worldCamera
        : null;

      if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(containerRect, new Vector2(pixelRect.xMin, pixelRect.yMin), uiCam, out Vector2 minLocal) ||
          !RectTransformUtility.ScreenPointToLocalPointInRectangle(containerRect, new Vector2(pixelRect.xMax, pixelRect.yMax), uiCam, out Vector2 maxLocal))
      {
        HideAllIndicators(0);
        return;
      }

      Vector2 centerLocal = (minLocal + maxLocal) * 0.5f;
      float halfW = Mathf.Max(10f, (maxLocal.x - minLocal.x) * 0.5f - edgePadding);
      float halfH = Mathf.Max(10f, (maxLocal.y - minLocal.y) * 0.5f - edgePadding);

      IReadOnlyList<EnemyAIBase> enemies = GetTrackedEnemies();
      int usedCount = 0;
      Vector3 playerPos = playerTransform.position;

      for (int i = 0; i < enemies.Count; i++)
      {
        if (usedCount >= maxIndicators) break;

        EnemyAIBase enemy = enemies[i];
        if (enemy == null || !enemy.gameObject.activeInHierarchy || enemy.IsSleeping || !enemy.IsAggro)
        {
          continue;
        }

        float dist = Vector3.Distance(playerPos, enemy.transform.position);
        if (dist > maxIndicatorDistance) continue;

        Vector3 worldTarget = enemy.transform.position + Vector3.up * targetHeightOffset;
        Vector3 camLocal = cachedMainCamera.transform.InverseTransformPoint(worldTarget);
        bool isInFront = camLocal.z > 0.05f;

        Vector2 dir;
        if (isInFront)
        {
          Vector3 vp = cachedMainCamera.WorldToViewportPoint(worldTarget);
          bool isOnScreen = vp.x >= onScreenViewportMargin &&
                            vp.x <= (1f - onScreenViewportMargin) &&
                            vp.y >= onScreenViewportMargin &&
                            vp.y <= (1f - onScreenViewportMargin);
          if (isOnScreen)
          {
            continue;
          }

          dir = new Vector2(vp.x - 0.5f, vp.y - 0.5f);
        }
        else
        {
          dir = new Vector2(camLocal.x, camLocal.y);
        }

        if (dir.sqrMagnitude < 0.0001f)
        {
          dir = Vector2.down;
        }
        else
        {
          dir.Normalize();
        }

        float scaleX = Mathf.Abs(dir.x) > 0.0001f ? halfW / Mathf.Abs(dir.x) : float.MaxValue;
        float scaleY = Mathf.Abs(dir.y) > 0.0001f ? halfH / Mathf.Abs(dir.y) : float.MaxValue;
        float rayScale = Mathf.Min(scaleX, scaleY);
        Vector2 arrowLocalPos = centerLocal + dir * rayScale;

        Image indicator = GetOrCreateIndicator(usedCount);
        usedCount++;

        if (!indicator.gameObject.activeSelf)
        {
          indicator.gameObject.SetActive(true);
        }

        RectTransform rt = indicator.rectTransform;
        rt.anchoredPosition = arrowLocalPos;
        float angleDeg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
        rt.localRotation = Quaternion.Euler(0f, 0f, angleDeg);

        float closeness = 1f - Mathf.Clamp01((dist - nearDistance) / Mathf.Max(0.1f, farDistance - nearDistance));
        float scale = Mathf.Lerp(minScale, maxScale, closeness);
        if (dist <= urgentPulseDistance)
        {
          scale *= 1f + 0.14f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 7f));
        }
        rt.localScale = new Vector3(scale, scale, 1f);

        Color c = arrowTint;
        c.a = arrowTint.a * Mathf.Lerp(minAlpha, maxAlpha, closeness);
        indicator.color = c;
      }

      HideAllIndicators(usedCount);
    }

    private IReadOnlyList<EnemyAIBase> GetTrackedEnemies()
    {
      if (AttackTokenDirector.HasInstance)
      {
        return AttackTokenDirector.Instance.RegisteredEnemies;
      }

      if (Time.unscaledTime >= nextFallbackScanTime)
      {
        fallbackEnemyCache.Clear();
        fallbackEnemyCache.AddRange(FindObjectsByType<EnemyAIBase>(FindObjectsSortMode.None));
        nextFallbackScanTime = Time.unscaledTime + 1.0f;
      }

      return fallbackEnemyCache;
    }

    private bool ShouldHideForBlockingUI()
    {
      if (PauseMenuController.IsPaused) return true;
      if (DialogueUIController.IsOpen) return true;
      if (ShopUIController.IsOpen) return true;
      if (BlacksmithUIController.IsOpen) return true;
      if (InventoryUIController.IsOpen) return true;
      if (VictoryPortalUI.IsOpen) return true;
      if (DungeonMapManager.Instance != null && DungeonMapManager.Instance.IsOpen) return true;
      if (VillageMapManager.Instance != null && VillageMapManager.Instance.IsOpen) return true;
      return false;
    }

    private void EnsurePoolSize(int count)
    {
      for (int i = indicatorPool.Count; i < count; i++)
      {
        CreateIndicatorInstance(i);
      }
    }

    private Image GetOrCreateIndicator(int index)
    {
      if (index < indicatorPool.Count && indicatorPool[index] != null)
      {
        return indicatorPool[index];
      }

      while (indicatorPool.Count <= index)
      {
        CreateIndicatorInstance(indicatorPool.Count);
      }
      return indicatorPool[index];
    }

    private Image CreateIndicatorInstance(int index)
    {
      GameObject go = new GameObject($"AggroArrow_{index}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
      go.layer = gameObject.layer;

      RectTransform rt = go.GetComponent<RectTransform>();
      rt.SetParent(containerRect, false);
      rt.anchorMin = new Vector2(0.5f, 0.5f);
      rt.anchorMax = new Vector2(0.5f, 0.5f);
      rt.pivot = new Vector2(0.5f, 0.5f);
      rt.sizeDelta = arrowSize;

      Image img = go.GetComponent<Image>();
      img.sprite = arrowSprite;
      img.preserveAspect = true;
      img.raycastTarget = false;
      img.color = arrowTint;

      go.SetActive(false);
      indicatorPool.Add(img);
      return img;
    }

    private void HideAllIndicators(int startIndex)
    {
      for (int i = startIndex; i < indicatorPool.Count; i++)
      {
        if (indicatorPool[i] != null && indicatorPool[i].gameObject.activeSelf)
        {
          indicatorPool[i].gameObject.SetActive(false);
        }
      }
    }
  }
}
