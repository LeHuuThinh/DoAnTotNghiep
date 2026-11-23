using UnityEngine;
using UnityEngine.EventSystems;

namespace InfiniteLabyrinth.UI
{
  /// <summary>
  /// Vùng cảm ứng xoay góc nhìn Camera cho thiết bị di động (Camera Touch Orbit Zone).
  /// - Gắn trên TouchZoneRight_Camera để bắt toàn bộ thao tác vuốt ngón tay ở nửa phải màn hình.
  /// - Tính toán delta di chuyển giữa các frame và cung cấp cho ThirdPersonCamera quay quanh nhân vật.
  /// - Hỗ trợ đa điểm cảm ứng (Multi-touch): Phân biệt chính xác ngón tay xoay camera với các ngón tay bấm nút hành động.
  /// </summary>
  public class MobileCameraTouchZone : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
  {
    [Header("=== ĐỘ NHẠY CẢM ỨNG CAMERA ===")]
    [Tooltip("Hệ số nhân độ nhạy khi vuốt xoay camera")]
    [Range(0.1f, 3.0f)]
    [SerializeField] private float touchSensitivity = 1.0f;

    // Static interface để ThirdPersonCamera tiêu thụ
    private static Vector2 currentLookDelta = Vector2.zero;
    public static bool HasLookDelta => currentLookDelta.sqrMagnitude > 0.0001f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void ResetStaticState()
    {
      currentLookDelta = Vector2.zero;
    }

    private int activePointerId = -1;
    private Vector2 lastPointerPosition;

    public static Vector2 ConsumeLookDelta()
    {
      Vector2 delta = currentLookDelta;
      currentLookDelta = Vector2.zero;
      return delta;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
      if (activePointerId != -1) return;

      activePointerId = eventData.pointerId;
      lastPointerPosition = eventData.position;
    }

    public void OnDrag(PointerEventData eventData)
    {
      if (eventData.pointerId != activePointerId) return;

      Vector2 delta = eventData.position - lastPointerPosition;
      lastPointerPosition = eventData.position;

      // Nhân hệ số nhạy và cộng dồn delta cho frame này
      currentLookDelta += delta * touchSensitivity;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
      if (eventData.pointerId != activePointerId) return;

      activePointerId = -1;
      currentLookDelta = Vector2.zero;
    }

    private void LateUpdate()
    {
      // Nếu không có camera nào tiêu thụ trong frame này thì tự động xóa để không bị trôi
      currentLookDelta = Vector2.zero;
    }
  }
}
