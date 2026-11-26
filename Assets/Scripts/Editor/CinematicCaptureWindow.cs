#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using InfiniteLabyrinth.Utils;

namespace InfiniteLabyrinth.Editor
{
  /// <summary>
  /// Cửa sổ điều khiển trực quan cho công cụ quay video nền & chụp ảnh Loading Screen khi Play Mode.
  /// </summary>
  public class CinematicCaptureWindow : EditorWindow
  {
    private const string LoadingDataPath = "Assets/Resources/LoadingScreenData.asset";

    [MenuItem("Infinite Labyrinth/🎥 Cinematic Video & Screenshot Tool", false, 50)]
    public static void ShowWindow()
    {
      var win = GetWindow<CinematicCaptureWindow>("Cinematic Capture");
      win.minSize = new Vector2(390, 460);
      win.Show();
    }

    private void OnInspectorUpdate()
    {
      if (Application.isPlaying)
      {
        Repaint();
      }
    }

    private void OnGUI()
    {
      EditorGUILayout.Space(6);
      EditorGUILayout.LabelField("🎥 QUAY VIDEO NỀN & CHỤP LOADING SCREEN", EditorStyles.boldLabel);
      EditorGUILayout.HelpBox(
        "Chạy Play ở LandScene / DungeonScene rồi dùng các nút hoặc phím tắt bên dưới:\n" +
        "• F8: Ẩn / Hiện toàn bộ UI Canvas\n" +
        "• F9: Freeze thế giới (TimeScale = 0) + Tự quay camera 360°\n" +
        "• F7: Chỉ Freeze Quái & NPC (vẫn điều khiển Player & Cam)\n" +
        "• F10: Chụp ảnh sạch không UI 1920x1080 cho Loading Screen",
        MessageType.Info);

      if (!Application.isPlaying || !CinematicCaptureHelper.HasInstance)
      {
        EditorGUILayout.Space(8);
        EditorGUILayout.HelpBox("Hãy bấm Play trong Unity Editor (ví dụ tại LandScene hoặc DungeonScene) để kích hoạt bảng điều khiển live.", MessageType.Warning);
        DrawQuickAssetButtons();
        return;
      }

      var helper = CinematicCaptureHelper.Instance;
      EditorGUILayout.Space(6);

      // 1. UI Toggle
      GUI.backgroundColor = helper.IsUiHidden ? new Color(1f, 0.78f, 0.4f) : Color.white;
      if (GUILayout.Button(helper.IsUiHidden ? "👁️ Hiện Lại Toàn Bộ UI (F8)" : "🙈 Ẩn Toàn Bộ UI Canvas (F8)", GUILayout.Height(32)))
      {
        helper.ToggleHideUI();
      }

      EditorGUILayout.Space(4);

      // 2. Freeze World + Auto Orbit
      GUI.backgroundColor = helper.IsWorldFrozenOrbit ? new Color(0.45f, 0.95f, 0.55f) : Color.white;
      if (GUILayout.Button(helper.IsWorldFrozenOrbit ? "⏹️ Tắt Freeze & Quay Cam 360° (F9)" : "🌀 Freeze Thế Giới & Quay Cam 360° (F9)", GUILayout.Height(34)))
      {
        helper.ToggleWorldFreezeOrbit();
      }

      // 3. Freeze Actors Only
      GUI.backgroundColor = helper.IsActorsFrozenOnly ? new Color(0.55f, 0.85f, 1f) : Color.white;
      if (GUILayout.Button(helper.IsActorsFrozenOnly ? "▶️ Mở Lại Quái & NPC (F7)" : "🧊 Chỉ Đóng Băng Quái & NPC — NV Chạy Tự Do (F7)", GUILayout.Height(30)))
      {
        helper.ToggleFreezeActorsOnly();
      }

      GUI.backgroundColor = Color.white;

      EditorGUILayout.Space(10);
      EditorGUILayout.LabelField("Thông Số Quay Camera 360°", EditorStyles.boldLabel);
      helper.orbitSpeedDegPerSec = EditorGUILayout.Slider("Tốc độ quay (°/giây)", helper.orbitSpeedDegPerSec, -45f, 45f);
      helper.orbitDistance = EditorGUILayout.Slider("Khoảng cách (m)", helper.orbitDistance, 1.5f, 20f);
      helper.orbitHeightOffset = EditorGUILayout.Slider("Độ cao Camera (m)", helper.orbitHeightOffset, -1f, 12f);

      EditorGUILayout.BeginHorizontal();
      if (GUILayout.Button("6°/s (60s/vòng)")) helper.orbitSpeedDegPerSec = 6f;
      if (GUILayout.Button("12°/s (30s/vòng)")) helper.orbitSpeedDegPerSec = 12f;
      if (GUILayout.Button("18°/s (20s/vòng)")) helper.orbitSpeedDegPerSec = 18f;
      if (GUILayout.Button("Đảo chiều")) helper.orbitSpeedDegPerSec = -helper.orbitSpeedDegPerSec;
      EditorGUILayout.EndHorizontal();

      if (helper.IsWorldFrozenOrbit)
      {
        if (GUILayout.Button(helper.orbitPaused ? "▶ Tiếp Tục Quay (Space)" : "⏸ Tạm Dừng Quay (Space)", GUILayout.Height(24)))
        {
          helper.orbitPaused = !helper.orbitPaused;
        }
      }

      EditorGUILayout.Space(12);
      EditorGUILayout.LabelField("Chụp Ảnh Loading Screen (Không Dính UI)", EditorStyles.boldLabel);
      EditorGUILayout.BeginHorizontal();
      if (GUILayout.Button("1920x1080")) { helper.screenshotWidth = 1920; helper.screenshotHeight = 1080; }
      if (GUILayout.Button("2560x1440")) { helper.screenshotWidth = 2560; helper.screenshotHeight = 1440; }
      EditorGUILayout.EndHorizontal();

      GUI.backgroundColor = new Color(1f, 0.88f, 0.5f);
      if (GUILayout.Button($"📸 Chụp Ảnh Sạch {helper.screenshotWidth}x{helper.screenshotHeight} (F10)", GUILayout.Height(36)))
      {
        helper.CaptureCleanScreenshot();
      }
      GUI.backgroundColor = Color.white;

      if (!string.IsNullOrEmpty(helper.LastSavedScreenshotPath))
      {
        EditorGUILayout.HelpBox($"Ảnh vừa chụp: {helper.LastSavedScreenshotPath}", MessageType.None);
        if (GUILayout.Button("📂 Chọn Ảnh Vừa Chụp Trong Project"))
        {
          var obj = AssetDatabase.LoadAssetAtPath<Object>(helper.LastSavedScreenshotPath);
          if (obj != null) Selection.activeObject = obj;
        }
      }

      EditorGUILayout.Space(8);
      DrawQuickAssetButtons();
    }

    private static void DrawQuickAssetButtons()
    {
      if (GUILayout.Button("🗺️ Mở LoadingScreenData.asset Để Kéo Ảnh Vào"))
      {
        var asset = AssetDatabase.LoadAssetAtPath<Object>(LoadingDataPath);
        if (asset != null)
        {
          Selection.activeObject = asset;
          EditorGUIUtility.PingObject(asset);
        }
      }
    }
  }
}
#endif
