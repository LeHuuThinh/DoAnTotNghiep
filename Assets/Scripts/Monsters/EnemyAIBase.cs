using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public enum EnemyCombatRole
{
  Melee,  // Quái cận chiến (SkeletonWarrior, SkeletonMinion)
  Ranged  // Quái tầm xa (SkeletonRogue, SkeletonMage)
}

[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(Health))]
public abstract class EnemyAIBase : MonoBehaviour
{
  public enum AIState { Idle, Patrol, Chase, Circling, Attack }

  [Header("Base References")]
  [SerializeField] protected Animator animator;

  [Header("Detection & Stance Ranges")]
  [SerializeField] protected float chaseRange = 10f;          // Tầm phát hiện Player
  [SerializeField] protected float combatStanceRange = 6f;   // Cự ly chuyển sang thủ thế vờn quanh
  [SerializeField] protected float preferredDistance = 3.5f; // Cự ly lý tưởng quái muốn giữ
  [SerializeField] protected float attackRange = 2.0f;       // Cự ly có thể tấn công
  [SerializeField] protected float attackCooldown = 2.2f;    // Thời gian nghỉ giữa các đợt tấn công

  [Header("Movement Speeds")]
  [Tooltip("Tốc độ đi bộ khi đi tuần (m/s)")]
  [SerializeField] protected float walkSpeed = 1.8f;
  [Tooltip("Tốc độ bước ngang vờn quanh (m/s)")]
  [SerializeField] protected float strafeSpeed = 2.0f;
  [Tooltip("Tốc độ chạy đuổi theo hoặc áp sát (m/s)")]
  [SerializeField] protected float runSpeed = 4.2f;
  [Tooltip("Tốc độ xoay mặt theo Player")]
  [SerializeField] protected float rotationSpeed = 9f;

  [Header("Circling Behavior & Spacing")]
  [SerializeField] protected float circleDuration = 3f;       // Thời gian vờn quanh trước khi xin vé tấn công
  [SerializeField] protected float directionChangeInterval = 2.5f; // Thời gian đổi hướng bước ngang
  [SerializeField] protected float distanceVariance = 0.8f;   // Độ lệch khoảng cách vờn ngẫu nhiên
  [SerializeField] protected float crowdRepulsionRadius = 2.4f; // Bán kính né quái đồng minh
  [SerializeField] protected float crowdRepulsionForce = 1.5f;  // Lực đẩy dạt sang hai bên

  [Header("Patrol Settings")]
  [SerializeField] protected float patrolRadius = 8f;
  [SerializeField] protected float patrolWaitTime = 3f;

  [Header("Animation Tuning")]
  [Tooltip("Tốc độ animation đòn đánh (kết hợp với Multiplier 'AttackSpeedMultiplier' trong Animator)")]
  [SerializeField] protected float attackAnimationSpeed = 1.0f;

  [Header("Progression / Reward")]
  [Tooltip("Lượng EXP thưởng cho Player khi quái vật bị tiêu diệt")]
  [SerializeField] protected int expReward = 25;

  public int ExpReward => expReward;

  [Header("Defense Settings")]
  [Tooltip("Chỉ số Giáp/Phòng thủ cơ bản của quái (giảm sát thương nhận vào theo công thức % chuẩn ARPG: Damage * 100 / (100 + Def))")]
  [SerializeField] protected float enemyDefense = 10f;

  [Header("=== ÂM THANH BƯỚC CHÂN (FOOTSTEP AUDIO) ===")]
  [Tooltip("Bật/tắt phát âm thanh bước chân khi quái di chuyển")]
  [SerializeField] protected bool enableFootstepAudio = true;
  [Tooltip("Tùy chỉnh khoảng thời gian bước chân khi đi bộ / vờn (giây, nếu <= 0 sẽ lấy từ AudioManager)")]
  [SerializeField] protected float customWalkFootstepInterval = 0f;
  [Tooltip("Tùy chỉnh khoảng thời gian bước chân khi chạy truy đuổi (giây, nếu <= 0 sẽ lấy từ AudioManager)")]
  [SerializeField] protected float customRunFootstepInterval = 0f;

  protected float footstepTimer = 0f;

  public float EnemyDefense => enemyDefense;

