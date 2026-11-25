using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using InfiniteLabyrinth.Player;

namespace InfiniteLabyrinth.UI
{
  /// <summary>
  /// Bắt sự kiện chạm trực tiếp trên từng dòng danh sách tương tác (InteractionList) cho Mobile.
  /// - Nhấp (Click/Tap): Tương tác ngay lập tức (Nhặt đồ vào túi, nói chuyện với NPC).
  /// - Đè giữ (Hold): Nạp vòng tròn tiến trình (Hold Radial Fill) cho Cổng dịch chuyển hoặc cửa Boss.
  /// </summary>
  public class InteractionSlotClickHandler : MonoBehaviour, IPointerClickHandler, IPointerDownHandler, IPointerUpHandler
  {
    public int TargetIndex { get; set; }

    private void Awake()
    {
      // Đảm bảo slot có Graphic bắt raycast chạm ngón tay
      var graphic = GetComponent<Graphic>();
      if (graphic == null)
      {
        var img = gameObject.AddComponent<Image>();
        img.color = Color.clear;
        img.raycastTarget = true;
      }
      else
      {
        graphic.raycastTarget = true;
      }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
      if (PlayerInteraction.Instance != null)
      {
        PlayerInteraction.Instance.InteractWithTargetIndex(TargetIndex);
      }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
      if (PlayerInteraction.Instance != null)
      {
        PlayerInteraction.Instance.OnMobileHoldStart(TargetIndex);
      }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
      if (PlayerInteraction.Instance != null)
      {
        PlayerInteraction.Instance.OnMobileHoldEnd(TargetIndex);
      }
    }
  }
}
