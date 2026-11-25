using UnityEngine;
using InfiniteLabyrinth.UI;

namespace InfiniteLabyrinth.UI
{
  /// <summary>
  /// Nhạc trưởng điều phối giao diện đa nền tảng (Cross-Platform Mobile & PC Controller).
  /// - Tự động nhận diện nền tảng: Bật MobileControlsCanvas khi chơi trên Android / iOS.
  /// - Tự động ẩn 4 icon nhỏ của PC (Skill E/Q/R & Bình máu C) trên Canvas chính khi đang ở chế độ Mobile để tránh trùng lặp.
  /// - Hỗ trợ cờ kiểm thử trong Editor (Force Mobile Mode in Editor) để test giao diện điện thoại ngay trên máy tính.
  /// - Tự động ẩn toàn bộ cụm phím ảo khi mở Túi đồ (Inventory), Cửa hàng (Shop), Lò rèn (Blacksmith), Pause hoặc khi Tử trận.
  /// </summary>
  public class MobileControlsManager : MonoBehaviour
  {
    public static MobileControlsManager Instance { get; private set; }

    [Header("=== CẤU HÌNH KIỂM THỬ ===")]
    [Tooltip("Bắt buộc bật giao diện Mobile ngay trong Unity Editor để test phím ảo")]
    [SerializeField] private bool forceMobileInEditor = true;

    [Header("=== LIÊN KẾT CANVAS ===")]
    [SerializeField] private CanvasGroup mobileCanvasGroup;
    [SerializeField] private GameObject pcSkillIconUI;
    [SerializeField] private GameObject pcUsableSlotUI;

    public bool IsMobileActive { get; private set; }

    private void Awake()
    {
      if (Instance != null && Instance != this)
      {
        Destroy(gameObject);
        return;
      }
      Instance = this;

      if (mobileCanvasGroup == null)
      {
        mobileCanvasGroup = GetComponent<CanvasGroup>();
        if (mobileCanvasGroup == null) mobileCanvasGroup = gameObject.AddComponent<CanvasGroup>();
      }

      AutoFindPcElements();
      DeterminePlatformMode();
    }

    private void AutoFindPcElements()
    {
      // 1. Tìm thông qua Component Type trên scene (bỏ qua các đối tượng là con của MobileControlsManager)
      if (pcSkillIconUI == null)
      {
        var skillUIs = Object.FindObjectsByType<SkillIconUI>(FindObjectsInactive.Include);
        foreach (var s in skillUIs)
        {
          if (s != null && !s.transform.IsChildOf(transform))
          {
            pcSkillIconUI = s.gameObject;
            break;
          }
        }
      }

      if (pcUsableSlotUI == null)
      {
        var usableUIs = Object.FindObjectsByType<InfiniteLabyrinth.UI.UsableSlotUI>(FindObjectsInactive.Include);
        foreach (var u in usableUIs)
        {
          if (u != null && !u.transform.IsChildOf(transform))
          {
            pcUsableSlotUI = u.gameObject;
            break;
          }
        }
      }

      // 2. Dự phòng: Tìm theo tên trong các Canvas khác trong Scene nếu chưa thấy
      if (pcSkillIconUI == null || pcUsableSlotUI == null)
      {
        var canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include);
        foreach (var canvas in canvases)
        {
          if (canvas == null || canvas.transform == transform || canvas.transform.IsChildOf(transform)) continue;

          if (pcSkillIconUI == null)
          {
            var tr = canvas.transform.Find("SkillIconUI");
            if (tr != null) pcSkillIconUI = tr.gameObject;
          }

          if (pcUsableSlotUI == null)
          {
            var tr = canvas.transform.Find("UsableSlotUI");
            if (tr != null) pcUsableSlotUI = tr.gameObject;
          }
        }
      }
    }

    private void DeterminePlatformMode()
    {
      bool isMobile = Application.isMobilePlatform || (Application.isEditor && forceMobileInEditor);
      IsMobileActive = isMobile;

      if (isMobile)
      {
        // Chế độ Mobile: Bật Canvas cảm ứng, ẩn icon PC
        gameObject.SetActive(true);
        if (pcSkillIconUI != null) pcSkillIconUI.SetActive(false);
        if (pcUsableSlotUI != null) pcUsableSlotUI.SetActive(false);
      }
      else
      {
        // Chế độ PC: Tắt Canvas cảm ứng, hiện icon PC
        gameObject.SetActive(false);
        if (pcSkillIconUI != null) pcSkillIconUI.SetActive(true);
        if (pcUsableSlotUI != null) pcUsableSlotUI.SetActive(true);
      }
    }

    private bool wasModalOpenLastFrame = false;

    private void Update()
    {
      if (!IsMobileActive || mobileCanvasGroup == null) return;

      // Kiểm tra xem có bảng toàn màn hình hoặc bản đồ nào đang mở không (Inventory, Shop, Lò rèn, Pause, Map, VictoryPortal, DeadScreen, Settings)
      bool isMapOpen = (VillageMapManager.Instance != null && VillageMapManager.Instance.IsOpen) ||
                       (DungeonMapManager.Instance != null && DungeonMapManager.Instance.IsOpen);
      bool isVictoryOpen = VictoryPortalUI.IsOpen;
      bool isDeadScreenOpen = DeadScreenUIController.Instance != null && DeadScreenUIController.Instance.IsOpen;
      bool isSettingsOpen = SettingsUIController.Instance != null && SettingsUIController.Instance.IsOpen;

      bool isAnyModalOpen =
        (InventoryUIController.IsOpen) ||
        (ShopUIController.IsOpen) ||
        (BlacksmithUIController.IsOpen) ||
        (DialogueUIController.IsOpen) ||
        (PauseMenuController.HasInstance && PauseMenuController.IsPaused) ||
        (AdminCheatManager.IsOpen) ||
        isMapOpen ||
        isVictoryOpen ||
        isDeadScreenOpen ||
        isSettingsOpen;

      if (isAnyModalOpen && !wasModalOpenLastFrame)
      {
        // Khi vừa mở modal: Dọn sạch trạng thái cảm ứng đang giữ để tránh kẹt phím di chuyển / đánh
        MobileActionButton.ResetAllStates();
        FloatingJoystick.ResetStaticState();
        MobileCameraTouchZone.ResetStaticState();
      }
      wasModalOpenLastFrame = isAnyModalOpen;

      // Nếu đang mở menu -> Làm mờ và khóa cảm ứng của cụm phím ảo
      float targetAlpha = isAnyModalOpen ? 0f : 1f;
      mobileCanvasGroup.alpha = targetAlpha;
      mobileCanvasGroup.interactable = !isAnyModalOpen;
      mobileCanvasGroup.blocksRaycasts = !isAnyModalOpen;
    }
  }
}
