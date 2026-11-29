using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Events;
using InfiniteLabyrinth.Interaction;

public enum BoneForwardAxis
{
    AutoDetect = 0,
    ForwardZ = 1,
    BackNegativeZ = 2,
    UpY = 3,
    DownNegativeY = 4,
    RightX = 5,
    LeftNegativeX = 6,
    BossForward = 7
}

public class IceGolemController : MonoBehaviour, IBossEncounter
{
    public static event System.Action OnBossDefeated;
    [Header("=== THAM CHIẾU & DI CHUYỂN ===")]
    [Tooltip("Kéo đối tượng con IceGolemModel vào đây nếu script không tự tìm thấy")]
    public Animator anim;
    public float moveSpeed = 3.5f;
    public float rotationSpeed = 120f;
    public bool strafeMode = true;

    [Header("=== NỘI SUY DI CHUYỂN MƯỢT (SMOOTH LOCOMOTION ENGINE) ===")]
    [Tooltip("Gia tốc tăng tốc khi bắt đầu di chuyển (tránh giật cục khi đổi trạng thái)")]
    [SerializeField] private float moveAcceleration = 4.5f;
    [Tooltip("Gia tốc hãm tốc khi dừng lại (tránh dừng đột ngột)")]
    [SerializeField] private float moveDeceleration = 6.0f;
    [Tooltip("Thời gian damping làm mượt các tham số Animator (Speed, MoveX, MoveZ)")]
    [SerializeField] private float locomotionDampTime = 0.22f;

    // Biến nội suy chuyển động nội bộ
    private Vector2 desiredMoveInput = Vector2.zero;
    private Vector2 currentSmoothMoveInput = Vector2.zero;
    private float currentSmoothSpeed = 0f;
    private int currentActiveMoveType = 0;
    private float lastMoveCommandTime = -1f;
    private bool hasManualArrowInput = false;

    [Header("=== DEBUG TEST (CHỈ BẬT KHI TEST THỦ CÔNG) ===")]
    [Tooltip("Bật phím test thủ công (1-7, mũi tên, K). Tắt mặc định để tránh người chơi bấm nhầm khi chiến đấu")]
    [SerializeField] private bool enableDebugHotkeys = false;

    [Header("=== TẦNG 3 ÁNH SÁNG: HÀO QUANG BĂNG GIÁ (BOSS BODY LIGHT) ===")]
    [Tooltip("Bật đèn hào quang xanh băng tự thân bám theo thân Boss Ice Golem trong bóng tối")]
    [SerializeField] private bool enableBodyAuraLight = true;
    [SerializeField] private Color bodyAuraColor = new Color(0.25f, 0.75f, 1.0f);
    [SerializeField] private float bodyAuraRange = 16f;
    [SerializeField] private float bodyAuraIntensity = 3.0f;

    [Header("=== THỜI GIAN HỒI CHIÊU (COOLDOWNS) ===")]
    [Tooltip("Thời gian hồi chiêu Attack 1 (đấm thường)")]
    [SerializeField] private float attack1Cooldown = 15.0f;
    [Tooltip("Thời gian hồi chiêu GumoGumo (đấm đất liên hoàn)")]
    [SerializeField] private float gumoGumoCooldown = 15.0f;
    [Tooltip("Thời gian hồi chiêu Flame Breath (thổi lửa)")]
    [SerializeField] private float flameBreathCooldown = 15.0f;
    [Tooltip("Thời gian hồi chiêu Jump Attack (nhảy bổ vồ tới)")]
    [SerializeField] private float jumpAttackCooldown = 15.0f;
    [Tooltip("Thời gian hồi chiêu Run Attack (chạy húc tới - Nút 5)")]
    [SerializeField] private float runAttackCooldown = 15.0f;
    [Tooltip("Thời gian hồi chiêu AttackLT (combo 3 đòn - Nút 6)")]
    [SerializeField] private float attackLTCooldown = 15.0f;
    [Tooltip("Thời gian hồi chiêu Ice Ball (ném cầu tím - Nút 7)")]
    [SerializeField] private float iceBallCooldown = 15.0f;
    [Tooltip("Khoảng cách giãn cách tối thiểu giữa 2 kỹ năng lớn liên tiếp (giây) - Tránh spam chiêu")]
    [SerializeField] private float specialSkillGlobalCooldown = 3.0f;
    [Tooltip("Không cho phép Boss dùng 1 chiêu 2 lần liên tục (phải dùng xen kẽ chiêu khác)")]
    [SerializeField] private bool preventConsecutiveSkillSpam = true;

    [Header("=== CÀI ĐẶT RUN ATTACK (NÚT 5 - CHẠY HÚC & VÒNG SÁNG TOẢ RA) ===")]
    [Tooltip("Quãng đường cố định Boss lao thẳng khi RunAttack (mét)")]
    [SerializeField] private float runAttackDistance = 15.0f;
    [Tooltip("Tốc độ chạy lao về phía trước khi RunAttack (mét/giây)")]
    [SerializeField] private float runAttackSpeed = 22.0f;
    [Tooltip("Tốc độ chạy khởi điểm khi vừa kích hoạt Chiêu 5 (mét/giây)")]
    [SerializeField] private float runAttackInitialSpeed = 6.0f;
    [Tooltip("Quãng đường Boss tăng tốc từ từ trước khi đạt tốc độ tối đa (mét)")]
    [SerializeField] private float runAttackAccelerationDistance = 5.0f;
    [Tooltip("Thời gian tối đa dự phòng cho cú chạy húc (giây)")]
    [SerializeField] private float runAttackDuration = 1.5f;
    [Tooltip("Sát thương khi húc trúng Player")]
    [SerializeField] private float runAttackDamage = 35f;
    [Tooltip("Lực đẩy văng Player khi bị húc trúng")]
    [SerializeField] private float runAttackKnockback = 5.0f;
    [Tooltip("Bán kính vùng quét va chạm khi đang chạy húc (mét)")]
    [SerializeField] private float runAttackHitRadius = 2.2f;
    [Tooltip("TỰ CHỌN: Kéo thả Prefab VFX màu xanh dương thay thế nếu muốn. Để trống = Tự động sinh hào quang thiên thạch xanh dương & vệt gió")]
    [SerializeField] private GameObject runAuraVfxPrefab;
    [Tooltip("Độ dời trục Z của hiệu ứng RunAttack (âm = lùi về sau khớp thân Boss, dương = tiến ra trước)")]
    [SerializeField] private float runAuraZOffset = 0.0f;

    [Header("=== CÀI ĐẶT ATTACK LT (NÚT 6 - 3 ĐÒN LIÊN HOÀN) ===")]
    [Tooltip("TỰ CHỌN: Kéo thả Prefab VFX bao quanh 2 bàn tay khi đánh 3 đòn liên tiếp. Để trống = Không sinh hiệu ứng/vòng khói")]
    [SerializeField] private GameObject handAuraVfxPrefab;
    [Tooltip("Sát thương đòn đánh thứ 1 và 2")]
    [SerializeField] private float attackLTDamage = 20f;
    [Tooltip("Sát thương đòn dứt điểm thứ 3")]
    [SerializeField] private float attackLTFinalDamage = 30f;
    [Tooltip("Lực đẩy lùi của đòn 1 và 2")]
    [SerializeField] private float attackLTKnockback = 1.8f;
    [Tooltip("Lực đẩy lùi của đòn thứ 3")]
    [SerializeField] private float attackLTFinalKnockback = 3.5f;
    [Tooltip("Thời điểm trúng đòn 1 (giây từ đầu animation AttackLT_IG)")]
    [SerializeField] private float attackLTHitTime1 = 0.80f;
    [Tooltip("Thời điểm trúng đòn 2 (giây từ đầu animation AttackLT_IG)")]
    [SerializeField] private float attackLTHitTime2 = 1.63f;
    [Tooltip("Thời điểm trúng đòn 3 dứt điểm (giây từ đầu animation AttackLT_IG)")]
    [SerializeField] private float attackLTHitTime3 = 2.23f;
    [Tooltip("Thời lượng tổng của chiêu thức (giây, animation 3.5s)")]
    [SerializeField] private float attackLTTotalDuration = 3.5f;

    [Header("=== CÀI ĐẶT ICE BALL (NÚT 7 - GỒNG CHIÊU & QUĂNG CẦU PURPLE ORB) ===")]
    [Tooltip("Prefab quả cầu năng lượng Purple Orb (Assets/Characters/Boss/IceGolem/VFX/Purple Orb.prefab)")]
    [SerializeField] private GameObject iceBallPrefab;
    [Tooltip("Thời gian gồng tụ lực trước khi quăng cầu (giây từ đầu animation)")]
    [SerializeField] private float iceBallCastDelay = 1.15f;
    [Tooltip("Thời lượng tổng của animation IceBallIG (giây, animation ~3.0s)")]
    [SerializeField] private float iceBallTotalDuration = 3.0f;
    [Tooltip("Tốc độ bay của quả cầu (mét/giây)")]
    [SerializeField] private float iceBallSpeed = 16.0f;
    [Tooltip("Sát thương khi quả cầu phát nổ trúng mục tiêu")]
    [SerializeField] private float iceBallDamage = 35.0f;
    [Tooltip("Bán kính nổ sát thương của quả cầu (mét)")]
    [SerializeField] private float iceBallExplosionRadius = 3.5f;
    [Tooltip("Lực đẩy văng khi dính vụ nổ cầu")]
    [SerializeField] private float iceBallKnockback = 2.5f;
    [Tooltip("Thời gian tồn tại tối đa của quả cầu (giây)")]
    [SerializeField] private float iceBallLifeTime = 4.0f;
    [Tooltip("Prefab hiệu ứng khi quả cầu phát nổ (nếu để trống tự động dùng Impact VFX)")]
    [SerializeField] private GameObject iceBallExplodeVfxPrefab;

    [Header("=== BANG THONG SO BOSS (CHINH TRUC TIEP TRONG UNITY INSPECTOR) ===")]
    [Tooltip("Mau toi da cua Boss (Tu dong dong bo vao Health component khi chay game va trong Editor)")]
    [SerializeField] private float bossMaxHealth = 1500f;
    [Tooltip("Chỉ số Giáp/Phòng thủ cơ bản của Boss (Giảm sát thương % theo chuẩn ARPG: Damage * 100 / (100 + Def))")]
    [SerializeField] private float bossDefense = 35f;
    public float BossDefense => bossDefense;
    [Tooltip("Lượng EXP thưởng cho Player khi hạ gục Boss ở Tầng 1 (Scale +100 EXP mỗi tầng sâu hơn)")]
    [SerializeField] private int bossExpReward = 350;
    public int BossExpReward => bossExpReward;

    private bool hasFloorScaled = false;
    private float baseBossMaxHealth = -1f;
    private float baseBossDefense = -1f;
    [Tooltip("Thanh chiu don Poise toi da cua Boss (500) - Tieu hao khi bi danh theo do uy luc don danh, ve 0 se gay suy yeu WeakenIG")]
    [SerializeField] private float maxPoise = 500f;
    [Tooltip("Diem Poise chiu don hien tai cua Boss")]
    [SerializeField] private float currentPoise = 500f;
    [Tooltip("Thoi gian dung yen bat dong SAU KHI ket thuc clip WeakenIG (giay)")]
    [SerializeField] private float weakenFreezeAfterDuration = 0.0f;
    [Tooltip("Bu dap do cao nang model khi chao dao 50% HP (m) - Chong lun chan xuong san")]
    [SerializeField] private float phase2StaggerVisualHeightOffset = 0.0f;
    [Tooltip("Bu dap do cao nang model khi suy yeu Weaken (m) - Chong lun chan xuong san")]
    [SerializeField] private float weakenVisualHeightOffset = 0.0f;
    [Tooltip("Thoi luong cua clip WeakenIG (giay)")]
    [SerializeField] private float weakenAnimDuration = 3.6f;
    [Tooltip("Ten State hoat canh Weaken trong Animator")]
    [SerializeField] private string weakenStateName = "WeakenIG";

    [Header("=== EVENTS SỰ KIỆN BOSS ===")]
    public UnityEvent<float, float> onPoiseChanged; // (currentPoise, maxPoise) cho UI kết nối
    public UnityEvent<float, float> onStaminaChanged; // Alias tương thích ngược

    private bool isWeakened = false;
    private bool hasTriggeredWeaken = false;
    private Coroutine weakenCoroutine = null;

    public float BossMaxHealth => bossMaxHealth;
    public float CurrentPoise => currentPoise;
    public float MaxPoise => maxPoise;
    public float CurrentStamina => currentPoise;
    public float MaxStamina => maxPoise;
    public bool IsWeakened => isWeakened;
    public bool HasTriggeredWeaken => hasTriggeredWeaken;

    [Header("=== PHẢN HỒI NHẬN SÁT THƯƠNG & CHỚP TRẮNG GPU ===")]
    [Tooltip("Thời gian nháy trắng mỗi khi dính đòn (giây)")]
    [SerializeField] private float hitFlashDuration = 0.12f;
    [Tooltip("Màu sắc nháy khi trúng đòn (mặc định trắng sáng tinh khiết chuẩn Souls-like)")]
    [SerializeField] private Color hitFlashColor = Color.white;
    [Tooltip("Cường độ phát sáng Emission khi nháy trắng (chói lóa trực tiếp trên GPU)")]
    [SerializeField] private float hitFlashEmissionIntensity = 2.5f;

    [Header("=== MỤC TIÊU ĐỐI THỦ (PLAYER TARGET TRACKING) ===")]
    [Tooltip("Transform của đối thủ Player. Nếu để trống, Boss sẽ TỰ ĐỘNG tìm Player trong Scene (theo Tag 'Player', component PlayerController, hoặc tên GameObject 'Player')")]
    [SerializeField] private Transform playerTarget;
    [Tooltip("Tự động tìm kiếm Player khi bắt đầu hoặc khi mục tiêu bị mất/chưa gán")]
    [SerializeField] private bool autoFindPlayer = true;
    [Tooltip("Boss luôn tự động quay mặt hướng về phía Player khi đứng yên (Idle) hoặc di chuyển")]
    [SerializeField] private bool alwaysFacePlayer = true;
    [Tooltip("Tốc độ xoay mặt hướng về Player khi đứng yên/di chuyển (độ/giây, mặc định 240)")]
    [SerializeField] private float facePlayerSpeed = 240f;
    [Tooltip("Tự động xoay người chuẩn xác hướng thẳng về Player ngay khi bấm tung bất kỳ chiêu nào (Attack 1, 2, 3, JumpAttack, JumpDown)")]
    [SerializeField] private bool facePlayerOnAttack = true;
    [Tooltip("Khoảng cách tối thiểu để xoay mặt (tránh giật hình khi Player đứng quá sát tâm Boss)")]
    [SerializeField] private float minFaceDistance = 0.5f;

    [Header("=== CÀI ĐẶT JUMP DOWN (ĐÁP XUỐNG MỞ MÀN DUY NHẤT 1 LẦN) ===")]
    [Tooltip("Tự động kích hoạt cú nhảy đáp xuống khi vừa bắt đầu game (Start) nếu Player đã có mặt")]
    [SerializeField] private bool jumpDownOnStart = false;
    [Tooltip("Tự động kích hoạt cú nhảy đáp xuống khi lần đầu tiên phát hiện Player bước vào phòng")]
    [SerializeField] private bool triggerJumpDownOnDetectPlayer = true;
    [Tooltip("Khoảng cách tối đa để phát hiện Player (mét) - Tầm nhìn bao quát toàn bộ phòng Boss rộng 100m - 200m")]
    [SerializeField] private float playerDetectionRange = 300f;
    [Tooltip("Khoảng cách bay tới (mét) khi JumpDown")]
    [SerializeField] private float jumpDownDistance = 10f;
    [Tooltip("Độ cao xuất phát trên không của Boss trước khi lao dốc xuống (mét)")]
    [SerializeField] private float jumpDownHeight = 12f;
    [Tooltip("Độ cao vòng cung phóng lên trời trước khi lao xuống (mét, mặc định 4.0m tạo cú nhảy vút cao ấn tượng)")]
    [SerializeField] private float jumpDownArcHeight = 4.0f;
    [Tooltip("Khoảng trễ trước khi bắt đầu rơi (giây)")]
    [SerializeField] private float jumpDownStartDelay = 0.1f;
    [Tooltip("Thời gian rơi từ trên cao xuống chạm đất (giây, khớp 100% với frame 55 tiếp đất của animation: 1.80s)")]
    [SerializeField] private float jumpDownFallDuration = 1.35f;
    [Tooltip("Tốc độ phát hoạt ảnh lúc Boss đang lao dốc rơi từ trên cao xuống sàn (nhỏ hơn 1 để hoạt ảnh chậm lại tạo cảm giác rơi từ trên cao, mặc định 0.65f)")]
    [SerializeField] private float jumpDownFallAnimSpeed = 0.65f;
    [Tooltip("Mục tiêu để Boss đáp tới (Player). Nếu để trống thì bay thẳng theo hướng mặt")]
    [SerializeField] private Transform jumpDownTarget;
    [Tooltip("Tự động tìm Player làm mục tiêu tiếp đất (mặc định false để Boss chỉ rơi xuống tại vị trí của Boss và tỏa sóng lan ra)")]
    [SerializeField] private bool autoTargetPlayerOnJumpDown = false;
    [Tooltip("Đường cong gia tốc rơi (EaseIn giúp rơi tăng tốc dần tạo cảm giác nặng nề)")]
    [SerializeField] private AnimationCurve jumpDownFallCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

    [Header("JumpDown Shockwave Ring (Vòng Xoáy Tiếp Đất)")]
    [Tooltip("ĐỘ TRỄ của vòng xoáy xuất hiện & gây sát thương sau khi tiếp đất (giây). Chỉnh số này để vòng sóng phát nổ chuẩn xác đúng khoảnh khắc hai tay/chân giáng xuống sàn trong animation (ví dụ: 0 = nổ ngay khi chạm đất, 0.15 = chờ 0.15s sau khi chạm đất mới nổ sóng)")]
    [SerializeField] private float jumpDownShockwaveDelay = 0f;
    [Tooltip("ĐỘ RỘNG tối đa của vòng xoáy khi JumpDown tiếp đất (mét)")]
    [SerializeField] private float jumpDownShockwaveRadius = 12f;
    [Tooltip("TỐC ĐỘ LAN RA của vòng xoáy JumpDown (mét/giây) - Chỉnh số này để lan nhanh hay chậm")]
    [SerializeField] private float jumpDownShockwaveSpeed = 14f;
    [Tooltip("Sát thương của vòng xoáy JumpDown")]
    [SerializeField] private float jumpDownShockwaveDamage = 35f;
    [Tooltip("Lực đẩy văng của vòng xoáy JumpDown")]
    [SerializeField] private float jumpDownShockwaveKnockback = 3.0f;
    [Tooltip("Màu sắc vòng xoáy JumpDown")]
    [SerializeField] private Color jumpDownShockwaveColor = new Color(0.2f, 0.9f, 1f, 0.95f);
    [Tooltip("Hiệu ứng gắn vào 2 bàn chân khi Boss đang lao xuống trong cú JumpDown (Tự động gán Wind Trails / Aura)")]
    [SerializeField] private GameObject jumpDownFootTrailPrefab;
    [Tooltip("Transform xương bàn chân trái")]
    [SerializeField] private Transform leftFootBone;
    [Tooltip("Transform xương bàn chân phải")]
    [SerializeField] private Transform rightFootBone;

    [Header("=== CÀI ĐẶT JUMP ATTACK (NHẢY TẤN CÔNG BAY TỚI) ===")]
    [Tooltip("Khoảng cách bay tới tối đa khi JumpAttack (mét)")]
    [SerializeField] private float jumpAttackDistance = 20f;
    [Tooltip("Độ cao đỉnh cung nhảy (vòng cung parabol trên không, mét)")]
    [SerializeField] private float jumpAttackArcHeight = 2.8f;
    [Tooltip("Thời gian nhún chân lấy đà trước khi chân rời đất (giây, khớp với animation)")]
    [SerializeField] private float jumpTakeoffDelay = 0.65f;
    [Tooltip("Thời gian bay trên không trung từ lúc cất cánh đến khi đập xuống sàn (giây)")]
    [SerializeField] private float jumpFlightDuration = 0.85f;
    [Tooltip("Mục tiêu để Boss vồ tới (Player). Nếu để trống hoặc ngoài tầm thì vồ thẳng theo hướng mặt")]
    [SerializeField] private Transform jumpAttackTarget;
    [Tooltip("Nếu có mục tiêu trong tầm thì ưu tiên nhảy về phía mục tiêu")]
    [SerializeField] private bool autoTargetPlayer = true;
    [Tooltip("Khoảng cách dừng trước mục tiêu (để không bị nhảy chồng xuyên qua người Player)")]
    [SerializeField] private float targetOffsetDistance = 1.8f;

    [Header("JumpAttack Shockwave Ring (Vòng Xoáy Giáng Đòn)")]
    [Tooltip("ĐỘ TRỄ của vòng xoáy xuất hiện & gây sát thương sau khi JumpAttack tiếp đất (giây). Đặt = 0 nếu muốn nổ ngay khi chạm đất")]
    [SerializeField] private float jumpAttackShockwaveDelay = 0.23f;
    [Tooltip("ĐỘ RỘNG tối đa của vòng xoáy khi JumpAttack đập đất (mét)")]
    [SerializeField] private float jumpAttackShockwaveRadius = 18f;
    [Tooltip("TỐC ĐỘ LAN RA của vòng xoáy JumpAttack (mét/giây) - Chỉnh số này để lan nhanh hay chậm")]
    [SerializeField] private float jumpAttackShockwaveSpeed = 16f;
    [Tooltip("Lượng sát thương gây ra khi vòng xoáy quét trúng")]
    [SerializeField] private float jumpAttackDamage = 40f;
    [Tooltip("Lực đẩy văng mục tiêu khi trúng đòn")]
    [SerializeField] private float jumpAttackKnockback = 3.5f;
    [Tooltip("Màu sắc vòng xoáy JumpAttack")]
    [SerializeField] private Color jumpAttackShockwaveColor = new Color(0.15f, 0.85f, 1f, 0.95f);

    [Header("=== TIMING MIXUP / KHỰNG HOẠT ẢNH LẤY ĐÀ (HOLD WIND-UP) ===")]
    [Tooltip("Bật/tắt cơ chế giữ nhịp đòn lấy đà (Timing Mixup / Hold Wind-up) - Áp dụng cho các chiêu 1, 2, 3, 5, 6 (trừ chiêu 4 và 7)")]
    [SerializeField] private bool enableTimingMixup = true;
    [Tooltip("Tỷ lệ kích hoạt giữ nhịp đòn lấy đà (0.5 = 50% ngẫu nhiên lúc có lúc không, 1.0 = luôn luôn giữ nhịp, 0 = tắt)")]
    [Range(0f, 1f)]
    [SerializeField] private float timingMixupChance = 0.5f;
    [Tooltip("Thời gian hoạt ảnh chạy tự nhiên trước khi khựng giữ nhịp (giây, mặc định 0.20s để vung tay lên đỉnh)")]
    [SerializeField] private float windupWaitTime = 0.20f;
    [Tooltip("Thời gian dừng/khựng tối thiểu (giây) - Mặc định 0.5s")]
    [SerializeField] private float minHoldDuration = 0.5f;
    [Tooltip("Thời gian dừng/khựng tối đa (giây) - Mặc định 0.8s")]
    [SerializeField] private float maxHoldDuration = 0.8f;
    [Tooltip("Tốc độ hoạt ảnh trong lúc khựng (0 = đóng băng 100%, 0.02 = nén cơ siêu chậm)")]
    [Range(0f, 0.2f)]
    [SerializeField] private float holdAnimationSpeed = 0.02f;

    [Header("=== CÀI ĐẶT ATTACK 1 - CÚ ĐÁNH CƠ BẢN (BASIC ATTACK) ===")]
    [Tooltip("Sát thương cú đánh thường của Boss")]
    [SerializeField] private float attack1Damage = 25f;
    [Tooltip("Lực đẩy lùi mục tiêu khi trúng đòn")]
    [SerializeField] private float attack1Knockback = 2.5f;
    [Tooltip("Khoảng cách vùng đánh vươn ra phía trước mặt Boss (mét)")]
    [SerializeField] private float attack1HitDistance = 2.4f;
    [Tooltip("Độ cao vùng va chạm cú đánh tính từ chân Boss (mét)")]
    [SerializeField] private float attack1HitHeight = 1.3f;
    [Tooltip("BÁN KÍNH vùng đánh trúng (mét)")]
    [SerializeField] private float attack1HitRadius = 1.8f;
    [Tooltip("THỜI ĐIỂM ĐÁNH TRÚNG / ĐỘ TRỄ VA CHẠM (giây từ đầu animation): Chỉnh để khớp lúc cánh tay vung tới mục tiêu (mặc định 1.23s chuẩn hoạt ảnh)")]
    [SerializeField] private float attack1HitDelay = 1.23f;
    [Tooltip("ĐỘ TRỄ HIỆU ỨNG (giây): Thời gian chờ sau khi đánh trúng thì hiệu ứng Impact mới xuất hiện (0 = nổ ngay tức thì khi trúng đòn)")]
    [SerializeField] private float attack1VfxDelay = 0f;
    [Tooltip("ĐỘ TO NHỎ / KÍCH THƯỚC của hiệu ứng Impact (Scale, mặc định 1.0, kéo tăng để hiệu ứng nổ to hơn)")]
    [Range(0.2f, 5.0f)]
    [SerializeField] private float attack1ImpactVfxScale = 1.0f;
    [Tooltip("Prefab hiệu ứng Impact khi đánh trúng Player (Tự động gán từ Assets/VFX/A VFX Prefabs/Explosiion/Impact.prefab)")]
    [SerializeField] private GameObject attack1ImpactVfxPrefab;

    [Header("=== CÀI ĐẶT ATTACK 2 - GUMOGUMO (ĐÁNH LIÊN TỤC XUỐNG ĐẤT) ===")]
    [Tooltip("Transform xương bàn tay trái (để trống code tự động tìm theo Hitbox/Bone)")]
    [SerializeField] private Transform leftHandBone;
    [Tooltip("Transform xương bàn tay phải (để trống code tự động tìm theo Hitbox/Bone)")]
    [SerializeField] private Transform rightHandBone;

    [Header("GumoGumo Slam Settings (Đập Đất Liên Hoàn - Attack1 Effect)")]
    [Tooltip("Prefab hiệu ứng va đập đấm đất chiêu 2 (Tự động gán 'Assets/VFX/A VFX Prefabs/Attack1 Effect.prefab')")]
    [SerializeField] private GameObject handSlamImpactVfx;
    [Tooltip("ĐỘ TO NHỎ / KÍCH THƯỚC của hiệu ứng Attack1 Effect khi đập đất (Scale, mặc định 2.0 tạo chấn động lớn)")]
    [Range(0.2f, 5.0f)]
    [SerializeField] private float gumoSlamVfxScale = 2.0f;
    [Tooltip("BÁN KÍNH SÁT THƯƠNG diện rộng của mỗi cú đập tay xuống sàn (mét) - TỰ DO ĐIỀU CHỈNH TẠI ĐÂY")]
    [SerializeField] private float gumoShockwaveRadius = 3.8f;
    [Tooltip("Sát thương mỗi cú đập / vòng sóng lan")]
    [SerializeField] private float gumoSlamDamage = 18f;
    [Tooltip("Lực đẩy nhẹ mục tiêu dính sóng (0.4m vừa đủ, không vượt ngưỡng 1.2m để không ép vỡ Poise tức thì)")]
    [SerializeField] private float gumoSlamKnockback = 0.4f;

    [Header("GumoGumo Hand-To-Ground Contact Settings (Bắt Điểm Chạm Đất Bàn Tay - Chiêu 2)")]
    [Tooltip("Nâng độ cao model Boss khi thực hiện chiêu 2 (m) - Giúp bù đắp hoạt ảnh để chân không bị lún xuống sàn (mặc định 0.35m)")]
    [SerializeField] private float gumoVisualHeightOffset = 0.35f;
    [Tooltip("Độ cao bàn tay so với mặt sàn để bắt đầu vào vùng sẵn sàng va chạm (m)")]
    [SerializeField] private float gumoHandContactHeight = 0.85f;
    [Tooltip("Độ cao bàn tay chạm sát sàn coi như chạm đất ngay lập tức (m)")]
    [SerializeField] private float gumoHandMinHeight = 0.60f;
    [Tooltip("Độ cao bàn tay cần nhấc lên để nạp lại cú đập tiếp theo (m)")]
    [SerializeField] private float gumoHandReleaseHeight = 0.72f;
    [Tooltip("Độ lệch tiến về phía trước theo hướng mặt của bàn tay để đặt hiệu ứng nổ ngay tâm nắm đấm (m)")]
    [SerializeField] private float gumoHandForwardOffset = 0.20f;

    [Header("GumoGumo Timing (Dự phòng thời gian theo clip animation)")]
    [Tooltip("Thời điểm sớm nhất bắt đầu tính cú đập tay (giây từ đầu animation GumoGumoGun)")]
    [SerializeField] private float gumoSlamStartTime = 0.60f;
    [Tooltip("Thời điểm kết thúc cửa sổ đập tay (giây từ đầu animation GumoGumoGun)")]
    [SerializeField] private float gumoSlamEndTime = 3.95f;
    [Tooltip("Khoảng cách tối thiểu giữa các cú đập luân phiên hai tay (giây)")]
    [SerializeField] private float gumoSlamInterval = 0.35f;

    [Header("GumoGumo Shockwave Ring (Tùy Chọn Vòng Sóng Xoáy Cũ)")]
    [Tooltip("Bật/tắt thêm vòng sóng xoáy phát sáng cũ (Mặc định = false để sử dụng trọn vẹn hiệu ứng Attack1 Effect như yêu cầu)")]
    [SerializeField] private bool enableGumoProceduralRing = false;
    [Tooltip("TỐC ĐỘ LAN RA của vòng sóng nếu bật (mét/giây)")]
    [SerializeField] private float gumoShockwaveSpeed = 12f;
    [Tooltip("Màu sắc vòng sóng xung kích GumoGumo")]
    [SerializeField] private Color gumoShockwaveColor = new Color(0.3f, 0.85f, 1f, 0.9f);

    [Header("=== CÀI ĐẶT ATTACK 3 - FLAME BREATH (THỔI LỬA TỪ MẶT) ===")]
    [Tooltip("Transform xương miệng/đầu (nếu kéo nhầm từ Project Window hoặc để trống, script sẽ tự động tìm đúng xương Mieng trên Scene)")]
    [SerializeField] private Transform mouthBone;
    [Tooltip("Trục hướng ra phía trước mặt của xương miệng. Mặc định 'AutoDetect' sẽ tự động dò tìm trục quay ra trước mặt")]
    [SerializeField] private BoneForwardAxis mouthForwardAxis = BoneForwardAxis.AutoDetect;
    [Tooltip("KHÓA HƯỚNG CHỈ QUÉT NGANG (TRÁI/PHẢI): Bật mục này để ngọn lửa chỉ xoay qua lại theo mặt, triệt tiêu hoàn toàn hiện tượng ngóc đầu lên xuống")]
    [SerializeField] private bool lockVerticalRotation = true;
    [Tooltip("KHÓA ĐỘ CAO ĐIỂM PHUN (Y): Giữ tia lửa ở độ cao ổn định ngang người chơi, không bị nhấp nhô lên xuống theo nhịp thở")]
    [SerializeField] private bool lockFlameHeight = true;
    [Tooltip("Độ lệch vị trí tia lửa so với miệng [X: Sang Phải (+), Y: Lên Trên (+), Z: Ra Trước (+)] tính theo mét")]
    [SerializeField] private Vector3 flamePositionOffset = new Vector3(0f, 0.05f, 0.45f);
    [Tooltip("Độ lệch góc xoay Euler (độ) để căn chỉnh tia lửa (X: Cố định góc chúc/ngửa, Y: Trái/Phải, Z: Nghiêng)")]
    [SerializeField] private Vector3 flameRotationOffset = Vector3.zero;

    [Header("Flame Visual Scale (Độ Dài & Độ Rộng Tia Lửa VFX)")]
    [Tooltip("HỆ SỐ ĐỘ DÀI TIA LỬA VFX: Kéo tăng (> 1.0) để tia lửa phóng xa và vươn dài hơn, giảm (< 1.0) để ngắn lại")]
    [Range(0.2f, 5.0f)]
    [SerializeField] private float flameVisualLength = 3.58f;
    [Tooltip("HỆ SỐ ĐỘ RỘNG TIA LỬA VFX: Kéo tăng (> 1.0) để ngọn lửa toả rộng sang 2 bên và cuộn dày hơn")]
    [Range(0.2f, 5.0f)]
    [SerializeField] private float flameVisualWidth = 2.9f;
    [Tooltip("HỆ SỐ ĐỘ DÀY / MẬT ĐỘ HẠT LỬA (DENSITY): Tăng số này (> 1.0) để sinh nhiều hạt hơn mỗi giây, giúp ngọn lửa cuộn đặc kịt và không bị thưa khi kéo dài")]
    [Range(0.5f, 5.0f)]
    [SerializeField] private float flameDensity = 1.9f;

