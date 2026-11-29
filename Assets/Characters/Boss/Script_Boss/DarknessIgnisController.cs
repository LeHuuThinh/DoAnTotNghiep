using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Events;

/// <summary>
/// Điều khiển Boss Darkness Ignis (IgnisTim).
/// Kế thừa cơ chế chuyển động đầm chắc và kiếm thuật cận chiến tương tự Red Ignis:
/// - Di chuyển 4 hướng bám sát Player: Tiến (WalkDN), Lùi (WalkBackDI), Trái (WalkLeftDI), Phải (WalkRightDI)
/// - 3 Kỹ năng chiến đấu theo animation có sẵn:
///     1. Horizontal Slash (Chém ngang phóng sóng kiếm - Phím 1)
///     2. Jump Attack (Nhảy áp sát dậm đất AoE - Phím 2)
///     3. Combo Attack (Chém liên hoàn 4 nhát - Phím 3)
/// - Cơ chế giữ nhịp đòn lấy đà (Timing Mixup / Hold Wind-up)
/// - Không kích hoạt hiệu ứng biến đổi khi máu về dưới 50% HP (theo thiết kế)
/// - Đồng bộ thanh máu (Health & BossHUDController / World Space Health Bar)
/// </summary>
public class DarknessIgnisController : MonoBehaviour, IBossEncounter
{
    public static event System.Action OnBossDefeated;

    [Header("=== BẢNG THÔNG SỐ BOSS (DARKNESS IGNIS) ===")]
    [Tooltip("Máu tối đa của Darkness Ignis (Mặc định: 1200)")]
    [SerializeField] private float bossMaxHealth = 1200f;
    [Tooltip("Chỉ số Giáp/Phòng thủ cơ bản của Darkness Ignis (Giảm sát thương % theo chuẩn ARPG: Damage * 100 / (100 + Def))")]
    [SerializeField] private float bossDefense = 25f;
    public float BossDefense => bossDefense;
    [Tooltip("Lượng EXP thưởng cho Player khi hạ gục Darkness Ignis ở Tầng 1 (Scale theo DungeonDifficultyScaler)")]
    [SerializeField] private int bossExpReward = 350;
    public int BossExpReward => bossExpReward;

    private bool hasFloorScaled = false;
    private float baseBossMaxHealth = -1f;
    private float baseBossDefense = -1f;

    [Header("=== SỨC BỀN & CHOÁNG (POISE & WEAKEN) ===")]
    [Tooltip("Thanh sức bền (Poise) tối đa của Darkness Ignis (Mặc định: 500). Khi cạn về 0 sẽ gây suy yếu (Weaken/Stagger)")]
    [SerializeField] private float maxPoise = 500f;
    [Tooltip("Điểm Poise chịu đòn hiện tại")]
    [SerializeField] private float currentPoise = 500f;
    [Tooltip("Thời gian dự phòng cho động tác quỳ WeakenFrontDI nếu không có Animator (giây). Khi có Animator, hệ thống tự động bám theo clip.")]
    [SerializeField] private float weakenFrontDuration = 4.27f;
    [Tooltip("Thời gian dự phòng cho động tác đứng dậy WeakenBackDI nếu không có Animator (giây). Khi có Animator, hệ thống tự động bám theo clip.")]
    [SerializeField] private float weakenBackDuration = 3.63f;

    [Header("=== DEBUG TEST (CHỈ BẬT KHI TEST THỦ CÔNG) ===")]
    [Tooltip("Bật phím test thủ công (1-5, phím mũi tên, H, R, K, J). Tắt mặc định để tránh người chơi bấm nhầm khi chiến đấu")]
    [SerializeField] private bool enableDebugHotkeys = false;

    [Header("=== EVENTS SỰ KIỆN BOSS (UI BARS) ===")]
    public UnityEvent<float, float> onPoiseChanged = new UnityEvent<float, float>(); // (currentPoise, maxPoise)
    public UnityEvent<float, float> onStaminaChanged = new UnityEvent<float, float>(); // Alias tương thích ngược
    public UnityEvent<float, float> onHealthChanged = new UnityEvent<float, float>(); // (currentHealth, maxHealth)

    [Header("=== DI CHUYỂN & LOCOMOTION ENGINE ===")]
    [Tooltip("Tốc độ đi bộ tới (m/s)")]
    [SerializeField] private float moveSpeed = 4.2f;
    [Tooltip("Tốc độ đi bộ lùi (m/s) - Chậm hơn đi tới để Player dễ áp sát đổi đòn")]
    [SerializeField] private float backwardSpeed = 1.8f;
    [Tooltip("Tốc độ di chuyển ngang (strafe) trái / phải (m/s)")]
    [SerializeField] private float strafeSpeed = 1.9f;
    [Tooltip("Gia tốc tăng tốc khi bắt đầu di chuyển")]
    [SerializeField] private float moveAcceleration = 6.5f;
    [Tooltip("Gia tốc giảm tốc khi dừng")]
    [SerializeField] private float moveDeceleration = 12.0f;
    [Tooltip("Thời gian làm mượt thông số Animator (DampTime)")]
    [SerializeField] private float locomotionDampTime = 0.1f;
    [Tooltip("Luôn tự động xoay mặt hướng về phía Player khi rảnh rỗi hoặc di chuyển")]
    [SerializeField] private bool alwaysFacePlayer = true;
    [Tooltip("Tốc độ xoay mặt theo Player (độ/giây)")]
    [SerializeField] private float facePlayerSpeed = 110f;
    [Tooltip("Gia tốc trọng lực rơi (m/s²). Mặc định: -20")]
    [SerializeField] private float gravity = -20f;
    [Tooltip("Vận tốc ép bám sàn khi tiếp đất (m/s). Mặc định: -5")]
    [SerializeField] private float groundedGravity = -5f;
    private float verticalVelocity = -5f;

    [Header("=== MỤC TIÊU ĐỐI THỦ (PLAYER TARGET) ===")]
    [SerializeField] private Transform playerTarget;
    [SerializeField] private bool autoFindPlayer = true;

    [Header("=== WEAPON & PROJECTILE SPAWN POINTS ===")]
    [Tooltip("Socket kiếm trên tay phải (Hand_R_Weapon hoặc KiemTim)")]
    [SerializeField] private Transform weaponSocket;
    [Tooltip("Điểm xuất phát của đường kiếm bay (nếu để trống tự tạo phía trước ngực/kiếm)")]
    [SerializeField] private Transform slashSpawnPoint;

    [Header("=== HIỆU ỨNG HẮC HỎA KIẾM (SWORD FLAME) ===")]
    [Tooltip("Hiệu ứng hắc hỏa và khí đen tuôn ra bao quanh thân kiếm (DarknessIgnis_Sword_Flame)")]
    [SerializeField] private IgnisSwordFlame weaponFlame;

    [Tooltip("Độ dày đặc của luồng khí hắc hỏa (Emission Rate / Mật độ hạt). Mặc định 1.35")]
    [Range(0.2f, 3.5f)]
    [SerializeField] private float swordFlameDensity = 1.35f;

    [Tooltip("Kích thước luồng khí ôm trọn thân kiếm (Particle Size). Mặc định 1.25 (chuẩn luồng khí huyền ảo)")]
    [Range(0.2f, 3.5f)]
    [SerializeField] private float swordFlameSize = 1.25f;

    [Tooltip("Độ đậm / rõ nét của luồng khí hắc ám (Alpha / Opacity). Mặc định 1.20")]
    [Range(0.2f, 3.5f)]
    [SerializeField] private float swordFlameAlpha = 1.20f;

    [Header("=== HIỆU ỨNG VỆT KIẾM (SWORD TRAIL) ===")]
    [Tooltip("Hiệu ứng vệt chém kéo dài từ thân đại kiếm (IgnisSwordTrail) - chỉ kích hoạt khi xuất chiêu, tắt khi đứng yên/di chuyển")]
    [SerializeField] private IgnisSwordTrail weaponTrail;

    [Space(10)]
    [Header("=== TIMING MIXUP / KHỰNG HOẠT ẢNH LẤY ĐÀ (HOLD WIND-UP) ===")]
    [Tooltip("Bật/tắt cơ chế giữ nhịp đòn lấy đà (Timing Mixup / Hold Wind-up) - Áp dụng cho chiêu 1, 2, 3")]
    [SerializeField] private bool enableTimingMixup = true;
    [Tooltip("Cho phép áp dụng Timing Mixup cho Chiêu 1 HorizontalSlash (Tắt mặc định giống RedIgnis để sóng kiếm bay ra dứt khoát, không bị trễ nhịp hiệu ứng)")]
    [SerializeField] private bool applyTimingMixupToHorizontalSlash = false;
    [Tooltip("Tỷ lệ kích hoạt giữ nhịp đòn lấy đà (0.5 = 50% ngẫu nhiên lúc có lúc không, 1.0 = luôn luôn giữ nhịp, 0 = tắt)")]
    [Range(0f, 1f)]
    [SerializeField] private float timingMixupChance = 0.5f;
    [Tooltip("Thời gian hoạt ảnh chạy tự nhiên trước khi khựng giữ nhịp (giây, mặc định 0.20s để vung kiếm lên đỉnh)")]
    [SerializeField] private float windupWaitTime = 0.20f;
    [Tooltip("Thời gian dừng/khựng tối thiểu (giây) - Mặc định 0.5s")]
    [SerializeField] private float minHoldDuration = 0.5f;
    [Tooltip("Thời gian dừng/khựng tối đa (giây) - Mặc định 0.8s")]
    [SerializeField] private float maxHoldDuration = 0.8f;
    [Tooltip("Thời gian khựng giữ nhịp cố định cho Chiêu 1 HorizontalSlash (giây) - Mặc định 0.7s")]
    [SerializeField] private float horizontalSlashHoldDuration = 0.7f;
    [Tooltip("Tốc độ hoạt ảnh trong lúc khựng (0 = đóng băng 100%, 0.02 = nén cơ siêu chậm)")]
    [Range(0f, 0.2f)]
    [SerializeField] private float holdAnimationSpeed = 0.02f;

    [Space(10)]
    [Header("=== KỸ NĂNG 1: HORIZONTAL SLASH (CHÉM NGANG - PHÍM 1) ===")]
    [Tooltip("Prefab sóng kiếm bay ngang (Ignis_Slash_Horizontal)")]
    [SerializeField] private GameObject horizontalSlashPrefab;
    [Tooltip("Prefab hiệu ứng va chạm của sóng kiếm ngang (Ignis_Slash_Impact)")]
    [SerializeField] private GameObject horizontalSlashImpactVfxPrefab;
    [Tooltip("Sát thương sóng kiếm ngang")]
    [SerializeField] private float horizontalSlashDamage = 50f;
    [Tooltip("Lực đẩy lùi sóng kiếm ngang (< 1.2 chỉ trừ Poise Player: <= 0.8 trừ 35, > 0.8 trừ 70; >= 1.2 ép Player bị GetHit ngay)")]
    [SerializeField] private float horizontalSlashKnockback = 0.75f;
    [Tooltip("Thời gian hồi chiêu (giây)")]
    [SerializeField] private float horizontalSlashCooldown = 10.0f;
    [Tooltip("Độ trễ vung kiếm trước khi phóng sóng kiếm (giây). Mặc định: 0.40s")]
    [SerializeField] private float horizontalSlashDelay = 0.40f;
    [Tooltip("Tốc độ bay của sóng kiếm ngang (m/s)")]
    [SerializeField] private float horizontalSlashProjectileSpeed = 20f;
    [Tooltip("Khoảng cách bay tối đa của sóng kiếm ngang (m)")]
    [SerializeField] private float horizontalSlashMaxDistance = 16.0f;
    [Tooltip("Góc nghiêng sóng kiếm (độ): 0 = chém ngang")]
    [SerializeField] private float horizontalSlashTiltAngle = 0f;
    [Tooltip("Bù độ cao xuất phát của sóng kiếm ngang (mét)")]
    [SerializeField] private float horizontalSlashHeightOffset = 0f;
    [Tooltip("Tổng thời gian thực hiện chiêu/khóa hành động (giây)")]
    [SerializeField] private float horizontalSlashTotalDuration = 1.6f;

    [Space(10)]
    [Header("=== KỸ NĂNG 2: JUMP ATTACK (NHẢY CHÉM DẬM ĐẤT - PHÍM 2) ===")]
    [Tooltip("Prefab hiệu ứng nổ lan dậm đất (Ignis_Jump_Impact)")]
    [SerializeField] private GameObject jumpImpactVfxPrefab;
    [Tooltip("Sát thương nổ lan khi dậm đất")]
    [SerializeField] private float jumpAttackDamage = 80f;
    [Tooltip("Lực đẩy lùi nổ dậm đất (< 1.2 chỉ trừ Poise Player; >= 1.2 ép Player bị GetHit ngay)")]
    [SerializeField] private float jumpAttackKnockback = 2.8f;
    [Tooltip("Thời gian hồi chiêu (giây)")]
    [SerializeField] private float jumpAttackCooldown = 12.0f;
    [Tooltip("Độ trễ nhún người trước khi bật nhảy (giây). Mặc định: 0.25s")]
    [SerializeField] private float jumpAttackWindupDelay = 0.25f;
    [Tooltip("Thời gian bay tối thiểu trên không (giây). Mặc định: 0.85s")]
    [SerializeField] private float jumpAttackLeapDuration = 0.85f;
    [Tooltip("Tốc độ bay khi nhảy tới áp sát Player (m/s)")]
    [SerializeField] private float jumpLeapSpeed = 12.0f;
    [Tooltip("Khoảng cách nhảy tới tối đa (m)")]
    [SerializeField] private float jumpLeapDistance = 25.0f;
    [Tooltip("Khoảng cách tối thiểu với Player để được phép dùng Chiêu 2 Jump Attack (mét). Mặc định: 10.0m để tránh bay quá nhanh ở cự ly gần")]
    [SerializeField] private float jumpAttackMinDistance = 10.0f;
    [Tooltip("Khoảng dừng ngay trước mặt Player khi tiếp đất (m)")]
    [SerializeField] private float jumpStopOffset = 1.3f;
    [Tooltip("Độ cao nhấc bổng nhảy parabol (m)")]
    [SerializeField] private float jumpAttackApexHeight = 1.8f;
    [Tooltip("Bán kính nổ sát thương AoE khi dậm đất (m)")]
    [SerializeField] private float jumpAttackRadius = 2.4f;
    [Tooltip("Bù độ cao điểm nổ dậm đất (mét)")]
    [SerializeField] private float jumpImpactHeightOffset = 0f;
    [Tooltip("Thời gian hồi phục sau khi tiếp đất trước khi hành động tiếp (giây)")]
    [SerializeField] private float jumpAttackRecoveryDuration = 0.85f;

    [Space(10)]
    [Header("=== KỸ NĂNG 3: COMBO ATTACK (CHÉM LIÊN HOÀN 4 NHÁT - PHÍM 3) ===")]
    [Tooltip("Sát thương mỗi nhát chém")]
    [SerializeField] private float comboHitDamage = 35f;
    [Tooltip("Lực đẩy lùi các nhát chém thường trong combo (< 1.2 chỉ trừ Poise Player; >= 1.2 ép Player bị GetHit ngay)")]
    [SerializeField] private float comboHitKnockback = 0.55f;
    [Tooltip("Lực đẩy lùi nhát chém kết thúc cuối chuỗi combo")]
    [SerializeField] private float comboFinisherKnockback = 1.35f;
    [Tooltip("Thời gian hồi chiêu (giây)")]
    [SerializeField] private float comboAttackCooldown = 10.0f;
    [Tooltip("Mốc thời gian (giây) của từng nhát chém 1, 2, 3, 4 trong clip animation")]
    [SerializeField] private float[] comboHitTimers = new float[] { 0.55f, 1.35f, 2.20f, 2.80f };
    [Tooltip("Khoảng cách nhích lướt tới ở mỗi nhát chém (m)")]
    [SerializeField] private float comboLungeDistance = 0.55f;
    [Tooltip("Bán kính chém trúng quét hình nón trước mặt (m)")]
    [SerializeField] private float comboHitRadius = 3.2f;
    [Tooltip("Thời gian hồi phục sau khi kết thúc 4 nhát chém (giây)")]
    [SerializeField] private float comboRecoveryDuration = 0.90f;

    [Space(10)]
    [Header("=== KỸ NĂNG 4: TELEPORT SLASH (DỊCH CHUYỂN XOAY NGƯỜI CHÉM XUỐNG - PHÍM 4) ===")]
    [Tooltip("Prefab hiệu ứng biến mất / xuất hiện (nổ tím hoặc khói tối)")]
    [SerializeField] private GameObject teleportVfxPrefab;
    [Tooltip("Prefab hiệu ứng chém cắm kiếm nổ dậm đất")]
    [SerializeField] private GameObject teleportImpactVfxPrefab;
    [Tooltip("Sát thương nhát chém cắm kiếm dậm đất")]
    [SerializeField] private float teleportSlashDamage = 85f;
    [Tooltip("Lực đẩy lùi nổ dậm kiếm khi dịch chuyển (< 1.2 chỉ trừ Poise Player; >= 1.2 ép Player bị GetHit ngay)")]
    [SerializeField] private float teleportSlashKnockback = 2.5f;
    [Tooltip("Thời gian hồi chiêu (giây)")]
    [SerializeField] private float teleportSlashCooldown = 12.0f;
    [Tooltip("Khoảng cách xuất hiện trước mặt Player (m)")]
    [SerializeField] private float teleportOffsetDistance = 1.8f;
    [Tooltip("Bù khoảng cách điểm nổ dậm kiếm trước mặt Boss (m)")]
    [SerializeField] private float teleportSlamOffset = 1.5f;
    [Tooltip("Bán kính nổ sát thương AoE dậm kiếm (m)")]
    [SerializeField] private float teleportSlashRadius = 3.0f;
    [Tooltip("Thời gian hồi phục sau khi tiếp đất trước khi hành động tiếp (giây)")]
    [SerializeField] private float teleportRecoveryDuration = 0.90f;

