using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Events;

public class RedIgnisController : MonoBehaviour, IBossEncounter
{
    public static event System.Action OnBossDefeated;

    [Header("=== BẢNG THÔNG SỐ BOSS (RED IGNIS) ===")]
    [Tooltip("Máu tối đa của Red Ignis (Mặc định: 1200)")]
    [SerializeField] private float bossMaxHealth = 1200f;
    [Tooltip("Chỉ số Giáp/Phòng thủ cơ bản của Red Ignis (Giảm sát thương % theo chuẩn ARPG: Damage * 100 / (100 + Def))")]
    [SerializeField] private float bossDefense = 25f;
    public float BossDefense => bossDefense;
    [Tooltip("Lượng EXP thưởng cho Player khi hạ gục Red Ignis ở Tầng 1 (Scale +100 EXP mỗi tầng sâu hơn)")]
    [SerializeField] private int bossExpReward = 350;
    public int BossExpReward => bossExpReward;

    private bool hasFloorScaled = false;
    private float baseBossMaxHealth = -1f;
    private float baseBossDefense = -1f;
    [Tooltip("Thanh sức bền (Poise) tối đa của Red Ignis (Mặc định: 400). Khi cạn về 0 sẽ gây suy yếu (Weaken/Stagger)")]
    [SerializeField] private float maxPoise = 400f;
    [Tooltip("Điểm Poise chịu đòn hiện tại")]
    [SerializeField] private float currentPoise = 400f;
    [Tooltip("Thời gian dự phòng cho động tác quỳ WeakenFrontRI nếu không có Animator (giây). Khi có Animator, hệ thống tự động bám theo clip.")]
    [SerializeField] private float weakenFrontDuration = 4.27f;
    [Tooltip("Thời gian dự phòng cho động tác đứng dậy WeakenBackRI nếu không có Animator (giây). Khi có Animator, hệ thống tự động bám theo clip.")]
    [SerializeField] private float weakenBackDuration = 3.63f;

    [Header("=== DEBUG TEST (CHỈ BẬT KHI TEST THỦ CÔNG) ===")]
    [Tooltip("Bật phím test thủ công (1-4, mũi tên, H, T, K, J). Tắt mặc định để tránh người chơi bấm nhầm khi chiến đấu")]
    [SerializeField] private bool enableDebugHotkeys = false;

    [Header("=== EVENTS SỰ KIỆN BOSS (UI BARS) ===")]
    public UnityEvent<float, float> onPoiseChanged; // (currentPoise, maxPoise)
    public UnityEvent<float, float> onStaminaChanged; // Alias tương thích ngược
    public UnityEvent<float, float> onHealthChanged; // (currentHealth, maxHealth)

    [Header("=== DI CHUYỂN & LOCOMOTION ENGINE ===")]
    [Tooltip("Tốc độ đi bộ tới (m/s)")]
    [SerializeField] private float moveSpeed = 4.2f;
    [Tooltip("Tốc độ đi bộ lùi (m/s) - Chậm hơn đi tới để Player dễ áp sát đổi đòn")]
    [SerializeField] private float backwardSpeed = 1.8f;
    [Tooltip("Tốc độ di chuyển ngang (strafe) trái / phải (m/s)")]
    [SerializeField] private float strafeSpeed = 1.9f;
    [Tooltip("Gia tốc tăng tốc khi bắt đầu di chuyển")]
    [SerializeField] private float moveAcceleration = 9.0f;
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
    [Tooltip("Socket kiếm trên tay phải (Hand_R_Weapon)")]
    [SerializeField] private Transform weaponSocket;
    [Tooltip("Điểm xuất phát của đường kiếm bay (nếu để trống tự tạo phía trước ngực/kiếm)")]
    [SerializeField] private Transform slashSpawnPoint;

    [Header("=== HIỆU ỨNG LỬA KIẾM (SWORD FLAME AURA) ===")]
    [Tooltip("Hiệu ứng lửa bao quanh thanh kiếm (Ignis_Sword_Flame)")]
    [SerializeField] private IgnisSwordFlame weaponFlame;
    [Tooltip("Hiệu ứng vệt chém kéo dài từ thân đại kiếm (IgnisSwordTrail) - chỉ kích hoạt khi xuất chiêu, tắt khi đứng yên/di chuyển")]
    [SerializeField] private IgnisSwordTrail weaponTrail;
    [Tooltip("Tự động bốc cháy kiếm khi ra chiêu (1, 2, 3, 4) và tắt khi xong chiêu")]
    [SerializeField] private bool autoIgniteSwordOnAttack = true;
    [Tooltip("Bật lửa kiếm liên tục để xem trước hiệu ứng ngay cả khi đứng yên / đi bộ (không làm gì)")]
    [SerializeField] private bool previewFlameAlwaysOn = false;

    [Space(10)]
    [Header("=== GIAI ĐOẠN 50% MÁU & NIỆM KIẾM LỬA (SWORD CASTING) ===")]
    [Tooltip("Ngưỡng máu kích hoạt động tác SwordCastingRI (0.5 = 50% máu)")]
    [SerializeField] private float swordCastingHealthThreshold = 0.50f;
    [Tooltip("Lượng sát thương cộng thêm vĩnh viễn cho tất cả đòn đánh sau khi niệm kiếm")]
    [SerializeField] private float swordEnrageBonusDamage = 10.0f;
    [Tooltip("Thời gian chờ trước khi bốc lửa trong động tác SwordCastingRI (giây)")]
    [SerializeField] private float swordCastingIgniteDelay = 0.85f;
    [Tooltip("Tổng thời gian diễn ra động tác SwordCastingRI (giây)")]
    [SerializeField] private float swordCastingTotalDuration = 2.0f;

    private bool hasTriggeredSwordCasting = false;
    private bool isCastingSword = false;
    private bool isSwordBuffActive = false;
    private Coroutine swordCastingRoutine = null;

    private static readonly int SwordCastingHash = Animator.StringToHash("SwordCasting");

    [Space(10)]
    [Header("=== TIMING MIXUP / KHỰNG HOẠT ẢNH LẤY ĐÀ (HOLD WIND-UP) ===")]
    [Tooltip("Bật/tắt cơ chế giữ nhịp đòn lấy đà (Timing Mixup / Hold Wind-up) - Mặc định áp dụng cho Chiêu 4 (ComboAttack)")]
    [SerializeField] private bool enableTimingMixup = true;
    [Tooltip("Cho phép áp dụng Timing Mixup cho Chiêu 2 (HorizontalSlash). Tắt để sóng kiếm ngang bay ra dứt khoát, không bị trễ nhịp hiệu ứng.")]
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
    [Tooltip("Tốc độ hoạt ảnh trong lúc khựng (0 = đóng băng 100%, 0.02 = nén cơ siêu chậm)")]
    [Range(0f, 0.2f)]
    [SerializeField] private float holdAnimationSpeed = 0.02f;

    [Space(10)]
    [Header("=== KỸ NĂNG 1: ATTACK SLASH (CHÉM DỌC - PHÍM 1) ===")]
    [Tooltip("Prefab hiệu ứng vung kiếm dọc trên tay (Ignis_Combo_Slash)")]
    [SerializeField] private GameObject attackSlashSwingVfxPrefab;
    [Tooltip("Prefab sóng kiếm bay dọc (Ignis_Slash_Vertical)")]
    [SerializeField] private GameObject verticalSlashPrefab;
    [Tooltip("Prefab hiệu ứng va chạm của sóng kiếm dọc (Ignis_Slash_Impact)")]
    [SerializeField] private GameObject attackSlashImpactVfxPrefab;
    [HideInInspector] [SerializeField] private GameObject slashImpactVfxPrefab; // Giữ để tương thích dữ liệu cũ
    [Tooltip("Sát thương sóng kiếm dọc")]
    [SerializeField] private float attackSlashDamage = 65f;
    [Tooltip("Lực đẩy lùi sóng kiếm dọc (< 1.2 chỉ trừ Poise Player: <= 0.8 trừ 35, > 0.8 trừ 70; >= 1.2 ép Player bị GetHit ngay)")]
    [SerializeField] private float attackSlashKnockback = 1.4f;
    [Tooltip("Thời gian hồi chiêu (giây)")]
    [SerializeField] private float attackSlashCooldown = 6.0f;
    [Tooltip("Độ trễ vung kiếm trước khi phóng sóng kiếm (giây). Mặc định: 0.42s")]
    [SerializeField] private float attackSlashDelay = 0.42f;
    [Tooltip("Tốc độ bay của sóng kiếm dọc (m/s)")]
    [SerializeField] private float attackSlashProjectileSpeed = 22f;
    [Tooltip("Khoảng cách bay tối đa của sóng kiếm dọc (m)")]
    [SerializeField] private float attackSlashMaxDistance = 35.0f;
    [Tooltip("Góc nghiêng sóng kiếm (độ): 90 = chém dọc đứng (có thể chỉnh 90 hoặc -90, 0 = ngang)")]
    [SerializeField] private float attackSlashTiltAngle = 90f;
    [Tooltip("Bù độ cao xuất phát của sóng kiếm dọc (mét: + là nâng cao lên, - là hạ thấp xuống)")]
    [SerializeField] private float attackSlashHeightOffset = 0f;
    [Tooltip("Tổng thời gian thực hiện chiêu/khóa hành động (giây)")]
    [SerializeField] private float attackSlashTotalDuration = 1.5f;

    [Space(10)]
    [Header("=== KỸ NĂNG 2: HORIZONTAL SLASH (CHÉM NGANG - PHÍM 2) ===")]
    [Tooltip("Prefab hiệu ứng vung kiếm ngang trên tay (Ignis_Combo_Slash)")]
    [SerializeField] private GameObject horizontalSlashSwingVfxPrefab;
    [Tooltip("Prefab sóng kiếm bay ngang (Ignis_Slash_Horizontal)")]
    [SerializeField] private GameObject horizontalSlashPrefab;
    [Tooltip("Prefab hiệu ứng va chạm của sóng kiếm ngang (Ignis_Slash_Impact)")]
    [SerializeField] private GameObject horizontalSlashImpactVfxPrefab;
    [Tooltip("Sát thương sóng kiếm ngang")]
    [SerializeField] private float horizontalSlashDamage = 50f;
    [Tooltip("Lực đẩy lùi sóng kiếm ngang (< 1.2 chỉ trừ Poise Player: <= 0.8 trừ 35, > 0.8 trừ 70; >= 1.2 ép Player bị GetHit ngay)")]
    [SerializeField] private float horizontalSlashKnockback = 0.75f;
    [Tooltip("Thời gian hồi chiêu (giây)")]
    [SerializeField] private float horizontalSlashCooldown = 7.0f;
    [Tooltip("Độ trễ vung kiếm trước khi phóng sóng kiếm (giây). Mặc định: 0.40s")]
    [SerializeField] private float horizontalSlashDelay = 0.40f;
    [Tooltip("Tốc độ bay của sóng kiếm ngang (m/s)")]
    [SerializeField] private float horizontalSlashProjectileSpeed = 20f;
    [Tooltip("Khoảng cách bay tối đa của sóng kiếm ngang (m)")]
    [SerializeField] private float horizontalSlashMaxDistance = 32.0f;
    [Tooltip("Góc nghiêng sóng kiếm (độ): 0 = chém ngang")]
    [SerializeField] private float horizontalSlashTiltAngle = 0f;
    [Tooltip("Bù độ cao xuất phát của sóng kiếm ngang (mét: + là nâng cao lên, - là hạ thấp xuống)")]
    [SerializeField] private float horizontalSlashHeightOffset = 0f;
    [Tooltip("Tổng thời gian thực hiện chiêu/khóa hành động (giây)")]
    [SerializeField] private float horizontalSlashTotalDuration = 1.6f;

