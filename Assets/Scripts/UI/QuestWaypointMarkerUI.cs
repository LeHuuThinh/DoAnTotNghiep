using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using InfiniteLabyrinth.Interaction;
using InfiniteLabyrinth.Inventory;
using InfiniteLabyrinth.Quest;

namespace InfiniteLabyrinth.UI
{
  /// <summary>
  /// Đánh dấu vị trí mục tiêu của nhiệm vụ đang theo dõi (Tracked Quest) trên HUD bằng icon SliderHandle kèm khoảng cách (m):
  /// - Nhiệm vụ chưa xong liên quan tới Dungeon (KillEnemy, CollectItem, ClearFloor, ReachFloor) -> chỉ tới Portal vào Dungeon.
  /// - Nhiệm vụ đã hoàn thành (ReadyToTurnIn) -> chỉ tới NPC nhận trả nhiệm vụ (hoặc Portal về Làng nếu đang trong Dungeon).
  /// - Nhiệm vụ nhặt vũ khí / tới khu vực (EquipItem, ReachLocation) -> chỉ tới vật phẩm rơi hoặc Trigger khu vực tương ứng.
  /// </summary>
  public class QuestWaypointMarkerUI : MonoBehaviour
  {
    [Header("=== THAM CHIẾU UI ===")]
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private RectTransform markerRect;
    [SerializeField] private RectTransform iconRect;
    [SerializeField] private Image markerIcon;
    [SerializeField] private TextMeshProUGUI distanceText;

    [Header("=== HIỂN THỊ & ĐỊNH VỊ ===")]
    [Tooltip("Độ cao cộng thêm khi gắn phía trên NPC trả nhiệm vụ")]
    [SerializeField] private float npcHeightOffset = 3.15f;
    [Tooltip("Độ cao cộng thêm khi gắn trên Portal")]
    [SerializeField] private float portalHeightOffset = 2.8f;
    [Tooltip("Độ cao cộng thêm khi gắn trên vùng ReachLocation")]
    [SerializeField] private float locationHeightOffset = 1.8f;
    [Tooltip("Độ cao cộng thêm khi gắn trên vật phẩm nhặt ngoài thế giới")]
    [SerializeField] private float pickupHeightOffset = 0.9f;
    [Tooltip("Khoảng đệm mép màn hình (pixel) khi mục tiêu nằm ngoài khung hình")]
    [SerializeField] private float screenEdgePadding = 52f;
    [Tooltip("Alpha khi mục tiêu nằm ngoài khung hình")]
    [SerializeField] private float offscreenAlpha = 0.8f;

    [Header("=== NHẤP NHÔ ICON ===")]
    [SerializeField] private float bobAmplitude = 4f;
    [SerializeField] private float bobSpeed = 3f;

    private Camera cachedMainCamera;
    private Canvas parentCanvas;
    private RectTransform parentRect;
    private Transform playerTransform;

    private readonly List<QuestGiverInteractable> cachedNpcGivers = new List<QuestGiverInteractable>();
    private readonly List<QuestLocationTrigger> cachedLocationTriggers = new List<QuestLocationTrigger>();
    private readonly List<PortalController> cachedPortals = new List<PortalController>();

    private Vector2 baseIconAnchoredPos;
    private bool hasCachedBaseIconPos = false;
    private float nextCacheRefreshTime = -1f;
    private int lastDisplayedMeters = -1;
    private bool isSubscribed = false;

    private void Awake()
    {
      AutoFindReferences();
      CacheIconBasePos();
      SetMarkerVisible(false, 0f);
    }

    private void OnEnable()
    {
      SceneManager.sceneLoaded += HandleSceneLoaded;
      SubscribeQuestEvents();
      RefreshSceneCaches();
    }

    private void Start()
    {
      SubscribeQuestEvents();
      RefreshSceneCaches();
    }

    private void OnDisable()
    {
      SceneManager.sceneLoaded -= HandleSceneLoaded;
      UnsubscribeQuestEvents();
    }

