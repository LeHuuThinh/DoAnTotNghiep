using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

namespace InfiniteLabyrinth.UI
{
  /// <summary>
  /// Quản lý toàn bộ giao diện và các luồng chuyển màn hình tại MainMenuScene.
  /// Điều khiển MainMenuUI, ContinueUI, NewgameUI, NewgameModeSelectedUI và kết nối SettingUI.
  /// </summary>
  [DisallowMultipleComponent]
  public class MainMenuController : MonoBehaviour
  {
    [Header("=== SUB PANELS & POPUPS ===")]
    [SerializeField] private GameObject mainMenuUI;
    [SerializeField] private GameObject continueUI;
    [SerializeField] private GameObject newgameUI;
    [SerializeField] private GameObject newgameModeSelectedUI;
    [SerializeField] private GameObject creditsUI;
    [SerializeField] private SettingsUIController settingUI;
    [SerializeField] private NewGameStoryComicController storyComicController;

    [Header("=== MAIN MENU BUTTONS ===")]
    [SerializeField] private Button btnContinue;
    [SerializeField] private Button btnNewGame;
    [SerializeField] private Button btnSettings;
    [SerializeField] private Button btnCredits;
    [SerializeField] private Button btnQuit;

    [Header("=== CONTINUE UI CONTROLS ===")]
    [SerializeField] private Button btnContinueConfirm;
    [SerializeField] private Button btnContinueBack;
    [SerializeField] private TextMeshProUGUI dayCountText;
    [SerializeField] private TextMeshProUGUI floorCountText;
    [SerializeField] private TextMeshProUGUI levelCountText;
    [SerializeField] private TextMeshProUGUI goldCountText;
    [SerializeField] private TextMeshProUGUI playTimeText;

    [Header("=== NEW GAME UI CONTROLS ===")]
    [SerializeField] private Button btnNewGameConfirm;
    [SerializeField] private Button btnNewGameBack;

    [Header("=== MODE SELECT CONTROLS ===")]
    [SerializeField] private Button btnNewGameSingle;
    [SerializeField] private Button btnNewGameCoop;

    [Header("=== CREDITS UI CONTROLS ===")]
    [SerializeField] private Button btnCreditBack;

    [Header("=== TARGET SCENES ===")]
    [SerializeField] private string targetGameplayScene = "LandScene";

    private void Awake()
    {
      AutoFindReferences();
      RegisterEvents();
    }

    private void Start()
    {
      // Đảm bảo mở chuột và nhịp thời gian bình thường khi ở Menu chính
      Cursor.lockState = CursorLockMode.None;
      Cursor.visible = true;
      Time.timeScale = 1f;

      ShowOnlyPanel(mainMenuUI);

      if (settingUI != null)
      {
        settingUI.Close();
      }

      RefreshUIState();
    }

    private void OnEnable()
    {
      RefreshUIState();
    }

    public void RefreshUIState()
    {
      bool hasSave = InfiniteLabyrinth.Save.SaveManager.HasSaveFile();

      // Mở game lần đầu (chưa có save) -> Continue ẩn đi
      if (btnContinue != null)
      {
        btnContinue.gameObject.SetActive(hasSave);
      }

      if (hasSave)
      {
        RefreshSavePreview();
      }
    }

    private void Update()
    {
      // Xử lý phím ESC để lùi về Menu chính từ các popup
      if (UnityEngine.InputSystem.Keyboard.current != null &&
          UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame)
      {
        HandleEscapeKey();
      }
    }

