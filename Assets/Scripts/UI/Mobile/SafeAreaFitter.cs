using UnityEngine;

namespace InfiniteLabyrinth.UI
{
  /// <summary>
  /// Tự động thích ứng RectTransform theo vùng an toàn (Screen.safeArea) trên thiết bị di động.
  /// - Chống bị che khuất bởi tai thỏ (notch), nốt ruồi camera (cutout), góc bo tròn hoặc thanh điều hướng.
  /// - Tự động cập nhật khi xoay ngang máy (LandscapeLeft <=> LandscapeRight) hoặc đổi độ phân giải.
  /// - Hỗ trợ cờ mô phỏng ngay trong Unity Editor (Simulate Notch) để kiểm thử giao diện dễ dàng.
  /// </summary>
  [DisallowMultipleComponent]
  [RequireComponent(typeof(RectTransform))]
  [ExecuteAlways]
  public class SafeAreaFitter : MonoBehaviour
  {
    [Header("=== CẤU HÌNH VÙNG AN TOÀN ===")]
    [Tooltip("Áp dụng thụt lề an toàn bên Trái (chống camera nốt ruồi / viền cong)")]
    [SerializeField] private bool conformLeft = true;

    [Tooltip("Áp dụng thụt lề an toàn bên Phải (chống camera nốt ruồi / viền cong)")]
    [SerializeField] private bool conformRight = true;

    [Tooltip("Áp dụng thụt lề an toàn phía Trên (chống tai thỏ / thanh thông báo)")]
    [SerializeField] private bool conformTop = true;

    [Tooltip("Áp dụng thụt lề an toàn phía Dưới (chống thanh vuốt Home indicator)")]
    [SerializeField] private bool conformBottom = true;

    [Header("=== MÔ PHỎNG TRONG UNITY EDITOR ===")]
    [Tooltip("Bật mô phỏng tai thỏ/nốt ruồi ngay trong Game View của Unity Editor")]
    [SerializeField] private bool simulateInEditor = false;

    [Tooltip("Kích thước viền notch mô phỏng trong Editor (pixels: X = Trái/Phải, Y = Trên/Dưới)")]
    [SerializeField] private Vector2 editorSimulatedNotch = new Vector2(80f, 0f);

    private RectTransform rectTransform;
    private Rect lastSafeArea = Rect.zero;
    private Vector2Int lastScreenSize = Vector2Int.zero;
    private ScreenOrientation lastOrientation = ScreenOrientation.AutoRotation;

    private void Awake()
    {
      rectTransform = GetComponent<RectTransform>();
      ApplySafeArea();
    }

    private void OnEnable()
    {
      ApplySafeArea();
    }

    private void Update()
    {
      RefreshIfNeeded();
    }

    private void OnRectTransformDimensionsChange()
    {
      RefreshIfNeeded();
    }

    /// <summary>
    /// Kiểm tra xem kích thước màn hình hoặc SafeArea có thay đổi (xoay máy / resize cửa sổ) để cập nhật.
    /// </summary>
    public void RefreshIfNeeded()
    {
      Rect currentSafe = GetCurrentSafeArea();
      Vector2Int currentScreen = new Vector2Int(Screen.width, Screen.height);
      ScreenOrientation currentOri = Screen.orientation;

      if (currentSafe != lastSafeArea || currentScreen != lastScreenSize || currentOri != lastOrientation)
      {
        ApplySafeArea();
      }
    }

    private Rect GetCurrentSafeArea()
    {
#if UNITY_EDITOR
      if (simulateInEditor)
      {
        float x = editorSimulatedNotch.x;
        float y = editorSimulatedNotch.y;
        float w = Mathf.Max(100f, Screen.width - (x * 2f));
        float h = Mathf.Max(100f, Screen.height - (y * 2f));
        return new Rect(x, y, w, h);
      }
#endif
      return Screen.safeArea;
    }

    /// <summary>
    /// Tính toán và gán anchorMin / anchorMax chuẩn hóa (0.0 đến 1.0) cho RectTransform.
    /// </summary>
    public void ApplySafeArea()
    {
      if (rectTransform == null)
      {
        rectTransform = GetComponent<RectTransform>();
        if (rectTransform == null) return;
      }

      Rect safeArea = GetCurrentSafeArea();
      float screenW = Screen.width;
      float screenH = Screen.height;

      if (screenW <= 0f || screenH <= 0f) return;

      lastSafeArea = safeArea;
      lastScreenSize = new Vector2Int(Screen.width, Screen.height);
      lastOrientation = Screen.orientation;

      Vector2 anchorMin = safeArea.position;
      Vector2 anchorMax = safeArea.position + safeArea.size;

      // Chuẩn hóa tọa độ pixel sang tỷ lệ anchor 0..1
      anchorMin.x /= screenW;
      anchorMin.y /= screenH;
      anchorMax.x /= screenW;
      anchorMax.y /= screenH;

      // Chọn lọc các cạnh áp dụng
      if (!conformLeft) anchorMin.x = 0f;
      if (!conformBottom) anchorMin.y = 0f;
      if (!conformRight) anchorMax.x = 1f;
      if (!conformTop) anchorMax.y = 1f;

      // Gán anchor và xóa offset đệm để khớp khít vùng an toàn
      rectTransform.anchorMin = anchorMin;
      rectTransform.anchorMax = anchorMax;
      rectTransform.offsetMin = Vector2.zero;
      rectTransform.offsetMax = Vector2.zero;
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
      if (rectTransform == null) rectTransform = GetComponent<RectTransform>();
      ApplySafeArea();
    }
#endif
  }
}
