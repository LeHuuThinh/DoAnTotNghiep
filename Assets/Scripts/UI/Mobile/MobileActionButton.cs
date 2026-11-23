using UnityEngine;
using UnityEngine.EventSystems;

namespace InfiniteLabyrinth.UI
{
  public enum MobileActionType
  {
    Attack = 0,
    Dodge = 1,
    Parry = 2,
    Jump = 3,
    LockOn = 4
  }

  /// <summary>
  /// Quản lý sự kiện chạm cho các nút hành động cảm ứng (Attack, Dodge/Sprint, Parry, Jump, LockOn).
  /// - Phân biệt chính xác Nhấp (Tap) và Đè giữ (Hold) cho từng nút bấm.
  /// - Cung cấp API Static tương đương New Input System (WasPressedThisFrame, IsPressed, WasReleasedThisFrame).
  /// - Hiệu ứng nảy lún (Punch Scale) mượt mà tăng cảm giác lực khi bấm trên điện thoại.
  /// </summary>
  public class MobileActionButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
  {
    [Header("=== LOẠI HÀNH ĐỘNG ===")]
    [Tooltip("Chọn loại hành động tương ứng cho nút này")]
    [SerializeField] private MobileActionType actionType;

    [Header("=== PHẢN HỒI THỊ GIÁC (GAME FEEL) ===")]
    [Tooltip("Bật hiệu ứng co lún nút khi nhấn")]
    [SerializeField] private bool enablePunchScale = true;

    [Tooltip("Tỷ lệ co lại khi đang đè ngón tay")]
    [SerializeField] private float pressedScale = 0.90f;

    // Static input states (5 Action Types)
    private static readonly bool[] isPressed = new bool[5];
    private static readonly bool[] wasPressedThisFrame = new bool[5];
    private static readonly bool[] wasReleasedThisFrame = new bool[5];
    private static readonly float[] holdDurations = new float[5];

    public MobileActionType ActionType => actionType;

    // Static Query APIs
    public static bool IsPressed(MobileActionType type) => isPressed[(int)type];
    public static bool WasPressedThisFrame(MobileActionType type) => wasPressedThisFrame[(int)type];
    public static bool WasReleasedThisFrame(MobileActionType type) => wasReleasedThisFrame[(int)type];
    public static float GetHoldDuration(MobileActionType type) => holdDurations[(int)type];

    public static bool HasAnyCombatInput =>
      isPressed[(int)MobileActionType.Attack] ||
      wasPressedThisFrame[(int)MobileActionType.Attack] ||
      wasReleasedThisFrame[(int)MobileActionType.Attack] ||
      isPressed[(int)MobileActionType.Parry] ||
      wasPressedThisFrame[(int)MobileActionType.Parry];

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void ResetAllStates()
    {
      for (int i = 0; i < 5; i++)
      {
        isPressed[i] = false;
        wasPressedThisFrame[i] = false;
        wasReleasedThisFrame[i] = false;
        holdDurations[i] = 0f;
      }
    }

    private RectTransform rectTransform;
    private Vector3 originalScale = Vector3.one;
    private bool isThisButtonHeld = false;

    private void Awake()
    {
      rectTransform = transform as RectTransform;
      if (rectTransform != null)
      {
        originalScale = rectTransform.localScale;
      }
    }

    private void Update()
    {
      if (isThisButtonHeld)
      {
        holdDurations[(int)actionType] += Time.deltaTime;
      }
    }

    private void LateUpdate()
    {
      // Xóa xung nhịp 1 frame sau khi toàn bộ game logic (PlayerController, Combat) đã tiêu thụ
      wasPressedThisFrame[(int)actionType] = false;
      wasReleasedThisFrame[(int)actionType] = false;
    }

    private void OnDisable()
    {
      ResetState();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
      int idx = (int)actionType;
      isPressed[idx] = true;
      wasPressedThisFrame[idx] = true;
      holdDurations[idx] = 0f;
      isThisButtonHeld = true;

      if (enablePunchScale && rectTransform != null)
      {
        rectTransform.localScale = originalScale * pressedScale;
      }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
      int idx = (int)actionType;
      isPressed[idx] = false;
      wasReleasedThisFrame[idx] = true;
      isThisButtonHeld = false;

      if (enablePunchScale && rectTransform != null)
      {
        rectTransform.localScale = originalScale;
      }
    }

    private void ResetState()
    {
      int idx = (int)actionType;
      isPressed[idx] = false;
      wasPressedThisFrame[idx] = false;
      wasReleasedThisFrame[idx] = false;
      holdDurations[idx] = 0f;
      isThisButtonHeld = false;

      if (rectTransform != null)
      {
        rectTransform.localScale = originalScale;
      }
    }
  }
}