    [Header("Flame Hitbox & Damage (Tầm Quét Sát Thương Hình Nón)")]
    [Tooltip("TẦM XA sát thương của ngọn lửa (mét) - Tự do điều chỉnh theo độ dài của tia lửa")]
    [SerializeField] private float flameRange = 15.5f;
    [Tooltip("GÓC QUÉT HÌNH NÓN của ngọn lửa (độ) - Tự do điều chỉnh theo độ rộng của tia lửa (ví dụ: 45 - 65 độ)")]
    [SerializeField] private float flameConeAngle = 49f;
    [Tooltip("Thời gian lấy hơi trước khi ngọn lửa bắt đầu phun ra (giây từ đầu animation)")]
    [SerializeField] private float flameStartTime = 0.75f;
    [Tooltip("Thời gian duy trì ngọn lửa phun ra từ miệng (giây)")]
    [SerializeField] private float flameDuration = 3.2f;
    [Tooltip("Sát thương gây ra cho mỗi nhịp tick của ngọn lửa")]
    [SerializeField] private float flameDamagePerTick = 12f;
    [Tooltip("Khoảng cách giữa các nhịp gây sát thương (giây, 0.2s = 5 lần/giây)")]
    [SerializeField] private float flameDamageTickInterval = 0.2f;
    [Tooltip("Lực đẩy lùi nhẹ khi bị lửa thiêu")]
    [SerializeField] private float flameKnockback = 0.6f;

    [Header("Flame Screen Shake (Giảm / Điều Chỉnh Rung Màn Hình)")]
    [Tooltip("Bật/Tắt rung màn hình khi thổi lửa")]
    [SerializeField] private bool enableFlameShake = true;
    [Tooltip("CƯỜNG ĐỘ RUNG MÀN HÌNH - Kéo thanh trượt để giảm độ rung cho êm dịu (Ví dụ: 0.02 - 0.03), hoặc kéo về 0 để TẮT HẲN RUNG")]
    [Range(0f, 0.15f)]
    [SerializeField] private float flameShakeMagnitude = 0.025f;
    [Tooltip("Thời gian mỗi nhịp rung chấn (giây)")]
    [SerializeField] private float flameShakeDuration = 0.05f;

    [Header("=== CƠ CHẾ NHẢY NÉ ĐÒN & XOÁY KIM ĐỒNG HỒ ===")]
    [Tooltip("Bật/Tắt hiển thị vòng xoáy LineRenderer trên sàn")]
    [SerializeField] private bool enableShockwaveRingVisual = true;
    [Tooltip("Độ cao tối thiểu (mét) so với mặt đất để tính là Player đã nhảy lên né đòn thành công")]
    [SerializeField] private float jumpDodgeHeightThreshold = 0.5f;
    [Tooltip("Tốc độ tự xoay theo chiều kim đồng hồ của vòng xoáy (độ/giây)")]
    [SerializeField] private float clockwiseSpinSpeed = 280f;
    [Tooltip("Độ dày nét viền của vòng sóng phát sáng")]
    [SerializeField] private float shockwaveLineWidth = 0.35f;

    [Header("=== VFX PREFABS (MỤC THÊM HIỆU ỨNG TỰ CHỌN SAU NÀY) ===")]
    [Tooltip("Prefab hiệu ứng phun lửa (Mặc định tự động gán 'Flame Thrower.prefab')")]
    [SerializeField] private GameObject flameVfxPrefab;
    [Tooltip("Prefab hiệu ứng khi lửa thiêu trúng mục tiêu (tùy chọn)")]
    [SerializeField] private GameObject flameHitVfxPrefab;
    [Tooltip("Prefab hiệu ứng vòng xoáy tiếp đất của JumpDown (nếu có kéo vào đây)")]
    [SerializeField] private GameObject jumpDownShockwaveVfx;
    [Tooltip("Prefab hiệu ứng vòng xoáy tiếp đất của JumpAttack (nếu có kéo vào đây)")]
    [SerializeField] private GameObject jumpAttackShockwaveVfx;
    [Tooltip("Prefab hiệu ứng vòng sóng chấn của Động tác 2 GumoGumo (nếu có kéo vào đây)")]
    [SerializeField] private GameObject gumoShockwaveVfx;

    [Header("=== GIAI ĐOẠN 2 CUỒNG NỘ (50% HP) & NHỊP THỞ COMBAT PACING ===")]
    [Tooltip("Khoảng nghỉ ngẫu nhiên tối thiểu giữa các chiêu ở Phase 1 (Máu > 50%): 4.0 giây")]
    [SerializeField] private float phase1PacingMin = 4.0f;
    [Tooltip("Khoảng nghỉ ngẫu nhiên tối đa giữa các chiêu ở Phase 1 (Máu > 50%): 4.5 giây")]
    [SerializeField] private float phase1PacingMax = 4.5f;
    [Tooltip("Khoảng nghỉ ngẫu nhiên tối thiểu giữa các chiêu ở Phase 2 (Máu <= 50% Cuồng Nộ): 3.0 giây")]
    [SerializeField] private float phase2PacingMin = 3.0f;
    [Tooltip("Khoảng nghỉ ngẫu nhiên tối đa giữa các chiêu ở Phase 2 (Máu <= 50% Cuồng Nộ): 3.5 giây")]
    [SerializeField] private float phase2PacingMax = 3.5f;
    [Tooltip("Tên State hoạt cảnh chao đảo khi chạm 50% HP")]
    [SerializeField] private string phase2StaggerStateName = "50%HP";
    [Tooltip("Thời lượng hoạt cảnh chao đảo 50% HP (giây) trước khi hất văng và phun lửa")]
    [SerializeField] private float phase2StaggerDuration = 4.2f;
    [Tooltip("Bán kính kiểm tra Player ở gần để hất văng khi dứt chao đảo (mét)")]
    [SerializeField] private float phase2PushRadius = 5.0f;
    [Tooltip("Cự ly đẩy lùi Player ra xa (mét) để vào đúng tầm phun lửa")]
    [SerializeField] private float phase2PushDistance = 4.5f;
    [Tooltip("Thời gian thực hiện cú đẩy lùi Player (giây)")]
    [SerializeField] private float phase2PushDuration = 0.25f;
    [Tooltip("TỰ CHỌN: Prefab VFX sóng chấn động khi hất văng Player (Để trống = Tự dùng VFX Gumo/Jump)")]
    [SerializeField] private GameObject phase2ShockwaveVfxPrefab;
    [Tooltip("Prefab hiệu ứng va đập khi JumpDown tiếp đất")]
    [SerializeField] private GameObject jumpDownImpactVfx;
    [Tooltip("Prefab hiệu ứng va đập khi JumpAttack đập đất")]
    [SerializeField] private GameObject jumpAttackImpactVfx;

    [Header("=== ÂM THANH BOSS (ICE GOLEM SFX - TÙY CHỌN GHI ĐÈ AUDIOMANAGER) ===")]
    [Tooltip("Âm thanh bước chân di chuyển chung (Walk_IG). Để trống sẽ tự dùng từ AudioManager.")]
    [SerializeField] private AudioClip walkSfx;
    [Tooltip("Âm thanh đứng yên (Idle_IG). Để trống sẽ tự dùng từ AudioManager.")]
    [SerializeField] private AudioClip idleSfx;
    [Tooltip("Âm thanh khi cạn thanh Poise (Poise_IG). Để trống sẽ tự dùng từ AudioManager.")]
    [SerializeField] private AudioClip poiseBreakSfx;
    [Tooltip("Âm thanh khi về 50% HP (50%HP_IG). Để trống sẽ tự dùng từ AudioManager.")]
    [SerializeField] private AudioClip phase2TransitionSfx;
    [Tooltip("Âm thanh khi Boss bị tiêu diệt (Dead_IG). Để trống sẽ tự dùng từ AudioManager.")]
    [SerializeField] private AudioClip deathSfx;
    [Tooltip("TỰ CHỌN: Âm thanh gầm phát lực khi hất văng Player lúc chuyển Phase 2.")]
    [SerializeField] private AudioClip phase2PushSfx;
    [Tooltip("Chiêu 1: Âm thanh đấm thường (Skill1_IG). Để trống sẽ tự dùng từ AudioManager.")]
    [SerializeField] private AudioClip attack1HitSfx;
    [Tooltip("Chiêu 2: Âm thanh đấm đất GumoGumo (Skill2_IG). Để trống sẽ tự dùng từ AudioManager.")]
    [SerializeField] private AudioClip handSlamImpactSfx;
    [Tooltip("Chiêu 2: Ngắt âm thanh cú đấm trước ngay khi cú đấm mới giáng xuống (tránh bị chồng âm 1.3s giữa 5 nhịp).")]
    [SerializeField] private bool gumoSlamSfxCutPrevious = true;
    [Tooltip("Chiêu 2: Tốc độ phát âm thanh đập đất (1.0 = bình thường; tăng lên 1.3 - 1.8 để rút gọn âm 1.3s khớp khít với nhịp 0.65s mỗi cú đập).")]
    [Range(0.7f, 2.0f)]
    [SerializeField] private float gumoSlamSfxPitch = 1.0f;
    [Tooltip("Chiêu 2: Bỏ qua đoạn đầu clip (giây) nếu đầu file có khoảng lặng trước tiếng nổ.")]
    [Range(0f, 0.5f)]
    [SerializeField] private float gumoSlamSfxStartTime = 0.04f;
    [Tooltip("Chiêu 3: Âm thanh phun lửa/băng (Skill3_IG). Để trống sẽ tự dùng từ AudioManager.")]
    [SerializeField] private AudioClip flameBreathSfx;
    [Tooltip("Chiêu 4 (Nhảy lên): Âm thanh khi bật nhảy lên không trung (Skill4_Start_IG). Để trống sẽ tự dùng từ AudioManager.")]
    [SerializeField] private AudioClip jumpAttackStartSfx;
    [Tooltip("Chiêu 4 (Đáp xuống): Âm thanh khi đáp đất nổ chấn động (Skill4_End_IG). Để trống sẽ tự dùng từ AudioManager.")]
    [SerializeField] private AudioClip jumpAttackImpactSfx;
    [Tooltip("Mở màn: Âm thanh khi đáp xuống từ bục đá lúc mở đầu (nếu để trống tự dùng Skill4_End_IG).")]
    [SerializeField] private AudioClip jumpDownImpactSfx;
    [Tooltip("Chiêu 5: Âm thanh chạy húc (Skill5_IG). Để trống sẽ tự dùng từ AudioManager.")]
    [SerializeField] private AudioClip runAttackSfx;
    [Tooltip("Chiêu 6 (Đòn 3 kết liễu): Âm thanh cho nhát đánh cuối (Skill6_IG). Đòn 1 và đòn 2 dùng chung âm thanh của Skill 1. Để trống sẽ tự dùng từ AudioManager.")]
    [SerializeField] private AudioClip attackLTSfx;
    [Tooltip("Chiêu 6: Phát âm thanh 2 đòn đầu sớm trước lúc chạm hitbox (giây) để phần vung tay khớp đúng tiếng nổ của Skill1_IG.")]
    [Range(0f, 0.4f)]
    [SerializeField] private float attackLTFirstTwoSfxLeadTime = 0.16f;
    [Tooltip("Chiêu 6: Phát âm thanh đòn kết liễu sớm trước lúc chạm hitbox (giây) để cao trào của Skill6_IG nổ đúng khoảnh khắc giáng đòn.")]
    [Range(0f, 0.6f)]
    [SerializeField] private float attackLTFinisherSfxLeadTime = 0.30f;
    [Tooltip("Chiêu 7 (Quả cầu 1): Âm thanh (IceBallP1IG). Để trống sẽ tự dùng từ AudioManager.")]
    [SerializeField] private AudioClip iceBallP1Sfx;
    [Tooltip("Chiêu 7 (Quả cầu 2): Âm thanh (IceBallP2IG). Để trống sẽ tự dùng từ AudioManager.")]
    [SerializeField] private AudioClip iceBallP2Sfx;
    [Tooltip("Chiêu 7 (Quả cầu 3): Âm thanh (IceBallP3IG). Để trống sẽ tự dùng từ AudioManager.")]
    [SerializeField] private AudioClip iceBallP3Sfx;

    // Trạng thái âm thanh runtime của Ice Golem
    private float walkAudioTimer = 0f;
    private float idleAudioTimer = 0f;
    private AudioSource activeIdleAudioSource;
    private readonly List<(AudioSource source, AudioClip clip)> activeSkillAudioEntries = new List<(AudioSource, AudioClip)>();
    private Coroutine jumpAudioStopCoroutine;
    private float lastGumoSlamSfxTime = -999f;
    private static readonly float[] GumoSlamClipTimes = { 0.85f, 1.66f, 2.48f, 3.20f, 3.72f };
    private static readonly int[] GumoSlamHandOrder = { 1, 0, 1, 0, 1 }; // 1: Phải, 0: Trái
    private readonly bool[] gumoSlamSlotsConsumed = new bool[5];
    private bool allowUncheckedGumoSlamFallback = false;
    private Transform cachedLeftFistTransform;
    private Transform cachedRightFistTransform;

    [Header("=== PHÁT HIỆN SÀN & VẬT CẢN (GROUND & OBSTACLES) ===")]
    [Tooltip("Layer mục tiêu nhận sát thương (thường là Player)")]
    [SerializeField] private LayerMask targetLayers;
    [Tooltip("Layer mặt sàn để Boss luôn đáp chuẩn xác trên mặt đất")]
    [SerializeField] private LayerMask groundLayer = 1; // Default
    [Tooltip("Layer tường/vật cản để tránh nhảy xuyên tường")]
    [SerializeField] private LayerMask obstacleLayer = 1; // Default

    private float turnSmoothVelocity;
    private const float TurnSmoothTime = 0.1f;
    private bool isDead = false;
    public bool IsDead => isDead;
    private bool isAttack1Active = false;
    private bool isJumpingDown = false;
    private bool isJumpingAttack = false;
    private bool isGumoGumoAttacking = false;
    private bool isFlameBreathing = false;
    private bool isRunAttacking = false;
    private bool isAttackLTActive = false;
    private bool isIceBallCasting = false;
    // Trạng thái Giai đoạn 2 & Chuyển pha
    private bool isPhase2 = false;
    private bool isPhase2Triggered = false;
    private bool isPhase2Transitioning = false;
    private float nextAttackAllowedTime = 0f;

    public bool IsPhase2 => isPhase2;
    public bool IsPhase2Transitioning => isPhase2Transitioning;
    public float NextAttackAllowedTime => nextAttackAllowedTime;
    public bool IsGumoGumoAttacking => isGumoGumoAttacking;
    public Transform TargetPlayer => playerTarget;
    public Vector3 GetAccurateGroundPosition(Vector3 searchPos) => GetGroundPosition(searchPos);

    private float lastLeftSlamTime = -1f;
    private float lastRightSlamTime = -1f;

    private bool isInitialStartJumpDown = true;
    private bool hasTriggeredJumpDown = false;
    [SerializeField] private bool isCinematicStandby = true;
    public bool IsCinematicStandby => isCinematicStandby;
    private bool isOpeningSequence = false;
    public bool IsOpeningSequence => isOpeningSequence;

    public BossKind Kind => BossKind.IceGolem;
    public string BossDisplayName => "ICE GOLEM";
    public bool HasPoiseSystem => true;
    public bool HasPhase2Marker => true;
    public UnityEvent<float, float> OnPoiseChangedEvent => onPoiseChanged;
    public Health BossHealthComponent => health;
    public Transform BossTransform => transform;

    public void SetFrozenForDebug(bool frozen)
    {
        enabled = !frozen;
        var nav = GetComponent<UnityEngine.AI.NavMeshAgent>();
        if (nav != null && nav.isOnNavMesh) nav.isStopped = frozen;
        var agent = GetComponent<IceGolemAgent>();
        if (agent != null) agent.enabled = !frozen;
        var req = GetComponent<Unity.MLAgents.DecisionRequester>();
        if (req != null) req.enabled = !frozen;
    }

    public void PlayDungeonIntro(Vector3 landingPos, System.Action onArrived = null)
    {
        PlayIntroJumpDownFromPedestal(landingPos, onArrived);
    }
    private Coroutine openingSequenceCoroutine = null;
    private Rigidbody rb;
    private Collider bossCollider;
    private Health health;
    private Renderer[] bossRenderers;
    private Coroutine flashCoroutine;
    private static MaterialPropertyBlock flashMpb;
    private static readonly int BaseMapProp = Shader.PropertyToID("_BaseMap");
    private static readonly int MainTexProp = Shader.PropertyToID("_MainTex");
    private static readonly int BaseColorProp = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorProp = Shader.PropertyToID("_Color");
    private static readonly int EmissionColorProp = Shader.PropertyToID("_EmissionColor");

    // Timestamps theo dõi thời điểm kích hoạt chiêu (Cooldown Tracking)
    private float lastAttack1Time = -999f;
    private float lastGumoGumoTime = -999f;
    private float lastFlameBreathTime = -999f;
    private float lastJumpAttackTime = -999f;
    private float lastRunAttackTime = -999f;
    private float lastAttackLTTime = -999f;
    private float lastIceBallTime = -999f;
    private float lastSpecialSkillTime = -999f;
    private int lastCastAttackIndex = -1;
    public int LastCastAttackIndex => lastCastAttackIndex;
    public bool PreventConsecutiveSkillSpam => preventConsecutiveSkillSpam;

    private GameObject activeLeftHandAura;
    private GameObject activeRightHandAura;
    private GameObject activeFlameInstance;
    private GameObject activeRunAuraInstance;
    private GameObject activeIceBallChargeInstance;
    private static Texture2D cachedMeteorGlowTexture;
    private static Material cachedMeteorParticleMaterial;
    private static Material cachedMeteorTrailMaterial;
    private int cachedBoneAxisIndex = -1;
    private float cachedInitialMouthHeightOffset = -1f;

    // Cache Animator Hashes để tối ưu hiệu năng
    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int MoveTypeHash = Animator.StringToHash("MoveType");
    private static readonly int MoveXHash = Animator.StringToHash("MoveX");
    private static readonly int MoveZHash = Animator.StringToHash("MoveZ");

    private static readonly int AttackHash = Animator.StringToHash("Attack");
    private static readonly int GumoGumoHash = Animator.StringToHash("AttackGumoGumo");
    private static readonly int RoaringHash = Animator.StringToHash("AttackRoaring");
    private static readonly int JumpAttackHash = Animator.StringToHash("JumpAttack");
    private static readonly int JumpDownHash = Animator.StringToHash("JumpDown");
    private static readonly int DeadHash = Animator.StringToHash("Dead");

    // Hashes cho 3 kỹ năng mới
    private static readonly int RunAttackHash = Animator.StringToHash("RunAttack");
    private static readonly int AttackLTIGHash = Animator.StringToHash("AttackLT_IG");
    private static readonly int IceBallIGHash = Animator.StringToHash("IceBallIG");
    private static readonly int WeakenHash = Animator.StringToHash("Weaken");

    private void Reset()
    {
#if UNITY_EDITOR
        AutoAssignVfx();
#endif
        ValidateMouthBone();
        ValidateHandBones();
        cachedInitialMouthHeightOffset = -1f;
    }

    private void OnValidate()
    {
#if UNITY_EDITOR
        AutoAssignVfx();
#endif
        ValidateMouthBone();
        ValidateHandBones();
        EnsureTargetLayersIncludePlayer();
        cachedBoneAxisIndex = -1;
        cachedInitialMouthHeightOffset = -1f;

        // Dong bo ngay trong Unity Editor khi nguoi dung chinh sua thong so tren Inspector!
        SyncHealthToComponent();
    }

    /// <summary>
    /// Dong bo truc tiep thong so bossMaxHealth vao Health component
    /// </summary>
    public void ApplyBossStats()
    {
        SyncHealthToComponent();
        currentPoise = maxPoise;
        hasTriggeredWeaken = false;
        onPoiseChanged?.Invoke(currentPoise, maxPoise);
        onStaminaChanged?.Invoke(currentPoise, maxPoise);
    }

    /// <summary>
    /// Tự động scale Máu, Giáp và Sát thương kỹ năng của Boss theo độ sâu Tầng hầm ngục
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
        attack1Damage *= dmgMult;
        gumoSlamDamage *= dmgMult;
        flameDamagePerTick *= dmgMult;
        jumpAttackDamage *= dmgMult;
        jumpDownShockwaveDamage *= dmgMult;
        runAttackDamage *= dmgMult;
        attackLTDamage *= dmgMult;
        attackLTFinalDamage *= dmgMult;
        iceBallDamage *= dmgMult;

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
            if (maxHpField != null)
            {
                maxHpField.SetValue(health, bossMaxHealth);
            }

            var curHpField = typeof(Health).GetField("currentHealth", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public);
            if (curHpField != null)
            {
                curHpField.SetValue(health, bossMaxHealth);
            }

            var baseHpField = typeof(Health).GetField("baseMaxHealth", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public);
            if (baseHpField != null)
            {
                baseHpField.SetValue(health, bossMaxHealth);
            }

            health.SetBaseDefense(bossDefense);
            health.onHealthChanged?.Invoke(bossMaxHealth, bossMaxHealth);
        }
    }

    private void OnEnable()
    {
        if (anim != null)
        {
            anim.applyRootMotion = false;
            anim.transform.localPosition = Vector3.zero;
        }

        if (health == null)
        {
            health = GetComponent<Health>();
            if (health == null) health = GetComponentInParent<Health>();
        }

        if (health != null)
        {
            health.onTakeDamage.AddListener(HandleOnTakeDamage);
            health.onDeath.AddListener(Die);
        }

        BossArenaTrigger.OnPlayerEnteredArena -= HandlePlayerEnteredArena;
        BossArenaTrigger.OnPlayerEnteredArena += HandlePlayerEnteredArena;
    }

    private void OnDisable()
    {
        BossArenaTrigger.OnPlayerEnteredArena -= HandlePlayerEnteredArena;
        if (anim != null) anim.transform.localPosition = Vector3.zero;
        if (health != null)
        {
            health.onTakeDamage.RemoveListener(HandleOnTakeDamage);
            health.onDeath.RemoveListener(Die);
        }
        ResetFlashColors();
    }

    private void HandlePlayerEnteredArena()
    {
        // Khi có BossIntroDirector trong Scene, Director sẽ điều phối góc máy và thời điểm Boss nhảy ở Pha 3
        if (BossIntroDirector.Instance != null)
        {
            return;
        }

        if (!hasTriggeredJumpDown && !isOpeningSequence)
        {
            Debug.Log("<color=cyan>[IceGolemController]</color> 🚪 Nhận tín hiệu Player đã bước qua cửa vào Đấu Trường (Không có BossIntroDirector)! Khởi động chuỗi JumpDown mở màn.");
            TriggerOpeningJumpDownSequence();
        }
    }

    private void OnDestroy()
    {
        if (activeFlameInstance != null)
        {
            Destroy(activeFlameInstance);
        }
    }

    void Awake()
    {
        // TỰ BẢO VỆ: Chống nhân đôi script nếu vô tình add nhiều lần trên GameObject
        IceGolemController[] existingControllers = GetComponents<IceGolemController>();
        if (existingControllers.Length > 1 && existingControllers[0] != this)
        {
            Debug.LogWarning($"[IceGolemController] Phát hiện component thừa trên {gameObject.name}! Tự hủy instance này để tránh nhân đôi chiêu thức.");
            Destroy(this);
            return;
        }

        if (anim == null)
        {
            anim = GetComponentInChildren<Animator>();
        }
        if (anim != null)
        {
            anim.applyRootMotion = false;
            anim.transform.localPosition = Vector3.zero;
        }

        rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.constraints = RigidbodyConstraints.FreezeRotation;
        }
        bossCollider = GetComponent<Collider>();
        ApplyCombatPacing();
        health = GetComponent<Health>();
        if (health == null) health = GetComponentInParent<Health>();
        bossRenderers = GetComponentsInChildren<Renderer>(true);
        ApplyBossStats();
        int currentFloor = GameManager.HasInstance ? GameManager.Instance.CurrentFloor : 1;
        ApplyFloorScaling(currentFloor);

        // Tự động tìm & xác thực xương bàn tay và miệng
        FindBones();
        ValidateMouthBone();
        ValidateHandBones();
        SetupHandHitboxes();

#if UNITY_EDITOR
        AutoAssignVfx();