    [Space(10)]
    [Header("=== KỸ NĂNG 3: JUMP ATTACK (NHẢY CHÉM DẬM ĐẤT - PHÍM 3) ===")]
    [Tooltip("Prefab hiệu ứng nổ lan dậm đất (Ignis_Jump_Impact)")]
    [SerializeField] private GameObject jumpImpactVfxPrefab;
    [Tooltip("Sát thương nổ lan khi dậm đất")]
    [SerializeField] private float jumpAttackDamage = 80f;
    [Tooltip("Lực đẩy lùi nổ dậm đất (< 1.2 chỉ trừ Poise Player; >= 1.2 ép Player bị GetHit ngay)")]
    [SerializeField] private float jumpAttackKnockback = 2.8f;
    [Tooltip("Thời gian hồi chiêu (giây)")]
    [SerializeField] private float jumpAttackCooldown = 10.0f;
    [Tooltip("Độ trễ nhún người trước khi bật nhảy (giây). Mặc định: 0.25s")]
    [SerializeField] private float jumpAttackWindupDelay = 0.25f;
    [Tooltip("Thời gian bay tối thiểu trên không (giây). Mặc định: 0.85s")]
    [SerializeField] private float jumpAttackLeapDuration = 0.85f;
    [Tooltip("Tốc độ bay khi nhảy tới áp sát Player (m/s). Mặc định 17.5 m/s giúp cú nhảy bay nhanh, dứt khoát")]
    [SerializeField] private float jumpLeapSpeed = 17.5f;
    [Tooltip("Khoảng cách nhảy tới tối đa (m)")]
    [SerializeField] private float jumpLeapDistance = 25.0f;
    [Tooltip("Khoảng cách tối thiểu với Player để được phép dùng Chiêu 3 Jump Attack (mét). Nếu ở gần dưới cự ly này, Boss sẽ không được dùng chiêu 3 để tránh hoạt ảnh diễn ra quá nhanh. Mặc định: 7.0m")]
    [SerializeField] private float jumpAttackMinDistance = 7.0f;
    [Tooltip("Khoảng dừng ngay trước mặt Player khi tiếp đất (m)")]
    [SerializeField] private float jumpStopOffset = 1.3f;
    [Tooltip("Độ cao nhấc bổng nhảy parabol (m). Đã cân chỉnh cho boss scale 2.0")]
    [SerializeField] private float jumpAttackApexHeight = 1.8f;
    [Tooltip("Bán kính nổ sát thương AoE khi dậm đất (m)")]
    [SerializeField] private float jumpAttackRadius = 4.5f;
    [Tooltip("Bù độ cao điểm nổ dậm đất (mét: + nâng cao hơn mặt sàn)")]
    [SerializeField] private float jumpImpactHeightOffset = 0f;
    [Tooltip("Thời gian hồi phục sau khi tiếp đất trước khi hành động tiếp (giây)")]
    [SerializeField] private float jumpAttackRecoveryDuration = 0.85f;

    [Space(10)]
    [Header("=== KỸ NĂNG 4: COMBO ATTACK (CHÉM LIÊN HOÀN 4 NHÁT - PHÍM 4) ===")]
    [Tooltip("Prefab hiệu ứng vệt chém khi đánh combo (Ignis_Combo_Slash)")]
    [SerializeField] private GameObject comboSlashVfxPrefab;
    [Tooltip("Sát thương mỗi nhát chém")]
    [SerializeField] private float comboHitDamage = 35f;
    [Tooltip("Lực đẩy lùi cho các nhát chém thường trong combo (< 1.2 chỉ trừ Poise Player; >= 1.2 ép Player bị GetHit ngay)")]
    [SerializeField] private float comboHitKnockback = 0.55f;
    [Tooltip("Lực đẩy lùi cho nhát chém kết thúc cuối chuỗi combo")]
    [SerializeField] private float comboFinisherKnockback = 1.35f;
    [Tooltip("Thời gian hồi chiêu (giây)")]
    [SerializeField] private float comboAttackCooldown = 12.0f;
    [Tooltip("Mốc thời gian (giây) của từng nhát chém 1, 2, 3, 4 trong clip animation")]
    [SerializeField] private float[] comboHitTimers = new float[] { 0.40f, 0.95f, 1.55f, 2.20f };
    [Tooltip("Khoảng cách nhích lướt tới ở mỗi nhát chém (m).")]
    [SerializeField] private float comboLungeDistance = 0.55f;
    [Tooltip("Bán kính chém trúng quét hình nón trước mặt (m)")]
    [SerializeField] private float comboHitRadius = 3.2f;
    [Tooltip("Bù độ cao vệt chém combo (mét: + nâng cao lên, - hạ thấp xuống)")]
    [SerializeField] private float comboVfxHeightOffset = 0f;
    [Tooltip("Thời gian hồi phục sau khi kết thúc 4 nhát chém (giây)")]
    [SerializeField] private float comboRecoveryDuration = 0.90f;

    [Space(10)]
    [Header("=== KỸ NĂNG 5: ATTACK 5 (BỔ KIẾM NẶNG DIỆN RỘNG - PHÍM 5) ===")]
    [Tooltip("Prefab hiệu ứng nổ lan khi bổ kiếm xuống đất (mặc định Ignis_Jump_Impact)")]
    [SerializeField] private GameObject attack5ImpactVfxPrefab;
    [Tooltip("Sát thương cú bổ kiếm nặng diện rộng")]
    [SerializeField] private float attack5Damage = 75f;
    [Tooltip("Thời gian hồi chiêu (giây)")]
    [SerializeField] private float attack5Cooldown = 11.0f;
    [Tooltip("Thời gian đoạn đầu đưa tay lên lấy đà trong clip Attack5RI (giây, mặc định 0.60s sau khi tua nhanh)")]
    [SerializeField] private float attack5WindupDelay = 0.60f;
    [Tooltip("Thời gian từ lúc vung tay lên đỉnh đến khoảnh khắc bổ kiếm chạm đất (giây, mặc định 0.33s)")]
    [SerializeField] private float attack5ImpactDelay = 0.33f;
    [Tooltip("Hệ số tốc độ bổ sung cho đoạn đầu đưa tay lên (1.0 = giữ nguyên tốc độ đã tua nhanh trong clip; >1.0 = tua nhanh thêm)")]
    [Range(0.5f, 3.0f)]
    [SerializeField] private float attack5WindupAnimSpeed = 1.0f;
    [Tooltip("Khoảng cách lướt bước tới khi thi triển chiêu 5 (m)")]
    [SerializeField] private float attack5LungeDistance = 1.4f;
    [Tooltip("Khoảng bù phía trước mặt Boss cho tâm nổ bổ kiếm (m)")]
    [SerializeField] private float attack5ImpactForwardOffset = 1.5f;
    [Tooltip("Bán kính sát thương AoE khi bổ kiếm chạm đất (m)")]
    [SerializeField] private float attack5HitRadius = 3.2f;
    [Tooltip("Bù độ cao điểm nổ bổ kiếm (m)")]
    [SerializeField] private float attack5ImpactHeightOffset = 0f;
    [Tooltip("Tổng thời gian thực hiện động tác Attack5RI (giây)")]
    [SerializeField] private float attack5TotalDuration = 2.17f;
    [Tooltip("Góc bù hướng xoay cho Chiêu 5 (độ) để model luôn chém thẳng mặt vào Player (mặc định +55 bù góc xoay thân -53° của clip Attack5RI)")]
    [SerializeField] private float attack5FacingOffset = 55f;

    [Space(10)]
    [Header("=== NHỊP NGHỈ CHIẾN ĐẤU (COMBAT PACING - TRÁNH SPAM CHIÊU) ===")]
    [Tooltip("Khoảng thời gian giãn cách tối thiểu khi random giữa 2 lần tung chiêu liên tiếp (giây)")]
    [SerializeField] private float attackPacingMinInterval = 3.0f;
    [Tooltip("Khoảng thời gian giãn cách tối đa khi random giữa 2 lần tung chiêu liên tiếp (giây) - Ép Boss lùi lại vờn cự ly")]
    [SerializeField] private float attackPacingInterval = 3.5f;

    private float nextAttackAllowedTime = 0f;
    private float currentAttackPacingDuration = 3.5f;
    public float NextAttackAllowedTime => nextAttackAllowedTime;
    private int lastUsedSkillIndex = -1; // Chống lặp chiêu: Lưu chiêu vừa sử dụng để không dùng 2 lần liên tiếp

    [Header("=== PHẢN HỒI NHẬN ĐÒN & CHỚP TRẮNG ===")]
    [SerializeField] private float hitFlashDuration = 0.12f;
    [SerializeField] private Color hitFlashColor = Color.white;
    [SerializeField] private float hitFlashEmissionIntensity = 2.5f;

    [Space(10)]
    [Header("=== ÂM THANH BOSS (RED IGNIS SFX - TÙY CHỌN GHI ĐÈ AUDIOMANAGER) ===")]
    [Tooltip("Di chuyển: Âm thanh bước chân giáp nặng (Walk_RI). Để trống sẽ tự dùng từ AudioManager.")]
    [SerializeField] private AudioClip walkSfx;
    [Tooltip("Về 50% HP: Âm thanh gầm thức tỉnh kiếm lửa (50%HP_RI). Để trống sẽ tự dùng từ AudioManager.")]
    [SerializeField] private AudioClip phase2TransitionSfx;
    [Tooltip("Chết: Âm thanh khi Boss bị tiêu diệt (Dead_RI). Để trống sẽ tự dùng từ AudioManager.")]
    [SerializeField] private AudioClip deathSfx;
    [Tooltip("Cạn Poise (1/3): Tiếng kim loại vỡ ngay khi cạn thanh Poise (WeakenRoutineRI). Để trống sẽ tự dùng từ AudioManager.")]
    [SerializeField] private AudioClip poiseBreakSfx;
    [Tooltip("Cạn Poise (2/3): Tiếng khi quỳ gối xuống sàn (WeakenFrontRI). Để trống sẽ tự dùng từ AudioManager.")]
    [SerializeField] private AudioClip weakenKneelSfx;
    [Tooltip("Độ trễ nhẹ sau tiếng kim loại vỡ trước khi phát tiếng quỳ xuống (giây).")]
    [Range(0f, 1.5f)]
    [SerializeField] private float weakenKneelSfxDelay = 0.35f;
    [Tooltip("Cạn Poise (3/3): Câu thoại khi Boss đứng dậy (WeakenBackRI - 'No mercy!'). Để trống sẽ tự dùng từ AudioManager.")]
    [SerializeField] private AudioClip weakenStandUpVoiceSfx;
    [Tooltip("Độ trễ sau khi bắt đầu đứng dậy (WeakenBackRI) trước khi Boss nói câu thoại (giây).")]
    [Range(0f, 2.0f)]
    [SerializeField] private float weakenStandUpVoiceDelay = 0.25f;
    [Tooltip("Chiêu 1: Âm thanh chém dọc phóng kiếm khí (Skill1_RI). Để trống sẽ tự dùng từ AudioManager.")]
    [SerializeField] private AudioClip attackSlashSfx;
    [Tooltip("Chiêu 1: Phát âm thanh sớm trước thời điểm phóng kiếm khí (giây) để tiếng chém & nổ khớp đúng nhát bổ xuống.")]
    [Range(0f, 0.8f)]
    [SerializeField] private float attackSlashSfxLeadTime = 0.25f;
    [Tooltip("Chiêu 2: Âm thanh chém ngang phóng kiếm khí (Skill2_RI). Để trống sẽ tự dùng từ AudioManager.")]
    [SerializeField] private AudioClip horizontalSlashSfx;
    [Tooltip("Chiêu 2: Phát âm thanh sớm trước thời điểm phóng kiếm khí ngang (giây).")]
    [Range(0f, 0.8f)]
    [SerializeField] private float horizontalSlashSfxLeadTime = 0.33f;
    [Tooltip("Hiệu ứng lửa bay ra của Chiêu 1 & Chiêu 2 (FireSlashRI). Để trống sẽ tự dùng từ AudioManager.")]
    [SerializeField] private AudioClip fireSlashSfx;
    [Tooltip("Chiêu 3 (Nhảy lên): Âm thanh khi bật nhảy (Skill3_Start_RI). Để trống sẽ tự dùng từ AudioManager.")]
    [SerializeField] private AudioClip jumpAttackStartSfx;
    [Tooltip("Chiêu 3 (Tiếp đất): Âm thanh chém dậm đất khi tiếp đất (Skill3_End_RI). Để trống sẽ tự dùng từ AudioManager.")]
    [SerializeField] private AudioClip jumpAttackImpactSfx;
    [Tooltip("Chiêu 3 (Tiếp đất): Phát âm thanh chém dậm đất sớm trước lúc chạm sàn (giây) để khớp khoảnh khắc vung kiếm chém ra.")]
    [Range(0f, 1.0f)]
    [SerializeField] private float jumpAttackImpactSfxLeadTime = 0.45f;
    [Tooltip("Chiêu 4 (Đòn 1): Âm thanh nhát chém 1 (Skill4_1_RI). Để trống sẽ tự dùng từ AudioManager.")]
    [SerializeField] private AudioClip comboHit1Sfx;
    [Tooltip("Chiêu 4 (Đòn 2): Âm thanh nhát chém 2 (Skill4_2_RI). Để trống sẽ tự dùng từ AudioManager.")]
    [SerializeField] private AudioClip comboHit2Sfx;
    [Tooltip("Chiêu 4 (Đòn 3): Âm thanh nhát chém 3 (Skill4_3_RI). Để trống sẽ tự dùng từ AudioManager.")]
    [SerializeField] private AudioClip comboHit3Sfx;
    [Tooltip("Chiêu 4 (Đòn 4): Âm thanh nhát chém 4 (Skill4_4_RI). Để trống sẽ tự dùng từ AudioManager.")]
    [SerializeField] private AudioClip comboHit4Sfx;
    [Tooltip("Chiêu 4: Phát âm thanh sớm trước từng nhát chém combo (giây) để tiếng vung kiếm khớp động tác.")]
    [Range(0f, 0.35f)]
    [SerializeField] private float comboSlashSfxLeadTime = 0.14f;
    [Tooltip("Chiêu 5: Đòn bổ kiếm AoE nặng Attack5RI (Skill5_RI). Để trống sẽ tự dùng từ AudioManager.")]
    [SerializeField] private AudioClip skill5Sfx;