    public void AutoFindReferences()
    {
      // 1. Panels
      if (mainMenuUI == null) mainMenuUI = transform.Find("MainMenuUI")?.gameObject;
      if (continueUI == null) continueUI = transform.Find("ContinueUI")?.gameObject;
      if (newgameUI == null) newgameUI = transform.Find("NewgameUI")?.gameObject;
      if (newgameModeSelectedUI == null) newgameModeSelectedUI = transform.Find("NewgameModeSelectedUI")?.gameObject;
      if (creditsUI == null) creditsUI = transform.Find("CreditsUI")?.gameObject;

      Transform settingT = transform.Find("SettingUI");
      if (settingT != null && settingUI == null)
      {
        settingUI = settingT.GetComponent<SettingsUIController>();
      }

      if (storyComicController == null)
      {
        Transform storyT = transform.Find("NewGameStoryComicLayoutUI");
        if (storyT != null)
        {
          storyComicController = storyT.GetComponent<NewGameStoryComicController>();
        }
      }

      // 2. Main Menu Buttons
      Transform btnContainer = transform.Find("MainMenuUI/ButtonContainer");
      if (btnContainer != null)
      {
        if (btnContinue == null) btnContinue = btnContainer.Find("BtnContinue")?.GetComponent<Button>();
        if (btnNewGame == null) btnNewGame = btnContainer.Find("BtnNewGame")?.GetComponent<Button>();
        if (btnSettings == null) btnSettings = btnContainer.Find("BtnSettings")?.GetComponent<Button>();
        if (btnCredits == null) btnCredits = btnContainer.Find("BtnCredits")?.GetComponent<Button>();
        if (btnQuit == null) btnQuit = btnContainer.Find("BtnQuit")?.GetComponent<Button>();
      }

      // 3. Continue UI
      if (continueUI != null)
      {
        if (btnContinueConfirm == null) btnContinueConfirm = continueUI.transform.Find("BtnContinueConfirm")?.GetComponent<Button>();
        if (btnContinueBack == null) btnContinueBack = continueUI.transform.Find("BtnContinueBack")?.GetComponent<Button>();

        Transform saveInfo = continueUI.transform.Find("SaveInfo");
        if (saveInfo != null)
        {
          if (dayCountText == null) dayCountText = saveInfo.Find("DayCount")?.GetComponent<TextMeshProUGUI>();
          if (floorCountText == null) floorCountText = saveInfo.Find("FloorCount")?.GetComponent<TextMeshProUGUI>();
          if (levelCountText == null) levelCountText = saveInfo.Find("LevelCount")?.GetComponent<TextMeshProUGUI>();
          if (goldCountText == null)
          {
            goldCountText = saveInfo.Find("GoldCount/Value")?.GetComponent<TextMeshProUGUI>()
                         ?? saveInfo.Find("GoldCount")?.GetComponent<TextMeshProUGUI>()
                         ?? saveInfo.Find("GoidCount/Value")?.GetComponent<TextMeshProUGUI>()
                         ?? saveInfo.Find("GoidCount")?.GetComponent<TextMeshProUGUI>();
          }
          if (playTimeText == null)
          {
            playTimeText = saveInfo.Find("PlayTime")?.GetComponent<TextMeshProUGUI>()
                        ?? saveInfo.Find("PlayTime/Value")?.GetComponent<TextMeshProUGUI>()
                        ?? saveInfo.Find("PlayTimeCount")?.GetComponent<TextMeshProUGUI>()
                        ?? saveInfo.Find("PlayTimeText")?.GetComponent<TextMeshProUGUI>();
          }
        }
      }

      // 4. Newgame UI
      if (newgameUI != null)
      {
        if (btnNewGameConfirm == null) btnNewGameConfirm = newgameUI.transform.Find("BtnNewGameConfirm")?.GetComponent<Button>();
        if (btnNewGameBack == null) btnNewGameBack = newgameUI.transform.Find("BtnNewGameBack")?.GetComponent<Button>();
      }

      // 5. Mode Select UI
      if (newgameModeSelectedUI != null)
      {
        if (btnNewGameSingle == null) btnNewGameSingle = newgameModeSelectedUI.transform.Find("BtnNewGameSingle")?.GetComponent<Button>();
        if (btnNewGameCoop == null) btnNewGameCoop = newgameModeSelectedUI.transform.Find("BtnNewGameCoop")?.GetComponent<Button>();
      }

      // 6. Credits UI
      if (creditsUI != null)
      {
        if (btnCreditBack == null) btnCreditBack = creditsUI.transform.Find("BtnCreditBack")?.GetComponent<Button>();
      }
    }