  [Header("Elite / Floor Scaling")]
  [SerializeField] protected bool isElite = false;
  public bool IsElite => isElite;
  protected bool hasScaledForFloor = false;

  // Runtime State
  protected NavMeshAgent agent;
  protected Health health;
  protected Transform playerTransform;
  protected Vector3 spawnPoint;
  protected bool hasInitializedOnNavMesh = false;

  protected AIState currentState = AIState.Idle;
  protected bool hasAttackToken = false;
  protected float lastAttackTime = -99f;
  protected float circleTimer = 0f;
  protected int strafeDirection = 1;
  protected float directionTimer = 0f;
  protected float patrolTimer = 0f;
  protected float individualPreferredDistance;
  protected float distanceReshuffleTimer = 0f;
  protected float attackStateTimer = 0f;
  protected float defaultStoppingDistance = 0.2f;

  // Animator Hashes
  protected static readonly int SpeedHash = Animator.StringToHash("Speed");
  protected static readonly int InCombatHash = Animator.StringToHash("InCombat");
  protected static readonly int StrafeXHash = Animator.StringToHash("StrafeX");
  protected static readonly int StrafeZHash = Animator.StringToHash("StrafeZ");
  protected static readonly int AttackTriggerHash = Animator.StringToHash("Attack");
  protected static readonly int AttackTypeHash = Animator.StringToHash("AttackType");
  protected static readonly int AttackSpeedMultiplierHash = Animator.StringToHash("AttackSpeedMultiplier");
  protected bool hasAttackSpeedMultiplierParam = false;

  // Optimization & Hibernation State
  protected bool isSleeping = false;
  protected bool wasAggro = false;

  public bool IsAggro => health != null && !health.IsDead && (currentState == AIState.Chase || currentState == AIState.Circling || currentState == AIState.Attack);

  protected void CheckAndReportAggro()
  {
    bool currentAggro = IsAggro;
    if (currentAggro != wasAggro)
    {
      wasAggro = currentAggro;
      if (AudioManager.HasInstance)
      {
        AudioManager.Instance.ReportEnemyAggro(this, wasAggro);
      }
    }
  }
  public bool IsSleeping => isSleeping;
  protected Renderer[] cachedRenderers;
  protected ParticleSystem[] cachedParticles;
  protected Light[] cachedLights;
  protected InfiniteLabyrinth.UI.EnemyHealthBarUI cachedHealthBarUI;

  // Public Properties
  public abstract EnemyCombatRole CombatRole { get; }
  public abstract bool IsAttacking { get; }
  public AIState CurrentState => currentState;

  protected virtual void Awake()
  {
    agent = GetComponent<NavMeshAgent>();
    if (agent != null) defaultStoppingDistance = agent.stoppingDistance;
    health = GetComponent<Health>();
    if (animator == null) animator = GetComponentInChildren<Animator>();

    if (health != null && health.BaseDefense <= 0f && enemyDefense > 0f)
    {
      health.SetBaseDefense(enemyDefense);
    }

    // Cache components phục vụ tối ưu hóa LOD / Hibernation
    cachedRenderers = GetComponentsInChildren<Renderer>(true);
    cachedParticles = GetComponentsInChildren<ParticleSystem>(true);
    cachedLights = GetComponentsInChildren<Light>(true);
    cachedHealthBarUI = GetComponentInChildren<InfiniteLabyrinth.UI.EnemyHealthBarUI>(true);

    if (animator != null)
    {
      // Tối ưu hóa ma trận xương khi ngoài camera (tiết kiệm 75% GPU/CPU rigging)
      animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;

      foreach (var param in animator.parameters)
      {
        if (param.nameHash == AttackSpeedMultiplierHash)
        {
          hasAttackSpeedMultiplierParam = true;
          break;
        }
      }
    }
  }

