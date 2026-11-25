using UnityEngine;

namespace InfiniteLabyrinth.UI
{
  /// <summary>
  /// Cố định tỷ lệ khung hình 16:9 (1920x1080) cho game trên các màn hình điện thoại siêu dài (20:9, 21:9).
  /// - Tự động đồng bộ Viewport Rect của Camera theo tỷ lệ 16:9.
  /// - Không can thiệp hoặc di dời cấu trúc phân cấp Canvas của game.
  /// </summary>
  [DisallowMultipleComponent]
  [ExecuteAlways]
  public class AspectRatioLetterbox : MonoBehaviour
  {
    [Header("=== CẤU HÌNH TỶ LỆ KHUNG HÌNH ===")]
    [Tooltip("Bật cố định tỷ lệ 16:9")]
    [SerializeField] private bool enforce16x9 = true;

    [Tooltip("Tỷ lệ chiều ngang mục tiêu (Mặc định: 16)")]
    [SerializeField] private float targetAspectWidth = 16f;

    [Tooltip("Tỷ lệ chiều dọc mục tiêu (Mặc định: 9)")]
    [SerializeField] private float targetAspectHeight = 9f;

    [Tooltip("Camera chính cần cố định viewport (nếu để trống tự tìm Camera.main)")]
    [SerializeField] private Camera targetCamera;

    [Tooltip("Tự động áp dụng khung 16:9 cho RectTransform của GameObject này (nếu là UI Panel/Canvas)")]
    [SerializeField] private bool applyToRectTransform = false;

    private Camera cam;
    private RectTransform rectTransform;
    private Vector2Int lastScreenSize = Vector2Int.zero;

    public float TargetAspect => targetAspectWidth / targetAspectHeight;

    private void Awake()
    {
      InitReferences();
      ApplyAspectRatio();
    }

    private void OnEnable()
    {
      InitReferences();
      ApplyAspectRatio();
    }

    private void InitReferences()
    {
      if (targetCamera != null) cam = targetCamera;
      else if (cam == null) cam = GetComponent<Camera>() ?? Camera.main;

      rectTransform = GetComponent<RectTransform>();
    }

    private void Update()
    {
      Vector2Int currentScreen = new Vector2Int(Screen.width, Screen.height);
      if (currentScreen != lastScreenSize)
      {
        ApplyAspectRatio();
      }
    }

    /// <summary>
    /// Tính toán và gán Rect Viewport cho Camera cùng Anchor cho UI nếu được cấu hình.
    /// </summary>
    public void ApplyAspectRatio()
    {
      lastScreenSize = new Vector2Int(Screen.width, Screen.height);
      if (Screen.width <= 0 || Screen.height <= 0) return;

      InitReferences();

      if (!enforce16x9)
      {
        if (cam != null) cam.rect = new Rect(0, 0, 1, 1);
        if (applyToRectTransform && rectTransform != null)
        {
          rectTransform.anchorMin = Vector2.zero;
          rectTransform.anchorMax = Vector2.one;
          rectTransform.offsetMin = Vector2.zero;
          rectTransform.offsetMax = Vector2.zero;
        }
        return;
      }

      float screenAspect = (float)Screen.width / Screen.height;
      float targetAspect = TargetAspect;

      // Trường hợp màn hình dài hơn 16:9 (Ví dụ 20:9, 21:9)
      if (screenAspect > targetAspect + 0.005f)
      {
        float insetWidth = targetAspect / screenAspect;
        float barWidth = (1.0f - insetWidth) * 0.5f;

        if (cam != null)
        {
          cam.rect = new Rect(barWidth, 0.0f, insetWidth, 1.0f);
        }

        if (applyToRectTransform && rectTransform != null)
        {
          rectTransform.anchorMin = new Vector2(barWidth, 0.0f);
          rectTransform.anchorMax = new Vector2(1.0f - barWidth, 1.0f);
          rectTransform.offsetMin = Vector2.zero;
          rectTransform.offsetMax = Vector2.zero;
        }
      }
      // Trường hợp màn hình vuông hơn 16:9 (Ví dụ 4:3, 16:10)
      else if (screenAspect < targetAspect - 0.005f)
      {
        float insetHeight = screenAspect / targetAspect;
        float barHeight = (1.0f - insetHeight) * 0.5f;

        if (cam != null)
        {
          cam.rect = new Rect(0.0f, barHeight, 1.0f, insetHeight);
        }

        if (applyToRectTransform && rectTransform != null)
        {
          rectTransform.anchorMin = new Vector2(0.0f, barHeight);
          rectTransform.anchorMax = new Vector2(1.0f, 1.0f - barHeight);
          rectTransform.offsetMin = Vector2.zero;
          rectTransform.offsetMax = Vector2.zero;
        }
      }
      else
      {
        if (cam != null) cam.rect = new Rect(0, 0, 1, 1);
        if (applyToRectTransform && rectTransform != null)
        {
          rectTransform.anchorMin = Vector2.zero;
          rectTransform.anchorMax = Vector2.one;
          rectTransform.offsetMin = Vector2.zero;
          rectTransform.offsetMax = Vector2.zero;
        }
      }
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
      ApplyAspectRatio();
    }
#endif
  }
}
