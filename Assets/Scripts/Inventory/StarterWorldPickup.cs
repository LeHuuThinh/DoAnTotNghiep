using UnityEngine;
using InfiniteLabyrinth.Quest;

namespace InfiniteLabyrinth.Inventory
{
  /// <summary>
  /// Gắn lên Prefab vật phẩm khởi đầu ở đầu New Game (StarterWoodenSwordPickup):
  /// - Tự động ẩn/hủy nếu trong file Save người chơi đã nhặt cây kiếm này rồi.
  /// - Ghi nhận cờ đã nhặt vào QuestManager ngay khi người chơi bấm F / chạm nhặt.
  /// </summary>
  [RequireComponent(typeof(WorldItemPickup))]
  public class StarterWorldPickup : MonoBehaviour
  {
    private WorldItemPickup pickup;

    private void Awake()
    {
      pickup = GetComponent<WorldItemPickup>();
    }

    private void OnEnable()
    {
      if (pickup != null)
      {
        pickup.OnCollected += HandleCollected;
      }
    }

    private void Start()
    {
      if (QuestManager.HasInstance && QuestManager.Instance.HasCollectedStarterSword)
      {
        Destroy(gameObject);
      }
    }

    private void OnDisable()
    {
      if (pickup != null)
      {
        pickup.OnCollected -= HandleCollected;
      }
    }

    private void HandleCollected(WorldItemPickup collected)
    {
      QuestManager.EnsureInstance();
      if (QuestManager.HasInstance)
      {
        QuestManager.Instance.MarkStarterSwordCollected();
      }
    }
  }
}