    [Space(10)]
    [Header("=== KỸ NĂNG 5: ATTACK SLASH (CHÉM NGANG CẬN CHIẾN TẠO VỆT KIẾM - PHÍM 5) ===")]
    [Tooltip("Sát thương nhát chém ngang cận chiến")]
    [SerializeField] private float attackSlashDamage = 65f;
    [Tooltip("Lực đẩy lùi nhát chém ngang cận chiến (< 1.2 chỉ trừ Poise Player: <= 0.8 trừ 35, > 0.8 trừ 70; >= 1.2 ép Player bị GetHit ngay)")]
    [SerializeField] private float attackSlashKnockback = 0.85f;
    [Tooltip("Thời gian hồi chiêu (giây)")]
    [SerializeField] private float attackSlashCooldown = 10.0f;
    [Tooltip("Độ trễ vung kiếm trước khi vung trúng điểm chém (giây). Mặc định: 0.75s (khớp đỉnh vung AttackSlashDI)")]
    [SerializeField] private float attackSlashDelay = 0.75f;
    [Tooltip("Khoảng cách bước chân lướt tới trước khi vung chém áp sát Player (m)")]
    [SerializeField] private float attackSlashLungeDistance = 1.2f;
    [Tooltip("Tầm với tối đa của nhát chém quét ngang cận chiến (m)")]
    [SerializeField] private float attackSlashReach = 3.5f;
    [Tooltip("Góc quét tối đa phía trước của nhát chém ngang (độ)")]
    [SerializeField] private float attackSlashMaxAngle = 85f;
    [Tooltip("Thời gian tồn tại của vệt chém kiếm (Sword Trail) trong không khí trước khi biến mất hoàn toàn (giây)")]
    [Range(0.1f, 2.0f)]
    [SerializeField] private float attackSlashTrailDuration = 0.55f;
    [Tooltip("Prefab hiệu ứng va chạm chém trúng Player (tùy chọn)")]
    [SerializeField] private GameObject attackSlashImpactVfxPrefab;
    [Tooltip("Tổng thời gian thực hiện chiêu/khóa hành động (giây)")]
    [SerializeField] private float attackSlashTotalDuration = 1.67f;

    [Space(10)]
    [Header("=== GÓC BÙ HƯỚNG MẶT MODEL HOẠT ẢNH (ANIMATION FACING OFFSETS) ===")]
    [Tooltip("Góc bù hướng xoay cho Chiêu 2 (JumpAttackDI) - Mặc định 0")]
    [SerializeField] private float jumpAttackFacingOffset = 0f;
    [Tooltip("Góc bù hướng xoay cho Chiêu 3 (ComboAttackDI) - Mặc định 0")]
    [SerializeField] private float comboAttackFacingOffset = 0f;
    [Tooltip("Góc bù hướng xoay cho Chiêu 4 (TeleportSlashDI) - Mặc định 0")]
    [SerializeField] private float teleportSlashFacingOffset = 0f;
    [Tooltip("Góc bù hướng xoay cho Chiêu 5 (AttackSlashDI) - Mặc định +68")]
    [SerializeField] private float attackSlashFacingOffset = 68.0f;
    [Tooltip("Góc bù hướng xoay cho động tác quỳ suy yếu (WeakenFrontDI) - Mặc định +20 (quay qua phải 20 độ)")]
    [SerializeField] private float weakenFrontFacingOffset = 20.0f;
    [Tooltip("Góc bù hướng xoay cho động tác đứng dậy (WeakenBackDI) - Mặc định +20 (quay qua phải 20 độ)")]
    [SerializeField] private float weakenBackFacingOffset = 20.0f;
    [Tooltip("Tầm với tối đa của nhát chém Chiêu 3 (mét) - Chỉ gây sát thương khi Player trong tầm này")]
    [SerializeField] private float comboAttackReach = 2.4f;
    [Tooltip("Góc quét tối đa phía trước của nhát chém Chiêu 3 (độ) - Chỉ gây sát thương khi Player trong góc này")]
    [SerializeField] private float comboAttackMaxAngle = 65f;

    [Space(10)]
    [Header("=== NHỊP NGHỈ CHIẾN ĐẤU (COMBAT PACING - TRÁNH SPAM CHIÊU) ===")]
    [Tooltip("Khoảng thời gian giãn cách tối thiểu khi random giữa 2 lần tung chiêu liên tiếp (giây)")]
    [SerializeField] private float attackPacingMinInterval = 3.0f;
    [Tooltip("Khoảng thời gian giãn cách tối đa khi random giữa 2 lần tung chiêu liên tiếp (giây)")]
    [SerializeField] private float attackPacingInterval = 3.5f;
    [Tooltip("Bật/tắt cân bằng tần suất dùng chiêu trong 1 trận đấu để mọi chiêu khả dụng được xoay vòng đều đặn")]
    [SerializeField] private bool enforceBalancedSkillRotation = true;
    [Tooltip("Số lần chênh lệch tối đa cho phép giữa chiêu đang dùng nhiều nhất và chiêu khả dụng dùng ít nhất")]
    [Min(1)]
    [SerializeField] private int maxSkillUsageLead = 1;

    private float nextAttackAllowedTime = 0f;
    private float currentAttackPacingDuration = 3.5f;
    private int lastUsedSkillIndex = -1; // Chống lặp chiêu liên tiếp
    private readonly int[] skillUseCounts = new int[5];

    [Header("=== PHẢN HỒI NHẬN ĐÒN & CHỚP TRẮNG ===")]
    [SerializeField] private float hitFlashDuration = 0.12f;
    [SerializeField] private Color hitFlashColor = Color.white;
    [SerializeField] private float hitFlashEmissionIntensity = 2.5f;

    [Space(10)]
    [Header("=== ÂM THANH BOSS (DARKNESS IGNIS SFX - TÙY CHỌN GHI ĐÈ AUDIOMANAGER) ===")]
    [Tooltip("Di chuyển: Âm thanh bước chân giáp nặng (Walk_DI). Để trống sẽ tự dùng từ AudioManager.")]
    [SerializeField] private AudioClip walkSfx;
    [Tooltip("Cạn Poise (1/3): Tiếng kim loại vỡ ngay khi cạn thanh Poise (WeakenRoutineDI). Để trống sẽ tự dùng từ AudioManager.")]
    [SerializeField] private AudioClip poiseBreakSfx;
    [Tooltip("Cạn Poise (2/3): Tiếng khi quỳ gối xuống sàn (WeakenFrontDI). Để trống sẽ tự dùng từ AudioManager.")]
    [SerializeField] private AudioClip weakenKneelSfx;
    [Tooltip("Thời điểm phát tiếng quỳ gối trong clip WeakenFrontDI (giây, boss chạm gối ở ~2.55s-2.75s).")]
    [Range(0f, 3.5f)]
    [SerializeField] private float weakenKneelSfxDelay = 2.35f;
    [Tooltip("Cạn Poise (3/3): Câu thoại khi Boss đứng dậy (WeakenBackDI - 'No mercy!'). Để trống sẽ tự dùng từ AudioManager.")]
    [SerializeField] private AudioClip weakenStandUpVoiceSfx;
    [Tooltip("Thời điểm phát câu thoại trong clip WeakenBackDI (giây, boss bắt đầu rướn đứng dậy ở ~1.5s).")]
    [Range(0f, 3.0f)]
    [SerializeField] private float weakenStandUpVoiceDelay = 1.20f;
    [Tooltip("Chết: Âm thanh khi Boss bị tiêu diệt (Dead_DI). Để trống sẽ tự dùng từ AudioManager.")]
    [SerializeField] private AudioClip deathSfx;
    [Tooltip("Chiêu 1: Âm thanh chém ngang phóng sóng kiếm (Skill1_DI). Để trống sẽ tự dùng từ AudioManager.")]
    [SerializeField] private AudioClip horizontalSlashSfx;
    [Tooltip("Chiêu 1: Phát âm thanh sớm trước thời điểm phóng sóng kiếm (giây) để khớp đỉnh vung (1.0s-1.15s).")]
    [Range(0f, 0.8f)]
    [SerializeField] private float horizontalSlashSfxLeadTime = 0.35f;
    [Tooltip("Chiêu 1: Âm thanh hiệu ứng lửa bay ra của sóng kiếm (FireSlashRI). Để trống sẽ tự dùng từ AudioManager.")]
    [SerializeField] private AudioClip fireSlashSfx;
    [Tooltip("Chiêu 2 (Nhảy lên): Âm thanh khi bật nhảy (Skill2_Start_DI). Để trống sẽ tự dùng từ AudioManager.")]
    [SerializeField] private AudioClip jumpAttackStartSfx;
    [Tooltip("Chiêu 2 (Tiếp đất): Âm thanh đáp xuống chém nổ AoE (Skill2_End_DI). Để trống sẽ tự dùng từ AudioManager.")]
    [SerializeField] private AudioClip jumpAttackImpactSfx;
    [Tooltip("Chiêu 3 (Đòn 1): Âm thanh nhát chém 1 (Skill3_1_DI). Để trống sẽ tự dùng từ AudioManager.")]
    [SerializeField] private AudioClip comboHit1Sfx;
    [Tooltip("Chiêu 3 (Đòn 2): Âm thanh nhát chém 2 (Skill3_2_DI). Để trống sẽ tự dùng từ AudioManager.")]
    [SerializeField] private AudioClip comboHit2Sfx;
    [Tooltip("Chiêu 3 (Đòn 3): Âm thanh nhát chém 3 (Skill3_3_DI). Để trống sẽ tự dùng từ AudioManager.")]
    [SerializeField] private AudioClip comboHit3Sfx;
    [Tooltip("Chiêu 3: Phát âm thanh sớm trước từng nhát chém combo (giây) để khớp động tác.")]
    [Range(0f, 0.35f)]
    [SerializeField] private float comboSlashSfxLeadTime = 0.14f;
    [Tooltip("Chiêu 4 (Dịch chuyển): Âm thanh biến mất dịch chuyển (Skill4_Start_DI). Để trống sẽ tự dùng từ AudioManager.")]
    [SerializeField] private AudioClip teleportStartSfx;
    [Tooltip("Chiêu 4 (Chém): Âm thanh cắm kiếm nổ dậm đất (Skill4_End_DI). Để trống sẽ tự dùng từ AudioManager.")]
    [SerializeField] private AudioClip teleportSlashSfx;
    [Tooltip("Chiêu 4: Phát âm thanh chém sớm trước khoảnh khắc cắm kiếm (giây).")]
    [Range(0f, 0.4f)]
    [SerializeField] private float teleportSlashSfxLeadTime = 0.14f;
    [Tooltip("Chiêu 5: Âm thanh lướt chém ngang cận chiến (Skill5_DI). Để trống sẽ tự dùng từ AudioManager.")]
    [SerializeField] private AudioClip attackSlashSfx;
    [Tooltip("Chiêu 5: Phát âm thanh sớm trước điểm vung chém (giây).")]
    [Range(0f, 0.4f)]
    [SerializeField] private float attackSlashSfxLeadTime = 0.18f;

    private float walkAudioTimer = 0f;
    private AudioSource activeWalkAudioSource;
    private AudioSource activeSkillAudioSource;

    // Private runtime state
    private Animator anim;
    private CharacterController characterController;
    private Health health;
    private DarknessIgnisClothMotion clothMotion;
    private Renderer[] allRenderers;
    private Coroutine flashCoroutine;

    private Vector2 desiredMoveInput = Vector2.zero;
    private Vector2 currentSmoothMoveInput = Vector2.zero;
    private float currentSmoothSpeed = 0f;
    private int currentActiveMoveType = 0;
    private float lastMoveCommandTime = -1f;
    private bool hasManualArrowInput = false;

    private bool isAttacking = false;
    private bool isWeakened = false;
    private bool isDead = false;
    private Coroutine currentAttackRoutine = null;
    private Coroutine weakenRoutine = null;

    private float[] skillCooldownTimers = new float[5];
    private float[] skillCooldownMax = new float[5];

    // Animator Hashes
    private static readonly int MoveTypeHash = Animator.StringToHash("MoveType");
    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int WalkSpeedHash = Animator.StringToHash("WalkSpeed");
    private static readonly int MoveXHash = Animator.StringToHash("MoveX");
    private static readonly int MoveZHash = Animator.StringToHash("MoveZ");
    private static readonly int HorizontalSlashHash = Animator.StringToHash("HorizontalSlash");
    private static readonly int JumpAttackHash = Animator.StringToHash("JumpAttack");
    private static readonly int ComboAttackHash = Animator.StringToHash("ComboAttack");
    private static readonly int TeleportSlashHash = Animator.StringToHash("TeleportSlash");
    private static readonly int AttackSlashHash = Animator.StringToHash("AttackSlash");
    private static readonly int DeadHash = Animator.StringToHash("Dead");
    private static readonly int WeakenHash = Animator.StringToHash("Weaken");

    // Public properties
    public float BossMaxHealth => bossMaxHealth;
    public float CurrentPoise => currentPoise;
    public float MaxPoise => maxPoise;
    public float CurrentStamina => currentPoise;
    public float MaxStamina => maxPoise;
    public bool IsWeakened => isWeakened;
    public bool IsDead => isDead;
    public float HorizontalSlashMaxDistance => horizontalSlashMaxDistance;
    public float JumpLeapDistance => jumpLeapDistance;
    public float JumpAttackMinDistance => jumpAttackMinDistance;
    public float JumpStopOffset => jumpStopOffset;
    public float TeleportSlashDamage => teleportSlashDamage;
    public float AttackSlashCooldown => attackSlashCooldown;
    public float AttackSlashDamage => attackSlashDamage;
    public float AttackSlashReach => attackSlashReach;
    public float AttackSlashLungeDistance => attackSlashLungeDistance;
    public float AttackSlashTrailDuration => attackSlashTrailDuration;
    public float AttackSlashMaxDistance => attackSlashReach + attackSlashLungeDistance;
    public float NextAttackAllowedTime => nextAttackAllowedTime;
    public bool HasManualArrowInput => hasManualArrowInput;
    public float ComboAttackReach => comboAttackReach;
    public float ComboAttackEffectiveRange
    {
        get
        {
            int hitCount = (comboHitTimers != null && comboHitTimers.Length > 0) ? comboHitTimers.Length : 4;
            float totalLunge = Mathf.Max(0.55f, comboLungeDistance) * hitCount;
            return Mathf.Max(comboAttackReach + totalLunge, comboAttackReach + 2.2f);
        }
    }
    public float TeleportSlashRadius => teleportSlashRadius;
    public Health BossHealth => health;

    [Header("=== STANDBY & INTRO HẦM NGỤC ===")]
    [SerializeField] private bool isCinematicStandby = false;
    [Tooltip("Tốc độ bước đi bộ xuống cầu thang trong Cutscene Intro (m/s)")]
    [SerializeField] private float introWalkSpeed = 2.6f;
    private bool isOpeningSequence = false;
    private Coroutine openingSequenceCoroutine = null;

    public bool IsCinematicStandby => isCinematicStandby;
    public bool IsOpeningSequence => isOpeningSequence;
    public BossKind Kind => BossKind.DarknessIgnis;
    public string BossDisplayName => "DARKNESS IGNIS";
    public bool HasPoiseSystem => true;
    public bool HasPhase2Marker => false;
    public UnityEvent<float, float> OnPoiseChangedEvent => onPoiseChanged;
    public Health BossHealthComponent => health;
    public Transform BossTransform => transform;

    private void Awake()
    {
        // 1. Tìm đúng Animator chứa Humanoid Avatar trên GameObject con IgnisTim
        Animator childAnim = null;
        Animator[] allAnims = GetComponentsInChildren<Animator>(true);
        foreach (var a in allAnims)
        {
            if (a.gameObject != gameObject && a.isHuman)
            {
                childAnim = a;
                break;
            }
            if (a.gameObject != gameObject && childAnim == null)
            {
                childAnim = a;
            }
        }

        // 2. Nếu trên root cha Boss_DarknessIgnis có Animator thừa (không có Avatar), gỡ bỏ ngay
        Animator rootAnim = GetComponent<Animator>();
        if (rootAnim != null && rootAnim != childAnim)
        {
            Destroy(rootAnim);
        }

        anim = (childAnim != null) ? childAnim : rootAnim;
        if (anim != null)
        {
            anim.enabled = true;
            anim.applyRootMotion = false;
        }

        characterController = GetComponent<CharacterController>();
        health = GetComponent<Health>();
        clothMotion = GetComponentInChildren<DarknessIgnisClothMotion>(true);
        if (health == null) health = GetComponentInParent<Health>();

        SyncCooldownMax();
        CacheRenderers();
        AutoFindWeaponSocket();
        AutoFindWeaponFlame();
        AutoFindWeaponTrail();
        if (weaponTrail != null) weaponTrail.SetTrailActive(false);
        EnsureSpawnPoint();
        AutoCalibrateColliderForScale();
        ApplyBossStats();
        EnsureHealthBarUI();
    }

    private void OnValidate()
    {
        AutoFindWeaponSocket();
        AutoFindWeaponFlame();
        AutoFindWeaponTrail();
        if (weaponTrail != null) weaponTrail.SetTrailActive(false);
        EnsureSpawnPoint();
        AutoCalibrateColliderForScale();
        SyncHealthToComponent();
        SyncCooldownMax();
        ApplySwordFlameSettings();
    }

    private void OnEnable()
    {
        if (health == null)
        {
            health = GetComponent<Health>();
            if (health == null) health = GetComponentInParent<Health>();
        }

        if (health != null)
        {
            health.onTakeDamage.AddListener(HandleOnTakeDamage);
            health.onHealthChanged.AddListener(HandleOnHealthChanged);
            health.onDeath.AddListener(Die);
        }
    }