    private float walkAudioTimer = 0f;
    private AudioSource activeWalkAudioSource;
    private AudioSource activeSkillAudioSource;

    // Private runtime state
    private Animator anim;
    private CharacterController characterController;
    private Health health;
    private RedIgnisClothMotion clothMotion;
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
    private static readonly int AttackSlashHash = Animator.StringToHash("AttackSlash");
    private static readonly int HorizontalSlashHash = Animator.StringToHash("HorizontalSlash");
    private static readonly int JumpAttackHash = Animator.StringToHash("JumpAttack");
    private static readonly int ComboAttackHash = Animator.StringToHash("ComboAttack");
    private static readonly int Attack5Hash = Animator.StringToHash("Attack5");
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
    public bool IsSwordBuffActive => isSwordBuffActive;
    public bool IsCastingSword => isCastingSword;
    public float SwordEnrageBonusDamage => swordEnrageBonusDamage;
    public float HorizontalSlashMaxDistance => horizontalSlashMaxDistance;
    public float AttackSlashMaxDistance => attackSlashMaxDistance;
    public float JumpLeapDistance => jumpLeapDistance;
    public float JumpAttackMinDistance => jumpAttackMinDistance;
    public float JumpStopOffset => jumpStopOffset;
    public float Attack5HitRadius => attack5HitRadius;
    public float Attack5MaxDistance => Mathf.Max(0.5f, attack5LungeDistance + attack5ImpactForwardOffset + attack5HitRadius * 0.8f);

    [Header("=== STANDBY & INTRO HẦM NGỤC ===")]
    [SerializeField] private bool isCinematicStandby = false;
    [Tooltip("Tốc độ bước đi bộ xuống cầu thang trong Cutscene Intro (m/s)")]
    [SerializeField] private float introWalkSpeed = 2.6f;
    private bool isOpeningSequence = false;
    private Coroutine openingSequenceCoroutine = null;

    public bool IsCinematicStandby => isCinematicStandby;
    public bool IsOpeningSequence => isOpeningSequence;
    public BossKind Kind => BossKind.RedIgnis;
    public string BossDisplayName => "RED IGNIS";
    public bool HasPoiseSystem => true;
    public bool HasPhase2Marker => true;
    public UnityEvent<float, float> OnPoiseChangedEvent => onPoiseChanged;
    public Health BossHealthComponent => health;
    public Transform BossTransform => transform;

    private void Awake()
    {
        // 1. Tìm đúng Animator chứa Humanoid Avatar trên GameObject con RedIgnis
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

        // 2. Nếu trên root cha Boss_RedIgnis có Animator thừa (không có Avatar), gỡ bỏ ngay để không bị kẹt T-Pose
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
        clothMotion = GetComponentInChildren<RedIgnisClothMotion>(true);
        if (health == null) health = GetComponentInParent<Health>();

        SyncCooldownMax();
        CacheRenderers();
        AutoFindWeaponSocket();
        AutoFindWeaponFlame();
        AutoFindWeaponTrail();
        if (weaponFlame != null)
        {
            if (previewFlameAlwaysOn || isSwordBuffActive) weaponFlame.Ignite();
            else weaponFlame.Extinguish(instant: true);
        }
        if (weaponTrail != null) weaponTrail.SetTrailActive(false);
        EnsureSpawnPoint();
        AutoCalibrateColliderForScale();
        ApplyBossStats();
    }

