using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

namespace InfiniteLabyrinth.UI
{
  /// <summary>
  /// Quản lý giao diện Tạm dừng (PauseMenu) trong game.
  /// Bắt phím Esc để tạm dừng thế giới (Time.timeScale = 0), mở chuột,
  /// điều khiển Resume, Settings, SaveGame và Back to Main Menu.
  /// </summary>
  [DisallowMultipleComponent]
  public class PauseMenuController : MonoBehaviour
  {
    private static PauseMenuController instance;
    public static PauseMenuController Instance => instance;
    public static bool HasInstance => instance != null;

    [Header("=== PANELS ===")]
    [SerializeField] private GameObject pauseMenuUI;
    [SerializeField] private SettingsUIController settingUI;
    [SerializeField] private QuestListUI questListUI;
    [SerializeField] private ItemDetailPopupUI itemDetailPopup;

    [Header("=== BUTTONS ===")]
    [SerializeField] private Button btnResume;
    [SerializeField] private Button btnSettings;
    [SerializeField] private Button btnSaveGame;
    [SerializeField] private Button btnBackToMenu;

    [Header("=== SAVE MESSAGE FEEDBACK ===")]
    [SerializeField] private GameObject saveMessageObject;
    [SerializeField] private TextMeshProUGUI saveMessageText;

    [Header("=== MAIN MENU SCENE NAME ===")]
    [SerializeField] private string mainMenuSceneName = "MainMenuScene";

    public static bool IsPaused { get; private set; } = false;

    private void Awake()
    {
      if (instance != null && instance != this)
      {
        Destroy(gameObject);
        return;
      }
      instance = this;

      AutoFindReferences();
      RegisterEvents();
    }

    private void Start()
    {
      ResumeGame(true);
    }

    private void OnDestroy()
    {
      if (instance == this)
      {
        instance = null;
        IsPaused = false;
        // Bảo đảm không bao giờ để timeScale bị kẹt ở 0 khi chuyển scene
        Time.timeScale = 1f;
      }
    }

    private void Update()
    {
      if (UnityEngine.InputSystem.Keyboard.current == null) return;

      if (UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame)
      {
        HandleEscapeKey();
      }
    }

    public void AutoFindReferences()
    {
      if (pauseMenuUI == null)
      {
        Transform pUI = transform.Find("PauseMenuUI");
        if (pUI != null) pauseMenuUI = pUI.gameObject;
      }

      Transform settingT = transform.Find("SettingUI");
      if (settingT != null && settingUI == null)
      {
        settingUI = settingT.GetComponent<SettingsUIController>();
      }

      if (questListUI == null)
      {
        questListUI = GetComponentInChildren<QuestListUI>(true);
      }

      if (itemDetailPopup == null)
      {
        itemDetailPopup = GetComponentInChildren<ItemDetailPopupUI>(true);
      }

      Transform btnContainer = transform.Find("PauseMenuUI/ButtonContainer");
      if (btnContainer != null)
      {
        if (btnResume == null) btnResume = btnContainer.Find("BtnResume")?.GetComponent<Button>();
        if (btnSettings == null) btnSettings = btnContainer.Find("BtnSettings")?.GetComponent<Button>();
        if (btnSaveGame == null) btnSaveGame = btnContainer.Find("BtnSaveGame")?.GetComponent<Button>();
        if (btnBackToMenu == null) btnBackToMenu = btnContainer.Find("BtnBackToMenu")?.GetComponent<Button>();
      }

      if (saveMessageObject == null)
      {
        Transform sMsg = transform.Find("SaveMessage") ?? transform.Find("PauseMenuUI/SaveMessage");
        if (sMsg != null)
        {
          saveMessageObject = sMsg.gameObject;
          saveMessageText = sMsg.GetComponent<TextMeshProUGUI>();
        }
      }
    }

    private void RegisterEvents()
    {
      if (btnResume != null) btnResume.onClick.AddListener(() => {
        AudioManager.Instance?.PlayUIInteract3();
        ResumeGame(true);
      });
      if (btnSettings != null) btnSettings.onClick.AddListener(() => {
        AudioManager.Instance?.PlayUIInteract3();
        OnSettingsClick();
      });
      if (btnSaveGame != null) btnSaveGame.onClick.AddListener(() => {
        AudioManager.Instance?.PlayUIInteract3();
        OnSaveGameClick();
      });
      if (btnBackToMenu != null) btnBackToMenu.onClick.AddListener(() => {
        AudioManager.Instance?.PlayUIInteract3();
        OnBackToMenuClick();
      });

      if (settingUI != null)
      {
        settingUI.OnClosed += () => {
          if (IsPaused && pauseMenuUI != null)
          {
            pauseMenuUI.SetActive(true);
          }
        };
      }
    }