    private void OnDisable()
    {
        StopAllBossAudio();
        SetModelVisible(true);
        BossHitFlashHelper.ResetFlash(allRenderers);
        if (health != null)
        {
            health.onTakeDamage.RemoveListener(HandleOnTakeDamage);
            health.onHealthChanged.RemoveListener(HandleOnHealthChanged);
            health.onDeath.RemoveListener(Die);
        }
    }

    private void Start()
    {
        ApplyBossStats();
        int currentFloor = GameManager.HasInstance ? GameManager.Instance.CurrentFloor : 1;
        ApplyFloorScaling(currentFloor);

        bool hasDungeonCampaign = BossArenaBoundsHelper.HasDungeonCampaign();
        if (isCinematicStandby && !hasDungeonCampaign)
        {
            SetStandbyOnPedestal(false);
        }

        if (autoFindPlayer && playerTarget == null)
        {
            FindPlayerTarget();
        }

        // Chỉ tự bind thanh máu ngay khi chạy trong Scene Test/Training; trong DungeonScene để BossIntroDirector điều phối
        if (!hasDungeonCampaign)
        {
            TryBindHUDHealth();
        }

        // Tự động bật hắc hỏa kiếm luôn luôn cháy rực
        AutoFindWeaponFlame();
        AutoFindWeaponTrail();
        ApplySwordFlameSettings();
        if (weaponFlame != null)
        {
            weaponFlame.Ignite(true);
        }
    }

    private void TryBindHUDHealth()
    {
        if (health == null) return;
        var hud = Object.FindAnyObjectByType<InfiniteLabyrinth.UI.BossHUDController>();
        if (hud != null)
        {
            hud.BindBossHealth(health);
        }
    }

    private void EnsureHealthBarUI()
    {
        // Boss Darkness Ignis sử dụng thanh máu Boss trên HUD, xóa bỏ thanh máu lơ lửng trên đầu
        Transform existing = transform.Find("EnemyHealthBar");
        if (existing != null)
        {
            if (Application.isPlaying) Destroy(existing.gameObject);
            else DestroyImmediate(existing.gameObject);
        }
    }

    private void CacheRenderers()
    {
        allRenderers = BossHitFlashHelper.CollectFlashRenderers(transform);
    }

    private void AutoFindWeaponSocket()
    {
        if (weaponSocket == null)
        {
            Transform[] allChildren = GetComponentsInChildren<Transform>(true);
            foreach (var child in allChildren)
            {
                if (child.name == "KiemTim" || child.name == "Hand_R_Weapon")
                {
                    weaponSocket = child;
                    break;
                }
            }
        }
    }

    private void AutoFindWeaponFlame()
    {
        // Ưu tiên cao nhất: Tìm IgnisSwordFlame trực tiếp trên socket kiếm (KiemTim)
        if (weaponSocket != null)
        {
            var flameInSocket = weaponSocket.GetComponentInChildren<IgnisSwordFlame>(true);
            if (flameInSocket != null)
            {
                weaponFlame = flameInSocket;
                return;
            }
        }

        // Nếu weaponFlame hiện tại nằm ngoài Boss hoặc bị null, tìm trong Boss
        if (weaponFlame == null || !weaponFlame.transform.IsChildOf(transform))
        {
            weaponFlame = GetComponentInChildren<IgnisSwordFlame>(true);
        }

        if (weaponFlame == null && weaponSocket != null)
        {
            GameObject flamePrefab = Resources.Load<GameObject>("DarknessIgnis_Sword_Flame");
#if UNITY_EDITOR
            if (flamePrefab == null)
            {
                flamePrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Characters/Boss/IgnisTim/VFX/DarknessIgnis_Sword_Flame.prefab");
            }
#endif
            if (flamePrefab != null)
            {
                GameObject instance = Instantiate(flamePrefab, weaponSocket);
                instance.name = "DarknessIgnis_Sword_Flame";
                instance.transform.localPosition = Vector3.zero;
                instance.transform.localRotation = Quaternion.identity;
                instance.transform.localScale = Vector3.one;
                weaponFlame = instance.GetComponent<IgnisSwordFlame>();
            }
        }
    }

    /// <summary>
    /// Đồng bộ các thông số độ dày, kích thước và độ đậm của luồng khí hắc hỏa xuống IgnisSwordFlame
    /// </summary>
    public void ApplySwordFlameSettings()
    {
        if (weaponFlame == null) AutoFindWeaponFlame();
        if (weaponFlame != null)
        {
            weaponFlame.SetAuraMultipliers(swordFlameDensity, swordFlameSize, swordFlameAlpha);
        }
    }

    private void AutoFindWeaponTrail()
    {
        if (weaponSocket != null)
        {
            var trailInSocket = weaponSocket.GetComponentInChildren<IgnisSwordTrail>(true);
            if (trailInSocket != null)
            {
                weaponTrail = trailInSocket;
                return;
            }
        }

        if (weaponTrail == null && weaponFlame != null)
        {
            weaponTrail = weaponFlame.GetComponentInChildren<IgnisSwordTrail>(true);
        }
        if (weaponTrail == null || !weaponTrail.transform.IsChildOf(transform))
        {
            weaponTrail = GetComponentInChildren<IgnisSwordTrail>(true);
        }
    }

    public void TriggerSwordTrail(float duration)
    {
        if (weaponTrail != null)
        {
            weaponTrail.PlayTrailFor(duration);
        }
    }

    public void SetSwordTrailActive(bool active)
    {
        if (weaponTrail != null)
        {
            weaponTrail.SetTrailActive(active);
        }
    }

    private void EnsureSpawnPoint()
    {
        if (slashSpawnPoint == null)
        {
            Transform existing = transform.Find("SlashSpawnPoint");
            if (existing != null)
            {
                slashSpawnPoint = existing;
            }
            else
            {
                GameObject spawnGo = new GameObject("SlashSpawnPoint");
                spawnGo.transform.SetParent(transform);
                spawnGo.transform.localPosition = new Vector3(0.08f, 0.75f, 0.70f);
                spawnGo.transform.localRotation = Quaternion.identity;
                spawnGo.transform.localScale = Vector3.one;
                slashSpawnPoint = spawnGo.transform;
            }
        }

        if (slashSpawnPoint != null)
        {
            slashSpawnPoint.localScale = Vector3.one;
            if (slashSpawnPoint.localPosition.y > 1.0f)
            {
                slashSpawnPoint.localPosition = new Vector3(0.08f, 0.75f, 0.70f);
            }
        }
    }

    [ContextMenu("Cân Chỉnh Kích Thước Theo Scale")]
    public void AutoCalibrateColliderForScale()
    {
        if (characterController == null) characterController = GetComponent<CharacterController>();
        if (characterController != null)
        {
            float s = transform.localScale.y;
            if (s > 0.05f)
            {
                characterController.height = 2.9f / s;
                characterController.center = new Vector3(0f, 1.45f / s, 0f);
                characterController.radius = 0.35f;
                characterController.stepOffset = 0.3f;
                characterController.skinWidth = 0.08f;
            }
        }
    }

    private void SyncCooldownMax()
    {
        if (skillCooldownMax == null || skillCooldownMax.Length != 5)
        {
            skillCooldownMax = new float[5];
        }
        skillCooldownMax[0] = horizontalSlashCooldown;
        skillCooldownMax[1] = jumpAttackCooldown;
        skillCooldownMax[2] = comboAttackCooldown;
        skillCooldownMax[3] = teleportSlashCooldown;
        skillCooldownMax[4] = attackSlashCooldown;
    }

    public void ApplyBossStats()
    {
        SyncHealthToComponent();
        currentPoise = maxPoise;
        isWeakened = false;
        onPoiseChanged?.Invoke(currentPoise, maxPoise);
        onStaminaChanged?.Invoke(currentPoise, maxPoise);
    }

    public void ApplyFloorScaling(int floor)
    {
        if (hasFloorScaled) return;
        hasFloorScaled = true;
        if (floor <= 1) return;

        if (baseBossMaxHealth < 0f) baseBossMaxHealth = bossMaxHealth;
        if (baseBossDefense < 0f) baseBossDefense = bossDefense;

        bossMaxHealth = Mathf.Round(baseBossMaxHealth * InfiniteLabyrinth.Progression.DungeonDifficultyScaler.GetBossHealthMultiplier(floor));
        bossDefense = baseBossDefense + InfiniteLabyrinth.Progression.DungeonDifficultyScaler.GetBossDefenseBonus(floor);

        float dmgMult = InfiniteLabyrinth.Progression.DungeonDifficultyScaler.GetBossDamageMultiplier(floor);
        horizontalSlashDamage *= dmgMult;
        jumpAttackDamage *= dmgMult;
        comboHitDamage *= dmgMult;
        teleportSlashDamage *= dmgMult;
        attackSlashDamage *= dmgMult;

        ApplyBossStats();
    }

    private void SyncHealthToComponent()
    {
        if (health == null)
        {
            health = GetComponent<Health>();
            if (health == null) health = GetComponentInParent<Health>();
        }

        if (health != null && bossMaxHealth > 0f)
        {
            var maxHpField = typeof(Health).GetField("maxHealth", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public);
            if (maxHpField != null) maxHpField.SetValue(health, bossMaxHealth);

            var curHpField = typeof(Health).GetField("currentHealth", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public);
            if (curHpField != null) curHpField.SetValue(health, bossMaxHealth);

            var baseHpField = typeof(Health).GetField("baseMaxHealth", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public);
            if (baseHpField != null) baseHpField.SetValue(health, bossMaxHealth);

            health.SetBaseDefense(bossDefense);
            health.onHealthChanged?.Invoke(bossMaxHealth, bossMaxHealth);
            onHealthChanged?.Invoke(bossMaxHealth, bossMaxHealth);
        }
    }

    private void Update()
    {
        if (isDead || isCinematicStandby || isOpeningSequence) return;

        UpdateCooldowns(Time.deltaTime);
        HandleKeyboardInput();
        UpdateLocomotion(Time.deltaTime);
    }

    private void UpdateCooldowns(float dt)
    {
        for (int i = 0; i < skillCooldownTimers.Length; i++)
        {
            if (skillCooldownTimers[i] > 0f)
            {
                skillCooldownTimers[i] = Mathf.Max(0f, skillCooldownTimers[i] - dt);
            }
        }
    }

