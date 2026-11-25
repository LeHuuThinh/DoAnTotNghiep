using System.Collections;
using UnityEngine;
using InfiniteLabyrinth.Interaction;

/// <summary>
/// Điều khiển Training Dummy tại sân tập LandScene:
/// - Đứng yên tại chỗ, nhận sát thương kích hoạt flash trắng, Hit VFX/SFX và hoạt ảnh giật lùi (pushed).
/// - Khi cạn máu (100,000 HP) sẽ ngã xuống (died) rồi tự hồi sinh đầy máu để tiếp tục test.
/// - Triển khai IInteractable để người chơi bấm F bật/tắt chế độ ra đòn mỗi 5s (xoay xương DEF-hands) test Parry.
/// - Triển khai IParryInterruptible để bị ngắt chiêu và tắt WeaponHitbox tức thì khi Player Parry thành công.
/// </summary>
[RequireComponent(typeof(Health))]
public class TrainingDummyController : MonoBehaviour, IInteractable, IParryInterruptible
{
  [Header("=== REFERENCES ===")]
  [SerializeField] private Animator animator;
  [SerializeField] private Collider dummyCollider;
  [Tooltip("Xương xoay thân & 2 tay để ra đòn (tự tìm 'DEF-hands' nếu để trống)")]
  [SerializeField] private Transform upperBodyBone;
  [Tooltip("WeaponHitbox gắn trên thanh kiếm gỗ của Dummy")]
  [SerializeField] private WeaponHitbox weaponHitbox;
  [Tooltip("Để trống sẽ tự tìm toàn bộ MeshRenderer / SkinnedMeshRenderer con")]
  [SerializeField] private Renderer[] bodyRenderers;

  [Header("=== INTERACT SETTINGS (TEST PARRY) ===")]
  [SerializeField] private string targetName = "Training Dummy";
  [SerializeField] private string enableAttackPrompt = "Enable Parry Practice";
  [SerializeField] private string disableAttackPrompt = "Disable Parry Practice";
  [SerializeField] private float interactionRadius = 3.0f;
  [SerializeField] private bool isAttackModeEnabled = false;

  [Header("=== PARRY ATTACK SETTINGS ===")]
  [Tooltip("Chu kỳ giữa các đòn đánh khi bật chế độ test Parry (giây)")]
  [SerializeField] private float attackInterval = 5.0f;
  [Tooltip("Độ trễ đòn đầu tiên ngay sau khi bấm bật chế độ ra đòn (giây)")]
  [SerializeField] private float firstAttackDelay = 1.2f;
  [Tooltip("Sát thương mỗi đòn đánh của Dummy")]
  [SerializeField] private float attackDamage = 1.0f;
  [Tooltip("Lực đẩy nhẹ khi đánh trúng Player")]
  [SerializeField] private float attackKnockback = 0.25f;
  [Tooltip("Giữ đòn không bị ngắt khi Player chém thường trong lúc Dummy đang vung kiếm (chỉ ngắt khi Parry)")]
  [SerializeField] private bool superArmorDuringAttack = true;
  [Tooltip("Tự xoay mặt Dummy về phía Player trước khi vung kiếm")]
  [SerializeField] private bool facePlayerBeforeAttack = true;
  [SerializeField] private float facePlayerMaxDistance = 10f;
  [SerializeField] private float facePlayerTurnSpeed = 8f;

  [Header("=== DEF-HANDS SWING ANIMATION ===")]
  [Tooltip("Góc xoay lùi để lấy đà (độ)")]
  [SerializeField] private float windupAngle = 45f;
  [Tooltip("Góc xoay tới phía trước tính từ vị trí gốc (độ). Tổng quét = windupAngle + swingForwardAngle (45 + 135 = 180 độ nửa vòng)")]
  [SerializeField] private float swingForwardAngle = 135f;
  [Tooltip("Đảo chiều xoay lấy đà / chém nếu muốn đổi hướng quét trái <-> phải")]
  [SerializeField] private bool invertSwingDirection = false;
  [SerializeField] private float windupDuration = 0.60f;
  [Tooltip("Thời gian khựng ở đỉnh lấy đà để người chơi đọc nhịp Parry")]
  [SerializeField] private float telegraphHoldDuration = 0.18f;
  [Tooltip("Thời gian vung kiếm chém qua (hitbox bật trong khoảng này)")]
  [SerializeField] private float swingDuration = 0.22f;
  [Tooltip("Thời gian thu tay về tư thế đứng yên ban đầu")]
  [SerializeField] private float recoverDuration = 0.45f;

