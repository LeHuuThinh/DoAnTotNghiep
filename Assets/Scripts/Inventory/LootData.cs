using System;
using System.Collections.Generic;
using UnityEngine;

namespace InfiniteLabyrinth.Inventory
{
  /// <summary>
  /// Bộ lọc theo Boss cho từng dòng chiến lợi phẩm trong Rương Boss.
  /// </summary>
  public enum BossLootFilter
  {
    Any = 0,
    IceGolemOnly = 1,
    RedIgnisOnly = 2,
    DarknessIgnisOnly = 3
  }

  /// <summary>
  /// Cấu hình một mục rơi đồ trong bảng chiến lợi phẩm.
  /// Hỗ trợ lọc theo tầng (minFloor..maxFloor), lọc theo Boss, và nhóm Exclusive (chọn tối đa 1 món trong nhóm).
  /// </summary>
  [Serializable]
  public class LootEntry
  {
    [Tooltip("Vật phẩm rơi (nếu không dùng danh sách ngẫu nhiên randomItemPool)")]
    public ItemData item;

    [Tooltip("Danh sách vật phẩm ngẫu nhiên để chọn 1 (nếu có phần tử, sẽ random chọn 1 món trong danh sách này khi trúng tỉ lệ)")]
    public List<ItemData> randomItemPool = new List<ItemData>();

    [Range(0f, 1f)]
    [Tooltip("Tỉ lệ rơi (1 = 100%, 0.5 = 50%, 0.1 = 10%). Nếu đặt exclusiveGroup, đây là xác suất/trọng số trong nhóm.")]
    public float dropChance = 1.0f;

    [Tooltip("Số lượng rơi tối thiểu")]
    public int minQuantity = 1;

    [Tooltip("Số lượng rơi tối đa")]
    public int maxQuantity = 1;

    [Tooltip("Tầng hầm ngục tối thiểu để mục này có thể rơi (Mặc định 1)")]
    public int minFloor = 1;

    [Tooltip("Tầng hầm ngục tối đa để mục này có thể rơi (-1 hoặc 999 = không giới hạn)")]
    public int maxFloor = 999;

    [Tooltip("Để trống = roll độc lập. Nếu đặt cùng tên nhóm (vd: 'BossMainGear'), chỉ chọn tối đa 1 mục trong nhóm theo xác suất cộng dồn.")]
    public string exclusiveGroup = "";

    [Tooltip("Chỉ định Boss được phép rơi mục này (dùng cho Rương Boss; Any = áp dụng cho mọi Boss).")]
    public BossLootFilter bossFilter = BossLootFilter.Any;

    [Tooltip("Nếu bật, tỷ lệ của mục này không bị nhân 1.5x khi quái là Tinh Nhuệ (Elite).")]
    public bool ignoreEliteDropBonus = false;

    public int EvaluateQuantity()
    {
      if (minQuantity >= maxQuantity) return minQuantity;
      return UnityEngine.Random.Range(minQuantity, maxQuantity + 1);
    }

    public bool MatchesFloor(int floor)
    {
      if (minFloor > 0 && floor < minFloor) return false;
      if (maxFloor > 0 && floor > maxFloor) return false;
      return true;
    }

    public bool MatchesBoss(BossKind activeBoss)
    {
      switch (bossFilter)
      {
        case BossLootFilter.IceGolemOnly: return activeBoss == BossKind.IceGolem;
        case BossLootFilter.RedIgnisOnly: return activeBoss == BossKind.RedIgnis;
        case BossLootFilter.DarknessIgnisOnly: return activeBoss == BossKind.DarknessIgnis;
        case BossLootFilter.Any:
        default:
          return true;
      }
    }

    public LootEntry Clone()
    {
      return new LootEntry
      {
        item = item,
        randomItemPool = randomItemPool != null ? new List<ItemData>(randomItemPool) : new List<ItemData>(),
        dropChance = dropChance,
        minQuantity = minQuantity,
        maxQuantity = maxQuantity,
        minFloor = minFloor,
        maxFloor = maxFloor,
        exclusiveGroup = exclusiveGroup,
        bossFilter = bossFilter,
        ignoreEliteDropBonus = ignoreEliteDropBonus
      };
    }

    /// <summary>
    /// Lấy vật phẩm rơi thực tế: nếu có randomItemPool thì bốc ngẫu nhiên 1 món, ngược lại trả về item cố định
    /// </summary>
    public ItemData ResolveItem()
    {
      if (randomItemPool != null && randomItemPool.Count > 0)
      {
        var validPool = randomItemPool.FindAll(x => x != null);
        if (validPool.Count > 0)
        {
          int index = UnityEngine.Random.Range(0, validPool.Count);
          return validPool[index];
        }
      }
      return item;
    }
  }
}
