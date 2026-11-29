using UnityEngine;

namespace InfiniteLabyrinth.Progression
{
  /// <summary>
  /// Hệ thống Điều Phối Thang Đo Độ Khó & Kinh Nghiệm Theo Tầng Hầm Ngục (Dungeon Floor Difficulty Scaler):
  /// - Tự động đồng bộ với GameManager.Instance.CurrentFloor (Tầng 1, 2, 3...).
  /// - Công thức EXP Người chơi: Base 150 EXP, Exponent 1.07.
  /// - Quái thường:
  ///   + Máu (HP): Tăng +35%/tầng (cộng thêm +10%/tầng từ Tầng 4+ để bắt kịp trang bị & cường hóa +3..+5).
  ///   + Sát thương (ATK): Tăng +18%/tầng.
  ///   + Giáp (DEF): Tăng +3 DEF/tầng.
  ///   + EXP thưởng: Scale +25%/tầng theo tỷ lệ % thay vì cộng phẳng (F1 x1.0, F5 x2.0).
  ///   + Nhịp ra đòn: Tốc độ hoạt ảnh +3%/tầng (trần x1.30), hồi chiêu -3%/tầng (sàn x0.75).
  ///   + KHÔNG scale Poise theo tầng.
  /// - Quái Tinh Nhuệ (Elite Monsters):
  ///   + Xuất hiện từ Tầng 2 trở đi: 12% ở Tầng 2, +4%/tầng, trần 40% ở Tầng 9+.
  ///   + Chỉ số: HP x1.5, ATK x1.25, EXP x2.0, Scale x1.3, Poise x1.5, viền máu hoàng kim và rơi x2 Vàng.
  /// - Trùm Hầm Ngục (Ice Golem, Red Ignis & Darkness Ignis):
  ///   + Máu Boss: Tăng +40%/tầng (cộng thêm +15%/tầng từ Tầng 4+).
  ///   + Sát thương Boss: Tăng +18%/tầng (bao gồm cả buff Phase 2 của Red Ignis).
  ///   + Giáp Boss: Tăng +4 DEF/tầng.
  ///   + EXP Thưởng Boss: Tầng 1: 350 EXP; Mỗi tầng tiếp theo +125 EXP (T2: 475, T3: 600, T5: 850, T10: 1475).
  ///   + KHÔNG scale Poise theo tầng.
  /// </summary>
  public static class DungeonDifficultyScaler
  {
    // =========================================================================
    // HỆ SỐ SCALE QUÁI THƯỜNG
    // =========================================================================

    public static float GetMonsterHealthMultiplier(int floor)
    {
      if (floor <= 1) return 1.0f;
      float linear = 1.0f + 0.35f * (floor - 1);
      float deepTierBonus = (floor > 3) ? 0.10f * (floor - 3) : 0f;
      return linear + deepTierBonus;
    }

    public static float GetMonsterDamageMultiplier(int floor)
    {
      if (floor <= 1) return 1.0f;
      return 1.0f + 0.18f * (floor - 1);
    }

    public static float GetMonsterDefenseBonus(int floor)
    {
      if (floor <= 1) return 0f;
      return 3.0f * (floor - 1);
    }

    public static float GetMonsterExpMultiplier(int floor)
    {
      if (floor <= 1) return 1.0f;
      return 1.0f + 0.25f * (floor - 1);
    }

    public static int GetMonsterExpBonus(int baseExp, int floor)
    {
      if (floor <= 1 || baseExp <= 0) return 0;
      int scaledExp = Mathf.RoundToInt(baseExp * GetMonsterExpMultiplier(floor));
      return Mathf.Max(0, scaledExp - baseExp);
    }

    public static int GetMonsterExpBonus(int floor)
    {
      if (floor <= 1) return 0;
      return 3 * (floor - 1);
    }

    public static float GetMonsterAttackSpeedMultiplier(int floor)
    {
      if (floor <= 1) return 1.0f;
      return Mathf.Min(1.30f, 1.0f + 0.03f * (floor - 1));
    }

    public static float GetMonsterCooldownMultiplier(int floor)
    {
      if (floor <= 1) return 1.0f;
      return Mathf.Max(0.75f, 1.0f - 0.03f * (floor - 1));
    }

    // =========================================================================
    // HỆ SỐ SCALE BOSS
    // =========================================================================

    public const int BaseBossExpReward = 350;
    public const int BossExpBonusPerFloor = 125;

    public static float GetBossHealthMultiplier(int floor)
    {
      if (floor <= 1) return 1.0f;
      float linear = 1.0f + 0.40f * (floor - 1);
      float deepTierBonus = (floor > 3) ? 0.15f * (floor - 3) : 0f;
      return linear + deepTierBonus;
    }

    public static float GetBossDamageMultiplier(int floor)
    {
      if (floor <= 1) return 1.0f;
      return 1.0f + 0.18f * (floor - 1);
    }

    public static float GetBossDefenseBonus(int floor)
    {
      if (floor <= 1) return 0f;
      return 4.0f * (floor - 1);
    }

    public static int GetBossExpReward(int floor)
    {
      if (floor <= 1) return BaseBossExpReward;
      return BaseBossExpReward + BossExpBonusPerFloor * (floor - 1);
    }

    // =========================================================================
    // CƠ CHẾ QUÁI TINH NHUỆ (ELITE / CHAMPION)
    // =========================================================================

    public const float EliteHpMultiplier = 1.5f;
    public const float EliteDamageMultiplier = 1.25f;
    public const float EliteExpMultiplier = 2.0f;
    public const float EliteScaleMultiplier = 1.3f;

    /// <summary>
    /// Tỷ lệ quái thường trở thành Tinh Nhuệ (Elite) theo tầng
    /// </summary>
    public static float GetEliteChance(int floor)
    {
      if (floor < 2) return 0f;
      // Tầng 2: 12%, Tầng 3: 16%, Tầng 4: 20%, ..., trần tối đa 40% ở Tầng 9+
      return Mathf.Clamp(0.12f + (floor - 2) * 0.04f, 0.12f, 0.40f);
    }

    // =========================================================================
    // ÁP DỤNG THANG ĐO LÊN THỰC THỂ
    // =========================================================================

    /// <summary>
    /// Áp dụng scale chỉ số toàn diện cho Quái thường (không scale Poise theo tầng)
    /// </summary>
    public static void ApplyMonsterScaling(EnemyAIBase enemy, int floor)
    {
      if (enemy == null) return;
      floor = Mathf.Max(1, floor);

      float hpMult = GetMonsterHealthMultiplier(floor);
      float dmgMult = GetMonsterDamageMultiplier(floor);
      float defBonus = GetMonsterDefenseBonus(floor);
      int expBonus = GetMonsterExpBonus(enemy.ExpReward, floor);
      float atkSpeedMult = GetMonsterAttackSpeedMultiplier(floor);
      float cooldownMult = GetMonsterCooldownMultiplier(floor);

      bool isElite = false;
      if (floor >= 2 && Random.value < GetEliteChance(floor))
      {
        isElite = true;
        hpMult *= EliteHpMultiplier;
        dmgMult *= EliteDamageMultiplier;
        expBonus = Mathf.RoundToInt((enemy.ExpReward + expBonus) * EliteExpMultiplier) - enemy.ExpReward;
      }

      enemy.ApplyScaledStats(hpMult, dmgMult, defBonus, expBonus, isElite, atkSpeedMult, cooldownMult);
    }
  }
}
