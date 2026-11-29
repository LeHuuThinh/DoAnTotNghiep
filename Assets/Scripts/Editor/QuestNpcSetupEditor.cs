#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using InfiniteLabyrinth.Interaction;
using InfiniteLabyrinth.Inventory;
using InfiniteLabyrinth.Quest;
using InfiniteLabyrinth.UI;

namespace InfiniteLabyrinth.Editor
{
  /// <summary>
  /// Công cụ Editor (chạy thủ công qua Menu) tạo Prefab NpcHeadUI và gắn tự động lên
  /// 3 NPC dịch vụ (Blacksmith, EquipmentShop, SuppliesShop) cùng các NPC tĩnh trong LandScene.
  /// Tuân thủ Non-Destructive Tooling (không dùng InitializeOnLoadMethod).
  /// </summary>
  public static class QuestNpcSetupEditor
  {
    private const string PrefabPath = "Assets/Prefabs/RPG/NpcHeadUI.prefab";
    private const string FontPath = "Assets/Resources/Color Gradient Presets/Vecna-oppx SDF.asset";

    private const string BlacksmithIconPath = "Assets/UI RPG/Icon/Map/BlackSmithShop.png";
    private const string EquipmentShopIconPath = "Assets/UI RPG/Icon/Map/EquipmentShop.png";
    private const string SuppliesShopIconPath = "Assets/UI RPG/Icon/Map/SuppliesShop.png";
    private const string QuestIconPath = "Assets/UI RPG/Icon/Map/Quest.png";
    private const string QuestCompletedIconPath = "Assets/UI RPG/Icon/Map/QuestCompleted.png";

    [MenuItem("Infinite Labyrinth/Quest/1. Create or Update NpcHeadUI Prefab")]
    public static GameObject CreateOrUpdatePrefab()
    {
      Sprite questSprite = AssetDatabase.LoadAssetAtPath<Sprite>(QuestIconPath);
      Sprite questDoneSprite = AssetDatabase.LoadAssetAtPath<Sprite>(QuestCompletedIconPath);
      TMP_FontAsset rpgFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);

      GameObject root = new GameObject("NpcHeadUI", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup), typeof(NpcHeadUI));
      RectTransform rootRect = root.GetComponent<RectTransform>();
      rootRect.sizeDelta = new Vector2(320f, 140f);
      rootRect.localScale = new Vector3(0.005f, 0.005f, 0.005f);
      rootRect.localPosition = new Vector3(0f, 2.25f, 0f);

      Canvas canvas = root.GetComponent<Canvas>();
      canvas.renderMode = RenderMode.WorldSpace;
      canvas.sortingOrder = 5;

      CanvasGroup cg = root.GetComponent<CanvasGroup>();
      cg.interactable = false;
      cg.blocksRaycasts = false;

      // 1. Tên NPC (ngay trên đầu NPC)
      GameObject nameObj = new GameObject("NameText", typeof(RectTransform), typeof(TextMeshProUGUI));
      nameObj.transform.SetParent(root.transform, false);
      RectTransform nameRect = nameObj.GetComponent<RectTransform>();
      nameRect.anchorMin = new Vector2(0.5f, 0.5f);
      nameRect.anchorMax = new Vector2(0.5f, 0.5f);
      nameRect.sizeDelta = new Vector2(360f, 48f);
      nameRect.anchoredPosition = new Vector2(0f, -22f);

      TextMeshProUGUI nameTmp = nameObj.GetComponent<TextMeshProUGUI>();
      if (rpgFont != null) nameTmp.font = rpgFont;
      nameTmp.text = "NPC Name";
      nameTmp.fontSize = 34f;
      nameTmp.fontStyle = FontStyles.Bold;
      nameTmp.alignment = TextAlignmentOptions.Center;
      nameTmp.textWrappingMode = TextWrappingModes.NoWrap;
      nameTmp.color = new Color(1f, 0.96f, 0.86f, 1f);
      nameTmp.outlineWidth = 0.24f;
      nameTmp.outlineColor = new Color32(15, 12, 10, 235);
      nameTmp.raycastTarget = false;

      // 2. Icon (cao hơn tên một chút)
      GameObject iconObj = new GameObject("Icon", typeof(RectTransform), typeof(Image));
      iconObj.transform.SetParent(root.transform, false);
      RectTransform iconRect = iconObj.GetComponent<RectTransform>();
      iconRect.anchorMin = new Vector2(0.5f, 0.5f);
      iconRect.anchorMax = new Vector2(0.5f, 0.5f);
      iconRect.sizeDelta = new Vector2(68f, 68f);
      iconRect.anchoredPosition = new Vector2(0f, 36f);

      Image iconImg = iconObj.GetComponent<Image>();
      iconImg.sprite = questSprite;
      iconImg.preserveAspect = true;
      iconImg.raycastTarget = false;

      // Gán tham chiếu cho NpcHeadUI
      NpcHeadUI headUI = root.GetComponent<NpcHeadUI>();
      SerializedObject so = new SerializedObject(headUI);
      so.FindProperty("worldSpaceCanvas").objectReferenceValue = canvas;
      so.FindProperty("canvasGroup").objectReferenceValue = cg;
      so.FindProperty("iconImage").objectReferenceValue = iconImg;
      so.FindProperty("nameText").objectReferenceValue = nameTmp;
      so.FindProperty("questAvailableSprite").objectReferenceValue = questSprite;
      so.FindProperty("questCompletedSprite").objectReferenceValue = questDoneSprite;
      so.ApplyModifiedPropertiesWithoutUndo();

      if (!AssetDatabase.IsValidFolder("Assets/Prefabs/RPG"))
      {
        AssetDatabase.CreateFolder("Assets/Prefabs", "RPG");
      }

      GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
      Object.DestroyImmediate(root);
      AssetDatabase.SaveAssets();
      Debug.Log($"<color=green>[QuestNpcSetupEditor]</color> ✅ Đã tạo Prefab: {PrefabPath}");
      return savedPrefab;
    }

    [MenuItem("Infinite Labyrinth/Quest/2. Setup NPC Head UIs in LandScene")]
    public static void SetupLandSceneNpcs()
    {
      GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
      if (prefab == null)
      {
        prefab = CreateOrUpdatePrefab();
      }

      Sprite blacksmithSprite = AssetDatabase.LoadAssetAtPath<Sprite>(BlacksmithIconPath);
      Sprite equipShopSprite = AssetDatabase.LoadAssetAtPath<Sprite>(EquipmentShopIconPath);
      Sprite suppliesShopSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SuppliesShopIconPath);
      Sprite questSprite = AssetDatabase.LoadAssetAtPath<Sprite>(QuestIconPath);
      Sprite questDoneSprite = AssetDatabase.LoadAssetAtPath<Sprite>(QuestCompletedIconPath);

      int updatedCount = 0;

      // 1. Setup 3 NPC dịch vụ (Blacksmith & 2 Shop)
      var blacksmith = Object.FindAnyObjectByType<BlacksmithInteractable>();
      if (blacksmith != null)
      {
        AttachOrUpdateHeadUI(blacksmith.gameObject, prefab, NpcHeadIconMode.FixedIcon, blacksmith.TargetName, blacksmithSprite, questSprite, questDoneSprite);
        updatedCount++;
      }

      var shops = Object.FindObjectsByType<ShopInteractable>();
      foreach (var shop in shops)
      {
        Sprite shopIcon = shop.gameObject.name.Contains("Equipment") ? equipShopSprite : suppliesShopSprite;
        AttachOrUpdateHeadUI(shop.gameObject, prefab, NpcHeadIconMode.FixedIcon, shop.TargetName, shopIcon, questSprite, questDoneSprite);
        updatedCount++;
      }

      // 2. Setup các NPC tĩnh trong nhóm "Static NPC"
      GameObject staticNpcGroup = GameObject.Find("Static NPC");
      if (staticNpcGroup != null)
      {
        foreach (Transform child in staticNpcGroup.transform)
        {
          QuestGiverInteractable questGiver = child.GetComponent<QuestGiverInteractable>();
          if (questGiver == null)
          {
            questGiver = Undo.AddComponent<QuestGiverInteractable>(child.gameObject);
            questGiver.Configure(SuggestNpcDisplayName(child.name));
          }

          AttachOrUpdateHeadUI(child.gameObject, prefab, NpcHeadIconMode.QuestState, questGiver.TargetName, null, questSprite, questDoneSprite, questGiver);
          updatedCount++;
        }
      }

      EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
      EditorSceneManager.SaveOpenScenes();
      Debug.Log($"<color=green>[QuestNpcSetupEditor]</color> ✅ Đã cấu hình Head UI cho {updatedCount} NPC trong LandScene!");
    }

    [MenuItem("Infinite Labyrinth/Quest/3. Setup DialogueUI in Canvas Prefab")]
    public static void SetupDialogueUIPrefab()
    {
      const string canvasPrefabPath = "Assets/UI RPG/Canvas.prefab";
      GameObject root = PrefabUtility.LoadPrefabContents(canvasPrefabPath);
      if (root == null)
      {
        Debug.LogError($"[QuestNpcSetupEditor] Không tìm thấy {canvasPrefabPath}");
        return;
      }

      try
      {
        Transform dialogueTr = root.transform.Find("DialogueUI");
        if (dialogueTr == null)
        {
          Debug.LogError("[QuestNpcSetupEditor] Không tìm thấy DialogueUI bên trong Canvas.prefab!");
          return;
        }

        GameObject dialogueObj = dialogueTr.gameObject;
        dialogueObj.SetActive(true);

        CanvasGroup cg = dialogueObj.GetComponent<CanvasGroup>();
        if (cg == null) cg = dialogueObj.AddComponent<CanvasGroup>();
        cg.alpha = 0f;
        cg.interactable = false;
        cg.blocksRaycasts = false;

        DialogueUIController controller = dialogueObj.GetComponent<DialogueUIController>();
        if (controller == null) controller = dialogueObj.AddComponent<DialogueUIController>();

        Transform choiceTr = dialogueTr.Find("ChoiceContainer");
        if (choiceTr == null)
        {
          GameObject choiceObj = new GameObject("ChoiceContainer", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
          choiceObj.transform.SetParent(dialogueTr, false);
          choiceTr = choiceObj.transform;

          RectTransform choiceRect = choiceObj.GetComponent<RectTransform>();
          choiceRect.anchorMin = new Vector2(1f, 1f);
          choiceRect.anchorMax = new Vector2(1f, 1f);
          choiceRect.pivot = new Vector2(1f, 0f);
          choiceRect.anchoredPosition = new Vector2(-140f, 18f);
          choiceRect.sizeDelta = new Vector2(300f, 140f);

          VerticalLayoutGroup vlg = choiceObj.GetComponent<VerticalLayoutGroup>();
          vlg.spacing = 10f;
          vlg.childAlignment = TextAnchor.LowerRight;
          vlg.childControlWidth = false;
          vlg.childControlHeight = false;
          vlg.childForceExpandWidth = false;
          vlg.childForceExpandHeight = false;

          ContentSizeFitter csf = choiceObj.GetComponent<ContentSizeFitter>();
          csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
          csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

          Transform interactTemplateTr = FindChildRecursive(root.transform, "InteractUI");
          CreateChoiceButtonFromTemplate(choiceTr, interactTemplateTr, "ChoicePrimary", "Accept Quest", "F");
          CreateChoiceButtonFromTemplate(choiceTr, interactTemplateTr, "ChoiceSecondary", "Decline", "Esc");

          choiceObj.SetActive(false);
        }

        controller.AutoFindReferences();
        EditorUtility.SetDirty(dialogueObj);
        PrefabUtility.SaveAsPrefabAsset(root, canvasPrefabPath);
        Debug.Log("<color=green>[QuestNpcSetupEditor]</color> ✅ Đã cấu hình DialogueUI & ChoiceContainer trong Assets/UI RPG/Canvas.prefab!");
      }
      finally
      {
        PrefabUtility.UnloadPrefabContents(root);
      }
    }

    private static void CreateChoiceButtonFromTemplate(Transform parent, Transform interactTemplate, string buttonName, string labelText, string keyLabel)
    {
      GameObject btnObj;
      if (interactTemplate != null)
      {
        btnObj = Object.Instantiate(interactTemplate.gameObject, parent);
        btnObj.name = buttonName;
        btnObj.SetActive(true);

        var promptComp = btnObj.GetComponent<InteractPromptUI>();
        if (promptComp != null) Object.DestroyImmediate(promptComp);

        var clickComp = btnObj.GetComponent<InteractionSlotClickHandler>();
        if (clickComp != null) Object.DestroyImmediate(clickComp);

        var oldCg = btnObj.GetComponent<CanvasGroup>();
        if (oldCg != null) Object.DestroyImmediate(oldCg);

        Transform holdFill = btnObj.transform.Find("KeyIcon/HoldFill") ?? btnObj.transform.Find("HoldFill");
        if (holdFill != null) holdFill.gameObject.SetActive(false);

        Transform corner = btnObj.transform.Find("Corner");
        if (corner != null) corner.gameObject.SetActive(buttonName == "ChoicePrimary");

        Transform iconCorner = btnObj.transform.Find("KeyIcon/Corner");
        if (iconCorner != null) iconCorner.gameObject.SetActive(buttonName == "ChoicePrimary");

        var label = btnObj.transform.Find("PickupText")?.GetComponent<TextMeshProUGUI>()
                 ?? btnObj.GetComponentInChildren<TextMeshProUGUI>();
        if (label != null) label.text = labelText;

        var keyTxt = btnObj.transform.Find("KeyIcon/Text")?.GetComponent<TextMeshProUGUI>();
        if (keyTxt != null)
        {
          keyTxt.text = keyLabel;
          if (keyLabel.Length > 1) keyTxt.fontSize = 15f;
        }
      }
      else
      {
        btnObj = new GameObject(buttonName, typeof(RectTransform), typeof(Image));
        btnObj.transform.SetParent(parent, false);
        RectTransform rt = btnObj.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(300f, 64f);
        btnObj.GetComponent<Image>().color = new Color(0.12f, 0.1f, 0.08f, 0.92f);

        GameObject txtObj = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        txtObj.transform.SetParent(btnObj.transform, false);
        RectTransform trt = txtObj.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.sizeDelta = Vector2.zero;
        var tmp = txtObj.GetComponent<TextMeshProUGUI>();
        tmp.text = labelText;
        tmp.fontSize = 22f;
        tmp.alignment = TextAlignmentOptions.Center;
      }

      Button btn = btnObj.GetComponent<Button>();
      if (btn == null) btn = btnObj.AddComponent<Button>();
      Navigation nav = btn.navigation;
      nav.mode = Navigation.Mode.None;
      btn.navigation = nav;
    }

    private static Transform FindChildRecursive(Transform root, string targetName)
    {
      if (root == null) return null;
      if (root.name == targetName) return root;
      for (int i = 0; i < root.childCount; i++)
      {
        Transform found = FindChildRecursive(root.GetChild(i), targetName);
        if (found != null) return found;
      }
      return null;
    }

    [MenuItem("Infinite Labyrinth/Quest/4. Setup QuestList Scroll in PauseCanvas Prefab")]
    public static void SetupPauseQuestListPrefab()
    {
      const string pausePrefabPath = "Assets/UI RPG/PauseCanvas.prefab";
      GameObject root = PrefabUtility.LoadPrefabContents(pausePrefabPath);
      if (root == null)
      {
        Debug.LogError($"[QuestNpcSetupEditor] Không tìm thấy {pausePrefabPath}");
        return;
      }

      try
      {
        Transform pauseMenuTr = root.transform.Find("PauseMenuUI");
        if (pauseMenuTr == null)
        {
          Debug.LogError("[QuestNpcSetupEditor] Không tìm thấy PauseMenuUI trong PauseCanvas.prefab!");
          return;
        }

        Transform questListTr = FindChildRecursive(pauseMenuTr, "QuestListVerticalView");
        if (questListTr == null)
        {
          Debug.LogError("[QuestNpcSetupEditor] Không tìm thấy QuestListVerticalView trong PauseCanvas.prefab!");
          return;
        }

        // 1. Bọc QuestListVerticalView vào QuestScrollView + Viewport (RectMask2D) nếu chưa có
        ScrollRect scrollRect = questListTr.GetComponentInParent<ScrollRect>();
        if (scrollRect == null)
        {
          RectTransform listRect = questListTr as RectTransform;
          GameObject scrollObj = new GameObject("QuestScrollView", typeof(RectTransform), typeof(Image), typeof(ScrollRect));
          scrollObj.transform.SetParent(pauseMenuTr, false);
          scrollObj.transform.SetSiblingIndex(questListTr.GetSiblingIndex());

          RectTransform scrollRt = scrollObj.GetComponent<RectTransform>();
          scrollRt.anchorMin = listRect.anchorMin;
          scrollRt.anchorMax = listRect.anchorMax;
          scrollRt.pivot = listRect.pivot;
          scrollRt.anchoredPosition = listRect.anchoredPosition;
          scrollRt.sizeDelta = listRect.sizeDelta;

          Image scrollBg = scrollObj.GetComponent<Image>();
          scrollBg.color = new Color(0f, 0f, 0f, 0f);
          scrollBg.raycastTarget = true;

          GameObject viewportObj = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D));
          viewportObj.transform.SetParent(scrollObj.transform, false);
          RectTransform vpRt = viewportObj.GetComponent<RectTransform>();
          vpRt.anchorMin = Vector2.zero;
          vpRt.anchorMax = Vector2.one;
          vpRt.offsetMin = new Vector2(0f, 24f);
          vpRt.offsetMax = new Vector2(0f, -24f);

          questListTr.SetParent(viewportObj.transform, false);
          listRect.anchorMin = new Vector2(0f, 1f);
          listRect.anchorMax = new Vector2(1f, 1f);
          listRect.pivot = new Vector2(0.5f, 1f);
          listRect.anchoredPosition = Vector2.zero;
          listRect.sizeDelta = new Vector2(0f, 0f);

          scrollRect = scrollObj.GetComponent<ScrollRect>();
          scrollRect.content = listRect;
          scrollRect.viewport = vpRt;
          scrollRect.horizontal = false;
          scrollRect.vertical = true;
          scrollRect.movementType = ScrollRect.MovementType.Clamped;
          scrollRect.scrollSensitivity = 25f;
        }

        // 2. Cấu hình VerticalLayoutGroup & ContentSizeFitter cho QuestListVerticalView để ScrollRect tính đúng chiều cao
        VerticalLayoutGroup vlg = questListTr.GetComponent<VerticalLayoutGroup>();
        if (vlg != null)
        {
          if (vlg.spacing <= 0f) vlg.spacing = 12f;
          vlg.childAlignment = TextAnchor.UpperCenter;
        }

        ContentSizeFitter csf = questListTr.GetComponent<ContentSizeFitter>();
        if (csf == null) csf = questListTr.gameObject.AddComponent<ContentSizeFitter>();
        csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // 3. Thay InventorySlotUI trên RewardItem bằng QuestRewardSlotUI (tránh lỗi kéo-thả/túi đồ trong PauseCanvas)
        Transform questItemTr = questListTr.Find("QuestItem");
        if (questItemTr != null)
        {
          QuestItemUI itemUI = questItemTr.GetComponent<QuestItemUI>() ?? questItemTr.gameObject.AddComponent<QuestItemUI>();

          Transform rewardItemTr = FindChildRecursive(questItemTr, "RewardItem");
          if (rewardItemTr != null)
          {
            var oldInvSlot = rewardItemTr.GetComponent<InventorySlotUI>();
            if (oldInvSlot != null) Object.DestroyImmediate(oldInvSlot);

            var oldBtn = rewardItemTr.GetComponent<Button>();
            if (oldBtn != null) Object.DestroyImmediate(oldBtn);

            var rewardSlot = rewardItemTr.GetComponent<QuestRewardSlotUI>() ?? rewardItemTr.gameObject.AddComponent<QuestRewardSlotUI>();
            rewardSlot.AutoFindReferences();
          }

          itemUI.AutoFindReferences();
        }

        // 4. Gắn QuestListUI lên QuestListVerticalView và nạp Icon Quest / QuestCompleted
        QuestListUI listUI = questListTr.GetComponent<QuestListUI>() ?? questListTr.gameObject.AddComponent<QuestListUI>();
        listUI.AutoFindReferences();

        Sprite questSprite = AssetDatabase.LoadAssetAtPath<Sprite>(QuestIconPath);
        Sprite questDoneSprite = AssetDatabase.LoadAssetAtPath<Sprite>(QuestCompletedIconPath);
        SerializedObject soList = new SerializedObject(listUI);
        soList.FindProperty("scrollRect").objectReferenceValue = scrollRect;
        soList.FindProperty("contentContainer").objectReferenceValue = questListTr;
        if (questItemTr != null)
        {
          soList.FindProperty("questItemTemplate").objectReferenceValue = questItemTr.GetComponent<QuestItemUI>();
        }
        soList.FindProperty("questInProgressIcon").objectReferenceValue = questSprite;
        soList.FindProperty("questCompletedIcon").objectReferenceValue = questDoneSprite;
        soList.ApplyModifiedPropertiesWithoutUndo();

        // 5. Đồng bộ tham chiếu lên PauseMenuController
        PauseMenuController pauseCtrl = root.GetComponent<PauseMenuController>();
        if (pauseCtrl != null)
        {
          pauseCtrl.AutoFindReferences();
          EditorUtility.SetDirty(pauseCtrl);
        }

        EditorUtility.SetDirty(root);
        PrefabUtility.SaveAsPrefabAsset(root, pausePrefabPath);
        Debug.Log("<color=green>[QuestNpcSetupEditor]</color> ✅ Đã cấu hình QuestListVerticalView + ScrollRect trong Assets/UI RPG/PauseCanvas.prefab!");
      }
      finally
      {
        PrefabUtility.UnloadPrefabContents(root);
      }
    }

    [MenuItem("Infinite Labyrinth/Quest/5. Setup Main Quest Chain & Starter Sword")]
    public static void SetupMainQuestAndStarterSword()
    {
      // 1. Đảm bảo thư mục Assets/Resources/Quests tồn tại
      if (!AssetDatabase.IsValidFolder("Assets/Resources"))
        AssetDatabase.CreateFolder("Assets", "Resources");
      if (!AssetDatabase.IsValidFolder("Assets/Resources/Quests"))
        AssetDatabase.CreateFolder("Assets/Resources", "Quests");

      ItemData woodenSword = AssetDatabase.LoadAssetAtPath<ItemData>("Assets/ScriptableObjects/Items/Item_Sword_Wooden.asset");

      // 2. Tạo 3 Main Quest nối tiếp: Nhặt & Trang bị Kiếm -> Vào Làng Haven -> Vượt Tầng 1, 2, 3, 4...
      QuestData q3 = CreateOrUpdateQuestAsset(
        "Assets/Resources/Quests/MainQuest_03_ConquerLabyrinth.asset",
        id: "main_03_conquer_labyrinth",
        questName: "Conquer the Labyrinth",
        desc: "Enter the Labyrinth Portal and defeat the Boss of Floor {0}.",
        isMain: true,
        objType: QuestObjectiveType.ClearFloor,
        targetItem: null,
        locationId: "",
        targetAmount: 1,
        autoComplete: false,
        nextQuest: null,
        isEndlessFloor: true,
        goldReward: 150,
        expReward: 100
      );

      QuestData q2 = CreateOrUpdateQuestAsset(
        "Assets/Resources/Quests/MainQuest_02_EnterVillage.asset",
        id: "main_02_enter_village",
        questName: "Into Haven Village",
        desc: "Follow the road ahead into Haven Village to prepare for your journey.",
        isMain: true,
        objType: QuestObjectiveType.ReachLocation,
        targetItem: null,
        locationId: "haven_village",
        targetAmount: 1,
        autoComplete: true,
        nextQuest: q3,
        isEndlessFloor: false,
        goldReward: 50,
        expReward: 35
      );

      QuestData q1 = CreateOrUpdateQuestAsset(
        "Assets/Resources/Quests/MainQuest_01_WoodenSword.asset",
        id: "main_01_wooden_sword",
        questName: "A Warrior's First Blade",
        desc: "Pick up the Wooden Sword on the ground ahead [F] and equip it in your Inventory [Tab].",
        isMain: true,
        objType: QuestObjectiveType.EquipItem,
        targetItem: woodenSword,
        locationId: "",
        targetAmount: 1,
        autoComplete: true,
        nextQuest: q2,
        isEndlessFloor: false,
        goldReward: 25,
        expReward: 20
      );

      AssetDatabase.SaveAssets();

      // 3. Tạo Prefab kiếm gỗ nằm ngang dưới đất: StarterWoodenSwordPickup.prefab
      const string basePickupPath = "Assets/Prefabs/RPG/WorldItemPickup.prefab";
      const string starterPrefabPath = "Assets/Prefabs/RPG/StarterWoodenSwordPickup.prefab";
      GameObject basePickup = AssetDatabase.LoadAssetAtPath<GameObject>(basePickupPath);
      if (basePickup != null)
      {
        GameObject temp = (GameObject)PrefabUtility.InstantiatePrefab(basePickup);
        PrefabUtility.UnpackPrefabInstance(temp, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        temp.name = "StarterWoodenSwordPickup";

        WorldItemPickup wip = temp.GetComponent<WorldItemPickup>();
        if (wip != null)
        {
          SerializedObject soWip = new SerializedObject(wip);
          soWip.FindProperty("itemData").objectReferenceValue = woodenSword;
          soWip.FindProperty("quantity").intValue = 1;
          soWip.FindProperty("isStaticRestingOnGround").boolValue = true;
          soWip.FindProperty("disableRarityGlow").boolValue = true;
          soWip.FindProperty("weaponDropScale").floatValue = 0.85f;
          soWip.FindProperty("restingLocalRotation").vector3Value = new Vector3(90f, 35f, 0f);
          soWip.FindProperty("restingLocalPosition").vector3Value = new Vector3(0f, 0.05f, 0f);
          soWip.ApplyModifiedPropertiesWithoutUndo();
        }

        if (temp.GetComponent<StarterWorldPickup>() == null)
        {
          temp.AddComponent<StarterWorldPickup>();
        }

        // Tắt RarityGlow & rương nhỏ trong Prefab, gắn sẵn model kiếm gỗ nằm ngang để nhìn thấy ngay trong Scene View
        Transform glowTr = temp.transform.Find("RarityGlow");
        if (glowTr != null) glowTr.gameObject.SetActive(false);

        Transform modelTr = temp.transform.Find("Model");
        if (modelTr != null)
        {
          for (int i = 0; i < modelTr.childCount; i++)
          {
            modelTr.GetChild(i).gameObject.SetActive(false);
          }

          if (woodenSword != null && woodenSword.WeaponVisualPrefab != null)
          {
            GameObject swordVisual = (GameObject)PrefabUtility.InstantiatePrefab(woodenSword.WeaponVisualPrefab, modelTr);
            swordVisual.name = "SpawnedWeaponVisual";
            swordVisual.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            swordVisual.transform.localRotation = Quaternion.Euler(90f, 35f, 0f);
            swordVisual.transform.localScale = Vector3.one * 0.85f;
          }
        }

        PrefabUtility.SaveAsPrefabAsset(temp, starterPrefabPath);
        Object.DestroyImmediate(temp);
        Debug.Log($"<color=green>[QuestNpcSetupEditor]</color> ✅ Đã tạo Prefab kiếm gỗ nằm đất: {starterPrefabPath}");
      }

      // 4. Gỡ bỏ vũ khí mặc định trên InventoryManager trong CoreSystems & gắn QuestManager
      const string corePrefabPath = "Assets/Prefabs/Core/CoreSystems.prefab";
      GameObject coreRoot = PrefabUtility.LoadPrefabContents(corePrefabPath);
      if (coreRoot != null)
      {
        try
        {
          var invMgr = coreRoot.GetComponentInChildren<InventoryManager>(true);
          if (invMgr != null)
          {
            SerializedObject soInv = new SerializedObject(invMgr);
            soInv.FindProperty("starterWeapon").objectReferenceValue = null;
            soInv.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(invMgr);
          }

          var qm = coreRoot.GetComponentInChildren<QuestManager>(true);
          if (qm == null)
          {
            GameObject qmObj = new GameObject("QuestManager");
            qmObj.transform.SetParent(coreRoot.transform, false);
            qm = qmObj.AddComponent<QuestManager>();
          }
          SerializedObject soQm = new SerializedObject(qm);
          soQm.FindProperty("initialMainQuest").objectReferenceValue = q1;
          var listProp = soQm.FindProperty("allQuests");
          listProp.ClearArray();
          QuestData[] mains = new[] { q1, q2, q3 };
          for (int i = 0; i < mains.Length; i++)
          {
            listProp.InsertArrayElementAtIndex(i);
            listProp.GetArrayElementAtIndex(i).objectReferenceValue = mains[i];
          }
          soQm.ApplyModifiedPropertiesWithoutUndo();
          EditorUtility.SetDirty(qm);

          PrefabUtility.SaveAsPrefabAsset(coreRoot, corePrefabPath);
          Debug.Log("<color=green>[QuestNpcSetupEditor]</color> ✅ Đã cập nhật CoreSystems.prefab (starterWeapon = null, QuestManager ready).");
        }
        finally
        {
          PrefabUtility.UnloadPrefabContents(coreRoot);
        }
      }

      // 5. Đặt kiếm gỗ trước mặt Player và vùng Trigger vào làng trong LandScene
      GameObject starterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(starterPrefabPath);
      GameObject playerObj = GameObject.FindWithTag("Player");
      if (starterPrefab != null && playerObj != null)
      {
        StarterWorldPickup existingSword = Object.FindAnyObjectByType<StarterWorldPickup>();
        if (existingSword == null)
        {
          Vector3 forwardPos = playerObj.transform.position + playerObj.transform.forward * 2.2f;
          if (Physics.Raycast(forwardPos + Vector3.up * 3f, Vector3.down, out RaycastHit hit, 10f, ~0, QueryTriggerInteraction.Ignore))
          {
            forwardPos.y = hit.point.y + 0.02f;
          }
          else
          {
            forwardPos.y = playerObj.transform.position.y;
          }

          GameObject swordInstance = (GameObject)PrefabUtility.InstantiatePrefab(starterPrefab);
          swordInstance.name = "StarterWoodenSwordPickup";
          swordInstance.transform.position = forwardPos;
          swordInstance.transform.rotation = Quaternion.identity;
          Undo.RegisterCreatedObjectUndo(swordInstance, "Place Starter Wooden Sword");
          Debug.Log($"<color=green>[QuestNpcSetupEditor]</color> 🗡️ Đã đặt Kiếm Gỗ Tân Thủ trước mặt Player tại {forwardPos}");
        }
      }

      // Tạo HavenVillageEntranceTrigger trên đường tiến vào làng
      QuestLocationTrigger existingTrigger = Object.FindAnyObjectByType<QuestLocationTrigger>();
      if (existingTrigger == null)
      {
        GameObject trigObj = new GameObject("HavenVillageEntranceTrigger", typeof(BoxCollider), typeof(QuestLocationTrigger));
        trigObj.transform.position = new Vector3(205f, 22f, 225f);
        BoxCollider box = trigObj.GetComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(60f, 12f, 12f);

        SerializedObject soTrig = new SerializedObject(trigObj.GetComponent<QuestLocationTrigger>());
        soTrig.FindProperty("locationId").stringValue = "haven_village";
        soTrig.ApplyModifiedPropertiesWithoutUndo();

        Undo.RegisterCreatedObjectUndo(trigObj, "Create Haven Village Entrance Trigger");
        Debug.Log("<color=green>[QuestNpcSetupEditor]</color> 🏘️ Đã tạo HavenVillageEntranceTrigger tại cổng vào Làng Haven (z=225).");
      }

      // Đồng bộ override trên [CORE_SYSTEMS] trong LandScene nếu có
      var sceneInv = Object.FindAnyObjectByType<InventoryManager>();
      if (sceneInv != null)
      {
        SerializedObject soSceneInv = new SerializedObject(sceneInv);
        var starterProp = soSceneInv.FindProperty("starterWeapon");
        starterProp.objectReferenceValue = null;
        soSceneInv.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(sceneInv);
      }

      EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
      EditorSceneManager.SaveOpenScenes();
      AssetDatabase.SaveAssets();
      Debug.Log("<color=green>[QuestNpcSetupEditor]</color> ✅ Hoàn tất thiết lập Main Quest Chain & Starter Wooden Sword!");
    }

    private static QuestData CreateOrUpdateQuestAsset(
      string assetPath,
      string id,
      string questName,
      string desc,
      bool isMain,
      QuestObjectiveType objType,
      ItemData targetItem,
      string locationId,
      int targetAmount,
      bool autoComplete,
      QuestData nextQuest,
      bool isEndlessFloor,
      int goldReward,
      int expReward)
    {
      QuestData quest = AssetDatabase.LoadAssetAtPath<QuestData>(assetPath);
      if (quest == null)
      {
        quest = ScriptableObject.CreateInstance<QuestData>();
        AssetDatabase.CreateAsset(quest, assetPath);
      }

      SerializedObject so = new SerializedObject(quest);
      so.FindProperty("questId").stringValue = id;
      so.FindProperty("questName").stringValue = questName;
      so.FindProperty("description").stringValue = desc;
      so.FindProperty("questGiverName").stringValue = "Main Story";
      so.FindProperty("isMainQuest").boolValue = isMain;
      so.FindProperty("objectiveType").enumValueIndex = (int)objType;
      so.FindProperty("targetItem").objectReferenceValue = targetItem;
      so.FindProperty("consumeItemOnTurnIn").boolValue = false;
      so.FindProperty("targetLocationId").stringValue = locationId;
      so.FindProperty("targetAmount").intValue = targetAmount;
      so.FindProperty("autoCompleteOnObjectivesMet").boolValue = autoComplete;
      so.FindProperty("nextAutoQuest").objectReferenceValue = nextQuest;
      so.FindProperty("isEndlessFloorQuest").boolValue = isEndlessFloor;
      so.FindProperty("goldReward").intValue = goldReward;
      so.FindProperty("expReward").intValue = expReward;
      so.ApplyModifiedPropertiesWithoutUndo();
      EditorUtility.SetDirty(quest);
      return quest;
    }

    [MenuItem("Infinite Labyrinth/Quest/7. Apply Polish (NpcHeadUI, QuestTracker, Selection, Audio)")]
    public static void ApplyQuestPolishAndBindings()
    {
      const string defaultGradientPath = "Assets/Resources/Color Gradient Presets/TxtGra_Default.asset";
      const string questReceivedAudioPath = "Assets/Audio/UI/QuestReceived.mp3";
      const string questCompletedAudioPath = "Assets/Audio/UI/QuestCompletedSFX.mp3";
      const string canvasPrefabPath = "Assets/UI RPG/Canvas.prefab";
      const string pausePrefabPath = "Assets/UI RPG/PauseCanvas.prefab";
      const string corePrefabPath = "Assets/Prefabs/Core/CoreSystems.prefab";

      TMP_ColorGradient defaultGradient = AssetDatabase.LoadAssetAtPath<TMP_ColorGradient>(defaultGradientPath);

      // 1. Cập nhật NpcHeadUI trên TẤT CẢ NPC trong scene (bao gồm cả NPC nhận Quest và 3 NPC chức năng: Blacksmith, Shop):
      //    - Tên dùng gradient TxtGra_Default
      //    - Icon to gấp đôi (136x136) và cao hơn một chút (y = 76)
      NpcHeadUI[] allHeadUIs = Object.FindObjectsByType<NpcHeadUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
      if (allHeadUIs != null && allHeadUIs.Length > 0)
      {
        foreach (var headUI in allHeadUIs)
        {
          if (headUI == null) continue;

          Transform nameTr = headUI.transform.Find("NameText");
          if (nameTr != null)
          {
            var tmp = nameTr.GetComponent<TextMeshProUGUI>();
            if (tmp != null && defaultGradient != null)
            {
              tmp.color = Color.white;
              tmp.enableVertexGradient = true;
              tmp.colorGradientPreset = defaultGradient;
              EditorUtility.SetDirty(tmp);
            }
          }

          Transform iconTr = headUI.transform.Find("Icon");
          if (iconTr != null)
          {
            RectTransform iconRect = iconTr as RectTransform;
            if (iconRect != null)
            {
              iconRect.sizeDelta = new Vector2(136f, 136f);
              iconRect.anchoredPosition = new Vector2(0f, 76f);
              EditorUtility.SetDirty(iconRect);
            }
          }

          headUI.RefreshDisplay();
          EditorUtility.SetDirty(headUI);
        }
        Debug.Log($"<color=green>[QuestNpcSetupEditor]</color> ✅ Đã áp dụng TxtGra_Default + Icon 136x136 (y=76) cho {allHeadUIs.Length} NPC (Quest & Chức năng) trong Scene.");
      }

      // 2. Gắn QuestSelectedDetailsUI vào Canvas.prefab -> QuestSelectedDetails
      GameObject canvasRoot = PrefabUtility.LoadPrefabContents(canvasPrefabPath);
      if (canvasRoot != null)
      {
        try
        {
          Transform detailsTr = FindChildRecursive(canvasRoot.transform, "QuestSelectedDetails");
          if (detailsTr != null)
          {
            GameObject detailsObj = detailsTr.gameObject;
            detailsObj.SetActive(true);

            CanvasGroup cg = detailsObj.GetComponent<CanvasGroup>();
            if (cg == null) cg = detailsObj.AddComponent<CanvasGroup>();
            cg.interactable = false;
            cg.blocksRaycasts = false;
            cg.alpha = 0f;

            var trackerUI = detailsObj.GetComponent<QuestSelectedDetailsUI>();
            if (trackerUI == null) trackerUI = detailsObj.AddComponent<QuestSelectedDetailsUI>();
            trackerUI.AutoFindReferences();
            EditorUtility.SetDirty(detailsObj);
            PrefabUtility.SaveAsPrefabAsset(canvasRoot, canvasPrefabPath);
            Debug.Log("<color=green>[QuestNpcSetupEditor]</color> ✅ Đã gắn QuestSelectedDetailsUI vào Canvas.prefab.");
          }
          else
          {
            Debug.LogWarning("[QuestNpcSetupEditor] Không tìm thấy QuestSelectedDetails trong Canvas.prefab.");
          }
        }
        finally
        {
          PrefabUtility.UnloadPrefabContents(canvasRoot);
        }
      }

      // 3. Cấu hình Button & CurrentSelectedQuest trên QuestItem trong PauseCanvas.prefab
      GameObject pauseRoot = PrefabUtility.LoadPrefabContents(pausePrefabPath);
      if (pauseRoot != null)
      {
        try
        {
          Transform questItemTr = FindChildRecursive(pauseRoot.transform, "QuestItem");
          if (questItemTr != null)
          {
            Button btn = questItemTr.GetComponent<Button>();
            if (btn == null) btn = questItemTr.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            Navigation nav = btn.navigation;
            nav.mode = Navigation.Mode.None;
            btn.navigation = nav;

            Transform curSelTr = questItemTr.Find("CurrentSelectedQuest");
            if (curSelTr != null)
            {
              var img = curSelTr.GetComponent<Image>();
              if (img != null) img.raycastTarget = false;
              curSelTr.gameObject.SetActive(false);
            }

            var itemUI = questItemTr.GetComponent<QuestItemUI>();
            if (itemUI != null)
            {
              itemUI.AutoFindReferences();
              EditorUtility.SetDirty(itemUI);
            }

            PrefabUtility.SaveAsPrefabAsset(pauseRoot, pausePrefabPath);
            Debug.Log("<color=green>[QuestNpcSetupEditor]</color> ✅ Đã gắn Button + CurrentSelectedQuest cho QuestItem trong PauseCanvas.prefab.");
          }
        }
        finally
        {
          PrefabUtility.UnloadPrefabContents(pauseRoot);
        }
      }

      // 4. Gán 2 AudioClip QuestReceived & QuestCompletedSFX vào AudioManager trong CoreSystems.prefab & Scene
      AudioClip receivedClip = AssetDatabase.LoadAssetAtPath<AudioClip>(questReceivedAudioPath);
      AudioClip completedClip = AssetDatabase.LoadAssetAtPath<AudioClip>(questCompletedAudioPath);

      GameObject coreRoot = PrefabUtility.LoadPrefabContents(corePrefabPath);
      if (coreRoot != null)
      {
        try
        {
          var am = coreRoot.GetComponentInChildren<AudioManager>(true);
          if (am != null)
          {
            SerializedObject soAm = new SerializedObject(am);
            soAm.FindProperty("questReceivedClip").objectReferenceValue = receivedClip;
            soAm.FindProperty("questCompletedClip").objectReferenceValue = completedClip;
            soAm.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(am);
            PrefabUtility.SaveAsPrefabAsset(coreRoot, corePrefabPath);
            Debug.Log("<color=green>[QuestNpcSetupEditor]</color> ✅ Đã gán QuestReceived & QuestCompletedSFX vào CoreSystems.prefab -> AudioManager.");
          }
        }
        finally
        {
          PrefabUtility.UnloadPrefabContents(coreRoot);
        }
      }

      var sceneAm = Object.FindAnyObjectByType<AudioManager>();
      if (sceneAm != null)
      {
        SerializedObject soSceneAm = new SerializedObject(sceneAm);
        soSceneAm.FindProperty("questReceivedClip").objectReferenceValue = receivedClip;
        soSceneAm.FindProperty("questCompletedClip").objectReferenceValue = completedClip;
        soSceneAm.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(sceneAm);
      }

      EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
      EditorSceneManager.SaveOpenScenes();
      AssetDatabase.SaveAssets();
      Debug.Log("<color=green>[QuestNpcSetupEditor]</color> ✅ Hoàn tất Bước Polish: NpcHeadUI, QuestSelectedDetails, Pause Selection & Quest SFX!");
    }

    [MenuItem("Infinite Labyrinth/Quest/8. Setup RewardItem Rarity & ItemDetailPopup in PauseCanvas")]
    public static void SetupPauseRewardRarityAndDetailPopup()
    {
      const string pausePrefabPath = "Assets/UI RPG/PauseCanvas.prefab";
      const string detailPopupPrefabPath = "Assets/Prefabs/RPG/ItemDetailPopup.prefab";

      GameObject popupPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(detailPopupPrefabPath);
      if (popupPrefab == null)
      {
        Debug.LogError($"[QuestNpcSetupEditor] Không tìm thấy {detailPopupPrefabPath}!");
        return;
      }

      GameObject pauseRoot = PrefabUtility.LoadPrefabContents(pausePrefabPath);
      if (pauseRoot == null)
      {
        Debug.LogError($"[QuestNpcSetupEditor] Không mở được {pausePrefabPath}!");
        return;
      }

      try
      {
        Transform pauseMenuTr = FindChildRecursive(pauseRoot.transform, "PauseMenuUI");
        if (pauseMenuTr == null)
        {
          Debug.LogError("[QuestNpcSetupEditor] Không tìm thấy PauseMenuUI trong PauseCanvas.prefab!");
          return;
        }

        // 1. Cấu hình RewardItem template giống InventorySlot (nền tối Slot_Base + Button + QuestRewardSlotUI)
        Transform rewardItemTr = FindChildRecursive(pauseMenuTr, "RewardItem");
        if (rewardItemTr != null)
        {
          Image rootImg = rewardItemTr.GetComponent<Image>();
          if (rootImg != null)
          {
            rootImg.color = Color.white;
            rootImg.raycastTarget = true;
          }

          Button btn = rewardItemTr.GetComponent<Button>();
          if (btn == null)
          {
            btn = rewardItemTr.gameObject.AddComponent<Button>();
          }
          if (rootImg != null)
          {
            btn.targetGraphic = rootImg;
          }

          ColorBlock colors = btn.colors;
          colors.normalColor = new Color(0.078431375f, 0.08235294f, 0.0627451f, 0.88235295f);
          colors.highlightedColor = new Color(0.20784314f, 0.1764706f, 0.11764706f, 0.88235295f);
          colors.pressedColor = new Color(0.20784314f, 0.1764706f, 0.11764706f, 0.88235295f);
          colors.selectedColor = new Color(0.078431375f, 0.08235294f, 0.0627451f, 0.88235295f);
          colors.disabledColor = new Color(0.078431375f, 0.08235294f, 0.0627451f, 0.88235295f);
          colors.colorMultiplier = 1f;
          colors.fadeDuration = 0.1f;
          btn.colors = colors;

          QuestRewardSlotUI rewardSlot = rewardItemTr.GetComponent<QuestRewardSlotUI>();
          if (rewardSlot == null)
          {
            rewardSlot = rewardItemTr.gameObject.AddComponent<QuestRewardSlotUI>();
          }
          rewardSlot.AutoFindReferences();
          EditorUtility.SetDirty(rewardItemTr.gameObject);
        }
        else
        {
          Debug.LogWarning("[QuestNpcSetupEditor] Không tìm thấy RewardItem trong PauseMenuUI.");
        }

        // 2. Gắn/kiểm tra ItemDetailPopup dưới PauseMenuUI để xem thông tin chi tiết khi bấm RewardItem
        ItemDetailPopupUI existingPopup = pauseRoot.GetComponentInChildren<ItemDetailPopupUI>(true);
        if (existingPopup == null)
        {
          GameObject popupInstance = (GameObject)PrefabUtility.InstantiatePrefab(popupPrefab, pauseMenuTr);
          popupInstance.name = "ItemDetailPopup";
          existingPopup = popupInstance.GetComponent<ItemDetailPopupUI>();
        }

        if (existingPopup != null)
        {
          if (existingPopup.transform.parent != pauseMenuTr)
          {
            existingPopup.transform.SetParent(pauseMenuTr, false);
          }
          existingPopup.transform.SetAsLastSibling();
          existingPopup.AutoFindReferences();
          existingPopup.gameObject.SetActive(false);
          EditorUtility.SetDirty(existingPopup.gameObject);
        }

        // 3. Nối ItemDetailPopup cho QuestListUI & PauseMenuController
        QuestListUI questListUI = pauseRoot.GetComponentInChildren<QuestListUI>(true);
        if (questListUI != null && existingPopup != null)
        {
          questListUI.AutoFindReferences();
          SerializedObject soList = new SerializedObject(questListUI);
          soList.FindProperty("itemDetailPopup").objectReferenceValue = existingPopup;
          soList.ApplyModifiedPropertiesWithoutUndo();
          EditorUtility.SetDirty(questListUI);
        }

        PauseMenuController pauseController = pauseRoot.GetComponent<PauseMenuController>();
        if (pauseController != null && existingPopup != null)
        {
          pauseController.AutoFindReferences();
          SerializedObject soPause = new SerializedObject(pauseController);
          soPause.FindProperty("itemDetailPopup").objectReferenceValue = existingPopup;
          soPause.ApplyModifiedPropertiesWithoutUndo();
          EditorUtility.SetDirty(pauseController);
        }

        PrefabUtility.SaveAsPrefabAsset(pauseRoot, pausePrefabPath);
        AssetDatabase.SaveAssets();
        Debug.Log("<color=green>[QuestNpcSetupEditor]</color> ✅ Đã cấu hình RewardItem Rarity + Button và gắn ItemDetailPopup vào PauseCanvas.prefab!");
      }
      finally
      {
        PrefabUtility.UnloadPrefabContents(pauseRoot);
      }
    }

    [MenuItem("Infinite Labyrinth/Quest/9. Setup QuestWaypointMarker in Canvas Prefab")]
    public static void SetupQuestWaypointMarkerInCanvas()
    {
      const string canvasPrefabPath = "Assets/UI RPG/Canvas.prefab";
      const string sliderHandlePath = "Assets/UI RPG/GameUI/SliderHandle.png";

      Sprite handleSprite = AssetDatabase.LoadAssetAtPath<Sprite>(sliderHandlePath);
      if (handleSprite == null)
      {
        Debug.LogError($"[QuestNpcSetupEditor] Không tìm thấy Sprite tại {sliderHandlePath}!");
        return;
      }

      GameObject canvasRoot = PrefabUtility.LoadPrefabContents(canvasPrefabPath);
      if (canvasRoot == null)
      {
        Debug.LogError($"[QuestNpcSetupEditor] Không mở được {canvasPrefabPath}!");
        return;
      }

      try
      {
        TMP_FontAsset rpgFont = null;
        TMP_ColorGradient defaultGradient = AssetDatabase.LoadAssetAtPath<TMP_ColorGradient>("Assets/Resources/Color Gradient Presets/TxtGra_Default.asset");

        Transform detailsTr = FindChildRecursive(canvasRoot.transform, "QuestSelectedDetails");
        if (detailsTr != null)
        {
          var sampleTmp = detailsTr.GetComponentInChildren<TextMeshProUGUI>(true);
          if (sampleTmp != null) rpgFont = sampleTmp.font;
        }

        Transform existingTr = FindChildRecursive(canvasRoot.transform, "QuestWaypointMarker");
        GameObject markerObj;
        if (existingTr != null)
        {
          markerObj = existingTr.gameObject;
        }
        else
        {
          markerObj = new GameObject("QuestWaypointMarker", typeof(RectTransform), typeof(CanvasGroup), typeof(QuestWaypointMarkerUI));
          markerObj.transform.SetParent(canvasRoot.transform, false);
        }

        // Đặt cạnh QuestSelectedDetails để không đè lên DialogueUI / InventoryUI / DeadScreenUI
        if (detailsTr != null && detailsTr.parent == canvasRoot.transform)
        {
          markerObj.transform.SetSiblingIndex(detailsTr.GetSiblingIndex());
        }

        RectTransform rootRect = markerObj.GetComponent<RectTransform>();
        rootRect.anchorMin = new Vector2(0.5f, 0.5f);
        rootRect.anchorMax = new Vector2(0.5f, 0.5f);
        rootRect.pivot = new Vector2(0.5f, 0.5f);
        rootRect.sizeDelta = new Vector2(100f, 80f);
        rootRect.anchoredPosition = Vector2.zero;

        CanvasGroup cg = markerObj.GetComponent<CanvasGroup>();
        if (cg == null) cg = markerObj.AddComponent<CanvasGroup>();
        cg.interactable = false;
        cg.blocksRaycasts = false;
        cg.alpha = 0f;

        // 1. MarkerIcon (SliderHandle)
        Transform iconTr = markerObj.transform.Find("MarkerIcon");
        GameObject iconObj;
        if (iconTr != null)
        {
          iconObj = iconTr.gameObject;
        }
        else
        {
          iconObj = new GameObject("MarkerIcon", typeof(RectTransform), typeof(Image));
          iconObj.transform.SetParent(markerObj.transform, false);
        }

        RectTransform iconRect = iconObj.GetComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0.5f, 0.5f);
        iconRect.anchorMax = new Vector2(0.5f, 0.5f);
        iconRect.pivot = new Vector2(0.5f, 0.5f);
        iconRect.sizeDelta = new Vector2(36f, 36f);
        iconRect.anchoredPosition = new Vector2(0f, 8f);

        Image iconImg = iconObj.GetComponent<Image>();
        iconImg.sprite = handleSprite;
        iconImg.preserveAspect = true;
        iconImg.color = Color.white;
        iconImg.raycastTarget = false;

        // 2. DistanceText (bên dưới SliderHandle)
        Transform distTr = markerObj.transform.Find("DistanceText");
        GameObject distObj;
        if (distTr != null)
        {
          distObj = distTr.gameObject;
        }
        else
        {
          distObj = new GameObject("DistanceText", typeof(RectTransform), typeof(TextMeshProUGUI));
          distObj.transform.SetParent(markerObj.transform, false);
        }

        RectTransform distRect = distObj.GetComponent<RectTransform>();
        distRect.anchorMin = new Vector2(0.5f, 0.5f);
        distRect.anchorMax = new Vector2(0.5f, 0.5f);
        distRect.pivot = new Vector2(0.5f, 0.5f);
        distRect.sizeDelta = new Vector2(120f, 28f);
        distRect.anchoredPosition = new Vector2(0f, -20f);

        TextMeshProUGUI distTmp = distObj.GetComponent<TextMeshProUGUI>();
        if (rpgFont != null) distTmp.font = rpgFont;
        distTmp.fontSize = 18f;
        distTmp.fontStyle = FontStyles.Bold;
        distTmp.alignment = TextAlignmentOptions.Center;
        distTmp.enableWordWrapping = false;
        distTmp.raycastTarget = false;
        distTmp.text = "0m";
        distTmp.color = Color.white;
        if (defaultGradient != null)
        {
          distTmp.enableVertexGradient = true;
          distTmp.colorGradientPreset = defaultGradient;
        }
        distTmp.outlineWidth = 0.25f;
        distTmp.outlineColor = new Color32(10, 10, 10, 230);

        QuestWaypointMarkerUI markerUI = markerObj.GetComponent<QuestWaypointMarkerUI>();
        if (markerUI == null) markerUI = markerObj.AddComponent<QuestWaypointMarkerUI>();
        markerUI.AutoFindReferences();

        EditorUtility.SetDirty(markerObj);
        PrefabUtility.SaveAsPrefabAsset(canvasRoot, canvasPrefabPath);
        AssetDatabase.SaveAssets();
        Debug.Log("<color=green>[QuestNpcSetupEditor]</color> ✅ Đã tạo & gắn QuestWaypointMarker (SliderHandle + Distance) vào Assets/UI RPG/Canvas.prefab!");
      }
      finally
      {
        PrefabUtility.UnloadPrefabContents(canvasRoot);
      }
    }

    private static void AttachOrUpdateHeadUI(
      GameObject npcObj,
      GameObject prefab,
      NpcHeadIconMode mode,
      string displayName,
      Sprite fixedSprite,
      Sprite questSprite,
      Sprite questDoneSprite,
      QuestGiverInteractable questGiver = null)
    {
      NpcHeadUI existing = npcObj.GetComponentInChildren<NpcHeadUI>(true);
      if (existing == null)
      {
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, npcObj.transform);
        instance.name = "NpcHeadUI";
        instance.transform.localPosition = new Vector3(0f, 2.25f, 0f);
        instance.transform.localRotation = Quaternion.identity;
        existing = instance.GetComponent<NpcHeadUI>();
      }

      SerializedObject so = new SerializedObject(existing);
      so.FindProperty("iconMode").enumValueIndex = (int)mode;
      var nameProp = so.FindProperty("npcDisplayName");
      if (string.IsNullOrEmpty(nameProp.stringValue))
      {
        nameProp.stringValue = displayName;
      }
      so.FindProperty("fixedIconSprite").objectReferenceValue = fixedSprite;
      so.FindProperty("questAvailableSprite").objectReferenceValue = questSprite;
      so.FindProperty("questCompletedSprite").objectReferenceValue = questDoneSprite;
      if (questGiver != null)
      {
        so.FindProperty("questGiver").objectReferenceValue = questGiver;
      }
      so.ApplyModifiedPropertiesWithoutUndo();

      // Cập nhật hiển thị ngay trong Editor để dễ quan sát trong Scene View
      existing.RefreshDisplay();
      EditorUtility.SetDirty(existing);
      EditorUtility.SetDirty(npcObj);
    }

    private static string SuggestNpcDisplayName(string rawName)
    {
      if (rawName.Contains("MageFar")) return "Void Hermit Malakor";
      if (rawName.Contains("Mage (1)")) return "Scholar Vael";
      if (rawName.Contains("Mage")) return "Archmage Aldrin";
      if (rawName.Contains("Ranger")) return "Ranger Lyra";
      if (rawName.Contains("Rogue_Hooded")) return "Scout Gareth";
      if (rawName.Contains("Rogue (1)")) return "Shadow Wren";
      if (rawName.Contains("Knight")) return "Captain Rowan";
      return rawName;
    }
  }
}
#endif
