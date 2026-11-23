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

      if (btnPause != null) btnPause.onClick.AddListener(OnPauseClicked);
      if (btnMap != null) btnMap.onClick.AddListener(OnMapClicked);
      if (btnInventory != null) btnInventory.onClick.AddListener(OnInventoryClicked);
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
      // Nếu đang trong Dungeon có DungeonMapManager thì mở Dungeon Map
      if (DungeonMapManager.Instance != null && DungeonMapManager.Instance.gameObject.activeInHierarchy)
      {
        DungeonMapManager.Instance.ToggleMap();
      }
      // Nếu đang ở Làng Haven thì mở Village Map
      else if (VillageMapManager.Instance != null && VillageMapManager.Instance.gameObject.activeInHierarchy)
      {
        VillageMapManager.Instance.ToggleMap();
      }
    }

    public void OnInventoryClicked()
    {
      if (InventoryUIController.Instance != null)
      {
        InventoryUIController.Instance.ToggleInventory();
      }
    }
  }
}