    private void HandleEscapeKey()
    {
      // 1. Nếu có bất kỳ cửa sổ gameplay nào khác đang mở -> để cửa sổ đó tự xử lý phím Esc
      if (IsAnyOtherGameplayUIOpen())
      {
        return;
      }

      // 2. Nếu đang mở bảng Settings bên trong PauseMenu -> đóng Settings, quay lại PauseMenu
      if (settingUI != null && settingUI.IsOpen)
      {
        settingUI.Close();
        if (pauseMenuUI != null) pauseMenuUI.SetActive(true);
        return;
      }

      // 3. Nếu đang mở popup xem chi tiết phần thưởng -> đóng popup trước
      if (itemDetailPopup != null && itemDetailPopup.gameObject.activeSelf)
      {
        itemDetailPopup.HideImmediate();
        return;
      }

      // 4. Nếu đang tạm dừng -> Tiếp tục game
      if (IsPaused)
      {
        ResumeGame(true);
      }
      // 4. Nếu đang chơi bình thường -> Mở PauseMenu
      else
      {
        PauseGame();
      }
    }

    /// <summary>
    /// Kiểm tra xem có giao diện gameplay nào khác đang mở hay không để tránh xung đột phím Esc.
    /// </summary>
    private bool IsAnyOtherGameplayUIOpen()
    {
      if (ShopUIController.IsOpen || (ShopUIController.LastClosedFrame >= 0 && Time.frameCount - ShopUIController.LastClosedFrame <= 1)) return true;
      if (BlacksmithUIController.IsOpen || (BlacksmithUIController.LastClosedFrame >= 0 && Time.frameCount - BlacksmithUIController.LastClosedFrame <= 1)) return true;
      if (InventoryUIController.IsOpen) return true;
      if (DialogueUIController.IsOpen || (DialogueUIController.LastClosedFrame >= 0 && Time.frameCount - DialogueUIController.LastClosedFrame <= 1)) return true;
      if (VictoryPortalUI.IsOpen) return true;
      if (AdminCheatManager.IsOpen) return true;

      // Bản đồ
      if (DungeonMapManager.Instance != null && DungeonMapManager.Instance.IsOpen) return true;
      if (VillageMapManager.Instance != null && VillageMapManager.Instance.IsOpen) return true;

      return false;
    }

    private Coroutine saveRoutine = null;

    public void PauseGame()
    {
      IsPaused = true;
      Time.timeScale = 0f;

      Cursor.lockState = CursorLockMode.None;
      Cursor.visible = true;

      if (pauseMenuUI != null) pauseMenuUI.SetActive(true);
      if (settingUI != null) settingUI.Close();
      if (itemDetailPopup != null) itemDetailPopup.HideImmediate();
      if (saveMessageObject != null) saveMessageObject.SetActive(false);

      if (questListUI == null) questListUI = GetComponentInChildren<QuestListUI>(true);
      questListUI?.RefreshList();

      // Yêu cầu 1: Khi đang trong Dungeon, vô hiệu hóa (disable) nút Save.
      // Người chơi chỉ được phép save khi ở Làng hoặc sau khi diệt Boss / về làng an toàn.
      bool isInDungeon = (GameManager.HasInstance && GameManager.Instance.IsInDungeon) ||
                         SceneManager.GetActiveScene().name == "DungeonScene";
      if (btnSaveGame != null)
      {
        btnSaveGame.interactable = !isInDungeon;
      }
    }

    private int lockCursorCountdown = 0;

    public void ResumeGame(bool lockCursor = true)
    {
      IsPaused = false;
      Time.timeScale = 1f;

      if (saveRoutine != null)
      {
        StopCoroutine(saveRoutine);
        saveRoutine = null;
      }
      if (saveMessageObject != null) saveMessageObject.SetActive(false);

      if (UnityEngine.EventSystems.EventSystem.current != null)
      {
        UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
      }

      if (pauseMenuUI != null) pauseMenuUI.SetActive(false);
      if (settingUI != null) settingUI.Close();
      if (itemDetailPopup != null) itemDetailPopup.HideImmediate();

      if (lockCursor)
      {
        LockCursor();
        lockCursorCountdown = 10;
      }
    }