  [Header("=== HIT FLASH & VFX ===")]
  [SerializeField] private float flashDuration = 0.08f;
  [SerializeField] private float lethalFlashDuration = 0.15f;
  [ColorUsage(true, true)]
  [SerializeField] private Color flashColor = Color.white;
  [Range(0f, 5f)]
  [SerializeField] private float emissionIntensity = 2.0f;
  [SerializeField] private bool solidWhiteFlash = true;
  [SerializeField] private GameObject hitVfxPrefab;
  [SerializeField] private float vfxDestroyDelay = 2.0f;

  [Header("=== RESPAWN SETTINGS ===")]
  [Tooltip("Thời gian nằm xuống trước khi Dummy tự đứng dậy và hồi đầy 100% máu")]
  [SerializeField] private float respawnDelay = 1.8f;

  // IInteractable Implementation
  public string InteractionPrompt => isAttackModeEnabled ? disableAttackPrompt : enableAttackPrompt;
  public string TargetName => targetName;
  public bool RequiresHold => false;
  public float HoldDuration => 0f;
  public float InteractionRadius => interactionRadius;
  public Transform InteractionTransform => transform;
  public bool IsAttackModeEnabled => isAttackModeEnabled;

  private Health health;
  private Transform playerTransform;

  private Quaternion baseHandsLocalRotation = Quaternion.identity;
  private Vector3 handsSwingLocalAxis = Vector3.up;
  private bool hasCachedHandsPose = false;

  private float currentSwingAngle = 0f;
  private float nextAttackTime = 0f;
  private bool isSwinging = false;

  private Coroutine attackRoutine;
  private Coroutine flashRoutine;
  private Coroutine respawnRoutine;

  private static MaterialPropertyBlock flashPropertyBlock;
  private static readonly int BaseMapProp = Shader.PropertyToID("_BaseMap");
  private static readonly int MainTexProp = Shader.PropertyToID("_MainTex");
  private static readonly int BaseColorProp = Shader.PropertyToID("_BaseColor");
  private static readonly int ColorProp = Shader.PropertyToID("_Color");
  private static readonly int EmissionColorProp = Shader.PropertyToID("_EmissionColor");

  private static readonly int GetHitTriggerHash = Animator.StringToHash("GetHit");
  private static readonly int DieTriggerHash = Animator.StringToHash("Die");
  private static readonly int ReviveTriggerHash = Animator.StringToHash("Revive");

  private void Awake()
  {
    ResolveReferences();
    CacheHandsPose();
    EnableEmissionKeywords();

    if (weaponHitbox != null)
    {
      weaponHitbox.Initialize(transform);
      weaponHitbox.DisableHitbox();
    }

#if UNITY_EDITOR
    if (hitVfxPrefab == null)
    {
      hitVfxPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Characters/Monsters/MobsGetHitVFX.prefab");
    }
#endif
  }

  private void OnValidate()
  {
    ResolveReferences();
  }

  private void OnEnable()
  {
    InteractableRegistry.Register(this);

    if (health != null)
    {
      health.onTakeDamage.AddListener(HandleTakeDamage);
      health.onDeath.AddListener(HandleDeath);
    }

    if (isAttackModeEnabled)
    {
      nextAttackTime = Time.time + firstAttackDelay;
    }
  }

  private void OnDisable()
  {
    InteractableRegistry.Unregister(this);

    if (health != null)
    {
      health.onTakeDamage.RemoveListener(HandleTakeDamage);
      health.onDeath.RemoveListener(HandleDeath);
    }

    CancelAttack();
    if (respawnRoutine != null)
    {
      StopCoroutine(respawnRoutine);
      respawnRoutine = null;
    }
    ResetColors();
  }

  private void Update()
  {
    if (!isAttackModeEnabled || isSwinging) return;
    if (health != null && health.IsDead) return;

    if (Time.time >= nextAttackTime)
    {
      StartAttack();
    }
  }

  private void LateUpdate()
  {
    if (!hasCachedHandsPose || upperBodyBone == null) return;
    if (health != null && health.IsDead) return;

    // Chỉ ghi đè góc xoay DEF-hands khi đang trong chuỗi vung kiếm/thu tay,
    // để khi bị đánh giật lùi (pushed) hoặc ngã (died) thì Animator kiểm soát xương hoàn toàn.
    if (isSwinging || Mathf.Abs(currentSwingAngle) > 0.001f)
    {
      float signedAngle = invertSwingDirection ? -currentSwingAngle : currentSwingAngle;
      upperBodyBone.localRotation = baseHandsLocalRotation * Quaternion.AngleAxis(signedAngle, handsSwingLocalAxis);
    }
  }

