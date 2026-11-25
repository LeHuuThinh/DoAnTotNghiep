using UnityEngine;
using UnityEngine.UI;
using InfiniteLabyrinth.UI;

namespace InfiniteLabyrinth.UI
{
  /// <summary>
  /// Quản lý các nút phím tắt nhỏ ở mép trên màn hình trên MobileControlsCanvas:
  /// - BtnPause: Tạm dừng game / Mở PauseMenu
  /// - BtnMap: Bật/tắt Bản đồ Làng (VillageMap) hoặc Bản đồ Hầm ngục (DungeonMap)
  /// - BtnInventory: Bật/tắt Túi đồ (InventoryUI)
  /// </summary>
  public class MobileTopToggles : MonoBehaviour
  {
    [Header("=== CÁC NÚT PHÍM TẮT ===")]
    [Tooltip("Nút mở Pause Menu")]
    [SerializeField] private Button btnPause;

    [Tooltip("Nút mở Bản đồ")]
    [SerializeField] private Button btnMap;

    [Tooltip("Nút mở Túi đồ")]
    [SerializeField] private Button btnInventory;

    [Tooltip("Nút mở Admin Console")]
    [SerializeField] private Button btnAdmin;

    private void Awake()
    {
      if (btnPause == null)
      {
        var tr = transform.Find("BtnPause");
        if (tr != null) btnPause = tr.GetComponent<Button>();
      }
      if (btnMap == null)
      {
        var tr = transform.Find("BtnMap");
        if (tr != null) btnMap = tr.GetComponent<Button>();
      }
      if (btnInventory == null)
      {
        var tr = transform.Find("BtnInventory");
        if (tr != null) btnInventory = tr.GetComponent<Button>();
      }
      if (btnAdmin == null)
      {
        var tr = transform.Find("BtnAdmin");
        if (tr != null) btnAdmin = tr.GetComponent<Button>();
      }
      if (btnAdmin == null)
      {
        var buttons = GetComponentsInChildren<Button>(true);
        foreach (var b in buttons)
        {
          if (b.gameObject.name == "BtnAdmin") { btnAdmin = b; break; }
        }
      }

      if (btnPause != null) btnPause.onClick.AddListener(OnPauseClicked);
      if (btnMap != null) btnMap.onClick.AddListener(OnMapClicked);
      if (btnInventory != null) btnInventory.onClick.AddListener(OnInventoryClicked);
      if (btnAdmin != null) btnAdmin.onClick.AddListener(OnAdminClicked);
    }

    public void OnPauseClicked()
    {
      if (PauseMenuController.HasInstance)
      {
        if (PauseMenuController.IsPaused)
        {
          PauseMenuController.Instance.ResumeGame();
        }
        else
        {
          PauseMenuController.Instance.PauseGame();
        }
      }
    }

    public void OnMapClicked()
    {
      // 1. Nếu bản đồ nào đang mở thì đóng lại ngay
      if (VillageMapManager.Instance != null && VillageMapManager.Instance.IsOpen)
      {
        VillageMapManager.Instance.ToggleMap();
        return;
      }
      if (DungeonMapManager.Instance != null && DungeonMapManager.Instance.IsOpen)
      {
        DungeonMapManager.Instance.ToggleMap();
        return;
      }

      // 2. Nhận diện Scene hiện tại để mở đúng loại bản đồ
      string currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
      bool isVillageScene = currentScene.Equals("LandScene", System.StringComparison.OrdinalIgnoreCase) ||
                            currentScene.Contains("Land") ||
                            currentScene.Contains("Village");

      if (isVillageScene)
      {
        if (VillageMapManager.Instance != null)
        {
          VillageMapManager.Instance.ToggleMap();
          return;
        }
      }
      else
      {
        if (DungeonMapManager.Instance != null)
        {
          DungeonMapManager.Instance.ToggleMap();
          return;
        }
      }

      // 3. Fallback an toàn nếu không phân biệt được Scene
      if (VillageMapManager.Instance != null)
      {
        VillageMapManager.Instance.ToggleMap();
      }
      else if (DungeonMapManager.Instance != null)
      {
        DungeonMapManager.Instance.ToggleMap();
      }
    }

    public void OnInventoryClicked()
    {
      if (InventoryUIController.Instance != null)
      {
        InventoryUIController.Instance.ToggleInventory();
      }
    }

    public void OnAdminClicked()
    {
      AudioManager.Instance?.PlayUIInteract();
      var admin = AdminCheatManager.EnsureInstance();
      if (admin != null)
      {
        admin.ToggleMenu();
      }
    }
  }
}