    [ContextMenu("Auto Find References")]
    public void AutoFindReferences()
    {
      if (canvasGroup == null)
      {
        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();
      }

      canvasGroup.interactable = false;
      canvasGroup.blocksRaycasts = false;

      if (markerRect == null) markerRect = transform as RectTransform;

      if (markerIcon == null)
      {
        Transform iconTr = transform.Find("MarkerIcon");
        if (iconTr != null) markerIcon = iconTr.GetComponent<Image>();
      }
      if (iconRect == null && markerIcon != null)
      {
        iconRect = markerIcon.rectTransform;
      }

      if (distanceText == null)
      {
        Transform distTr = transform.Find("DistanceText");
        if (distTr != null) distanceText = distTr.GetComponent<TextMeshProUGUI>();
      }

      if (markerIcon != null) markerIcon.raycastTarget = false;
      if (distanceText != null) distanceText.raycastTarget = false;

      parentCanvas = GetComponentInParent<Canvas>();
      parentRect = transform.parent as RectTransform;
    }

    private void CacheIconBasePos()
    {
      if (iconRect != null && !hasCachedBaseIconPos)
      {
        baseIconAnchoredPos = iconRect.anchoredPosition;
        hasCachedBaseIconPos = true;
      }
    }

    private void SubscribeQuestEvents()
    {
      if (isSubscribed || !QuestManager.HasInstance) return;
      var qm = QuestManager.Instance;
      qm.OnQuestListChanged += HandleQuestDataChanged;
      qm.OnTrackedQuestChanged += HandleTrackedQuestChanged;
      isSubscribed = true;
    }

    private void UnsubscribeQuestEvents()
    {
      if (!isSubscribed) return;
      if (QuestManager.HasInstance)
      {
        var qm = QuestManager.Instance;
        qm.OnQuestListChanged -= HandleQuestDataChanged;
        qm.OnTrackedQuestChanged -= HandleTrackedQuestChanged;
      }
      isSubscribed = false;
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
      cachedMainCamera = null;
      playerTransform = null;
      RefreshSceneCaches();
    }

    private void HandleQuestDataChanged()
    {
      nextCacheRefreshTime = 0f;
    }

    private void HandleTrackedQuestChanged(QuestData quest)
    {
      lastDisplayedMeters = -1;
      nextCacheRefreshTime = 0f;
    }

    private void RefreshSceneCaches()
    {
      cachedNpcGivers.Clear();
      cachedNpcGivers.AddRange(FindObjectsByType<QuestGiverInteractable>(FindObjectsSortMode.None));

      cachedLocationTriggers.Clear();
      cachedLocationTriggers.AddRange(FindObjectsByType<QuestLocationTrigger>(FindObjectsSortMode.None));

      cachedPortals.Clear();
      cachedPortals.AddRange(FindObjectsByType<PortalController>(FindObjectsSortMode.None));

      nextCacheRefreshTime = Time.unscaledTime + 0.75f;
    }

    private void LateUpdate()
    {
      if (!isSubscribed) SubscribeQuestEvents();

      if (ShouldHideForBlockingUI() || !QuestManager.HasInstance)
      {
        SetMarkerVisible(false, 0f);
        return;
      }

      if (cachedMainCamera == null || !cachedMainCamera.isActiveAndEnabled)
      {
        cachedMainCamera = Camera.main;
        if (cachedMainCamera == null)
        {
          SetMarkerVisible(false, 0f);
          return;
        }
      }

      if (playerTransform == null)
      {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null) playerTransform = playerObj.transform;
        if (playerTransform == null)
        {
          SetMarkerVisible(false, 0f);
          return;
        }
      }

      if (parentRect == null)
      {
        parentRect = transform.parent as RectTransform;
        parentCanvas = GetComponentInParent<Canvas>();
        if (parentRect == null) return;
      }

      if (Time.unscaledTime >= nextCacheRefreshTime)
      {
        RefreshSceneCaches();
      }

      QuestRuntimeState state = QuestManager.Instance.GetTrackedQuestState();
      if (state == null || state.quest == null)
      {
        SetMarkerVisible(false, 0f);
        return;
      }

      if (!TryResolveObjectiveWorldPosition(state, out Vector3 rawTargetPos, out Vector3 markerWorldPos))
      {
        SetMarkerVisible(false, 0f);
        return;
      }

      UpdateDistanceDisplay(rawTargetPos);
      UpdateScreenPosition(markerWorldPos);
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