  // =========================================================================
  // INTERACTION (BẬT / TẮT CHẾ ĐỘ RA ĐÒN TEST PARRY)
  // =========================================================================

  public bool CanInteract(GameObject player)
  {
    if (!enabled || !gameObject.activeInHierarchy) return false;
    if (health != null && health.IsDead) return false;
    return true;
  }

  public void OnInteract(GameObject player)
  {
    if (!CanInteract(player)) return;

    if (player != null)
    {
      playerTransform = player.transform;
    }

    SetAttackMode(!isAttackModeEnabled);
  }

  public void SetAttackMode(bool enabledState)
  {
    isAttackModeEnabled = enabledState;

    if (isAttackModeEnabled)
    {
      nextAttackTime = Time.time + Mathf.Max(0.1f, firstAttackDelay);
      Debug.Log($"<color=cyan>[TrainingDummy]</color> Parry Practice ENABLED (Attack every {attackInterval:F1}s, {attackDamage:F0} DMG).");
    }
    else
    {
      CancelAttack();
      Debug.Log("<color=cyan>[TrainingDummy]</color> Parry Practice DISABLED.");
    }
  }

  // =========================================================================
  // TẤN CÔNG XOAY DEF-HANDS & NGẮT CHIÊU KHI BỊ PARRY
  // =========================================================================

  private void StartAttack()
  {
    if (attackRoutine != null) StopCoroutine(attackRoutine);
    nextAttackTime = Time.time + Mathf.Max(0.5f, attackInterval);
    attackRoutine = StartCoroutine(AttackSwingRoutine());
  }

  private IEnumerator AttackSwingRoutine()
  {
    isSwinging = true;
    currentSwingAngle = 0f;

    Transform target = ResolvePlayerTransform();

    // Pha 1: Xoay lùi lấy đà (Telegraph) + quay mặt về phía Player nếu đứng gần
    float elapsed = 0f;
    float wDur = Mathf.Max(0.05f, windupDuration);
    while (elapsed < wDur)
    {
      elapsed += Time.deltaTime;
      float t = Mathf.Clamp01(elapsed / wDur);
      float eased = 1f - (1f - t) * (1f - t);
      currentSwingAngle = Mathf.Lerp(0f, windupAngle, eased);

      if (facePlayerBeforeAttack && target != null)
      {
        RotateRootTowardsPlayer(target);
      }

      yield return null;
    }
    currentSwingAngle = windupAngle;

    // Pha 2: Khựng nhẹ ở đỉnh lấy đà để người chơi đọc nhịp bấm Parry
    if (telegraphHoldDuration > 0f)
    {
      float holdElapsed = 0f;
      while (holdElapsed < telegraphHoldDuration)
      {
        holdElapsed += Time.deltaTime;
        if (facePlayerBeforeAttack && target != null)
        {
          RotateRootTowardsPlayer(target);
        }
        yield return null;
      }
    }

    // Pha 3: Xoay nửa vòng về phía trước & bật WeaponHitbox (gây 1 dame)
    if (weaponHitbox != null)
    {
      weaponHitbox.EnableHitbox(attackDamage, attackKnockback);
    }

    if (AudioManager.HasInstance)
    {
      AudioManager.Instance.PlaySkeletonMeleeAttack(transform.position);
    }

    elapsed = 0f;
    float sDur = Mathf.Max(0.05f, swingDuration);
    float targetForwardAngle = -Mathf.Abs(swingForwardAngle);
    while (elapsed < sDur)
    {
      elapsed += Time.deltaTime;
      float t = Mathf.Clamp01(elapsed / sDur);
      // EaseOutCubic cho nhát chém dứt khoát
      float inv = 1f - t;
      float eased = 1f - inv * inv * inv;
      currentSwingAngle = Mathf.Lerp(windupAngle, targetForwardAngle, eased);
      yield return null;
    }
    currentSwingAngle = targetForwardAngle;

    if (weaponHitbox != null)
    {
      weaponHitbox.DisableHitbox();
    }

    // Pha 4: Thu kiếm mượt mà về lại tư thế nghỉ
    elapsed = 0f;
    float rDur = Mathf.Max(0.05f, recoverDuration);
    while (elapsed < rDur)
    {
      elapsed += Time.deltaTime;
      float t = Mathf.Clamp01(elapsed / rDur);
      float eased = t * t * (3f - 2f * t);
      currentSwingAngle = Mathf.Lerp(targetForwardAngle, 0f, eased);
      yield return null;
    }

    currentSwingAngle = 0f;
    if (hasCachedHandsPose && upperBodyBone != null)
    {
      upperBodyBone.localRotation = baseHandsLocalRotation;
    }
    isSwinging = false;
    attackRoutine = null;
  }

