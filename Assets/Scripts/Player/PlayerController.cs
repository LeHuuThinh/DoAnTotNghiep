using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Cấu hình tùy chọn cho từng hành động Idle Flair ngẫu nhiên.
/// Cho phép chủ động chọn động tác nào thu kiếm & giải phóng 2 tay (vươn vai, khởi động...),
/// và động tác nào vẫn giữ nguyên kiếm trên tay phải.
/// </summary>
[System.Serializable]
public class IdleActionConfig
{
    [Tooltip("Tên State trong Animator của Player (ví dụ: Idle Action 1, Idle Action 2...)")]
    public string stateName = "Idle Action 1";

    [Tooltip("Nếu TÍCH CHỌN: Thu nhỏ kiếm biến mất và tắt Layer tay phải (2 tay cử động tự do: vươn vai, khởi động...). Nếu BỎ CHỌN: Vẫn cầm kiếm và giữ Layer tay phải bình thường.")]
    public bool hideWeaponAndFreeHands = true;

    [Tooltip("Ghi chú mô tả hành động (ví dụ: Vươn vai, Khởi động, Ngắm kiếm...)")]
    public string description = "";
}

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("State")]
    public bool canMove = true;
    [Tooltip("Hệ số nhân tốc độ di chuyển (Dùng cho Admin Super Speed hoặc Buff/Debuff)")]
    public float speedMultiplier = 1.0f;
    public float SpeedMultiplier
    {
        get => speedMultiplier;
        set => speedMultiplier = Mathf.Max(0.1f, value);
    }

    public float EquipmentSpeedMultiplier => InfiniteLabyrinth.Inventory.InventoryManager.HasInstance
        ? (1f + InfiniteLabyrinth.Inventory.InventoryManager.Instance.GetTotalMoveSpeedBonus() / 100f)
        : 1f;

    private float temporarySpeedBonusTimer = 0f;
    private float temporarySpeedBonusPercent = 0f;
    private float temporarySpeedBonusMaxDuration = 2.5f;

    public bool HasTemporarySpeedBoost => temporarySpeedBonusTimer > 0f;
    public float TemporarySpeedBonusTimer => temporarySpeedBonusTimer;
    public float TemporarySpeedBonusDuration => temporarySpeedBonusMaxDuration > 0f ? temporarySpeedBonusMaxDuration : 2.5f;
    public float TemporarySpeedBonusPercent => temporarySpeedBonusPercent;

    public void TriggerTemporarySpeedBoost(float percent, float duration)
    {
        temporarySpeedBonusPercent = Mathf.Max(temporarySpeedBonusPercent, percent);
        temporarySpeedBonusTimer = Mathf.Max(temporarySpeedBonusTimer, duration);
        temporarySpeedBonusMaxDuration = Mathf.Max(temporarySpeedBonusMaxDuration, duration);
    }

    public float EffectiveSpeedMultiplier
    {
        get
        {
            float buff = temporarySpeedBonusTimer > 0f ? (1f + temporarySpeedBonusPercent / 100f) : 1f;
            return speedMultiplier * EquipmentSpeedMultiplier * buff;
        }
    }

    [Header("Movement Speeds")]
    [SerializeField] private float moveSpeed = 4f;
    [SerializeField] private float strafeSpeed = 3.8f;      // Tốc độ khi bước ngang/lùi vờn quái
    [SerializeField] private float runSpeed = 8f;
    [SerializeField] private float gravity = -20f;
    [SerializeField] private float rotationSpeed = 12f;

    [Header("Run / Sprint Settings (Shift Key)")]
    [Tooltip("Thời gian giữ Shift (giây) để bắt đầu chạy nước rút. Nhả ra trước mốc này sẽ là Lăn né (Roll).")]
    [SerializeField] private float sprintHoldThreshold = 0.25f;
    [SerializeField] private float speedDampTime = 0.1f;

    [Header("Jump Settings (Fixed Trajectory & Air Control)")]
    [SerializeField] private float jumpHeight = 1.5f;
    [SerializeField] private float jumpDelay = 0.15f;
    [Tooltip("Khả năng điều chỉnh hướng khi đang ở trên không (0 = quán tính tuyệt đối, 0.3 - 0.5 = cho phép lạng lách né bẫy/đáp sàn)")]
    [Range(0f, 1f)] [SerializeField] private float airControl = 0.35f;

    [Header("Roll Settings")]
    [SerializeField] private float rollSpeed = 12f;
    [SerializeField] private float rollDuration = 0.6f;
    [Tooltip("Thời gian bất tử (i-frame) tính từ khi bắt đầu lăn né (giây, khuyên dùng 0.45s)")]
    [SerializeField] private float rollIFrameDuration = 0.45f;

    [Header("Ground Detection")]
    [Tooltip("LayerMask dùng để nhận diện mặt sàn và dự đoán tiếp đất (Anticipation)")]
    [SerializeField] private LayerMask groundLayers = ~0;

    [Header("Landing Recovery Settings")]
    [Tooltip("Thời gian khựng chân khi nhảy thường (giây). Mặc định = 0 để khi bấm WASD nhân vật hủy Land và chạy tiếp cực kỳ mượt mà. Đặt > 0 (vd 0.35s) nếu muốn nhân vật bắt buộc phải quỵ gối Land xong mới được đi.")]
    [SerializeField] private float softLandLockDuration = 0f;

    [Tooltip("Thời gian khựng chân khi rơi từ trên cao/tầng 2 xuống (Hard Landing) để tạo sức nặng và chấn động chân thực (giây, khuyên dùng 0.35s).")]
    [SerializeField] private float hardLandLockDuration = 0.35f;

    private float landingLockTimer = 0f;

    [Header("Idle Flair Actions")]
    [SerializeField] private bool enableIdleActions = true;
    [Tooltip("Thời gian đứng yên tối thiểu trước khi kích hoạt hành động ngẫu nhiên (giây)")]
    [SerializeField] private float minIdleActionDelay = 6f;
    [Tooltip("Thời gian đứng yên tối đa trước khi kích hoạt hành động ngẫu nhiên (giây)")]
    [SerializeField] private float maxIdleActionDelay = 12f;

    [Tooltip("Thời gian thanh kiếm thu nhỏ dần khi chuẩn bị thực hiện động tác Idle (giây)")]
    [SerializeField] private float weaponShrinkDuration = 0.22f;
    [Tooltip("Thời gian thanh kiếm phóng to hiện lại sau khi kết thúc động tác Idle (giây)")]
    [SerializeField] private float weaponGrowDuration = 0.25f;

    [Tooltip("Danh sách cấu hình các hành động Idle ngẫu nhiên. Cho phép chủ động chọn động tác nào thu kiếm & tắt layer tay phải, động tác nào giữ kiếm.")]
    [SerializeField] private List<IdleActionConfig> idleActionConfigs = new List<IdleActionConfig>()
    {
        new IdleActionConfig { stateName = "Idle Action 1", hideWeaponAndFreeHands = true, description = "Vươn vai (Tự do 2 tay)" },
        new IdleActionConfig { stateName = "Idle Action 2", hideWeaponAndFreeHands = true, description = "Khởi động (Tự do 2 tay)" },
        new IdleActionConfig { stateName = "Idle Action 3", hideWeaponAndFreeHands = true, description = "Động tác 3 (Tự do 2 tay)" },
        new IdleActionConfig { stateName = "Idle Action 4", hideWeaponAndFreeHands = true, description = "Động tác 4 (Tự do 2 tay)" }
    };

    [SerializeField, HideInInspector] private string[] idleActionStateNames; // Tương thích ngược phiên bản cũ

    private float idleTimer = 0f;
    private float nextIdleActionDelay = 8f;
    private bool isPlayingIdleAction = false;
    private bool isPreparingIdleAction = false;
    private bool currentActionFreedHands = false;
    private Coroutine idleTransitionCoroutine = null;

    [Header("References")]
    [SerializeField] private Animator animator;
    [SerializeField] private ThirdPersonCamera thirdPersonCamera;
    [SerializeField] private TargetLockSystem targetLockSystem;
    [SerializeField] private PlayerCombat playerCombat;                 // Tham chiếu tới PlayerCombat
    [SerializeField] private PlayerWeaponVisualSync weaponVisualSync;   // Tham chiếu đồng bộ mô hình kiếm
    [SerializeField] private RHandAdjust rHandAdjust;                   // Tham chiếu điều chỉnh góc xương tay phải
    [SerializeField] private PlayerStats playerStats;                   // Tham chiếu tới PlayerStats
    [SerializeField] private Health health;                             // Tham chiếu tới Health để điều khiển I-Frames

    // Components & Physics States
    private CharacterController characterController;
    private float verticalVelocity;
    private bool wasGrounded = true;

    // Shift (Roll / Sprint) States
    private float shiftHoldTimer = 0f;
    private bool isShiftHeld = false;
    private bool isSprinting = false;

    // Roll Execution States
    private bool isRolling;
    private float rollTimer;
    private float rollIFrameTimer;
    private Vector3 rollDirection;

    // Jump States
    private Vector3 lockedAirVelocity;
    private Vector3 pendingJumpVelocity;
    private bool isPreparingJump;
    private float jumpTimer;
    private float jumpStartY;
    private bool isJumping;
    private float inAirTimer;

    // Animator Hashes
    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int IsRunningHash = Animator.StringToHash("IsRunning");
    private static readonly int JumpHash = Animator.StringToHash("Jump");
    private static readonly int RollHash = Animator.StringToHash("Roll");
    private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
    private static readonly int IsFallingHash = Animator.StringToHash("IsFalling");
    private static readonly int IsLockedOnHash = Animator.StringToHash("IsLockedOn");
    private static readonly int StrafeXHash = Animator.StringToHash("StrafeX");
    private static readonly int StrafeZHash = Animator.StringToHash("StrafeZ");

    public bool IsRolling => isRolling;
    public bool IsGrounded => characterController.isGrounded;
    public ThirdPersonCamera ThirdPersonCamera => thirdPersonCamera;
    private bool IsRunning => isSprinting && !(targetLockSystem != null && targetLockSystem.IsLockedOn);

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (targetLockSystem == null) targetLockSystem = GetComponent<TargetLockSystem>();

        // Tự động tìm PlayerCombat ở cả Object cha lẫn Object con
        if (playerCombat == null)
        {
            playerCombat = GetComponent<PlayerCombat>();
            if (playerCombat == null) playerCombat = GetComponentInChildren<PlayerCombat>();
        }

        if (weaponVisualSync == null)
        {
            weaponVisualSync = GetComponent<PlayerWeaponVisualSync>();
            if (weaponVisualSync == null) weaponVisualSync = GetComponentInChildren<PlayerWeaponVisualSync>();
            if (weaponVisualSync == null) weaponVisualSync = GetComponentInParent<PlayerWeaponVisualSync>();
        }

        if (rHandAdjust == null)
        {
            rHandAdjust = GetComponent<RHandAdjust>();
            if (rHandAdjust == null) rHandAdjust = GetComponentInChildren<RHandAdjust>();
            if (rHandAdjust == null) rHandAdjust = GetComponentInParent<RHandAdjust>();
        }

        // Tương thích ngược: Nếu idleActionConfigs rỗng nhưng có mảng cũ idleActionStateNames
        if ((idleActionConfigs == null || idleActionConfigs.Count == 0) && idleActionStateNames != null && idleActionStateNames.Length > 0)
        {
            idleActionConfigs = new List<IdleActionConfig>();
            for (int i = 0; i < idleActionStateNames.Length; i++)
            {
                idleActionConfigs.Add(new IdleActionConfig
                {
                    stateName = idleActionStateNames[i],
                    hideWeaponAndFreeHands = true,
                    description = $"Động tác {i + 1}"
                });
            }
        }

        if (playerStats == null)
        {
            playerStats = GetComponent<PlayerStats>();
            if (playerStats == null) playerStats = GetComponentInParent<PlayerStats>();
            if (playerStats == null) playerStats = gameObject.AddComponent<PlayerStats>();
        }

        if (health == null)
        {
            health = GetComponent<Health>();
            if (health == null) health = GetComponentInParent<Health>();
        }

        if (thirdPersonCamera == null && Camera.main != null)
        {
            thirdPersonCamera = Camera.main.GetComponent<ThirdPersonCamera>();
        }

        // Tự động đảm bảo PlayerInteraction luôn có mặt trên Player
        if (!TryGetComponent<InfiniteLabyrinth.Player.PlayerInteraction>(out _))
        {
            gameObject.AddComponent<InfiniteLabyrinth.Player.PlayerInteraction>();
        }

        nextIdleActionDelay = Random.Range(minIdleActionDelay, maxIdleActionDelay);
    }

    private void OnValidate()
    {
        if (idleActionConfigs == null || idleActionConfigs.Count == 0)
        {
            if (idleActionStateNames != null && idleActionStateNames.Length > 0)
            {
                idleActionConfigs = new List<IdleActionConfig>();
                for (int i = 0; i < idleActionStateNames.Length; i++)
                {
                    idleActionConfigs.Add(new IdleActionConfig
                    {
                        stateName = idleActionStateNames[i],
                        hideWeaponAndFreeHands = true,
                        description = $"Động tác {idleActionStateNames[i]}"
                    });
                }
            }
        }
    }

    private void OnDisable()
    {
        if (health != null) health.SetInvulnerable(false);
    }

    private void Update()
    {
        if (health != null && health.IsDead) return;

        if (temporarySpeedBonusTimer > 0f)
        {
            temporarySpeedBonusTimer -= Time.deltaTime;
            if (temporarySpeedBonusTimer <= 0f)
            {
                temporarySpeedBonusPercent = 0f;
            }
        }

        HandleMovement();
        UpdateAnimation();
    }

    private void HandleMovement()
    {
        if (characterController == null || !characterController.enabled) return;
        // Cho phép di chuyển nếu có bàn phím HOẶC có tín hiệu từ cần ảo di động
        if (Keyboard.current == null && !InfiniteLabyrinth.UI.FloatingJoystick.HasInput) return;

        // Đếm ngược thời gian khựng tiếp đất (nếu có Hard Landing từ tầng 2 hoặc softLandLockDuration > 0)
        if (landingLockTimer > 0f)
        {
            landingLockTimer -= Time.deltaTime;
            if (landingLockTimer <= 0f)
            {
                UnlockMovement();
            }
        }

        bool isPhysGrounded = characterController.isGrounded;
        bool isGrounded = isPhysGrounded;
        // Chỉ coi là tiếp đất thực sự khi: Chạm đất vật lý VÀ không đang trong giai đoạn nhún lấy đà nhảy VÀ không đang bay lên
        bool isTrulyGrounded = isPhysGrounded && !isPreparingJump && verticalVelocity <= 0.1f;
        bool justLanded = !wasGrounded && isTrulyGrounded;
        wasGrounded = isTrulyGrounded;

        if (isTrulyGrounded)
        {
            inAirTimer = 0f;
            isJumping = false;
        }

        if (justLanded && !isRolling && !isPreparingJump)
        {
            if (AudioManager.HasInstance)
            {
                bool isDungeon = GameManager.HasInstance && GameManager.Instance.IsInDungeon;
                AudioManager.Instance.PlayPlayerFootstep(isDungeon, 0.85f);
            }

            // Kiểm tra xem cú tiếp đất này là rơi từ trên cao (tầng 2 xuống) hay chỉ là nhảy thường trên mặt đất
            bool isHardFall = verticalVelocity < -11f || (isJumping && transform.position.y < jumpStartY - 2.5f);
            float recoveryTime = isHardFall ? hardLandLockDuration : softLandLockDuration;

            if (recoveryTime > 0.01f)
            {
                landingLockTimer = recoveryTime;
                LockMovement();
            }
            else
            {
                landingLockTimer = 0f;
                UnlockMovement();
            }
        }

        bool isBlocking = playerCombat != null && playerCombat.IsBlockingOrParrying;

        Vector2 input = Vector2.zero;

        // 1. NHẬN PHÍM WASD HOẶC MOBILE JOYSTICK (Nhận cả khi đang Block để xác định hướng Lăn né chuẩn xác)
        if (canMove || isBlocking)
        {
            if (InfiniteLabyrinth.UI.FloatingJoystick.HasInput)
            {
                input = InfiniteLabyrinth.UI.FloatingJoystick.InputDirection;
            }
            else if (Keyboard.current != null)
            {
                if (Keyboard.current.wKey.isPressed) input.y += 1f;
                if (Keyboard.current.sKey.isPressed) input.y -= 1f;
                if (Keyboard.current.dKey.isPressed) input.x += 1f;
                if (Keyboard.current.aKey.isPressed) input.x -= 1f;
            }
        }
        input = Vector2.ClampMagnitude(input, 1f);

        bool isMoving = input.sqrMagnitude > 0.001f;
        bool isLocked = targetLockSystem != null && targetLockSystem.IsLockedOn;

        // Tính hướng di chuyển theo góc quay của Camera
        Quaternion cameraRotation = thirdPersonCamera != null
            ? thirdPersonCamera.PlanarRotation
            : Quaternion.Euler(0f, transform.eulerAngles.y, 0f);

        Vector3 desiredMoveDirection = cameraRotation * new Vector3(input.x, 0f, input.y);

        // Xử lý đếm giờ và kích hoạt / hủy Idle Actions
        HandleIdleActions(input, isMoving, isLocked, isBlocking);

        // =====================================================================
        // 2. XỬ LÝ PHÍM SHIFT HOẶC NÚT DODGE MOBILE: CHO PHÉP NHẤN KHI CANMOVE HOẶC KHI ĐANG BLOCK
        // =====================================================================
        bool shiftPressed = (Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed) ||
                            InfiniteLabyrinth.UI.MobileActionButton.IsPressed(InfiniteLabyrinth.UI.MobileActionType.Dodge);
        bool shiftDown = (Keyboard.current != null && Keyboard.current.leftShiftKey.wasPressedThisFrame) ||
                         InfiniteLabyrinth.UI.MobileActionButton.WasPressedThisFrame(InfiniteLabyrinth.UI.MobileActionType.Dodge);
        bool shiftUp = (Keyboard.current != null && Keyboard.current.leftShiftKey.wasReleasedThisFrame) ||
                       InfiniteLabyrinth.UI.MobileActionButton.WasReleasedThisFrame(InfiniteLabyrinth.UI.MobileActionType.Dodge);

        // SỬA LỖI TẠI ĐÂY: Cho phép nhận Shift nếu canMove = true HOẶC đang Block!
        if (shiftDown && (canMove || isBlocking) && !isRolling)
        {
            isShiftHeld = true;
            shiftHoldTimer = 0f;
        }

        if (isShiftHeld && shiftPressed)
        {
            shiftHoldTimer += Time.deltaTime;

            // Chỉ chạy nhanh nếu không bị khóa mục tiêu (không ở trong CombatLocomotion), được phép di chuyển tự do (canMove) và có đủ thể lực
            if (!isLocked && shiftHoldTimer >= sprintHoldThreshold && isMoving && canMove)
            {
                if (playerStats == null || playerStats.HasStamina(1f))
                {
                    isSprinting = true;
                }
                else
                {
                    isSprinting = false;
                }
            }
            else if (isLocked)
            {
                isSprinting = false;
            }
        }

        // Tiêu hao Stamina liên tục khi đang chạy nhanh (chỉ khi thực sự chạy nhanh ngoài combat lock-on)
        if (IsRunning && isMoving && canMove)
        {
            if (playerStats != null)
            {
                if (!playerStats.ConsumeStaminaContinuous(playerStats.SprintCostPerSecond * Time.deltaTime))
                {
                    isSprinting = false; // Hết thể lực -> Tự động dừng chạy nhanh về đi bộ
                }
            }
        }

        if (shiftUp)
        {
            if (isShiftHeld && shiftHoldTimer < sprintHoldThreshold)
            {
                if ((canMove || isBlocking || landingLockTimer > 0f) && !isRolling && isGrounded && !isPreparingJump)
                {
                    // Kiểm tra thể lực trước khi cho phép Lăn né
                    if (playerStats != null && !playerStats.ConsumeStamina(playerStats.RollCost))
                    {
                        Debug.Log("<color=yellow>[Roll]</color> Hết thể lực, không thể lăn né!");
                    }
                    else
                    {
                        // NẾU ĐANG BLOCK MÀ LĂN NÉ -> DẬP TẮT NGAY TRẠNG THÁI BLOCK
                        if (isBlocking && playerCombat != null)
                        {
                            playerCombat.ForceResetCombat();
                        }

                        TriggerRoll(desiredMoveDirection);
                    }
                }
            }

            // TRÊN MOBILE: Nếu người chơi đã đè giữ nút Dodge đủ lâu (shiftHoldTimer >= sprintHoldThreshold)
            // để vào trạng thái Chạy Nhanh (Sprint), khi buông ngón tay phải ra thì KHÔNG ngắt chạy ngay!
            // Nhân vật sẽ tiếp tục chạy mượt mà miễn là ngón tay trái vẫn còn đẩy cần Joystick (isMoving == true).
            // Chỉ dừng chạy khi buông Joystick (!isMoving), hết Stamina, hoặc nhấn né lại.
            bool isMobileMode = Application.isMobilePlatform || (InfiniteLabyrinth.UI.MobileControlsManager.Instance != null && InfiniteLabyrinth.UI.MobileControlsManager.Instance.IsMobileActive);
            bool keepSprintingOnMobile = isMobileMode && isSprinting && isMoving && canMove && !isLocked;

            isShiftHeld = false;
            shiftHoldTimer = 0f;

            if (!keepSprintingOnMobile)
            {
                isSprinting = false;
            }
        }

        if (!isMoving || !canMove || isLocked)
        {
            isSprinting = false;
        }

        // =====================================================================
        // 3. THỰC THI LĂN (ROLL) & I-FRAME BẤT TỬ
        // =====================================================================
        if (isRolling)
        {
            if (rollIFrameTimer > 0f)
            {
                rollIFrameTimer -= Time.deltaTime;
                if (rollIFrameTimer <= 0f && health != null)
                {
                    health.SetInvulnerable(false);
                }
            }

            rollTimer -= Time.deltaTime;
            if (rollTimer <= 0f)
            {
                isRolling = false;
                if (health != null) health.SetInvulnerable(false);
            }
            else
            {
                transform.rotation = Quaternion.LookRotation(rollDirection);
                verticalVelocity += gravity * Time.deltaTime;
                Vector3 rollVelocity = rollDirection * rollSpeed;
                rollVelocity.y = isGrounded ? -6f : verticalVelocity;
                characterController.Move(rollVelocity * Time.deltaTime);
                return;
            }
        }

        // =====================================================================
        // 4. DI CHUYỂN BỘ & CHIẾN ĐẤU (CHỈ DI CHUYỂN KHI CANMOVE = TRUE)
        // =====================================================================
        if (isGrounded)
        {
            if (verticalVelocity < 0f && !isPreparingJump) verticalVelocity = -4f;

            if (!isPreparingJump)
            {
                // Nếu canMove = false (đang vung kiếm hoặc đang Block) -> Không cho chân chạy
                Vector3 moveDir = canMove ? desiredMoveDirection : Vector3.zero;

                if (isLocked)
                {
                    Vector3 toTarget = targetLockSystem.CurrentTarget.position - transform.position;
                    toTarget.y = 0f;
                    if (toTarget.sqrMagnitude > 0.001f)
                    {
                        Quaternion lookRot = Quaternion.LookRotation(toTarget);
                        transform.rotation = Quaternion.Slerp(transform.rotation, lookRot, rotationSpeed * Time.deltaTime);
                    }

                    lockedAirVelocity = moveDir * (strafeSpeed * EffectiveSpeedMultiplier);
                }
                else
                {
                    if (moveDir.sqrMagnitude > 0.001f)
                    {
                        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(moveDir), rotationSpeed * Time.deltaTime);
                    }

                    float currentSpeed = (IsRunning ? runSpeed : moveSpeed) * EffectiveSpeedMultiplier;
                    lockedAirVelocity = moveDir * currentSpeed;
                }

                // LỆNH NHẢY (SPACE HOẶC NÚT JUMP MOBILE)
                bool jumpTriggered = (canMove && Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) ||
                                     (canMove && InfiniteLabyrinth.UI.MobileActionButton.WasPressedThisFrame(InfiniteLabyrinth.UI.MobileActionType.Jump));
                if (jumpTriggered)
                {
                    LockMovement();
                    isPreparingJump = true;
                    jumpTimer = jumpDelay;
                    animator.SetTrigger(JumpHash);
                    pendingJumpVelocity = lockedAirVelocity;
                    jumpStartY = transform.position.y;
                    isJumping = true;
                    inAirTimer = 0f;
                }
            }
            else
            {
                lockedAirVelocity = Vector3.zero;
                jumpTimer -= Time.deltaTime;
                if (jumpTimer <= 0f)
                {
                    isPreparingJump = false;
                    UnlockMovement(); // Giải phóng điều khiển khi phóng lên không trung
                    verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
                    lockedAirVelocity = pendingJumpVelocity;
                }
            }
        }
        else
        {
            isPreparingJump = false;
            inAirTimer += Time.deltaTime;
            verticalVelocity += gravity * Time.deltaTime;

            // Cho phép điều chỉnh hướng nhẹ trên không (Air Control) giúp đáp sàn/cầu thang dễ dàng hơn
            if (airControl > 0f && desiredMoveDirection.sqrMagnitude > 0.001f)
            {
                float targetSpeed = (IsRunning ? runSpeed : moveSpeed) * EffectiveSpeedMultiplier;
                Vector3 targetAirVel = desiredMoveDirection * targetSpeed;
                lockedAirVelocity = Vector3.Lerp(lockedAirVelocity, targetAirVel, airControl * 6f * Time.deltaTime);
            }
        }

        Vector3 finalVelocity = lockedAirVelocity;
        if (isGrounded && !isPreparingJump && verticalVelocity <= 0.1f)
        {
            // Lực bám sàn động theo tốc độ di chuyển:
            // Chỉ áp dụng khi ĐANG TIẾP ĐẤT và KHÔNG ĐANG PHÓNG NHẢY LÊN (verticalVelocity <= 0.1f)!
            // Khi di chuyển trên dốc 45 độ, dốc tụt xuống theo phương đứng bằng đúng vận tốc ngang.
            // Lực ép xuống cần nhanh hơn vận tốc ngang một chút (tốc độ * 1.35f, tối thiểu 6f).
            // Với Walk = 4m/s -> ép -6f (nhẹ nhàng, mượt mà).
            // Với Run = 8m/s -> ép -11f (chân luôn dính khít mặt dốc, không bao giờ bị nhảy cóc hay tách rời sàn).
            float curSpeed = (IsRunning ? runSpeed : moveSpeed) * EffectiveSpeedMultiplier;
            float groundStick = Mathf.Max(6f, curSpeed * 1.35f);
            finalVelocity.y = -groundStick;
        }
        else
        {
            finalVelocity.y = verticalVelocity;
        }
        characterController.Move(finalVelocity * Time.deltaTime);
        HandleFootstepAudio(isGrounded, finalVelocity);

        // =====================================================================
        // STEP-DOWN GROUND SNAPPING (Khắc phục triệt để lỗi khựng khi đi xuống bậc thang/thềm)
        // =====================================================================
        // Khi vừa bước qua mép bậc thang/bậc thềm đi xuống:
        // - Frame trước nhân vật đang tiếp đất vững (wasGrounded)
        // - Nhân vật không đang trong giai đoạn lấy đà nhảy (isPreparingJump) và không đang bay lên (isJumping)
        // - Sau cú di chuyển ngang (Move), chân bị lơ lửng ngoài mép bậc thang (!characterController.isGrounded)
        // => Lập tức dò tìm bậc thang bên dưới (tối đa stepOffset + 0.35m) và kéo dính sát chân xuống bậc ngay trong frame này!
        if (wasGrounded && !isPreparingJump && !isJumping && verticalVelocity <= 0.1f && !characterController.isGrounded)
        {
            float maxStepDown = characterController.stepOffset + 0.35f;
            Vector3 rayStart = transform.position + Vector3.up * 0.2f;
            LayerMask snapMask = ~((1 << gameObject.layer) | (1 << 2)); // Bỏ qua Player & Ignore Raycast

            float castRadius = characterController.radius * 0.75f;
            if (Physics.SphereCast(rayStart, castRadius, Vector3.down, out RaycastHit stepHit, maxStepDown + 0.2f, snapMask, QueryTriggerInteraction.Ignore))
            {
                if (Vector3.Angle(stepHit.normal, Vector3.up) <= characterController.slopeLimit)
                {
                    float snapDist = stepHit.distance - 0.2f;
                    if (snapDist > 0.005f)
                    {
                        characterController.Move(Vector3.down * snapDist);
                        wasGrounded = characterController.isGrounded;
                    }
                }
            }
        }
    }

    [Header("=== CẤU HÌNH NHỊP BƯỚC CHÂN (FOOTSTEP CADENCE) ===")]
    [Tooltip("Khoảng thời gian giữa các bước chân khi ĐI BỘ (giây, mặc định: 0.44s). Nếu AudioManager có thiết lập thì sẽ đồng bộ theo AudioManager.")]
    [Range(0.2f, 1.0f)]
    [SerializeField] private float footstepWalkInterval = 0.44f;

    [Tooltip("Khoảng thời gian giữa các bước chân khi CHẠY (giây, mặc định: 0.30s). Nếu AudioManager có thiết lập thì sẽ đồng bộ theo AudioManager.")]
    [Range(0.15f, 0.8f)]
    [SerializeField] private float footstepRunInterval = 0.30f;

    private float footstepTimer = 0f;
    private void HandleFootstepAudio(bool onGround, Vector3 velocity)
    {
        if (!onGround || isRolling) return;
        Vector2 horizontalVel = new Vector2(velocity.x, velocity.z);
        float speed = horizontalVel.magnitude;
        if (speed < 0.6f) return;

        bool isRunning = IsRunning;
        float walkInt = AudioManager.HasInstance ? AudioManager.Instance.PlayerWalkFootstepInterval : footstepWalkInterval;
        float runInt = AudioManager.HasInstance ? AudioManager.Instance.PlayerRunFootstepInterval : footstepRunInterval;
        float interval = isRunning ? runInt : walkInt;

        footstepTimer += Time.deltaTime;
        if (footstepTimer >= interval)
        {
            footstepTimer = 0f;
            if (AudioManager.HasInstance)
            {
                bool isDungeon = GameManager.HasInstance && GameManager.Instance.IsInDungeon;
                AudioManager.Instance.PlayPlayerFootstep(isDungeon, isRunning);
            }
        }
    }

    [Header("=== DEBUG & DIAGNOSTICS ===")]
    [Tooltip("Bật để hiển thị log mọi vật cản va chạm với Player trong Console. Mặc định tắt để tránh spam.")]
    [SerializeField] private bool enableCollisionLogging = false;

    private float lastCollisionLogTime = 0f;
    private GameObject lastHitObject = null;
    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (!enableCollisionLogging) return;
        if (hit.normal.y > 0.7f) return; // Bỏ qua sàn trệt dưới chân và mặt dốc leo được

        // Log mọi chướng ngại vật chặn đường (tường thẳng, tường chéo, mép sàn, lan can...)
        if (Time.time - lastCollisionLogTime > 0.5f || hit.gameObject != lastHitObject)
        {
            lastCollisionLogTime = Time.time;
            lastHitObject = hit.gameObject;
            Debug.LogWarning($"<color=yellow>[Player Obstacle Hit]</color> Object: <b>{hit.gameObject.name}</b> ({hit.collider.GetType().Name}), Normal: ({hit.normal.x:F2}, {hit.normal.y:F2}, {hit.normal.z:F2}), Point: {hit.point}");
        }
    }

    private void TriggerRoll(Vector3 desiredMoveDirection)
    {
        landingLockTimer = 0f;
        isRolling = true;
        rollTimer = rollDuration;
        rollIFrameTimer = rollIFrameDuration;
        if (health != null) health.SetInvulnerable(true);

        if (InfiniteLabyrinth.Inventory.InventoryManager.HasInstance &&
            InfiniteLabyrinth.Inventory.InventoryManager.Instance.HasEnchantment(InfiniteLabyrinth.Inventory.EnchantmentType.SprintWind))
        {
            TriggerTemporarySpeedBoost(20f, 2.5f);
        }

        animator.SetTrigger(RollHash);
        rollDirection = desiredMoveDirection.sqrMagnitude > 0.001f ? desiredMoveDirection.normalized : transform.forward;
    }

    /// <summary>
    /// Dự đoán tiếp đất trước khi capsule va chạm thực tế (Anticipation) để Animator kích hoạt Land đón đầu mượt mà,
    /// triệt tiêu hoàn toàn cảm giác trễ 1-2 frame hay bị đơ dáng Fall trên mặt sàn.
    /// </summary>
    private bool CheckGroundAnticipation()
    {
        // Chỉ dự đoán khi đang rơi với vận tốc đủ lớn (verticalVelocity < -2.5f) và không đang lấy đà nhảy
        if (verticalVelocity >= -2.5f || isPreparingJump) return false;

        // Dự đoán khoảng cách tiếp đất tỷ lệ với tốc độ rơi (0.35m - 0.65m)
        float checkDist = Mathf.Clamp(-verticalVelocity * 0.05f, 0.35f, 0.65f);
        Vector3 origin = transform.position + Vector3.up * 0.2f;
        float radius = characterController != null ? characterController.radius * 0.7f : 0.25f;

        LayerMask mask = groundLayers.value != 0 ? (LayerMask)(groundLayers.value & ~(1 << gameObject.layer)) : (LayerMask)~(1 << gameObject.layer);

        return Physics.SphereCast(origin, radius, Vector3.down, out _, checkDist + 0.2f, mask, QueryTriggerInteraction.Ignore);
    }

    private void UpdateAnimation()
    {
        if (animator == null || !characterController.enabled) return;

        bool isPhysGrounded = characterController.isGrounded;
        bool approachingGround = CheckGroundAnticipation();

        // 1. MẶT ĐẤT ĐỐI VỚI ANIMATOR (IsGrounded):
        // - Khi đang nhún lấy đà nhảy (isPreparingJump) hoặc đang phóng lên không trung (isJumping && verticalVelocity > 0.1f):
        //   BẮT BUỘC gửi false để Animator KHÔNG bị ngắt ngang cú nhảy (không nhảy qua Land ngay khi vừa bấm Space)!
        // - Khi đang rơi xuống và sắp chạm đất (approachingGround) hoặc đã chạm đất (isPhysGrounded):
        //   Gửi true để kích hoạt Land chính xác ngay lúc chân chạm sàn, không bị trễ!
        bool isAnimGrounded = false;
        if (!isPreparingJump && !(isJumping && verticalVelocity > 0.1f))
        {
            isAnimGrounded = isPhysGrounded || approachingGround;
        }
        animator.SetBool(IsGroundedHash, isAnimGrounded);

        // 2. LOGIC KÍCH HOẠT FALL THÔNG MINH:
        // - Nhảy tại chỗ / nhảy ngang trên cùng mặt phẳng: isFalling = false -> Nhảy từ Jump đi thẳng tới Land!
        // - Nhảy từ tầng 2 xuống: rơi sâu hơn điểm xuất phát (> 1.2m) -> isFalling = true -> Kích hoạt Fall loop trên không!
        // - Rơi tự do khỏi mép tầng 2 (không bấm Space): rơi >= 0.18s VÀ verticalVelocity < -2.5f -> isFalling = true!
        // - Khi sắp chạm sàn hoặc đã chạm sàn (isAnimGrounded): dập tắt ngay isFalling = false để Animator đón vào Land!
        bool isFalling = false;
        if (!isAnimGrounded)
        {
            if (isJumping)
            {
                isFalling = (transform.position.y < jumpStartY - 1.2f);
            }
            else
            {
                isFalling = (inAirTimer >= 0.18f && verticalVelocity < -2.5f);
            }
        }
        animator.SetBool(IsFallingHash, isFalling);

        bool isLocked = targetLockSystem != null && targetLockSystem.IsLockedOn;
        animator.SetBool(IsLockedOnHash, isLocked);

        if (isRolling || !isPhysGrounded || isPreparingJump) return;

        Vector2 input = Vector2.zero;
        if (canMove)
        {
            if (InfiniteLabyrinth.UI.FloatingJoystick.HasInput)
            {
                input = InfiniteLabyrinth.UI.FloatingJoystick.InputDirection;
            }
            else if (Keyboard.current != null)
            {
                if (Keyboard.current.wKey.isPressed) input.y += 1f;
                if (Keyboard.current.sKey.isPressed) input.y -= 1f;
                if (Keyboard.current.dKey.isPressed) input.x += 1f;
                if (Keyboard.current.aKey.isPressed) input.x -= 1f;
            }
        }

        float inputMagnitude = Mathf.Clamp01(input.magnitude);
        float targetSpeed = 0f;
        if (inputMagnitude > 0.01f)
        {
            targetSpeed = IsRunning ? 1f : 0.5f;
        }

        if (isLocked)
        {
            animator.SetFloat(StrafeXHash, input.x, speedDampTime, Time.deltaTime);
            animator.SetFloat(StrafeZHash, input.y, speedDampTime, Time.deltaTime);
            animator.SetFloat(SpeedHash, targetSpeed, speedDampTime, Time.deltaTime);
        }
        else
        {

            // Chống hiện tượng dao động damping làm Speed bị trôi về số âm khi đứng yên
            if (targetSpeed == 0f && inputMagnitude < 0.01f)
            {
                float curSpeed = animator.GetFloat(SpeedHash);
                if (curSpeed < 0.05f)
                {
                    animator.SetFloat(SpeedHash, 0f);
                }
                else
                {
                    animator.SetFloat(SpeedHash, 0f, speedDampTime, Time.deltaTime);
                }
            }
            else
            {
                animator.SetFloat(SpeedHash, targetSpeed, speedDampTime, Time.deltaTime);
            }

            animator.SetBool(IsRunningHash, IsRunning && inputMagnitude > 0f);
        }
    }

    public void LockMovement() => canMove = false;
    public void UnlockMovement() => canMove = true;

    // =====================================================================
    // IDLE FLAIR ACTIONS (HÀNH ĐỘNG NGẪU NHIÊN KHI ĐỨNG IDLE LÂU)
    // =====================================================================
    private void HandleIdleActions(Vector2 input, bool isMoving, bool isLocked, bool isBlocking)
    {
        if (!enableIdleActions || animator == null) return;

        bool isAttacking = playerCombat != null && playerCombat.IsAttacking;
        bool isInventoryOpen = InfiniteLabyrinth.UI.InventoryUIController.IsOpen;

        // Cho phép đếm giờ Idle ngay cả khi canMove = false do đang mở Inventory UI
        bool isTrulyIdle = IsGrounded && !isMoving && (canMove || isInventoryOpen) && !isRolling 
                           && !isPreparingJump && !isJumping && !isLocked && !isBlocking && !isAttacking
                           && landingLockTimer <= 0f;

        // Nếu đang trong diễn hoạt Idle Action hoặc đang trong pha thu kiếm chuẩn bị vào Idle
        if (isPlayingIdleAction || isPreparingIdleAction)
        {
            // Kiểm tra xem có bất kỳ input hoặc thay đổi trạng thái nào từ người chơi không
            bool hasMovementInput = isMoving || input.sqrMagnitude > 0.001f;
            bool hasActionStateChange = (!canMove && !isInventoryOpen) || isRolling || isPreparingJump || isJumping || isLocked || isBlocking || isAttacking;

            bool hasKeyInput = false;
            if (!isInventoryOpen && Keyboard.current != null)
            {
                hasKeyInput = Keyboard.current.spaceKey.wasPressedThisFrame ||
                              Keyboard.current.leftShiftKey.wasPressedThisFrame ||
                              Keyboard.current.qKey.wasPressedThisFrame ||
                              Keyboard.current.eKey.wasPressedThisFrame;
            }

            // Chỉ nhận chuột để ngắt Idle Action khi KHÔNG mở Inventory (khi mở Inventory, chuột dùng để click UI và xoay model 3D)
            bool hasMouseInput = false;
            if (!isInventoryOpen && Mouse.current != null)
            {
                hasMouseInput = Mouse.current.leftButton.wasPressedThisFrame ||
                                Mouse.current.rightButton.wasPressedThisFrame ||
                                Mouse.current.middleButton.wasPressedThisFrame;
            }

            if (hasMovementInput || hasActionStateChange || hasKeyInput || hasMouseInput)
            {
                CancelIdleAction();
                return;
            }

            // Nếu đang trong diễn hoạt chính của clip
            if (isPlayingIdleAction)
            {
                // Kiểm tra trạng thái Animator để biết khi nào clip kết thúc
                AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);
                bool backInLocomotion = stateInfo.IsName("Locomotion") && !animator.IsInTransition(0);
                bool animFinished = !animator.IsInTransition(0) && stateInfo.normalizedTime >= 0.98f;

                if (backInLocomotion || animFinished)
                {
                    FinishIdleAction(animFinished && !stateInfo.IsName("Locomotion"));
                }
            }
            return;
        }

        // Khi đứng yên hoàn toàn: đếm thời gian
        if (isTrulyIdle)
        {
            idleTimer += Time.deltaTime;
            if (idleTimer >= nextIdleActionDelay)
            {
                TriggerRandomIdleAction();
            }
        }
        else
        {
            idleTimer = 0f;
        }
    }

    private void TriggerRandomIdleAction()
    {
        idleTimer = 0f;
        nextIdleActionDelay = Random.Range(minIdleActionDelay, maxIdleActionDelay);

        if (idleActionConfigs == null || idleActionConfigs.Count == 0) return;

        // Chọn ngẫu nhiên 1 hành động trong danh sách cấu hình
        int randomIndex = Random.Range(0, idleActionConfigs.Count);
        IdleActionConfig chosenConfig = idleActionConfigs[randomIndex];
        if (chosenConfig == null || string.IsNullOrEmpty(chosenConfig.stateName)) return;

        if (idleTransitionCoroutine != null)
        {
            StopCoroutine(idleTransitionCoroutine);
        }

        idleTransitionCoroutine = StartCoroutine(TransitionIntoIdleActionRoutine(chosenConfig, randomIndex + 1));
    }

    private IEnumerator TransitionIntoIdleActionRoutine(IdleActionConfig config, int actionIndex)
    {
        currentActionFreedHands = config.hideWeaponAndFreeHands;
        string resolvedName = ResolveIdleActionStateName(config.stateName, actionIndex);

        if (currentActionFreedHands)
        {
            isPreparingIdleAction = true;
            isPlayingIdleAction = false;

            // 1. Tắt Layer tay phải mượt mà
            if (playerCombat != null)
            {
                playerCombat.SetIdleActionHandOverride(true, immediate: false);
            }

            // 2. Thu nhỏ kiếm dần về 0
            if (weaponVisualSync != null)
            {
                weaponVisualSync.AnimateWeaponScale(false, weaponShrinkDuration);
            }

            // Chờ quá trình thu nhỏ hoàn tất
            if (weaponShrinkDuration > 0f)
            {
                yield return new WaitForSeconds(weaponShrinkDuration);
            }

            isPreparingIdleAction = false;
        }

        // 3. Kích hoạt Animation Idle
        animator.CrossFadeInFixedTime(resolvedName, 0.20f, 0);
        isPlayingIdleAction = true;
        idleTransitionCoroutine = null;
    }

    private void FinishIdleAction(bool needCrossFadeToLocomotion)
    {
        if (needCrossFadeToLocomotion && animator != null)
        {
            animator.CrossFadeInFixedTime("Locomotion", 0.25f, 0);
        }

        if (idleTransitionCoroutine != null)
        {
            StopCoroutine(idleTransitionCoroutine);
            idleTransitionCoroutine = null;
        }

        // Khôi phục kiếm và Layer tay phải nếu trước đó đã giải phóng
        if (currentActionFreedHands)
        {
            if (playerCombat != null)
            {
                playerCombat.SetIdleActionHandOverride(false, immediate: false);
            }

            if (weaponVisualSync != null)
            {
                weaponVisualSync.AnimateWeaponScale(true, weaponGrowDuration);
            }
        }

        isPlayingIdleAction = false;
        isPreparingIdleAction = false;
        currentActionFreedHands = false;
        idleTimer = 0f;
        nextIdleActionDelay = Random.Range(minIdleActionDelay, maxIdleActionDelay);
    }

    private string ResolveIdleActionStateName(string preferredName, int actionNumber)
    {
        if (animator.HasState(0, Animator.StringToHash(preferredName)))
        {
            return preferredName;
        }

        // Các biến thể đặt tên phổ biến
        string[] candidates = new string[]
        {
            $"Idle Action {actionNumber}",
            $"IdleAction{actionNumber}",
            $"Idle Action{actionNumber}",
            "Idle Action" // fallback cho action 1
        };

        foreach (string candidate in candidates)
        {
            if (animator.HasState(0, Animator.StringToHash(candidate)))
            {
                return candidate;
            }
        }

        return preferredName;
    }

    public void CancelIdleAction()
    {
        if (!isPlayingIdleAction && !isPreparingIdleAction) return;

        if (idleTransitionCoroutine != null)
        {
            StopCoroutine(idleTransitionCoroutine);
            idleTransitionCoroutine = null;
        }

        // KHÔI PHỤC NGAY LẬP TỨC TRONG 1 FRAME (0 Delay phản xạ chiến đấu)
        if (currentActionFreedHands)
        {
            if (playerCombat != null)
            {
                playerCombat.SetIdleActionHandOverride(false, immediate: true);
            }

            if (rHandAdjust != null)
            {
                rHandAdjust.SnapWeight(1f);
            }

            if (weaponVisualSync != null)
            {
                weaponVisualSync.SnapWeaponScale(1f);
            }
        }

        isPlayingIdleAction = false;
        isPreparingIdleAction = false;
        currentActionFreedHands = false;
        idleTimer = 0f;
        nextIdleActionDelay = Random.Range(minIdleActionDelay, maxIdleActionDelay);

        bool isInventoryOpen = InfiniteLabyrinth.UI.InventoryUIController.IsOpen;
        // Chỉ CrossFade về Locomotion nếu không đang bị khóa bởi Jump hay Roll
        if (animator != null && IsGrounded && (canMove || isInventoryOpen) && !isRolling && !isPreparingJump)
        {
            animator.CrossFadeInFixedTime("Locomotion", 0.15f, 0);
        }
    }
}