    private bool TryResolveObjectiveWorldPosition(QuestRuntimeState state, out Vector3 rawWorldPos, out Vector3 markerWorldPos)
    {
      rawWorldPos = Vector3.zero;
      markerWorldPos = Vector3.zero;

      QuestData quest = state.quest;

      // 1. Nhiệm vụ đã hoàn thành -> Chỉ tới NPC trả nhiệm vụ (hoặc Portal về Làng nếu đang trong Dungeon)
      if (state.status == QuestStatus.ReadyToTurnIn)
      {
        QuestGiverInteractable turnInNpc = FindTurnInNpc(quest);
        if (turnInNpc != null)
        {
          rawWorldPos = turnInNpc.transform.position;
          markerWorldPos = rawWorldPos + Vector3.up * npcHeightOffset;
          return true;
        }

        PortalController returnPortal = FindPortalByTargetScene("LandScene");
        if (returnPortal != null)
        {
          rawWorldPos = returnPortal.transform.position;
          markerWorldPos = rawWorldPos + Vector3.up * portalHeightOffset;
          return true;
        }

        return false;
      }

      // 2. Nhiệm vụ đang thực hiện
      switch (quest.ObjectiveType)
      {
        case QuestObjectiveType.EquipItem:
        {
          WorldItemPickup matchingPickup = FindMatchingWorldPickup(quest.TargetItem);
          if (matchingPickup != null)
          {
            rawWorldPos = matchingPickup.transform.position;
            markerWorldPos = rawWorldPos + Vector3.up * pickupHeightOffset;
            return true;
          }
          return false;
        }

        case QuestObjectiveType.ReachLocation:
        {
          QuestLocationTrigger trigger = FindMatchingLocationTrigger(quest.TargetLocationId);
          if (trigger != null)
          {
            rawWorldPos = trigger.GetMarkerWorldPosition();
            markerWorldPos = rawWorldPos + Vector3.up * locationHeightOffset;
            return true;
          }
          return false;
        }

        case QuestObjectiveType.KillEnemy:
        case QuestObjectiveType.CollectItem:
        case QuestObjectiveType.ClearFloor:
        case QuestObjectiveType.ReachFloor:
        default:
        {
          // Các nhiệm vụ liên quan đến hầm ngục -> chỉ tới Portal vào Dungeon
          PortalController dungeonPortal = FindPortalByTargetScene("DungeonScene");
          if (dungeonPortal != null)
          {
            rawWorldPos = dungeonPortal.transform.position;
            markerWorldPos = rawWorldPos + Vector3.up * portalHeightOffset;
            return true;
          }
          return false;
        }
      }
    }

    private QuestGiverInteractable FindTurnInNpc(QuestData quest)
    {
      if (quest == null) return null;

      // Ưu tiên NPC sở hữu đúng QuestData trong danh sách Quests
      for (int i = 0; i < cachedNpcGivers.Count; i++)
      {
        var npc = cachedNpcGivers[i];
        if (npc == null || !npc.gameObject.activeInHierarchy) continue;

        var npcQuests = npc.Quests;
        if (npcQuests == null) continue;

        for (int q = 0; q < npcQuests.Count; q++)
        {
          var candidate = npcQuests[q];
          if (candidate == null) continue;
          if (candidate == quest || string.Equals(candidate.QuestId, quest.QuestId, StringComparison.OrdinalIgnoreCase))
          {
            return npc;
          }
        }
      }

      // Fallback theo tên NPC giao nhiệm vụ
      if (!string.IsNullOrEmpty(quest.QuestGiverName))
      {
        for (int i = 0; i < cachedNpcGivers.Count; i++)
        {
          var npc = cachedNpcGivers[i];
          if (npc == null || !npc.gameObject.activeInHierarchy) continue;
          if (string.Equals(npc.TargetName, quest.QuestGiverName, StringComparison.OrdinalIgnoreCase))
          {
            return npc;
          }
        }
      }

      return null;
    }

    private PortalController FindPortalByTargetScene(string targetScene)
    {
      for (int i = 0; i < cachedPortals.Count; i++)
      {
        var portal = cachedPortals[i];
        if (portal == null || !portal.gameObject.activeInHierarchy) continue;
        if (string.Equals(portal.TargetSceneName, targetScene, StringComparison.OrdinalIgnoreCase))
        {
          return portal;
        }
      }
      return null;
    }