    private void OnValidate()
    {
        if (attackSlashImpactVfxPrefab == null && slashImpactVfxPrefab != null) attackSlashImpactVfxPrefab = slashImpactVfxPrefab;
        if (horizontalSlashImpactVfxPrefab == null && slashImpactVfxPrefab != null) horizontalSlashImpactVfxPrefab = slashImpactVfxPrefab;
        if (attackSlashMaxDistance < 25f) attackSlashMaxDistance = 35f;
        if (horizontalSlashMaxDistance < 25f) horizontalSlashMaxDistance = 32f;
        if (jumpLeapSpeed < 15f) jumpLeapSpeed = 17.5f;
        if (jumpAttackMinDistance < 3.5f) jumpAttackMinDistance = 7.0f;
        AutoFindWeaponSocket();
        AutoFindWeaponFlame();
        AutoFindWeaponTrail();
        if (weaponFlame != null)
        {
            if (previewFlameAlwaysOn || isSwordBuffActive) weaponFlame.Ignite();
            else weaponFlame.Extinguish(instant: true);
        }
        if (weaponTrail != null) weaponTrail.SetTrailActive(false);
        EnsureSpawnPoint();
        AutoCalibrateColliderForScale();
        SyncHealthToComponent();
        SyncCooldownMax();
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

        if (isCinematicStandby && !BossArenaBoundsHelper.HasDungeonCampaign())
        {
            SetStandbyOnPedestal(false);
        }

        if (autoFindPlayer && playerTarget == null)
        {
            FindPlayerTarget();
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
                if (child.name == "Hand_R_Weapon")
                {
                    weaponSocket = child;
                    break;
                }
            }
        }
    }

    private void AutoFindWeaponFlame()
    {
        if (weaponFlame == null)
        {
            weaponFlame = GetComponentInChildren<IgnisSwordFlame>(true);
        }
    }

    private void AutoFindWeaponTrail()
    {
        if (weaponTrail == null && weaponFlame != null)
        {
            weaponTrail = weaponFlame.GetComponentInChildren<IgnisSwordTrail>(true);
        }
        if (weaponTrail == null && weaponSocket != null)
        {
            weaponTrail = weaponSocket.GetComponentInChildren<IgnisSwordTrail>(true);
        }
        if (weaponTrail == null)
        {
            weaponTrail = GetComponentInChildren<IgnisSwordTrail>(true);
        }
    }

    /// <summary>
    /// Kích hoạt vệt chém kiếm (IgnisSwordTrail) bám theo lưỡi đại kiếm trong khoảng thời gian duration rồi tự tắt
    /// </summary>
    public void TriggerSwordTrail(float duration)
    {
        if (weaponTrail != null)
        {
            weaponTrail.PlayTrailFor(duration);
        }
    }

    /// <summary>
    /// Bật hoặc tắt vệt kiếm trực tiếp
    /// </summary>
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
            // Chuẩn hóa scale = 1 tránh thừa hưởng scale dị dạng từ các lần cấu hình cũ
            slashSpawnPoint.localScale = Vector3.one;
            // Nếu vị trí cũ quá cao (như 1.35) trên scale 2.0 -> tự hạ xuống tầm ngực/kiếm 0.75m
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
                // Chiều cao mong muốn trong World Space là ~2.9m, bán kính ~0.70m
                characterController.height = 2.9f / s;
                characterController.center = new Vector3(0f, 1.45f / s, 0f);
                characterController.radius = 0.35f; // Bán kính world = 0.35 * s = 0.70m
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
        if (skillCooldownTimers == null || skillCooldownTimers.Length != 5)
        {
            skillCooldownTimers = new float[5];
        }
        skillCooldownMax[0] = attackSlashCooldown;
        skillCooldownMax[1] = horizontalSlashCooldown;
        skillCooldownMax[2] = jumpAttackCooldown;
        skillCooldownMax[3] = comboAttackCooldown;
        skillCooldownMax[4] = attack5Cooldown;
    }

    public void ApplyBossStats()
    {
        SyncHealthToComponent();
        currentPoise = maxPoise;
        isWeakened = false;
        onPoiseChanged?.Invoke(currentPoise, maxPoise);
        onStaminaChanged?.Invoke(currentPoise, maxPoise);
    }

    /// <summary>
    /// Tự động scale Máu, Giáp và Sát thương kiếm của Red Ignis theo độ sâu Tầng hầm ngục
    /// </summary>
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
        attackSlashDamage *= dmgMult;
        horizontalSlashDamage *= dmgMult;
        jumpAttackDamage *= dmgMult;
        comboHitDamage *= dmgMult;
        swordEnrageBonusDamage *= dmgMult;
        attack5Damage *= dmgMult;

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

        // Tự động kiểm tra ngưỡng 50% máu để kích hoạt SwordCastingRI thức tỉnh kiếm lửa
        if (!hasTriggeredSwordCasting && health != null && health.MaxHealth > 0f)
        {
            if (health.CurrentHealth <= health.MaxHealth * swordCastingHealthThreshold)
            {
                TriggerSwordCasting();
            }
        }

        // Bảo đảm sau khi kích hoạt 50% máu (Phase 2), aura kiếm luôn duy trì phát sáng liên tục
        if ((isSwordBuffActive || previewFlameAlwaysOn) && weaponFlame != null && !weaponFlame.IsIgnited)
        {
            weaponFlame.Ignite();
        }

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

        // 2. PHÍM SỐ TẤN CÔNG (1, 2, 3, 4, 5 HOẶC NUMPAD 1..5)
        if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame) CastAttack(0); // AttackSlashRI
        if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame) CastAttack(1); // HorizontalSlashRI
        if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame) CastAttack(2); // JumpAttackRI
        if (keyboard.digit4Key.wasPressedThisFrame || keyboard.numpad4Key.wasPressedThisFrame) CastAttack(3); // ComboAttackRI
        if (keyboard.digit5Key.wasPressedThisFrame || keyboard.numpad5Key.wasPressedThisFrame) CastAttack(4); // Attack5RI

        // 3. Phím thử nghiệm: Trừ 50% máu để kích hoạt động tác SwordCastingRI (Phím H)
        if (keyboard.hKey.wasPressedThisFrame)
        {
            if (health != null)
            {
                float targetHp = health.MaxHealth * swordCastingHealthThreshold;
                float dmgToDeal = health.CurrentHealth - targetHp;
                if (dmgToDeal > 0f)
                {
                    health.TakeDamage(dmgToDeal, transform.position, Vector3.zero);
                    Debug.Log($"<color=yellow>[Test] Đã trừ máu về 50% ({targetHp}/{health.MaxHealth}) để kích hoạt SwordCastingRI!</color>");
                }
                else
                {
                    TriggerSwordCasting();
                }
            }
            else
            {
                TriggerSwordCasting();
            }
        }

        // 4. Phím thử nghiệm: Kích hoạt trực tiếp SwordCastingRI (Phím T)
        if (keyboard.tKey.wasPressedThisFrame)
        {
            TriggerSwordCasting();
        }

        // 5. Phím thử nghiệm: Chết (K)
        if (keyboard.kKey.wasPressedThisFrame) Die();

        // 6. Phím thử nghiệm: Trừ hết Poise để kiểm tra chuỗi Weaken (Phím J)
        if (keyboard.jKey.wasPressedThisFrame)
        {
            TakePoiseDamage(currentPoise > 0f ? currentPoise : maxPoise);
            Debug.Log("<color=yellow>[Test] Đã trừ cạn Poise để kích hoạt Weaken (Quỳ -> Đứng dậy)!</color>");
        }
    }

    /// <summary>
    /// Nhận lệnh di chuyển từ Bàn phím hoặc AI Agent (ML-Agents)
    /// </summary>
    public void Move(float horizontal, float vertical)
    {
        if (IsBusy())
        {
            StopTrackedSource(ref activeWalkAudioSource);
            walkAudioTimer = 0f;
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

            // Duy trì trọng lực và chống kẹt trên đầu Player ngay cả khi đang bận/hồi chiêu
            ApplyMovementAndGravity(Vector3.zero, dt);
            return;
        }

        // Tự động dừng nếu quá 0.45s không có lệnh di chuyển từ AI hay bàn phím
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
        if (currentSmoothSpeed > 0.02f)
        {
            float verticalSpeed = (currentSmoothMoveInput.y >= 0f) ? moveSpeed : backwardSpeed;
            Vector3 forwardMove = transform.forward * currentSmoothMoveInput.y * verticalSpeed;
            Vector3 strafeMove = transform.right * currentSmoothMoveInput.x * strafeSpeed;
            horizontalMove = (forwardMove + strafeMove);
        }

        // Áp dụng di chuyển ngang + Trọng lực liên tục + Chống kẹt trên đầu Player
        ApplyMovementAndGravity(horizontalMove, dt);

        // Cập nhật Animator mượt mà bằng DampTime
        anim.SetFloat(SpeedHash, currentSmoothSpeed, locomotionDampTime, dt);
        anim.SetFloat(MoveXHash, currentSmoothMoveInput.x, locomotionDampTime, dt);
        anim.SetFloat(MoveZHash, currentSmoothMoveInput.y, locomotionDampTime, dt);

        // Xác định MoveType (1=Walk Forward, 2=Walk Back, 3=Walk Left, 4=Walk Right, 0=Idle)
        int newMoveType = currentActiveMoveType;
        if (currentSmoothSpeed >= 0.12f)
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
        else if (currentSmoothSpeed < 0.05f)
        {
            newMoveType = 0;
        }

        if (newMoveType != currentActiveMoveType)
        {
            currentActiveMoveType = newMoveType;
            anim.SetInteger(MoveTypeHash, currentActiveMoveType);
        }

        // Đồng bộ nhịp bước chân Animator với tốc độ dịch chuyển thực tế theo từng hướng
        float targetWalkSpeed = 1f;
        if (currentActiveMoveType != 0)
        {
            float horizontalSpeed = new Vector2(horizontalMove.x, horizontalMove.z).magnitude;
            float referenceSpeed = currentActiveMoveType switch
            {
                1 => 3.8f, // WalkT_RI
                2 => 2.4f, // WalkBackRI
                _ => 1.08f // WalkLeftRI / WalkRightRI (clip 1.833s nhịp chậm ~1.08 m/s nên cần tăng WalkSpeed khớp strafeSpeed)
            };
            targetWalkSpeed = Mathf.Clamp(horizontalSpeed / referenceSpeed, 0.60f, 1.90f);
        }
        anim.SetFloat(WalkSpeedHash, targetWalkSpeed, locomotionDampTime, dt);
        UpdateWalkAudio(dt, currentActiveMoveType != 0 && currentSmoothSpeed >= 0.12f, targetWalkSpeed);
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

    private bool TryGetRedIgnisClipElapsedSeconds(string stateName, float defaultClipLength, out float clipElapsed)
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

        AudioClip resolvedClip = walkSfx != null ? walkSfx : (AudioManager.HasInstance ? AudioManager.Instance.RedIgnisWalkClip : null);
        if (resolvedClip == null) return;

        // File nhiều bước dài (như Walk_RI 4.34s) -> loop 1 AudioSource mượt và ngắt tức thì khi dừng
        if (resolvedClip.length > 1.1f)
        {
            float targetPitch = Mathf.Clamp(walkAnimSpeed, 0.85f, 1.15f);
            if (activeWalkAudioSource == null || !activeWalkAudioSource.isPlaying || activeWalkAudioSource.clip != resolvedClip)
            {
                if (AudioManager.HasInstance)
                {
                    activeWalkAudioSource = AudioManager.Instance.PlayRedIgnisWalk(transform.position, walkSfx, targetPitch, loop: true);
                }
            }

            if (activeWalkAudioSource != null && activeWalkAudioSource.isPlaying)
            {
                activeWalkAudioSource.transform.position = transform.position;
                activeWalkAudioSource.pitch = targetPitch;
                if (AudioManager.HasInstance)
                {
                    activeWalkAudioSource.volume = AudioManager.Instance.VolRedIgnisWalk * AudioManager.Instance.EffectiveSfxMultiplier;
                }
            }
            return;
        }

        // File 1 bước ngắn -> phát theo chu kỳ bước chân
        StopTrackedSource(ref activeWalkAudioSource);
        float interval = AudioManager.HasInstance ? AudioManager.Instance.RedIgnisWalkFootstepInterval : 0.55f;
        float speedScale = Mathf.Clamp(walkAnimSpeed, 0.7f, 1.4f);
        walkAudioTimer -= dt * speedScale;
        if (walkAudioTimer <= 0f)
        {
            walkAudioTimer = interval;
            if (AudioManager.HasInstance)
            {
                AudioManager.Instance.PlayRedIgnisWalk(transform.position, walkSfx, 1.0f, loop: false);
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

            // Chống kẹt trên đầu Player: Nếu Boss nằm ngay phía trên Player (bán kính ngang < 1.3m)
            Transform pTarget = GetPlayerTarget();
            if (pTarget != null)
            {
                Vector3 toBoss = transform.position - pTarget.position;
                float yDiff = toBoss.y;
                toBoss.y = 0f;
                float horizDist = toBoss.magnitude;

                if (horizDist < 1.3f)
                {
                    Vector3 slideDir = (horizDist > 0.05f) ? toBoss.normalized : -transform.forward;
                    // Nếu Boss đang ở trên đầu Player (y cao hơn), trượt mạnh ra ngoài để rơi xuống đất ngay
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

        lastUsedSkillIndex = attackIndex; // Ghi nhớ chiêu vừa dùng để khóa không cho dùng lặp lại liên tiếp
        SyncCooldownMax();
        skillCooldownTimers[attackIndex] = skillCooldownMax[attackIndex];

        switch (attackIndex)
        {
            case 0:
                currentAttackRoutine = StartCoroutine(AttackSlashRoutine());
                break;
            case 1:
                currentAttackRoutine = StartCoroutine(HorizontalSlashRoutine());
                break;
            case 2:
                currentAttackRoutine = StartCoroutine(JumpAttackRoutine());
                break;
            case 3:
                currentAttackRoutine = StartCoroutine(ComboAttackRoutine());
                break;
            case 4:
                currentAttackRoutine = StartCoroutine(Attack5Routine());
                break;
        }

        pendingForceTimingMixup = null;
    }

    /// <summary>
    /// Kiểm tra xem chiêu thức hiện tại có kích hoạt Timing Mixup (giữ nhịp đòn lấy đà) hay không.
    /// Loại trừ Chiêu 1 (AttackSlash - index 0), Chiêu 3 (JumpAttack - index 2), Chiêu 5 (Attack5 - index 4), và Chiêu 2 nếu tắt applyTimingMixupToHorizontalSlash.
    /// </summary>
    public bool ShouldApplyTimingMixup(int attackIndex)
    {
        // Loại trừ Chiêu 1 (Attack Slash - index 0), Chiêu 3 (Jump Attack - index 2) và Chiêu 5 (Attack 5 - index 4)
        if (attackIndex == 0 || attackIndex == 2 || attackIndex == 4) return false;
        if (attackIndex == 1 && !applyTimingMixupToHorizontalSlash) return false;
        if (!enableTimingMixup) return false;
        if (timingMixupChance <= 0f) return false;

        // Nếu Agent chọn đánh thường tức thì (forceMixup = false)
        if (pendingForceTimingMixup.HasValue && !pendingForceTimingMixup.Value)
        {
            return false;
        }

        // Random ngẫu nhiên lúc có lúc không theo tỷ lệ cài đặt Inspector (mặc định 0.5 = 50%)
        return Random.value <= timingMixupChance;
    }

    /// <summary>
    /// Sinh thời gian khựng giữ nhịp ngẫu nhiên trong khoảng [minHoldDuration, maxHoldDuration] (mặc định 0.5s - 0.8s)
    /// </summary>
    public float GetRandomHoldDuration(int attackIndex)
    {
        if (!ShouldApplyTimingMixup(attackIndex)) return 0f;
        return Random.Range(minHoldDuration, maxHoldDuration);
    }

    /// <summary>
    /// Coroutine hỗ trợ giữ nhịp lấy đà: chạy tự nhiên windupWaitTime rồi khựng lại trong holdTime, sau đó trả tốc độ về 1.0f.
    /// </summary>
    private IEnumerator HoldWindupRoutine(float holdTime)
    {
        if (holdTime <= 0f) yield break;

        // 1. Chờ hoạt ảnh chạy tự nhiên để vung kiếm lên đỉnh lấy đà
        if (windupWaitTime > 0f)
        {
            yield return new WaitForSeconds(windupWaitTime);
        }

        try
        {
            // 2. Khựng lại giữ thế (đóng băng hoặc chạy siêu chậm)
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
            // 3. Luôn bảo đảm trả lại tốc độ 1.0f bình thường
            if (anim != null) anim.speed = 1.0f;
        }
    }

    // ==========================================
    // KỸ NĂNG 1: ATTACK SLASH RI (CHÉM DỌC + VFX BAY DỌC)
    // ==========================================
    private IEnumerator AttackSlashRoutine()
    {
        isAttacking = true;
        desiredMoveInput = Vector2.zero;
        StopTrackedSource(ref activeWalkAudioSource);
        if ((isSwordBuffActive || previewFlameAlwaysOn || autoIgniteSwordOnAttack) && weaponFlame != null) weaponFlame.Ignite();
        if (anim != null) anim.SetTrigger(AttackSlashHash);

        // 1. NGAY TỪ ĐẦU CHIÊU: BẬT VỆT KIẾM TỨC THÌ (lấy đà & vung kiếm đều có vệt)
        SetSwordTrailActive(true);

        // Xoay nhẹ hướng về player trong giai đoạn lấy đà theo attackSlashDelay
        Transform target = GetPlayerTarget();
        float elapsed = 0f;
        bool slashSfxPlayed = false;
        float sfxTriggerTime = Mathf.Max(0f, attackSlashDelay - attackSlashSfxLeadTime);

        while (elapsed < attackSlashDelay)
        {
            elapsed += Time.deltaTime;
            if (target != null) SmoothFaceTarget(target, facePlayerSpeed * 1.5f);

            if (!slashSfxPlayed && elapsed >= sfxTriggerTime)
            {
                slashSfxPlayed = true;
                Vector3 sfxPos = slashSpawnPoint != null ? slashSpawnPoint.position : (transform.position + transform.forward * 1.5f);
                PlayTrackedBossSfx(attackSlashSfx, sfxPos, am => am.PlayRedIgnisSkill1(sfxPos, attackSlashSfx), ref activeSkillAudioSource, stopPreviousSlot: true);
            }
            yield return null;
        }

        if (!slashSfxPlayed)
        {
            Vector3 sfxPos = slashSpawnPoint != null ? slashSpawnPoint.position : (transform.position + transform.forward * 1.5f);
            PlayTrackedBossSfx(attackSlashSfx, sfxPos, am => am.PlayRedIgnisSkill1(sfxPos, attackSlashSfx), ref activeSkillAudioSource, stopPreviousSlot: true);
        }

        // 2. Phóng đường kiếm bay dọc (+10 sát thương nếu đã thức tỉnh kiếm lửa sau 50% máu)
        GameObject impactToUse = (attackSlashImpactVfxPrefab != null) ? attackSlashImpactVfxPrefab : slashImpactVfxPrefab;
        float finalDmg = attackSlashDamage + (isSwordBuffActive ? swordEnrageBonusDamage : 0f);
        SpawnFlyingSlash(verticalSlashPrefab, attackSlashTiltAngle, finalDmg, attackSlashProjectileSpeed, impactToUse, attackSlashHeightOffset, attackSlashMaxDistance, attackSlashKnockback);

        // Giai đoạn vung kiếm bổ chạm đất
        float activeSwingDuration = 0.45f;
        yield return new WaitForSeconds(activeSwingDuration);

        // Dứt đòn bổ: Tắt vệt kiếm (vệt chém tan biến tự nhiên trong 0.16s)
        SetSwordTrailActive(false);

        float remainingDuration = Mathf.Max(0.05f, attackSlashTotalDuration - attackSlashDelay - activeSwingDuration);
        yield return new WaitForSeconds(remainingDuration);
        yield return StartCoroutine(WaitOutAnimatorState("AttackSlashRI", 0.45f));

        FinishAttack();
    }

    // ==========================================
    // KỸ NĂNG 2: HORIZONTAL SLASH RI (CHÉM NGANG + VFX BAY NGANG)
    // ==========================================
    private IEnumerator HorizontalSlashRoutine()
    {
        isAttacking = true;
        desiredMoveInput = Vector2.zero;
        StopTrackedSource(ref activeWalkAudioSource);
        if ((isSwordBuffActive || previewFlameAlwaysOn || autoIgniteSwordOnAttack) && weaponFlame != null) weaponFlame.Ignite();
        if (anim != null) anim.SetTrigger(HorizontalSlashHash);

        // 1. NGAY TỪ ĐẦU CHIÊU: BẬT VỆT KIẾM TỨC THÌ
        SetSwordTrailActive(true);

        // Chờ bắt đầu vào state trước khi HoldWindup để đồng hồ clip chính xác tuyệt đối
        float enterTimeout = 0.30f;
        while (enterTimeout > 0f && !TryGetRedIgnisClipElapsedSeconds("HorizontalSlashRI", 3.0f, out _))
        {
            enterTimeout -= Time.deltaTime;
            yield return null;
        }

        // Timing Mixup (Khựng lấy đà 0.5s - 0.8s cho Chiêu 2)
        float holdTime = GetRandomHoldDuration(1);
        if (holdTime > 0f)
        {
            yield return StartCoroutine(HoldWindupRoutine(holdTime));
        }

        Transform target = GetPlayerTarget();
        float clipElapsed = 0f;
        bool enteredHoriz = TryGetRedIgnisClipElapsedSeconds("HorizontalSlashRI", 3.0f, out float initialElapsed);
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
            safetyTimer += Time.deltaTime;
            if (TryGetRedIgnisClipElapsedSeconds("HorizontalSlashRI", 3.0f, out float animElapsed))
            {
                enteredHoriz = true;
                clipElapsed = Mathf.Max(clipElapsed, animElapsed);
            }
            else if (!enteredHoriz)
            {
                clipElapsed += Time.deltaTime;
            }
            else
            {
                break;
            }

            if (target != null) SmoothFaceTarget(target, facePlayerSpeed * 1.5f);

            if (!sfxPlayed && clipElapsed >= sfxTargetTime)
            {
                sfxPlayed = true;
                Vector3 sfxPos = slashSpawnPoint != null ? slashSpawnPoint.position : (transform.position + transform.forward * 1.5f);
                PlayTrackedBossSfx(horizontalSlashSfx, sfxPos, am => am.PlayRedIgnisSkill2(sfxPos, horizontalSlashSfx), ref activeSkillAudioSource, stopPreviousSlot: true);
            }
            yield return null;
        }

        if (!sfxPlayed)
        {
            Vector3 sfxPos = slashSpawnPoint != null ? slashSpawnPoint.position : (transform.position + transform.forward * 1.5f);
            PlayTrackedBossSfx(horizontalSlashSfx, sfxPos, am => am.PlayRedIgnisSkill2(sfxPos, horizontalSlashSfx), ref activeSkillAudioSource, stopPreviousSlot: true);
        }

        // 2. Phóng đường kiếm bay ngang (+10 sát thương nếu đã thức tỉnh kiếm lửa sau 50% máu)
        GameObject impactToUse = (horizontalSlashImpactVfxPrefab != null) ? horizontalSlashImpactVfxPrefab : slashImpactVfxPrefab;
        float finalDmg = horizontalSlashDamage + (isSwordBuffActive ? swordEnrageBonusDamage : 0f);
        SpawnFlyingSlash(horizontalSlashPrefab, horizontalSlashTiltAngle, finalDmg, horizontalSlashProjectileSpeed, impactToUse, horizontalSlashHeightOffset, horizontalSlashMaxDistance, horizontalSlashKnockback);

        float activeSwingDuration = 0.45f;
        yield return new WaitForSeconds(activeSwingDuration);

        // Dứt đòn quét ngang: Tắt vệt kiếm
        SetSwordTrailActive(false);

        float remainingDuration = Mathf.Max(0.05f, horizontalSlashTotalDuration - fireTargetTime - activeSwingDuration);
        yield return new WaitForSeconds(remainingDuration);
        yield return StartCoroutine(WaitOutAnimatorState("HorizontalSlashRI", 0.45f));

        FinishAttack();
    }

    private void SpawnSwordSwingArc(GameObject swingPrefab, float tiltAngle, float heightOffset = 0f)
    {
        if (swingPrefab == null) return;

        Vector3 spawnPos = (slashSpawnPoint != null) 
            ? slashSpawnPoint.position + Vector3.up * heightOffset 
            : transform.position + transform.forward * 1.2f + Vector3.up * (1.4f + heightOffset);

        Quaternion spawnRot = Quaternion.LookRotation(transform.forward) * Quaternion.Euler(0f, 0f, tiltAngle);
        GameObject arc = Instantiate(swingPrefab, spawnPos, spawnRot);
        Destroy(arc, 1.5f);
    }

    private void SpawnFlyingSlash(GameObject projectilePrefab, float tiltAngle, float slashDmg, float projSpeed, GameObject impactPrefab, float heightOffset = 0f, float maxDistance = 0f, float knockback = -1f)
    {
        if (projectilePrefab == null) return;

        Vector3 spawnPos = (slashSpawnPoint != null) 
            ? slashSpawnPoint.position 
            : transform.position + transform.forward * 1.4f + Vector3.up * 1.5f;
        spawnPos += Vector3.up * heightOffset;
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

        Quaternion spawnRot = Quaternion.LookRotation(fireDirection) * Quaternion.Euler(0f, 0f, tiltAngle);
        GameObject proj = Instantiate(projectilePrefab, spawnPos, spawnRot);
        RedIgnisSlashProjectile slash = proj.GetComponent<RedIgnisSlashProjectile>();
        if (slash != null)
        {
            slash.Damage = slashDmg;
            if (knockback >= 0f) slash.Knockback = knockback;
            if (impactPrefab != null) slash.HitVfxPrefab = impactPrefab;
            slash.PierceTargets = true; // Sóng kiếm bay xuyên qua mục tiêu gây sát thương, chỉ biến mất khi đụng tường
            slash.SetFireSlashAudio(fireSlashSfx);
            slash.Launch(transform, fireDirection, projSpeed, tiltAngle, maxDistance);
        }
    }

    private float ComputeJumpDistanceToTarget(float targetDist)
    {
        float stopOffset = Mathf.Max(0.5f, jumpStopOffset);
        float maxLeap = Mathf.Max(0f, jumpLeapDistance);
        return (targetDist > stopOffset) ? Mathf.Min(targetDist - stopOffset, maxLeap) : 0f;
    }

    // ==========================================
    // KỸ NĂNG 3: JUMP ATTACK RI (NHẢY TỚI DẬM ĐẤT CHÉM NGANG)
    // ==========================================
    private IEnumerator JumpAttackRoutine()
    {
        isAttacking = true;
        desiredMoveInput = Vector2.zero;
        StopTrackedSource(ref activeWalkAudioSource);
        if ((isSwordBuffActive || previewFlameAlwaysOn || autoIgniteSwordOnAttack) && weaponFlame != null) weaponFlame.Ignite();
        if (anim != null) anim.SetTrigger(JumpAttackHash);

        // 1. NGAY TỪ ĐẦU CHIÊU NHẢY: BẬT VỆT KIẾM TỨC THÌ
        SetSwordTrailActive(true);

        // Giai đoạn nhún người lấy đà (Windup) trên sàn: Boss liên tục xoay mặt theo sát hướng Player
        // Hoạt cảnh JumpAttackRI nhún chân chuẩn bị bật nhảy trong 0.30s đầu clip
        float takeoffDelay = Mathf.Max(0.1f, jumpAttackWindupDelay);
        float windupTimer = 0f;
        while (windupTimer < takeoffDelay)
        {
            windupTimer += Time.deltaTime;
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

        // Chiêu 3 (1/2): Âm thanh khi bật nhảy lên không trung
        PlayTrackedBossSfx(jumpAttackStartSfx, transform.position, am => am.PlayRedIgnisSkill3Start(transform.position, jumpAttackStartSfx), ref activeSkillAudioSource, stopPreviousSlot: true);

        // Tính thời gian bay theo tốc độ jumpLeapSpeed (m/s) và tối thiểu jumpAttackLeapDuration
        float horizontalFlightDist = Vector2.Distance(
            new Vector2(startPos.x, startPos.z),
            new Vector2(targetLandingPos.x, targetLandingPos.z));
        float speedDuration = (jumpLeapSpeed > 0.1f) ? (horizontalFlightDist / jumpLeapSpeed) : jumpAttackLeapDuration;
        float leapDuration = Mathf.Max(0.65f, speedDuration);

        // ĐỒNG BỘ HOẠT ẢNH & ĐÁP ĐẤT:
        // Trong clip JumpAttackRI: cất cánh lúc 0.30s và cắm kiếm tiếp đất lúc 1.05s (quãng bay trong clip = 0.75s).
        // Tự động điều chỉnh anim.speed trong lúc bay để nhát chém chạm đất ĐÚNG VÀO THỜI ĐIỂM TIẾP ĐẤT,
        // triệt tiêu hoàn toàn lỗi vung chém trên không trước khi chạm sàn!
        // Giới hạn max 1.25x để hoạt ảnh luôn giữ được độ đầm chắc, uy lực chuẩn Souls-like, không bao giờ bị tua nhanh quá mức.
        float flightAnimLength = 0.75f;
        float dynamicAnimSpeed = Mathf.Clamp(flightAnimLength / leapDuration, 0.45f, 1.25f);
        if (anim != null) anim.speed = dynamicAnimSpeed;

        bool impactSfxPlayed = false;
        float impactSfxTriggerTime = Mathf.Max(0.05f, leapDuration - jumpAttackImpactSfxLeadTime);
        Vector3 estimatedSlamPoint = targetLandingPos + transform.forward * stopOffset + Vector3.up * jumpImpactHeightOffset;

        try
        {
            float leapTimer = 0f;
            while (leapTimer < leapDuration)
            {
                leapTimer += Time.deltaTime;
                float t = Mathf.Clamp01(leapTimer / leapDuration);
                Vector3 currentPos = Vector3.Lerp(startPos, targetLandingPos, t);

                // Đường cong nhảy parabol nhấc bổng theo jumpAttackApexHeight
                float arcHeight = Mathf.Sin(t * Mathf.PI) * jumpAttackApexHeight;
                currentPos.y = Mathf.Lerp(startPos.y, targetLandingPos.y, t) + arcHeight;

                transform.position = currentPos;

                if (!impactSfxPlayed && leapTimer >= impactSfxTriggerTime)
                {
                    impactSfxPlayed = true;
                    PlayTrackedBossSfx(jumpAttackImpactSfx, estimatedSlamPoint, am => am.PlayRedIgnisSkill3End(estimatedSlamPoint, jumpAttackImpactSfx), ref activeSkillAudioSource, stopPreviousSlot: true);
                }
                yield return null;
            }
        }
        finally
        {
            // Luôn hoàn trả tốc độ hoạt cảnh về 1.0f bình thường khi đáp đất hoặc bị ngắt chiêu
            if (anim != null) anim.speed = 1.0f;
            if (characterController != null) characterController.enabled = true;
        }

        // Chạm đất dậm kiếm: Đặt đúng vị trí mặt sàn
        transform.position = targetLandingPos;
        if (characterController != null)
        {
            characterController.Move(Vector3.down * 0.15f);
        }
        verticalVelocity = groundedGravity;

        // Điểm nổ dậm kiếm nằm ngay trước mặt Boss theo jumpStopOffset (ngay vị trí lưỡi kiếm cắm xuống mặt Player)
        Vector3 slamPoint = transform.position + transform.forward * stopOffset + Vector3.up * jumpImpactHeightOffset;

        // Chiêu 3 (2/2): Dự phòng nếu thời gian bay quá ngắn chưa kịp kích hoạt trong vòng lặp bay
        if (!impactSfxPlayed)
        {
            PlayTrackedBossSfx(jumpAttackImpactSfx, slamPoint, am => am.PlayRedIgnisSkill3End(slamPoint, jumpAttackImpactSfx), ref activeSkillAudioSource, stopPreviousSlot: true);
        }

        // Spawn VFX dậm đất nổ lan
        if (jumpImpactVfxPrefab != null)
        {
            Instantiate(jumpImpactVfxPrefab, slamPoint, Quaternion.identity);
        }

        // Gây sát thương AoE diện rộng (+10 sát thương nếu đã thức tỉnh kiếm lửa sau 50% máu)
        float finalJumpDmg = jumpAttackDamage + (isSwordBuffActive ? swordEnrageBonusDamage : 0f);
        DealAreaDamage(slamPoint, jumpAttackRadius, finalJumpDmg, jumpAttackKnockback);

        // Sau khi hoàn thành cú dậm chém đất: Tắt vệt kiếm (vệt tự động fade tan mượt)
        SetSwordTrailActive(false);

        yield return new WaitForSeconds(jumpAttackRecoveryDuration);
        yield return StartCoroutine(WaitOutAnimatorState("JumpAttackRI", 0.45f));

        FinishAttack();
    }

    // ==========================================
    // KỸ NĂNG 4: COMBO ATTACK RI (CHÉM LIÊN TỤC 4 NHÁT)
    // ==========================================
    private IEnumerator ComboAttackRoutine()
    {
        isAttacking = true;
        desiredMoveInput = Vector2.zero;
        StopTrackedSource(ref activeWalkAudioSource);
        if ((isSwordBuffActive || previewFlameAlwaysOn || autoIgniteSwordOnAttack) && weaponFlame != null) weaponFlame.Ignite();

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

        // Timing Mixup (Khựng nhát chém đầu tiên 0.5s - 0.8s cho Chiêu 4)
        float comboHold = GetRandomHoldDuration(3);
        if (comboHold > 0f)
        {
            yield return StartCoroutine(HoldWindupRoutine(comboHold));
        }

        if (comboHitTimers == null || comboHitTimers.Length == 0)
        {
            comboHitTimers = new float[] { 0.40f, 0.95f, 1.55f, 2.20f };
        }

        float lungePerHit = (comboLungeDistance > 0.01f) ? comboLungeDistance : 0.55f;
        AudioClip[] comboOverrides = new AudioClip[] { comboHit1Sfx, comboHit2Sfx, comboHit3Sfx, comboHit4Sfx };

        float lastTime = 0f;
        for (int hit = 0; hit < comboHitTimers.Length; hit++)
        {
            float targetTime = comboHitTimers[hit];
            float holdAdvanced = (hit == 0 && comboHold > 0f) ? (windupWaitTime + comboHold * holdAnimationSpeed) : 0f;
            float waitDelta = (hit == 0 && comboHold > 0f)
                ? Mathf.Max(0.01f, targetTime - holdAdvanced)
                : Mathf.Max(0.01f, targetTime - lastTime);
            lastTime = targetTime;

            int capturedHit = hit;
            AudioClip overrideClip = hit < comboOverrides.Length ? comboOverrides[hit] : null;
            float sfxTriggerOffset = Mathf.Max(0f, waitDelta - comboSlashSfxLeadTime);
            bool hitSfxPlayed = false;

            // Vừa xoay mặt bám theo Player vừa bước lướt tới trước mượt mà theo từng nhát chém
            float elapsed = 0f;
            float lungeSpeed = lungePerHit / waitDelta;
            while (elapsed < waitDelta)
            {
                float dt = Time.deltaTime;
                elapsed += dt;

                if (!hitSfxPlayed && elapsed >= sfxTriggerOffset)
                {
                    hitSfxPlayed = true;
                    Vector3 slashPos = transform.position + transform.forward * 1.4f + Vector3.up * 1.1f;
                    PlayTrackedBossSfx(overrideClip, slashPos, am => am.PlayRedIgnisSkill4Hit(capturedHit, slashPos, overrideClip), ref activeSkillAudioSource, stopPreviousSlot: true);
                }

                Transform p = GetPlayerTarget();
                if (p != null) SmoothFaceTarget(p, 180f);

                // Di chuyển vị trí thật của Boss tới trước bằng CharacterController (không xuyên tường/người)
                MoveGroundWithBounds(transform.forward * lungeSpeed, dt);

                yield return null;
            }

            if (!hitSfxPlayed)
            {
                Vector3 slashPos = transform.position + transform.forward * 1.4f + Vector3.up * 1.1f;
                PlayTrackedBossSfx(overrideClip, slashPos, am => am.PlayRedIgnisSkill4Hit(capturedHit, slashPos, overrideClip), ref activeSkillAudioSource, stopPreviousSlot: true);
            }

            // Gây sát thương nhát chém quét trước mặt (+10 sát thương nếu đã thức tỉnh kiếm lửa sau 50% máu)
            float finalComboDmg = comboHitDamage + (isSwordBuffActive ? swordEnrageBonusDamage : 0f);
            float hitKnockback = (hit == comboHitTimers.Length - 1) ? comboFinisherKnockback : comboHitKnockback;
            DealAreaDamage(transform.position + transform.forward * 1.5f + Vector3.up * 1.0f, comboHitRadius, finalComboDmg, hitKnockback);
        }

        // Dứt toàn bộ 4 nhát chém combo: Tắt vệt kiếm
        SetSwordTrailActive(false);

        // Chờ hoàn tất trọn vẹn clip ComboAttackRI (3.63s) để chuyển tiếp mượt mà vào IdleRI mà không bị giật
        float remainingDuration = Mathf.Max(comboRecoveryDuration, 3.633f - lastTime);
        yield return new WaitForSeconds(remainingDuration);
        yield return StartCoroutine(WaitOutAnimatorState("ComboAttackRI", 0.45f));

        FinishAttack();
    }

    // ==========================================
    // KỸ NĂNG 5: ATTACK 5 RI (ĐƯA TAY LÊN NHANH -> CHÉM BỔ XUỐNG ĐẤT NỔ AOE - PHÍM 5)
    // ==========================================
    private IEnumerator Attack5Routine()
    {
        isAttacking = true;
        desiredMoveInput = Vector2.zero;
        if ((isSwordBuffActive || previewFlameAlwaysOn || autoIgniteSwordOnAttack) && weaponFlame != null) weaponFlame.Ignite();

        // 1. Xoay mặt thẳng về phía Player ngay khi bắt đầu chiêu
        Transform initialTarget = GetPlayerTarget();
        if (initialTarget != null)
        {
            Vector3 toTarget = initialTarget.position - transform.position;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.LookRotation(toTarget.normalized);
            }
        }

        if (anim != null)
        {
            anim.ResetTrigger(Attack5Hash);
            anim.SetTrigger(Attack5Hash);
        }

        // Bật vệt kiếm cho toàn bộ pha vung kiếm bổ xuống
        SetSwordTrailActive(true);

        float windupSpeed = Mathf.Clamp(attack5WindupAnimSpeed, 0.5f, 3.0f);
        float windupClipDur = Mathf.Max(0.05f, attack5WindupDelay);
        float windupRealDur = windupClipDur / windupSpeed;
        float impactClipDur = Mathf.Max(0.05f, attack5ImpactDelay);
        float totalStrikeRealTime = windupRealDur + impactClipDur;
        float lungeSpeed = (totalStrikeRealTime > 0.01f) ? (Mathf.Max(0f, attack5LungeDistance) / totalStrikeRealTime) : 0f;

        try
        {
            // Pha 1: Tua nhanh đoạn đầu đưa tay lên lấy đà (xoay bám hướng Player & bước áp sát)
            if (anim != null) anim.speed = windupSpeed;
            float elapsed = 0f;
            while (elapsed < windupRealDur)
            {
                float dt = Time.deltaTime;
                elapsed += dt;
                float tWindup = Mathf.Clamp01(elapsed / windupRealDur);
                float activeOffset = Mathf.Lerp(0f, attack5FacingOffset * 0.35f, tWindup);
                StepAttack5Approach(lungeSpeed, dt, activeOffset);
                yield return null;
            }

            // Pha 2: Trả tốc độ 1.0x cho cú vung chém bổ xuống, xoay mặt bù góc nghiêng thân để chém thẳng vào Player
            if (anim != null) anim.speed = 1.0f;

            Vector3 cleaveAudioPos = transform.position + GetFlatDirectionToPlayer() * Mathf.Max(0.5f, attack5ImpactForwardOffset) + Vector3.up * 1.0f;
            PlayTrackedBossSfx(skill5Sfx, cleaveAudioPos, am => am.PlayRedIgnisSkill5(cleaveAudioPos, skill5Sfx), ref activeSkillAudioSource, stopPreviousSlot: true);

            elapsed = 0f;
            while (elapsed < impactClipDur)
            {
                float dt = Time.deltaTime;
                elapsed += dt;
                float tCleave = Mathf.Clamp01(elapsed / impactClipDur);
                float activeOffset = Mathf.Lerp(attack5FacingOffset * 0.35f, attack5FacingOffset, tCleave);
                StepAttack5Approach(lungeSpeed, dt, activeOffset);
                yield return null;
            }
        }
        finally
        {
            if (anim != null) anim.speed = 1.0f;
        }

        // Khóa thẳng hướng mặt vào Player tại khoảnh khắc bổ kiếm chạm đất
        Vector3 strikeDir = GetFlatDirectionToPlayer();
        Transform strikeTarget = GetPlayerTarget();
        if (strikeTarget != null)
        {
            Quaternion strikeRot = Quaternion.LookRotation(strikeDir);
            if (Mathf.Abs(attack5FacingOffset) > 0.01f)
            {
                strikeRot *= Quaternion.Euler(0f, attack5FacingOffset, 0f);
            }
            transform.rotation = strikeRot;
        }

        // Khoảnh khắc lưỡi kiếm bổ chạm đất: Spawn VFX nổ AoE & gây sát thương diện rộng ngay trước mặt Player
        Vector3 slamPoint = transform.position + strikeDir * Mathf.Max(0.5f, attack5ImpactForwardOffset) + Vector3.up * attack5ImpactHeightOffset;
        GameObject impactVfx = (attack5ImpactVfxPrefab != null) ? attack5ImpactVfxPrefab : jumpImpactVfxPrefab;
        if (impactVfx != null)
        {
            Instantiate(impactVfx, slamPoint, Quaternion.identity);
        }

        float finalDmg = attack5Damage + (isSwordBuffActive ? swordEnrageBonusDamage : 0f);
        DealAreaDamage(slamPoint, attack5HitRadius, finalDmg, 3.0f);

        // Giữ vệt kiếm thêm 0.22s ở cuối cú chém rồi tắt để vệt tan mượt
        const float followThroughTrail = 0.22f;
        yield return new WaitForSeconds(followThroughTrail);
        SetSwordTrailActive(false);

        // Pha hồi phục: giữ hướng quay mặt về phía Player và trả dần góc bù về 0 để khớp mượt vào IdleRI
        float remainingDuration = Mathf.Max(0.1f, attack5TotalDuration - windupClipDur - impactClipDur - followThroughTrail);
        float recoveryElapsed = 0f;
        while (recoveryElapsed < remainingDuration)
        {
            recoveryElapsed += Time.deltaTime;
            float tRec = Mathf.Clamp01(recoveryElapsed / remainingDuration);
            float activeOffset = Mathf.Lerp(attack5FacingOffset, 0f, tRec);
            Transform recTarget = GetPlayerTarget();
            if (recTarget != null)
            {
                SmoothFaceTargetWithOffset(recTarget, facePlayerSpeed * 2.0f, activeOffset);
            }
            yield return null;
        }
        yield return StartCoroutine(WaitOutAnimatorState("Attack5RI", 0.45f));

        // Bảo đảm kết thúc chiêu luôn hướng thẳng về Player
        Transform endTarget = GetPlayerTarget();
        if (endTarget != null)
        {
            SmoothFaceTargetWithOffset(endTarget, facePlayerSpeed * 3.0f, 0f);
        }

        FinishAttack();
    }

    private Vector3 GetFlatDirectionToPlayer()
    {
        Transform p = GetPlayerTarget();
        if (p != null)
        {
            Vector3 dir = p.position - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.01f) return dir.normalized;
        }
        return transform.forward;
    }

    private void StepAttack5Approach(float lungeSpeed, float dt, float facingOffsetDeg)
    {
        Transform p = GetPlayerTarget();
        if (p != null) SmoothFaceTargetWithOffset(p, facePlayerSpeed * 2.5f, facingOffsetDeg);

        if (lungeSpeed <= 0.01f) return;

        // Chỉ bước lướt tới khi Player chưa đứng quá sát mặt Boss (luôn bước thẳng về phía Player)
        bool shouldStep = true;
        Vector3 moveDir = transform.forward;
        if (p != null)
        {
            Vector3 toP = p.position - transform.position;
            toP.y = 0f;
            float dist = toP.magnitude;
            if (dist <= 2.0f) shouldStep = false;
            else if (dist > 0.01f) moveDir = toP / dist;
        }

        if (shouldStep)
        {
            MoveGroundWithBounds(moveDir * lungeSpeed, dt);
        }
    }

    private void MoveGroundWithBounds(Vector3 horizontalVelocity, float dt)
    {
        Vector3 moveVelocity = horizontalVelocity;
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
    }

    /// <summary>
    /// Kết thúc chuỗi đòn tấn công và kích hoạt Nhịp nghỉ Combat Pacing (random 3.0s - 3.5s)
    /// </summary>
    private void FinishAttack()
    {
        StopTrackedSource(ref activeSkillAudioSource);
        isAttacking = false;
        if (anim != null) anim.speed = 1.0f;
        if (!isSwordBuffActive && !previewFlameAlwaysOn && weaponFlame != null) weaponFlame.Extinguish();
        currentAttackRoutine = null;
        float minPacing = Mathf.Max(0f, Mathf.Min(attackPacingMinInterval, attackPacingInterval));
        float maxPacing = Mathf.Max(minPacing, attackPacingInterval);
        currentAttackPacingDuration = Random.Range(minPacing, maxPacing);
        nextAttackAllowedTime = Time.time + currentAttackPacingDuration;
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
                    Debug.Log($"<color=orange>[Red Ignis Damage]</color> Trúng đòn gây {dmg} sát thương{(isSwordBuffActive ? " (+10 Buff Lửa)" : "")}!");
                }
            }
        }
    }

    // ==========================================
    // POISE & WEAKEN (SỨC BỀN & CHOÁNG)
    // ==========================================
    public void TakePoiseDamage(float poiseDamage)
    {
        if (isDead || isCastingSword) return;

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
        if (anim != null) anim.speed = 1.0f;
        if (!isSwordBuffActive && weaponFlame != null) weaponFlame.Extinguish(instant: true);
        if (currentAttackRoutine != null)
        {
            StopCoroutine(currentAttackRoutine);
            currentAttackRoutine = null;
        }

        // Poise 1/3: Tiếng kim loại vỡ ngay khi cạn thanh Poise
        PlayTrackedBossSfx(poiseBreakSfx, transform.position, am => am.PlayRedIgnisPoiseBreak(transform.position, poiseBreakSfx), ref activeSkillAudioSource);

        int frontHash = Animator.StringToHash("WeakenFrontRI");
        int backHash = Animator.StringToHash("WeakenBackRI");

        if (anim != null)
        {
            anim.ResetTrigger(WeakenHash);
            anim.SetTrigger(WeakenHash);
            anim.SetFloat(SpeedHash, 0f);
            anim.SetInteger(MoveTypeHash, 0);
        }

        Debug.Log("<color=yellow><b>[Red Ignis] POISE VỀ 0! VỠ THẾ (STAGGER)! Đang quỳ xuống (WeakenFrontRI) rồi đứng dậy (WeakenBackRI) tự động...</b></color>");

        // Khóa hoàn toàn di chuyển và trượt chân trong thời gian suy yếu
        desiredMoveInput = Vector2.zero;
        currentSmoothMoveInput = Vector2.zero;
        currentSmoothSpeed = 0f;

        bool kneelSfxPlayed = false;
        bool standUpVoicePlayed = false;

        if (anim != null)
        {
            // 1. Chờ Animator bắt đầu vào state WeakenFrontRI (tối đa 0.6s)
            float enterTimeout = 0.6f;
            while (enterTimeout > 0f && !isDead)
            {
                AnimatorStateInfo info = anim.GetCurrentAnimatorStateInfo(0);
                if (info.shortNameHash == frontHash || info.IsName("WeakenFrontRI"))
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

            // 2. Chờ Animator hoàn tất WeakenFrontRI và CHUYỂN SANG WeakenBackRI (tối đa 6.0s)
            float frontTimeout = 6.0f;
            float frontElapsed = 0f;
            while (frontTimeout > 0f && !isDead)
            {
                Vector3 gPos = GetGroundPosition(transform.position);
                transform.position = new Vector3(transform.position.x, gPos.y, transform.position.z);

                frontElapsed += Time.deltaTime;
                // Poise 2/3: Tiếng quỳ gối xuống đất trong pha WeakenFrontRI
                if (!kneelSfxPlayed && frontElapsed >= weakenKneelSfxDelay)
                {
                    kneelSfxPlayed = true;
                    PlayTrackedBossSfx(weakenKneelSfx, transform.position, am => am.PlayRedIgnisWeakenKneel(transform.position, weakenKneelSfx), ref activeSkillAudioSource);
                }

                AnimatorStateInfo info = anim.GetCurrentAnimatorStateInfo(0);
                // Đã chính thức vào WeakenBackRI
                if (info.shortNameHash == backHash || info.IsName("WeakenBackRI"))
                {
                    break;
                }

                frontTimeout -= Time.deltaTime;
                yield return null;
            }

            // 3. Khi đã ở trong WeakenBackRI, chờ cho đến khi động tác đứng dậy hoàn tất (tối đa 6.0s)
            float backTimeout = 6.0f;
            float backElapsed = 0f;
            float minStandUpTime = 0.3f; // Chờ ít nhất 0.3s để tránh thoát nhầm khi đang transition
            while (backTimeout > 0f && !isDead)
            {
                Vector3 gPos = GetGroundPosition(transform.position);
                transform.position = new Vector3(transform.position.x, gPos.y, transform.position.z);

                minStandUpTime -= Time.deltaTime;
                AnimatorStateInfo info = anim.GetCurrentAnimatorStateInfo(0);

                if (info.shortNameHash == backHash || info.IsName("WeakenBackRI"))
                {
                    backElapsed += Time.deltaTime;
                    // Poise 3/3: Câu thoại khi đứng dậy trong pha WeakenBackRI
                    if (!standUpVoicePlayed && backElapsed >= weakenStandUpVoiceDelay)
                    {
                        standUpVoicePlayed = true;
                        PlayTrackedBossSfx(weakenStandUpVoiceSfx, transform.position, am => am.PlayRedIgnisWeakenStandUp(transform.position, weakenStandUpVoiceSfx), ref activeSkillAudioSource);
                    }

                    // Khi Boss đã đứng thẳng lên (normalizedTime >= 0.70f), bắt đầu xoay mặt mượt mà về phía Player
                    // để khi kết thúc động tác và vào IdleRI hoàn toàn không bị giật xoay đột ngột
                    if (info.normalizedTime >= 0.70f && alwaysFacePlayer)
                    {
                        Transform target = GetPlayerTarget();
                        if (target != null)
                        {
                            SmoothFaceTarget(target, facePlayerSpeed * 0.75f);
                        }
                    }

                    // Khi WeakenBackRI đã hoàn tất 100% động tác đứng dậy
                    if (info.normalizedTime >= 1.0f)
                    {
                        break;
                    }
                }
                else if (minStandUpTime <= 0f)
                {
                    // Đã thoát hẳn sang state khác (ví dụ IdleRI) sau khi đứng dậy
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
                    PlayTrackedBossSfx(weakenKneelSfx, transform.position, am => am.PlayRedIgnisWeakenKneel(transform.position, weakenKneelSfx), ref activeSkillAudioSource);
                }
                if (!standUpVoicePlayed && timer >= weakenFrontDuration + weakenStandUpVoiceDelay)
                {
                    standUpVoicePlayed = true;
                    PlayTrackedBossSfx(weakenStandUpVoiceSfx, transform.position, am => am.PlayRedIgnisWeakenStandUp(transform.position, weakenStandUpVoiceSfx), ref activeSkillAudioSource);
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
        Debug.Log("<color=green>[Red Ignis] Đã hoàn tất Weaken và đứng dậy! Hồi đầy Poise (" + maxPoise + "/" + maxPoise + "), sẵn sàng tiếp tục chiến đấu ngay lập tức.</color>");
    }

    // ==========================================
    // GIAI ĐOẠN 50% MÁU: SWORD CASTING RI (NIỆM KIẾM LỬA & BUFF SÁT THƯƠNG)
    // ==========================================
    private void HandleOnHealthChanged(float cur, float max)
    {
        if (isDead || hasTriggeredSwordCasting) return;
        if (max > 0f && (cur / max) <= swordCastingHealthThreshold)
        {
            TriggerSwordCasting();
        }
    }

    /// <summary>
    /// Kích hoạt động tác niệm kiếm (SwordCastingRI) khi boss về dưới 50% máu:
    /// Boss đứng vào tư thế niệm kiếm, thanh kiếm bốc lửa rực rỡ và nhận buff +10 sát thương vĩnh viễn.
    /// </summary>
    public void TriggerSwordCasting()
    {
        if (hasTriggeredSwordCasting || isDead) return;
        hasTriggeredSwordCasting = true;

        if (swordCastingRoutine != null) StopCoroutine(swordCastingRoutine);
        swordCastingRoutine = StartCoroutine(SwordCastingRoutine());
    }

    private IEnumerator SwordCastingRoutine()
    {
        isCastingSword = true;
        isAttacking = true;
        desiredMoveInput = Vector2.zero;
        currentSmoothMoveInput = Vector2.zero;
        currentSmoothSpeed = 0f;
        currentActiveMoveType = 0;

        // Dừng đòn tấn công hoặc trạng thái suy yếu nếu đang diễn ra
        StopAllBossAudio();
        SetSwordTrailActive(false);
        if (currentAttackRoutine != null)
        {
            StopCoroutine(currentAttackRoutine);
            currentAttackRoutine = null;
        }
        if (weakenRoutine != null)
        {
            StopCoroutine(weakenRoutine);
            weakenRoutine = null;
            isWeakened = false;
        }

        // Hồi phục lại toàn bộ Poise
        currentPoise = maxPoise;
        onPoiseChanged?.Invoke(currentPoise, maxPoise);
        onStaminaChanged?.Invoke(currentPoise, maxPoise);

        // Kích hoạt hoạt ảnh SwordCastingRI & phát âm thanh 50% HP
        if (anim != null)
        {
            anim.SetFloat(SpeedHash, 0f);
            anim.SetInteger(MoveTypeHash, 0);
            anim.SetTrigger(SwordCastingHash);
        }
        PlayTrackedBossSfx(phase2TransitionSfx, transform.position, am => am.PlayRedIgnisPhase2(transform.position, phase2TransitionSfx), ref activeSkillAudioSource);

        Debug.Log("<color=red><b>[Red Ignis] MÁU DƯỚI 50%! THI TRIỂN ĐỘNG TÁC SwordCastingRI - THỨC TỈNH NGỌN LỬA KIẾM!</b></color>");

        // Hướng mặt nhẹ về phía Player khi bắt đầu niệm kiếm
        Transform target = GetPlayerTarget();
        if (target != null)
        {
            SmoothFaceTarget(target, facePlayerSpeed * 1.5f);
        }

        try
        {
            // Chờ đến thời điểm bốc cháy ngọn lửa
            float elapsed = 0f;
            while (elapsed < swordCastingIgniteDelay && !isDead)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }

            if (!isDead)
            {
                // BỐC CHÁY NGỌN LỬA VÀ KÍCH HOẠT BUFF +10 SÁT THƯƠNG VĨNH VIỄN
                isSwordBuffActive = true;
                if (weaponFlame != null)
                {
                    weaponFlame.Ignite();
                    Debug.Log("<color=orange><b>[Red Ignis] THANH KIẾM BỐC LỬA CUỒN CUỘN! Từ nay TẤT CẢ các đợt gây sát thương của Boss tăng thêm +10 sát thương!</b></color>");
                }

                // Chờ hoàn tất thời lượng động tác
                float remaining = Mathf.Max(0.1f, swordCastingTotalDuration - elapsed);
                yield return new WaitForSeconds(remaining);
            }
        }
        finally
        {
            if (!isDead && hasTriggeredSwordCasting && !isSwordBuffActive)
            {
                isSwordBuffActive = true;
                if (weaponFlame != null) weaponFlame.Ignite();
            }
            isCastingSword = false;
            isAttacking = false;
            swordCastingRoutine = null;
        }

        Debug.Log("<color=green>[Red Ignis] Đã hoàn tất SwordCastingRI! Tiếp tục chiến đấu với thanh kiếm rực lửa và +10 sát thương.</color>");
    }

    // ==========================================
    // SÁT THƯƠNG & CHỚP TRẮNG
    // ==========================================
    private void HandleOnTakeDamage(Vector3 hitPoint, Vector3 hitDirection, float knockback)
    {
        if (isDead) return;

        // 1. Tính sát thương Poise theo lực đòn đánh của Player (chuẩn combat Souls-like)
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

        if (!hasTriggeredSwordCasting && health != null)
        {
            if (health.CurrentHealth <= health.MaxHealth * swordCastingHealthThreshold)
            {
                TriggerSwordCasting();
            }
        }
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
        isCastingSword = false;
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
        if (swordCastingRoutine != null) StopCoroutine(swordCastingRoutine);
        if (weaponFlame != null) weaponFlame.Extinguish(instant: true);
        SetSwordTrailActive(false);
        if (weaponTrail != null) weaponTrail.ClearTrail();

        if (currentAttackRoutine != null) StopCoroutine(currentAttackRoutine);
        if (weakenRoutine != null) StopCoroutine(weakenRoutine);

        if (anim != null)
        {
            anim.speed = 1.0f;
            anim.SetTrigger(DeadHash);
        }

        PlayTrackedBossSfx(deathSfx, transform.position, am => am.PlayRedIgnisDead(transform.position, deathSfx), ref activeSkillAudioSource);

        if (characterController != null) characterController.enabled = false;
        Collider col = GetComponent<Collider>();
        if (col != null) col.enabled = false;

        OnBossDefeated?.Invoke();
        BossEncounterEvents.RaiseBossDefeated(this);

        // Thưởng EXP cho Player khi hạ gục Boss (chỉ cộng trong chế độ Dungeon thật, tránh lên cấp khi đang train Arena)
        if (BossArenaBoundsHelper.HasDungeonCampaign())
        {
            int currentFloor = GameManager.HasInstance ? GameManager.Instance.CurrentFloor : 1;
            int expToReward = InfiniteLabyrinth.Progression.DungeonDifficultyScaler.GetBossExpReward(currentFloor);
            if (InfiniteLabyrinth.Progression.PlayerProgression.HasInstance)
            {
                InfiniteLabyrinth.Progression.PlayerProgression.Instance.GainExp(expToReward);
                Debug.Log($"<color=gold>[RedIgnis Defeated]</color> 🏆 Người chơi nhận +{expToReward} EXP khi hạ gục Red Ignis (Tầng {currentFloor})!");
            }
        }
    }

    /// <summary>
    /// Hồi sinh Boss để bắt đầu hiệp đấu mới (Reset trạng thái chết, bật lại Collider/CharacterController, reset Animation và Cooldowns)
    /// </summary>
    public void Revive()
    {
        StopAllBossAudio();
        isDead = false;
        isAttacking = false;
        isWeakened = false;
        isCastingSword = false;
        hasTriggeredSwordCasting = false;
        isSwordBuffActive = false;
        if (flashCoroutine != null)
        {
            StopCoroutine(flashCoroutine);
            flashCoroutine = null;
        }
        BossHitFlashHelper.ResetFlash(allRenderers);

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
        if (swordCastingRoutine != null)
        {
            StopCoroutine(swordCastingRoutine);
            swordCastingRoutine = null;
        }

        if (weaponFlame != null) weaponFlame.Extinguish(instant: true);
        SetSwordTrailActive(false);
        if (weaponTrail != null) weaponTrail.ClearTrail();

        // Khôi phục Collider & CharacterController
        if (characterController != null) characterController.enabled = true;
        Collider col = GetComponent<Collider>();
        if (col != null) col.enabled = true;

        // Reset Animator
        if (anim != null)
        {
            anim.speed = 1.0f;
            anim.ResetTrigger(DeadHash);
            anim.ResetTrigger(WeakenHash);
            anim.ResetTrigger(SwordCastingHash);
            anim.ResetTrigger(AttackSlashHash);
            anim.ResetTrigger(HorizontalSlashHash);
            anim.ResetTrigger(JumpAttackHash);
            anim.ResetTrigger(ComboAttackHash);
            anim.ResetTrigger(Attack5Hash);
            anim.SetFloat(SpeedHash, 0f);
            anim.SetFloat(WalkSpeedHash, 1f);
            anim.SetInteger(MoveTypeHash, 0);
            anim.Play("IdleRI", 0, 0f);
        }

        // Reset Verlet cloth history để tránh giật bung áo khi hồi sinh / dịch chuyển
        clothMotion?.ResetClothPose();

        // Hồi phục Máu và Poise
        ApplyBossStats();
        if (health != null) health.Revive(bossMaxHealth);

        ResetAllCooldowns();
        CleanupResidualProjectiles();
    }

    /// <summary>
    /// Đặt lại toàn bộ thời gian hồi chiêu và nhịp nghỉ về 0 cho hiệp đấu mới
    /// </summary>
    public void ResetAllCooldowns()
    {
        if (skillCooldownTimers != null)
        {
            for (int i = 0; i < skillCooldownTimers.Length; i++)
            {
                skillCooldownTimers[i] = 0f;
            }
        }
        nextAttackAllowedTime = 0f;
        lastUsedSkillIndex = -1; // Reset trạng thái chống lặp chiêu cho hiệp mới
    }

    /// <summary>
    /// Dọn sạch các projectile kiếm bay còn tồn đọng trên sàn đấu
    /// </summary>
    public void CleanupResidualProjectiles()
    {
        RedIgnisSlashProjectile[] projectiles = FindObjectsByType<RedIgnisSlashProjectile>(FindObjectsSortMode.None);
        foreach (var p in projectiles)
        {
            if (p != null) Destroy(p.gameObject);
        }
    }

    public bool IsPhase2 => isSwordBuffActive;

    // ==========================================
    // TIỆN ÍCH & TRỢ GIÚP
    // ==========================================
    public bool IsBusy()
    {
        return isAttacking || isWeakened || isDead || isCastingSword || isCinematicStandby || isOpeningSequence;
    }

    public bool CanCastAttack(int index)
    {
        if (index < 0 || index >= skillCooldownTimers.Length) return false;
        // 1. Kiểm tra nhịp nghỉ Combat Pacing giữa các lần tung chiêu
        if (Time.time < nextAttackAllowedTime) return false;
        // 2. Chống lặp chiêu: Tuyệt đối không được dùng cùng 1 chiêu 2 lần liên tiếp
        if (index == lastUsedSkillIndex) return false;
        // 3. Kiểm tra cự ly tối thiểu cho Kỹ năng 3: Jump Attack chỉ được dùng khi ở xa Player
        if (index == 2)
        {
            Transform p = GetPlayerTarget();
            if (p != null)
            {
                float dist = Vector3.Distance(transform.position, p.position);
                if (dist < jumpAttackMinDistance) return false;
            }
        }
        // 4. Kiểm tra Cooldown riêng của chiêu
        return skillCooldownTimers[index] <= 0.01f;
    }

    public float GetCooldownNormalized(int index)
    {
        if (index < 0 || index >= skillCooldownTimers.Length) return 0f;
        // Nếu vừa dùng chiêu này -> Bị khóa chống lặp chiêu liên tiếp (trả về 1.0f cho Observation)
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

        var playerCc = FindFirstObjectByType<CharacterController>();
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

    private void SmoothFaceTarget(Transform target, float rotSpeed)
    {
        SmoothFaceTargetWithOffset(target, rotSpeed, 0f);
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
        // Bắt đầu dò từ vị trí cao hơn 3.5m để bắt sàn, bỏ qua Boss và Player
        RaycastHit[] hits = Physics.RaycastAll(pos + Vector3.up * 3.5f, Vector3.down, 12f, ~0, QueryTriggerInteraction.Ignore);
        float bestFloorY = pos.y;
        float minDiff = float.MaxValue;
        bool found = false;

        foreach (var hit in hits)
        {
            if (hit.transform.root == transform.root) continue; // Bỏ qua Boss
            if (pTarget != null && hit.transform.root == pTarget.root) continue; // Bỏ qua Player
            if (hit.collider.isTrigger) continue;

            // Mặt sàn hợp lệ phải có normal hướng lên (tránh va vào vách tường thẳng đứng)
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

    /// <summary>
    /// Vẽ vòng tròn phẳng trên mặt đất XZ trong Scene View để dễ quan sát phạm vi chiêu và cự ly AI.
    /// </summary>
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

        // 0. Đường ngắm khóa mục tiêu Player (Màu Tím Hồng / Magenta - chỉ đọc an toàn trong Edit Mode)
        Transform target = playerTarget;
        if (target == null && autoFindPlayer)
        {
            GameObject pObj = GameObject.FindWithTag("Player");
            if (pObj != null) target = pObj.transform;
        }

        if (target != null)
        {
            Gizmos.color = new Color(1f, 0.1f, 0.8f, 0.9f);
            Gizmos.DrawLine(start + Vector3.up * 1.5f, target.position + Vector3.up * 1.0f);
            Gizmos.DrawWireSphere(target.position + Vector3.up * 1.0f, 0.45f);
        }

        // 1. Kỹ năng 1 & 2: Sóng kiếm dọc (Vàng Cam) & Sóng kiếm ngang (Cam Đỏ)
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

        DrawFlyingSlashGizmo(baseSpawnPos, fireDir, attackSlashHeightOffset, Mathf.Max(0f, attackSlashMaxDistance), 0f, new Color(1f, 0.55f, 0f, 0.9f));
        DrawFlyingSlashGizmo(baseSpawnPos, fireDir, horizontalSlashHeightOffset, Mathf.Max(0f, horizontalSlashMaxDistance), 2.5f, new Color(1f, 0.25f, 0.1f, 0.9f));

        // 2. Kỹ năng 3: JumpAttack (Đường nhảy Vàng & Vòng nổ AoE Đỏ)
        float maxLeap = Mathf.Max(0f, jumpLeapDistance);
        float stopOffset = Mathf.Max(0.5f, jumpStopOffset);

        // Vòng cự ly tối thiểu của JumpAttack (Màu Vàng Cam): Ở trong vòng này sẽ bị cấm dùng Chiêu 3
        Gizmos.color = new Color(1f, 0.75f, 0.1f, 0.65f);
        DrawGroundCircle(groundCenter, jumpAttackMinDistance);

        Gizmos.color = Color.yellow;
        Vector3 jumpLandingMax = start + transform.forward * maxLeap;
        Gizmos.DrawLine(groundCenter, jumpLandingMax + Vector3.up * 0.08f);
        Gizmos.DrawWireSphere(jumpLandingMax, 0.45f);

        Vector3 slamMax = jumpLandingMax + transform.forward * stopOffset + Vector3.up * jumpImpactHeightOffset;
        Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.4f);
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

            Gizmos.color = new Color(1f, 0.35f, 0.1f, 0.85f);
            Gizmos.DrawLine(start + Vector3.up * 0.15f, liveLanding + Vector3.up * 0.15f);
            Gizmos.DrawWireSphere(liveSlam, jumpAttackRadius);
            DrawGroundCircle(new Vector3(liveSlam.x, groundCenter.y, liveSlam.z), jumpAttackRadius);
        }

        // 3. Kỹ năng 4: ComboAttack 4 nhát (Quãng lướt & Hitbox màu Xanh Cyan)
        float lungePerHit = (comboLungeDistance > 0.01f) ? comboLungeDistance : 0.55f;
        int hitCount = (comboHitTimers != null && comboHitTimers.Length > 0) ? comboHitTimers.Length : 4;
        Vector3 comboTotalEnd = start + transform.forward * (lungePerHit * hitCount);

        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(groundCenter, comboTotalEnd + Vector3.up * 0.08f);

        Gizmos.color = new Color(0.1f, 0.9f, 1f, 0.45f);
        for (int i = 0; i < hitCount; i++)
        {
            Vector3 hitCenter = start + transform.forward * (lungePerHit * (i + 1) + 1.5f) + Vector3.up * 1.0f;
            Gizmos.DrawWireSphere(hitCenter, comboHitRadius);
        }

        // 4. Kỹ năng 5: Attack5RI (Bổ kiếm AoE nặng - Màu Tím Đỏ)
        Vector3 a5Slam = start + transform.forward * (Mathf.Max(0f, attack5LungeDistance) + Mathf.Max(0.5f, attack5ImpactForwardOffset)) + Vector3.up * attack5ImpactHeightOffset;
        Gizmos.color = new Color(0.95f, 0.2f, 0.9f, 0.7f);
        Gizmos.DrawLine(groundCenter, new Vector3(a5Slam.x, groundCenter.y, a5Slam.z));
        Gizmos.DrawWireSphere(a5Slam, attack5HitRadius);
        DrawGroundCircle(new Vector3(a5Slam.x, groundCenter.y, a5Slam.z), attack5HitRadius);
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
                anim.Play("IdleRI", 0, 0f);
            }
        }
        else
        {
            if (characterController != null && !isDead) characterController.enabled = true;
            nextAttackAllowedTime = Time.time + 0.5f;
        }
    }

    public void SetFrozenForDebug(bool frozen)
    {
        enabled = !frozen;
        var nav = GetComponent<UnityEngine.AI.NavMeshAgent>();
        if (nav != null && nav.isOnNavMesh) nav.isStopped = frozen;
        var agent = GetComponent<RedIgnisAgent>();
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