    private void LateUpdate()
    {
      if (lockCursorCountdown > 0)
      {
        // Chờ người chơi nhả phím Esc ra hoàn toàn (đặc biệt trong Unity Editor)
        if (UnityEngine.InputSystem.Keyboard.current == null || !UnityEngine.InputSystem.Keyboard.current.escapeKey.isPressed)
        {
          if (!IsPaused && !IsAnyOtherGameplayUIOpen())
          {
            LockCursor();
          }
          lockCursorCountdown--;
        }
      }
    }

    public void LockCursor()
    {
      Cursor.lockState = CursorLockMode.Locked;
      Cursor.visible = false;
    }

    private void OnSettingsClick()
    {
      if (settingUI != null)
      {
        if (itemDetailPopup != null) itemDetailPopup.HideImmediate();
        if (pauseMenuUI != null) pauseMenuUI.SetActive(false);
        settingUI.Open();
      }
    }

    private void OnSaveGameClick()
    {
      bool isInDungeon = (GameManager.HasInstance && GameManager.Instance.IsInDungeon) ||
                         SceneManager.GetActiveScene().name == "DungeonScene";
      if (isInDungeon)
      {
        AudioManager.Instance?.PlayUIDisabledClick();
        return;
      }

      if (saveRoutine != null)
      {
        StopCoroutine(saveRoutine);
      }
      saveRoutine = StartCoroutine(SaveFeedbackRoutine());
    }

    private IEnumerator SaveFeedbackRoutine()
    {
      if (saveMessageObject == null)
      {
        Transform sMsg = transform.Find("SaveMessage") ?? (pauseMenuUI != null ? pauseMenuUI.transform.Find("SaveMessage") : null);
        if (sMsg != null)
        {
          saveMessageObject = sMsg.gameObject;
          saveMessageText = sMsg.GetComponent<TextMeshProUGUI>();
        }
      }

      if (saveMessageObject == null || saveMessageText == null)
      {
        // Fallback ghi file an toàn nếu thiếu text message
        InfiniteLabyrinth.Save.SaveManager.SaveGame();
        yield break;
      }

      saveMessageObject.SetActive(true);

      // 1. Chạy loop 3 chấm "Saving progress . . ."
      // Lưu ý: Tuyệt đối không can thiệp font, size, gradient vàng người dùng đã chỉnh sẵn
      string[] dotFrames = new string[] {
        "Saving progress .",
        "Saving progress . .",
        "Saving progress . . ."
      };

      for (int cycle = 0; cycle < 2; cycle++)
      {
        for (int i = 0; i < dotFrames.Length; i++)
        {
          saveMessageText.text = dotFrames[i];
          yield return new WaitForSecondsRealtime(0.22f);
        }
      }

      // 2. Thực hiện ghi file savegame.json
      InfiniteLabyrinth.Save.SaveManager.SaveGame();

      // 3. Hiển thị thông báo hoàn thành (chỉ gán text thuần, không can thiệp màu sắc)
      saveMessageText.text = "Game Saved!";
      AudioManager.Instance?.PlayUIInteract2();

      // 4. Giữ hiển thị 1.3s rồi ẩn đi
      yield return new WaitForSecondsRealtime(1.3f);
      saveMessageObject.SetActive(false);
      saveRoutine = null;
    }

    private void OnBackToMenuClick()
    {
      Time.timeScale = 1f;
      IsPaused = false;
      Cursor.lockState = CursorLockMode.None;
      Cursor.visible = true;

      string scene = !string.IsNullOrEmpty(mainMenuSceneName) ? mainMenuSceneName : "MainMenuScene";
      SceneManager.LoadScene(scene);
    }

    private IEnumerator TemporaryButtonFeedback(Button btn, string temporaryText)
    {
      if (btn == null) yield break;
      TextMeshProUGUI label = btn.GetComponentInChildren<TextMeshProUGUI>();
      if (label == null) yield break;

      string original = label.text;
      label.text = $"<color=#FFDE6A>{temporaryText}</color>";
      yield return new WaitForSecondsRealtime(1.2f);
      label.text = original;
    }

    private void OnValidate()
    {
      AutoFindReferences();
    }
  }
}