    private QuestLocationTrigger FindMatchingLocationTrigger(string targetLocationId)
    {
      if (string.IsNullOrEmpty(targetLocationId)) return null;
      for (int i = 0; i < cachedLocationTriggers.Count; i++)
      {
        var trigger = cachedLocationTriggers[i];
        if (trigger == null || !trigger.gameObject.activeInHierarchy) continue;
        if (string.Equals(trigger.LocationId, targetLocationId, StringComparison.OrdinalIgnoreCase))
        {
          return trigger;
        }
      }
      return null;
    }

    private WorldItemPickup FindMatchingWorldPickup(ItemData targetItem)
    {
      var pickups = WorldItemPickup.ActivePickups;
      for (int i = 0; i < pickups.Count; i++)
      {
        var pickup = pickups[i];
        if (pickup == null || !pickup.gameObject.activeInHierarchy) continue;
        if (targetItem == null)
        {
          if (pickup.ItemData != null && pickup.ItemData.ItemType == ItemType.Weapon)
          {
            return pickup;
          }
        }
        else if (pickup.ItemData == targetItem)
        {
          return pickup;
        }
      }
      return null;
    }

    private void UpdateDistanceDisplay(Vector3 rawTargetPos)
    {
      if (distanceText == null || playerTransform == null) return;

      int meters = Mathf.RoundToInt(Vector3.Distance(playerTransform.position, rawTargetPos));
      if (meters != lastDisplayedMeters)
      {
        lastDisplayedMeters = meters;
        distanceText.text = $"{meters}m";
      }
    }

    private void UpdateScreenPosition(Vector3 markerWorldPos)
    {
      Vector3 screenPos = cachedMainCamera.WorldToScreenPoint(markerWorldPos);
      float screenW = Screen.width;
      float screenH = Screen.height;
      float padX = Mathf.Min(screenEdgePadding, screenW * 0.4f);
      float padY = Mathf.Min(screenEdgePadding, screenH * 0.4f);

      bool isBehind = screenPos.z < 0f;
      bool isOnScreen = !isBehind &&
                        screenPos.x >= padX && screenPos.x <= screenW - padX &&
                        screenPos.y >= padY && screenPos.y <= screenH - padY;

      Vector2 finalScreenPos;
      if (isOnScreen)
      {
        finalScreenPos = new Vector2(screenPos.x, screenPos.y);
      }
      else
      {
        Vector2 screenCenter = new Vector2(screenW * 0.5f, screenH * 0.5f);
        Vector2 dir = new Vector2(screenPos.x, screenPos.y) - screenCenter;
        if (isBehind)
        {
          dir = -dir;
        }

        if (dir.sqrMagnitude < 0.0001f)
        {
          dir = Vector2.down;
        }

        float maxHalfW = Mathf.Max(1f, screenCenter.x - padX);
        float maxHalfH = Mathf.Max(1f, screenCenter.y - padY);

        float scaleX = Mathf.Abs(dir.x) > 0.0001f ? maxHalfW / Mathf.Abs(dir.x) : float.MaxValue;
        float scaleY = Mathf.Abs(dir.y) > 0.0001f ? maxHalfH / Mathf.Abs(dir.y) : float.MaxValue;
        float scale = Mathf.Min(scaleX, scaleY);

        finalScreenPos = screenCenter + dir * scale;
      }

      Camera uiCam = (parentCanvas != null && parentCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
        ? parentCanvas.worldCamera
        : null;

      if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRect, finalScreenPos, uiCam, out Vector2 localPos))
      {
        if (markerRect != null)
        {
          markerRect.anchoredPosition = localPos;
        }
      }

      if (iconRect != null && hasCachedBaseIconPos)
      {
        float yBob = Mathf.Sin(Time.unscaledTime * bobSpeed) * bobAmplitude;
        iconRect.anchoredPosition = new Vector2(baseIconAnchoredPos.x, baseIconAnchoredPos.y + yBob);
      }

      SetMarkerVisible(true, isOnScreen ? 1f : offscreenAlpha);
    }

    private void SetMarkerVisible(bool visible, float alpha)
    {
      if (canvasGroup != null)
      {
        canvasGroup.alpha = visible ? alpha : 0f;
      }
    }
  }
}