  public void OnParried()
  {
    CancelAttack();
    // Đẩy nhịp đánh kế tiếp đủ 1 chu kỳ attackInterval sau khi bị Parry
    nextAttackTime = Time.time + Mathf.Max(0.5f, attackInterval);
  }

  private void CancelAttack()
  {
    if (attackRoutine != null)
    {
      StopCoroutine(attackRoutine);
      attackRoutine = null;
    }

    isSwinging = false;
    currentSwingAngle = 0f;

    if (weaponHitbox != null)
    {
      weaponHitbox.DisableHitbox();
    }

    if (hasCachedHandsPose && upperBodyBone != null)
    {
      upperBodyBone.localRotation = baseHandsLocalRotation;
    }
  }

  private void RotateRootTowardsPlayer(Transform target)
  {
    Vector3 dir = target.position - transform.position;
    dir.y = 0f;
    float distSqr = dir.sqrMagnitude;
    if (distSqr < 0.001f || distSqr > facePlayerMaxDistance * facePlayerMaxDistance) return;

    Quaternion desiredRot = Quaternion.LookRotation(dir);
    transform.rotation = Quaternion.Slerp(transform.rotation, desiredRot, facePlayerTurnSpeed * Time.deltaTime);
  }

  private Transform ResolvePlayerTransform()
  {
    if (playerTransform != null) return playerTransform;

    GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
    if (playerObj != null)
    {
      playerTransform = playerObj.transform;
    }
    else
    {
      var pc = FindFirstObjectByType<PlayerController>();
      if (pc != null) playerTransform = pc.transform;
    }
    return playerTransform;
  }

  // =========================================================================
  // PHẢN HỒI KHI NHẬN SÁT THƯƠNG & TỬ TRẬN / HỒI SINH
  // =========================================================================

  private void HandleTakeDamage(Vector3 hitPoint, Vector3 hitDirection, float knockbackDistance)
  {
    SpawnHitVfx(hitPoint, hitDirection);

    if (AudioManager.HasInstance)
    {
      AudioManager.Instance.PlaySkeletonGetHit(hitPoint != Vector3.zero ? hitPoint : transform.position);
    }

    if (health == null || health.IsDead || health.CurrentHealth <= 0f) return;

    FlashDamageFeedback();

    if (superArmorDuringAttack && isSwinging)
    {
      return;
    }

    if (animator != null)
    {
      animator.SetTrigger(GetHitTriggerHash);
    }
  }

  private void HandleDeath()
  {
    CancelAttack();

    if (flashRoutine != null)
    {
      StopCoroutine(flashRoutine);
      flashRoutine = null;
    }

    if (respawnRoutine != null)
    {
      StopCoroutine(respawnRoutine);
    }
    respawnRoutine = StartCoroutine(DeathAndRespawnRoutine());
  }

  private IEnumerator DeathAndRespawnRoutine()
  {
    if (dummyCollider != null) dummyCollider.enabled = false;

    ApplyFlashColors();
    yield return new WaitForSecondsRealtime(lethalFlashDuration);
    ResetColors();

    if (animator != null)
    {
      animator.ResetTrigger(GetHitTriggerHash);
      animator.SetTrigger(DieTriggerHash);
    }

    if (AudioManager.HasInstance)
    {
      AudioManager.Instance.PlaySkeletonDeath(transform.position);
    }

    yield return new WaitForSeconds(Mathf.Max(0.5f, respawnDelay));

    if (health != null)
    {
      health.Revive();
    }

    if (animator != null)
    {
      animator.ResetTrigger(GetHitTriggerHash);
      animator.SetTrigger(ReviveTriggerHash);
    }

    if (dummyCollider != null) dummyCollider.enabled = true;
    nextAttackTime = Time.time + Mathf.Max(0.5f, firstAttackDelay);
    respawnRoutine = null;
  }

  private void SpawnHitVfx(Vector3 hitPoint, Vector3 hitDirection)
  {
    if (hitVfxPrefab == null) return;

    Vector3 spawnPos = hitPoint != Vector3.zero ? hitPoint : (transform.position + Vector3.up * 1.0f);
    Vector3 spawnDir = -hitDirection;
    if (spawnDir.sqrMagnitude < 0.001f)
    {
      spawnDir = -transform.forward;
    }
    spawnDir.Normalize();
    spawnPos += spawnDir * 0.05f;

    GameObject vfxInstance = Instantiate(hitVfxPrefab, spawnPos, Quaternion.LookRotation(spawnDir));
    if (vfxDestroyDelay > 0f)
    {
      Destroy(vfxInstance, vfxDestroyDelay);
    }
  }