#endif

        // Loại trừ layer của bản thân Boss khỏi groundLayer để Raycast không bắn trúng chính mình
        groundLayer &= ~(1 << gameObject.layer);

        // Bảo đảm targetLayers tự động bao gồm Layer Player
        EnsureTargetLayersIncludePlayer();

        // Tự động nhận diện đối thủ Player trong Scene
        GetPlayerTarget();
    }

    void Start()
    {
        if (anim != null)
        {
            anim.applyRootMotion = false;
            anim.transform.localPosition = Vector3.zero;
        }

        ApplyBossStats();
        int currentFloor = GameManager.HasInstance ? GameManager.Instance.CurrentFloor : 1;
        ApplyFloorScaling(currentFloor);
        if (enableBodyAuraLight)
        {
            EnsureBodyAuraLight();
        }

        // TỰ ĐỘNG PHÂN BIỆT MÔI TRƯỜNG HUẤN LUYỆN / TEST ĐỘC LẬP:
        // Nếu trong Scene KHÔNG có DungeonManager hoặc BossArenaTrigger (nghĩa là không phải màn chơi Dungeon có Cutscene bục đá),
        // tự động tắt Standby và đánh dấu đã xong mở màn để Boss sẵn sàng chiến đấu / train AI ngay khi Play!
        if (isCinematicStandby)
        {
#if UNITY_2023_1_OR_NEWER
            bool hasDungeonCampaign = FindAnyObjectByType<DungeonManager>() != null || FindAnyObjectByType<BossArenaTrigger>() != null;
#else
            bool hasDungeonCampaign = FindObjectOfType<DungeonManager>() != null || FindObjectOfType<BossArenaTrigger>() != null;
#endif
            if (!hasDungeonCampaign)
            {
                isCinematicStandby = false;
                hasTriggeredJumpDown = true;
                if (rb != null)
                {
                    rb.isKinematic = false;
                    rb.useGravity = true;
                }
                Debug.Log("<color=green>[IceGolemController]</color> 🎯 Phát hiện Scene Test / Huấn luyện ML-Agents: Tự động tắt Standby để Boss chiến đấu ngay lập tức!");
            }
        }

        if (isCinematicStandby)
        {
            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.isKinematic = true;
            }
            if (anim != null) anim.SetFloat(SpeedHash, 0f);
            return;
        }

        // Tự tìm Player làm mục tiêu nếu chưa gán
        if (playerTarget == null && autoFindPlayer)
        {
            GetPlayerTarget();
        }

        if (jumpAttackTarget == null && autoTargetPlayer) jumpAttackTarget = playerTarget;
        if (jumpDownTarget == null && autoTargetPlayerOnJumpDown) jumpDownTarget = playerTarget;

        // Nhảy vào sân mở màn trận đấu nếu Player đã xuất hiện sẵn trong tầm phát hiện
        if (jumpDownOnStart && !hasTriggeredJumpDown)
        {
            Transform target = GetPlayerTarget();
            if (target != null)
            {
                float dist = Vector3.Distance(transform.position, target.position);
                if (dist <= playerDetectionRange)
                {
                    PlayJumpDown();
                }
            }
            else
            {
                PlayJumpDown();
            }
        }
    }

    void Update()
    {
        if (isDead) return;

        // KHI ĐANG TRONG CHUỖI NHẢY CỐ ĐỊNH (OPENING SEQUENCE): Khóa 100% điều khiển
        if (isOpeningSequence)
        {
            if (anim != null) anim.SetFloat(SpeedHash, 0f);
            return;
        }

        // KHI ĐANG ĐỨNG YÊN TRÊN BỤC ĐÁ Ở THẾ IDLE (STANDBY):
        if (isCinematicStandby)
        {
            if (anim != null) anim.SetFloat(SpeedHash, 0f);

            // Tầm nhìn không giới hạn (100m - 200m): Chỉ quét nhận diện khi KHÔNG có BossIntroDirector
            if (BossIntroDirector.Instance == null && !hasTriggeredJumpDown && triggerJumpDownOnDetectPlayer)
            {
                CheckPlayerEnteredArenaVision();
            }
            return;
        }

        // Luôn bảo đảm có tham chiếu tới đối thủ Player
        if (playerTarget == null)
        {
            GetPlayerTarget();
        }

        // Tự động kích hoạt cú nhảy giáng trần mở màn DUY NHẤT 1 LẦN khi phát hiện Player bước vào phòng hầm ngục
        if (!hasTriggeredJumpDown && triggerJumpDownOnDetectPlayer)
        {
            CheckPlayerEnteredArenaVision();
        }

        HandleNewInputSystem();
        UpdateLocomotion(Time.deltaTime);
    }

    /// <summary>
    /// Quét tầm nhìn không giới hạn khắp phòng (100m - 200m) để nhận diện khi Player bước qua cửa vào đấu trường
    /// </summary>
    private void CheckPlayerEnteredArenaVision()
    {
        // Khi có BossIntroDirector quản lý Cutscene, Director sẽ ra lệnh nhảy đúng thời điểm điện ảnh
        if (BossIntroDirector.Instance != null) return;

        if (hasTriggeredJumpDown || isOpeningSequence || isDead) return;

        Transform target = GetPlayerTarget();
        if (target == null) return;

        float dist = Vector3.Distance(transform.position, target.position);
        if (dist > playerDetectionRange) return;

        // Kiểm tra xem Player đã thực sự bước qua cánh cửa vào bên trong phòng Boss chưa
        if (IsPlayerInsideArena(target))
        {
            Debug.Log($"<color=cyan>[IceGolemController]</color> 👀 Boss phát hiện Player đã bước qua cửa vào phòng đấu trường (Khoảng cách: {dist:F1}m)! Bắt đầu JumpDown.");
            TriggerOpeningJumpDownSequence();
        }
    }

    /// <summary>
    /// Kiểm tra người chơi đã thực sự vượt qua cánh cửa lớn vào phía trong phòng đấu trường chưa
    /// </summary>
    private bool IsPlayerInsideArena(Transform target)
    {
        if (target == null) return false;

        // 1. Kiểm tra qua BossGateController nếu có trong Scene
        BossGateController gate = BossGateController.Instance;
        if (gate == null)
        {
#if UNITY_2023_1_OR_NEWER
            gate = FindAnyObjectByType<BossGateController>();
#else
            gate = FindObjectOfType<BossGateController>();
#endif
        }

        if (gate != null)
        {
            // Nếu cửa chưa mở -> Người chơi vẫn đang ở ngoài các phòng khác hoặc hành lang
            if (!gate.IsOpened && !gate.IsArenaLocked)
            {
                return false;
            }

            // Nếu cửa đã bị khóa sau lưng người chơi (LockedArena) -> 100% đã vào trong phòng
            if (gate.IsArenaLocked)
            {
                return true;
            }

            // Nếu cửa đã mở: Kiểm tra xem Player đã vượt qua vị trí cánh cửa vào phía bên trong phòng Boss
            Vector3 gatePos = gate.transform.position;
            Vector3 toBoss = transform.position - gatePos;
            toBoss.y = 0f;
            Vector3 toPlayer = target.position - gatePos;
            toPlayer.y = 0f;

            // Nếu vector từ cửa tới Player cùng hướng với vector từ cửa tới Boss (đã bước qua cửa vào phòng ít nhất 0.8m)
            if (toBoss.sqrMagnitude > 0.1f && Vector3.Dot(toPlayer, toBoss.normalized) > 0.8f)
            {
                return true;
            }

            return false;
        }

        // 2. Nếu trong Scene không có BossGateController (Scene test độc lập):
        // Boss nhìn thẳng thấy Player không bị tường ngăn cách
        Vector3 eyePos = transform.position + Vector3.up * 3.0f;
        Vector3 targetChest = target.position + Vector3.up * 1.0f;
        if (Physics.Linecast(eyePos, targetChest, obstacleLayer))
        {
            return false;
        }

        return true;
    }

    void LateUpdate()
    {
        // Khóa chặt model visual bám sát tâm Root GameObject (X=0, Z=0)
        // Triệt tiêu mọi lực kéo Root Motion từ hoạt cảnh, đảm bảo Model, Hitbox và VFX luôn trùng khớp 100%
        if (anim != null)
        {
            Vector3 cur = anim.transform.localPosition;
            if (cur.x != 0f || cur.z != 0f)
            {
                anim.transform.localPosition = new Vector3(0f, cur.y, 0f);
            }
        }

        // Failsafe bảo vệ: Giữ Boss luôn ở bên trong đấu trường khi cửa đã khóa chặt
        EnforceArenaContainmentFailsafe();
    }

    /// <summary>
    /// Giới hạn vị trí an toàn trong phòng Boss: Tuyệt đối không cho phép Boss vượt qua Cửa Đại Môn (Boss Gate) ra bên ngoài hành lang.
    /// Duy trì khoảng cách đệm an toàn (safeMarginFromGate = 2.5m) để thân hình khổng lồ của Boss không chạm hoặc lọt qua collider cửa.
    /// </summary>
    public Vector3 ClampToArenaSafeBounds(Vector3 position, float safeMarginFromGate = 2.5f)
    {
        return BossArenaBoundsHelper.ClampToArenaSafeBounds(position, transform, safeMarginFromGate);
    }

    /// <summary>
    /// Failsafe bảo vệ tuyệt đối: Đảm bảo Boss không bao giờ bị glitch rơi ra ngoài Cửa phòng Boss khi trận chiến đang diễn ra.
    /// Nếu phát hiện Boss bị xuyên qua cửa ra ngoài hành lang, lập tức kéo Boss trở lại bên trong phòng.
    /// </summary>
    private void EnforceArenaContainmentFailsafe()
    {
        if (isDead || isCinematicStandby) return;

        InfiniteLabyrinth.Interaction.BossGateController gate = InfiniteLabyrinth.Interaction.BossGateController.Instance;
        if (gate == null)
        {
#if UNITY_2023_1_OR_NEWER
            gate = FindAnyObjectByType<InfiniteLabyrinth.Interaction.BossGateController>();
#else
            gate = FindObjectOfType<InfiniteLabyrinth.Interaction.BossGateController>();
#endif
        }

        if (gate != null && gate.IsArenaLocked)
        {
            Vector3 gatePos = gate.transform.position;
            Vector3 toInside = gate.transform.forward;
            toInside.y = 0f;
            if (toInside.sqrMagnitude < 0.001f) toInside = (transform.position - gatePos);
            toInside.y = 0f;
            if (toInside.sqrMagnitude < 0.001f) toInside = Vector3.forward;
            toInside.Normalize();

            Vector3 toBoss = transform.position - gatePos;
            toBoss.y = 0f;
            float depth = Vector3.Dot(toBoss, toInside);

            // Nếu Boss ở phía bên kia cửa (< 0.5m so với cửa về phía trong phòng)
            if (depth < 0.5f)
            {
                Vector3 safeInsidePos = gatePos + toInside * 3.5f;
                safeInsidePos = GetGroundPosition(safeInsidePos);
                transform.position = safeInsidePos;
                if (rb != null)
                {
                    rb.position = safeInsidePos;
                    if (!rb.isKinematic) rb.linearVelocity = Vector3.zero;
                }
                Physics.SyncTransforms();
                Debug.LogWarning($"<color=yellow>[IceGolemController]</color> ⚠️ Phát hiện Boss nằm ngoài Cửa Đấu Trường! Đã tự động kéo Boss trở lại bên trong phòng Boss tại {safeInsidePos}.");
            }
        }
    }

    /// <summary>
    /// Bảo đảm targetLayers luôn bao hàm Layer của Player và Damageable để gây sát thương chính xác
    /// </summary>
    private void EnsureTargetLayersIncludePlayer()
    {
        int playerLayer = LayerMask.NameToLayer("Player");
        if (playerLayer != -1)
        {
            targetLayers |= (1 << playerLayer);
        }

        int damageableLayer = LayerMask.NameToLayer("Damageable");
        if (damageableLayer != -1)
        {
            targetLayers |= (1 << damageableLayer);
        }

        if (targetLayers.value == 0)
        {
            targetLayers = (playerLayer != -1) ? (1 << playerLayer) : ~0;
        }
    }

    /// <summary>
    /// Tự động tìm kiếm và trả về đối thủ Player trong Scene (qua Tag 'Player', PlayerController hoặc tên 'Player')
    /// </summary>
    public Transform GetPlayerTarget()
    {
        if (playerTarget != null && playerTarget.gameObject.activeInHierarchy)
        {
            return playerTarget;
        }

        if (!autoFindPlayer) return playerTarget;

        // 1. Tìm theo Tag Player
        GameObject pObj = GameObject.FindGameObjectWithTag("Player");
        if (pObj != null)
        {
            playerTarget = pObj.transform;
            EnsureTargetLayersIncludePlayer();
            return playerTarget;
        }

        // 2. Tìm theo PlayerController
#if UNITY_2023_1_OR_NEWER
        PlayerController pc = FindAnyObjectByType<PlayerController>();
#else
        PlayerController pc = FindObjectOfType<PlayerController>();
#endif
        if (pc != null)
        {
            playerTarget = pc.transform;
            EnsureTargetLayersIncludePlayer();
            return playerTarget;
        }

        // 3. Tìm theo tên GameObject 'Player'
        GameObject byName = GameObject.Find("Player");
        if (byName != null)
        {
            playerTarget = byName.transform;
            EnsureTargetLayersIncludePlayer();
            return playerTarget;
        }

        return playerTarget;
    }

    /// <summary>
    /// Xoay mượt mà Boss hướng về phía mục tiêu trên mặt phẳng nằm ngang
    /// </summary>
    public void SmoothFaceTarget(Transform target, float speed)
    {
        if (target == null) return;

        Vector3 toTarget = target.position - transform.position;
        toTarget.y = 0f;

        if (toTarget.sqrMagnitude > (minFaceDistance * minFaceDistance))
        {
            Quaternion targetRot = Quaternion.LookRotation(toTarget.normalized);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, speed * Time.deltaTime);
        }
    }

    /// <summary>
    /// Xoay người dứt khoát thẳng về phía đối thủ ngay tức thì (dùng trước khi tung chiêu)
    /// </summary>
    public void SnapFaceTarget(Transform target = null)
    {
        if (target == null) target = GetPlayerTarget();
        if (target == null) return;

        Vector3 toTarget = target.position - transform.position;
        toTarget.y = 0f;

        if (toTarget.sqrMagnitude > (minFaceDistance * minFaceDistance))
        {
            transform.rotation = Quaternion.LookRotation(toTarget.normalized);
        }
    }

    /// <summary>
    /// Xử lý việc luôn hướng mặt về Player khi không bấm di chuyển
    /// </summary>
    private void HandleFacingPlayer()
    {
        if (!alwaysFacePlayer) return;

        Transform target = GetPlayerTarget();
        if (target == null) return;

        var keyboard = Keyboard.current;
        bool isMovingInput = enableDebugHotkeys && keyboard != null && (
            keyboard.upArrowKey.isPressed || keyboard.downArrowKey.isPressed ||
            keyboard.leftArrowKey.isPressed || keyboard.rightArrowKey.isPressed
        );

        if (!isMovingInput)
        {
            SmoothFaceTarget(target, facePlayerSpeed);
        }
    }

    /// <summary>
    /// Kiểm tra xem Boss có đang bận thực hiện động tác nào không
    /// </summary>
    public bool IsBusy()
    {
        if (anim == null || isDead || isWeakened || isOpeningSequence || isCinematicStandby || isPhase2Transitioning) return true;
        if (isAttack1Active || isJumpingDown || isJumpingAttack || isGumoGumoAttacking || isFlameBreathing 
            || isRunAttacking || isAttackLTActive || isIceBallCasting) return true;

        // 1. Kiểm tra nếu Animator đang trong quá trình chuyển cảnh (Transition)
        if (anim.IsInTransition(0))
        {
            AnimatorStateInfo nextState = anim.GetNextAnimatorStateInfo(0);
            if (!IsLocomotionState(nextState))
            {
                return true;
            }
        }

        // 2. Kiểm tra trạng thái hiện tại trên Layer 0
        AnimatorStateInfo currentState = anim.GetCurrentAnimatorStateInfo(0);
        return !IsLocomotionState(currentState);
    }

    private bool IsLocomotionState(AnimatorStateInfo state)
    {
        return state.IsName("Idle") 
            || state.IsName("Walk") 
            || state.IsName("WalkBackIG") 
            || state.IsName("WalkLeftIG") 
            || state.IsName("WalkRightIG");
    }

    /// <summary>
    /// Đọc phím điều khiển từ Input System mới (Hỗ trợ phím 1-7 và di chuyển 4 hướng)
    /// </summary>
    private void HandleNewInputSystem()
    {
        if (!enableDebugHotkeys)
        {
            hasManualArrowInput = false;
            return;
        }

        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        // 1. Di chuyển bằng 4 phím mũi tên (Arrow Keys: Up, Down, Left, Right) - Tách biệt hoàn toàn với phím W, A, S, D của Player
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

        // 2. Tung chiêu khi không bận (Hỗ trợ cả Hàng phím số lẫn Bàn phím số Numpad)
        if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame) CastAttack(0); // Attack 1
        if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame) CastAttack(1); // GumoGumo Slam
        if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame) CastAttack(2); // Flame Breath
        if (keyboard.digit4Key.wasPressedThisFrame || keyboard.numpad4Key.wasPressedThisFrame) CastAttack(3); // Jump Attack
        if (keyboard.digit5Key.wasPressedThisFrame || keyboard.numpad5Key.wasPressedThisFrame) CastAttack(4); // Run Attack (Nút 5)
        if (keyboard.digit6Key.wasPressedThisFrame || keyboard.numpad6Key.wasPressedThisFrame) CastAttack(5); // AttackLT_IG (Nút 6)
        if (keyboard.digit7Key.wasPressedThisFrame || keyboard.numpad7Key.wasPressedThisFrame) CastAttack(6); // IceBallIG (Nút 7)

        // 3. Phím thử nghiệm: Chết (K). (Động tác JumpDown chỉ kích hoạt 1 lần duy nhất khi thấy Player, không được dùng đi dùng lại)
        if (keyboard.kKey.wasPressedThisFrame) Die();
    }

    // ==========================================
    // PHẢN HỒI NHẬN SÁT THƯƠNG & CHỚP ĐỎ GPU
    // ==========================================

    private void HandleOnTakeDamage(Vector3 hitPoint, Vector3 hitDirection, float knockback)
    {
        if (isDead) return;

        // 1. Tinh sat thuong Poise theo gia tri Knockback cua don danh (chuan theo co che Poise trong PlayerFeedback & EnemyFeedback)
        // - Heavy/Counter (knockback >= 1.8f): Counter Attack (2.0f), Skill Q AoeSpell (2.5f) -> 100 Poise
        // - Medium-Heavy (knockback >= 1.0f): Charge Attack Hit 2 (1.2f), Skill E ProjectileSlash (1.0f) -> 70 Poise
        // - Medium (knockback > 0f): Attack 3 (0.8f), Charge Attack Hit 1 (0.6f) -> 50 Poise
        // - Light (knockback == 0f): Attack 1 & Attack 2 -> 35 Poise
        float poiseDmg = 35f;
        if (knockback >= 1.8f) poiseDmg = 100f;
        else if (knockback >= 1.0f) poiseDmg = 70f;
        else if (knockback > 0f) poiseDmg = 50f;

        TakePoiseDamage(poiseDmg);

        // 2. Neu dang trong trang thai Weaken ma mau tut xuong <= 50% HP:
        // Huy trang thai Weaken/dung yen va kich hoat ngay chuoi Phase 2!
        if (isWeakened && health != null && health.CurrentHealth <= health.MaxHealth * 0.5f)
        {
            CancelWeakenForPhase2();
        }
        else if (!isWeakened)
        {
            CheckPhase2Transition();
        }

        FlashHitFeedback();
    }

    /// <summary>
    /// Kích hoạt hiệu ứng chớp trắng phát quang GPU khi trúng đòn (không clone Material, bảo toàn 100% SRP Batcher)
    /// </summary>
    public void FlashHitFeedback()
    {
        if (bossRenderers == null || bossRenderers.Length == 0) return;
        if (flashCoroutine != null) StopCoroutine(flashCoroutine);
        flashCoroutine = StartCoroutine(FlashHitRoutine());
    }

    private System.Collections.IEnumerator FlashHitRoutine()
    {
        if (flashMpb == null) flashMpb = new MaterialPropertyBlock();

        // 1. Ghi đè texture thành màu trắng thuần (Texture2D.whiteTexture)
        // Giúp loại bỏ texture xỉn màu gốc, đưa mô hình về màu trắng tinh khiết chuẩn Souls-like
        flashMpb.SetTexture(BaseMapProp, Texture2D.whiteTexture);
        flashMpb.SetTexture(MainTexProp, Texture2D.whiteTexture);

        // 2. Thiết lập tông màu Base Color
        flashMpb.SetColor(BaseColorProp, hitFlashColor);
        flashMpb.SetColor(ColorProp, hitFlashColor);

        // 3. Tăng cường độ phát sáng (Emission) để nháy chói lóa ngay cả khi boss đứng trong bóng tối
        if (hitFlashEmissionIntensity > 0f)
        {
            Color emissionColor = hitFlashColor * hitFlashEmissionIntensity;
            flashMpb.SetColor(EmissionColorProp, emissionColor);
        }

        for (int i = 0; i < bossRenderers.Length; i++)
        {
            if (bossRenderers[i] != null && bossRenderers[i].enabled)
            {
                bossRenderers[i].SetPropertyBlock(flashMpb);
            }
        }

        yield return new WaitForSeconds(hitFlashDuration);

        ResetFlashColors();
        flashCoroutine = null;
    }

    private void ResetFlashColors()
    {
        if (bossRenderers == null) return;
        for (int i = 0; i < bossRenderers.Length; i++)
        {
            if (bossRenderers[i] != null)
            {
                bossRenderers[i].SetPropertyBlock(null);
            }
        }
    }

    /// <summary>
    /// Nhận sát thương Poise (thanh chịu đòn) từ các đòn đánh của Player theo kiến trúc Souls-like.
    /// Khi Poise tụt về 0 (<= 0.01f), Boss sẽ kích hoạt trạng thái suy yếu WeakenIG (duy nhất 1 lần).
    /// </summary>
    public void TakePoiseDamage(float poiseDamage)
    {
        if (isDead || hasTriggeredWeaken || poiseDamage <= 0f) return;

        currentPoise = Mathf.Max(0f, currentPoise - poiseDamage);
        onPoiseChanged?.Invoke(currentPoise, maxPoise);
        onStaminaChanged?.Invoke(currentPoise, maxPoise);

        if (currentPoise <= 0.01f)
        {
            TriggerWeaken();
        }
    }

    /// <summary>
    /// Các hàm tương thích ngược và alias phụ trợ
    /// </summary>
    public void TakeStaminaDamage(float amount) => TakePoiseDamage(amount);
    public void DeductPoise(float amount) => TakePoiseDamage(amount);
    public void DeductStamina(float amount) => TakePoiseDamage(amount);

    public void TriggerWeaken()
    {
        if (hasTriggeredWeaken || isDead || isPhase2Transitioning) return;
        hasTriggeredWeaken = true;
        if (weakenCoroutine != null) StopCoroutine(weakenCoroutine);
        weakenCoroutine = StartCoroutine(WeakenRoutine());
    }

    private void CancelWeakenForPhase2()
    {
        if (weakenCoroutine != null)
        {
            StopCoroutine(weakenCoroutine);
            weakenCoroutine = null;
        }
        StopTrackedSkillAudio();
        isWeakened = false;
        if (anim != null)
        {
            anim.speed = 1f;
            anim.transform.localPosition = Vector3.zero;
        }
        CheckPhase2Transition();
    }

    private void CommitWeakenPosition(Transform modelTransform, Vector3 originalModelLocalPos)
    {
        if (modelTransform == null) return;

        // 1. Lay vi tri the gioi thuc te ma model/hips da buoc lui toi
        Vector3 targetWorldPos = modelTransform.position;

        // Kiem tra du phong neu root motion tac dong len xuong Hips thay vi modelTransform
        Transform hips = anim != null && anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.Hips) : null;
        if (hips == null && anim != null) hips = anim.transform.Find("mixamorig:Hips");
        if (hips != null && Vector3.Distance(new Vector3(modelTransform.position.x, 0f, modelTransform.position.z), new Vector3(transform.position.x, 0f, transform.position.z)) < 0.1f)
        {
            float hipsDist = Vector3.Distance(new Vector3(hips.position.x, 0f, hips.position.z), new Vector3(transform.position.x, 0f, transform.position.z));
            if (hipsDist > 0.1f)
            {
                targetWorldPos = new Vector3(hips.position.x, transform.position.y, hips.position.z);
            }
        }

        // 2. Bat mat san an toan tai vi tri moi de khong bi lo lung hay lun
        Vector3 groundPos = GetGroundPosition(targetWorldPos);
        Vector3 finalRootPos = new Vector3(targetWorldPos.x, groundPos.y, targetWorldPos.z);

        // 3. Cap nhat vi tri moi vao ROOT transform cua Boss (keo theo Collider, Rigidbody va AI)
        transform.position = finalRootPos;

        // 4. Dat lai localPosition cua model ve goc de model nam khop 100% voi Collider tai vi tri moi
        modelTransform.localPosition = originalModelLocalPos + Vector3.up * weakenVisualHeightOffset;

        // 5. Triet tieu van toc vat ly
        if (rb != null && !rb.isKinematic)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
    }

    private System.Collections.IEnumerator WeakenRoutine()
    {
        isWeakened = true;

        // Dung cac don danh dang thi trien do dang
        CancelActiveAttackCoroutines();
        StopIdleAudio();
        PlayTrackedSkillSfx(poiseBreakSfx, transform.position, am => am.PlayIceGolemPoiseBreak(transform.position, poiseBreakSfx));

        if (facePlayerOnAttack)
        {
            SnapFaceTarget();
        }

        // Triet tieu van toc vat ly de khong bi truot
        if (rb != null && !rb.isKinematic)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        bool prevRootMotion = false;
        if (anim != null)
        {
            anim.applyRootMotion = false;
        }

        Transform modelTransform = anim != null ? anim.transform : null;
        Vector3 originalModelLocalPos = Vector3.zero;

        if (modelTransform != null && weakenVisualHeightOffset != 0f)
        {
            modelTransform.localPosition = originalModelLocalPos + Vector3.up * weakenVisualHeightOffset;
        }

        // Xoa sach trigger ton dong truoc khi kich hoat de khong bao gio bi lap lai
        SafeResetTrigger(WeakenHash);

        // 1. Kich hoat hoat canh WeakenIG truc tiep bang CrossFadeInFixedTime
        int weakenHash = Animator.StringToHash(weakenStateName);
        if (anim != null)
        {
            anim.SetFloat(SpeedHash, 0f);
            if (anim.HasState(0, weakenHash))
            {
                anim.CrossFadeInFixedTime(weakenStateName, 0.15f);
            }
            else
            {
                anim.Play(weakenStateName, 0, 0f);
            }
        }

        // Xoa ngay trigger Weaken de AnyState khong bao gio nhan trigger lan nua
        SafeResetTrigger(WeakenHash);

        // 2. Cho Animator vao state WeakenIG
        yield return null;
        float enterTimeout = 0.6f;
        while (enterTimeout > 0f && anim != null)
        {
            AnimatorStateInfo info = anim.GetCurrentAnimatorStateInfo(0);
            if (info.shortNameHash == weakenHash || info.IsName(weakenStateName))
            {
                break;
            }
            enterTimeout -= Time.deltaTime;
            yield return null;
        }

        // 3. Cho dong tac WeakenIG chay HET TOAN BO do dai clip theo dung toc do ban tua cham (speed = 0.5)
        float maxTimeout = 20f; // Timeout an toan phong ngua
        while (maxTimeout > 0f && !isDead)
        {
            // Neu bi danh tut xuong <= 50% HP trong luc dang Weaken thi lap tuc chot vi tri va chuyen Phase 2
            if (health != null && health.CurrentHealth <= health.MaxHealth * 0.5f)
            {
                CommitWeakenPosition(modelTransform, originalModelLocalPos);
                SafeResetTrigger(WeakenHash);
                if (anim != null)
                {
                    anim.applyRootMotion = prevRootMotion;
                }
                CancelWeakenForPhase2();
                yield break;
            }

            if (anim != null)
            {
                AnimatorStateInfo info = anim.GetCurrentAnimatorStateInfo(0);
                if (info.shortNameHash == weakenHash || info.IsName(weakenStateName))
                {
                    // Khi clip da chay gan het (normalizedTime >= 0.95f) hoac Animator dang transition sang Idle
                    if (info.normalizedTime >= 0.95f || anim.IsInTransition(0))
                    {
                        break;
                    }
                }
                else if (enterTimeout <= 0f)
                {
                    // Da thoat sang state Idle
                    break;
                }
            }
            else
            {
                break;
            }

            maxTimeout -= Time.deltaTime;
            yield return null;
        }

        if (isDead)
        {
            CommitWeakenPosition(modelTransform, originalModelLocalPos);
            SafeResetTrigger(WeakenHash);
            if (anim != null) anim.applyRootMotion = prevRootMotion;
            isWeakened = false;
            yield break;
        }

        // 4. CHỐT VỊ TRÍ LÙI: Chuyen toan bo toa do buoc lui vao ROOT transform cua Boss (chong giat nguoc)
        CommitWeakenPosition(modelTransform, originalModelLocalPos);

        // Xoa trigger de tuyet doi khong the lap lai
        SafeResetTrigger(WeakenHash);

        // 5. KET THUC WEAKEN: Khoi phuc root motion goc, chuyen sang Idle va cho Boss tiep tuc danh NGAY LAP TUC!
        if (anim != null)
        {
            anim.applyRootMotion = prevRootMotion;
            AnimatorStateInfo currentInfo = anim.GetCurrentAnimatorStateInfo(0);
            if (currentInfo.shortNameHash == weakenHash || currentInfo.IsName(weakenStateName))
            {
                anim.CrossFadeInFixedTime("Idle", 0.25f);
            }
        }

        if (modelTransform != null)
        {
            modelTransform.localPosition = originalModelLocalPos;
        }

        isWeakened = false;
        weakenCoroutine = null;
        StopTrackedSkillAudio();

        if (isDead) yield break;

        // Neu sau khi het Weaken ma mau da <= 50% HP thi kich hoat Phase 2 ngay
        if (health != null && health.CurrentHealth <= health.MaxHealth * 0.5f)
        {
            CheckPhase2Transition();
        }
        else
        {
            ApplyCombatPacing();
        }
    }

    private void CheckPhase2Transition()
    {
        if (isPhase2Triggered || isDead || isPhase2Transitioning) return;
        if (health != null && health.CurrentHealth <= health.MaxHealth * 0.5f)
        {
            StartCoroutine(Phase2TransitionRoutine());
        }
    }

    private IEnumerator Phase2TransitionRoutine()
    {
        isPhase2Triggered = true;
        isPhase2Transitioning = true;

        // Dừng và dọn dẹp các đòn đánh đang thi triển dở dang
        CancelActiveAttackCoroutines();
        StopIdleAudio();
        PlayTrackedSkillSfx(phase2TransitionSfx, transform.position, am => am.PlayIceGolemPhase2(transform.position, phase2TransitionSfx));

        if (facePlayerOnAttack)
        {
            SnapFaceTarget();
        }

        // 1. Kích hoạt hoạt cảnh chao đảo 50%HP
        Transform staggerModelTf = anim != null ? anim.transform : null;
        Vector3 origStaggerLocalPos = Vector3.zero;

        // Bu dap do cao model de triet tieu viec chan bi lun xuong dat khi chao dao 50% HP
        if (staggerModelTf != null && phase2StaggerVisualHeightOffset != 0f)
        {
            staggerModelTf.localPosition = origStaggerLocalPos + Vector3.up * phase2StaggerVisualHeightOffset;
        }

        if (anim != null)
        {
            anim.SetFloat(SpeedHash, 0f);
            anim.SetTrigger("50%HP");
            int staggerHash = Animator.StringToHash(phase2StaggerStateName);
            if (anim.HasState(0, staggerHash))
            {
                anim.CrossFadeInFixedTime(phase2StaggerStateName, 0.15f);
            }
            else
            {
                anim.Play(phase2StaggerStateName, 0, 0f);
            }
        }

        // Chờ hết thời lượng hoạt ảnh chao đảo (có kiểm tra hoàn tất normalizedTime)
        float staggerTimer = 0f;
        yield return new WaitForSeconds(0.25f);
        staggerTimer += 0.25f;

        while (staggerTimer < phase2StaggerDuration && !isDead)
        {
            if (anim != null)
            {
                AnimatorStateInfo stInfo = anim.GetCurrentAnimatorStateInfo(0);
                if (stInfo.IsName(phase2StaggerStateName) && stInfo.normalizedTime >= 0.95f)
                {
                    break;
                }
            }
            staggerTimer += Time.deltaTime;
            yield return null;
        }

        // Tra lai do cao goc cua model sau khi dut dong tac chao dao 50% HP
        if (staggerModelTf != null)
        {
            staggerModelTf.localPosition = origStaggerLocalPos;
        }

        StopTrackedSkillAudio();

        if (isDead)
        {
            isPhase2Transitioning = false;
            yield break;
        }

        // 2. Dứt động tác 50%HP: Tự động hất văng Player ra xa 1 khoảng nếu đang ở gần (< 5m)
        Transform playerTf = GetPlayerTarget();
        if (playerTf != null)
        {
            // Tự động hủy khóa mục tiêu (Target Lock) để giải phóng góc nhìn Camera cho Player,
            // tránh việc camera bị ép cứng góc nhìn vào mặt Boss khiến người chơi không thấy đường né đòn phun băng
            TargetLockSystem targetLock = playerTf.GetComponent<TargetLockSystem>();
            if (targetLock == null) targetLock = playerTf.GetComponentInChildren<TargetLockSystem>();
            if (targetLock != null && targetLock.IsLockedOn)
            {
                targetLock.UnlockTarget();
            }

            float dist = Vector3.Distance(transform.position, playerTf.position);
            if (dist < phase2PushRadius)
            {
                Vector3 pushDir = (playerTf.position - transform.position);
                pushDir.y = 0f;
                if (pushDir.sqrMagnitude < 0.001f) pushDir = transform.forward;
                else pushDir.Normalize();

                StartCoroutine(PushPlayerBackRoutine(playerTf, pushDir, phase2PushDistance, phase2PushDuration));

                // Sóng chấn động và âm thanh phát lực hất văng
                SpawnPhase2PushVfx(transform.position + Vector3.up * 0.5f);
                if (phase2PushSfx != null)
                {
                    AudioSource.PlayClipAtPoint(phase2PushSfx, transform.position);
                }
            }
        }

        // 3. Đánh dấu chính thức kích hoạt Phase 2 (Mở khóa Skill 3 & Skill 7)
        isPhase2 = true;
        isPhase2Transitioning = false;

        // Xóa trigger chao đảo để tránh kích hoạt lại
        if (anim != null)
        {
            anim.ResetTrigger(phase2StaggerStateName);
        }

        // Đợi cú hất văng kết thúc và thêm một khoảng đệm an toàn để Player kịp định thần, quan sát và di chuyển né tránh
        yield return new WaitForSeconds(phase2PushDuration + 0.6f);

        if (isDead)
        {
            isPhase2Transitioning = false;
            yield break;
        }

        // 4. Bước 1: Tung ngay Kỹ năng Roaring (Phun lửa Flame Breath)
        if (facePlayerOnAttack)
        {
            SnapFaceTarget();
        }
        TriggerAttackCooldown(2);
        yield return StartCoroutine(FlameBreathRoutine());

        if (isDead)
        {
            isPhase2Transitioning = false;
            yield break;
        }

        // 5. Bước 2: Sau Roaring thì chờ đúng 4 giây (giữ cự ly, nhìn Player)
        float wait4s = 3.0f; // Da doi thanh cho dung 3s theo yeu cau
        while (wait4s > 0f && !isDead)
        {
            wait4s -= Time.deltaTime;
            Transform target = GetPlayerTarget();
            if (target != null)
            {
                SmoothFaceTarget(target, 120f);
            }
            yield return null;
        }

        if (isDead)
        {
            isPhase2Transitioning = false;
            yield break;
        }

        // 6. Bước 3: Sau 4s, thực hiện kỹ năng 7 ném cầu (Ice Ball - bắn 3 quả cầu băng)
        if (facePlayerOnAttack)
        {
            SnapFaceTarget();
        }
        TriggerAttackCooldown(6);
        yield return StartCoroutine(IceBallRoutine());

        // 7. Bước 4: Hoàn tất chuỗi mở màn Phase 2! Trả quyền để Boss tiếp tục tự tính toán sử dụng skill hợp lý
        isPhase2Transitioning = false;
        ApplyCombatPacing();
    }

    private void CancelActiveAttackCoroutines()
    {
        isAttack1Active = false;
        isGumoGumoAttacking = false;
        isFlameBreathing = false;
        isJumpingAttack = false;
        isRunAttacking = false;
        isAttackLTActive = false;
        isIceBallCasting = false;

        if (activeFlameInstance != null)
        {
            Destroy(activeFlameInstance);
            activeFlameInstance = null;
        }
        if (activeIceBallChargeInstance != null)
        {
            Destroy(activeIceBallChargeInstance);
            activeIceBallChargeInstance = null;
        }

        DisableHandAuras();
        DisableRunAura();
        StopTrackedSkillAudio();
        RestoreRunAttackPhysicsState();
        if (anim != null) anim.speed = 1f;
    }

    private void StopIdleAudio()
    {
        idleAudioTimer = 0f;
        if (activeIdleAudioSource != null && activeIdleAudioSource.isPlaying && activeIdleAudioSource.clip == (idleSfx != null ? idleSfx : (AudioManager.HasInstance ? AudioManager.Instance.IceGolemIdleClip : null)))
        {
            activeIdleAudioSource.Stop();
        }
        activeIdleAudioSource = null;
    }

    private void StopTrackedSkillAudio()
    {
        if (jumpAudioStopCoroutine != null)
        {
            StopCoroutine(jumpAudioStopCoroutine);
            jumpAudioStopCoroutine = null;
        }

        for (int i = 0; i < activeSkillAudioEntries.Count; i++)
        {
            var entry = activeSkillAudioEntries[i];
            if (entry.source != null && entry.source.isPlaying && entry.source.clip == entry.clip)
            {
                entry.source.Stop();
            }
        }
        activeSkillAudioEntries.Clear();
    }

    private void PlayTrackedSkillSfx(AudioClip localFallback, Vector3 pos, System.Func<AudioManager, AudioSource> playFunc)
    {
        if (AudioManager.HasInstance)
        {
            AudioSource src = playFunc != null ? playFunc(AudioManager.Instance) : null;
            if (src != null && src.clip != null)
            {
                activeSkillAudioEntries.Add((src, src.clip));
            }
        }
        else if (localFallback != null)
        {
            AudioSource.PlayClipAtPoint(localFallback, pos);
        }
    }

    private IEnumerator StopSkillAudioWhenStateExits(string stateName, float maxWaitDuration)
    {
        if (anim == null) yield break;

        float enterTimeout = 0.25f;
        while (enterTimeout > 0f && anim != null)
        {
            var cur = anim.GetCurrentAnimatorStateInfo(0);
            if (cur.IsName(stateName)) break;
            enterTimeout -= Time.deltaTime;
            yield return null;
        }

        float timer = 0f;
        while (timer < maxWaitDuration && anim != null)
        {
            var cur = anim.GetCurrentAnimatorStateInfo(0);
            if (!cur.IsName(stateName) && !anim.IsInTransition(0))
            {
                break;
            }
            timer += Time.deltaTime;
            yield return null;
        }

        jumpAudioStopCoroutine = null;
        StopTrackedSkillAudio();
    }

    private void PlayIceGolemSfx(AudioClip localFallback, Vector3 pos, System.Action<AudioManager> playAction)
    {
        if (AudioManager.HasInstance)
        {
            playAction?.Invoke(AudioManager.Instance);
        }
        else if (localFallback != null)
        {
            AudioSource.PlayClipAtPoint(localFallback, pos);
        }
    }

    private IEnumerator PushPlayerBackRoutine(Transform playerTf, Vector3 pushDir, float distance, float duration)
    {
        if (playerTf == null) yield break;
        CharacterController cc = playerTf.GetComponent<CharacterController>();
        float elapsed = 0f;
        float speed = distance / Mathf.Max(duration, 0.05f);

        while (elapsed < duration && playerTf != null)
        {
            float step = speed * Time.deltaTime;
            if (cc != null && cc.enabled)
            {
                cc.Move(pushDir * step);
            }
            else
            {
                playerTf.position += pushDir * step;
            }
            elapsed += Time.deltaTime;
            yield return null;
        }
    }

    private void SpawnPhase2PushVfx(Vector3 position)
    {
        GameObject vfxPrefab = phase2ShockwaveVfxPrefab != null 
            ? phase2ShockwaveVfxPrefab 
            : (gumoShockwaveVfx != null ? gumoShockwaveVfx : jumpAttackShockwaveVfx);
            
        if (vfxPrefab != null)
        {
            GameObject vfxInstance = Instantiate(vfxPrefab, position, Quaternion.identity);
            vfxInstance.transform.localScale = Vector3.one * 1.5f;
            Destroy(vfxInstance, 3.0f);
        }
    }

    public void ApplyCombatPacing()
    {
        float delay = isPhase2 ? Random.Range(phase2PacingMin, phase2PacingMax) : Random.Range(phase1PacingMin, phase1PacingMax);
        nextAttackAllowedTime = Time.time + delay;
    }

        public bool CanCastAttack(int attackIndex)
    {
        if (IsBusy() || isPhase2Transitioning) return false;

        // Kỹ năng 3 (Flame Breath - index 2) và Kỹ năng 7 (Ice Ball - index 6) bị KHÓA ở Phase 1:
        if (!isPhase2 && (attackIndex == 2 || attackIndex == 6))
        {
            return false;
        }

        // Không cho phép dùng 1 chiêu 2 lần liên tục (buộc phải dùng xen kẽ chiêu khác):
        if (preventConsecutiveSkillSpam && attackIndex == lastCastAttackIndex)
        {
            return false;
        }

        // Kiểm tra nhịp nghỉ Combat Pacing (4.0-4.5s ở Phase 1, 3.0-3.5s ở Phase 2):
        if (Time.time < nextAttackAllowedTime)
        {
            return false;
        }

        // Nếu là chiêu lớn (1: GumoGumo, 2: Flame, 3: JumpAttack, 4: RunAttack, 6: IceBall), phải cách chiêu lớn trước ít nhất specialSkillGlobalCooldown
        bool isSpecial = (attackIndex == 1 || attackIndex == 2 || attackIndex == 3 || attackIndex == 4 || attackIndex == 6);
        if (isSpecial && Time.time < lastSpecialSkillTime + specialSkillGlobalCooldown)
        {
            return false;
        }

        switch (attackIndex)
        {
            case 0: return Time.time >= lastAttack1Time + attack1Cooldown;
            case 1: return Time.time >= lastGumoGumoTime + gumoGumoCooldown;
            case 2: return Time.time >= lastFlameBreathTime + flameBreathCooldown;
            case 3: return Time.time >= lastJumpAttackTime + jumpAttackCooldown;
            case 4: return Time.time >= lastRunAttackTime + runAttackCooldown;
            case 5: return Time.time >= lastAttackLTTime + attackLTCooldown;
            case 6: return Time.time >= lastIceBallTime + iceBallCooldown;
            default: return false;
        }
    }

    /// <summary>
    /// Trả về tỷ lệ hồi chiêu chuẩn hóa từ 0.0 (đã sẵn sàng) đến 1.0 (vừa dùng xong) - Dành riêng cho ML-Agents
    /// </summary>
    public float GetCooldownNormalized(int attackIndex)
    {
        float remaining = GetRemainingCooldown(attackIndex);
        float maxCd = GetMaxCooldown(attackIndex);
        if (maxCd <= 0.0001f) return 0f;
        return Mathf.Clamp01(remaining / maxCd);
    }

    /// <summary>
    /// Trả về số giây còn lại trước khi chiêu hồi xong
    /// </summary>
    public float GetRemainingCooldown(int attackIndex)
    {
        float lastTime;
        float maxCd;
        switch (attackIndex)
        {
            case 0: lastTime = lastAttack1Time; maxCd = attack1Cooldown; break;
            case 1: lastTime = lastGumoGumoTime; maxCd = gumoGumoCooldown; break;
            case 2: lastTime = lastFlameBreathTime; maxCd = flameBreathCooldown; break;
            case 3: lastTime = lastJumpAttackTime; maxCd = jumpAttackCooldown; break;
            case 4: lastTime = lastRunAttackTime; maxCd = runAttackCooldown; break;
            case 5: lastTime = lastAttackLTTime; maxCd = attackLTCooldown; break;
            case 6: lastTime = lastIceBallTime; maxCd = iceBallCooldown; break;
            default: return 0f;
        }
        return Mathf.Max(0f, (lastTime + maxCd) - Time.time);
    }

    public float GetMaxCooldown(int attackIndex)
    {
        switch (attackIndex)
        {
            case 0: return attack1Cooldown;
            case 1: return gumoGumoCooldown;
            case 2: return flameBreathCooldown;
            case 3: return jumpAttackCooldown;
            case 4: return runAttackCooldown;
            case 5: return attackLTCooldown;
            case 6: return iceBallCooldown;
            default: return 1f;
        }
    }

    private void TriggerAttackCooldown(int attackIndex)
    {
        lastCastAttackIndex = attackIndex;
        bool isSpecial = (attackIndex == 1 || attackIndex == 2 || attackIndex == 3 || attackIndex == 4 || attackIndex == 6);
        if (isSpecial)
        {
            lastSpecialSkillTime = Time.time;
        }

        switch (attackIndex)
        {
            case 0: lastAttack1Time = Time.time; break;
            case 1: lastGumoGumoTime = Time.time; break;
            case 2: lastFlameBreathTime = Time.time; break;
            case 3: lastJumpAttackTime = Time.time; break;
            case 4: lastRunAttackTime = Time.time; break;
            case 5: lastAttackLTTime = Time.time; break;
            case 6: lastIceBallTime = Time.time; break;
        }
    }

    /// <summary>
    /// Đặt lại toàn bộ thời gian hồi chiêu về 0 (sẵn sàng sử dụng ngay) - Dùng khi bắt đầu Episode mới trong ML-Agents
    /// </summary>
    public void ResetAllCooldowns()
    {
        lastAttack1Time = -999f;
        lastGumoGumoTime = -999f;
        lastFlameBreathTime = -999f;
        lastJumpAttackTime = -999f;
        lastRunAttackTime = -999f;
        lastAttackLTTime = -999f;
        lastIceBallTime = -999f;
        lastSpecialSkillTime = -999f;
        lastCastAttackIndex = -1;
        nextAttackAllowedTime = 0f;
    }

    // ==========================================
    // CÁC HÀM CÔNG KHAI (DÙNG CHO PHÍM HOẶC ML-AGENTS)
    // ==========================================

    /// <summary>
    /// Nhận lệnh di chuyển 4 hướng (từ AI Agent hoặc bàn phím), nạp vào bộ nội suy làm mượt (Locomotion Engine)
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

    /// <summary>
    /// Động cơ nội suy di chuyển mượt mà (Locomotion Engine) chạy liên tục ở TỪNG FRAME UPDATE.
    /// Triệt tiêu 100% hiện tượng khựng giật, giật chân, xung đột giữa AI/Input và PhysX.
    /// </summary>
    private void UpdateLocomotion(float dt)
    {
        if (anim == null) return;

        if (IsBusy())
        {
            StopIdleAudio();
            walkAudioTimer = 0f;
            desiredMoveInput = Vector2.zero;
            currentSmoothMoveInput = Vector2.zero;
            currentSmoothSpeed = 0f;
            currentActiveMoveType = 0;
            anim.SetFloat(SpeedHash, 0f, locomotionDampTime, dt);
            anim.SetInteger(MoveTypeHash, 0);
            anim.SetFloat(MoveXHash, 0f, locomotionDampTime, dt);
            anim.SetFloat(MoveZHash, 0f, locomotionDampTime, dt);
            return;
        }

        // Tự động dừng nếu quá 0.45s không có lệnh di chuyển từ AI hay bàn phím
        if (!hasManualArrowInput && (Time.time - lastMoveCommandTime > 0.45f))
        {
            desiredMoveInput = Vector2.zero;
        }

        // 1. Gia tốc nội suy làm mượt đầu vào di chuyển (Smooth Accel/Decel)
        float accel = (desiredMoveInput.sqrMagnitude > 0.01f) ? moveAcceleration : moveDeceleration;
        currentSmoothMoveInput = Vector2.MoveTowards(currentSmoothMoveInput, desiredMoveInput, accel * dt);
        currentSmoothSpeed = currentSmoothMoveInput.magnitude;

        // 2. Xoay mặt mượt mà về phía Player khi đang rảnh rỗi hoặc đang di chuyển
        if (alwaysFacePlayer)
        {
            Transform target = GetPlayerTarget();
            if (target != null)
            {
                SmoothFaceTarget(target, facePlayerSpeed);
            }
        }

        // 3. Khóa PhysX can thiệp để di chuyển hoàn toàn trơn tru theo render frame
        if (rb != null && !rb.isKinematic)
        {
            rb.linearVelocity = Vector3.zero;
            rb.isKinematic = true;
        }

        // 4. Thực hiện di chuyển vị trí ở TỪNG FRAME hiển thị
        if (currentSmoothSpeed > 0.02f)
        {
            Vector3 moveDir = (transform.forward * currentSmoothMoveInput.y + transform.right * currentSmoothMoveInput.x);
            if (moveDir.sqrMagnitude > 1f) moveDir.Normalize();

            float moveDist = (moveSpeed * currentSmoothSpeed) * dt;

            // Kiểm tra va chạm vật cản/tường arena trước khi cập nhật vị trí
            LayerMask mask = obstacleLayer;
            int obstacleNamedLayer = LayerMask.NameToLayer("Obstacle");
            if (obstacleNamedLayer != -1) mask |= (1 << obstacleNamedLayer);

            Vector3 rayOrigin = transform.position + Vector3.up * 1.5f;
            float checkDist = moveDist + 0.8f;
            if (Physics.SphereCast(rayOrigin, 0.8f, moveDir, out RaycastHit wallHit, checkDist, mask, QueryTriggerInteraction.Ignore))
            {
                // Trượt dọc theo mặt phẳng tường thay vì xuyên tường hay đứng khựng
                Vector3 slideDir = Vector3.ProjectOnPlane(moveDir, wallHit.normal);
                slideDir.y = 0f;
                if (slideDir.sqrMagnitude > 0.01f)
                {
                    moveDir = slideDir.normalized;
                }
                else
                {
                    moveDist = 0f;
                }
            }

            Vector3 nextPos = transform.position + moveDir * moveDist;

            // Bám sát cao độ mặt sàn an toàn để chân không bị lún hay lơ lửng
            Vector3 groundPos = GetGroundPosition(nextPos, false);
            nextPos.y = groundPos.y;

            transform.position = nextPos;
        }

        // 5. Cập nhật Animator mượt mà bằng DampTime (chống giật hoạt ảnh)
        anim.SetFloat(SpeedHash, currentSmoothSpeed, locomotionDampTime, dt);
        anim.SetFloat(MoveXHash, currentSmoothMoveInput.x, locomotionDampTime, dt);
        anim.SetFloat(MoveZHash, currentSmoothMoveInput.y, locomotionDampTime, dt);

        // 6. Xác định MoveType theo cơ chế trễ (Hysteresis) để Animator Controller tự động chuyển hướng mượt mà
        int newMoveType = currentActiveMoveType;
        if (currentSmoothSpeed >= 0.12f)
        {
            if (Mathf.Abs(currentSmoothMoveInput.y) >= Mathf.Abs(currentSmoothMoveInput.x) * 0.85f)
            {
                newMoveType = (currentSmoothMoveInput.y > 0f) ? 1 : 2; // 1 = Walk tới, 2 = WalkBackIG lùi
            }
            else
            {
                newMoveType = (currentSmoothMoveInput.x > 0f) ? 4 : 3; // 4 = WalkRightIG phải, 3 = WalkLeftIG trái
            }
        }
        else if (currentSmoothSpeed < 0.05f)
        {
            newMoveType = 0; // 0 = Idle
        }

        if (newMoveType != currentActiveMoveType)
        {
            currentActiveMoveType = newMoveType;
            anim.SetInteger(MoveTypeHash, currentActiveMoveType);
        }

        // 7. Âm thanh di chuyển chung (Walk_IG) & đứng yên (Idle_IG)
        if (currentSmoothSpeed >= 0.12f)
        {
            StopIdleAudio();
            float walkInterval = AudioManager.HasInstance ? AudioManager.Instance.IceGolemWalkFootstepInterval : 0.65f;
            walkAudioTimer += dt;
            if (walkAudioTimer >= walkInterval)
            {
                walkAudioTimer = 0f;
                PlayIceGolemSfx(walkSfx, transform.position, am => am.PlayIceGolemWalk(transform.position, walkSfx));
            }
        }
        else if (currentSmoothSpeed < 0.05f && !isCinematicStandby && !isOpeningSequence && !isDead)
        {
            float walkInterval = AudioManager.HasInstance ? AudioManager.Instance.IceGolemWalkFootstepInterval : 0.65f;
            walkAudioTimer = walkInterval * 0.6f; // Bước đầu tiên phát ngay khi bắt đầu đi
            float idleInterval = AudioManager.HasInstance ? AudioManager.Instance.IceGolemIdleInterval : 9.0f;
            idleAudioTimer += dt;
            if (idleAudioTimer >= idleInterval)
            {
                idleAudioTimer = 0f;
                if (AudioManager.HasInstance)
                {
                    activeIdleAudioSource = AudioManager.Instance.PlayIceGolemIdle(transform.position, idleSfx);
                }
                else if (idleSfx != null)
                {
                    AudioSource.PlayClipAtPoint(idleSfx, transform.position);
                }
            }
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

        switch (attackIndex)
        {
            case 0: PlayAttack1(); break;
            case 1: PlayGumoGumoAttack(); break;
            case 2: PlayFlameBreathAttack(); break;
            case 3: PlayJumpAttack(); break;
            case 4: PlayRunAttack(); break;
            case 5: PlayAttackLT(); break;
            case 6: PlayIceBall(); break;
        }

        pendingForceTimingMixup = null;
    }

    /// <summary>
    /// Kiểm tra xem chiêu thức hiện tại có kích hoạt Timing Mixup (giữ nhịp đòn lấy đà) hay không.
    /// Loại trừ hoàn toàn Chiêu 4 (Jump Attack - index 3) và Chiêu 7 (Ice Ball - index 6).
    /// </summary>
    public bool ShouldApplyTimingMixup(int attackIndex)
    {
        if (attackIndex == 3 || attackIndex == 6) return false;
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

        // 1. Chờ hoạt ảnh chạy tự nhiên để giơ tay/vũ khí lên đỉnh lấy đà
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
                if (facePlayerOnAttack)
                {
                    SmoothFaceTarget(GetPlayerTarget(), facePlayerSpeed * 0.5f);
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

    // =========================================================================
    // COROUTINE ATTACK 1 (BASIC ATTACK - CÚ ĐÁNH CƠ BẢN VÀ HIỆU ỨNG IMPACT)
    // =========================================================================

    public void PlayAttack1()
    {
        if (isAttack1Active || isJumpingDown || isJumpingAttack || isGumoGumoAttacking || isFlameBreathing) return;
        TriggerAttackCooldown(0);
        StartCoroutine(Attack1Routine());
    }

    private IEnumerator Attack1Routine()
    {
        isAttack1Active = true;

        // Tự động xoay người đối diện chuẩn xác về phía đối thủ trước khi vung nắm đấm
        if (facePlayerOnAttack)
        {
            SnapFaceTarget();
        }

        anim.SetTrigger(AttackHash);

        // Timing Mixup (Khựng lấy đà 0.5s - 0.8s)
        float holdTime = GetRandomHoldDuration(0);
        if (holdTime > 0f)
        {
            yield return StartCoroutine(HoldWindupRoutine(holdTime));
            float remainingHitDelay = Mathf.Max(0f, attack1HitDelay - windupWaitTime);
            if (remainingHitDelay > 0f)
            {
                yield return new WaitForSeconds(remainingHitDelay);
            }
        }
        else
        {
            // 1. Chờ đến đúng thời điểm cánh tay vung tới mục tiêu (Hit Delay chuẩn)
            if (attack1HitDelay > 0f)
            {
                yield return new WaitForSeconds(attack1HitDelay);
            }
        }

        // 2. Thực hiện quét va chạm và gây sát thương / sinh hiệu ứng Impact
        PerformAttack1HitCheck();

        // 3. Chờ cho animation Attack chuyển hoàn tất về Idle
        while (anim != null && anim.GetCurrentAnimatorStateInfo(0).IsName("Attack"))
        {
            yield return null;
        }

        StopTrackedSkillAudio();
        isAttack1Active = false;
        ApplyCombatPacing();
    }

    private void PerformAttack1HitCheck()
    {
        Transform target = GetPlayerTarget();
        Vector3 hitDirection = transform.forward;
        float effectiveDist = attack1HitDistance;

        // Nếu có mục tiêu Player trong tầm, căn chỉnh tâm đánh thẳng vào vị trí Player
        if (target != null)
        {
            Vector3 toTarget = target.position - transform.position;
            toTarget.y = 0f;
            float dist = toTarget.magnitude;
            if (dist > 0.1f)
            {
                hitDirection = toTarget.normalized;
                effectiveDist = Mathf.Clamp(dist, 1.2f, attack1HitDistance + 0.6f);
            }
        }

        Vector3 hitCenter = transform.position + hitDirection * effectiveDist + Vector3.up * attack1HitHeight;
        PlayTrackedSkillSfx(attack1HitSfx, hitCenter, am => am.PlayIceGolemSkill1(hitCenter, attack1HitSfx));

        LayerMask queryMask = targetLayers.value != 0 ? targetLayers : (LayerMask)(1 << LayerMask.NameToLayer("Player"));
        Collider[] hitColliders = Physics.OverlapSphere(hitCenter, attack1HitRadius, queryMask);
        bool hasHitTarget = false;
        HashSet<IDamageable> hitDamageables = new HashSet<IDamageable>();

        foreach (Collider col in hitColliders)
        {
            if (col.transform.root == transform.root) continue;

            IDamageable damageable = col.GetComponentInParent<IDamageable>();
            if (damageable == null && target != null && col.transform.root == target.root)
            {
                damageable = target.GetComponentInChildren<IDamageable>();
            }

            if (damageable != null && hitDamageables.Add(damageable))
            {
                hasHitTarget = true;
                Vector3 hitPoint = col.ClosestPoint(hitCenter);
                Vector3 hitDir = (hitPoint - transform.position).normalized;
                if (hitDir.sqrMagnitude < 0.001f) hitDir = transform.forward;

                damageable.TakeDamage(attack1Damage, hitPoint, hitDir, attack1Knockback, transform);

                // Kích hoạt hiệu ứng Impact tại vị trí trúng đòn
                SpawnAttack1ImpactVfx(hitPoint, Quaternion.LookRotation(-hitDir, Vector3.up));
            }
        }

        if (hasHitTarget)
        {
            StartCoroutine(TriggerCameraShake(0.18f, 0.15f));
        }
    }

    private void SpawnAttack1ImpactVfx(Vector3 position, Quaternion rotation)
    {
        if (attack1ImpactVfxPrefab == null)
        {
#if UNITY_EDITOR
            AutoAssignVfx();
#endif
        }

        if (attack1ImpactVfxPrefab != null)
        {
            if (attack1VfxDelay > 0f)
            {
                StartCoroutine(DelayedSpawnAttack1Vfx(position, rotation, attack1VfxDelay));
            }
            else
            {
                InstantiateAttack1Vfx(position, rotation);
            }
        }
    }

    private IEnumerator DelayedSpawnAttack1Vfx(Vector3 position, Quaternion rotation, float delay)
    {
        yield return new WaitForSeconds(delay);
        InstantiateAttack1Vfx(position, rotation);
    }

    private void InstantiateAttack1Vfx(Vector3 position, Quaternion rotation)
    {
        if (attack1ImpactVfxPrefab == null) return;

        GameObject vfxInstance = Instantiate(attack1ImpactVfxPrefab, position, rotation);
        vfxInstance.transform.localScale = Vector3.one * attack1ImpactVfxScale;

        ParticleSystem[] psList = vfxInstance.GetComponentsInChildren<ParticleSystem>();
        foreach (var ps in psList)
        {
            var main = ps.main;
            main.startSizeMultiplier *= attack1ImpactVfxScale;
            ps.Play();
        }

        Destroy(vfxInstance, 2.5f);
    }

    public void PlayJumpDown()
    {
        TriggerOpeningJumpDownSequence();
    }

    public void PlayJumpAttack()
    {
        if (isJumpingDown || isJumpingAttack || isGumoGumoAttacking || isFlameBreathing || isRunAttacking || isAttackLTActive || isIceBallCasting) return;
        TriggerAttackCooldown(3);
        StartCoroutine(JumpAttackRoutine());
    }

    public void PlayGumoGumoAttack()
    {
        if (isJumpingDown || isJumpingAttack || isGumoGumoAttacking || isFlameBreathing || isRunAttacking || isAttackLTActive || isIceBallCasting) return;
        TriggerAttackCooldown(1);
        StartCoroutine(GumoGumoRoutine());
    }

    public void PlayFlameBreathAttack()
    {
        if (isJumpingDown || isJumpingAttack || isGumoGumoAttacking || isFlameBreathing || isRunAttacking || isAttackLTActive || isIceBallCasting) return;
        TriggerAttackCooldown(2);
        StartCoroutine(FlameBreathRoutine());
    }

    public void PlayRunAttack()
    {
        if (isJumpingDown || isJumpingAttack || isGumoGumoAttacking || isFlameBreathing || isRunAttacking || isAttackLTActive || isIceBallCasting) return;
        TriggerAttackCooldown(4);
        StartCoroutine(RunAttackRoutine());
    }

    public void PlayAttackLT()
    {
        if (isJumpingDown || isJumpingAttack || isGumoGumoAttacking || isFlameBreathing || isRunAttacking || isAttackLTActive || isIceBallCasting) return;
        TriggerAttackCooldown(5);
        StartCoroutine(AttackLTRoutine());
    }

    public void PlayIceBall()
    {
        if (isJumpingDown || isJumpingAttack || isGumoGumoAttacking || isFlameBreathing || isRunAttacking || isAttackLTActive || isIceBallCasting) return;
        TriggerAttackCooldown(6);
        StartCoroutine(IceBallRoutine());
    }

    private void SafeResetTrigger(int paramHash)
    {
        if (anim == null) return;
        foreach (var p in anim.parameters)
        {
            if (p.nameHash == paramHash)
            {
                anim.ResetTrigger(paramHash);
                return;
            }
        }
    }

    private void SafeResetTrigger(string paramName)
    {
        if (anim == null) return;
        foreach (var p in anim.parameters)
        {
            if (p.name.Equals(paramName, System.StringComparison.OrdinalIgnoreCase))
            {
                anim.ResetTrigger(p.nameHash);
                return;
            }
        }
    }

    private void SafeSetTrigger(int paramHash)
    {
        if (anim == null) return;
        foreach (var p in anim.parameters)
        {
            if (p.nameHash == paramHash)
            {
                anim.SetTrigger(paramHash);
                return;
            }
        }
    }

    public void Die()
    {
        if (isDead) return;
        isDead = true;
        isWeakened = false;
        if (weakenCoroutine != null)
        {
            StopCoroutine(weakenCoroutine);
            weakenCoroutine = null;
        }
        if (anim != null) anim.speed = 1f;
        OnBossDefeated?.Invoke();
        BossEncounterEvents.RaiseBossDefeated(this);

        // Thưởng EXP cho Player khi hạ gục Boss (Scale theo độ sâu tầng)
        int currentFloor = GameManager.HasInstance ? GameManager.Instance.CurrentFloor : 1;
        int expToReward = InfiniteLabyrinth.Progression.DungeonDifficultyScaler.GetBossExpReward(currentFloor);
        if (InfiniteLabyrinth.Progression.PlayerProgression.HasInstance)
        {
            InfiniteLabyrinth.Progression.PlayerProgression.Instance.GainExp(expToReward);
            Debug.Log($"<color=gold>[IceGolem Defeated]</color> 🏆 Người chơi nhận +{expToReward} EXP khi hạ gục Ice Golem (Tầng {currentFloor})!");
        }

        if (activeFlameInstance != null)
        {
            Destroy(activeFlameInstance);
            activeFlameInstance = null;
        }

        if (activeIceBallChargeInstance != null)
        {
            Destroy(activeIceBallChargeInstance);
            activeIceBallChargeInstance = null;
        }

        DisableHandAuras();
        DisableRunAura();
        StopIdleAudio();
        StopTrackedSkillAudio();
        StopAllCoroutines();
        ResetFlashColors();

        PlayTrackedSkillSfx(deathSfx, transform.position, am => am.PlayIceGolemDead(transform.position, deathSfx));

        // Tắt Collider để người chơi không tiếp tục chém trúng xác
        if (bossCollider != null) bossCollider.enabled = false;
        else
        {
            Collider col = GetComponent<Collider>();
            if (col != null) col.enabled = false;
        }

        if (rb != null)
        {
            if (!rb.isKinematic) rb.linearVelocity = Vector3.zero;
            rb.isKinematic = true;
        }

        if (anim != null)
        {
            anim.SetFloat(SpeedHash, 0f);
            SafeResetTrigger(DeadHash);
            SafeResetTrigger(WeakenHash);
            anim.speed = 1f;
            anim.CrossFadeInFixedTime("Dead", 0.15f);
        }
    }

    /// <summary>
    /// Hồi sinh Boss để bắt đầu hiệp đấu mới (Reset trạng thái chết, bật lại Collider, reset Animation và Cooldowns)
    /// </summary>
    public void Revive()
    {
        StopIdleAudio();
        StopTrackedSkillAudio();
        isDead = false;
        isPhase2 = false;
        ApplyBossStats();
        int currentFloor = GameManager.HasInstance ? GameManager.Instance.CurrentFloor : 1;
        ApplyFloorScaling(currentFloor);
        isWeakened = false;
        isCinematicStandby = false;
        if (weakenCoroutine != null)
        {
            StopCoroutine(weakenCoroutine);
            weakenCoroutine = null;
        }
        isPhase2Triggered = false;
        isPhase2Transitioning = false;
        ApplyCombatPacing();
        isAttack1Active = false;
        isJumpingDown = false;
        isJumpingAttack = false;
        isGumoGumoAttacking = false;
        isFlameBreathing = false;
        isRunAttacking = false;
        isAttackLTActive = false;
        isIceBallCasting = false;

        if (activeFlameInstance != null)
        {
            Destroy(activeFlameInstance);
            activeFlameInstance = null;
        }

        if (activeIceBallChargeInstance != null)
        {
            Destroy(activeIceBallChargeInstance);
            activeIceBallChargeInstance = null;
        }

        DisableHandAuras();
        DisableRunAura();
        ResetFlashColors();
        StopAllCoroutines();

        if (bossCollider != null) bossCollider.enabled = true;
        else
        {
            Collider col = GetComponent<Collider>();
            if (col != null) col.enabled = true;
        }

        if (rb != null)
        {
            rb.isKinematic = false;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        if (anim != null)
        {
            anim.speed = 1f;
            anim.applyRootMotion = false;
            SafeResetTrigger(DeadHash);
            SafeResetTrigger(RoaringHash);
            SafeResetTrigger(JumpAttackHash);
            SafeResetTrigger(GumoGumoHash);
            SafeResetTrigger(RunAttackHash);
            SafeResetTrigger(AttackLTIGHash);
            SafeResetTrigger(IceBallIGHash);
            SafeResetTrigger(WeakenHash);
            SafeResetTrigger(phase2StaggerStateName);
            anim.Play("Idle", 0, 0f);
            anim.SetFloat(SpeedHash, 0f);
        }

        ResetAllCooldowns();
        CleanupResidualShockwaves();
    }

    /// <summary>
    /// Dọn sạch mọi đối tượng vòng xoáy LineRenderer còn tồn đọng trên sàn đấu
    /// </summary>
    public void CleanupResidualShockwaves()
    {
        GameObject[] oldRings = GameObject.FindObjectsByType<GameObject>(FindObjectsSortMode.None);
        foreach (var obj in oldRings)
        {
            if (obj != null && obj.name.StartsWith("ClockwiseShockwaveRing"))
            {
                Destroy(obj);
            }
        }
    }

    // =========================================================================
    // COROUTINE ATTACK 3 (FLAME BREATH - THỔI LỬA TỪ MẶT DI CHUYỂN THEO XƯƠNG)
    // =========================================================================

    private IEnumerator FlameBreathRoutine()
    {
        isFlameBreathing = true;

        // Tự động xoay người đối diện chuẩn xác về phía đối thủ trước khi gầm và phun lửa
        if (facePlayerOnAttack)
        {
            SnapFaceTarget();
        }

        // 1. Kích hoạt animation AttackRoaring (dùng CrossFade và reset sạch trigger để không bao giờ bị phát lặp lại lần 2)
        if (anim != null)
        {
            anim.ResetTrigger(phase2StaggerStateName);
            anim.ResetTrigger(RoaringHash);
            anim.CrossFadeInFixedTime("AttackRoaring", 0.15f);
        }

        // Timing Mixup (Khựng lấy hơi gồng ngực 0.5s - 0.8s)
        float flameHold = GetRandomHoldDuration(2);
        if (flameHold > 0f)
        {
            yield return StartCoroutine(HoldWindupRoutine(flameHold));
        }

        // 2. Chờ giai đoạn Boss ngửa người lấy hơi trước khi thổi lửa
        float remainingFlamePrep = Mathf.Max(0f, flameStartTime - (flameHold > 0f ? windupWaitTime : 0f));
        float prepTimer = 0f;
        while (prepTimer < remainingFlamePrep)
        {
            prepTimer += Time.deltaTime;
            yield return null;
        }

        // 3. Khởi tạo hiệu ứng ngọn lửa Flame Thrower
        if (flameVfxPrefab == null)
        {
#if UNITY_EDITOR
            AutoAssignVfx();
#endif
        }

        if (mouthBone != null)
        {
            cachedInitialMouthHeightOffset = mouthBone.position.y - transform.position.y;
        }

        if (flameVfxPrefab != null)
        {
            Vector3 startPos = GetMouthPosition();
            Vector3 startDir = GetFlameDirection();
            Quaternion startRot = (startDir.sqrMagnitude > 0.001f) 
                ? Quaternion.LookRotation(startDir, Vector3.up) 
                : transform.rotation;

            // Khởi tạo instance độc lập trong World Space để không bị phụ thuộc vào scale của xương FBX
            activeFlameInstance = Instantiate(flameVfxPrefab, startPos, startRot);

            // Điều chỉnh ĐỘ DÀI & ĐỘ RỘNG của hiệu ứng tia lửa VFX
            ApplyFlameDimensions(activeFlameInstance);

            ParticleSystem[] psList = activeFlameInstance.GetComponentsInChildren<ParticleSystem>();
            foreach (var p in psList)
            {
                p.Play();
            }
        }
        else
        {
            Debug.LogWarning("[IceGolemController] Chưa gán Prefab Flame Thrower vào ô 'Flame Vfx Prefab' trên Inspector!");
        }

        PlayTrackedSkillSfx(flameBreathSfx, GetMouthPosition(), am => am.PlayIceGolemSkill3(GetMouthPosition(), flameBreathSfx));

        // Kích hoạt rung màn hình trong suốt đợt phun lửa (chỉ gọi 1 lần khi bắt đầu phun, tránh spam coroutine làm đứng camera)
        if (enableFlameShake && flameShakeMagnitude > 0f)
        {
            StartCoroutine(TriggerCameraShake(flameDuration, flameShakeMagnitude));
        }

        // 4. Vòng lặp duy trì ngọn lửa: bám theo chuyển động quay đầu của miệng & quét sát thương
        float activeTimer = 0f;
        float damageTickTimer = 0f;

        while (activeTimer < flameDuration)
        {
            activeTimer += Time.deltaTime;
            damageTickTimer += Time.deltaTime;

            // Cập nhật vị trí và hướng của ngọn lửa theo thời gian thực khi đầu/miệng lắc lư
            if (activeFlameInstance != null)
            {
                Vector3 currentPos = GetMouthPosition();
                Vector3 currentDir = GetFlameDirection();

                activeFlameInstance.transform.position = currentPos;
                if (currentDir.sqrMagnitude > 0.001f)
                {
                    activeFlameInstance.transform.rotation = Quaternion.LookRotation(currentDir, Vector3.up);
                }
            }

            if (damageTickTimer >= flameDamageTickInterval)
            {
                damageTickTimer = 0f;
                PerformFlameConeDamageCheck();
            }

            yield return null;
        }

        // 5. Kết thúc phun lửa: Dừng phát hạt và dọn dẹp instance
        if (activeFlameInstance != null)
        {
            ParticleSystem[] psList = activeFlameInstance.GetComponentsInChildren<ParticleSystem>();
            foreach (var p in psList)
            {
                p.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
            Destroy(activeFlameInstance, 2.0f);
            activeFlameInstance = null;
        }

        // Chờ animation Roaring hoàn tất thu người về thế Idle
        while (anim != null && anim.GetCurrentAnimatorStateInfo(0).IsName("AttackRoaring"))
        {
            yield return null;
        }

        // Triệt tiêu trigger Roaring để ngăn chặn việc bị kích hoạt lặp lại lần 2
        if (anim != null)
        {
            anim.ResetTrigger(RoaringHash);
        }

        StopTrackedSkillAudio();
        isFlameBreathing = false;
        ApplyCombatPacing();
    }

    // =========================================================================
    // COROUTINE RUN ATTACK (NÚT 5 - CHẠY LAO TỚI HÚC VÀ VÒNG SÁNG TOẢ RA)
    // =========================================================================

    private bool hasSavedRunAttackRbState;
    private bool runAttackOriginalKinematic;
    private bool runAttackOriginalGravity;
    private RigidbodyInterpolation runAttackOriginalInterpolation;

    private void RestoreRunAttackPhysicsState()
    {
        if (!hasSavedRunAttackRbState) return;
        hasSavedRunAttackRbState = false;

        if (rb != null)
        {
            rb.position = transform.position;
            rb.interpolation = runAttackOriginalInterpolation;
            rb.isKinematic = runAttackOriginalKinematic;
            rb.useGravity = runAttackOriginalGravity;
            if (!rb.isKinematic) rb.linearVelocity = Vector3.zero;
        }
        Physics.SyncTransforms();
    }

    private LayerMask GetRunAttackObstacleMask()
    {
        LayerMask mask = obstacleLayer;
        int obstacleNamedLayer = LayerMask.NameToLayer("Obstacle");
        if (obstacleNamedLayer != -1)
        {
            mask |= (1 << obstacleNamedLayer);
        }

        int playerNamedLayer = LayerMask.NameToLayer("Player");
        if (playerNamedLayer != -1)
        {
            mask &= ~(1 << playerNamedLayer);
        }

        mask &= ~(1 << gameObject.layer);
        return mask;
    }

    private bool IsPlayerOrSelfCollider(Collider col)
    {
        if (col == null) return true;

        Transform colRoot = col.transform.root;
        if (colRoot == transform.root || col.transform.IsChildOf(transform))
        {
            return true;
        }

        if (col.CompareTag("Player") || (colRoot != null && colRoot.CompareTag("Player")))
        {
            return true;
        }

        if (playerTarget != null && (colRoot == playerTarget.root || col.transform.IsChildOf(playerTarget.root)))
        {
            return true;
        }

        int playerNamedLayer = LayerMask.NameToLayer("Player");
        if (playerNamedLayer != -1 && col.gameObject.layer == playerNamedLayer)
        {
            return true;
        }

        return col.GetComponentInParent<PlayerController>() != null;
    }

    /// <summary>
    /// Quét vật cản trên đường húc của Chiêu 5 (RunAttack).
    /// Luôn bỏ qua bản thân Boss và Player (để húc dính Player vẫn lao tiếp), chỉ bắt các vật thể/tường cản khác.
    /// </summary>
    private bool TryGetRunAttackObstacle(Vector3 originPosition, Vector3 direction, float moveStep, out RaycastHit closestObstacleHit)
    {
        closestObstacleHit = default;
        Vector3 dir = direction;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.001f) dir = transform.forward;
        dir.Normalize();

        Vector3 right = Vector3.Cross(Vector3.up, dir).normalized;
        float bodyLeadBuffer = 1.5f;
        float probeDistance = Mathf.Max(0.1f, moveStep) + bodyLeadBuffer;
        LayerMask mask = GetRunAttackObstacleMask();

        bool found = false;
        float minDist = float.MaxValue;
        Vector3 baseOrigin = originPosition + Vector3.up * 1.4f;

        // 1. Quét thể tích hình cầu SphereCast toàn thân Boss (R = 1.2m)
        if (Physics.SphereCast(baseOrigin, 1.2f, dir, out RaycastHit sphereHit, probeDistance, mask, QueryTriggerInteraction.Ignore))
        {
            if (!IsPlayerOrSelfCollider(sphereHit.collider))
            {
                minDist = sphereHit.distance;
                closestObstacleHit = sphereHit;
                found = true;
            }
        }

        // 2. Quét đa tia (RaycastAll 3 điểm) bổ trợ bắt các góc cạnh nhô ra
        float[] sideOffsets = { 0f, -0.85f, 0.85f };
        for (int i = 0; i < sideOffsets.Length; i++)
        {
            Vector3 rayOrigin = baseOrigin + right * sideOffsets[i];
            RaycastHit[] hits = Physics.RaycastAll(rayOrigin, dir, probeDistance, mask, QueryTriggerInteraction.Ignore);
            for (int h = 0; h < hits.Length; h++)
            {
                RaycastHit hit = hits[h];
                if (IsPlayerOrSelfCollider(hit.collider)) continue;

                if (hit.distance < minDist)
                {
                    minDist = hit.distance;
                    closestObstacleHit = hit;
                    found = true;
                }
            }
        }

        return found;
    }

    private IEnumerator RunAttackRoutine()
    {
        isRunAttacking = true;

        // Tạm tắt Interpolate & khóa kinematic để AutoSyncTransforms=0 không làm Rigidbody kéo tụt transform.position về vị trí cũ giữa các frame
        hasSavedRunAttackRbState = (rb != null);
        if (rb != null)
        {
            runAttackOriginalKinematic = rb.isKinematic;
            runAttackOriginalGravity = rb.useGravity;
            runAttackOriginalInterpolation = rb.interpolation;
            if (!rb.isKinematic) rb.linearVelocity = Vector3.zero;
            rb.interpolation = RigidbodyInterpolation.None;
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.position = transform.position;
        }

        if (facePlayerOnAttack)
        {
            SnapFaceTarget();
        }

        // Khóa cứng hướng lao thẳng theo trục mặt phẳng XZ (không cho bẻ cua giữa chừng)
        Vector3 chargeDirection = transform.forward;
        chargeDirection.y = 0f;
        if (chargeDirection.sqrMagnitude < 0.001f) chargeDirection = transform.forward;
        chargeDirection.Normalize();
        Quaternion lockedChargeRotation = Quaternion.LookRotation(chargeDirection, Vector3.up);
        transform.rotation = lockedChargeRotation;

        // Bắt đầu hoạt ảnh chạy húc
        if (anim != null)
        {
            anim.speed = 1.0f;
            anim.SetTrigger(RunAttackHash);
        }

        // Timing Mixup (Khựng thế xuất phát 0.5s - 0.8s)
        float runHold = GetRandomHoldDuration(4);
        if (runHold > 0f)
        {
            yield return StartCoroutine(HoldWindupRoutine(runHold));
        }

        // Kích hoạt vòng sáng thiên thạch xanh dương & vệt gió bao quanh Boss khi chạy
        EnableRunAura();
        PlayTrackedSkillSfx(runAttackSfx, transform.position, am => am.PlayIceGolemSkill5(transform.position, runAttackSfx));

        Vector3 dashStartPos = transform.position;
        float timer = 0f;
        float traveledDistance = 0f;
        float effectiveStartSpeed = Mathf.Min(runAttackInitialSpeed, runAttackSpeed);
        float avgSpeed = Mathf.Max((effectiveStartSpeed + runAttackSpeed) * 0.5f, 1f);
        float maxDashDuration = Mathf.Max(runAttackDuration, (runAttackDistance / avgSpeed) + 1.2f);
        HashSet<IDamageable> hitDamageables = new HashSet<IDamageable>();
        bool hitObstacle = false;
        Collider hitObstacleCollider = null;

        while (traveledDistance < runAttackDistance && timer < maxDashDuration)
        {
            timer += Time.deltaTime;

            // Giữ nguyên hướng lao thẳng tuyệt đối, không bẻ cua
            transform.rotation = lockedChargeRotation;

            // Tăng tốc từ từ: sau runAttackAccelerationDistance (5m) sẽ đạt tốc độ tối đa (runAttackSpeed)
            float accelRatio = (runAttackAccelerationDistance > 0.001f)
                ? Mathf.Clamp01(traveledDistance / runAttackAccelerationDistance)
                : 1f;
            float smoothAccel = Mathf.SmoothStep(0f, 1f, accelRatio);
            float currentSpeed = Mathf.Lerp(effectiveStartSpeed, runAttackSpeed, smoothAccel);

            // Tăng dần tốc độ hoạt ảnh khớp với gia tốc di chuyển (từ 1.0f lên 1.45f)
            if (anim != null)
            {
                anim.speed = Mathf.Lerp(1.0f, 1.45f, smoothAccel);
            }

            // Tính vị trí tuyệt đối từ dashStartPos để không bao giờ bị mất quãng đường tích lũy giữa các frame
            float remainingDistance = runAttackDistance - traveledDistance;
            float stepDist = Mathf.Min(currentSpeed * Time.deltaTime, remainingDistance);
            Vector3 currentPos = dashStartPos + chargeDirection * traveledDistance;

            // 1. Kiểm tra ranh giới Cửa Đại Môn phòng Boss (không bao giờ lao qua cửa)
            Vector3 proposedNextPos = currentPos + chargeDirection * stepDist;
            Vector3 clampedPos = ClampToArenaSafeBounds(proposedNextPos, 2.5f);
            if (Vector3.Distance(clampedPos, proposedNextPos) > 0.05f)
            {
                hitObstacle = true;
                break;
            }

            // 2. Quét vật cản va chạm (SphereCast & Raycasts)
            if (TryGetRunAttackObstacle(currentPos, chargeDirection, stepDist, out RaycastHit obstacleHit))
            {
                hitObstacle = true;
                hitObstacleCollider = obstacleHit.collider;
                break;
            }

            traveledDistance += stepDist;
            Vector3 nextPos = dashStartPos + chargeDirection * traveledDistance;
            nextPos = ClampToArenaSafeBounds(nextPos, 2.5f);
            transform.position = nextPos;
            if (rb != null)
            {
                rb.position = nextPos;
            }
            Physics.SyncTransforms();

            // Quét va chạm dọc đoạn di chuyển vừa đi qua (chống xuyên qua Player khi chạy nhanh)
            PerformRunAttackHitCheck(hitDamageables, currentPos, nextPos);

            yield return null;
        }

        transform.position = ClampToArenaSafeBounds(transform.position, 2.5f);
        if (rb != null) rb.position = transform.position;
        Physics.SyncTransforms();

        float actualMovedDist = Vector3.Distance(dashStartPos, transform.position);
        RestoreRunAttackPhysicsState();
        DisableRunAura();

        if (anim != null)
        {
            anim.speed = 1.0f;
        }

        if (hitObstacle)
        {
            string obsName = hitObstacleCollider != null ? hitObstacleCollider.name : "Unknown";
            string obsLayer = hitObstacleCollider != null ? LayerMask.LayerToName(hitObstacleCollider.gameObject.layer) : "Unknown";
            Debug.Log($"[IceGolem] Chiêu 5 (RunAttack) bị ngắt động tác vì va phải vật cản '{obsName}' (Layer: {obsLayer}) tại {actualMovedDist:0.##}m / {runAttackDistance:0.##}m.");

            // Ngắt động tác lao ngay lập tức về thế Idle khi va phải vật thể không phải Player
            SafeResetTrigger(RunAttackHash);
            if (anim != null)
            {
                anim.CrossFadeInFixedTime("Idle", 0.12f);
            }
            yield return new WaitForSeconds(0.12f);
        }
        else
        {
            Debug.Log($"[IceGolem] Chiêu 5 (RunAttack) hoàn tất quãng đường {actualMovedDist:0.##}m / {runAttackDistance:0.##}m.");

            // Hoạt ảnh RunAttack lặp lại mượt mà suốt quãng đường chạy (15m, 30m...), khi tới đích chuyển mượt về thế Idle
            SafeResetTrigger(RunAttackHash);
            if (anim != null)
            {
                anim.CrossFadeInFixedTime("Idle", 0.2f);
            }
            yield return new WaitForSeconds(0.2f);
        }

        StopTrackedSkillAudio();
        isRunAttacking = false;
        if (anim != null)
        {
            anim.speed = 1.0f;
            anim.applyRootMotion = false;
            anim.transform.localPosition = Vector3.zero;
        }
        ApplyCombatPacing();
    }

    private void PerformRunAttackHitCheck(HashSet<IDamageable> hitDamageables, Vector3 stepStartPos, Vector3 stepEndPos)
    {
        Vector3 forwardFlat = transform.forward;
        forwardFlat.y = 0f;
        if (forwardFlat.sqrMagnitude < 0.001f) forwardFlat = transform.forward;
        forwardFlat.Normalize();

        Vector3 capsuleStart = stepStartPos + Vector3.up * 1.25f;
        Vector3 capsuleEnd = stepEndPos + forwardFlat * 1.6f + Vector3.up * 1.25f;

        LayerMask queryMask = targetLayers;
        int playerNamedLayer = LayerMask.NameToLayer("Player");
        if (playerNamedLayer != -1)
        {
            queryMask |= (1 << playerNamedLayer);
        }
        if (queryMask.value == 0) queryMask = ~0;

        Collider[] hits = Physics.OverlapCapsule(capsuleStart, capsuleEnd, runAttackHitRadius, queryMask, QueryTriggerInteraction.Collide);

        foreach (Collider col in hits)
        {
            if (col.transform.root == transform.root) continue;

            IDamageable dmg = col.GetComponentInParent<IDamageable>();
            if (dmg == null && playerTarget != null && col.transform.root == playerTarget.root)
            {
                dmg = playerTarget.GetComponentInChildren<IDamageable>();
            }

            if (dmg != null && hitDamageables.Add(dmg))
            {
                Vector3 hitPoint = (col is BoxCollider || col is SphereCollider || col is CapsuleCollider || col is CharacterController)
                    ? col.ClosestPoint(capsuleEnd)
                    : col.bounds.ClosestPoint(capsuleEnd);
                Vector3 knockDir = (forwardFlat + Vector3.up * 0.25f).normalized;

                dmg.TakeDamage(runAttackDamage, hitPoint, knockDir, runAttackKnockback, transform);

                // Sinh hiệu ứng va chạm Impact
                SpawnAttack1ImpactVfx(hitPoint, Quaternion.LookRotation(-forwardFlat, Vector3.up));

                // Rung màn hình mạnh
                StartCoroutine(TriggerCameraShake(0.35f, 0.25f));
            }
        }
    }

    private void EnableRunAura()
    {
        if (activeRunAuraInstance != null)
        {
            DisableRunAura();
        }

        if (runAuraVfxPrefab != null)
        {
            activeRunAuraInstance = Instantiate(runAuraVfxPrefab, transform.position + Vector3.up * 1.5f + transform.forward * runAuraZOffset, Quaternion.identity, transform);
            ParticleSystem[] psList = activeRunAuraInstance.GetComponentsInChildren<ParticleSystem>();
            foreach (var ps in psList) ps.Play();
        }
        else
        {
            activeRunAuraInstance = CreateProceduralMeteorRunAura();
        }
    }

    private void DisableRunAura()
    {
        if (activeRunAuraInstance == null) return;

        GameObject oldInstance = activeRunAuraInstance;
        activeRunAuraInstance = null;

        ParticleSystem[] psList = oldInstance.GetComponentsInChildren<ParticleSystem>();
        foreach (var ps in psList)
        {
            ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        TrailRenderer[] trails = oldInstance.GetComponentsInChildren<TrailRenderer>();
        foreach (var tr in trails)
        {
            tr.emitting = false;
        }

        Light[] lights = oldInstance.GetComponentsInChildren<Light>();
        foreach (var lt in lights)
        {
            lt.enabled = false;
        }

        Destroy(oldInstance, 0.75f);
    }

    private GameObject CreateProceduralMeteorRunAura()
    {
        EnsureMeteorVfxAssets();

        GameObject root = new GameObject("MeteorRunAuraVFX");
        root.transform.SetParent(transform, false);
        root.transform.localPosition = new Vector3(0f, 0f, runAuraZOffset);
        root.transform.localRotation = Quaternion.identity;

        // 1. Vo lua thien thach xanh duong lui ve khop nguc va than truoc cua Boss
        GameObject coneObj = new GameObject("MeteorFlameCone");
        coneObj.transform.SetParent(root.transform, false);
        coneObj.transform.localPosition = new Vector3(0f, 2.5f, 0.45f);
        coneObj.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

        ParticleSystem conePs = coneObj.AddComponent<ParticleSystem>();
        var coneMain = conePs.main;
        coneMain.loop = true;
        coneMain.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.38f);
        coneMain.startSpeed = new ParticleSystem.MinMaxCurve(12f, 18f);
        coneMain.startSize = new ParticleSystem.MinMaxCurve(2.0f, 3.4f);
        coneMain.startColor = new Color(0.62f, 0.94f, 1.0f, 0.92f);
        coneMain.simulationSpace = ParticleSystemSimulationSpace.Local;
        coneMain.maxParticles = 160;

        var coneEmission = conePs.emission;
        coneEmission.rateOverTime = 120f;

        var coneShape = conePs.shape;
        coneShape.enabled = true;
        coneShape.shapeType = ParticleSystemShapeType.Cone;
        coneShape.angle = 32f;
        coneShape.radius = 1.9f;
        coneShape.radiusThickness = 0.65f;

        var coneColor = conePs.colorOverLifetime;
        coneColor.enabled = true;
        Gradient flameGrad = new Gradient();
        flameGrad.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(0.90f, 0.98f, 1.0f), 0f),
                new GradientColorKey(new Color(0.20f, 0.78f, 1.0f), 0.35f),
                new GradientColorKey(new Color(0.05f, 0.35f, 1.0f), 0.75f),
                new GradientColorKey(new Color(0.02f, 0.14f, 0.70f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(0.88f, 0.14f),
                new GradientAlphaKey(0.58f, 0.62f),
                new GradientAlphaKey(0f, 1f)
            });
        coneColor.color = new ParticleSystem.MinMaxGradient(flameGrad);

        var coneSize = conePs.sizeOverLifetime;
        coneSize.enabled = true;
        coneSize.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.85f),
            new Keyframe(0.3f, 1.15f),
            new Keyframe(1f, 0.4f)));

        ParticleSystemRenderer coneRenderer = coneObj.GetComponent<ParticleSystemRenderer>();
        coneRenderer.renderMode = ParticleSystemRenderMode.Stretch;
        coneRenderer.velocityScale = 0.2f;
        coneRenderer.lengthScale = 1.9f;
        coneRenderer.sharedMaterial = cachedMeteorParticleMaterial;
        coneRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        coneRenderer.receiveShadows = false;
        conePs.Play();

        // 1b. Lop vo khi quyen xanh duong boc xung quanh 360 do toan bo than hinh cua Boss
        GameObject bodyWrapObj = new GameObject("MeteorFullBodyWrap");
        bodyWrapObj.transform.SetParent(root.transform, false);
        bodyWrapObj.transform.localPosition = new Vector3(0f, 2.45f, -0.25f);
        bodyWrapObj.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

        ParticleSystem bodyWrapPs = bodyWrapObj.AddComponent<ParticleSystem>();
        var bodyMain = bodyWrapPs.main;
        bodyMain.loop = true;
        bodyMain.startLifetime = new ParticleSystem.MinMaxCurve(0.24f, 0.40f);
        bodyMain.startSpeed = new ParticleSystem.MinMaxCurve(6f, 12f);
        bodyMain.startSize = new ParticleSystem.MinMaxCurve(2.4f, 3.8f);
        bodyMain.startColor = new Color(0.45f, 0.88f, 1.0f, 0.85f);
        bodyMain.simulationSpace = ParticleSystemSimulationSpace.Local;
        bodyMain.maxParticles = 140;

        var bodyEmission = bodyWrapPs.emission;
        bodyEmission.rateOverTime = 95f;

        var bodyShape = bodyWrapPs.shape;
        bodyShape.enabled = true;
        bodyShape.shapeType = ParticleSystemShapeType.Sphere;
        bodyShape.radius = 2.35f;
        bodyShape.radiusThickness = 0.45f;

        var bodyVel = bodyWrapPs.velocityOverLifetime;
        bodyVel.enabled = true;
        bodyVel.space = ParticleSystemSimulationSpace.Local;
        bodyVel.z = new ParticleSystem.MinMaxCurve(10f);

        var bodyColor = bodyWrapPs.colorOverLifetime;
        bodyColor.enabled = true;
        bodyColor.color = new ParticleSystem.MinMaxGradient(flameGrad);

        ParticleSystemRenderer bodyRenderer = bodyWrapObj.GetComponent<ParticleSystemRenderer>();
        bodyRenderer.renderMode = ParticleSystemRenderMode.Stretch;
        bodyRenderer.velocityScale = 0.22f;
        bodyRenderer.lengthScale = 2.4f;
        bodyRenderer.sharedMaterial = cachedMeteorParticleMaterial;
        bodyRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        bodyRenderer.receiveShadows = false;
        bodyWrapPs.Play();

        // 2. Vet gio xe khong khi mau xanh duong toa phia sau trong World Space
        GameObject windObj = new GameObject("MeteorWindStreaks");
        windObj.transform.SetParent(root.transform, false);
        windObj.transform.localPosition = new Vector3(0f, 2.45f, 0.0f);
        windObj.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

        ParticleSystem windPs = windObj.AddComponent<ParticleSystem>();
        var windMain = windPs.main;
        windMain.loop = true;
        windMain.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.58f);
        windMain.startSpeed = new ParticleSystem.MinMaxCurve(6f, 14f);
        windMain.startSize = new ParticleSystem.MinMaxCurve(0.65f, 1.35f);
        windMain.startColor = new Color(0.75f, 0.97f, 1.0f, 0.95f);
        windMain.simulationSpace = ParticleSystemSimulationSpace.World;
        windMain.maxParticles = 180;

        var windEmission = windPs.emission;
        windEmission.rateOverTime = 125f;

        var windShape = windPs.shape;
        windShape.enabled = true;
        windShape.shapeType = ParticleSystemShapeType.Sphere;
        windShape.radius = 2.5f;

        var windColor = windPs.colorOverLifetime;
        windColor.enabled = true;
        Gradient windGrad = new Gradient();
        windGrad.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(0.82f, 0.98f, 1.0f), 0f),
                new GradientColorKey(new Color(0.15f, 0.62f, 1.0f), 0.5f),
                new GradientColorKey(new Color(0.05f, 0.24f, 0.90f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(0.95f, 0f),
                new GradientAlphaKey(0.60f, 0.5f),
                new GradientAlphaKey(0f, 1f)
            });
        windColor.color = new ParticleSystem.MinMaxGradient(windGrad);

        ParticleSystemRenderer windRenderer = windObj.GetComponent<ParticleSystemRenderer>();
        windRenderer.renderMode = ParticleSystemRenderMode.Stretch;
        windRenderer.velocityScale = 0.32f;
        windRenderer.lengthScale = 5.0f;
        windRenderer.sharedMaterial = cachedMeteorParticleMaterial;
        windRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        windRenderer.receiveShadows = false;
        windPs.Play();

        // 2b. Vong song xung kich re gio phia truoc nguc Boss
        GameObject shockRingObj = new GameObject("MeteorFrontShockRing");
        shockRingObj.transform.SetParent(root.transform, false);
        shockRingObj.transform.localPosition = new Vector3(0f, 2.5f, 0.65f);
        shockRingObj.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

        ParticleSystem ringPs = shockRingObj.AddComponent<ParticleSystem>();
        var ringMain = ringPs.main;
        ringMain.loop = true;
        ringMain.startLifetime = new ParticleSystem.MinMaxCurve(0.20f, 0.32f);
        ringMain.startSpeed = new ParticleSystem.MinMaxCurve(5f, 10f);
        ringMain.startSize = new ParticleSystem.MinMaxCurve(1.6f, 2.6f);
        ringMain.simulationSpace = ParticleSystemSimulationSpace.World;
        ringMain.maxParticles = 96;

        var ringEmission = ringPs.emission;
        ringEmission.rateOverTime = 75f;

        var ringShape = ringPs.shape;
        ringShape.enabled = true;
        ringShape.shapeType = ParticleSystemShapeType.Circle;
        ringShape.radius = 2.1f;

        var ringColor = ringPs.colorOverLifetime;
        ringColor.enabled = true;
        ringColor.color = new ParticleSystem.MinMaxGradient(windGrad);

        ParticleSystemRenderer ringRenderer = shockRingObj.GetComponent<ParticleSystemRenderer>();
        ringRenderer.renderMode = ParticleSystemRenderMode.Stretch;
        ringRenderer.velocityScale = 0.22f;
        ringRenderer.lengthScale = 2.6f;
        ringRenderer.sharedMaterial = cachedMeteorParticleMaterial;
        ringRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ringRenderer.receiveShadows = false;
        ringPs.Play();

        // 3. Tia lua xanh duong ban tung tu mat dat khi luot toc do cao
        GameObject sparkObj = new GameObject("MeteorGroundSparks");
        sparkObj.transform.SetParent(root.transform, false);
        sparkObj.transform.localPosition = new Vector3(0f, 0.35f, 0.0f);
        sparkObj.transform.localRotation = Quaternion.Euler(-15f, 180f, 0f);

        ParticleSystem sparkPs = sparkObj.AddComponent<ParticleSystem>();
        var sparkMain = sparkPs.main;
        sparkMain.loop = true;
        sparkMain.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.48f);
        sparkMain.startSpeed = new ParticleSystem.MinMaxCurve(8f, 15f);
        sparkMain.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.75f);
        sparkMain.gravityModifier = -0.35f;
        sparkMain.simulationSpace = ParticleSystemSimulationSpace.World;
        sparkMain.maxParticles = 96;

        var sparkEmission = sparkPs.emission;
        sparkEmission.rateOverTime = 75f;

        var sparkShape = sparkPs.shape;
        sparkShape.enabled = true;
        sparkShape.shapeType = ParticleSystemShapeType.Cone;
        sparkShape.angle = 38f;
        sparkShape.radius = 2.0f;

        var sparkColor = sparkPs.colorOverLifetime;
        sparkColor.enabled = true;
        sparkColor.color = new ParticleSystem.MinMaxGradient(windGrad);

        ParticleSystemRenderer sparkRenderer = sparkObj.GetComponent<ParticleSystemRenderer>();
        sparkRenderer.renderMode = ParticleSystemRenderMode.Stretch;
        sparkRenderer.velocityScale = 0.22f;
        sparkRenderer.lengthScale = 4.5f;
        sparkRenderer.sharedMaterial = cachedMeteorParticleMaterial;
        sparkRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        sparkRenderer.receiveShadows = false;
        sparkPs.Play();

        // 4. Sau dai gio luot boc tu dinh dau, hai vai, hai ben tay va trong tam Boss
        Vector3[] trailOffsets =
        {
            new Vector3( 0.0f,  4.95f,  0.0f),
            new Vector3(-2.25f, 3.60f, -0.1f),
            new Vector3( 2.25f, 3.60f, -0.1f),
            new Vector3(-2.55f, 2.05f, -0.2f),
            new Vector3( 2.55f, 2.05f, -0.2f),
            new Vector3( 0.0f,  1.00f, -0.2f)
        };
        Gradient trailGrad = new Gradient();
        trailGrad.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(0.80f, 0.98f, 1.0f), 0f),
                new GradientColorKey(new Color(0.14f, 0.60f, 1.0f), 0.52f),
                new GradientColorKey(new Color(0.05f, 0.22f, 0.85f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(0.95f, 0f),
                new GradientAlphaKey(0.60f, 0.45f),
                new GradientAlphaKey(0f, 1f)
            });

        for (int i = 0; i < trailOffsets.Length; i++)
        {
            GameObject trailObj = new GameObject($"WindTrail_{i}");
            trailObj.transform.SetParent(root.transform, false);
            trailObj.transform.localPosition = trailOffsets[i];

            TrailRenderer tr = trailObj.AddComponent<TrailRenderer>();
            tr.time = 0.55f;
            tr.minVertexDistance = 0.1f;
            tr.widthCurve = new AnimationCurve(
                new Keyframe(0f, 1.1f),
                new Keyframe(0.35f, 0.65f),
                new Keyframe(1f, 0f));
            tr.colorGradient = trailGrad;
            tr.sharedMaterial = cachedMeteorTrailMaterial;
            tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            tr.receiveShadows = false;
            tr.emitting = true;
        }

        // 5. Den hao quang xanh duong om sat trong tam Boss luc lao huc
        GameObject lightObj = new GameObject("MeteorBlueLight");
        lightObj.transform.SetParent(root.transform, false);
        lightObj.transform.localPosition = new Vector3(0f, 2.5f, 0.2f);
        Light auraLight = lightObj.AddComponent<Light>();
        auraLight.type = LightType.Point;
        auraLight.color = new Color(0.25f, 0.78f, 1.0f);
        auraLight.range = 14f;
        auraLight.intensity = 4.5f;

        return root;
    }

    private static void EnsureMeteorVfxAssets()
    {
        if (cachedMeteorGlowTexture == null)
        {
            const int size = 64;
            cachedMeteorGlowTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            cachedMeteorGlowTexture.wrapMode = TextureWrapMode.Clamp;
            Color[] pixels = new Color[size * size];
            float half = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float distSq = dx * dx + dy * dy;
                    float radial = Mathf.Clamp01(1f - Mathf.Sqrt(distSq));
                    float alpha = Mathf.Pow(radial, 2.0f);
                    float core = Mathf.Exp(-distSq * 4.5f);
                    float intensity = Mathf.Clamp01(radial * 0.75f + core * 0.6f);
                    pixels[y * size + x] = new Color(intensity, intensity, intensity, alpha);
                }
            }

            cachedMeteorGlowTexture.SetPixels(pixels);
            cachedMeteorGlowTexture.Apply(false, true);
        }

        if (cachedMeteorParticleMaterial == null)
        {
            Shader psShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (psShader == null) psShader = Shader.Find("Sprites/Default");
            cachedMeteorParticleMaterial = new Material(psShader);
            cachedMeteorParticleMaterial.mainTexture = cachedMeteorGlowTexture;

            if (psShader != null && psShader.name.Contains("Particles/Unlit"))
            {
                cachedMeteorParticleMaterial.SetTexture("_BaseMap", cachedMeteorGlowTexture);
                cachedMeteorParticleMaterial.SetColor("_BaseColor", Color.white);
                cachedMeteorParticleMaterial.SetFloat("_Surface", 1f);
                cachedMeteorParticleMaterial.SetFloat("_Blend", 2f);
                cachedMeteorParticleMaterial.SetFloat("_ColorMode", 0f);
                cachedMeteorParticleMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                cachedMeteorParticleMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
                cachedMeteorParticleMaterial.SetInt("_ZWrite", 0);
                cachedMeteorParticleMaterial.SetFloat("_Cull", 0f);
                cachedMeteorParticleMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                cachedMeteorParticleMaterial.renderQueue = 3000;
            }
        }

        if (cachedMeteorTrailMaterial == null)
        {
            Shader trailShader = Shader.Find("Sprites/Default");
            if (trailShader == null) trailShader = Shader.Find("Universal Render Pipeline/Unlit");
            cachedMeteorTrailMaterial = new Material(trailShader);
            cachedMeteorTrailMaterial.mainTexture = cachedMeteorGlowTexture;
        }
    }

    // =========================================================================
    // COROUTINE ATTACK LT (NÚT 6 - 3 ĐÒN LIÊN TIẾP & HÀO QUANG BAO QUANH TAY)
    // =========================================================================

    /// <summary>
    /// Đọc thời gian thực tế (giây) Animator đã chạy trong State kỹ năng,
    /// tự động bù chính xác dù Timing Mixup làm chậm hoạt ảnh hay có trễ chuyển pha.
    /// </summary>
    private bool TryGetSkillClipElapsedSeconds(string primaryStateName, string secondaryStateName, float defaultClipLength, out float clipElapsed)
    {
        clipElapsed = 0f;
        if (anim == null) return false;

        AnimatorStateInfo cur = anim.GetCurrentAnimatorStateInfo(0);
        if (cur.IsName(primaryStateName) || (!string.IsNullOrEmpty(secondaryStateName) && cur.IsName(secondaryStateName)))
        {
            float clipLen = cur.length > 0.01f ? cur.length : defaultClipLength;
            clipElapsed = Mathf.Max(0f, cur.normalizedTime) * clipLen;
            return true;
        }

        if (anim.IsInTransition(0))
        {
            AnimatorStateInfo nxt = anim.GetNextAnimatorStateInfo(0);
            if (nxt.IsName(primaryStateName) || (!string.IsNullOrEmpty(secondaryStateName) && nxt.IsName(secondaryStateName)))
            {
                float clipLen = nxt.length > 0.01f ? nxt.length : defaultClipLength;
                clipElapsed = Mathf.Max(0f, nxt.normalizedTime) * clipLen;
                return true;
            }
        }

        return false;
    }

    private IEnumerator WaitForSkillStateEnter(string primaryStateName, string secondaryStateName, float timeoutSeconds = 0.35f)
    {
        float remaining = timeoutSeconds;
        while (remaining > 0f && anim != null)
        {
            if (TryGetSkillClipElapsedSeconds(primaryStateName, secondaryStateName, 1f, out _))
            {
                yield break;
            }
            remaining -= Time.deltaTime;
            yield return null;
        }
    }

    private IEnumerator AttackLTRoutine()
    {
        isAttackLTActive = true;

        if (facePlayerOnAttack)
        {
            SnapFaceTarget();
        }

        // Trigger animation AttackLT_IG
        anim.SetTrigger(AttackLTIGHash);

        // Bật hiệu ứng hào quang bao quanh 2 bàn tay trong suốt chuỗi 3 đòn
        EnableHandAuras();

        yield return StartCoroutine(WaitForSkillStateEnter("AttackLT_IG", "AttackLT", 0.35f));

        // Timing Mixup (Khựng nhát chém đầu tiên 0.5s - 0.8s)
        float ltHold = GetRandomHoldDuration(5);
        if (ltHold > 0f)
        {
            yield return StartCoroutine(HoldWindupRoutine(ltHold));
        }

        float clipElapsed = 0f;
        bool enteredLT = TryGetSkillClipElapsedSeconds("AttackLT_IG", "AttackLT", attackLTTotalDuration, out float startElapsed);
        if (enteredLT)
        {
            clipElapsed = startElapsed;
        }

        bool sfx1Done = false;
        bool sfx2Done = false;
        bool sfx3Done = false;
        bool hit1Done = false;
        bool hit2Done = false;
        bool hit3Done = false;

        float sfxTime1 = Mathf.Max(0f, attackLTHitTime1 - attackLTFirstTwoSfxLeadTime);
        float sfxTime2 = Mathf.Max(0f, attackLTHitTime2 - attackLTFirstTwoSfxLeadTime);
        float sfxTime3 = Mathf.Max(0f, attackLTHitTime3 - attackLTFinisherSfxLeadTime);
        float safetyTimer = 0f;
        float maxSafetyDuration = attackLTTotalDuration + 2.0f;

        while (safetyTimer < maxSafetyDuration)
        {
            safetyTimer += Time.deltaTime;

            if (TryGetSkillClipElapsedSeconds("AttackLT_IG", "AttackLT", attackLTTotalDuration, out float animClipElapsed))
            {
                enteredLT = true;
                clipElapsed = Mathf.Max(clipElapsed, animClipElapsed);
            }
            else if (enteredLT)
            {
                break; // Animator đã kết thúc AttackLT_IG hoặc chuyển state
            }
            else
            {
                clipElapsed += Time.deltaTime;
            }

            if (clipElapsed >= attackLTTotalDuration)
            {
                break;
            }

            // Xoay nhẹ theo Player giữa các nhát chém
            if (clipElapsed < attackLTHitTime3)
            {
                Transform target = GetPlayerTarget();
                if (target != null)
                {
                    SmoothFaceTarget(target, facePlayerSpeed * 0.6f);
                }
            }

            Vector3 comboSfxPos = transform.position + transform.forward * 1.5f;

            // Đòn 1 & Đòn 2 dùng chung âm thanh của Skill 1 (theo mốc clip thực tế + lead time)
            if (!sfx1Done && clipElapsed >= sfxTime1)
            {
                sfx1Done = true;
                PlayTrackedSkillSfx(attack1HitSfx, comboSfxPos, am => am.PlayIceGolemSkill1(comboSfxPos, attack1HitSfx));
            }
            if (!hit1Done && clipElapsed >= attackLTHitTime1)
            {
                hit1Done = true;
                PerformSingleMeleeHit(attackLTDamage, attackLTKnockback, 0.15f);
            }

            if (!sfx2Done && clipElapsed >= sfxTime2)
            {
                sfx2Done = true;
                PlayTrackedSkillSfx(attack1HitSfx, comboSfxPos, am => am.PlayIceGolemSkill1(comboSfxPos, attack1HitSfx));
            }
            if (!hit2Done && clipElapsed >= attackLTHitTime2)
            {
                hit2Done = true;
                PerformSingleMeleeHit(attackLTDamage, attackLTKnockback, 0.15f);
            }

            if (!sfx3Done && clipElapsed >= sfxTime3)
            {
                sfx3Done = true;
                PlayTrackedSkillSfx(attackLTSfx, comboSfxPos, am => am.PlayIceGolemSkill6(comboSfxPos, attackLTSfx));
            }
            if (!hit3Done && clipElapsed >= attackLTHitTime3)
            {
                hit3Done = true;
                PerformSingleMeleeHit(attackLTFinalDamage, attackLTFinalKnockback, 0.3f);
            }

            yield return null;
        }

        DisableHandAuras();

        // Chờ animation AttackLT chuyển hoàn tất về thế Idle (kèm timeout chống kẹt)
        float ltSafetyTimeout = 1.0f;
        while (anim != null && (anim.GetCurrentAnimatorStateInfo(0).IsName("AttackLT_IG") || anim.GetCurrentAnimatorStateInfo(0).IsName("AttackLT")) && ltSafetyTimeout > 0f)
        {
            ltSafetyTimeout -= Time.deltaTime;
            yield return null;
        }

        StopTrackedSkillAudio();
        isAttackLTActive = false;
        ApplyCombatPacing();
    }

    private void PerformSingleMeleeHit(float damage, float knockback, float cameraShakeMag)
    {
        Vector3 hitCenter = transform.position + transform.forward * attack1HitDistance + Vector3.up * attack1HitHeight;
        LayerMask queryMask = targetLayers.value != 0 ? targetLayers : (LayerMask)(1 << LayerMask.NameToLayer("Player"));
        Collider[] hits = Physics.OverlapSphere(hitCenter, attack1HitRadius + 0.4f, queryMask);
        bool hasHit = false;
        HashSet<IDamageable> hitDamageables = new HashSet<IDamageable>();

        foreach (Collider col in hits)
        {
            if (col.transform.root == transform.root) continue;

            IDamageable dmg = col.GetComponentInParent<IDamageable>();
            if (dmg == null)
            {
                dmg = col.GetComponentInChildren<IDamageable>();
            }
            if (dmg == null && playerTarget != null && col.transform.root == playerTarget.root)
            {
                dmg = playerTarget.GetComponentInChildren<IDamageable>();
            }

            if (dmg != null && hitDamageables.Add(dmg))
            {
                hasHit = true;
                Vector3 hitPoint = col.ClosestPoint(hitCenter);
                Vector3 knockDir = (col.transform.position - transform.position).normalized;
                if (knockDir.sqrMagnitude < 0.001f) knockDir = transform.forward;
                dmg.TakeDamage(damage, hitPoint, knockDir, knockback, transform);

                SpawnAttack1ImpactVfx(hitPoint, Quaternion.identity);
            }
        }

        if (hasHit && cameraShakeMag > 0f)
        {
            StartCoroutine(TriggerCameraShake(0.18f, cameraShakeMag));
        }
    }

    // =========================================================================
    // COROUTINE ICE BALL (NÚT 7 - GỒNG CHIÊU & QUĂNG CẦU NĂNG LƯỢNG PURPLE ORB)
    // =========================================================================

    private IEnumerator IceBallRoutine()
    {
        isIceBallCasting = true;

        int totalCasts = isPhase2 ? 3 : 1;

        for (int castIndex = 0; castIndex < totalCasts; castIndex++)
        {
            if (isDead) break;

        if (facePlayerOnAttack)
        {
            SnapFaceTarget();
        }

        // Trigger animation IceBallIG
        anim.SetTrigger(IceBallIGHash);

        // Phát âm thanh ngay khi vừa bắt đầu chiêu 7 (mỗi quả cầu 1 âm thanh)
        Vector3 castAudioPos = GetBetweenHandsPosition();
        AudioClip orbOverrideClip = (castIndex == 0) ? iceBallP1Sfx : (castIndex == 1 ? iceBallP2Sfx : iceBallP3Sfx);
        PlayTrackedSkillSfx(orbOverrideClip, castAudioPos, am => am.PlayIceGolemSkill7(castIndex, castAudioPos, orbOverrideClip));

        // Tự động kiểm tra liên kết Prefab Purple Orb nếu chưa gán
        if (iceBallPrefab == null)
        {
#if UNITY_EDITOR
            AutoAssignVfx();
#endif
        }

        // Pha 1: Tụ năng lượng tại GIỮA HAI BÀN TAY KHI ĐANG TRÊN TRỜI (kèm 2 luồng năng lượng ở 2 tay)
        GameObject leftHandCharge = null;
        GameObject rightHandCharge = null;

        if (iceBallPrefab != null && activeIceBallChargeInstance == null)
        {
            Vector3 centerPos = GetBetweenHandsPosition();
            activeIceBallChargeInstance = Instantiate(iceBallPrefab, centerPos, Quaternion.identity);
            activeIceBallChargeInstance.transform.localScale = Vector3.one * 0.4f;

            if (leftHandBone != null)
            {
                leftHandCharge = Instantiate(iceBallPrefab, leftHandBone.position, Quaternion.identity, leftHandBone);
                leftHandCharge.transform.localScale = Vector3.one * 0.35f;
            }
            if (rightHandBone != null)
            {
                rightHandCharge = Instantiate(iceBallPrefab, rightHandBone.position, Quaternion.identity, rightHandBone);
                rightHandCharge.transform.localScale = Vector3.one * 0.35f;
            }
        }

        float timer = 0f;
        while (timer < iceBallCastDelay)
        {
            timer += Time.deltaTime;
            float progress = Mathf.Clamp01(timer / iceBallCastDelay);

            // Cập nhật vị trí quả cầu lớn liên tục bám theo trung điểm giữa 2 bàn tay trên cao
            if (activeIceBallChargeInstance != null)
            {
                activeIceBallChargeInstance.transform.position = GetBetweenHandsPosition();
                float currentScale = Mathf.Lerp(0.4f, 2.2f, progress);
                activeIceBallChargeInstance.transform.localScale = Vector3.one * currentScale;
            }

            // Xoay hướng về Player trong lúc gồng
            Transform target = GetPlayerTarget();
            if (target != null)
            {
                SmoothFaceTarget(target, facePlayerSpeed);
            }

            yield return null;
        }

        // Pha 2: Quăng quả cầu bay từ giữa 2 tay về phía đối thủ
        Vector3 launchOrigin = GetBetweenHandsPosition();
        Vector3 launchDir = transform.forward;

        Transform finalTarget = GetPlayerTarget();
        if (finalTarget != null)
        {
            Vector3 toPlayer = (finalTarget.position + Vector3.up * 1.0f) - launchOrigin;
            if (toPlayer.sqrMagnitude > 0.1f)
            {
                launchDir = toPlayer.normalized;
            }
        }

        // Hủy các quả cầu tích tụ trên tay
        if (leftHandCharge != null) Destroy(leftHandCharge);
        if (rightHandCharge != null) Destroy(rightHandCharge);
        if (activeIceBallChargeInstance != null)
        {
            Destroy(activeIceBallChargeInstance);
            activeIceBallChargeInstance = null;
        }

        // Sinh quả cầu bay độc lập trong Scene
        if (iceBallPrefab != null)
        {
            GameObject flyingOrb = Instantiate(iceBallPrefab, launchOrigin, Quaternion.LookRotation(launchDir, Vector3.up));
            flyingOrb.transform.localScale = Vector3.one * 2.0f;
            StartCoroutine(IceBallFlightRoutine(flyingOrb, launchDir));
        }

        // Chờ animation hoàn tất
        while (timer < iceBallTotalDuration)
        {
            timer += Time.deltaTime;
            yield return null;
        }

        // Chờ animation IceBall chuyển hoàn tất về thế Idle (kèm timeout chống kẹt)
        float iceBallSafetyTimeout = 1.0f;
        while (anim != null && (anim.GetCurrentAnimatorStateInfo(0).IsName("IceBallIG") || anim.GetCurrentAnimatorStateInfo(0).IsName("IceBall")) && iceBallSafetyTimeout > 0f)
        {
            iceBallSafetyTimeout -= Time.deltaTime;
            yield return null;
        }

        StopTrackedSkillAudio();

            if (castIndex < totalCasts - 1)
            {
                yield return new WaitForSeconds(0.4f);
            }
        }

        isIceBallCasting = false;
        ApplyCombatPacing();
    }

    private IEnumerator IceBallFlightRoutine(GameObject orb, Vector3 direction)
    {
        float aliveTime = 0f;
        bool hasExploded = false;
        Vector3 currentPos = orb.transform.position;
        LayerMask queryMask = targetLayers.value != 0 ? targetLayers : (LayerMask)(1 << LayerMask.NameToLayer("Player"));

        while (aliveTime < iceBallLifeTime && !hasExploded && orb != null)
        {
            aliveTime += Time.deltaTime;
            Vector3 nextPos = currentPos + direction * (iceBallSpeed * Time.deltaTime);

            // Kiểm tra va chạm bằng SphereCast
            if (Physics.SphereCast(currentPos, 0.6f, direction, out RaycastHit hit, (nextPos - currentPos).magnitude, queryMask | obstacleLayer, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.transform.root != transform.root)
                {
                    ExplodeIceBall(orb, hit.point);
                    hasExploded = true;
                    break;
                }
            }

            currentPos = nextPos;
            if (orb != null) orb.transform.position = currentPos;

            yield return null;
        }

        if (!hasExploded && orb != null)
        {
            ExplodeIceBall(orb, currentPos);
        }
    }

    private void ExplodeIceBall(GameObject orb, Vector3 explodePos)
    {
        // Hiệu ứng nổ
        GameObject vfxToSpawn = iceBallExplodeVfxPrefab != null ? iceBallExplodeVfxPrefab : attack1ImpactVfxPrefab;
        if (vfxToSpawn != null)
        {
            GameObject exp = Instantiate(vfxToSpawn, explodePos, Quaternion.identity);
            exp.transform.localScale = Vector3.one * 2.2f;
            Destroy(exp, 3f);
        }

        // Gây sát thương diện rộng
        LayerMask queryMask = targetLayers.value != 0 ? targetLayers : (LayerMask)(1 << LayerMask.NameToLayer("Player"));
        Collider[] hits = Physics.OverlapSphere(explodePos, iceBallExplosionRadius, queryMask);
        HashSet<IDamageable> hitDamageables = new HashSet<IDamageable>();

        foreach (Collider col in hits)
        {
            if (col.transform.root == transform.root) continue;

            IDamageable dmg = col.GetComponentInParent<IDamageable>();
            if (dmg == null)
            {
                dmg = col.GetComponentInChildren<IDamageable>();
            }
            if (dmg == null && playerTarget != null && col.transform.root == playerTarget.root)
            {
                dmg = playerTarget.GetComponentInChildren<IDamageable>();
            }

            if (dmg != null && hitDamageables.Add(dmg))
            {
                Vector3 hitPoint = col.ClosestPoint(explodePos);
                Vector3 knockDir = (col.transform.position - explodePos).normalized;
                if (knockDir.sqrMagnitude < 0.001f) knockDir = (transform.forward + Vector3.up * 0.25f).normalized;
                dmg.TakeDamage(iceBallDamage, hitPoint, knockDir, iceBallKnockback, transform);
            }
        }

        StartCoroutine(TriggerCameraShake(0.25f, 0.2f));

        if (orb != null)
        {
            ParticleSystem[] psList = orb.GetComponentsInChildren<ParticleSystem>();
            foreach (var p in psList) p.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            Destroy(orb, 0.5f);
        }
    }

    /// <summary>
    /// Điều chỉnh Độ Dài, Độ Rộng và Độ Dày (Mật Độ Hạt) cho hiệu ứng tia lửa VFX Flame Thrower
    /// </summary>
    private void ApplyFlameDimensions(GameObject flameObj)
    {
        if (flameObj == null) return;

        // 1. Co giãn kích thước Transform (Trục Z là độ dài tầm phóng, Trục X & Y là độ rộng/dày)
        flameObj.transform.localScale = new Vector3(flameVisualWidth, flameVisualWidth, flameVisualLength);

        // 2. Tinh chỉnh trực tiếp các ParticleSystem bên trong
        ParticleSystem[] psList = flameObj.GetComponentsInChildren<ParticleSystem>();
        foreach (var ps in psList)
        {
            var main = ps.main;
            // Tăng tốc độ bay của hạt theo flameVisualLength để tia lửa vươn xa hơn
            main.startSpeedMultiplier *= flameVisualLength;
            // Phóng to kích thước từng cụm hạt lửa theo flameVisualWidth để lửa dày hơn
            main.startSizeMultiplier *= flameVisualWidth;

            // Tự động nâng giới hạn số lượng hạt tối đa (Max Particles) để không bị nghẽn ở mức 30 hạt
            int baseMax = Mathf.Max(main.maxParticles, 100);
            main.maxParticles = Mathf.RoundToInt(baseMax * Mathf.Max(flameVisualLength, 1f) * flameDensity);

            // Mở rộng góc toả nón theo flameVisualWidth
            var shape = ps.shape;
            if (shape.enabled)
            {
                shape.angle = Mathf.Clamp(shape.angle * flameVisualWidth, 1f, 85f);
            }

            // Tăng tốc độ phun hạt (Emission Rate Over Time) để lấp đầy khoảng trống khi tia lửa bị kéo dài ra
            var emission = ps.emission;
            if (emission.enabled)
            {
                emission.rateOverTimeMultiplier *= (Mathf.Max(flameVisualLength, 1f) * flameDensity);
            }
        }

        // 3. Mở rộng bán kính chiếu sáng của Point Light theo độ dài ngọn lửa
        Light flameLight = flameObj.GetComponentInChildren<Light>();
        if (flameLight != null)
        {
            flameLight.range *= flameVisualLength;
        }
    }

    /// <summary>
    /// Lấy vị trí miệng phun lửa thực tế trong không gian World
    /// </summary>
    public Vector3 GetMouthPosition()
    {
        ValidateMouthBone();

        if (mouthBone != null)
        {
            Vector3 basePos = mouthBone.position;

            // Khóa độ cao cố định so với sàn đấu, triệt tiêu hoàn toàn nhịp nhấp nhô lên xuống của xương
            if (lockFlameHeight)
            {
                if (cachedInitialMouthHeightOffset <= 0f)
                {
                    cachedInitialMouthHeightOffset = mouthBone.position.y - transform.position.y;
                }
                basePos.y = transform.position.y + cachedInitialMouthHeightOffset;
            }

            Vector3 fDir = GetFlameDirection();

            Vector3 fRight = Vector3.Cross(Vector3.up, fDir).normalized;
            if (fRight.sqrMagnitude < 0.001f) fRight = transform.right;
            Vector3 fUp = Vector3.Cross(fDir, fRight).normalized;

            return basePos 
                + fDir * flamePositionOffset.z 
                + fUp * flamePositionOffset.y 
                + fRight * flamePositionOffset.x;
        }

        return transform.position + Vector3.up * 2.2f + transform.forward * 0.6f;
    }

    /// <summary>
    /// Lấy hướng phun lửa chuẩn xác theo góc quay thời gian thực của xương mặt/miệng
    /// </summary>
    public Vector3 GetFlameDirection()
    {
        ValidateMouthBone();

        Vector3 baseDir;
        if (mouthBone != null)
        {
            baseDir = GetBoneMouthFacingDirection(mouthBone);
        }
        else
        {
            baseDir = transform.forward;
        }

        if (baseDir.sqrMagnitude < 0.0001f)
        {
            baseDir = transform.forward;
        }

        // Triệt tiêu thành phần trục Y để tia lửa CHỈ quét qua lại Trái / Phải theo mặt, không ngóc lên ngóc xuống
        if (lockVerticalRotation)
        {
            baseDir.y = 0f;
            if (baseDir.sqrMagnitude < 0.0001f)
            {
                baseDir = transform.forward;
                baseDir.y = 0f;
            }
            baseDir.Normalize();
        }

        if (flameRotationOffset != Vector3.zero)
        {
            Quaternion rotOffset = Quaternion.Euler(flameRotationOffset);
            Quaternion lookRot = Quaternion.LookRotation(baseDir, Vector3.up);
            baseDir = (lookRot * rotOffset) * Vector3.forward;
        }

        return baseDir.normalized;
    }

    private Vector3 GetBoneMouthFacingDirection(Transform bone)
    {
        switch (mouthForwardAxis)
        {
            case BoneForwardAxis.ForwardZ: return bone.forward;
            case BoneForwardAxis.BackNegativeZ: return -bone.forward;
            case BoneForwardAxis.UpY: return bone.up;
            case BoneForwardAxis.DownNegativeY: return -bone.up;
            case BoneForwardAxis.RightX: return bone.right;
            case BoneForwardAxis.LeftNegativeX: return -bone.right;
            case BoneForwardAxis.BossForward: return transform.forward;
            case BoneForwardAxis.AutoDetect:
            default:
                return GetAutoDetectedBoneForward(bone);
        }
    }

    private Vector3 GetAutoDetectedBoneForward(Transform bone)
    {
        Vector3[] axes = new Vector3[]
        {
            bone.forward,   // 0: +Z
            -bone.forward,  // 1: -Z
            bone.up,        // 2: +Y
            -bone.up,       // 3: -Y
            bone.right,     // 4: +X
            -bone.right     // 5: -X
        };

        if (cachedBoneAxisIndex >= 0 && cachedBoneAxisIndex < axes.Length)
        {
            return axes[cachedBoneAxisIndex];
        }

        Vector3 bossFwd = transform.forward;
        float bestDot = -999f;
        int bestIdx = 0;

        for (int i = 0; i < axes.Length; i++)
        {
            float dot = Vector3.Dot(axes[i], bossFwd);
            if (dot > bestDot)
            {
                bestDot = dot;
                bestIdx = i;
            }
        }

        cachedBoneAxisIndex = bestIdx;
        return axes[bestIdx];
    }

    private void ValidateMouthBone()
    {
        bool isInvalid = mouthBone == null 
            || !mouthBone.gameObject.scene.IsValid() 
            || !mouthBone.IsChildOf(transform);

        if (isInvalid)
        {
            Transform found = FindBoneByName("Mieng");
            if (found == null && anim != null && anim.isHuman)
            {
                found = anim.GetBoneTransform(HumanBodyBones.Head);
            }
            if (found == null)
            {
                found = FindBoneByName("Head") ?? FindBoneByName("Mouth") ?? FindBoneByName("Co") ?? FindBoneByName("Bone.026");
            }

            if (found != null)
            {
                mouthBone = found;
                cachedBoneAxisIndex = -1;
            }
        }
    }

    private void ValidateHandBones()
    {
        if (leftHandBone == null || !leftHandBone.gameObject.scene.IsValid() || !leftHandBone.IsChildOf(transform))
        {
            leftHandBone = FindBoneByName("BossHitboxT") ?? FindBoneByName("Hand_L") ?? FindBoneByName("LeftHand");
        }
        if (rightHandBone == null || !rightHandBone.gameObject.scene.IsValid() || !rightHandBone.IsChildOf(transform))
        {
            rightHandBone = FindBoneByName("BossHitboxP") ?? FindBoneByName("Hand_R") ?? FindBoneByName("RightHand");
        }
    }

    private void SetupHandHitboxes()
    {
        FindBones();
        ValidateHandBones();
        if (leftHandBone != null && leftHandBone.GetComponent<BossHandHitbox>() == null)
        {
            var hb = leftHandBone.gameObject.AddComponent<BossHandHitbox>();
            hb.Initialize(this, 0);
        }
        if (rightHandBone != null && rightHandBone.GetComponent<BossHandHitbox>() == null)
        {
            var hb = rightHandBone.gameObject.AddComponent<BossHandHitbox>();
            hb.Initialize(this, 1);
        }
    }

    private Transform FindBoneByName(string targetName)
    {
        Transform[] allChildren = GetComponentsInChildren<Transform>(true);
        foreach (var t in allChildren)
        {
            if (t == transform) continue;
            if (t.name.Equals(targetName, System.StringComparison.OrdinalIgnoreCase))
            {
                return t;
            }
        }
        foreach (var t in allChildren)
        {
            if (t == transform) continue;
            if (t.name.ToLower().Contains(targetName.ToLower()))
            {
                return t;
            }
        }
        return null;
    }

    /// <summary>
    /// Quét sát thương hình nón theo vị trí và hướng nhìn thời gian thực của xương mặt/miệng
    /// </summary>
    private void PerformFlameConeDamageCheck()
    {
        Vector3 origin = GetMouthPosition();
        Vector3 direction = GetFlameDirection();

        LayerMask queryMask = targetLayers.value != 0 ? targetLayers : (LayerMask)(1 << LayerMask.NameToLayer("Player"));
        Collider[] hitColliders = Physics.OverlapSphere(origin, flameRange, queryMask);
        HashSet<IDamageable> hitDamageables = new HashSet<IDamageable>();

        // Chuẩn hóa hướng phun lửa trên mặt phẳng ngang XZ để triệt tiêu chênh lệch độ cao giữa miệng Boss và Player
        Vector3 dirFlat = new Vector3(direction.x, 0f, direction.z).normalized;
        if (dirFlat.sqrMagnitude < 0.001f) dirFlat = transform.forward;

        foreach (Collider col in hitColliders)
        {
            if (col.transform.root == transform.root) continue;

            Vector3 targetCenter = col.bounds.center;
            Vector3 toTarget = targetCenter - origin;

            // 1. Kiểm tra độ cao tương đối (Player không nhảy vút lên trời quá cao và không rơi tụt xuống vực)
            float deltaY = targetCenter.y - origin.y;
            if (deltaY > 2.0f || deltaY < -5.0f) continue;

            // 2. Tính khoảng cách và góc quét trên mặt phẳng ngang (XZ plane)
            Vector3 toTargetFlat = new Vector3(toTarget.x, 0f, toTarget.z);
            float flatDist = toTargetFlat.magnitude;

            if (flatDist > flameRange) continue;

            // Nếu đứng ngay sát dưới chân/miệng Boss (< 1.2m), mặc định trúng lửa
            if (flatDist >= 1.2f)
            {
                float horizontalAngle = Vector3.Angle(dirFlat, toTargetFlat.normalized);
                if (horizontalAngle > flameConeAngle * 0.5f)
                {
                    continue;
                }
            }

            // 3. Kiểm tra vật cản che chắn (tường / cột đá) - Bỏ qua sàn đấu và chính collider của Boss/Player
            float rayDist = toTarget.magnitude;
            if (rayDist > 0.5f)
            {
                RaycastHit[] hits = Physics.RaycastAll(origin, toTarget.normalized, rayDist - 0.2f, obstacleLayer, QueryTriggerInteraction.Ignore);
                bool isBlocked = false;
                foreach (var h in hits)
                {
                    if (h.collider.transform.root == transform.root || h.collider.transform.root == col.transform.root) continue;
                    // Bỏ qua nếu chạm vào sàn đấu (mặt sàn có normal hướng lên: normal.y > 0.5f)
                    if (h.normal.y > 0.5f) continue;

                    isBlocked = true;
                    break;
                }

                if (isBlocked) continue;
            }

            // 4. Tìm kiếm IDamageable chắc chắn trên mọi phân cấp collider
            IDamageable damageable = col.GetComponentInParent<IDamageable>();
            if (damageable == null)
            {
                damageable = col.GetComponentInChildren<IDamageable>();
            }
            if (damageable == null && playerTarget != null && (col.transform.root == playerTarget.root || col.CompareTag("Player")))
            {
                damageable = playerTarget.GetComponentInChildren<IDamageable>();
            }

            if (damageable != null && hitDamageables.Add(damageable))
            {
                Vector3 hitPoint = col.ClosestPoint(origin);
                Vector3 knockDir = toTargetFlat.sqrMagnitude > 0.01f ? toTargetFlat.normalized : dirFlat;

                // Gây sát thương theo từng tick kèm hất nhẹ
                damageable.TakeDamage(flameDamagePerTick, hitPoint, knockDir, flameKnockback, transform);

                // Hất nhẹ Player ra xa theo phương ngang (CharacterController)
                CharacterController targetCC = col.GetComponentInParent<CharacterController>();
                if (targetCC != null && targetCC.enabled)
                {
                    targetCC.Move(knockDir * (flameKnockback * 2.0f * Time.deltaTime));
                }

                if (flameHitVfxPrefab != null)
                {
                    Instantiate(flameHitVfxPrefab, hitPoint, Quaternion.identity);
                }
            }
        }
    }


    // ==========================================
    // COROUTINE ATTACK 2 (GUMOGUMO - ĐẬP LIÊN TỤC)
    // ==========================================

    private Transform ResolveSlamFistTransform(int handIndex)
    {
        Transform cached = (handIndex == 0) ? cachedLeftFistTransform : cachedRightFistTransform;
        if (cached != null && cached.gameObject.scene.IsValid() && cached.IsChildOf(transform))
        {
            return cached;
        }

        Transform assignedBone = (handIndex == 0) ? leftHandBone : rightHandBone;
        bool isOffsetHitboxMarker = assignedBone == null
            || assignedBone.name == "BossHitboxT"
            || assignedBone.name == "BossHitboxP";

        // Nếu người dùng tự gán xương riêng (không phải BossHitboxT/P vốn bị lệch tâm local), ưu tiên dùng thẳng xương đó
        if (!isOffsetHitboxMarker && assignedBone.gameObject.scene.IsValid() && assignedBone.IsChildOf(transform))
        {
            if (handIndex == 0) cachedLeftFistTransform = assignedBone;
            else cachedRightFistTransform = assignedBone;
            return assignedBone;
        }

        // Ưu tiên xương đốt giữa nắm đấm (DotTayT5 / DotTayP5) -> xương cổ tay Humanoid -> tìm theo tên
        string knuckleName = (handIndex == 0) ? "DotTayT5" : "DotTayP5";
        string wristName = (handIndex == 0) ? "DotTayT4" : "DotTayP4";
        Transform resolved = FindBoneByName(knuckleName);
        if (resolved == null && anim != null && anim.isHuman)
        {
            resolved = anim.GetBoneTransform(handIndex == 0 ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
        }
        if (resolved == null)
        {
            resolved = FindBoneByName(wristName);
        }

        if (resolved != null)
        {
            if (handIndex == 0) cachedLeftFistTransform = resolved;
            else cachedRightFistTransform = resolved;
        }
        return resolved;
    }

    private Vector3 GetSlamFistPosition(int handIndex)
    {
        Transform fist = ResolveSlamFistTransform(handIndex);
        if (fist != null)
        {
            return fist.position;
        }

        Transform assignedBone = (handIndex == 0) ? leftHandBone : rightHandBone;
        if (assignedBone != null)
        {
            CapsuleCollider cap = assignedBone.GetComponent<CapsuleCollider>();
            if (cap != null)
            {
                return assignedBone.TransformPoint(cap.center);
            }
            return assignedBone.position;
        }

        float sideOffset = (handIndex == 0) ? -0.9f : 0.9f;
        return transform.position + transform.forward * 1.6f + transform.right * sideOffset + Vector3.up * 0.5f;
    }

    private Vector3 GetSlamOrigin(int handIndex)
    {
        return GetSlamFistPosition(handIndex) + transform.forward * gumoHandForwardOffset;
    }

    private int FindMatchingGumoSlamSlot(int handIndex, float clipElapsed)
    {
        for (int i = 0; i < GumoSlamClipTimes.Length; i++)
        {
            if (!gumoSlamSlotsConsumed[i]
                && (GumoSlamHandOrder[i] == handIndex || GumoSlamHandOrder[i] == 2)
                && clipElapsed >= GumoSlamClipTimes[i] - 0.18f
                && clipElapsed <= GumoSlamClipTimes[i] + 0.25f)
            {
                return i;
            }
        }
        return -1;
    }

    private void UpdateGumoHandSlamSensor(
        int handIndex,
        float clipElapsed,
        ref bool isArmed,
        ref float prevHandY,
        ref bool wasDescending)
    {
        Vector3 fistPos = GetSlamFistPosition(handIndex);
        float handY = fistPos.y;
        Vector3 slamOrigin = fistPos + transform.forward * gumoHandForwardOffset;
        Vector3 groundPos = GetSlamGroundPosition(slamOrigin, out _);
        float relativeY = handY - groundPos.y;

        // Nạp lại khi bàn tay được nhấc lên cao (chống đếm nhầm tay trái đang ở thấp đầu clip)
        if (!isArmed && relativeY >= gumoHandReleaseHeight)
        {
            isArmed = true;
            wasDescending = false;
        }

        if (isArmed)
        {
            if (handY < prevHandY - 0.0005f)
            {
                wasDescending = true;
            }

            if (clipElapsed >= gumoSlamStartTime && clipElapsed <= gumoSlamEndTime && relativeY <= gumoHandContactHeight)
            {
                bool hitBottom = wasDescending && (handY >= prevHandY - 0.0005f);
                bool hitFloor = relativeY <= gumoHandMinHeight;

                if ((hitBottom || hitFloor) && FindMatchingGumoSlamSlot(handIndex, clipElapsed) >= 0)
                {
                    TriggerHandSlam(handIndex, groundPos);
                    isArmed = false;
                    wasDescending = false;
                }
            }
        }

        prevHandY = handY;
    }

    private IEnumerator GumoGumoRoutine()
    {
        isGumoGumoAttacking = true;
        System.Array.Clear(gumoSlamSlotsConsumed, 0, gumoSlamSlotsConsumed.Length);
        allowUncheckedGumoSlamFallback = false;

        // Tự động xoay người đối diện chuẩn xác về phía đối thủ trước khi đập đất liên hoàn
        if (facePlayerOnAttack)
        {
            SnapFaceTarget();
        }

        anim.SetTrigger(GumoGumoHash);
        EnableHandAuras();

        if (leftHandBone == null || rightHandBone == null)
        {
            FindBones();
        }

        Transform modelTransform = anim != null ? anim.transform : null;
        Vector3 originalModelLocalPos = Vector3.zero;

        // Bù đắp độ cao model để triệt tiêu việc chân và thân bị lún xuống đất
        if (modelTransform != null && gumoVisualHeightOffset != 0f)
        {
            modelTransform.localPosition = originalModelLocalPos + Vector3.up * gumoVisualHeightOffset;
        }

        yield return StartCoroutine(WaitForSkillStateEnter("AttackGumoGumo", null, 0.4f));

        // Timing Mixup (Khựng 2 tay giơ cao trước đợt đập sàn đầu tiên 0.5s - 0.8s)
        float gumoHold = GetRandomHoldDuration(1);
        if (gumoHold > 0f)
        {
            yield return StartCoroutine(HoldWindupRoutine(gumoHold));
        }

        bool leftArmed = false;
        bool rightArmed = false;
        float prevLeftY = GetSlamFistPosition(0).y;
        float prevRightY = GetSlamFistPosition(1).y;
        bool leftWasDescending = false;
        bool rightWasDescending = false;

        lastLeftSlamTime = -999f;
        lastRightSlamTime = -999f;

        float clipElapsed = 0f;
        bool enteredGumo = TryGetSkillClipElapsedSeconds("AttackGumoGumo", null, 4.033f, out float startClipElapsed);
        if (enteredGumo)
        {
            clipElapsed = startClipElapsed;
        }

        float safetyTimer = 0f;
        float maxSafetyDuration = 12.0f;

        while (anim != null && safetyTimer < maxSafetyDuration)
        {
            safetyTimer += Time.deltaTime;

            bool inGumo = TryGetSkillClipElapsedSeconds("AttackGumoGumo", null, 4.033f, out float animClipElapsed);
            if (inGumo)
            {
                enteredGumo = true;
                clipElapsed = Mathf.Max(clipElapsed, animClipElapsed);
            }
            else if (!enteredGumo)
            {
                clipElapsed += Time.deltaTime;
            }

            if (enteredGumo && !inGumo && clipElapsed >= gumoSlamEndTime)
            {
                break; // Animation kết thúc trọn vẹn và đã qua đủ 5 cú đập
            }

            if (leftHandBone == null || rightHandBone == null)
            {
                FindBones();
            }

            // 1. Theo dõi xương nắm đấm trái / phải đồng bộ theo đúng clip time
            UpdateGumoHandSlamSensor(0, clipElapsed, ref leftArmed, ref prevLeftY, ref leftWasDescending);
            UpdateGumoHandSlamSensor(1, clipElapsed, ref rightArmed, ref prevRightY, ref rightWasDescending);

            // 2. Bảo hiểm timeline kép theo đúng mốc clip GumoGumoGun (tránh sót nhịp do FPS hoặc Collider)
            for (int i = 0; i < GumoSlamClipTimes.Length; i++)
            {
                if (!gumoSlamSlotsConsumed[i] && clipElapsed >= GumoSlamClipTimes[i])
                {
                    int handIndex = GumoSlamHandOrder[i];
                    if (handIndex == 0)
                    {
                        Vector3 origin = GetSlamOrigin(0);
                        TriggerHandSlam(0, GetSlamGroundPosition(origin, out _));
                        leftArmed = false;
                        leftWasDescending = false;
                    }
                    else
                    {
                        Vector3 origin = GetSlamOrigin(1);
                        TriggerHandSlam(1, GetSlamGroundPosition(origin, out _));
                        rightArmed = false;
                        rightWasDescending = false;
                    }
                }
            }

            bool allDone = true;
            for (int i = 0; i < gumoSlamSlotsConsumed.Length; i++)
            {
                if (!gumoSlamSlotsConsumed[i])
                {
                    allDone = false;
                    break;
                }
            }

            if (enteredGumo && !inGumo && allDone)
            {
                break;
            }
            if (enteredGumo && !inGumo && clipElapsed >= GumoSlamClipTimes[GumoSlamClipTimes.Length - 1] - 0.12f)
            {
                // State vừa chuyển sang Idle trước khung cuối (ExitTime 0.938): dứt điểm nhịp cuối cùng
                allowUncheckedGumoSlamFallback = true;
                for (int i = 0; i < GumoSlamClipTimes.Length; i++)
                {
                    if (!gumoSlamSlotsConsumed[i] && clipElapsed >= GumoSlamClipTimes[i] - 0.25f)
                    {
                        gumoSlamSlotsConsumed[i] = true;
                        int h = GumoSlamHandOrder[i];
                        Vector3 origin = GetSlamOrigin(h);
                        TriggerHandSlam(h, GetSlamGroundPosition(origin, out _));
                    }
                }
                allowUncheckedGumoSlamFallback = false;
                break;
            }
            if (enteredGumo && !inGumo && safetyTimer >= 0.4f)
            {
                break; // Bị ngắt bởi Poise Break / 50% HP / Die
            }

            yield return null;
        }

        DisableHandAuras();

        while (anim != null && anim.GetCurrentAnimatorStateInfo(0).IsName("AttackGumoGumo"))
        {
            yield return null;
        }

        // Trả lại vị trí gốc của model sau khi kết thúc đòn đập đất
        if (modelTransform != null)
        {
            modelTransform.localPosition = originalModelLocalPos;
        }

        StopTrackedSkillAudio();
        isGumoGumoAttacking = false;
        ApplyCombatPacing();
    }

    /// <summary>
    /// Bắt chính xác cao độ mặt sàn đấu trường và pháp tuyến bề mặt cho cú đập đất Chiêu 2 (GumoGumo).
    /// Đảm bảo 100% tọa độ luôn nằm sát sàn đất (flush against ground), không bao giờ lơ lửng trên không.
    /// </summary>
    private Vector3 GetSlamGroundPosition(Vector3 slamOrigin, out Vector3 groundNormal)
    {
        groundNormal = Vector3.up;
        float refFloorY = transform.position.y;
        Transform pTarget = GetPlayerTarget();

        // Bắn tia raycast từ trên cao độ chân Boss + 2.5m chiếu thẳng xuống dưới 5.5m
        Vector3 rayStart = new Vector3(slamOrigin.x, refFloorY + 2.5f, slamOrigin.z);
        LayerMask queryMask = groundLayer.value != 0 ? groundLayer : ~0;

        RaycastHit[] hits = Physics.RaycastAll(rayStart, Vector3.down, 5.5f, queryMask, QueryTriggerInteraction.Ignore);
        float bestFloorY = refFloorY;
        float minDiff = float.MaxValue;
        bool found = false;

        foreach (var hit in hits)
        {
            if (hit.transform.root == transform.root) continue;
            if (pTarget != null && hit.transform.root == pTarget.root) continue;

            if (hit.normal.y > 0.45f)
            {
                float diff = Mathf.Abs(hit.point.y - refFloorY);
                if (diff < minDiff)
                {
                    minDiff = diff;
                    bestFloorY = hit.point.y;
                    groundNormal = hit.normal;
                    found = true;
                }
            }
        }

        if (found)
        {
            return new Vector3(slamOrigin.x, bestFloorY, slamOrigin.z);
        }

        return new Vector3(slamOrigin.x, refFloorY, slamOrigin.z);
    }

    public void TriggerHandSlam(int handIndex, Vector3? overrideGroundPos = null)
    {
        // 0. Đồng bộ với đúng cửa sổ nhịp đập của GumoGumoGun (chặn Trigger Collider / Bone firing sớm lúc lấy đà hoặc trùng lặp)
        if (!allowUncheckedGumoSlamFallback && isGumoGumoAttacking)
        {
            if (TryGetSkillClipElapsedSeconds("AttackGumoGumo", null, 4.033f, out float clipElapsed))
            {
                if (clipElapsed < gumoSlamStartTime || clipElapsed > gumoSlamEndTime)
                {
                    return;
                }

                int matchedSlot = FindMatchingGumoSlamSlot(handIndex, clipElapsed);
                if (matchedSlot < 0)
                {
                    return;
                }

                gumoSlamSlotsConsumed[matchedSlot] = true;
            }
        }

        // Debounce chống trùng lặp bảo hiểm thêm theo thời gian thực
        float now = Time.time;
        if (handIndex == 0)
        {
            if (now - lastLeftSlamTime < 0.28f) return;
            lastLeftSlamTime = now;
        }
        else
        {
            if (now - lastRightSlamTime < 0.28f) return;
            lastRightSlamTime = now;
        }

        Vector3 slamGroundPos;
        Vector3 groundNormal = Vector3.up;
        Vector3 slamOrigin = GetSlamOrigin(handIndex);

        if (overrideGroundPos.HasValue)
        {
            slamGroundPos = overrideGroundPos.Value;
            // Raycast kiểm tra lại cao độ mặt sàn thực tế tại điểm override
            Vector3 checkStart = new Vector3(slamGroundPos.x, transform.position.y + 1.5f, slamGroundPos.z);
            if (Physics.Raycast(checkStart, Vector3.down, out RaycastHit hit, 3.5f, groundLayer.value != 0 ? groundLayer : ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.transform.root != transform.root && hit.normal.y > 0.45f)
                {
                    slamGroundPos.y = hit.point.y;
                    groundNormal = hit.normal;
                }
                else
                {
                    slamGroundPos.y = transform.position.y;
                }
            }
            else
            {
                slamGroundPos.y = transform.position.y;
            }
        }
        else
        {
            slamGroundPos = GetSlamGroundPosition(slamOrigin, out groundNormal);
        }

        // 1. Rung chấn nhẹ theo từng nhịp đập
        StartCoroutine(TriggerCameraShake(0.12f, 0.12f));

        // 2. Tự động kiểm tra liên kết Attack1 Effect nếu chưa gán
        if (handSlamImpactVfx == null)
        {
#if UNITY_EDITOR
            AutoAssignVfx();
#endif
        }

        // 3. Sinh hiệu ứng đập đất Attack1 Effect tại vị trí bàn tay tiếp đất (chắc chắn sát mặt đất 100%)
        if (handSlamImpactVfx != null)
        {
            // Nhích 0.02m so với mặt sàn theo hướng pháp tuyến để triệt tiêu hiện tượng z-fighting
            Vector3 vfxSpawnPos = slamGroundPos + groundNormal * 0.02f;
            Quaternion vfxRotation = Quaternion.FromToRotation(Vector3.up, groundNormal);
            GameObject slamObj = Instantiate(handSlamImpactVfx, vfxSpawnPos, vfxRotation);
            slamObj.transform.localScale = Vector3.one * gumoSlamVfxScale;

            // Bảo hiểm kép 100%: Duyệt qua toàn bộ transform con để ép phẳng tất cả hạt (flare, glow, Decal, stone) sát mặt đất
            for (int i = 0; i < slamObj.transform.childCount; i++)
            {
                Transform child = slamObj.transform.GetChild(i);
                if (child.localPosition.y > 0.05f)
                {
                    child.localPosition = new Vector3(child.localPosition.x, 0.02f, child.localPosition.z);
                }
            }

            ParticleSystem[] psList = slamObj.GetComponentsInChildren<ParticleSystem>();
            foreach (var ps in psList)
            {
                ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = ps.main;
                main.loop = false; // Tắt loop để nổ đúng 1 lần cho từng cú đập
                main.startDelay = 0f; // Triệt tiêu độ trễ để nổ ngay lập tức khớp thời điểm tay chạm đất
                ps.Play(false);
            }

            Destroy(slamObj, 2.5f);
        }

        // 4. Âm thanh đập đất (lặp lại mỗi khi boss đấm xuống đất 1 lần, có debounce tránh phát trùng khi 2 tay chạm cùng lúc)
        if (Time.time - lastGumoSlamSfxTime >= 0.20f)
        {
            lastGumoSlamSfxTime = Time.time;
            if (gumoSlamSfxCutPrevious)
            {
                StopTrackedSkillAudio();
            }
            PlayTrackedSkillSfx(handSlamImpactSfx, slamGroundPos, am => am.PlayIceGolemSkill2(slamGroundPos, handSlamImpactSfx, gumoSlamSfxPitch, gumoSlamSfxStartTime));
        }

        // 5. Gây sát thương diện rộng xung quanh vị trí đập tay (vẫn có thể nhảy né đòn)
        PerformHandSlamDamage(slamGroundPos);

        // 6. Tùy chọn sinh thêm vòng sóng xoáy cũ (nếu người dùng bật)
        if (enableGumoProceduralRing)
        {
            SpawnClockwiseShockwave(
                slamGroundPos,
                gumoShockwaveRadius,
                gumoShockwaveSpeed,
                0f, // Sát thương đã được xử lý bởi PerformHandSlamDamage
                gumoSlamKnockback,
                gumoShockwaveColor,
                gumoShockwaveVfx
            );
        }
    }

    private void PerformHandSlamDamage(Vector3 slamGroundPos)
    {
        LayerMask queryMask = targetLayers.value != 0 ? targetLayers : (LayerMask)(1 << LayerMask.NameToLayer("Player"));
        Collider[] hitColliders = Physics.OverlapSphere(slamGroundPos, gumoShockwaveRadius, queryMask);
        HashSet<IDamageable> hitDamageables = new HashSet<IDamageable>();

        foreach (Collider col in hitColliders)
        {
            if (col.transform.root == transform.root) continue;

            // Kiểm tra xem mục tiêu có đang nhảy né đòn trên không không
            if (CheckCanDodgeByJump(col, slamGroundPos))
            {
                continue;
            }

            IDamageable damageable = col.GetComponentInParent<IDamageable>();
            if (damageable == null && playerTarget != null && col.transform.root == playerTarget.root)
            {
                damageable = playerTarget.GetComponentInChildren<IDamageable>();
            }

            if (damageable != null && hitDamageables.Add(damageable))
            {
                Vector3 hitPoint = col.ClosestPoint(slamGroundPos);
                Vector3 toTarget = (hitPoint - slamGroundPos).normalized;
                if (toTarget.sqrMagnitude < 0.001f) toTarget = transform.forward;

                damageable.TakeDamage(gumoSlamDamage, hitPoint, toTarget, gumoSlamKnockback, transform);
            }
        }
    }

    public void OnGumoGumoLeftHandSlam() => TriggerHandSlam(0);
    public void OnGumoGumoRightHandSlam() => TriggerHandSlam(1);

    // =========================================================================
    // HỆ THỐNG VÒNG SÓNG XOÁY THEO CHIỀU KIM ĐỒNG HỒ (CLOCKWISE SHOCKWAVE RING)
    // =========================================================================

    public void SpawnClockwiseShockwave(
        Vector3 center,
        float maxRadius,
        float expandSpeed,
        float damage,
        float knockback,
        Color ringColor,
        GameObject customVfxPrefab)
    {
        StartCoroutine(ExpandingClockwiseShockwaveRoutine(
            center,
            maxRadius,
            expandSpeed,
            damage,
            knockback,
            ringColor,
            customVfxPrefab
        ));
    }

    private IEnumerator ExpandingClockwiseShockwaveRoutine(
        Vector3 center,
        float maxRadius,
        float expandSpeed,
        float damage,
        float knockback,
        Color ringColor,
        GameObject customVfxPrefab)
    {
        if (customVfxPrefab != null)
        {
            GameObject customVfx = Instantiate(customVfxPrefab, center, Quaternion.identity);
            float safeLifetime = (maxRadius / Mathf.Max(expandSpeed, 1f)) + 1.5f;
            Destroy(customVfx, safeLifetime);
        }

        float speed = Mathf.Max(expandSpeed, 0.5f);
        float duration = maxRadius / speed;

        GameObject waveRoot = null;
        Material lineMat = null;
        LineRenderer outerLine = null;
        LineRenderer[] swirlLines = null;
        int armCount = 4;
        int pointsPerArm = 16;

        if (enableShockwaveRingVisual)
        {
            waveRoot = new GameObject("ClockwiseShockwaveRing");
            waveRoot.transform.position = center + Vector3.up * 0.04f;
            Destroy(waveRoot, duration + 0.2f); // Tự hủy chắc chắn kể cả khi coroutine bị dừng

            Shader lineShader = Shader.Find("Sprites/Default");
            if (lineShader == null) lineShader = Shader.Find("Universal Render Pipeline/Unlit");
            lineMat = new Material(lineShader);

            GameObject outerObj = new GameObject("OuterRing");
            outerObj.transform.SetParent(waveRoot.transform, false);
            outerLine = outerObj.AddComponent<LineRenderer>();
            SetupLineRenderer(outerLine, lineMat, ringColor, shockwaveLineWidth, 40, true);

            swirlLines = new LineRenderer[armCount];
            for (int k = 0; k < armCount; k++)
            {
                GameObject armObj = new GameObject($"SwirlArm_{k}");
                armObj.transform.SetParent(waveRoot.transform, false);
                swirlLines[k] = armObj.AddComponent<LineRenderer>();
                SetupLineRenderer(swirlLines[k], lineMat, ringColor, shockwaveLineWidth * 0.8f, pointsPerArm, false);
            }
        }

        HashSet<IDamageable> hitDamageables = new HashSet<IDamageable>();
        HashSet<IDamageable> dodgedDamageables = new HashSet<IDamageable>();

        float timer = 0f;
        float currentRotationY = 0f;

        while (timer < duration)
        {
            timer += Time.deltaTime;
            float t = Mathf.Clamp01(timer / duration);

            float currentRadius = Mathf.Lerp(0.2f, maxRadius, t);

            if (waveRoot != null && outerLine != null && swirlLines != null)
            {
                currentRotationY += clockwiseSpinSpeed * Time.deltaTime;
                waveRoot.transform.rotation = Quaternion.Euler(0f, currentRotationY, 0f);

                float angleStep = 360f / 40;
                for (int i = 0; i < 40; i++)
                {
                    float rad = i * angleStep * Mathf.Deg2Rad;
                    float x = Mathf.Cos(rad) * currentRadius;
                    float z = Mathf.Sin(rad) * currentRadius;
                    outerLine.SetPosition(i, new Vector3(x, 0f, z));
                }

                float baseAngleOffset = 360f / armCount;
                for (int k = 0; k < armCount; k++)
                {
                    float armBaseAngle = k * baseAngleOffset;
                    for (int p = 0; p < pointsPerArm; p++)
                    {
                        float fraction = (float)p / (pointsPerArm - 1);
                        float r = fraction * currentRadius;
                        float swirlRad = (armBaseAngle + fraction * 75f) * Mathf.Deg2Rad;
                        float sx = Mathf.Cos(swirlRad) * r;
                        float sz = -Mathf.Sin(swirlRad) * r;
                        swirlLines[k].SetPosition(p, new Vector3(sx, 0f, sz));
                    }
                }

                Color fadeColor = ringColor;
                fadeColor.a = Mathf.Lerp(ringColor.a, 0f, t * t);
                outerLine.startColor = fadeColor;
                outerLine.endColor = fadeColor;

                for (int k = 0; k < armCount; k++)
                {
                    swirlLines[k].startColor = fadeColor;
                    Color tipColor = fadeColor;
                    tipColor.a *= 0.25f;
                    swirlLines[k].endColor = tipColor;
                }
            }

            if (damage > 0f)
            {
                LayerMask queryMask = targetLayers.value != 0 ? targetLayers : (LayerMask)(1 << LayerMask.NameToLayer("Player"));
                // Tính độ dày vành sóng (Ring wave thickness)
                float ringThickness = Mathf.Max(2.0f, speed * Time.deltaTime * 2.5f);
                Collider[] hits = Physics.OverlapSphere(center, currentRadius + ringThickness * 0.5f, queryMask);
                foreach (Collider col in hits)
                {
                    if (col.transform.root == transform.root) continue;

                    IDamageable dmg = col.GetComponentInParent<IDamageable>();
                    if (dmg == null && playerTarget != null && col.transform.root == playerTarget.root)
                    {
                        dmg = playerTarget.GetComponentInChildren<IDamageable>();
                    }

                    if (dmg != null)
                    {
                        // 1. Đã dính sát thương hoặc đã né thành công từ đợt sóng này: bỏ qua
                        if (hitDamageables.Contains(dmg) || dodgedDamageables.Contains(dmg))
                        {
                            continue;
                        }

                        // 2. Tính khoảng cách phẳng tới tâm sóng
                        Vector3 colPos = col.transform.position;
                        Vector3 toCol = colPos - center;
                        toCol.y = 0f;
                        float distToCenter = toCol.magnitude;

                        // 3. Nếu sóng đã lan vượt qua hẳn vị trí mục tiêu (bên trong vành sóng):
                        // Đánh dấu đã né an toàn để không bị dính sát thương
                        if (distToCenter < currentRadius - ringThickness * 0.8f)
                        {
                            dodgedDamageables.Add(dmg);
                            continue;
                        }

                        // 4. Nếu mục tiêu đang nằm ngay trên vành sóng lan ra:
                        float distDiff = Mathf.Abs(distToCenter - currentRadius);
                        if (distDiff <= ringThickness * 0.85f)
                        {
                            // Kiểm tra xem mục tiêu có đang nhảy trên không để né sóng không
                            if (CheckCanDodgeByJump(col, center))
                            {
                                dodgedDamageables.Add(dmg);
                                Debug.Log($"<color=cyan>[IceGolem Shockwave]</color> 🌀 Người chơi đã nhảy né sóng chấn động thành công! (Bán kính: {currentRadius:F1}m)");
                                continue;
                            }

                            // Nếu đang chạm đất -> Dính đòn!
                            hitDamageables.Add(dmg);
                            Vector3 hitPoint = col.ClosestPoint(center);
                            Vector3 knockDir = (col.transform.position - center).normalized;
                            knockDir.y = 0.25f;
                            dmg.TakeDamage(damage, hitPoint, knockDir, knockback, transform);
                            Debug.Log($"<color=orange>[IceGolem Shockwave]</color> 💥 Người chơi dính sát thương sóng chấn động! (Bán kính: {currentRadius:F1}m, Sát thương: {damage})");
                        }
                    }
                }
            }

            yield return null;
        }

        if (lineMat != null) Destroy(lineMat);
        if (waveRoot != null) Destroy(waveRoot);
    }

    private bool CheckCanDodgeByJump(Collider targetCol, Vector3 waveCenter)
    {
        PlayerController pc = targetCol.GetComponentInParent<PlayerController>();
        if (pc != null)
        {
            float footY = pc.transform.position.y;
            float heightAboveWave = footY - waveCenter.y;
            // Nếu Player không chạm sàn (!IsGrounded) VÀ có độ cao nhấc khỏi mặt đất/sóng ít nhất 0.15m:
            return !pc.IsGrounded && heightAboveWave > 0.15f;
        }

        float colFootY = targetCol.bounds.min.y;
        float genericHeight = colFootY - waveCenter.y;
        return genericHeight > jumpDodgeHeightThreshold;
    }

    private void SetupLineRenderer(LineRenderer line, Material mat, Color col, float width, int count, bool loop)
    {
        line.useWorldSpace = false;
        line.loop = loop;
        line.positionCount = count;
        line.startWidth = width;
        line.endWidth = width;
        line.material = mat;
        line.startColor = col;
        line.endColor = col;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;
    }

    // ==========================================
    // HIỆU ỨNG HÀO QUANG BÀN TAY
    // ==========================================

    private void EnableHandAuras()
    {
        if (handAuraVfxPrefab == null) return;

        if (leftHandBone != null && activeLeftHandAura == null)
        {
            activeLeftHandAura = Instantiate(handAuraVfxPrefab, leftHandBone);
            activeLeftHandAura.transform.localPosition = Vector3.zero;
            activeLeftHandAura.transform.localRotation = Quaternion.identity;
        }

        if (rightHandBone != null && activeRightHandAura == null)
        {
            activeRightHandAura = Instantiate(handAuraVfxPrefab, rightHandBone);
            activeRightHandAura.transform.localPosition = Vector3.zero;
            activeRightHandAura.transform.localRotation = Quaternion.identity;
        }
    }

    private void DisableHandAuras()
    {
        if (activeLeftHandAura != null)
        {
            Destroy(activeLeftHandAura);
            activeLeftHandAura = null;
        }

        if (activeRightHandAura != null)
        {
            Destroy(activeRightHandAura);
            activeRightHandAura = null;
        }
    }

    // ==========================================
    // COROUTINES XỬ LÝ JUMP DOWN & JUMP ATTACK
    // ==========================================

    private IEnumerator JumpDownRoutine()
    {
        isJumpingDown = true;

        if (jumpDownStartDelay > 0f)
        {
            yield return new WaitForSeconds(jumpDownStartDelay);
        }

        bool originalKinematic = rb != null && rb.isKinematic;
        bool originalGravity = rb != null && rb.useGravity;
        if (rb != null)
        {
            if (!rb.isKinematic) rb.linearVelocity = Vector3.zero;
            rb.isKinematic = true;
        }

        // Xoay mặt hướng về Player khi phát hiện
        Transform initTarget = jumpDownTarget != null ? jumpDownTarget : (autoTargetPlayerOnJumpDown ? GetPlayerTarget() : null);
        if (initTarget == null) initTarget = GetPlayerTarget();
        if (initTarget != null)
        {
            Vector3 toInit = initTarget.position - transform.position;
            toInit.y = 0f;
            if (toInit.sqrMagnitude > 0.1f)
            {
                transform.rotation = Quaternion.LookRotation(toInit.normalized);
            }
        }

        Vector3 startPos = transform.position;
        Vector3 targetLandingPos;

        // Nếu Boss đang ở trên bục đá trên cao (Y > 2.5m): Điểm xuất phát là chính vị trí bục đá hiện tại
        if (startPos.y > 2.5f)
        {
            Vector3 jumpDir;
            float jumpDist;

            if (initTarget != null)
            {
                Vector3 toTargetFlat = initTarget.position - startPos;
                toTargetFlat.y = 0f;
                float dist = toTargetFlat.magnitude;
                jumpDir = dist > 0.1f ? toTargetFlat.normalized : transform.forward;
                jumpDir.y = 0f;
                jumpDist = Mathf.Clamp(dist - 5.5f, 8f, 16f);
            }
            else
            {
                jumpDir = transform.forward;
                jumpDir.y = 0f;
                if (jumpDir.sqrMagnitude < 0.01f) jumpDir = Vector3.forward;
                jumpDir.Normalize();
                jumpDist = 12f;
            }

            Vector3 groundCandidate = startPos + jumpDir * jumpDist;
            groundCandidate.y = (initTarget != null) ? initTarget.position.y : 0f;
            targetLandingPos = GetGroundPosition(groundCandidate, true);
        }
        else
        {
            // Điểm tiếp đất là vị trí sàn tại chỗ của Boss trong phòng đấu
            targetLandingPos = GetGroundPosition(startPos, false);
            // Boss xuất phát từ trên cao lao dốc xuống sàn đấu
            startPos = targetLandingPos - transform.forward * jumpDownDistance + Vector3.up * jumpDownHeight;
            transform.position = startPos;
        }

        // 3. Kích hoạt hoạt ảnh GolemJumpDown (Pha 1: Lúc nhảy lên/nhún đà thì để tốc độ bình thường 1.0f)
        if (anim != null)
        {
            anim.SetFloat(SpeedHash, 0f);
            anim.ResetTrigger(JumpDownHash);
            anim.speed = 1.0f; // Lúc nhảy lên: Tốc độ bình thường
            if (anim.HasState(0, Animator.StringToHash("GolemJumpDown")))
            {
                anim.Play("GolemJumpDown", 0, 0f);
            }
            else
            {
                anim.Play("JumpDown", 0, 0f);
            }
        }

        // Gắn hiệu ứng Wind Trails vào 2 bàn chân trong suốt thời gian lao xuống
        if (leftFootBone == null || rightFootBone == null) FindBones();
        GameObject leftTrail = null;
        GameObject rightTrail = null;
        if (jumpDownFootTrailPrefab != null)
        {
            if (leftFootBone != null)
            {
                leftTrail = Instantiate(jumpDownFootTrailPrefab, leftFootBone);
                leftTrail.transform.localPosition = Vector3.zero;
                leftTrail.transform.localRotation = Quaternion.identity;
            }
            if (rightFootBone != null)
            {
                rightTrail = Instantiate(jumpDownFootTrailPrefab, rightFootBone);
                rightTrail.transform.localPosition = Vector3.zero;
                rightTrail.transform.localRotation = Quaternion.identity;
            }
        }

        // PHA 1: NHÚN ĐÀ VẬN SỨC TRÊN BỤC (0s -> 0.65s) - Giữ nguyên vị trí bục đá, hoạt ảnh tốc độ bình thường
        float takeoffDuration = 0.65f;
        float takeoffTimer = 0f;
        while (takeoffTimer < takeoffDuration)
        {
            takeoffTimer += Time.deltaTime;
            transform.position = startPos;
            yield return null;
        }

        // PHA 2: BẮT ĐẦU RỜI BỤC LAO DỐC CẮM XUỐNG SÀN ĐẤU (Nhảy xuống chậm đi 1 tí theo yêu cầu)
        if (anim != null)
        {
            anim.speed = jumpDownFallAnimSpeed; // Làm chậm hoạt ảnh rơi
        }

        float floorY = targetLandingPos.y;
        float flightDuration = jumpDownFallDuration > 0.1f ? jumpDownFallDuration : 1.35f;

        Vector2 startXZ = new Vector2(startPos.x, startPos.z);
        Vector2 targetXZ = new Vector2(targetLandingPos.x, targetLandingPos.z);

        float fallTimer = 0f;
        while (fallTimer < flightDuration)
        {
            fallTimer += Time.deltaTime;
            float u = Mathf.Clamp01(fallTimer / flightDuration);

            // Rơi gia tốc trọng lực u^2 tạo độ nặng nề
            float fallU = u * u;
            float currentY = Mathf.Lerp(startPos.y, floorY, fallU);

            float smoothXZ = Mathf.SmoothStep(0f, 1f, u);
            Vector2 currentXZ = Vector2.Lerp(startXZ, targetXZ, smoothXZ);

            transform.position = new Vector3(currentXZ.x, currentY, currentXZ.y);
            yield return null;
        }

        // PHA 3: TIẾP ĐẤT - Khôi phục tốc độ bình thường 1.0f ngay khi chạm sàn
        transform.position = targetLandingPos;
        if (anim != null)
        {
            anim.speed = 1.0f; // Trả lại tốc độ bình thường
            anim.ResetTrigger(JumpDownHash);
        }

        // Dọn dẹp hiệu ứng bàn chân khi đã chạm đất
        if (leftTrail != null)
        {
            foreach (var ps in leftTrail.GetComponentsInChildren<ParticleSystem>()) ps.Stop();
            Destroy(leftTrail, 0.8f);
        }
        if (rightTrail != null)
        {
            foreach (var ps in rightTrail.GetComponentsInChildren<ParticleSystem>()) ps.Stop();
            Destroy(rightTrail, 0.8f);
        }

        if (anim != null)
        {
            anim.applyRootMotion = false;
            anim.transform.localPosition = Vector3.zero;
        }

        if (rb != null)
        {
            rb.isKinematic = originalKinematic;
            rb.useGravity = originalGravity;
            if (!rb.isKinematic) rb.linearVelocity = Vector3.zero;
        }

        // CHỈ KHI CHÂN CHẠM ĐẤT MỚI PHÁT RA HIỆU ỨNG VÀ VÒNG TRÒN SÓNG LAN RA
        OnJumpDownImpact(targetLandingPos);

        yield return new WaitForSeconds(0.75f);

        if (anim != null)
        {
            anim.speed = 1.0f;
            anim.ResetTrigger(JumpDownHash);
            anim.CrossFadeInFixedTime("Idle", 0.35f);
        }

        isJumpingDown = false;
    }

    private IEnumerator JumpAttackRoutine()
    {
        isJumpingAttack = true;

        anim.SetTrigger(JumpAttackHash);

        yield return new WaitForSeconds(jumpTakeoffDelay);

        // Âm thanh Chiêu 4 khi bật nhảy lên không trung
        PlayTrackedSkillSfx(jumpAttackStartSfx, transform.position, am => am.PlayIceGolemSkill4Start(transform.position, jumpAttackStartSfx));

        bool originalKinematic = rb != null && rb.isKinematic;
        bool originalGravity = rb != null && rb.useGravity;
        if (rb != null)
        {
            if (!rb.isKinematic) rb.linearVelocity = Vector3.zero;
            rb.isKinematic = true;
        }

        Vector3 startPos = transform.position;
        Vector3 targetLandingPos;

        Transform target = jumpAttackTarget != null ? jumpAttackTarget : (autoTargetPlayer ? GetPlayerTarget() : null);

        if (target != null)
        {
            Vector3 toTarget = target.position - startPos;
            toTarget.y = 0f;
            float dist = toTarget.magnitude;

            if (dist > 0.1f)
            {
                transform.rotation = Quaternion.LookRotation(toTarget.normalized);
            }

            float desiredDist = Mathf.Min(dist - targetOffsetDistance, jumpAttackDistance);
            desiredDist = Mathf.Max(desiredDist, 1.5f);

            targetLandingPos = startPos + transform.forward * desiredDist;
        }
        else
        {
            targetLandingPos = startPos + transform.forward * jumpAttackDistance;
        }

        // 1. Giới hạn ngay điểm tiếp đất không cho vượt qua Cửa lớn phòng Boss
        targetLandingPos = ClampToArenaSafeBounds(targetLandingPos, 2.5f);

        Vector3 flightDir = (targetLandingPos - startPos);
        flightDir.y = 0f;
        float flightDist = flightDir.magnitude;
        LayerMask queryObstacleMask = GetRunAttackObstacleMask();

        if (flightDist > 0.05f)
        {
            flightDir.Normalize();
            // 2. Dùng SphereCast với bán kính 1.2m dày dặn thay vì Raycast mỏng manh
            if (Physics.SphereCast(startPos + Vector3.up * 1.6f, 1.2f, flightDir, out RaycastHit wallHit, flightDist, queryObstacleMask, QueryTriggerInteraction.Ignore))
            {
                if (!IsPlayerOrSelfCollider(wallHit.collider))
                {
                    float safeHitDist = Mathf.Max(0.5f, wallHit.distance - 2.0f);
                    targetLandingPos = startPos + flightDir * safeHitDist;
                }
            }
        }

        // 3. Clamp lại một lần nữa và lấy cao độ mặt sàn chuẩn xác
        targetLandingPos = ClampToArenaSafeBounds(targetLandingPos, 2.5f);
        targetLandingPos = GetGroundPosition(targetLandingPos);

        float flightTimer = 0f;
        Vector3 previousPos = startPos;

        while (flightTimer < jumpFlightDuration)
        {
            flightTimer += Time.deltaTime;
            float t = Mathf.Clamp01(flightTimer / jumpFlightDuration);

            Vector3 currentPos = Vector3.Lerp(startPos, targetLandingPos, t);
            float arcY = Mathf.Sin(t * Mathf.PI) * jumpAttackArcHeight;
            currentPos.y += arcY;

            // 4. Trong lúc bay trên không: Đảm bảo không bao giờ bay vượt qua Cửa phòng Boss
            currentPos = ClampToArenaSafeBounds(currentPos, 2.0f);

            // 5. Kiểm tra va chạm liên tục (Continuous Collision Sweep) giữa các frame
            Vector3 moveDelta = currentPos - previousPos;
            float stepDistance = moveDelta.magnitude;
            if (stepDistance > 0.02f)
            {
                Vector3 stepDir = moveDelta / stepDistance;
                if (Physics.SphereCast(previousPos + Vector3.up * 1.4f, 1.0f, stepDir, out RaycastHit midAirHit, stepDistance + 0.2f, queryObstacleMask, QueryTriggerInteraction.Ignore))
                {
                    if (!IsPlayerOrSelfCollider(midAirHit.collider))
                    {
                        // Va phải tường hoặc cửa giữa không trung -> Dừng bay tiến và rơi thẳng xuống sàn an toàn
                        targetLandingPos = ClampToArenaSafeBounds(previousPos, 2.5f);
                        targetLandingPos = GetGroundPosition(targetLandingPos);
                        break;
                    }
                }
            }

            transform.position = currentPos;
            previousPos = currentPos;
            yield return null;
        }

        targetLandingPos = ClampToArenaSafeBounds(targetLandingPos, 2.5f);
        targetLandingPos = GetGroundPosition(targetLandingPos);
        transform.position = targetLandingPos;

        if (anim != null)
        {
            anim.applyRootMotion = false;
            anim.transform.localPosition = Vector3.zero;
        }

        if (rb != null)
        {
            rb.isKinematic = originalKinematic;
            rb.useGravity = originalGravity;
            if (!rb.isKinematic) rb.linearVelocity = Vector3.zero;
            rb.position = targetLandingPos;
        }
        Physics.SyncTransforms();

        OnJumpAttackImpact(targetLandingPos);

        isJumpingAttack = false;
        ApplyCombatPacing();
    }

    private void OnJumpDownImpact(Vector3 landingPos)
    {
        if (jumpDownShockwaveDelay > 0f)
        {
            StartCoroutine(DelayedJumpDownShockwave(landingPos, jumpDownShockwaveDelay));
        }
        else
        {
            TriggerJumpDownImpactImmediate(landingPos);
        }
    }

    private IEnumerator DelayedJumpDownShockwave(Vector3 landingPos, float delay)
    {
        yield return new WaitForSeconds(delay);
        TriggerJumpDownImpactImmediate(landingPos);
    }

    private void TriggerJumpDownImpactImmediate(Vector3 landingPos)
    {
        if (jumpDownImpactVfx != null)
        {
            Instantiate(jumpDownImpactVfx, landingPos, Quaternion.identity);
        }

        if (jumpDownImpactSfx != null)
        {
            if (AudioManager.HasInstance)
                AudioManager.Instance.Play3D(jumpDownImpactSfx, landingPos, volume: AudioManager.Instance.VolIceGolemSkill4End, minDistance: 6f, maxDistance: 48f);
            else
                AudioSource.PlayClipAtPoint(jumpDownImpactSfx, landingPos);
        }
        else
        {
            PlayIceGolemSfx(jumpAttackImpactSfx, landingPos, am => am.PlayIceGolemSkill4End(landingPos, jumpAttackImpactSfx));
        }

        // Khi Cutscene Director đang điều khiển CameraShakeRoutine thì nhường quyền rung cho Director
        bool isDirectorCutscenePlaying = BossIntroDirector.Instance != null && BossIntroDirector.Instance.IsPlayingCutscene;
        if (!isDirectorCutscenePlaying)
        {
            StartCoroutine(TriggerCameraShake(0.35f, 0.25f));
        }

        SpawnClockwiseShockwave(
            landingPos,
            jumpDownShockwaveRadius,
            jumpDownShockwaveSpeed,
            jumpDownShockwaveDamage,
            jumpDownShockwaveKnockback,
            jumpDownShockwaveColor,
            jumpDownShockwaveVfx
        );
    }

    private void OnJumpAttackImpact(Vector3 landingPos)
    {
        StopTrackedSkillAudio();
        if (jumpAttackShockwaveDelay > 0f)
        {
            StartCoroutine(DelayedJumpAttackShockwave(landingPos, jumpAttackShockwaveDelay));
        }
        else
        {
            TriggerJumpAttackImpactImmediate(landingPos);
        }
    }

    private IEnumerator DelayedJumpAttackShockwave(Vector3 landingPos, float delay)
    {
        yield return new WaitForSeconds(delay);
        TriggerJumpAttackImpactImmediate(landingPos);
    }

    private void TriggerJumpAttackImpactImmediate(Vector3 landingPos)
    {
        if (jumpAttackImpactVfx != null)
        {
            Instantiate(jumpAttackImpactVfx, landingPos, Quaternion.identity);
        }

        // Âm thanh Chiêu 4 khi đáp xuống đất (tự ngắt ngay khi kết thúc animation JumpAttack)
        StopTrackedSkillAudio();
        PlayTrackedSkillSfx(jumpAttackImpactSfx, landingPos, am => am.PlayIceGolemSkill4End(landingPos, jumpAttackImpactSfx));
        jumpAudioStopCoroutine = StartCoroutine(StopSkillAudioWhenStateExits("JumpAttack", 1.5f));

        StartCoroutine(TriggerCameraShake(0.45f, 0.35f));

        SpawnClockwiseShockwave(
            landingPos,
            jumpAttackShockwaveRadius,
            jumpAttackShockwaveSpeed,
            jumpAttackDamage,
            jumpAttackKnockback,
            jumpAttackShockwaveColor,
            jumpAttackShockwaveVfx
        );
    }

    private IEnumerator TriggerCameraShake(float duration, float magnitude)
    {
        // Ưu tiên sử dụng hệ thống rung mềm của ThirdPersonCamera (không can thiệp cố định vị trí world, không gây khóa/kẹt camera)
        if (ThirdPersonCamera.Instance != null)
        {
            ThirdPersonCamera.Instance.TriggerShake(duration, magnitude);
            yield break;
        }

        Camera cam = Camera.main;
        if (cam == null) yield break;

        Transform camTransform = cam.transform;
        Vector3 originalPos = camTransform.localPosition;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            float x = Random.Range(-1f, 1f) * magnitude;
            float y = Random.Range(-1f, 1f) * magnitude;

            camTransform.localPosition = originalPos + new Vector3(x, y, 0f);

            elapsed += Time.deltaTime;
            yield return null;
        }

        camTransform.localPosition = originalPos;
    }

    private Vector3 GetGroundPosition(Vector3 searchPos)
    {
        return GetGroundPosition(searchPos, transform.position.y > 2.5f);
    }

    private Vector3 GetGroundPosition(Vector3 searchPos, bool forceArenaFloor)
    {
        // 1. Xác định cao độ sàn tham chiếu
        float playerFloorY = 0f;
        Transform pTarget = GetPlayerTarget();
        if (pTarget != null) playerFloorY = pTarget.position.y;
        else if (playerTarget != null) playerFloorY = playerTarget.position.y;

        // 2. Điểm xuất phát của tia raycast:
        // A. Nếu forceArenaFloor: Điểm tiếp đất sàn đấu trường xuất phát từ playerFloorY + 4m (Dưới bục đá và dưới trần nhà!)
        // Tuyệt đối không xuất phát từ 35m trên cao để tránh va phải mái nhà hoặc đỉnh bục đá!
        if (forceArenaFloor)
        {
            Vector3 rayStart = new Vector3(searchPos.x, playerFloorY + 4f, searchPos.z);
            RaycastHit[] hits = Physics.RaycastAll(rayStart, Vector3.down, 10f, ~0, QueryTriggerInteraction.Ignore);
            float bestFloorY = playerFloorY;
            float minDiff = float.MaxValue;
            bool found = false;

            foreach (var hit in hits)
            {
                if (hit.transform.root == transform.root) continue;
                if (pTarget != null && hit.transform.root == pTarget.root) continue;

                if (hit.normal.y > 0.5f)
                {
                    float diff = Mathf.Abs(hit.point.y - playerFloorY);
                    if (diff < minDiff)
                    {
                        minDiff = diff;
                        bestFloorY = hit.point.y;
                        found = true;
                    }
                }
            }

            return new Vector3(searchPos.x, found ? bestFloorY : playerFloorY, searchPos.z);
        }
        else
        {
            // B. Khi di chuyển tuần tra thông thường (Locomotion): Bám sàn từng bước
            Vector3 rayStart = new Vector3(searchPos.x, searchPos.y + 1.8f, searchPos.z);
            if (Physics.Raycast(rayStart, Vector3.down, out RaycastHit hit, 4.5f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.transform.root != transform.root && (pTarget == null || hit.transform.root != pTarget.root) && hit.normal.y > 0.45f)
                {
                    return new Vector3(searchPos.x, hit.point.y, searchPos.z);
                }
            }
            return searchPos;
        }
    }

    private void FindBones()
    {
        if (anim != null && anim.isHuman)
        {
            if (leftHandBone == null) leftHandBone = anim.GetBoneTransform(HumanBodyBones.LeftHand);
            if (rightHandBone == null) rightHandBone = anim.GetBoneTransform(HumanBodyBones.RightHand);
            if (mouthBone == null) mouthBone = anim.GetBoneTransform(HumanBodyBones.Head);
            if (leftFootBone == null) leftFootBone = anim.GetBoneTransform(HumanBodyBones.LeftFoot);
            if (rightFootBone == null) rightFootBone = anim.GetBoneTransform(HumanBodyBones.RightFoot);
        }

        Transform[] allChildren = GetComponentsInChildren<Transform>(true);
        foreach (Transform t in allChildren)
        {
            string lowerName = t.name.ToLower();
            if (leftHandBone == null && (t.name == "BossHitboxT" || lowerName.Contains("hand_l") || lowerName.Contains("lefthand") || lowerName.Contains("wrist_l")))
            {
                leftHandBone = t;
            }
            if (rightHandBone == null && (t.name == "BossHitboxP" || lowerName.Contains("hand_r") || lowerName.Contains("righthand") || lowerName.Contains("wrist_r")))
            {
                rightHandBone = t;
            }
            if (mouthBone == null && (t.name == "Mieng" || lowerName.Contains("head") || lowerName.Contains("mouth") || lowerName.Contains("face")))
            {
                mouthBone = t;
            }
            if (leftFootBone == null && (t.name == "BanChanT" || lowerName.Contains("foot_l") || lowerName.Contains("leftfoot") || lowerName.Contains("ankle_l")))
            {
                leftFootBone = t;
            }
            if (rightFootBone == null && (t.name == "BanChanP" || lowerName.Contains("foot_r") || lowerName.Contains("rightfoot") || lowerName.Contains("ankle_r")))
            {
                rightFootBone = t;
            }
        }
    }

    /// <summary>
    /// Lấy vị trí lơ lửng chính giữa hai bàn tay trên trời khi Boss giơ 2 tay gồng tụ lực quả cầu Ice Ball
    /// </summary>
    public Vector3 GetBetweenHandsPosition()
    {
        if (leftHandBone != null && rightHandBone != null)
        {
            return (leftHandBone.position + rightHandBone.position) * 0.5f + Vector3.up * 0.35f;
        }
        else if (rightHandBone != null)
        {
            return rightHandBone.position + Vector3.up * 0.5f;
        }
        else if (leftHandBone != null)
        {
            return leftHandBone.position + Vector3.up * 0.5f;
        }
        return transform.position + Vector3.up * 4.2f + transform.forward * 0.8f;
    }

    private void AutoAssignVfx()
    {
#if UNITY_EDITOR
        if (flameVfxPrefab == null)
        {
            flameVfxPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/VFX/A VFX Prefabs/Other/Flame Thrower.prefab");
        }
        if (attack1ImpactVfxPrefab == null)
        {
            attack1ImpactVfxPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/VFX/A VFX Prefabs/Explosiion/Impact.prefab");
        }
        if (handSlamImpactVfx == null)
        {
            handSlamImpactVfx = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Characters/Boss/IceGolem/VFX/Attack1 Effect.prefab");
        }
        if (jumpDownImpactVfx == null)
        {
            jumpDownImpactVfx = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/VFX/A VFX Prefabs/Impact/Ground Impact.prefab");
        }
        if (jumpAttackImpactVfx == null)
        {
            jumpAttackImpactVfx = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/VFX/A VFX Prefabs/Impact/Ice Impact.prefab");
        }
        if (iceBallPrefab == null)
        {
            iceBallPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Characters/Boss/IceGolem/VFX/Purple Orb.prefab");
        }
        if (jumpDownFootTrailPrefab == null)
        {
            jumpDownFootTrailPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/VFX/A VFX Prefabs/Other/Wind Trails.prefab");
        }
#endif
    }

    // ==========================================
    // GIZMOS TRỰC QUAN HÓA TRONG SCENE VIEW
    // ==========================================

    private void OnDrawGizmosSelected()
    {
        Vector3 start = transform.position;

        // 0. Đường ngắm khóa mục tiêu Player (Màu Tím Hồng / Magenta)
        Transform target = playerTarget != null ? playerTarget : (autoFindPlayer ? GetPlayerTarget() : null);
        if (target != null)
        {
            Gizmos.color = new Color(1f, 0.1f, 0.8f, 0.9f);
            Gizmos.DrawLine(start + Vector3.up * 1.5f, target.position + Vector3.up * 1.0f);
            Gizmos.DrawWireSphere(target.position + Vector3.up * 1.0f, 0.45f);
        }

        // 1. Vùng va chạm Attack 1 (Màu Cam Đỏ)
        Vector3 hitDir1 = transform.forward;
        float hitDist1 = attack1HitDistance;
        if (target != null)
        {
            Vector3 toTarget = target.position - start;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude > 0.05f)
            {
                hitDir1 = toTarget.normalized;
                hitDist1 = Mathf.Clamp(toTarget.magnitude, 1.2f, attack1HitDistance + 0.6f);
            }
        }
        Vector3 hit1Center = start + hitDir1 * hitDist1 + Vector3.up * attack1HitHeight;
        Gizmos.color = new Color(1f, 0.35f, 0.1f, 0.5f);
        Gizmos.DrawWireSphere(hit1Center, attack1HitRadius);
        Gizmos.DrawLine(start + Vector3.up * attack1HitHeight, hit1Center);

        // 1. Cung nhảy và vòng xoáy JumpAttack (Vàng / Đỏ)
        Gizmos.color = Color.yellow;
        Vector3 attackTarget = start + transform.forward * jumpAttackDistance;
        Gizmos.DrawLine(start, attackTarget);
        Gizmos.DrawWireSphere(attackTarget, 0.5f);

        Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.35f);
        Gizmos.DrawWireSphere(attackTarget, jumpAttackShockwaveRadius);

        // 2. Khoảng cách bay và vòng xoáy JumpDown (Cyan)
        Gizmos.color = Color.cyan;
        Vector3 jumpDownTargetPos = start + transform.forward * jumpDownDistance;
        Gizmos.DrawLine(start, jumpDownTargetPos);
        Gizmos.DrawWireSphere(jumpDownTargetPos, 0.6f);

        Vector3 jumpDownAir = start - transform.forward * jumpDownDistance + Vector3.up * jumpDownHeight;
        Gizmos.color = new Color(0f, 1f, 1f, 0.4f);
        Gizmos.DrawLine(jumpDownAir, start);
        Gizmos.DrawWireSphere(jumpDownAir, 0.8f);

        Gizmos.color = new Color(0.1f, 0.8f, 1f, 0.35f);
        Gizmos.DrawWireSphere(jumpDownTargetPos, jumpDownShockwaveRadius);

        // 3. Vòng xoáy GumoGumo (Xanh Băng)
        Gizmos.color = new Color(0.2f, 0.85f, 1f, 0.5f);
        Vector3 gumoCenter = start + transform.forward * 1.5f;
        Gizmos.DrawWireSphere(gumoCenter, gumoShockwaveRadius);

        // 4. Hình nón phun lửa của Attack 3 (Màu Cam / Đỏ nổi bật)
        Vector3 fOrigin = GetMouthPosition();
        Vector3 fDir = GetFlameDirection();
        Vector3 fDirFlat = new Vector3(fDir.x, 0f, fDir.z).normalized;
        if (fDirFlat.sqrMagnitude < 0.001f) fDirFlat = transform.forward;

        Gizmos.color = new Color(1f, 0.5f, 0f, 0.95f);
        Gizmos.DrawRay(fOrigin, fDir * flameRange);
        Gizmos.DrawWireSphere(fOrigin, 0.15f);

        float halfAng = flameConeAngle * 0.5f;
        Quaternion lRot = Quaternion.AngleAxis(-halfAng, Vector3.up);
        Quaternion rRot = Quaternion.AngleAxis(halfAng, Vector3.up);

        Gizmos.color = new Color(1f, 0.45f, 0f, 0.5f);
        Gizmos.DrawRay(fOrigin, (lRot * fDirFlat) * flameRange);
        Gizmos.DrawRay(fOrigin, (rRot * fDirFlat) * flameRange);

        // Vẽ thêm rẻ quạt trên mặt đất để dễ quan sát vùng sát thương thực tế
        Vector3 floorOrigin = new Vector3(fOrigin.x, transform.position.y + 0.1f, fOrigin.z);
        Gizmos.color = new Color(1f, 0.2f, 0f, 0.6f);
        Gizmos.DrawRay(floorOrigin, (lRot * fDirFlat) * flameRange);
        Gizmos.DrawRay(floorOrigin, (rRot * fDirFlat) * flameRange);
        Gizmos.DrawRay(floorOrigin, fDirFlat * flameRange);

        float endRadius = flameRange * Mathf.Tan(halfAng * Mathf.Deg2Rad);
        Gizmos.DrawWireSphere(floorOrigin + fDirFlat * flameRange, endRadius);

        // 5. Quãng đường húc thẳng và hành lang va chạm của RunAttack - Chiêu 5 (Màu Xanh Dương Thiên Thạch)
        Vector3 runDir = transform.forward;
        runDir.y = 0f;
        if (runDir.sqrMagnitude < 0.001f) runDir = Vector3.forward;
        runDir.Normalize();
        Vector3 runRight = Vector3.Cross(Vector3.up, runDir).normalized;

        float effectiveRunDist = Mathf.Max(0f, runAttackDistance);
        bool blockedByWall = TryGetRunAttackObstacle(start, runDir, effectiveRunDist, out RaycastHit runWallHit);
        float drawDist = blockedByWall ? Mathf.Max(0f, runWallHit.distance - 1.5f) : effectiveRunDist;

        Vector3 runStartFloor = start + Vector3.up * 0.12f;
        Vector3 runEndFloor = runStartFloor + runDir * effectiveRunDist;
        Vector3 runActualEndFloor = runStartFloor + runDir * drawDist;

        // Trục đường húc chính (dưới sàn & ngang ngực) + hai biên hành lang va chạm
        Gizmos.color = new Color(0.15f, 0.78f, 1f, 0.95f);
        Gizmos.DrawLine(runStartFloor, runEndFloor);
        Gizmos.DrawLine(start + Vector3.up * 1.3f, start + Vector3.up * 1.3f + runDir * effectiveRunDist);

        Gizmos.color = new Color(0.25f, 0.88f, 1f, 0.65f);
        Gizmos.DrawLine(runStartFloor + runRight * runAttackHitRadius, runEndFloor + runRight * runAttackHitRadius);
        Gizmos.DrawLine(runStartFloor - runRight * runAttackHitRadius, runEndFloor - runRight * runAttackHitRadius);

        // Vạch chia mỗi 5 mét trên đường húc để dễ ước lượng cự ly trên Scene
        for (float mark = 5f; mark < effectiveRunDist; mark += 5f)
        {
            Vector3 markCenter = runStartFloor + runDir * mark;
            if (Mathf.Abs(mark - runAttackAccelerationDistance) < 0.25f)
            {
                Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.95f); // Vạch vàng tại mốc 5m đạt max tốc độ
                Gizmos.DrawLine(markCenter - runRight * 1.15f, markCenter + runRight * 1.15f);
            }
            else
            {
                Gizmos.color = new Color(0.25f, 0.88f, 1f, 0.65f);
                Gizmos.DrawLine(markCenter - runRight * 0.75f, markCenter + runRight * 0.75f);
            }
        }

        // Điểm dừng thân Boss (Sphere xanh dương) + Vùng quét hitbox xa nhất tại điểm cuối
        Gizmos.DrawWireSphere(runEndFloor, 0.55f);
        Vector3 runEndHitCenter = start + runDir * (effectiveRunDist + 1.6f) + Vector3.up * 1.3f;
        Gizmos.color = new Color(0.05f, 0.55f, 1f, 0.75f);
        Gizmos.DrawWireSphere(runEndHitCenter, runAttackHitRadius);

        // Mũi tên chỉ hướng ở cuối quãng húc
        Gizmos.color = new Color(0.15f, 0.95f, 1f, 0.95f);
        Gizmos.DrawLine(runEndFloor, runEndFloor - runDir * 1.2f + runRight * 0.8f);
        Gizmos.DrawLine(runEndFloor, runEndFloor - runDir * 1.2f - runRight * 0.8f);

        // Nếu phía trước có tường cản trước khi hết quãng đường -> vẽ điểm chặn màu đỏ
        if (blockedByWall)
        {
            Gizmos.color = new Color(1f, 0.25f, 0.25f, 0.95f);
            Gizmos.DrawWireSphere(runActualEndFloor + Vector3.up * 1.3f, 0.75f);
        }
    }

    private void EnsureBodyAuraLight()
    {
        Transform auraTrans = transform.Find("Boss_Aura_Light");
        if (auraTrans == null)
        {
            GameObject auraObj = new GameObject("Boss_Aura_Light");
            auraObj.transform.SetParent(transform, false);
            auraObj.transform.localPosition = new Vector3(0f, 2.5f, 0f); // Ngang ngực Boss cao 5m

            Light auraLight = auraObj.AddComponent<Light>();
            auraLight.type = LightType.Point;
            auraLight.color = bodyAuraColor;
            auraLight.range = bodyAuraRange;
            auraLight.intensity = bodyAuraIntensity;
            auraLight.shadows = LightShadows.None;
        }
    }

    // =========================================================================
    // HỆ THỐNG ĐẠO DIỄN CUTSCENE INTRO & BỤC ĐÁ (TASK D02-4)
    // =========================================================================

    /// <summary>
    /// Đặt Boss vào chế độ đứng yên trên bục đá ở thế Idle (trước khi người chơi bước vào phòng)
    /// </summary>
    public void SetStandbyOnPedestal(bool standby)
    {
        isCinematicStandby = standby;
        if (standby)
        {
            hasTriggeredJumpDown = false;
            isOpeningSequence = false;
            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.isKinematic = true;
            }
            if (anim != null)
            {
                anim.applyRootMotion = false;
                anim.transform.localPosition = Vector3.zero;
                anim.SetFloat(SpeedHash, 0f);
                anim.Play("Idle", 0, 0f);
            }
        }
        else
        {
            if (rb != null)
            {
                rb.isKinematic = false;
                rb.useGravity = true;
            }
        }
    }

    /// <summary>
    /// Kích hoạt chuỗi động tác cố định JumpDown từ trên bục đá (giống như Weaken hay 50% HP)
    /// </summary>
    public void TriggerOpeningJumpDownSequence(System.Action onLanded = null, Vector3 customLandingPos = default)
    {
        if (hasTriggeredJumpDown || isOpeningSequence || isDead) return;
        hasTriggeredJumpDown = true;
        if (openingSequenceCoroutine != null) StopCoroutine(openingSequenceCoroutine);
        openingSequenceCoroutine = StartCoroutine(OpeningJumpDownSequenceRoutine(onLanded, customLandingPos));
    }

    /// <summary>
    /// Alias tương thích ngược cho Cutscene Director hoặc hệ thống cũ
    /// </summary>
    public void PlayIntroJumpDownFromPedestal(Vector3 targetLandingPos, System.Action onLanded = null)
    {
        TriggerOpeningJumpDownSequence(onLanded, targetLandingPos);
    }

    private IEnumerator OpeningJumpDownSequenceRoutine(System.Action onLanded, Vector3 customLandingPos = default)
    {
        isOpeningSequence = true;
        isJumpingDown = true;
        isCinematicStandby = true; // Khóa AI và điều khiển di chuyển

        // Dừng và dọn dẹp các đòn đánh dở dang (nếu có)
        CancelActiveAttackCoroutines();

        bool originalKinematic = rb != null && rb.isKinematic;
        bool originalGravity = rb != null && rb.useGravity;
        if (rb != null)
        {
            if (!rb.isKinematic) rb.linearVelocity = Vector3.zero;
            rb.isKinematic = true;
        }

        // 1. Tự động xoay mặt dứt khoát hướng về phía đối thủ
        Transform target = GetPlayerTarget();
        if (target != null)
        {
            Vector3 toTarget = target.position - transform.position;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude > 0.1f)
            {
                transform.rotation = Quaternion.LookRotation(toTarget.normalized);
            }
        }

        // Dừng nhẹ 0.25s để tạo nhịp nhận diện kẻ xâm nhập và lấy đà trước khi phóng mình xuống
        yield return new WaitForSeconds(0.25f);

        // 2. Xác định điểm xuất phát trên bục và điểm tiếp đất sàn đấu trường
        Vector3 startPos = transform.position;
        Vector3 targetLandingPos;

        // Nếu có customLandingPos từ Director thì ưu tiên sử dụng chính xác điểm tiếp đất đó
        if (customLandingPos != Vector3.zero)
        {
            targetLandingPos = customLandingPos;
            Vector3 toCustom = targetLandingPos - startPos;
            toCustom.y = 0f;
            if (toCustom.sqrMagnitude > 0.1f)
            {
                transform.rotation = Quaternion.LookRotation(toCustom.normalized);
            }
        }
        // Nếu Boss đang ở trên bục đá (Y > 2.5m): Điểm tiếp đất nằm trên sàn đấu trường phía trước bục
        else if (startPos.y > 2.5f)
        {
            Vector3 jumpDir;
            float jumpDist;

            if (target != null)
            {
                Vector3 toPlayerFlat = target.position - startPos;
                toPlayerFlat.y = 0f;
                float distToPlayer = toPlayerFlat.magnitude;
                jumpDir = distToPlayer > 0.1f ? toPlayerFlat.normalized : transform.forward;
                jumpDir.y = 0f;

                // Boss nhảy về phía người chơi: Đáp xuống cách người chơi khoảng 5.5m (khoảng cách giao tranh đẹp mắt)
                // Đồng thời cách bục tối thiểu 8m và tối đa 16m để chắc chắn rơi xuống giữa sàn đấu
                jumpDist = Mathf.Clamp(distToPlayer - 5.5f, 8f, 16f);
            }
            else
            {
                jumpDir = transform.forward;
                jumpDir.y = 0f;
                if (jumpDir.sqrMagnitude < 0.01f) jumpDir = Vector3.forward;
                jumpDir.Normalize();
                jumpDist = 12f;
            }

            Vector3 groundCandidate = startPos + jumpDir * jumpDist;
            groundCandidate.y = (target != null) ? target.position.y : 0f;
            targetLandingPos = GetGroundPosition(groundCandidate, true);
        }
        else
        {
            Vector3 groundCandidate = startPos + transform.forward * 4f;
            targetLandingPos = GetGroundPosition(groundCandidate, false);
        }

        // 3. Kích hoạt hoạt ảnh GolemJumpDown (Pha 1: Lúc nhảy lên/nhún đà thì để tốc độ bình thường 1.0f)
        if (anim != null)
        {
            anim.SetFloat(SpeedHash, 0f);
            anim.ResetTrigger(JumpDownHash);
            anim.speed = 1.0f; // Lúc nhảy lên: Tốc độ bình thường
            if (anim.HasState(0, Animator.StringToHash("GolemJumpDown")))
            {
                anim.Play("GolemJumpDown", 0, 0f);
            }
            else
            {
                anim.Play("JumpDown", 0, 0f);
            }
        }

        // 4. Gắn hiệu ứng Wind Trails vào 2 bàn chân trong suốt thời gian lao xuống
        if (leftFootBone == null || rightFootBone == null) FindBones();
        GameObject leftTrail = null;
        GameObject rightTrail = null;
        if (jumpDownFootTrailPrefab != null)
        {
            if (leftFootBone != null)
            {
                leftTrail = Instantiate(jumpDownFootTrailPrefab, leftFootBone);
                leftTrail.transform.localPosition = Vector3.zero;
                leftTrail.transform.localRotation = Quaternion.identity;
            }
            if (rightFootBone != null)
            {
                rightTrail = Instantiate(jumpDownFootTrailPrefab, rightFootBone);
                rightTrail.transform.localPosition = Vector3.zero;
                rightTrail.transform.localRotation = Quaternion.identity;
            }
        }

        // PHA 1: NHÚN ĐÀ VẬN SỨC TRÊN BỤC (0s -> 0.65s) - Giữ nguyên vị trí bục đá, hoạt ảnh tốc độ bình thường
        float takeoffDuration = 0.65f;
        float takeoffTimer = 0f;
        while (takeoffTimer < takeoffDuration)
        {
            takeoffTimer += Time.deltaTime;
            transform.position = startPos;
            yield return null;
        }

        // PHA 2: BẮT ĐẦU RỜI BỤC LAO DỐC CẮM XUỐNG SÀN ĐẤU (Nhảy xuống chậm đi 1 tí theo yêu cầu)
        if (anim != null)
        {
            anim.speed = jumpDownFallAnimSpeed; // Làm chậm hoạt ảnh rơi
        }

        float floorY = targetLandingPos.y;
        float flightDuration = jumpDownFallDuration > 0.1f ? jumpDownFallDuration : 1.35f;

        Vector2 startXZ = new Vector2(startPos.x, startPos.z);
        Vector2 targetXZ = new Vector2(targetLandingPos.x, targetLandingPos.z);

        float fallTimer = 0f;
        while (fallTimer < flightDuration)
        {
            fallTimer += Time.deltaTime;
            float u = Mathf.Clamp01(fallTimer / flightDuration);

            // Rơi gia tốc trọng lực u^2 tạo độ cắm dốc nặng nề
            float fallU = u * u;
            float currentY = Mathf.Lerp(startPos.y, floorY, fallU);

            float smoothXZ = Mathf.SmoothStep(0f, 1f, u);
            Vector2 currentXZ = Vector2.Lerp(startXZ, targetXZ, smoothXZ);

            transform.position = new Vector3(currentXZ.x, currentY, currentXZ.y);
            yield return null;
        }

        // PHA 3: TIẾP ĐẤT - Ghim vị trí tiếp đất và khôi phục tốc độ bình thường 1.0f ngay khi chạm sàn
        transform.position = targetLandingPos;
        if (anim != null)
        {
            anim.applyRootMotion = false;
            anim.transform.localPosition = Vector3.zero;
            anim.speed = 1.0f; // Trả lại tốc độ bình thường khi tiếp đất
            anim.ResetTrigger(JumpDownHash);
        }

        // Dọn dẹp hiệu ứng vệt chân
        if (leftTrail != null)
        {
            foreach (var ps in leftTrail.GetComponentsInChildren<ParticleSystem>()) ps.Stop();
            Destroy(leftTrail, 0.8f);
        }
        if (rightTrail != null)
        {
            foreach (var ps in rightTrail.GetComponentsInChildren<ParticleSystem>()) ps.Stop();
            Destroy(rightTrail, 0.8f);
        }

        // 6. CHỈ KHI CHÂN CHẠM ĐẤT MỚI PHÁT NỔ HIỆU ỨNG VÀ VÒNG TRÒN SÓNG LAN RA
        OnJumpDownImpact(targetLandingPos);

        onLanded?.Invoke();

        // 7. Chờ Boss đứng dậy hồi vị từ tư thế tiếp đất (0.75s ở tốc độ 1.0f)
        yield return new WaitForSeconds(0.75f);

        // Chuyển mượt mà về Idle và triệt tiêu vĩnh viễn trigger JumpDown để không lặp lại lần 2
        if (anim != null)
        {
            anim.applyRootMotion = false;
            anim.transform.localPosition = Vector3.zero;
            anim.speed = 1.0f;
            anim.ResetTrigger(JumpDownHash);
            anim.CrossFadeInFixedTime("Idle", 0.35f);
        }

        // Khôi phục vật lý

        if (rb != null)
        {
            rb.isKinematic = originalKinematic;
            rb.useGravity = originalGravity;
            if (!rb.isKinematic) rb.linearVelocity = Vector3.zero;
        }

        // 8. KẾT THÚC CHUỖI CỐ ĐỊNH & BÀN GIAO QUYỀN ĐIỀU KHIỂN CHO AI
        isJumpingDown = false;
        isOpeningSequence = false;
        openingSequenceCoroutine = null;
        if (anim != null) anim.ResetTrigger(JumpDownHash);

        // Nếu đang trong Cutscene điện ảnh, duy trì isCinematicStandby để Director điều khiển tiếp Pha 4 (phun băng) và Pha 5
        bool isDirectorCutscenePlaying = BossIntroDirector.Instance != null && BossIntroDirector.Instance.IsPlayingCutscene;
        if (!isDirectorCutscenePlaying)
        {
            isCinematicStandby = false;
            ApplyCombatPacing();
            Debug.Log("<color=green>[IceGolemController]</color> ⚔️ Hoàn tất chuỗi JumpDown mở màn! Bàn giao quyền điều khiển cho AI.");
        }
        else
        {
            Debug.Log("<color=cyan>[IceGolemController]</color> 🎬 Đã tiếp đất trong Cutscene! Duy trì Standby để tiếp tục chuỗi đạo diễn.");
        }
    }

    /// <summary>
    /// Kích hoạt đòn phun băng chào sân trong Cutscene mở màn
    /// </summary>
    public void PlayIntroBreath(System.Action onFinished = null)
    {
        StartCoroutine(IntroBreathRoutine(onFinished));
    }

    private IEnumerator IntroBreathRoutine(System.Action onFinished)
    {
        yield return StartCoroutine(FlameBreathRoutine());
        onFinished?.Invoke();
    }

}