    private void RegisterEvents()
    {
      // Main Buttons
      BindButton(btnContinue, OnContinueClick);
      BindButton(btnNewGame, OnNewGameClick);
      BindButton(btnSettings, OnSettingsClick);
      BindButton(btnCredits, OnCreditsClick);
      BindButton(btnQuit, OnQuitClick);

      // Continue UI Buttons
      BindButton(btnContinueBack, ReturnToMainMenu);
      BindButton(btnContinueConfirm, OnContinueConfirmClick);

      // Newgame UI Buttons
      BindButton(btnNewGameBack, ReturnToMainMenu);
      BindButton(btnNewGameConfirm, OnNewGameConfirmClick);

      // Mode Select Buttons
      BindButton(btnNewGameSingle, OnSingleplayerClick);
      BindButton(btnNewGameCoop, OnCoopClick);

      // Credits UI Buttons
      BindButton(btnCreditBack, ReturnToMainMenu);

      // Dark Overlay click to close popups
      AddOverlayCloseListener(continueUI, ReturnToMainMenu);
      AddOverlayCloseListener(newgameUI, ReturnToMainMenu);
      AddOverlayCloseListener(newgameModeSelectedUI, ReturnToMainMenu);
      AddOverlayCloseListener(creditsUI, ReturnToMainMenu);
    }

    private void BindButton(Button btn, UnityEngine.Events.UnityAction action)
    {
      if (btn == null) return;
      btn.onClick.AddListener(() => {
        AudioManager.Instance?.PlayUIInteract3();
        action?.Invoke();
      });
    }

    private void AddOverlayCloseListener(GameObject panel, UnityEngine.Events.UnityAction action)
    {
      if (panel == null) return;
      Transform overlay = panel.transform.Find("DarkOverlay");
      if (overlay != null)
      {
        Button btn = overlay.GetComponent<Button>() ?? overlay.gameObject.AddComponent<Button>();
        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(() => {
          AudioManager.Instance?.PlayUIInteract3();
          action?.Invoke();
        });
      }
    }

    private void OnContinueClick()
    {
      if (!InfiniteLabyrinth.Save.SaveManager.HasSaveFile())
      {
        RefreshUIState();
        return;
      }

      RefreshSavePreview();
      ShowOnlyPanel(continueUI);
    }

    private void OnContinueConfirmClick()
    {
      // Nạp tiến trình từ savegame.json và vào LandScene
      InfiniteLabyrinth.Save.SaveManager.LoadAndApplySave();
      LoadGameplayScene();
    }

    private void OnNewGameClick()
    {
      bool hasSave = InfiniteLabyrinth.Save.SaveManager.HasSaveFile();
      if (hasSave)
      {
        // Có file save cũ -> Hiển thị cảnh báo mất save
        ShowOnlyPanel(newgameUI);
      }
      else
      {
        // Lần đầu mở game (chưa có save) -> Bỏ qua cảnh báo, vào thẳng chọn mode
        ShowOnlyPanel(newgameModeSelectedUI);
      }
    }

    private void OnNewGameConfirmClick()
    {
      // Người chơi đồng ý ghi đè -> Chuyển sang chọn chế độ (Single / Coop)
      ShowOnlyPanel(newgameModeSelectedUI);
    }

    private void OnSingleplayerClick()
    {
      // 1. Xóa file save cũ nếu có
      InfiniteLabyrinth.Save.SaveManager.DeleteSave();

      // 2. Đặt lại toàn bộ dữ liệu quản lý về mặc định Tân Binh (Day 1, Floor 1, Level 1)
      if (GameManager.HasInstance)
      {
        GameManager.Instance.ResetGameState();
      }
      if (InfiniteLabyrinth.Progression.PlayerProgression.HasInstance)
      {
        InfiniteLabyrinth.Progression.PlayerProgression.Instance.ResetToDefault();
      }
      if (InfiniteLabyrinth.Inventory.InventoryManager.HasInstance)
      {
        InfiniteLabyrinth.Inventory.InventoryManager.Instance.ResetToDefault();
      }
      if (InfiniteLabyrinth.Quest.QuestManager.HasInstance)
      {
        InfiniteLabyrinth.Quest.QuestManager.Instance.ResetToDefault();
      }

      // Xóa static cache máu & thần lực của session cũ
      Health.ResetPersistentPlayerHealth();
      PlayerStats.ResetPersistentSpirit();

      // 3. Chạy truyện tranh mở đầu trước khi vào Làng Haven
      // (Chỉ lưu save khi người chơi thực sự bước vào gameplay / lưu tay / thoát gameplay)
      if (storyComicController != null)
      {
        ShowOnlyPanel(storyComicController.gameObject);
        storyComicController.BeginStory(LoadGameplayScene);
      }
      else
      {
        LoadGameplayScene();
      }
    }