  // =========================================================================
  // FLASH TRẮNG BẰNG MATERIAL PROPERTY BLOCK
  // =========================================================================

  private void FlashDamageFeedback()
  {
    if (bodyRenderers == null || bodyRenderers.Length == 0) return;

    if (flashRoutine != null) StopCoroutine(flashRoutine);
    flashRoutine = StartCoroutine(FlashDamageRoutine());
  }

  private IEnumerator FlashDamageRoutine()
  {
    ApplyFlashColors();
    yield return new WaitForSecondsRealtime(flashDuration);
    ResetColors();
    flashRoutine = null;
  }

  private void ApplyFlashColors()
  {
    if (bodyRenderers == null || bodyRenderers.Length == 0) return;
    if (flashPropertyBlock == null) flashPropertyBlock = new MaterialPropertyBlock();

    if (solidWhiteFlash)
    {
      flashPropertyBlock.SetTexture(BaseMapProp, Texture2D.whiteTexture);
      flashPropertyBlock.SetTexture(MainTexProp, Texture2D.whiteTexture);
    }

    flashPropertyBlock.SetColor(BaseColorProp, flashColor);
    flashPropertyBlock.SetColor(ColorProp, flashColor);

    if (emissionIntensity > 0f)
    {
      flashPropertyBlock.SetColor(EmissionColorProp, flashColor * emissionIntensity);
    }

    for (int i = 0; i < bodyRenderers.Length; i++)
    {
      if (bodyRenderers[i] != null && bodyRenderers[i].enabled)
      {
        bodyRenderers[i].SetPropertyBlock(flashPropertyBlock);
      }
    }
  }

  private void ResetColors()
  {
    if (bodyRenderers == null) return;
    for (int i = 0; i < bodyRenderers.Length; i++)
    {
      if (bodyRenderers[i] != null)
      {
        bodyRenderers[i].SetPropertyBlock(null);
      }
    }
  }

  // =========================================================================
  // HELPERS
  // =========================================================================

  private void ResolveReferences()
  {
    if (health == null) health = GetComponent<Health>();
    if (animator == null) animator = GetComponentInChildren<Animator>();
    if (dummyCollider == null) dummyCollider = GetComponent<Collider>();
    if (upperBodyBone == null) upperBodyBone = FindChildRecursive(transform, "DEF-hands");
    if (weaponHitbox == null) weaponHitbox = GetComponentInChildren<WeaponHitbox>(true);

    if (bodyRenderers == null || bodyRenderers.Length == 0)
    {
      bodyRenderers = GetComponentsInChildren<Renderer>(true);
    }
  }

  private void CacheHandsPose()
  {
    if (upperBodyBone == null) return;

    baseHandsLocalRotation = upperBodyBone.localRotation;
    handsSwingLocalAxis = upperBodyBone.InverseTransformDirection(transform.up);
    if (handsSwingLocalAxis.sqrMagnitude < 0.0001f)
    {
      handsSwingLocalAxis = Vector3.left;
    }
    handsSwingLocalAxis.Normalize();
    hasCachedHandsPose = true;
  }

  private void EnableEmissionKeywords()
  {
    if (bodyRenderers == null) return;

    for (int i = 0; i < bodyRenderers.Length; i++)
    {
      if (bodyRenderers[i] == null) continue;
      Material[] mats = bodyRenderers[i].sharedMaterials;
      if (mats == null) continue;

      for (int m = 0; m < mats.Length; m++)
      {
        if (mats[m] != null)
        {
          mats[m].EnableKeyword("_EMISSION");
        }
      }
    }
  }

  private static Transform FindChildRecursive(Transform parent, string targetName)
  {
    if (parent == null) return null;
    for (int i = 0; i < parent.childCount; i++)
    {
      Transform child = parent.GetChild(i);
      if (child.name == targetName) return child;

      Transform found = FindChildRecursive(child, targetName);
      if (found != null) return found;
    }
    return null;
  }

#if UNITY_EDITOR
  private void OnDrawGizmosSelected()
  {
    Gizmos.color = new Color(0.2f, 0.9f, 1f, 0.75f);
    Gizmos.DrawWireSphere(transform.position, interactionRadius);
  }
#endif
}