    private void HandleKeyboardInput()
    {
        if (!enableDebugHotkeys)
        {
            hasManualArrowInput = false;
            return;
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        // 1. PHÍM MŨI TÊN DI CHUYỂN (ARROW KEYS)
        float horizontal = 0f;
        float vertical = 0f;

        hasManualArrowInput = keyboard.upArrowKey.isPressed || keyboard.downArrowKey.isPressed ||
                              keyboard.leftArrowKey.isPressed || keyboard.rightArrowKey.isPressed;

        if (hasManualArrowInput)
        {
            if (keyboard.upArrowKey.isPressed) vertical += 1f;
            if (keyboard.downArrowKey.isPressed) vertical -= 1f;
            if (keyboard.leftArrowKey.isPressed) horizontal -= 1f;
            if (keyboard.rightArrowKey.isPressed) horizontal += 1f;

            Move(horizontal, vertical);
        }

        // 2. PHÍM SỐ TẤN CÔNG (1, 2, 3, 4, 5 HOẶC NUMPAD 1, 2, 3, 4, 5)
        if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame) CastAttack(0); // HorizontalSlashDI (Chiêu 1)
        if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame) CastAttack(1); // JumpAttackDI (Chiêu 2)
        if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame) CastAttack(2); // ComboAttackDI (Chiêu 3)
        if (keyboard.digit4Key.wasPressedThisFrame || keyboard.numpad4Key.wasPressedThisFrame) CastAttack(3); // TeleportSlashDI (Chiêu 4)
        if (keyboard.digit5Key.wasPressedThisFrame || keyboard.numpad5Key.wasPressedThisFrame) CastAttack(4); // AttackSlashDI (Chiêu 5)

        // 3. Phím thử nghiệm: Trừ 150 máu để kiểm tra thanh máu & ghost bar (Phím H)
        if (keyboard.hKey.wasPressedThisFrame)
        {
            if (health != null)
            {
                health.TakeDamage(150f, transform.position, Vector3.zero);
                Debug.Log($"<color=yellow>[Test] Đã trừ 150 máu Darkness Ignis. Máu còn: {health.CurrentHealth}/{health.MaxHealth}</color>");
            }
        }

        // 4. Phím thử nghiệm: Hồi đầy máu & Hồi sinh (Phím R)
        if (keyboard.rKey.wasPressedThisFrame)
        {
            Revive();
            Debug.Log($"<color=green>[Test] Đã hồi đầy máu Darkness Ignis ({bossMaxHealth} HP)!</color>");
        }

        // 5. Phím thử nghiệm: Chết (Phím K)
        if (keyboard.kKey.wasPressedThisFrame) Die();

        // 6. Phím thử nghiệm: Trừ hết Poise để kiểm tra chuỗi Weaken (Phím J)
        if (keyboard.jKey.wasPressedThisFrame)
        {
            TakePoiseDamage(currentPoise > 0f ? currentPoise : maxPoise);
            Debug.Log("<color=yellow>[Test] Đã trừ cạn Poise để kích hoạt Weaken (Quỳ -> Đứng dậy)!</color>");
        }
    }

    /// <summary>
    /// Nhận lệnh di chuyển từ Bàn phím hoặc AI Agent
    /// </summary>
    public void Move(float horizontal, float vertical)
    {
        if (IsBusy())
        {
            desiredMoveInput = Vector2.zero;
            return;
        }

        desiredMoveInput = new Vector2(horizontal, vertical);
        if (desiredMoveInput.sqrMagnitude > 1f)
        {
            desiredMoveInput.Normalize();
        }
        lastMoveCommandTime = Time.time;
    }

    private void UpdateLocomotion(float dt)
    {
        if (anim == null)
        {
            anim = GetComponentInChildren<Animator>();
            if (anim == null) return;
        }

        if (IsBusy())
        {
            StopTrackedSource(ref activeWalkAudioSource);
            walkAudioTimer = 0f;
            desiredMoveInput = Vector2.zero;
            currentSmoothMoveInput = Vector2.zero;
            currentSmoothSpeed = 0f;
            currentActiveMoveType = 0;
            anim.SetFloat(SpeedHash, 0f, locomotionDampTime, dt);
            anim.SetFloat(WalkSpeedHash, 1f);
            anim.SetInteger(MoveTypeHash, 0);
            anim.SetFloat(MoveXHash, 0f, locomotionDampTime, dt);
            anim.SetFloat(MoveZHash, 0f, locomotionDampTime, dt);

            ApplyMovementAndGravity(Vector3.zero, dt);
            return;
        }

        // Tự động dừng nếu quá 0.45s không có lệnh di chuyển
        if (!hasManualArrowInput && (Time.time - lastMoveCommandTime > 0.45f))
        {
            desiredMoveInput = Vector2.zero;
        }

        // Gia tốc làm mượt đầu vào di chuyển
        float accel = (desiredMoveInput.sqrMagnitude > 0.01f) ? moveAcceleration : moveDeceleration;
        currentSmoothMoveInput = Vector2.MoveTowards(currentSmoothMoveInput, desiredMoveInput, accel * dt);
        currentSmoothSpeed = currentSmoothMoveInput.magnitude;

        // Xoay mặt mượt mà về phía Player
        if (alwaysFacePlayer)
        {
            Transform target = GetPlayerTarget();
            if (target != null)
            {
                SmoothFaceTarget(target, facePlayerSpeed);
            }
        }

        // Tính toán vận tốc di chuyển ngang
        Vector3 horizontalMove = Vector3.zero;
        if (currentSmoothSpeed > 0.03f)
        {
            float verticalSpeed = (currentSmoothMoveInput.y >= 0f) ? moveSpeed : backwardSpeed;
            Vector3 forwardMove = transform.forward * currentSmoothMoveInput.y * verticalSpeed;
            Vector3 strafeMove = transform.right * currentSmoothMoveInput.x * strafeSpeed;
            horizontalMove = (forwardMove + strafeMove);
        }

        // Áp dụng di chuyển ngang + Trọng lực liên tục
        ApplyMovementAndGravity(horizontalMove, dt);

        // Cập nhật Animator mượt mà bằng DampTime
        anim.SetFloat(SpeedHash, currentSmoothSpeed, locomotionDampTime, dt);
        anim.SetFloat(MoveXHash, currentSmoothMoveInput.x, locomotionDampTime, dt);
        anim.SetFloat(MoveZHash, currentSmoothMoveInput.y, locomotionDampTime, dt);

        // Xác định MoveType (1=Walk Forward DN, 2=Walk Back DI, 3=Walk Left DI, 4=Walk Right DI, 0=Idle)
        int prevMoveType = currentActiveMoveType;
        int newMoveType = currentActiveMoveType;
        if (currentSmoothSpeed >= 0.04f)
        {
            if (Mathf.Abs(currentSmoothMoveInput.y) >= Mathf.Abs(currentSmoothMoveInput.x) * 0.85f)
            {
                newMoveType = (currentSmoothMoveInput.y > 0f) ? 1 : 2;
            }
            else
            {
                newMoveType = (currentSmoothMoveInput.x > 0f) ? 4 : 3;
            }
        }
        else if (currentSmoothSpeed <= 0.03f)
        {
            newMoveType = 0;
        }

        if (newMoveType != currentActiveMoveType)
        {
            currentActiveMoveType = newMoveType;
            anim.SetInteger(MoveTypeHash, currentActiveMoveType);
        }

        // Đồng bộ nhịp bước chân Animator khớp 1:1 với tốc độ dịch chuyển thực tế (tránh bị lướt trên sàn)
        float targetWalkSpeed = 1f;
        if (currentActiveMoveType != 0)
        {
            float horizontalSpeed = new Vector2(horizontalMove.x, horizontalMove.z).magnitude;
            float referenceSpeed = currentActiveMoveType switch
            {
                1 => 3.0f,  // WalkDN (2.80s cho 2 chu kỳ bước ~3.0 m/s ở scale 2.0)
                2 => 1.75f, // WalkBackDI (1.367s bước lùi ngắn ~1.75 m/s ở scale 2.0)
                _ => 1.08f  // WalkLeftDI / WalkRightDI (dùng clip 1.833s chuẩn RedIgnis ~1.08 m/s ở scale 2.0)
            };
            targetWalkSpeed = Mathf.Clamp(horizontalSpeed / referenceSpeed, 0.55f, 2.00f);
        }

        if (prevMoveType != currentActiveMoveType)
        {
            anim.SetFloat(WalkSpeedHash, targetWalkSpeed);
        }
        else
        {
            anim.SetFloat(WalkSpeedHash, targetWalkSpeed, locomotionDampTime * 0.5f, dt);
        }
        UpdateWalkAudio(dt, currentActiveMoveType != 0 && currentSmoothSpeed >= 0.04f, targetWalkSpeed);
    }

    private void PlayTrackedBossSfx(AudioClip localOverride, Vector3 pos, System.Func<AudioManager, AudioSource> amPlayer, ref AudioSource trackedSlot, bool stopPreviousSlot = false)
    {
        if (stopPreviousSlot)
        {
            StopTrackedSource(ref trackedSlot);
        }

        if (AudioManager.HasInstance)
        {
            AudioSource src = amPlayer(AudioManager.Instance);
            if (src != null)
            {
                trackedSlot = src;
            }
        }
        else if (localOverride != null)
        {
            AudioSource.PlayClipAtPoint(localOverride, pos);
        }
    }

    private void StopTrackedSource(ref AudioSource src)
    {
        if (src != null)
        {
            src.loop = false;
            if (src.isPlaying)
            {
                src.Stop();
            }
            src = null;
        }
    }

    private void StopAllBossAudio()
    {
        StopTrackedSource(ref activeWalkAudioSource);
        StopTrackedSource(ref activeSkillAudioSource);
        walkAudioTimer = 0f;
    }

    private bool TryGetDarknessIgnisClipElapsedSeconds(string stateName, float defaultClipLength, out float clipElapsed)
    {
        clipElapsed = 0f;
        if (anim == null) return false;

        AnimatorStateInfo cur = anim.GetCurrentAnimatorStateInfo(0);
        if (cur.IsName(stateName))
        {
            float clipLen = cur.length > 0.01f ? cur.length : defaultClipLength;
            clipElapsed = Mathf.Max(0f, cur.normalizedTime) * clipLen;
            return true;
        }

        if (anim.IsInTransition(0))
        {
            AnimatorStateInfo nxt = anim.GetNextAnimatorStateInfo(0);
            if (nxt.IsName(stateName))
            {
                float clipLen = nxt.length > 0.01f ? nxt.length : defaultClipLength;
                clipElapsed = Mathf.Max(0f, nxt.normalizedTime) * clipLen;
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Cập nhật đồng hồ thời gian đã chạy của state Animator; trả về false nếu state đã chạy qua và thoát ra ngoài.
    /// </summary>
    private bool AdvanceAnimatorClipClock(string stateName, float defaultClipLength, float dt, ref bool hasEnteredState, ref float clipElapsed)
    {
        if (TryGetDarknessIgnisClipElapsedSeconds(stateName, defaultClipLength, out float animElapsed))
        {
            hasEnteredState = true;
            clipElapsed = Mathf.Max(clipElapsed, animElapsed);
            return true;
        }
        if (!hasEnteredState)
        {
            clipElapsed += dt;
            return true;
        }
        return false;
    }

    private IEnumerator WaitForAnimatorStateEntry(string stateName, float defaultClipLength, float maxTimeout = 0.30f)
    {
        float enterTimeout = maxTimeout;
        while (enterTimeout > 0f && !isDead && !TryGetDarknessIgnisClipElapsedSeconds(stateName, defaultClipLength, out _))
        {
            enterTimeout -= Time.deltaTime;
            yield return null;
        }
    }

    private IEnumerator WaitOutAnimatorState(string stateName, float maxWaitSeconds = 0.45f)
    {
        float remaining = maxWaitSeconds;
        while (remaining > 0f && anim != null && !isDead && anim.GetCurrentAnimatorStateInfo(0).IsName(stateName))
        {
            remaining -= Time.deltaTime;
            yield return null;
        }
    }

    private void UpdateWalkAudio(float dt, bool isMoving, float walkAnimSpeed)
    {
        if (!isMoving || isDead)
        {
            StopTrackedSource(ref activeWalkAudioSource);
            walkAudioTimer = 0f;
            return;
        }

        AudioClip resolvedClip = walkSfx != null ? walkSfx : (AudioManager.HasInstance ? AudioManager.Instance.DarknessIgnisWalkClip : null);
        if (resolvedClip == null) return;

        // File nhiều bước dài (Walk_DI 4.34s) -> loop 1 nguồn âm thanh bám vị trí và dừng tức thì khi hết di chuyển
        if (resolvedClip.length > 1.1f)
        {
            float targetPitch = Mathf.Clamp(walkAnimSpeed, 0.85f, 1.15f);
            if (activeWalkAudioSource == null || !activeWalkAudioSource.isPlaying || activeWalkAudioSource.clip != resolvedClip)
            {
                if (AudioManager.HasInstance)
                {
                    activeWalkAudioSource = AudioManager.Instance.PlayDarknessIgnisWalk(transform.position, walkSfx, targetPitch, loop: true);
                }
            }

            if (activeWalkAudioSource != null && activeWalkAudioSource.isPlaying)
            {
                activeWalkAudioSource.transform.position = transform.position;
                activeWalkAudioSource.pitch = targetPitch;
                if (AudioManager.HasInstance)
                {
                    activeWalkAudioSource.volume = AudioManager.Instance.VolDarknessIgnisWalk * AudioManager.Instance.EffectiveSfxMultiplier;
                }
            }
            return;
        }

        // File 1 bước ngắn -> lặp theo chu kỳ
        StopTrackedSource(ref activeWalkAudioSource);
        float interval = AudioManager.HasInstance ? AudioManager.Instance.DarknessIgnisWalkFootstepInterval : 0.55f;
        float speedScale = Mathf.Clamp(walkAnimSpeed, 0.7f, 1.4f);
        walkAudioTimer -= dt * speedScale;
        if (walkAudioTimer <= 0f)
        {
            walkAudioTimer = interval;
            if (AudioManager.HasInstance)
            {
                AudioManager.Instance.PlayDarknessIgnisWalk(transform.position, walkSfx, 1.0f, loop: false);
            }
            else
            {
                AudioSource.PlayClipAtPoint(resolvedClip, transform.position);
            }
        }
    }

    private void ApplyMovementAndGravity(Vector3 horizontalVelocity, float dt)
    {
        if (characterController != null && characterController.enabled)
        {
            if (characterController.isGrounded)
            {
                verticalVelocity = groundedGravity;
            }
            else
            {
                verticalVelocity += gravity * dt;
                if (verticalVelocity < -35f) verticalVelocity = -35f;
            }

            // Chống kẹt trên đầu Player (chỉ khi không trong trạng thái xuất chiêu)
            Transform pTarget = GetPlayerTarget();
            if (pTarget != null && !isAttacking)
            {
                Vector3 toBoss = transform.position - pTarget.position;
                float yDiff = toBoss.y;
                toBoss.y = 0f;
                float horizDist = toBoss.magnitude;

                if (horizDist < 1.3f)
                {
                    Vector3 slideDir = (horizDist > 0.05f) ? toBoss.normalized : -transform.forward;
                    float pushSpeed = (yDiff > 0.3f) ? 6.0f : 2.0f;
                    horizontalVelocity += slideDir * pushSpeed;
                }
            }

            Vector3 totalMove = horizontalVelocity;
            totalMove.y = verticalVelocity;
            characterController.Move(totalMove * dt);
            Vector3 clamped = BossArenaBoundsHelper.ClampToArenaSafeBounds(transform.position, transform, 2.0f);
            if ((clamped - transform.position).sqrMagnitude > 0.0001f)
            {
                characterController.enabled = false;
                transform.position = clamped;
                characterController.enabled = true;
            }
        }
        else
        {
            // Nếu đang trong trạng thái tấn công (ví dụ nhảy bay tự do trên không), KHÔNG can thiệp kéo xuống đất!
            if (isAttacking) return;

            Vector3 nextPos = transform.position + horizontalVelocity * dt;
            Vector3 groundPos = GetGroundPosition(nextPos);
            nextPos.y = groundPos.y;
            nextPos = BossArenaBoundsHelper.ClampToArenaSafeBounds(nextPos, transform, 2.0f);
            transform.position = nextPos;
        }
    }

    private bool? pendingForceTimingMixup = null;

    public void CastAttack(int attackIndex)
    {
        CastAttack(attackIndex, null);
    }

    public void CastAttack(int attackIndex, bool? forceTimingMixup)
    {
        if (IsBusy()) return;
        if (!CanCastAttack(attackIndex)) return;

        pendingForceTimingMixup = forceTimingMixup;

        lastUsedSkillIndex = attackIndex;
        if (attackIndex >= 0 && attackIndex < skillUseCounts.Length)
        {
            skillUseCounts[attackIndex]++;
        }
        SyncCooldownMax();
        skillCooldownTimers[attackIndex] = skillCooldownMax[attackIndex];

        switch (attackIndex)
        {
            case 0:
                currentAttackRoutine = StartCoroutine(HorizontalSlashRoutine());
                break;
            case 1:
                currentAttackRoutine = StartCoroutine(JumpAttackRoutine());
                break;
            case 2:
                currentAttackRoutine = StartCoroutine(ComboAttackRoutine());
                break;
            case 3:
                currentAttackRoutine = StartCoroutine(TeleportSlashRoutine());
                break;
            case 4:
                currentAttackRoutine = StartCoroutine(AttackSlashRoutine());
                break;
        }

        pendingForceTimingMixup = null;
    }

    public bool ShouldApplyTimingMixup(int attackIndex)
    {
        // Loại trừ hoàn toàn Chiêu 2 (JumpAttackDI), Chiêu 4 (TeleportSlashDI) và Chiêu 5 (AttackSlashDI)
        if (attackIndex == 1 || attackIndex == 3 || attackIndex == 4) return false;
        if (attackIndex == 0 && !applyTimingMixupToHorizontalSlash) return false;
        if (!enableTimingMixup) return false;
        if (timingMixupChance <= 0f) return false;

        if (pendingForceTimingMixup.HasValue && !pendingForceTimingMixup.Value)
        {
            return false;
        }

        return Random.value <= timingMixupChance;
    }

    public float GetRandomHoldDuration(int attackIndex)
    {
        if (!ShouldApplyTimingMixup(attackIndex)) return 0f;
        if (attackIndex == 0) return Mathf.Max(0f, horizontalSlashHoldDuration);
        return Random.Range(minHoldDuration, maxHoldDuration);
    }

    private IEnumerator HoldWindupRoutine(float holdTime)
    {
        if (holdTime <= 0f) yield break;

        if (windupWaitTime > 0f)
        {
            yield return new WaitForSeconds(windupWaitTime);
        }

        try
        {
            if (anim != null) anim.speed = holdAnimationSpeed;

            float timer = 0f;
            while (timer < holdTime)
            {
                timer += Time.deltaTime;
                Transform t = GetPlayerTarget();
                if (t != null)
                {
                    SmoothFaceTarget(t, facePlayerSpeed * 1.5f);
                }
                yield return null;
            }
        }
        finally
        {
            if (anim != null) anim.speed = 1.0f;
        }
    }

    // ==========================================
    // KỸ NĂNG 1: HORIZONTAL SLASH DI (CHÉM NGANG + SÓNG KIẾM)
    // ==========================================
    private IEnumerator HorizontalSlashRoutine()
    {
        isAttacking = true;
        desiredMoveInput = Vector2.zero;
        StopTrackedSource(ref activeWalkAudioSource);
        if (anim != null) anim.SetTrigger(HorizontalSlashHash);

        SetSwordTrailActive(true);

        yield return StartCoroutine(WaitForAnimatorStateEntry("HorizontalSlashDI", 3.167f, 0.30f));

        // Timing Mixup (Khựng lấy đà 0.5s - 1.0s)
        float holdTime = GetRandomHoldDuration(0);
        if (holdTime > 0f)
        {
            yield return StartCoroutine(HoldWindupRoutine(holdTime));
        }

        Transform target = GetPlayerTarget();
        float clipElapsed = 0f;
        bool enteredHoriz = TryGetDarknessIgnisClipElapsedSeconds("HorizontalSlashDI", 3.167f, out float initialElapsed);
        if (enteredHoriz)
        {
            clipElapsed = initialElapsed;
        }

        float fireTargetTime = Mathf.Max(0.25f, horizontalSlashDelay);
        float sfxTargetTime = Mathf.Max(0f, fireTargetTime - horizontalSlashSfxLeadTime);
        bool sfxPlayed = false;
        float safetyTimer = 0f;

        while (clipElapsed < fireTargetTime && safetyTimer < fireTargetTime + 1.5f)
        {
            float dt = Time.deltaTime;
            safetyTimer += dt;
            if (!AdvanceAnimatorClipClock("HorizontalSlashDI", 3.167f, dt, ref enteredHoriz, ref clipElapsed))
            {
                break;
            }

            if (target != null) SmoothFaceTarget(target, facePlayerSpeed * 1.5f);

            if (!sfxPlayed && clipElapsed >= sfxTargetTime)
            {
                sfxPlayed = true;
                Vector3 sfxPos = slashSpawnPoint != null ? slashSpawnPoint.position : (transform.position + transform.forward * 1.5f);
                PlayTrackedBossSfx(horizontalSlashSfx, sfxPos, am => am.PlayDarknessIgnisSkill1(sfxPos, horizontalSlashSfx), ref activeSkillAudioSource, stopPreviousSlot: true);
            }
            yield return null;
        }

        if (!sfxPlayed)
        {
            Vector3 sfxPos = slashSpawnPoint != null ? slashSpawnPoint.position : (transform.position + transform.forward * 1.5f);
            PlayTrackedBossSfx(horizontalSlashSfx, sfxPos, am => am.PlayDarknessIgnisSkill1(sfxPos, horizontalSlashSfx), ref activeSkillAudioSource, stopPreviousSlot: true);
        }

        // Phóng sóng kiếm bay ngang
        SpawnFlyingSlash(horizontalSlashPrefab, horizontalSlashTiltAngle, horizontalSlashDamage, horizontalSlashProjectileSpeed, horizontalSlashImpactVfxPrefab, horizontalSlashHeightOffset, horizontalSlashMaxDistance, horizontalSlashKnockback);

        float activeSwingDuration = 0.45f;
        yield return new WaitForSeconds(activeSwingDuration);

        SetSwordTrailActive(false);

        float remainingDuration = Mathf.Max(0.05f, horizontalSlashTotalDuration - fireTargetTime - activeSwingDuration);
        yield return new WaitForSeconds(remainingDuration);
        yield return StartCoroutine(WaitOutAnimatorState("HorizontalSlashDI", 0.45f));

        FinishAttack();
    }

    private void SpawnFlyingSlash(GameObject projectilePrefab, float tiltAngle, float slashDmg, float projSpeed, GameObject impactPrefab, float heightOffset = 0f, float maxDistance = 0f, float knockback = -1f)
    {
        if (projectilePrefab == null) return;

        // Định vị xuất phát bám sát mặt đất chuẩn xác như prefab gốc (khớp 100% với hình dáng gốc ở mặt sàn)
        Vector3 forwardOffset = transform.forward * 1.5f;
        Vector3 rawPos = transform.position + forwardOffset;
        Vector3 spawnPos = GetGroundPosition(rawPos) + Vector3.up * heightOffset;
        Vector3 fireDirection = transform.forward;

        Transform target = GetPlayerTarget();
        if (target != null)
        {
            Vector3 toTarget = (target.position - spawnPos);
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude > 0.1f)
            {
                fireDirection = toTarget.normalized;
            }
        }

        // Đảm bảo giữ nguyên góc độ ban đầu của hiệu ứng (hướng thẳng về mục tiêu, không nghiêng lệch)
        Quaternion spawnRot = Quaternion.LookRotation(fireDirection);
        GameObject proj = Instantiate(projectilePrefab, spawnPos, spawnRot);

        // 1. DarknessIgnisSlashProjectile chuyên biệt cho Darkness Ignis (giữ nguyên visual gốc, bay xuyên qua mục tiêu)
        if (proj.TryGetComponent(out DarknessIgnisSlashProjectile darknessProj))
        {
            if (knockback >= 0f) darknessProj.Knockback = knockback;
            darknessProj.SetFireSlashAudio(fireSlashSfx);
            darknessProj.Launch(transform, fireDirection, projSpeed, slashDmg, maxDistance);
            return;
        }

        // 2. Nếu chưa có component, tự động gắn DarknessIgnisSlashProjectile để điều khiển đạn bay xuyên
        if (projectilePrefab == horizontalSlashPrefab)
        {
            darknessProj = proj.AddComponent<DarknessIgnisSlashProjectile>();
            if (knockback >= 0f) darknessProj.Knockback = knockback;
            darknessProj.SetFireSlashAudio(fireSlashSfx);
            darknessProj.Launch(transform, fireDirection, projSpeed, slashDmg, maxDistance);
            return;
        }

        // 3. Fallback nếu dùng prefab dạng RedIgnisSlashProjectile
        RedIgnisSlashProjectile slash = proj.GetComponent<RedIgnisSlashProjectile>();
        if (slash == null)
        {
            slash = proj.AddComponent<RedIgnisSlashProjectile>();
        }

        if (slash != null)
        {
            slash.Damage = slashDmg;
            if (knockback >= 0f) slash.Knockback = knockback;
            if (impactPrefab != null) slash.HitVfxPrefab = impactPrefab;
            slash.SetFireSlashAudio(fireSlashSfx);
            slash.Launch(transform, fireDirection, projSpeed, 0f, maxDistance);
        }
    }

    private float ComputeJumpDistanceToTarget(float targetDist)
    {
        float stopOffset = Mathf.Max(0.5f, jumpStopOffset);
        float maxLeap = Mathf.Max(0f, jumpLeapDistance);
        return (targetDist > stopOffset) ? Mathf.Min(targetDist - stopOffset, maxLeap) : 0f;
    }

    // ==========================================
    // KỸ NĂNG 2: JUMP ATTACK DI (NHẢY TỚI DẬM ĐẤT CHÉM XUỐNG BÁM SÁT PLAYER NHƯ RED IGNIS)
    // ==========================================
    private IEnumerator JumpAttackRoutine()
    {
        isAttacking = true;
        desiredMoveInput = Vector2.zero;
        StopTrackedSource(ref activeWalkAudioSource);

        // 1. NGAY LẬP TỨC XOAY THẲNG MẶT VỀ PHÍA PLAYER
        Transform initialTarget = GetPlayerTarget();
        if (initialTarget != null)
        {
            Vector3 toInit = initialTarget.position - transform.position;
            toInit.y = 0f;
            if (toInit.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.LookRotation(toInit.normalized);
            }
        }

        if (anim != null) anim.SetTrigger(JumpAttackHash);
        SetSwordTrailActive(true);

        yield return StartCoroutine(WaitForAnimatorStateEntry("JumpAttackDI", 1.967f, 0.25f));

        // Giai đoạn nhún người lấy đà (Windup 0.20s khớp hoạt ảnh): bám đồng hồ clip Animator để đồng bộ lúc cất cánh
        float windupDuration = 0.20f;
        float clipElapsed = 0f;
        bool enteredJump = TryGetDarknessIgnisClipElapsedSeconds("JumpAttackDI", 1.967f, out float initialJumpElapsed);
        if (enteredJump) clipElapsed = initialJumpElapsed;

        float safetyTimer = 0f;
        while (clipElapsed < windupDuration && safetyTimer < windupDuration + 0.35f)
        {
            float dt = Time.deltaTime;
            safetyTimer += dt;
            if (!AdvanceAnimatorClipClock("JumpAttackDI", 1.967f, dt, ref enteredJump, ref clipElapsed))
            {
                break;
            }

            Transform p = GetPlayerTarget();
            if (p != null) SmoothFaceTarget(p, 500f);
            yield return null;
        }

        // 2. KHOẢNH KHẮC BẬT NHẢY RỜI SÀN:
        // Đo lường chính xác vị trí thời gian thực của Player để bay thẳng tới ngay trước mặt theo jumpStopOffset
        float stopOffset = Mathf.Max(0.5f, jumpStopOffset);
        float maxLeap = Mathf.Max(0f, jumpLeapDistance);
        Vector3 startPos = transform.position;
        Vector3 targetLandingPos = startPos + transform.forward * maxLeap;

        Transform liveTarget = GetPlayerTarget();
        if (liveTarget != null)
        {
            Vector3 toTarget = (liveTarget.position - startPos);
            toTarget.y = 0f;
            float dist = toTarget.magnitude;
            float leapDist = ComputeJumpDistanceToTarget(dist);
            if (dist > 0.05f)
            {
                targetLandingPos = startPos + toTarget.normalized * leapDist;
                SmoothFaceTarget(liveTarget, 1000f);
            }
        }

        // Lấy cao độ mặt sàn thực tế tại điểm rơi và điểm xuất phát (kèm khóa an toàn chống vượt Đại Môn)
        targetLandingPos = GetGroundPosition(targetLandingPos);
        targetLandingPos = BossArenaBoundsHelper.ClampToArenaSafeBounds(targetLandingPos, transform, 2.0f);
        startPos = GetGroundPosition(startPos);

        // Tạm thời tắt CharacterController để chuyển động parabol bay mượt mà, không va cấn Player trên không
        if (characterController != null) characterController.enabled = false;

        // Chiêu 2 (1/2): Âm thanh khi bật nhảy lên không
        PlayTrackedBossSfx(jumpAttackStartSfx, transform.position, am => am.PlayDarknessIgnisSkill2Start(transform.position, jumpAttackStartSfx), ref activeSkillAudioSource, stopPreviousSlot: true);

        // Tính toán thời gian bay đồng bộ hoàn hảo với hoạt ảnh:
        // Hoạt ảnh JumpAttackDI có pha trên không kéo dài đúng 0.766s (từ 0.20s cất cánh tới 0.966s lúc cắm kiếm chạm đất).
        float horizontalFlightDist = Vector2.Distance(
            new Vector2(startPos.x, startPos.z),
            new Vector2(targetLandingPos.x, targetLandingPos.z));
        float effectiveSpeed = (jumpLeapSpeed > 0.1f) ? jumpLeapSpeed : 14f;
        float leapDuration = Mathf.Clamp(horizontalFlightDist / effectiveSpeed, 0.45f, 1.15f);

        // Điều chỉnh tốc độ animation trong lúc bay để lưỡi kiếm chạm đất ĐÚNG VÀO MILIGIÂY Boss đáp đất
        const float animAirPhaseDuration = 0.766f;
        float leapAnimSpeed = animAirPhaseDuration / leapDuration;
        if (anim != null) anim.speed = leapAnimSpeed;

        float leapTimer = 0f;
        while (leapTimer < leapDuration)
        {
            leapTimer += Time.deltaTime;
            float t = Mathf.Clamp01(leapTimer / leapDuration);
            Vector3 currentPos = Vector3.Lerp(startPos, targetLandingPos, t);

            // Đường cong nhảy parabol nhấc bổng mượt mà
            float arcHeight = Mathf.Sin(t * Mathf.PI) * Mathf.Max(0.5f, jumpAttackApexHeight * 0.5f);
            currentPos.y = Mathf.Lerp(startPos.y, targetLandingPos.y, t) + arcHeight;

            transform.position = currentPos;
            yield return null;
        }

        // Chạm đất dậm kiếm: Đặt đúng vị trí mặt sàn, khôi phục tốc độ animation bình thường cho giai đoạn hồi phục
        transform.position = targetLandingPos;
        if (anim != null) anim.speed = 1.0f;
        if (characterController != null)
        {
            characterController.enabled = true;
            characterController.Move(Vector3.down * 0.15f);
        }
        verticalVelocity = groundedGravity;

        // Điểm nổ dậm kiếm nằm ngay trước mặt Boss theo jumpStopOffset
        Vector3 slamPoint = transform.position + transform.forward * stopOffset + Vector3.up * jumpImpactHeightOffset;

        // Chiêu 2 (2/2): Âm thanh đáp xuống chém nổ AoE
        PlayTrackedBossSfx(jumpAttackImpactSfx, slamPoint, am => am.PlayDarknessIgnisSkill2End(slamPoint, jumpAttackImpactSfx), ref activeSkillAudioSource, stopPreviousSlot: true);

        // Spawn VFX dậm đất nổ lan
        if (jumpImpactVfxPrefab != null)
        {
            Instantiate(jumpImpactVfxPrefab, slamPoint, Quaternion.identity);
        }

        // Gây sát thương AoE diện rộng
        DealAreaDamage(slamPoint, jumpAttackRadius, jumpAttackDamage, jumpAttackKnockback);

        // Sau khi hoàn thành cú dậm chém đất: Tắt vệt kiếm
        SetSwordTrailActive(false);

        yield return new WaitForSeconds(jumpAttackRecoveryDuration);
        yield return StartCoroutine(WaitOutAnimatorState("JumpAttackDI", 0.45f));

        FinishAttack();
    }

    // ==========================================
    // KỸ NĂNG 3: COMBO ATTACK DI (CHÉM LIÊN TỤC 4 NHÁT BÁM SÁT PLAYER NHƯ RED IGNIS)
    // ==========================================
    private IEnumerator ComboAttackRoutine()
    {
        isAttacking = true;
        desiredMoveInput = Vector2.zero;
        StopTrackedSource(ref activeWalkAudioSource);

        // 1. NGAY LẬP TỨC XOAY THẲNG MẶT VỀ PHÍA PLAYER
        Transform target = GetPlayerTarget();
        if (target != null)
        {
            Vector3 toTarget = (target.position - transform.position);
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.LookRotation(toTarget);
            }
        }

        if (anim != null) anim.SetTrigger(ComboAttackHash);

        // 2. NGAY TỪ ĐẦU CHUỖI COMBO: BẬT VỆT KIẾM TỨC THÌ CHO TOÀN BỘ CHUỖI VUNG CHÉM
        SetSwordTrailActive(true);

        // Chờ Animator thực sự vào state ComboAttackDI trước khi khựng Timing Mixup
        yield return StartCoroutine(WaitForAnimatorStateEntry("ComboAttackDI", 3.633f, 0.30f));

        // Timing Mixup (Khựng nhát chém đầu tiên nếu có)
        float comboHold = GetRandomHoldDuration(2);
        if (comboHold > 0f)
        {
            yield return StartCoroutine(HoldWindupRoutine(comboHold));
        }

        if (comboHitTimers == null || comboHitTimers.Length == 0)
        {
            comboHitTimers = new float[] { 0.55f, 1.35f, 2.20f, 2.80f };
        }

        float lungePerHit = (comboLungeDistance > 0.01f) ? comboLungeDistance : 0.55f;
        AudioClip[] comboOverrides = new AudioClip[] { comboHit1Sfx, comboHit2Sfx, comboHit3Sfx };

        float clipElapsed = 0f;
        bool enteredCombo = TryGetDarknessIgnisClipElapsedSeconds("ComboAttackDI", 3.633f, out float initialComboElapsed);
        if (enteredCombo)
        {
            clipElapsed = initialComboElapsed;
        }

        float prevTargetTime = 0f;
        for (int hit = 0; hit < comboHitTimers.Length; hit++)
        {
            float targetTime = comboHitTimers[hit];
            float nominalWindow = Mathf.Max(0.05f, targetTime - Mathf.Max(prevTargetTime, clipElapsed));
            prevTargetTime = targetTime;

            int soundIdx = Mathf.Min(hit, comboOverrides.Length - 1);
            AudioClip overrideClip = comboOverrides[soundIdx];
            float sfxTriggerTime = Mathf.Max(0f, targetTime - comboSlashSfxLeadTime);
            bool hitSfxPlayed = false;

            // Vừa xoay mặt bám theo Player vừa bước lướt tới trước mượt mà theo đồng hồ thật của Animator
            float lungeSpeed = lungePerHit / nominalWindow;
            float safetyTimer = 0f;
            float maxSafety = nominalWindow + 2.0f;
            while (clipElapsed < targetTime && safetyTimer < maxSafety)
            {
                float dt = Time.deltaTime;
                safetyTimer += dt;
                if (!AdvanceAnimatorClipClock("ComboAttackDI", 3.633f, dt, ref enteredCombo, ref clipElapsed))
                {
                    break;
                }

                if (!hitSfxPlayed && clipElapsed >= sfxTriggerTime)
                {
                    hitSfxPlayed = true;
                    Vector3 slashPos = transform.position + transform.forward * 1.4f + Vector3.up * 1.1f;
                    PlayTrackedBossSfx(overrideClip, slashPos, am => am.PlayDarknessIgnisSkill3Hit(soundIdx, slashPos, overrideClip), ref activeSkillAudioSource, stopPreviousSlot: true);
                }

                Transform p = GetPlayerTarget();
                if (p != null) SmoothFaceTarget(p, 180f);

                // Di chuyển vị trí thật của Boss tới trước bằng CharacterController (không xuyên tường/người)
                Vector3 moveVelocity = transform.forward * lungeSpeed;
                moveVelocity.y = groundedGravity;
                if (characterController != null && characterController.enabled)
                {
                    characterController.Move(moveVelocity * dt);
                    Vector3 clamped = BossArenaBoundsHelper.ClampToArenaSafeBounds(transform.position, transform, 2.0f);
                    if ((clamped - transform.position).sqrMagnitude > 0.0001f)
                    {
                        characterController.enabled = false;
                        transform.position = clamped;
                        characterController.enabled = true;
                    }
                }
                else
                {
                    Vector3 nextPos = GetGroundPosition(transform.position + moveVelocity * dt);
                    transform.position = BossArenaBoundsHelper.ClampToArenaSafeBounds(nextPos, transform, 2.0f);
                }

                yield return null;
            }

            if (!hitSfxPlayed)
            {
                Vector3 slashPos = transform.position + transform.forward * 1.4f + Vector3.up * 1.1f;
                PlayTrackedBossSfx(overrideClip, slashPos, am => am.PlayDarknessIgnisSkill3Hit(soundIdx, slashPos, overrideClip), ref activeSkillAudioSource, stopPreviousSlot: true);
            }

            // Gây sát thương nhát chém quét trước mặt
            float hitKnockback = (hit == comboHitTimers.Length - 1) ? comboFinisherKnockback : comboHitKnockback;
            DealAreaDamage(transform.position + transform.forward * 1.5f + Vector3.up * 1.0f, comboHitRadius, comboHitDamage, hitKnockback);
        }

        // Dứt toàn bộ nhát chém combo: Tắt vệt kiếm
        SetSwordTrailActive(false);

        // Chờ hoàn tất trọn vẹn clip ComboAttack (3.633s) để chuyển tiếp mượt mà vào IdleDI mà không bị giật
        float remainingDuration = Mathf.Max(comboRecoveryDuration, 3.633f - Mathf.Max(prevTargetTime, clipElapsed));
        yield return new WaitForSeconds(remainingDuration);
        yield return StartCoroutine(WaitOutAnimatorState("ComboAttackDI", 0.45f));

        FinishAttack();
    }

    // ==========================================
    // KỸ NĂNG 4: TELEPORT SLASH DI (DỊCH CHUYỂN XOAY NGƯỜI CHÉM XUỐNG - PHÍM 4)
    // ==========================================
    private IEnumerator TeleportSlashRoutine()
    {
        isAttacking = true;
        desiredMoveInput = Vector2.zero;
        StopTrackedSource(ref activeWalkAudioSource);

        try
        {
            // 1. NGAY LẬP TỨC XOAY THẲNG MẶT VỀ PHÍA PLAYER (ÁP DỤNG CHUẨN CHIÊU 2 & CHIÊU 3)
            Transform initialTarget = GetPlayerTarget();
            if (initialTarget != null)
            {
                Vector3 toInit = initialTarget.position - transform.position;
                toInit.y = 0f;
                if (toInit.sqrMagnitude > 0.01f)
                {
                    transform.rotation = Quaternion.LookRotation(toInit.normalized);
                }
            }

            if (anim != null) anim.SetTrigger(TeleportSlashHash);
            SetSwordTrailActive(true);

            yield return StartCoroutine(WaitForAnimatorStateEntry("TeleportSlashDI", 2.433f, 0.25f));

            // Phase 1: Lấy đà bắt đầu xoay người (0.00s -> 0.40s) bám theo đồng hồ clip Animator
            float clipElapsed = 0f;
            bool enteredTeleport = TryGetDarknessIgnisClipElapsedSeconds("TeleportSlashDI", 2.433f, out float initialTeleportElapsed);
            if (enteredTeleport) clipElapsed = initialTeleportElapsed;

            const float windupDuration = 0.40f;
            float safetyTimer = 0f;
            while (clipElapsed < windupDuration && safetyTimer < windupDuration + 0.50f)
            {
                float dt = Time.deltaTime;
                safetyTimer += dt;
                if (!AdvanceAnimatorClipClock("TeleportSlashDI", 2.433f, dt, ref enteredTeleport, ref clipElapsed))
                {
                    break;
                }

                Transform p = GetPlayerTarget();
                if (p != null)
                {
                    SmoothFaceTarget(p, 500f);
                }
                yield return null;
            }

            // Phase 2: Kích nổ burst tím & Ẩn thân biến mất (0.40s -> 0.85s)
            // Spawn VFX biến mất tại vị trí cũ & phát âm thanh dịch chuyển
            PlayTrackedBossSfx(teleportStartSfx, transform.position, am => am.PlayDarknessIgnisSkill4Start(transform.position, teleportStartSfx), ref activeSkillAudioSource, stopPreviousSlot: true);
            GameObject burstVfx = (teleportVfxPrefab != null) ? teleportVfxPrefab : jumpImpactVfxPrefab;
            if (burstVfx != null)
            {
                Instantiate(burstVfx, transform.position + Vector3.up * 1.0f, Quaternion.identity);
            }

            // Ẩn Boss & Tắt CharacterController
            SetModelVisible(false);
            if (characterController != null) characterController.enabled = false;

            // Chờ hết thời gian vô hình dịch chuyển (0.45s)
            const float invisibleDuration = 0.45f;
            yield return new WaitForSeconds(invisibleDuration);

            // Phase 3: Tái hiện NGAY TRƯỚC MẶT PLAYER THEO THỜI GIAN THỰC (t = 0.85s)
            // Tính toán vị trí xuất hiện thời gian thực để không bị lệch do Player di chuyển
            Transform liveTarget = GetPlayerTarget();
            if (liveTarget != null)
            {
                Vector3 playerPos = liveTarget.position;
                Vector3 playerFwd = liveTarget.forward;
                playerFwd.y = 0f;
                if (playerFwd.sqrMagnitude < 0.01f)
                {
                    playerFwd = (transform.position - playerPos);
                    playerFwd.y = 0f;
                }
                playerFwd.Normalize();

                // Đứng trước mặt player theo khoảng teleportOffsetDistance (mặc định 1.8m)
                float spawnDist = Mathf.Max(1.2f, teleportOffsetDistance);
                Vector3 destPos = playerPos + playerFwd * spawnDist;

                // Kiểm tra né tường phía trước player nếu có vật cản
                if (Physics.Raycast(playerPos + Vector3.up * 1.0f, playerFwd, out RaycastHit wallHit, spawnDist, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (wallHit.distance > 1.0f)
                    {
                        destPos = playerPos + playerFwd * (wallHit.distance - 0.4f);
                    }
                    else
                    {
                        destPos = playerPos - playerFwd * spawnDist;
                    }
                }

                destPos = GetGroundPosition(destPos);
                destPos = BossArenaBoundsHelper.ClampToArenaSafeBounds(destPos, transform, 2.2f);
                transform.position = destPos;

                // CĂN THẲNG TRỰC DIỆN MẶT VÀO PLAYER (ÁP DỤNG CHUẨN CHIÊU 3)
                Vector3 toPlayer = (playerPos - destPos);
                toPlayer.y = 0f;
                if (toPlayer.sqrMagnitude > 0.01f)
                {
                    Quaternion faceRot = Quaternion.LookRotation(toPlayer.normalized);
                    if (Mathf.Abs(teleportSlashFacingOffset) > 0.01f)
                    {
                        faceRot *= Quaternion.Euler(0f, teleportSlashFacingOffset, 0f);
                    }
                    transform.rotation = faceRot;
                }
            }

            // Spawn VFX tái hiện tại vị trí mới và hiện hình
            if (burstVfx != null)
            {
                Instantiate(burstVfx, transform.position + Vector3.up * 1.0f, Quaternion.identity);
            }

            SetModelVisible(true);
            SetSwordTrailActive(true);

            // Bám sát hướng mặt về phía Player trong lúc giơ kiếm chuẩn bị dậm chém xuống (0.85s -> 1.50s)
            float slashTimer = 0f;
            const float slashDownDelay = 0.65f;
            float slashSfxTrigger = Mathf.Max(0f, slashDownDelay - teleportSlashSfxLeadTime);
            bool teleportSlashSfxPlayed = false;
            while (slashTimer < slashDownDelay)
            {
                slashTimer += Time.deltaTime;
                if (!teleportSlashSfxPlayed && slashTimer >= slashSfxTrigger)
                {
                    teleportSlashSfxPlayed = true;
                    Vector3 slamSfxPos = transform.position + transform.forward * Mathf.Max(0.5f, teleportSlamOffset);
                    PlayTrackedBossSfx(teleportSlashSfx, slamSfxPos, am => am.PlayDarknessIgnisSkill4End(slamSfxPos, teleportSlashSfx), ref activeSkillAudioSource, stopPreviousSlot: true);
                }
                Transform p = GetPlayerTarget();
                if (p != null)
                {
                    SmoothFaceTargetWithOffset(p, 500f, teleportSlashFacingOffset);
                }
                yield return null;
            }
            if (!teleportSlashSfxPlayed)
            {
                Vector3 slamSfxPos = transform.position + transform.forward * Mathf.Max(0.5f, teleportSlamOffset);
                PlayTrackedBossSfx(teleportSlashSfx, slamSfxPos, am => am.PlayDarknessIgnisSkill4End(slamSfxPos, teleportSlashSfx), ref activeSkillAudioSource, stopPreviousSlot: true);
            }

            // Phase 4: KHOẢNH KHẮC CẮM KIẾM CHẠM ĐẤT (t = 1.50s)
            // Khóa thẳng mặt tuyệt đối 100% vào Player ngay trước khi kích nổ chấn động
            Transform strikeTarget = GetPlayerTarget();
            if (strikeTarget != null)
            {
                Vector3 toStrike = (strikeTarget.position - transform.position);
                toStrike.y = 0f;
                if (toStrike.sqrMagnitude > 0.01f)
                {
                    Quaternion strikeRot = Quaternion.LookRotation(toStrike.normalized);
                    if (Mathf.Abs(teleportSlashFacingOffset) > 0.01f)
                    {
                        strikeRot *= Quaternion.Euler(0f, teleportSlashFacingOffset, 0f);
                    }
                    transform.rotation = strikeRot;
                }
            }

            // Điểm nổ dậm kiếm nằm ngay trước mặt Boss
            Vector3 slamPoint = transform.position + transform.forward * Mathf.Max(0.5f, teleportSlamOffset) + Vector3.up * jumpImpactHeightOffset;
            GameObject impactVfx = (teleportImpactVfxPrefab != null) ? teleportImpactVfxPrefab : jumpImpactVfxPrefab;
            if (impactVfx != null)
            {
                Instantiate(impactVfx, slamPoint, Quaternion.identity);
            }

            // Gây sát thương AoE dậm đất
            DealAreaDamage(slamPoint, teleportSlashRadius, teleportSlashDamage, teleportSlashKnockback);

            // Tắt vệt kiếm & bật lại CharacterController
            SetSwordTrailActive(false);
            if (characterController != null)
            {
                characterController.enabled = true;
                characterController.Move(Vector3.down * 0.15f);
            }

            // Phase 5: Hồi phục & Thu kiếm về thế thủ (1.50s -> 2.43s)
            float recoveryWait = Mathf.Max(0.1f, teleportRecoveryDuration);
            yield return new WaitForSeconds(recoveryWait);
            yield return StartCoroutine(WaitOutAnimatorState("TeleportSlashDI", 0.45f));
        }
        finally
        {
            SetModelVisible(true);
            SetSwordTrailActive(false);
            if (characterController != null) characterController.enabled = true;
            FinishAttack();
        }
    }

    // ==========================================
    // KỸ NĂNG 5: ATTACK SLASH DI (CHÉM NGANG CẬN CHIẾN TẠO VỆT KIẾM - PHÍM 5)
    // ==========================================
    private IEnumerator AttackSlashRoutine()
    {
        isAttacking = true;
        desiredMoveInput = Vector2.zero;
        StopTrackedSource(ref activeWalkAudioSource);

        // Lưu thời gian tồn tại gốc của trail để khôi phục sau chiêu
        float prevTrailDuration = (weaponTrail != null) ? weaponTrail.TrailDuration : 0.18f;
        if (weaponTrail != null)
        {
            weaponTrail.TrailDuration = attackSlashTrailDuration;
        }

        // 1. NGAY LẬP TỨC XOAY THẲNG MẶT VỀ PHÍA PLAYER (ÁP DỤNG CHUẨN CHIÊU 3)
        Transform target = GetPlayerTarget();
        if (target != null)
        {
            Vector3 toTarget = (target.position - transform.position);
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude > 0.01f)
            {
                Quaternion faceRot = Quaternion.LookRotation(toTarget);
                if (Mathf.Abs(attackSlashFacingOffset) > 0.01f)
                {
                    faceRot *= Quaternion.Euler(0f, attackSlashFacingOffset, 0f);
                }
                transform.rotation = faceRot;
            }
        }

        if (anim != null)
        {
            anim.ResetTrigger(AttackSlashHash);
            anim.SetTrigger(AttackSlashHash);
        }

        yield return StartCoroutine(WaitForAnimatorStateEntry("AttackSlashDI", 1.667f, 0.25f));

        // Vừa xoay mặt bám theo Player (180 deg/s chuẩn Chiêu 3) vừa bước lướt tới trước theo đồng hồ thật của clip AttackSlashDI
        float clipElapsed = 0f;
        bool enteredAttackSlash = TryGetDarknessIgnisClipElapsedSeconds("AttackSlashDI", 1.667f, out float initialAttackElapsed);
        if (enteredAttackSlash) clipElapsed = initialAttackElapsed;

        float remainingDelay = Mathf.Max(0.05f, attackSlashDelay);
        float nominalMoveWindow = Mathf.Max(0.05f, remainingDelay - clipElapsed);
        float lungeSpeed = attackSlashLungeDistance / nominalMoveWindow;
        float skill5SfxTrigger = Mathf.Max(0f, remainingDelay - attackSlashSfxLeadTime);
        bool skill5SfxPlayed = false;
        float safetyTimer = 0f;

        while (clipElapsed < remainingDelay && safetyTimer < remainingDelay + 1.5f)
        {
            float dt = Time.deltaTime;
            safetyTimer += dt;
            if (!AdvanceAnimatorClipClock("AttackSlashDI", 1.667f, dt, ref enteredAttackSlash, ref clipElapsed))
            {
                break;
            }

            if (!skill5SfxPlayed && clipElapsed >= skill5SfxTrigger)
            {
                skill5SfxPlayed = true;
                Vector3 slashPos = transform.position + transform.forward * 1.4f + Vector3.up * 1.0f;
                PlayTrackedBossSfx(attackSlashSfx, slashPos, am => am.PlayDarknessIgnisSkill5(slashPos, attackSlashSfx), ref activeSkillAudioSource, stopPreviousSlot: true);
            }

            Transform p = GetPlayerTarget();
            if (p != null) SmoothFaceTargetWithOffset(p, 180f, attackSlashFacingOffset);

            // Di chuyển lướt thẳng trực diện về phía Player
            Vector3 lungeDir = (p != null) ? (p.position - transform.position) : transform.forward;
            lungeDir.y = 0f;
            if (lungeDir.sqrMagnitude > 0.01f) lungeDir.Normalize();
            else lungeDir = transform.forward;

            Vector3 moveVelocity = lungeDir * lungeSpeed;
            moveVelocity.y = groundedGravity;
            if (characterController != null && characterController.enabled)
            {
                characterController.Move(moveVelocity * dt);
            }
            else
            {
                transform.position = GetGroundPosition(transform.position + moveVelocity * dt);
            }

            yield return null;
        }

        if (!skill5SfxPlayed)
        {
            Vector3 slashPos = transform.position + transform.forward * 1.4f + Vector3.up * 1.0f;
            PlayTrackedBossSfx(attackSlashSfx, slashPos, am => am.PlayDarknessIgnisSkill5(slashPos, attackSlashSfx), ref activeSkillAudioSource, stopPreviousSlot: true);
        }

        // Khóa hướng chém chuẩn vào Player ngay trước khoảnh khắc vung chém
        Transform strikeTarget = GetPlayerTarget();
        if (strikeTarget != null)
        {
            Vector3 toStrike = (strikeTarget.position - transform.position);
            toStrike.y = 0f;
            if (toStrike.sqrMagnitude > 0.01f)
            {
                Quaternion strikeRot = Quaternion.LookRotation(toStrike);
                if (Mathf.Abs(attackSlashFacingOffset) > 0.01f)
                {
                    strikeRot *= Quaternion.Euler(0f, attackSlashFacingOffset, 0f);
                }
                transform.rotation = strikeRot;
            }
        }

        // 2. KHOẢNH KHẮC VUNG CHÉM NGANG: BẬT VỆT KIẾM TÍM RỰC RỠ TẠO VỆT CHÉM CÁNH CUNG
        SetSwordTrailActive(true);

        // Gây sát thương chém quét cận chiến trực diện
        DealAttackSlashDamage();

        // Duy trì vẽ vệt kiếm qua hết đường vung ngang (khoảng 0.40s)
        float activeSwingDuration = 0.40f;
        yield return new WaitForSeconds(activeSwingDuration);

        // Tắt phát vệt mới (vệt kiếm tím đã sinh ra trên không gian sẽ tiếp tục lưu lại và tan biến tự nhiên theo attackSlashTrailDuration)
        SetSwordTrailActive(false);

        // 3. CHỜ HỒI PHỤC KẾT THÚC HOẠT ẢNH
        float remainingDuration = Mathf.Max(0.05f, attackSlashTotalDuration - attackSlashDelay - activeSwingDuration);
        yield return new WaitForSeconds(remainingDuration);
        yield return StartCoroutine(WaitOutAnimatorState("AttackSlashDI", 0.45f));

        if (weaponTrail != null)
        {
            weaponTrail.TrailDuration = prevTrailDuration;
        }

        // Khôi phục hướng mặt tự nhiên về phía Player khi kết thúc đòn chém
        Transform endTarget = GetPlayerTarget();
        if (endTarget != null)
        {
            Vector3 toEnd = endTarget.position - transform.position;
            toEnd.y = 0f;
            if (toEnd.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.LookRotation(toEnd);
            }
        }

        FinishAttack();
    }

    private void DealAttackSlashDamage()
    {
        Transform target = GetPlayerTarget();
        if (target == null) return;

        Vector3 toPlayer = target.position - transform.position;
        toPlayer.y = 0f;
        float dist = toPlayer.magnitude;

        if (dist <= attackSlashReach)
        {
            var targetHealth = target.GetComponent<Health>();
            if (targetHealth == null) targetHealth = target.GetComponentInParent<Health>();
            if (targetHealth != null && !targetHealth.IsDead)
            {
                Vector3 hitPoint = target.position + Vector3.up * 1.0f;
                Vector3 hitDirection = (target.position - transform.position).normalized;
                targetHealth.TakeDamage(attackSlashDamage, hitPoint, hitDirection, attackSlashKnockback, transform);

                // Hiệu ứng va chạm chém trúng Player
                GameObject impactVfx = (attackSlashImpactVfxPrefab != null) ? attackSlashImpactVfxPrefab : horizontalSlashImpactVfxPrefab;
                if (impactVfx != null)
                {
                    Instantiate(impactVfx, hitPoint, Quaternion.LookRotation(hitDirection));
                }

                Debug.Log($"<color=purple>[Darkness Ignis Damage]</color> Nhát chém ngang AttackSlash trúng Player gây {attackSlashDamage} sát thương!");
            }
        }
    }

    /// <summary>
    /// Bật/tắt hiển thị toàn bộ model của Boss (dùng khi dịch chuyển ẩn hiện)
    /// </summary>
    public void SetModelVisible(bool visible)
    {
        if (allRenderers == null || allRenderers.Length == 0)
        {
            allRenderers = GetComponentsInChildren<Renderer>(true);
        }

        if (allRenderers != null)
        {
            foreach (var r in allRenderers)
            {
                if (r == null) continue;
                if (r is ParticleSystemRenderer || r is TrailRenderer) continue;
                r.enabled = visible;
            }
        }
    }

    private void FinishAttack()
    {
        StopTrackedSource(ref activeSkillAudioSource);
        isAttacking = false;
        currentAttackRoutine = null;
        if (anim != null) anim.speed = 1.0f;
        float minPacing = Mathf.Max(0f, Mathf.Min(attackPacingMinInterval, attackPacingInterval));
        float maxPacing = Mathf.Max(minPacing, attackPacingInterval);
        currentAttackPacingDuration = Random.Range(minPacing, maxPacing);
        nextAttackAllowedTime = Time.time + currentAttackPacingDuration;
    }

    /// <summary>
    /// Gây sát thương nhát chém quét trước mặt (Chiêu 3: ComboAttackDI).
    /// Kiểm tra chặt chẽ cả cự ly tầm với (reach) và góc quét hình nón (maxAngle).
    /// Nếu Boss không thực sự chém trúng Player (Player đứng ngoài góc hoặc đứng xa) thì TUYỆT ĐỐI KHÔNG gây sát thương.
    /// </summary>
    private void DealSlashDamage(float reach, float maxAngle, float dmg, float knock)
    {
        Vector3 searchCenter = transform.position + transform.forward * (reach * 0.5f) + Vector3.up * 1.0f;
        Collider[] hits = Physics.OverlapSphere(searchCenter, reach);
        HashSet<Transform> hitRoots = new HashSet<Transform>();

        foreach (var hit in hits)
        {
            if (hit == null || hit.transform.root == transform) continue;
            Transform root = hit.transform.root;
            if (hitRoots.Contains(root)) continue;

            bool isPlayer = hit.CompareTag("Player") ||
                            (root != null && root.CompareTag("Player")) ||
                            hit.GetComponentInParent<PlayerController>() != null ||
                            (LayerMask.NameToLayer("Player") != -1 && (hit.gameObject.layer == LayerMask.NameToLayer("Player") || (root != null && root.gameObject.layer == LayerMask.NameToLayer("Player"))));

            if (isPlayer)
            {
                Vector3 toPlayer = hit.transform.position - transform.position;
                toPlayer.y = 0f;
                float dist = toPlayer.magnitude;

                // 1. Kiểm tra cự ly: Player phải nằm trong tầm với của kiếm
                if (dist > reach) continue;

                // 2. Kiểm tra góc: Player phải nằm trong góc quét trước mặt của Boss
                float angle = Vector3.Angle(transform.forward, toPlayer);
                if (angle > maxAngle) continue;

                hitRoots.Add(root);
                Health h = hit.GetComponentInParent<Health>();
                if (h == null && root != null) h = root.GetComponentInChildren<Health>();

                if (h != null)
                {
                    Vector3 knockDir = toPlayer.sqrMagnitude > 0.001f ? toPlayer.normalized : transform.forward;
                    h.TakeDamage(dmg, hit.ClosestPoint(searchCenter), knockDir, knock, transform);
                    Debug.Log($"<color=purple>[Darkness Ignis Damage]</color> Nhát chém trúng Player gây {dmg} sát thương (cự ly: {dist:F1}m, góc: {angle:F1}°)");
                }
            }
        }
    }

    /// <summary>
    /// Gây sát thương dậm đất AoE (Chiêu 2: JumpAttackDI).
    /// Chỉ gây sát thương khi Player thực sự đứng trong bán kính nổ của điểm dậm kiếm slamPoint.
    /// </summary>
    private void DealSlamDamage(Vector3 slamPoint, float radius, float dmg, float knock)
    {
        Collider[] hits = Physics.OverlapSphere(slamPoint, radius);
        HashSet<Transform> hitRoots = new HashSet<Transform>();

        foreach (var hit in hits)
        {
            if (hit == null || hit.transform.root == transform) continue;
            Transform root = hit.transform.root;
            if (hitRoots.Contains(root)) continue;

            bool isPlayer = hit.CompareTag("Player") ||
                            (root != null && root.CompareTag("Player")) ||
                            hit.GetComponentInParent<PlayerController>() != null ||
                            (LayerMask.NameToLayer("Player") != -1 && (hit.gameObject.layer == LayerMask.NameToLayer("Player") || (root != null && root.gameObject.layer == LayerMask.NameToLayer("Player"))));

            if (isPlayer)
            {
                Vector3 toPlayer = hit.transform.position - slamPoint;
                toPlayer.y = 0f;
                float dist = toPlayer.magnitude;

                // Chỉ gây sát thương nếu Player thực sự nằm trong bán kính nổ thực tế của vụ dậm đất
                if (dist > radius) continue;

                hitRoots.Add(root);
                Health h = hit.GetComponentInParent<Health>();
                if (h == null && root != null) h = root.GetComponentInChildren<Health>();

                if (h != null)
                {
                    Vector3 knockDir = toPlayer.sqrMagnitude > 0.001f ? toPlayer.normalized : transform.forward;
                    h.TakeDamage(dmg, hit.ClosestPoint(slamPoint), knockDir, knock, transform);
                    Debug.Log($"<color=purple>[Darkness Ignis Damage]</color> Dậm đất trúng Player gây {dmg} sát thương (cự ly tới tâm nổ: {dist:F1}m)");
                }
            }
        }
    }

    private void DealAreaDamage(Vector3 center, float radius, float dmg, float knock)
    {
        Collider[] hits = Physics.OverlapSphere(center, radius);
        HashSet<Transform> hitRoots = new HashSet<Transform>();

        foreach (var hit in hits)
        {
            if (hit == null || hit.transform.root == transform) continue;
            Transform root = hit.transform.root;
            if (hitRoots.Contains(root)) continue;

            bool isPlayer = hit.CompareTag("Player") ||
                            (root != null && root.CompareTag("Player")) ||
                            hit.GetComponentInParent<PlayerController>() != null ||
                            (LayerMask.NameToLayer("Player") != -1 && (hit.gameObject.layer == LayerMask.NameToLayer("Player") || (root != null && root.gameObject.layer == LayerMask.NameToLayer("Player"))));

            if (isPlayer)
            {
                hitRoots.Add(root);
                Health h = hit.GetComponentInParent<Health>();
                if (h == null && root != null) h = root.GetComponentInChildren<Health>();

                if (h != null)
                {
                    Vector3 knockDir = (hit.transform.position - transform.position);
                    knockDir.y = 0f;
                    if (knockDir.sqrMagnitude < 0.001f) knockDir = transform.forward;
                    knockDir.Normalize();

                    h.TakeDamage(dmg, hit.ClosestPoint(center), knockDir, knock, transform);
                    Debug.Log($"<color=purple>[Darkness Ignis Damage]</color> Trúng đòn gây {dmg} sát thương!");
                }
            }
        }
    }

    // ==========================================
    // POISE & WEAKEN (SỨC BỀN & CHOÁNG)
    // ==========================================
    public void TakePoiseDamage(float poiseDamage)
    {
        if (isDead || poiseDamage <= 0f) return;

        currentPoise = Mathf.Max(0f, currentPoise - poiseDamage);
        onPoiseChanged?.Invoke(currentPoise, maxPoise);
        onStaminaChanged?.Invoke(currentPoise, maxPoise);

        if (currentPoise <= 0.01f && !isWeakened)
        {
            if (weakenRoutine != null) StopCoroutine(weakenRoutine);
            weakenRoutine = StartCoroutine(WeakenRoutine());
        }
    }

    public void TakeStaminaDamage(float amount) => TakePoiseDamage(amount);
    public void DeductPoise(float amount) => TakePoiseDamage(amount);
    public void DeductStamina(float amount) => TakePoiseDamage(amount);

    private IEnumerator WeakenRoutine()
    {
        isWeakened = true;
        isAttacking = false;
        StopAllBossAudio();
        SetSwordTrailActive(false);
        SetModelVisible(true);
        if (currentAttackRoutine != null)
        {
            StopCoroutine(currentAttackRoutine);
            currentAttackRoutine = null;
        }

        // Poise 1/3: Tiếng kim loại vỡ ngay khi cạn thanh Poise
        PlayTrackedBossSfx(poiseBreakSfx, transform.position, am => am.PlayDarknessIgnisPoiseBreak(transform.position, poiseBreakSfx), ref activeSkillAudioSource);

        // Khôi phục tốc độ Animator và đặt Boss chạm đất an toàn nếu đang bay/dịch chuyển giữa chiêu
        if (anim != null) anim.speed = 1.0f;
        Vector3 initialGroundPos = GetGroundPosition(transform.position);
        if (characterController != null)
        {
            characterController.enabled = false;
            transform.position = new Vector3(transform.position.x, initialGroundPos.y, transform.position.z);
            if (!isDead) characterController.enabled = true;
        }
        else
        {
            transform.position = new Vector3(transform.position.x, initialGroundPos.y, transform.position.z);
        }

        int frontHash = Animator.StringToHash("WeakenFrontDI");
        int backHash = Animator.StringToHash("WeakenBackDI");

        if (anim != null)
        {
            anim.ResetTrigger(WeakenHash);
            anim.SetTrigger(WeakenHash);
            anim.SetFloat(SpeedHash, 0f);
            anim.SetInteger(MoveTypeHash, 0);
        }

        Debug.Log("<color=yellow><b>[Darkness Ignis] POISE VỀ 0! VỠ THẾ (STAGGER)! Đang quỳ xuống (WeakenFrontDI) rồi đứng dậy (WeakenBackDI) tự động...</b></color>");

        // Khóa hoàn toàn di chuyển và trượt chân trong thời gian suy yếu
        desiredMoveInput = Vector2.zero;
        currentSmoothMoveInput = Vector2.zero;
        currentSmoothSpeed = 0f;

        Quaternion preWeakenRot = transform.rotation;
        Quaternion targetFrontRot = preWeakenRot * Quaternion.Euler(0f, weakenFrontFacingOffset, 0f);
        Transform initialTarget = GetPlayerTarget();
        if (alwaysFacePlayer && initialTarget != null)
        {
            Vector3 toInit = initialTarget.position - transform.position;
            toInit.y = 0f;
            if (toInit.sqrMagnitude > 0.01f)
            {
                targetFrontRot = Quaternion.LookRotation(toInit.normalized) * Quaternion.Euler(0f, weakenFrontFacingOffset, 0f);
            }
        }

        bool kneelSfxPlayed = false;
        bool standUpVoicePlayed = false;

        if (anim != null)
        {
            // 1. Chờ Animator bắt đầu vào state WeakenFrontDI (tối đa 0.6s)
            float enterTimeout = 0.6f;
            while (enterTimeout > 0f && !isDead)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, targetFrontRot, facePlayerSpeed * 2.0f * Time.deltaTime);

                AnimatorStateInfo info = anim.GetCurrentAnimatorStateInfo(0);
                if (info.shortNameHash == frontHash || info.IsName("WeakenFrontDI"))
                {
                    break;
                }
                enterTimeout -= Time.deltaTime;
                Vector3 gPos = GetGroundPosition(transform.position);
                transform.position = new Vector3(transform.position.x, gPos.y, transform.position.z);
                yield return null;
            }

            // Xóa ngay trigger Weaken để AnyState không bao giờ bị kích hoạt lặp
            anim.ResetTrigger(WeakenHash);

            // 2. Chờ Animator hoàn tất WeakenFrontDI và CHUYỂN SANG WeakenBackDI (tối đa 6.0s)
            float frontTimeout = 6.0f;
            float frontElapsed = 0f;
            while (frontTimeout > 0f && !isDead)
            {
                Vector3 gPos = GetGroundPosition(transform.position);
                transform.position = new Vector3(transform.position.x, gPos.y, transform.position.z);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, targetFrontRot, facePlayerSpeed * 2.0f * Time.deltaTime);

                frontElapsed += Time.deltaTime;
                float frontClock = TryGetDarknessIgnisClipElapsedSeconds("WeakenFrontDI", 4.267f, out float frontAnimElapsed) ? frontAnimElapsed : frontElapsed;
                // Poise 2/3: Tiếng khi quỳ xuống trong pha WeakenFrontDI
                if (!kneelSfxPlayed && frontClock >= weakenKneelSfxDelay)
                {
                    kneelSfxPlayed = true;
                    PlayTrackedBossSfx(weakenKneelSfx, transform.position, am => am.PlayDarknessIgnisWeakenKneel(transform.position, weakenKneelSfx), ref activeSkillAudioSource);
                }

                AnimatorStateInfo info = anim.GetCurrentAnimatorStateInfo(0);
                if (info.shortNameHash == backHash || info.IsName("WeakenBackDI"))
                {
                    break;
                }

                frontTimeout -= Time.deltaTime;
                yield return null;
            }

            // 3. Khi đã ở trong WeakenBackDI, chờ cho đến khi động tác đứng dậy hoàn tất (tối đa 6.0s)
            float backTimeout = 6.0f;
            float backElapsed = 0f;
            float minStandUpTime = 0.3f;
            Quaternion fallbackBackRot = preWeakenRot * Quaternion.Euler(0f, weakenBackFacingOffset, 0f);
            while (backTimeout > 0f && !isDead)
            {
                Vector3 gPos = GetGroundPosition(transform.position);
                transform.position = new Vector3(transform.position.x, gPos.y, transform.position.z);

                minStandUpTime -= Time.deltaTime;
                AnimatorStateInfo info = anim.GetCurrentAnimatorStateInfo(0);

                if (info.shortNameHash == backHash || info.IsName("WeakenBackDI"))
                {
                    backElapsed += Time.deltaTime;
                    float backClock = TryGetDarknessIgnisClipElapsedSeconds("WeakenBackDI", 3.633f, out float backAnimElapsed) ? backAnimElapsed : backElapsed;
                    // Poise 3/3: Câu thoại khi đứng dậy trong pha WeakenBackDI
                    if (!standUpVoicePlayed && backClock >= weakenStandUpVoiceDelay)
                    {
                        standUpVoicePlayed = true;
                        PlayTrackedBossSfx(weakenStandUpVoiceSfx, transform.position, am => am.PlayDarknessIgnisWeakenStandUp(transform.position, weakenStandUpVoiceSfx), ref activeSkillAudioSource);
                    }

                    // Áp dụng góc bù quay mặt sang phải (+weakenBackFacingOffset độ) trong lúc đứng dậy,
                    // rồi trả dần về 0 ở cuối clip (0.85 -> 1.0) để khớp mượt vào IdleDI
                    Transform target = GetPlayerTarget();
                    if (alwaysFacePlayer && target != null)
                    {
                        float offsetBlend = Mathf.InverseLerp(0.85f, 1.0f, info.normalizedTime);
                        float activeOffset = Mathf.Lerp(weakenBackFacingOffset, 0f, offsetBlend);
                        SmoothFaceTargetWithOffset(target, facePlayerSpeed * 1.25f, activeOffset);
                    }
                    else if (Mathf.Abs(weakenBackFacingOffset) > 0.01f)
                    {
                        transform.rotation = Quaternion.RotateTowards(transform.rotation, fallbackBackRot, facePlayerSpeed * 1.25f * Time.deltaTime);
                    }

                    if (info.normalizedTime >= 1.0f)
                    {
                        break;
                    }
                }
                else if (minStandUpTime <= 0f)
                {
                    break;
                }

                backTimeout -= Time.deltaTime;
                yield return null;
            }
        }
        else
        {
            // Dự phòng khi không có Animator
            float totalDuration = weakenFrontDuration + weakenBackDuration;
            float timer = 0f;
            while (timer < totalDuration && !isDead)
            {
                timer += Time.deltaTime;
                if (!kneelSfxPlayed && timer >= weakenKneelSfxDelay)
                {
                    kneelSfxPlayed = true;
                    PlayTrackedBossSfx(weakenKneelSfx, transform.position, am => am.PlayDarknessIgnisWeakenKneel(transform.position, weakenKneelSfx), ref activeSkillAudioSource);
                }
                if (!standUpVoicePlayed && timer >= weakenFrontDuration + weakenStandUpVoiceDelay)
                {
                    standUpVoicePlayed = true;
                    PlayTrackedBossSfx(weakenStandUpVoiceSfx, transform.position, am => am.PlayDarknessIgnisWeakenStandUp(transform.position, weakenStandUpVoiceSfx), ref activeSkillAudioSource);
                }
                Vector3 gPos = GetGroundPosition(transform.position);
                transform.position = new Vector3(transform.position.x, gPos.y, transform.position.z);
                yield return null;
            }
        }

        currentPoise = maxPoise;
        isWeakened = false;
        onPoiseChanged?.Invoke(currentPoise, maxPoise);
        onStaminaChanged?.Invoke(currentPoise, maxPoise);
        weakenRoutine = null;
        Debug.Log("<color=green>[Darkness Ignis] Đã hoàn tất Weaken và đứng dậy! Hồi đầy Poise (" + maxPoise + "/" + maxPoise + "), sẵn sàng tiếp tục chiến đấu ngay lập tức.</color>");
    }

    // ==========================================
    // SÁT THƯƠNG & CHỚP TRẮNG
    // ==========================================
    private void HandleOnHealthChanged(float cur, float max)
    {
        onHealthChanged?.Invoke(cur, max);
    }

    private void HandleOnTakeDamage(Vector3 hitPoint, Vector3 hitDirection, float knockback)
    {
        if (isDead) return;

        // Tính sát thương Poise theo lực đòn đánh của Player (chuẩn combat Souls-like như Red Ignis)
        // - Heavy / Counter (knockback >= 1.8f): Counter Attack (2.0f), Phép nổ Q AoeSpell (2.5f) -> 100 Poise
        // - Medium-Heavy (knockback >= 1.0f): Charge Hit 2 (1.2f), Sóng kiếm E (1.0f) -> 70 Poise
        // - Medium (knockback > 0f): Attack 3 (0.8f), Charge Hit 1 (0.6f) -> 50 Poise
        // - Light (knockback == 0f): Attack 1 & Attack 2 -> 35 Poise
        float poiseDmg = 35f;
        if (knockback >= 1.8f) poiseDmg = 100f;
        else if (knockback >= 1.0f) poiseDmg = 70f;
        else if (knockback > 0f) poiseDmg = 50f;

        TakePoiseDamage(poiseDmg);
        TriggerHitFlash();
    }

    private void TriggerHitFlash()
    {
        if (allRenderers == null || allRenderers.Length == 0) CacheRenderers();
        if (allRenderers == null || allRenderers.Length == 0) return;
        if (flashCoroutine != null) StopCoroutine(flashCoroutine);
        flashCoroutine = StartCoroutine(HitFlashRoutine());
    }

    private IEnumerator HitFlashRoutine()
    {
        BossHitFlashHelper.ApplyFlash(allRenderers, hitFlashColor, hitFlashEmissionIntensity);

        yield return new WaitForSeconds(hitFlashDuration);

        BossHitFlashHelper.ResetFlash(allRenderers);
        flashCoroutine = null;
    }

    // ==========================================
    // CHẾT (DIE)
    // ==========================================
    public void Die()
    {
        if (isDead) return;
        isDead = true;
        isAttacking = false;
        isWeakened = false;
        isOpeningSequence = false;
        isCinematicStandby = false;
        StopAllBossAudio();
        if (openingSequenceCoroutine != null)
        {
            StopCoroutine(openingSequenceCoroutine);
            openingSequenceCoroutine = null;
        }
        if (flashCoroutine != null)
        {
            StopCoroutine(flashCoroutine);
            flashCoroutine = null;
        }
        BossHitFlashHelper.ResetFlash(allRenderers);
        SetModelVisible(true);
        SetSwordTrailActive(false);
        if (weaponTrail != null) weaponTrail.ClearTrail();
        if (weaponFlame != null) weaponFlame.Extinguish(false);
        if (anim != null) anim.speed = 1.0f;

        if (currentAttackRoutine != null) StopCoroutine(currentAttackRoutine);
        if (weakenRoutine != null)
        {
            StopCoroutine(weakenRoutine);
            weakenRoutine = null;
        }

        if (anim != null) anim.SetTrigger(DeadHash);

        PlayTrackedBossSfx(deathSfx, transform.position, am => am.PlayDarknessIgnisDead(transform.position, deathSfx), ref activeSkillAudioSource);

        if (characterController != null) characterController.enabled = false;
        Collider col = GetComponent<Collider>();
        if (col != null) col.enabled = false;

        OnBossDefeated?.Invoke();
        BossEncounterEvents.RaiseBossDefeated(this);

        int currentFloor = GameManager.HasInstance ? GameManager.Instance.CurrentFloor : 1;
        int expToReward = InfiniteLabyrinth.Progression.DungeonDifficultyScaler.GetBossExpReward(currentFloor);
        if (InfiniteLabyrinth.Progression.PlayerProgression.HasInstance)
        {
            InfiniteLabyrinth.Progression.PlayerProgression.Instance.GainExp(expToReward);
            Debug.Log($"<color=gold>[DarknessIgnis Defeated]</color> 🏆 Người chơi nhận +{expToReward} EXP khi hạ gục Darkness Ignis (Tầng {currentFloor})!");
        }
    }

    public void Revive()
    {
        StopAllBossAudio();
        isDead = false;
        isAttacking = false;
        isWeakened = false;
        if (flashCoroutine != null)
        {
            StopCoroutine(flashCoroutine);
            flashCoroutine = null;
        }
        BossHitFlashHelper.ResetFlash(allRenderers);
        SetModelVisible(true);

        if (currentAttackRoutine != null)
        {
            StopCoroutine(currentAttackRoutine);
            currentAttackRoutine = null;
        }
        if (weakenRoutine != null)
        {
            StopCoroutine(weakenRoutine);
            weakenRoutine = null;
        }

        SetSwordTrailActive(false);
        if (weaponTrail != null) weaponTrail.ClearTrail();
        if (weaponFlame != null) weaponFlame.Ignite();

        if (characterController != null) characterController.enabled = true;
        Collider col = GetComponent<Collider>();
        if (col != null) col.enabled = true;

        if (anim != null)
        {
            anim.speed = 1.0f;
            anim.ResetTrigger(DeadHash);
            anim.ResetTrigger(WeakenHash);
            anim.ResetTrigger(HorizontalSlashHash);
            anim.ResetTrigger(JumpAttackHash);
            anim.ResetTrigger(ComboAttackHash);
            anim.ResetTrigger(TeleportSlashHash);
            anim.ResetTrigger(AttackSlashHash);
            anim.SetFloat(SpeedHash, 0f);
            anim.SetFloat(WalkSpeedHash, 1f);
            anim.SetInteger(MoveTypeHash, 0);
            anim.Play("IdleDI", 0, 0f);
        }

        clothMotion?.ResetClothPose();

        ApplyBossStats();
        if (health != null) health.Revive(bossMaxHealth);

        ResetAllCooldowns();
        CleanupResidualProjectiles();
    }

    public void ResetAllCooldowns()
    {
        if (skillCooldownTimers == null || skillCooldownTimers.Length != 5)
        {
            skillCooldownTimers = new float[5];
        }
        else
        {
            for (int i = 0; i < skillCooldownTimers.Length; i++)
            {
                skillCooldownTimers[i] = 0f;
            }
        }
        nextAttackAllowedTime = 0f;
        lastUsedSkillIndex = -1;
        for (int i = 0; i < skillUseCounts.Length; i++)
        {
            skillUseCounts[i] = 0;
        }
    }

    public void CleanupResidualProjectiles()
    {
        RedIgnisSlashProjectile[] projectiles = Object.FindObjectsByType<RedIgnisSlashProjectile>(FindObjectsInactive.Include);
        foreach (var p in projectiles)
        {
            if (p != null) Destroy(p.gameObject);
        }
    }

    public bool IsBusy()
    {
        return isAttacking || isWeakened || isDead || isCinematicStandby || isOpeningSequence;
    }

    public bool IsSkillInEffectiveRange(int index, float distToPlayer)
    {
        switch (index)
        {
            case 0: // HorizontalSlash
                return distToPlayer <= horizontalSlashMaxDistance;
            case 1: // JumpAttack (chỉ dùng khi ngoài jumpAttackMinDistance = 10m)
                float maxJump = jumpLeapDistance + jumpStopOffset + 2f;
                return distToPlayer >= jumpAttackMinDistance && distToPlayer <= maxJump;
            case 2: // ComboAttack
                return distToPlayer <= ComboAttackEffectiveRange;
            case 3: // TeleportSlash
                return distToPlayer >= 3.0f && distToPlayer <= 22.0f;
            case 4: // AttackSlash
                return distToPlayer <= AttackSlashMaxDistance;
            default:
                return false;
        }
    }

    private bool CanCastBasic(int index, bool hasTarget, float distToPlayer)
    {
        if (index < 0 || index >= skillCooldownTimers.Length) return false;
        if (Time.time < nextAttackAllowedTime) return false;
        if (index == lastUsedSkillIndex) return false;
        if (index == 1 && hasTarget && distToPlayer < jumpAttackMinDistance) return false;
        return skillCooldownTimers[index] <= 0.01f;
    }

    public bool CanCastAttack(int index)
    {
        Transform p = GetPlayerTarget();
        bool hasTarget = p != null;
        float dist = hasTarget ? Vector3.Distance(transform.position, p.position) : 0f;

        if (!CanCastBasic(index, hasTarget, dist)) return false;

        if (enforceBalancedSkillRotation && (!hasTarget || IsSkillInEffectiveRange(index, dist)))
        {
            int minUseCount = int.MaxValue;
            for (int i = 0; i < skillCooldownTimers.Length; i++)
            {
                if (!CanCastBasic(i, hasTarget, dist)) continue;
                if (hasTarget && !IsSkillInEffectiveRange(i, dist)) continue;
                if (skillUseCounts[i] < minUseCount)
                {
                    minUseCount = skillUseCounts[i];
                }
            }

            int leadLimit = Mathf.Max(1, maxSkillUsageLead);
            if (minUseCount != int.MaxValue && skillUseCounts[index] >= minUseCount + leadLimit)
            {
                return false;
            }
        }

        return true;
    }

    public float GetCooldownNormalized(int index)
    {
        if (index < 0 || index >= skillCooldownTimers.Length) return 0f;
        if (index == lastUsedSkillIndex) return 1.0f;
        if (skillCooldownMax[index] <= 0f) return 0f;
        float skillCdNorm = Mathf.Clamp01(skillCooldownTimers[index] / skillCooldownMax[index]);
        float pacingRemaining = Mathf.Max(0f, nextAttackAllowedTime - Time.time);
        float pacingDenom = (currentAttackPacingDuration > 0f) ? currentAttackPacingDuration : attackPacingInterval;
        float pacingNorm = (pacingDenom > 0f) ? Mathf.Clamp01(pacingRemaining / pacingDenom) : 0f;
        return Mathf.Max(skillCdNorm, pacingNorm);
    }

    public Transform GetPlayerTarget()
    {
        if (playerTarget == null && autoFindPlayer)
        {
            FindPlayerTarget();
        }
        return playerTarget;
    }

    private void FindPlayerTarget()
    {
        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj != null)
        {
            playerTarget = playerObj.transform;
            return;
        }

        var playerCc = Object.FindAnyObjectByType<CharacterController>();
        if (playerCc != null && playerCc.transform != transform)
        {
            playerTarget = playerCc.transform;
            return;
        }

        GameObject byName = GameObject.Find("Player");
        if (byName != null)
        {
            playerTarget = byName.transform;
        }
    }

    public void SmoothFaceTarget(Transform target, float rotSpeed)
    {
        Vector3 dir = (target.position - transform.position);
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.01f)
        {
            Quaternion targetRot = Quaternion.LookRotation(dir);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, rotSpeed * Time.deltaTime);
        }
    }

    private void SmoothFaceTargetWithOffset(Transform target, float rotSpeed, float offsetDeg = 0f)
    {
        Vector3 dir = (target.position - transform.position);
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.01f)
        {
            Quaternion targetRot = Quaternion.LookRotation(dir);
            if (Mathf.Abs(offsetDeg) > 0.01f)
            {
                targetRot *= Quaternion.Euler(0f, offsetDeg, 0f);
            }
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, rotSpeed * Time.deltaTime);
        }
    }

    private Vector3 GetGroundPosition(Vector3 pos)
    {
        Transform pTarget = GetPlayerTarget();
        RaycastHit[] hits = Physics.RaycastAll(pos + Vector3.up * 3.5f, Vector3.down, 12f, ~0, QueryTriggerInteraction.Ignore);
        float bestFloorY = pos.y;
        float minDiff = float.MaxValue;
        bool found = false;

        foreach (var hit in hits)
        {
            if (hit.transform.root == transform.root) continue;
            if (pTarget != null && hit.transform.root == pTarget.root) continue;
            if (hit.collider.isTrigger) continue;

            if (hit.normal.y > 0.45f)
            {
                float diff = Mathf.Abs(hit.point.y - pos.y);
                if (diff < minDiff)
                {
                    minDiff = diff;
                    bestFloorY = hit.point.y;
                    found = true;
                }
            }
        }

        if (found)
        {
            return new Vector3(pos.x, bestFloorY, pos.z);
        }

        return pos;
    }

    // ==========================================
    // GIZMOS HIỂN THỊ PHẠM VI SKILL (SCENE VIEW)
    // ==========================================
    public static void DrawGroundCircle(Vector3 center, float radius, int segments = 48)
    {
        if (radius <= 0.01f || segments < 3) return;
        float step = (Mathf.PI * 2f) / segments;
        Vector3 prev = center + new Vector3(radius, 0f, 0f);
        for (int i = 1; i <= segments; i++)
        {
            float angle = i * step;
            Vector3 next = center + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
            Gizmos.DrawLine(prev, next);
            prev = next;
        }
    }

    private void DrawFlyingSlashGizmo(Vector3 baseSpawnPos, Vector3 fireDir, float heightOffset, float maxRange, float widthSpan, Color color)
    {
        Vector3 spawnPos = baseSpawnPos + Vector3.up * heightOffset;
        Vector3 endPos = spawnPos + fireDir * maxRange;

        Gizmos.color = color;
        Gizmos.DrawWireSphere(spawnPos, 0.18f);
        Gizmos.DrawLine(spawnPos, endPos);
        Gizmos.DrawWireSphere(endPos, 0.35f);

        if (widthSpan > 0.01f)
        {
            Vector3 right = Vector3.Cross(Vector3.up, fireDir).normalized * (widthSpan * 0.5f);
            Gizmos.DrawLine(spawnPos - right, spawnPos + right);
            Gizmos.DrawLine(endPos - right, endPos + right);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 start = transform.position;
        Vector3 groundCenter = start + Vector3.up * 0.08f;

        Transform target = playerTarget;
        if (target == null && autoFindPlayer)
        {
            GameObject pObj = GameObject.FindWithTag("Player");
            if (pObj != null) target = pObj.transform;
        }

        if (target != null)
        {
            Gizmos.color = new Color(0.7f, 0.2f, 1f, 0.9f);
            Gizmos.DrawLine(start + Vector3.up * 1.5f, target.position + Vector3.up * 1.0f);
            Gizmos.DrawWireSphere(target.position + Vector3.up * 1.0f, 0.45f);
        }

        // 1. Kỹ năng 1: Sóng kiếm ngang (Tím sáng)
        Vector3 baseSpawnPos = (slashSpawnPoint != null)
            ? slashSpawnPoint.position
            : start + transform.forward * 1.4f + Vector3.up * 1.5f;

        Vector3 fireDir = transform.forward;
        if (target != null)
        {
            Vector3 toTarget = target.position - baseSpawnPos;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude > 0.05f) fireDir = toTarget.normalized;
        }

        DrawFlyingSlashGizmo(baseSpawnPos, fireDir, horizontalSlashHeightOffset, Mathf.Max(0f, horizontalSlashMaxDistance), 2.5f, new Color(0.6f, 0.2f, 0.9f, 0.9f));

        // 2. Kỹ năng 2: JumpAttack (Vòng cự ly tối thiểu 10m, Đường nhảy Vàng & Vòng nổ AoE Tím/Đỏ)
        float maxLeap = Mathf.Max(0f, jumpLeapDistance);
        float stopOffset = Mathf.Max(0.5f, jumpStopOffset);

        Gizmos.color = new Color(1f, 0.75f, 0.1f, 0.65f);
        DrawGroundCircle(groundCenter, jumpAttackMinDistance);

        Gizmos.color = Color.yellow;
        Vector3 jumpLandingMax = start + transform.forward * maxLeap;
        Gizmos.DrawLine(groundCenter, jumpLandingMax + Vector3.up * 0.08f);
        Gizmos.DrawWireSphere(jumpLandingMax, 0.45f);

        Vector3 slamMax = jumpLandingMax + transform.forward * stopOffset + Vector3.up * jumpImpactHeightOffset;
        Gizmos.color = new Color(0.8f, 0.2f, 0.8f, 0.4f);
        Gizmos.DrawWireSphere(slamMax, jumpAttackRadius);
        DrawGroundCircle(new Vector3(slamMax.x, groundCenter.y, slamMax.z), jumpAttackRadius);

        if (target != null)
        {
            Vector3 toTarget = target.position - start;
            toTarget.y = 0f;
            float dist = toTarget.magnitude;
            Vector3 dir = (dist > 0.05f) ? toTarget / dist : transform.forward;
            float leapDist = ComputeJumpDistanceToTarget(dist);
            Vector3 liveLanding = start + dir * leapDist;
            Vector3 liveSlam = liveLanding + dir * stopOffset + Vector3.up * jumpImpactHeightOffset;

            Gizmos.color = new Color(1f, 0.35f, 0.8f, 0.85f);
            Gizmos.DrawLine(start + Vector3.up * 0.15f, liveLanding + Vector3.up * 0.15f);
            Gizmos.DrawWireSphere(liveSlam, jumpAttackRadius);
            DrawGroundCircle(new Vector3(liveSlam.x, groundCenter.y, liveSlam.z), jumpAttackRadius);
        }

        // 3. Kỹ năng 3: ComboAttack 3 nhát (Quãng lướt & Hitbox màu Xanh Tím)
        float lungePerHit = (comboLungeDistance > 0.01f) ? comboLungeDistance : 0.55f;
        int hitCount = (comboHitTimers != null && comboHitTimers.Length > 0) ? comboHitTimers.Length : 3;
        Vector3 comboTotalEnd = start + transform.forward * (lungePerHit * hitCount);

        Gizmos.color = new Color(0.4f, 0.7f, 1f, 0.9f);
        Gizmos.DrawLine(groundCenter, comboTotalEnd + Vector3.up * 0.08f);

        Gizmos.color = new Color(0.3f, 0.4f, 1f, 0.45f);
        for (int i = 0; i < hitCount; i++)
        {
            Vector3 hitCenter = start + transform.forward * (lungePerHit * (i + 1) + 1.5f) + Vector3.up * 1.0f;
            Gizmos.DrawWireSphere(hitCenter, comboHitRadius);
        }

        // 4. Kỹ năng 4: Teleport Slash (Vòng nổ Tím tại vị trí trước mặt Player)
        if (target != null)
        {
            Gizmos.color = new Color(0.9f, 0.15f, 0.9f, 0.9f);
            Vector3 pFwd = target.forward;
            pFwd.y = 0f;
            if (pFwd.sqrMagnitude > 0.01f) pFwd.Normalize();
            else pFwd = (start - target.position).normalized;

            Vector3 previewTeleportPos = target.position + pFwd * Mathf.Max(1.2f, teleportOffsetDistance);
            Gizmos.DrawWireSphere(previewTeleportPos, 0.4f);
            Vector3 previewSlam = previewTeleportPos + (target.position - previewTeleportPos).normalized * teleportSlamOffset;
            DrawGroundCircle(previewSlam, teleportSlashRadius);
        }

        // 5. Kỹ năng 5: Attack Slash (Chém ngang cận chiến tạo vệt kiếm màu Tím)
        Vector3 slashEnd = start + transform.forward * attackSlashLungeDistance;
        Gizmos.color = new Color(0.72f, 0.18f, 1.0f, 0.9f);
        Gizmos.DrawLine(groundCenter, slashEnd + Vector3.up * 0.08f);
        Gizmos.DrawWireSphere(slashEnd + Vector3.up * 1.0f, attackSlashReach);
    }

    // =========================================================================
    // HỆ THỐNG STANDBY & INTRO ĐI BỘ XUỐNG CẦU THANG TRONG HẦM NGỤC
    // =========================================================================

    public void SetStandbyOnPedestal(bool standby)
    {
        isCinematicStandby = standby;
        if (standby)
        {
            isOpeningSequence = false;
            desiredMoveInput = Vector2.zero;
            currentSmoothMoveInput = Vector2.zero;
            currentSmoothSpeed = 0f;
            currentActiveMoveType = 0;

            if (characterController != null) characterController.enabled = false;
            if (anim != null)
            {
                anim.applyRootMotion = false;
                anim.SetInteger(MoveTypeHash, 0);
                anim.SetFloat(SpeedHash, 0f);
                anim.SetFloat(MoveXHash, 0f);
                anim.SetFloat(MoveZHash, 0f);
                anim.SetFloat(WalkSpeedHash, 1f);
                anim.Play("IdleDI", 0, 0f);
            }
        }
        else
        {
            if (characterController != null && !isDead) characterController.enabled = true;
            currentAttackPacingDuration = 0.5f;
            nextAttackAllowedTime = Time.time + 0.5f;
        }
    }

    public void SetFrozenForDebug(bool frozen)
    {
        enabled = !frozen;
        var nav = GetComponent<UnityEngine.AI.NavMeshAgent>();
        if (nav != null && nav.isOnNavMesh) nav.isStopped = frozen;
        var agent = GetComponent<DarknessIgnisAgent>();
        if (agent != null) agent.enabled = !frozen;
        var req = GetComponent<Unity.MLAgents.DecisionRequester>();
        if (req != null) req.enabled = !frozen;
    }

    public void PlayDungeonIntro(Vector3 landingPos, System.Action onArrived = null)
    {
        PlayIntroWalkDownStairs(landingPos, onArrived);
    }

    public void PlayIntroWalkDownStairs(Vector3 landingPos, System.Action onArrived = null)
    {
        if (isOpeningSequence || isDead) return;
        if (openingSequenceCoroutine != null) StopCoroutine(openingSequenceCoroutine);
        openingSequenceCoroutine = StartCoroutine(OpeningWalkDownStairsRoutine(landingPos, onArrived));
    }

    private IEnumerator OpeningWalkDownStairsRoutine(Vector3 landingPos, System.Action onArrived)
    {
        isOpeningSequence = true;
        isCinematicStandby = true;

        Vector3 startPos = transform.position;
        Vector3 finalGroundPos = GetGroundPosition(landingPos);
        if (Mathf.Abs(finalGroundPos.y - landingPos.y) > 2.0f) finalGroundPos = landingPos;

        yield return StartCoroutine(BossArenaBoundsHelper.WalkDownStairsRoutine(
            transform,
            anim,
            characterController,
            startPos,
            finalGroundPos,
            introWalkSpeed,
            3.8f,
            SpeedHash,
            WalkSpeedHash,
            MoveTypeHash,
            MoveXHash,
            MoveZHash,
            _ =>
            {
                verticalVelocity = groundedGravity;
                if (characterController != null && !isDead) characterController.enabled = true;
            }));

        isOpeningSequence = false;
        openingSequenceCoroutine = null;

        bool isDirectorPlaying = InfiniteLabyrinth.Interaction.BossIntroDirector.Instance != null
                              && InfiniteLabyrinth.Interaction.BossIntroDirector.Instance.IsPlayingCutscene;
        if (!isDirectorPlaying)
        {
            SetStandbyOnPedestal(false);
        }

        onArrived?.Invoke();
    }
}
