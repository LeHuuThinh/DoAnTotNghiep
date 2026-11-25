using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace InfiniteLabyrinth.UI
{
  /// <summary>
  /// Cần ảo trôi (Floating Joystick) cho di chuyển trên màn hình cảm ứng di động.
  /// - Khi ngón tay chạm vào bất kỳ điểm nào trong TouchZoneLeft: Joystick tự động xuất hiện ngay tại vị trí chạm.
  /// - Hỗ trợ Dynamic Floating: Khi ngón tay kéo vượt quá bán kính maxRadius, tâm Joystick tự động trôi theo nhẹ nhàng.
  /// - Tự động hồi vị và mờ dần khi người chơi nhấc ngón tay lên.
  /// - Cung cấp InputDirection static để PlayerController đọc trực tiếp mà không cần phụ thuộc scene binding.
  /// </summary>
  public class FloatingJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
  {
    [Header("=== CẤU HÌNH THÀNH PHẦN UI ===")]
    [Tooltip("Khung RectTransform của Joystick (chứa cả Background và Handle)")]
    [SerializeField] private RectTransform joystickRoot;

    [Tooltip("Cục tròn tâm (Handle) di chuyển theo ngón tay")]
    [SerializeField] private RectTransform handle;

    [Tooltip("CanvasGroup để điều chỉnh độ mờ khi chạm / nhả")]
    [SerializeField] private CanvasGroup canvasGroup;

    [Header("=== THÔNG SỐ ĐIỀU KHIỂN ===")]
    [Tooltip("Bán kính kéo tối đa của Handle (pixels)")]
    [SerializeField] private float maxRadius = 120f;

    [Tooltip("Vùng chết (Deadzone): Input nhỏ hơn giá trị này sẽ tính là 0")]
    [SerializeField] private float deadZone = 0.05f;

    [Tooltip("Dynamic Floating: Cho phép tâm Joystick trôi theo ngón tay khi kéo quá xa (Mặc định: false để cố định tại vị trí chạm đầu tiên)")]
    [SerializeField] private bool dynamicFloating = false;

    [Tooltip("Độ mờ khi ở trạng thái chờ (không chạm)")]
    [Range(0f, 1f)]
    [SerializeField] private float idleAlpha = 0.25f;

    [Tooltip("Độ mờ khi đang chạm điều khiển")]
    [Range(0f, 1f)]
    [SerializeField] private float activeAlpha = 0.85f;

    // Static output để PlayerController đọc ở mọi nơi
    public static Vector2 InputDirection { get; private set; } = Vector2.zero;
    public static bool HasInput => InputDirection.sqrMagnitude > 0.001f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void ResetStaticState()
    {
      InputDirection = Vector2.zero;
    }

    private RectTransform touchZoneRect;
    private Vector2 defaultAnchoredPosition;
    private int activePointerId = -1;

    private void Awake()
    {
      touchZoneRect = transform as RectTransform;

      if (joystickRoot == null)
      {
        var child = transform.Find("FloatingJoystick");
        if (child != null) joystickRoot = child as RectTransform;
      }

      if (handle == null && joystickRoot != null)
      {
        var h = joystickRoot.Find("JoystickHandle");
        if (h != null) handle = h as RectTransform;
      }

      if (canvasGroup == null && joystickRoot != null)
      {
        canvasGroup = joystickRoot.GetComponent<CanvasGroup>();
        if (canvasGroup == null) canvasGroup = joystickRoot.gameObject.AddComponent<CanvasGroup>();
      }

      if (joystickRoot != null && touchZoneRect != null)
      {
        // Đồng bộ anchor của joystickRoot về tâm (0.5, 0.5) khớp với pivot của touchZoneRect
        // để tọa độ ScreenPointToLocalPointInRectangle không bị lệch làm trôi joystick ra ngoài màn hình
        Vector3 currentLocalPos = joystickRoot.localPosition;
        joystickRoot.anchorMin = new Vector2(0.5f, 0.5f);
        joystickRoot.anchorMax = new Vector2(0.5f, 0.5f);
        joystickRoot.pivot = new Vector2(0.5f, 0.5f);
        joystickRoot.localPosition = currentLocalPos;
        defaultAnchoredPosition = joystickRoot.anchoredPosition;
      }

      SetAlpha(idleAlpha);
      ResetJoystick();
    }

    private void OnDisable()
    {
      ResetJoystick();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
      if (activePointerId != -1) return; // Đã có 1 ngón tay giữ cần

      activePointerId = eventData.pointerId;

      if (joystickRoot != null && touchZoneRect != null)
      {
        // Đặt vị trí FloatingJoystick ngay tại tọa độ ngón tay chạm vào
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(touchZoneRect, eventData.position, eventData.pressEventCamera, out Vector2 localPoint))
        {
          joystickRoot.anchoredPosition = localPoint;
        }
      }

      if (handle != null)
      {
        handle.anchoredPosition = Vector2.zero;
      }

      SetAlpha(activeAlpha);
      InputDirection = Vector2.zero;
    }

    public void OnDrag(PointerEventData eventData)
    {
      if (eventData.pointerId != activePointerId) return;
      if (joystickRoot == null || handle == null || touchZoneRect == null) return;

      if (RectTransformUtility.ScreenPointToLocalPointInRectangle(touchZoneRect, eventData.position, eventData.pressEventCamera, out Vector2 touchPos))
      {
        Vector2 delta = touchPos - joystickRoot.anchoredPosition;
        float distance = delta.magnitude;

        // Cơ chế Dynamic Floating: Tâm joystick trôi theo ngón tay nếu kéo quá xa bán kính
        if (dynamicFloating && distance > maxRadius)
        {
          Vector2 overflow = delta.normalized * (distance - maxRadius);
          joystickRoot.anchoredPosition += overflow;
          delta = delta.normalized * maxRadius;
        }
        else
        {
          delta = Vector2.ClampMagnitude(delta, maxRadius);
        }

        handle.anchoredPosition = delta;

        // Tính toán InputDirection chuẩn hóa từ -1 đến 1
        float normalizedMagnitude = delta.magnitude / maxRadius;
        if (normalizedMagnitude < deadZone)
        {
          InputDirection = Vector2.zero;
        }
        else
        {
          InputDirection = delta.normalized * normalizedMagnitude;
        }
      }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
      if (eventData.pointerId != activePointerId) return;

      activePointerId = -1;
      ResetJoystick();
    }

    private void ResetJoystick()
    {
      InputDirection = Vector2.zero;

      if (handle != null)
      {
        handle.anchoredPosition = Vector2.zero;
      }

      if (joystickRoot != null)
      {
        joystickRoot.anchoredPosition = defaultAnchoredPosition;
      }

      SetAlpha(idleAlpha);
    }

    private void SetAlpha(float alpha)
    {
      if (canvasGroup != null)
      {
        canvasGroup.alpha = alpha;
      }
    }
  }
}