  protected virtual void Start()
  {
    if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 2.0f, NavMesh.AllAreas))
    {
      transform.position = hit.position;
      agent.Warp(hit.position);
    }

    spawnPoint = transform.position;

    if (playerTransform == null)
    {
      GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
      if (playerObj != null)
      {
        playerTransform = playerObj.transform;
      }
      else
      {
        var pc = Object.FindFirstObjectByType<PlayerController>();
        if (pc != null) playerTransform = pc.transform;
      }
    }

    strafeDirection = Random.value > 0.5f ? 1 : -1;
    individualPreferredDistance = preferredDistance + Random.Range(-distanceVariance, distanceVariance);

    if (DungeonEnemyOptimizer.Instance != null)
    {
      DungeonEnemyOptimizer.Instance.RegisterEnemy(this);
    }

    if (cachedHealthBarUI == null)
    {
      EnsureHealthBar();
    }

    // Tự động scale độ khó, máu, sát thương và EXP theo độ sâu Tầng hầm ngục
    if (!hasScaledForFloor)
    {
      hasScaledForFloor = true;
      int currentFloor = GameManager.HasInstance ? GameManager.Instance.CurrentFloor : 1;
      InfiniteLabyrinth.Progression.DungeonDifficultyScaler.ApplyMonsterScaling(this, currentFloor);
    }
  }

  /// <summary>
  /// Áp dụng các chỉ số đã được nhân theo độ sâu tầng hầm ngục và thuộc tính Elite (không scale Poise theo tầng)
  /// </summary>
  public virtual void ApplyScaledStats(float hpMultiplier, float damageMultiplier, float defenseBonus, int expBonus, bool elite, float attackSpeedMultiplier = 1f, float cooldownMultiplier = 1f)
  {
    isElite = elite;

    if (health != null)
    {
      float newMaxHp = Mathf.Round(health.BaseMaxHealth * hpMultiplier);
      health.SetCustomHealth(newMaxHp);
      health.SetBaseDefense(health.BaseDefense + defenseBonus);
    }

    expReward += expBonus;
    enemyDefense += defenseBonus;

    if (attackSpeedMultiplier > 0f && !Mathf.Approximately(attackSpeedMultiplier, 1f))
    {
      attackAnimationSpeed *= attackSpeedMultiplier;
    }

    if (cooldownMultiplier > 0f && !Mathf.Approximately(cooldownMultiplier, 1f))
    {
      attackCooldown = Mathf.Max(0.8f, attackCooldown * cooldownMultiplier);
    }

    if (isElite)
    {
      SetupEliteVisuals();
    }
  }

  /// <summary>
  /// Thiết lập ngoại hình và hiệu ứng cho Quái Tinh Nhuệ (Elite):
  /// - Phóng to kích thước 1.3x
  /// - Đồng bộ NavMeshAgent (radius, height) và tầm đánh AI chống kẹt/hụt đòn
  /// - Tăng độ lì đòn Poise x1.5 (Super Armor dày hơn)
  /// - Hỗ trợ dùng riêng prefab EnemyHealthBar_Elite nếu có, hoặc bật viền hoàng kim
  /// - Kích hoạt hào quang vàng sáng bám theo thân
  /// - Kích hoạt bonus rơi đồ Vàng x2 trên LootDropper
  /// </summary>
  protected virtual void SetupEliteVisuals()
  {
    float scale = InfiniteLabyrinth.Progression.DungeonDifficultyScaler.EliteScaleMultiplier;
    transform.localScale *= scale;

    // 1. Đồng bộ NavMeshAgent theo kích thước 1.3x để không kẹt cửa và không lún tường
    if (agent != null)
    {
      agent.radius *= (1f + (scale - 1f) * 0.75f);
      agent.height *= scale;
    }

    // 2. Đồng bộ tầm đánh và cự ly AI theo sải vũ khí dài hơn
    attackRange *= (1f + (scale - 1f) * 0.85f);
    preferredDistance *= (1f + (scale - 1f) * 0.7f);
    combatStanceRange *= (1f + (scale - 1f) * 0.7f);

    // 3. Tăng thanh Poise giúp quái Elite lì đòn hơn
    var feedback = GetComponent<EnemyFeedback>();
    if (feedback != null)
    {
      feedback.ScalePoise(1.5f);
    }

    // 4. Thiết lập thanh máu Elite (ưu tiên dùng EnemyHealthBar_Elite nếu có)
    EnsureEliteHealthBar();

    // 5. Thưởng Loot Vàng x2 cho Elite
    var dropper = GetComponent<InfiniteLabyrinth.Inventory.LootDropper>();
    if (dropper != null)
    {
      dropper.SetEliteDrop(true);
    }

    // 6. Sinh Point Light hào quang vàng ấm quanh thân
    GameObject auraObj = new GameObject("EliteAuraLight");
    auraObj.transform.SetParent(transform, false);
    auraObj.transform.localPosition = new Vector3(0f, 0.8f * scale, 0f);
    Light auraLight = auraObj.AddComponent<Light>();
    auraLight.type = LightType.Point;
    auraLight.color = new Color(1.0f, 0.78f, 0.25f);
    auraLight.range = 3.8f;
    auraLight.intensity = 1.8f;
    auraLight.shadows = LightShadows.None;
  }

  /// <summary>
  /// Tự động nạp Prefab thanh máu riêng EnemyHealthBar_Elite nếu người dùng tạo trong Resources
  /// </summary>
  protected virtual void EnsureEliteHealthBar()
  {
    GameObject elitePrefab = Resources.Load<GameObject>("EnemyHealthBar_Elite");
    if (elitePrefab != null)
    {
      if (cachedHealthBarUI != null)
      {
        Destroy(cachedHealthBarUI.gameObject);
        cachedHealthBarUI = null;
      }

      GameObject barObj = Instantiate(elitePrefab, transform);
      barObj.name = "EnemyHealthBar_Elite";
      float offset = 2.15f;
      if (gameObject.name.Contains("Minion")) offset = 1.95f;
      else if (gameObject.name.Contains("Mage")) offset = 2.25f;

      RectTransform rt = barObj.GetComponent<RectTransform>();
      if (rt != null)
      {
        rt.localPosition = new Vector3(0f, offset, 0f);
        rt.localRotation = Quaternion.identity;
      }
      cachedHealthBarUI = barObj.GetComponent<InfiniteLabyrinth.UI.EnemyHealthBarUI>();
      if (cachedHealthBarUI != null)
      {
        cachedHealthBarUI.SetElite(true);
      }
      return;
    }

    // Nếu chưa tạo prefab riêng thì tái sử dụng thanh máu hiện tại và bật viền vàng kim
    if (cachedHealthBarUI != null)
    {
      cachedHealthBarUI.SetElite(true);
    }
  }

  protected virtual void OnEnable()
  {
    if (health != null)
    {
      health.onTakeDamage.AddListener(OnTakeDamageAggro);
      health.onDeath.AddListener(OnDeath);
    }
    if (AttackTokenDirector.Instance != null)
    {
      AttackTokenDirector.Instance.RegisterEnemy(this);
    }
  }

  protected virtual void OnDisable()
  {
    if (wasAggro)
    {
      wasAggro = false;
      if (AudioManager.HasInstance)
      {
        AudioManager.Instance.ReportEnemyAggro(this, false);
      }
    }

    if (health != null)
    {
      health.onTakeDamage.RemoveListener(OnTakeDamageAggro);
      health.onDeath.RemoveListener(OnDeath);
    }
    ReleaseToken();
    if (AttackTokenDirector.HasInstance)
    {
      AttackTokenDirector.Instance.UnregisterEnemy(this);
    }
    if (DungeonEnemyOptimizer.Instance != null)
    {
      DungeonEnemyOptimizer.Instance.UnregisterEnemy(this);
    }
  }

  protected virtual void OnDeath()
  {
    if (wasAggro)
    {
      wasAggro = false;
      if (AudioManager.HasInstance)
      {
        AudioManager.Instance.ReportEnemyAggro(this, false);
      }
    }

    if (isSleeping)
    {
      SetHibernation(false);
    }
    ReleaseToken();
    if (AttackTokenDirector.HasInstance)
    {
      AttackTokenDirector.Instance.UnregisterEnemy(this);
    }
    if (DungeonEnemyOptimizer.Instance != null)
    {
      DungeonEnemyOptimizer.Instance.UnregisterEnemy(this);
    }
    if (agent != null)
    {
      if (agent.isOnNavMesh)
      {
        agent.isStopped = true;
        agent.velocity = Vector3.zero;
      }
      agent.enabled = false;
    }

    // Thưởng EXP cho Player khi quái vật bị tiêu diệt
    if (expReward > 0 && InfiniteLabyrinth.Progression.PlayerProgression.HasInstance)
    {
      InfiniteLabyrinth.Progression.PlayerProgression.Instance.GainExp(expReward);
    }

    // Báo cáo tiêu diệt quái cho hệ thống Nhiệm vụ (QuestManager)
    if (InfiniteLabyrinth.Quest.QuestManager.HasInstance)
    {
      InfiniteLabyrinth.Quest.QuestManager.Instance.ReportEnemyKilled(GetQuestEnemyType(), isElite, false);
    }
  }

  /// <summary>
  /// Xác định phân loại quái vật phục vụ theo dõi nhiệm vụ (KillEnemy).
  /// </summary>
  protected virtual InfiniteLabyrinth.Quest.QuestEnemyType GetQuestEnemyType()
  {
    if (this is SkeletonMageAI) return InfiniteLabyrinth.Quest.QuestEnemyType.SkeletonMage;
    if (this is SkeletonRogueAI) return InfiniteLabyrinth.Quest.QuestEnemyType.SkeletonRogue;
    if (gameObject.name.IndexOf("Minion", System.StringComparison.OrdinalIgnoreCase) >= 0)
    {
      return InfiniteLabyrinth.Quest.QuestEnemyType.SkeletonMinion;
    }
    return InfiniteLabyrinth.Quest.QuestEnemyType.SkeletonWarrior;
  }

  protected virtual void Update()
  {
    if (isSleeping) return; // Ngủ đông khi ở xa người chơi: 0% CPU!

    if (agent == null || !agent.isOnNavMesh) return;

    if (!hasInitializedOnNavMesh)
    {
      spawnPoint = transform.position;
      hasInitializedOnNavMesh = true;
    }

    if (health.IsDead || playerTransform == null)
    {
      InterruptAttack();
      agent.isStopped = true;
      return;
    }

    if (IsAttacking)
    {
      attackStateTimer += Time.deltaTime;

      // Failsafe 1: Nếu Animator đã chuyển về Locomotion hoặc CombatLocomotion
      if (attackStateTimer > 0.25f && animator != null)
      {
        AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);
        if (!animator.IsInTransition(0) &&
           (stateInfo.IsName("Locomotion") || stateInfo.IsName("CombatLocomotion") || stateInfo.IsName("Idle")))
        {
          OnEnemyAttackEnd();
          attackStateTimer = 0f;
          return;
        }
      }

      // Failsafe 2: Timeout tối đa cho đòn đánh (tránh animation event bị lỡ hoặc bị cắt bỏ)
      if (attackStateTimer >= 2.5f)
      {
        OnEnemyAttackEnd();
        attackStateTimer = 0f;
        return;
      }

      agent.isStopped = true;
      RotateTowards(playerTransform.position);
      UpdateAnimator();
      return;
    }
    else
    {
      attackStateTimer = 0f;
    }

    float distanceToPlayer = Vector3.Distance(transform.position, playerTransform.position);

    // Phân phối trạng thái cơ bản
    DetermineState(distanceToPlayer);
    CheckAndReportAggro();

    // Khi đang vờn quanh / giữ cự ly / phản ứng tầm gần cần stoppingDistance nhỏ để không bị phanh chết ở bước di chuyển ngắn
    agent.stoppingDistance = (currentState == AIState.Circling) ? 0.1f : defaultStoppingDistance;

    // Thực thi hành vi
    switch (currentState)
    {
      case AIState.Idle:
      case AIState.Patrol:
        agent.updateRotation = true;
        HandlePatrol();
        break;

      case AIState.Chase:
        agent.updateRotation = true;
        HandleChase();
        break;

      case AIState.Circling:
        agent.updateRotation = false;
        HandleCirclingState(distanceToPlayer);
        break;

      case AIState.Attack:
        agent.updateRotation = false;
        HandleAttackState(distanceToPlayer);
        break;
    }

    UpdateAnimator();
    HandleFootstepAudio();
  }

  protected virtual void DetermineState(float distanceToPlayer)
  {
    if (hasAttackToken && distanceToPlayer <= attackRange)
    {
      currentState = AIState.Attack;
    }
    else if (distanceToPlayer <= combatStanceRange)
    {
      currentState = AIState.Circling;
    }
    else if (distanceToPlayer <= chaseRange)
    {
      currentState = AIState.Chase;
    }
    else
    {
      currentState = AIState.Patrol;
    }
  }

  protected virtual void HandlePatrol()
  {
    agent.isStopped = false;
    agent.speed = walkSpeed;
    patrolTimer += Time.deltaTime;

    if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.2f)
    {
      if (patrolTimer >= patrolWaitTime)
      {
        Vector3 newPatrolPoint = GetRandomNavMeshLocation(spawnPoint, patrolRadius);
        agent.SetDestination(newPatrolPoint);
        patrolTimer = 0f;
      }
    }
  }

  protected virtual void HandleChase()
  {
    agent.isStopped = false;
    agent.speed = runSpeed;
    agent.SetDestination(playerTransform.position);
  }

  protected abstract void HandleCirclingState(float distanceToPlayer);
  protected abstract void HandleAttackState(float distanceToPlayer);
  protected abstract void ExecuteAttack();
  public abstract void InterruptAttack();

  public virtual void RevokeAttackToken()
  {
    hasAttackToken = false;
  }

  protected virtual void ReleaseToken()
  {
    if (hasAttackToken)
    {
      hasAttackToken = false;
      if (AttackTokenDirector.HasInstance)
      {
        AttackTokenDirector.Instance.ReleaseAttackToken(this);
      }
    }
  }

  /// <summary>
  /// Tích lũy thời gian vờn quanh và xin Attack Token ngay khi hết cooldown.
  /// Chạy liên tục trong Circling để không bị các hành vi phản ứng tầm gần hoặc thả diều chặn mất lượt đánh.
  /// </summary>
  protected void UpdateCirclingTokenTimer()
  {
    if (hasAttackToken) return;

    circleTimer += Time.deltaTime;

    float requiredCircleTime = (lastAttackTime >= 0f)
      ? Mathf.Min(circleDuration, Mathf.Max(0.8f, attackCooldown - 1.2f))
      : circleDuration;

    if (circleTimer >= requiredCircleTime && Time.time >= lastAttackTime + attackCooldown)
    {
      if (AttackTokenDirector.Instance != null && AttackTokenDirector.Instance.RequestAttackToken(this))
      {
        hasAttackToken = true;
      }
    }
  }

  protected void RotateTowards(Vector3 targetPosition)
  {
    Vector3 direction = (targetPosition - transform.position);
    direction.y = 0f;

    if (direction.sqrMagnitude > 0.001f)
    {
      Quaternion targetRotation = Quaternion.LookRotation(direction);
      transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
    }
  }

  protected Vector3 CalculateSeparationOffset(Vector3 directionToMonster, ref Vector3 tangentDirection)
  {
    Vector3 separationOffset = Vector3.zero;
    if (AttackTokenDirector.Instance != null)
    {
      var allEnemies = AttackTokenDirector.Instance.RegisteredEnemies;
      for (int i = 0; i < allEnemies.Count; i++)
      {
        EnemyAIBase other = allEnemies[i];
        if (other == null || other == this || !other.gameObject.activeInHierarchy) continue;

        Vector3 toOther = other.transform.position - transform.position;
        toOther.y = 0f;
        float dist = toOther.magnitude;

        if (dist < crowdRepulsionRadius && dist > 0.01f)
        {
          float pushStrength = (1f - (dist / crowdRepulsionRadius)) * crowdRepulsionForce;
          separationOffset += (-toOther.normalized) * pushStrength;

          float alignment = Vector3.Dot(tangentDirection, toOther.normalized);
          if (alignment > 0.35f)
          {
            strafeDirection = -strafeDirection;
            directionChangeInterval = Random.Range(2.5f, 4.5f);
            directionTimer = 0f;
            tangentDirection = Vector3.Cross(Vector3.up, directionToMonster) * strafeDirection;
          }
        }
      }
    }
    return separationOffset;
  }

  protected Vector3 GetRandomNavMeshLocation(Vector3 center, float radius)
  {
    Vector3 randomDirection = Random.insideUnitSphere * radius;
    randomDirection += center;

    if (NavMesh.SamplePosition(randomDirection, out NavMeshHit hit, radius, NavMesh.AllAreas))
    {
      return hit.position;
    }
    return center;
  }

  /// <summary>
  /// Bật/Tắt chế độ ngủ đông khi ở xa người chơi để giải phóng tối đa tài nguyên CPU/GPU.
  /// Ngủ đông bao gồm:
  /// 1. Tắt Update() AI và dừng NavMeshAgent (0% CPU Logic & Vật lý).
  /// 2. Tắt Animator (dừng 100% chi phí tính toán chuyển động xương, State Machine).
  /// 3. Tắt Renderers (loại bỏ 100% SkinnedMeshRenderer, Draw Calls và Shadow Caster Passes).
  /// 4. Tắt Particle Systems và Point Lights (nếu có).
  /// </summary>
  public virtual void SetHibernation(bool sleep)
  {
    if (isSleeping == sleep) return;

    // Failsafe: Nếu đang trong chuỗi ra đòn hoặc đang giữ Token tấn công, hoãn ngủ đông
    if (sleep && (currentState == AIState.Attack || hasAttackToken || IsAttacking)) return;

    isSleeping = sleep;

    if (isSleeping && wasAggro)
    {
      wasAggro = false;
      if (AudioManager.HasInstance)
      {
        AudioManager.Instance.ReportEnemyAggro(this, false);
      }
    }

    if (isSleeping)
    {
      // 1. Dừng NavMeshAgent và tắt né tránh va chạm (0% CPU NavMesh)
      if (agent != null && agent.isOnNavMesh)
      {
        agent.isStopped = true;
        agent.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;
      }

      // 2. Tắt hoàn toàn Animator (dừng 100% tính toán chuyển động xương)
      if (animator != null)
      {
        animator.enabled = false;
      }

      // 3. Tắt Renderers (loại bỏ 100% Draw Calls và Shadow Passes)
      if (cachedRenderers != null)
      {
        for (int i = 0; i < cachedRenderers.Length; i++)
        {
          if (cachedRenderers[i] != null) cachedRenderers[i].enabled = false;
        }
      }

      // 4. Dừng các hiệu ứng Particle nếu có
      if (cachedParticles != null)
      {
        for (int i = 0; i < cachedParticles.Length; i++)
        {
          if (cachedParticles[i] != null) cachedParticles[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
      }

      // 5. Tắt nguồn sáng nếu có
      if (cachedLights != null)
      {
        for (int i = 0; i < cachedLights.Length; i++)
        {
          if (cachedLights[i] != null) cachedLights[i].enabled = false;
        }
      }

      // 6. Tắt thanh máu khi quái ngủ đông
      if (cachedHealthBarUI != null)
      {
        cachedHealthBarUI.gameObject.SetActive(false);
      }
    }
    else
    {
      // 1. Phục hồi NavMeshAgent
      if (agent != null && agent.isOnNavMesh)
      {
        agent.isStopped = false;
        agent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;
      }

      // 2. Bật lại Animator
      if (animator != null)
      {
        animator.enabled = true;
        animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
      }

      // 3. Bật lại Renderers
      if (cachedRenderers != null)
      {
        for (int i = 0; i < cachedRenderers.Length; i++)
        {
          if (cachedRenderers[i] != null) cachedRenderers[i].enabled = true;
        }
      }

      // 4. Phát lại hiệu ứng Particle
      if (cachedParticles != null)
      {
        for (int i = 0; i < cachedParticles.Length; i++)
        {
          if (cachedParticles[i] != null) cachedParticles[i].Play();
        }
      }

      // 5. Bật lại nguồn sáng
      if (cachedLights != null)
      {
        for (int i = 0; i < cachedLights.Length; i++)
        {
          if (cachedLights[i] != null) cachedLights[i].enabled = true;
        }
      }

      // 6. Bật lại thanh máu khi thức tỉnh
      if (cachedHealthBarUI != null)
      {
        cachedHealthBarUI.gameObject.SetActive(true);
      }
    }
  }

  protected virtual void OnTakeDamageAggro(Vector3 hitPoint, Vector3 hitDirection, float knockback)
  {
    // Bị người chơi tấn công (kể cả từ xa bằng cung/phép) -> Lập tức thức tỉnh!
    if (isSleeping)
    {
      SetHibernation(false);
    }

    if (knockback > 0f)
    {
      InterruptAttack();
    }

    if (!health.IsDead && playerTransform != null)
    {
      currentState = AIState.Circling;
      CheckAndReportAggro();
    }
  }

  protected virtual void UpdateAnimator()
  {
    if (animator == null) return;

    bool inCombat = (currentState == AIState.Circling || currentState == AIState.Attack);
    animator.SetBool(InCombatHash, inCombat);

    if (inCombat)
    {
      Vector3 worldVelocity = agent.velocity;
      Vector3 localVelocity = transform.InverseTransformDirection(worldVelocity);

      float targetStrafeX = Mathf.Clamp(localVelocity.x / strafeSpeed, -1f, 1f);
      float targetStrafeZ = Mathf.Clamp(localVelocity.z / strafeSpeed, -1f, 1f);

      float currentX = animator.GetFloat(StrafeXHash);
      float currentZ = animator.GetFloat(StrafeZHash);

      animator.SetFloat(StrafeXHash, Mathf.Lerp(currentX, targetStrafeX, Time.deltaTime * 10f));
      animator.SetFloat(StrafeZHash, Mathf.Lerp(currentZ, targetStrafeZ, Time.deltaTime * 10f));
      animator.SetFloat(SpeedHash, 0f);
    }
    else
    {
      float targetSpeed = agent.velocity.magnitude;
      float currentSpeed = animator.GetFloat(SpeedHash);
      animator.SetFloat(SpeedHash, Mathf.Lerp(currentSpeed, targetSpeed, Time.deltaTime * 8f));
      animator.SetFloat(StrafeXHash, 0f);
      animator.SetFloat(StrafeZHash, 0f);
    }
  }

  /// <summary>
  /// Xử lý phát âm thanh bước chân 3D của quái vật trên sàn đá hầm ngục theo nhịp độ di chuyển
  /// </summary>
  protected virtual void HandleFootstepAudio()
  {
    if (!enableFootstepAudio || agent == null || !agent.isOnNavMesh || health.IsDead || IsAttacking)
    {
      footstepTimer = 0f;
      return;
    }

    Vector3 vel = agent.velocity;
    float speed = new Vector2(vel.x, vel.z).magnitude;
    if (speed < 0.25f)
    {
      footstepTimer = 0f;
      return;
    }

    float walkInt = (customWalkFootstepInterval > 0f) ? customWalkFootstepInterval :
      (AudioManager.HasInstance ? AudioManager.Instance.MonsterWalkFootstepInterval : 0.65f);
    float runInt = (customRunFootstepInterval > 0f) ? customRunFootstepInterval :
      (AudioManager.HasInstance ? AudioManager.Instance.MonsterRunFootstepInterval : 0.42f);

    float speedFraction = Mathf.InverseLerp(walkSpeed * 0.5f, runSpeed, speed);
    float interval = Mathf.Lerp(walkInt, runInt, speedFraction);

    footstepTimer += Time.deltaTime;
    if (footstepTimer >= interval)
    {
      footstepTimer = 0f;
      if (AudioManager.HasInstance)
      {
        float volMultiplier = Mathf.Lerp(0.7f, 1.0f, speedFraction);
        AudioManager.Instance.PlayMonsterFootstep(transform.position, volMultiplier);
      }
    }
  }

  // Animation Event Virtual Hooks (Overridden by specific subclasses)
  public virtual void EnableEnemyAttackHitbox() {}
  public virtual void DisableEnemyAttackHitbox() {}
  public virtual void ShootProjectileEvent() {}
  public virtual void OnEnemyAttackEnd() {}
  public virtual void EnableStaffAura() {}
  public virtual void DisableStaffAura() {}
  public virtual void SpawnMageSpellEvent() {}

  /// <summary>
  /// Tự động đảm bảo quái vật luôn có thanh máu World Space trên đầu (Runtime Fallback)
  /// </summary>
  protected virtual void EnsureHealthBar()
  {
    cachedHealthBarUI = GetComponentInChildren<InfiniteLabyrinth.UI.EnemyHealthBarUI>(true);
    if (cachedHealthBarUI != null) return;

    GameObject prefab = Resources.Load<GameObject>("EnemyHealthBar");
    if (prefab != null)
    {
      GameObject barObj = Instantiate(prefab, transform);
      barObj.name = "EnemyHealthBar";
      float offset = 2.15f;
      if (gameObject.name.Contains("Minion")) offset = 1.95f;
      else if (gameObject.name.Contains("Mage")) offset = 2.25f;

      var rt = barObj.GetComponent<RectTransform>();
      if (rt != null)
      {
        rt.localPosition = new Vector3(0f, offset, 0f);
        rt.localRotation = Quaternion.identity;
      }
      cachedHealthBarUI = barObj.GetComponent<InfiniteLabyrinth.UI.EnemyHealthBarUI>();
    }
  }
}