    private void OnCoopClick()
    {
      Debug.Log("[MainMenuController] Chế độ Coop đang được phát triển!");
      // Hiệu ứng phản hồi nhẹ
      StartCoroutine(TemporaryButtonFeedback(btnNewGameCoop, "Coming Soon!"));
    }

    private void OnSettingsClick()
    {
      if (settingUI != null)
      {
        settingUI.Open();
      }
    }

    private void OnCreditsClick()
    {
      ShowOnlyPanel(creditsUI);
    }

    private void OnQuitClick()
    {
      Debug.Log("[MainMenuController] Thoát trò chơi.");
#if UNITY_EDITOR
      UnityEditor.EditorApplication.isPlaying = false;
#else
      Application.Quit();
#endif
    }

    private void HandleEscapeKey()
    {
      if (storyComicController != null && storyComicController.IsStoryActive)
      {
        return;
      }

      if (settingUI != null && settingUI.IsOpen)
      {
        settingUI.Close();
        return;
      }

      if (newgameModeSelectedUI != null && newgameModeSelectedUI.activeSelf)
      {
        if (InfiniteLabyrinth.Save.SaveManager.HasSaveFile())
        {
          ShowOnlyPanel(newgameUI);
        }
        else
        {
          ReturnToMainMenu();
        }
        return;
      }

      if ((newgameUI != null && newgameUI.activeSelf) ||
          (continueUI != null && continueUI.activeSelf) ||
          (creditsUI != null && creditsUI.activeSelf))
      {
        ReturnToMainMenu();
      }
    }

    public void ReturnToMainMenu()
    {
      ShowOnlyPanel(mainMenuUI);
      if (settingUI != null) settingUI.Close();
      RefreshUIState();
    }

    private void ShowOnlyPanel(GameObject target)
    {
      if (continueUI != null) continueUI.SetActive(continueUI == target);
      if (newgameUI != null) newgameUI.SetActive(newgameUI == target);
      if (newgameModeSelectedUI != null) newgameModeSelectedUI.SetActive(newgameModeSelectedUI == target);
      if (creditsUI != null) creditsUI.SetActive(creditsUI == target);

      if (storyComicController != null && storyComicController.gameObject != target)
      {
        storyComicController.HideImmediate();
      }

      // MainMenuUI luôn hiển thị phía sau các modal popup mờ
      if (mainMenuUI != null)
      {
        mainMenuUI.SetActive(true);
      }
    }

    /// <summary>
    /// Hiển thị tóm tắt thông tin save game lên khung ContinueUI.
    /// </summary>
    private void RefreshSavePreview()
    {
      var preview = InfiniteLabyrinth.Save.SaveManager.GetSavePreview();
      if (preview.hasSave)
      {
        if (dayCountText != null) dayCountText.text = $"Day {preview.currentDay}";
        if (floorCountText != null) floorCountText.text = $"Floor {preview.currentFloor}";
        if (levelCountText != null) levelCountText.text = $"Level {preview.currentLevel}";
        if (goldCountText != null) goldCountText.text = preview.currentGold.ToString("D4");
        if (playTimeText != null) playTimeText.text = preview.PlayTimeFormatted;
      }
      else
      {
        if (dayCountText != null) dayCountText.text = "Day 1";
        if (floorCountText != null) floorCountText.text = "Floor 1";
        if (levelCountText != null) levelCountText.text = "Level 1";
        if (goldCountText != null) goldCountText.text = "0000";
        if (playTimeText != null) playTimeText.text = "00:00:00";
      }
    }

    private void LoadGameplayScene()
    {
      string scene = !string.IsNullOrEmpty(targetGameplayScene) ? targetGameplayScene : "LandScene";
      int floor = GameManager.HasInstance ? GameManager.Instance.CurrentFloor : 1;

      if (LoadingScreenManager.HasInstance)
      {
        LoadingScreenManager.Instance.LoadScene(scene, floor);
      }
      else
      {
        SceneManager.LoadScene(scene);
      }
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
