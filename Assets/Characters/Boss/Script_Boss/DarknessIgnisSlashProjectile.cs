using System.Collections.Generic;
using UnityEngine;
using InfiniteLabyrinth.UI.Combat;

/// <summary>
/// Quản lý đường bay và va chạm của sóng kiếm Darkness Ignis (SlashSkill1).
/// Chuẩn xác theo bản gốc VFX ở hình 2:
/// - Giữ nguyên 100% hình dạng, không chứa hiệu ứng phụ hay decal dị dạng.
/// - Gây sát thương cho Player khi chạm trúng.
/// - Sau khi trúng Player, TIẾP TỤC BAY XUYÊN QUA trọn vẹn quỹ đạo mà không bị dừng hay cắt giảm hiệu ứng.
/// </summary>
[RequireComponent(typeof(BoxCollider))]
[RequireComponent(typeof(Rigidbody))]
public class DarknessIgnisSlashProjectile : MonoBehaviour
{
    [Header("=== DI CHUYỂN (MOVEMENT) ===")]
    [Tooltip("Tốc độ bay của sóng kiếm (m/s)")]
    [SerializeField] private float speed = 20f;
    [Tooltip("Khoảng cách bay tối đa (m)")]
    [SerializeField] private float maxDistance = 30f;
    [Tooltip("Thời gian tồn tại tối đa (s)")]
    [SerializeField] private float lifeTime = 2.5f;

    [Header("=== CHIẾN ĐẤU & SÁT THƯƠNG ===")]
    [Tooltip("Sát thương gây cho Player")]
    [SerializeField] private float damage = 50f;
    [Tooltip("Lực đẩy lùi")]
    [SerializeField] private float knockback = 2.0f;
    [Tooltip("Layer mục tiêu")]
    [SerializeField] private LayerMask targetLayers;
    [Tooltip("Layer vật cản tường chắn")]
    [SerializeField] private LayerMask obstacleLayers;

    [Header("=== ÂM THANH SÓNG LỬA BAY (FIRE SLASH SFX) ===")]
    [Tooltip("Tùy chọn ghi đè âm thanh sóng lửa bay (FireSlashRI). Để trống sẽ tự dùng từ AudioManager.")]
    [SerializeField] private AudioClip fireSlashSfxOverride;

    private Rigidbody rb;
    private BoxCollider boxCollider;
    private Transform attacker;
    private Vector3 moveDirection;
    private float traveledDistance = 0f;
    private float aliveTimer = 0f;
    private readonly List<Transform> damagedTargets = new List<Transform>();
    private AudioClip runtimeFireSlashClip;
    private AudioSource activeFlightAudioSource;

    public float Speed { get => speed; set => speed = value; }
    public float Damage { get => damage; set => damage = value; }
    public float Knockback { get => knockback; set => knockback = Mathf.Max(0f, value); }
    public float MaxDistance { get => maxDistance; set => maxDistance = value; }

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }

        boxCollider = GetComponent<BoxCollider>();
        if (boxCollider != null)
        {
            boxCollider.isTrigger = true;
        }

        EnsureDefaultLayers();
        Destroy(gameObject, lifeTime);
    }

    private void Start()
    {
        ParticleSystem[] particles = GetComponentsInChildren<ParticleSystem>(true);
        foreach (var ps in particles)
        {
            if (ps != null && !ps.isPlaying)
            {
                ps.Play(true);
            }
        }
    }

    private void EnsureDefaultLayers()
    {
        if (targetLayers.value == 0)
        {
            int playerLayer = LayerMask.NameToLayer("Player");
            int damageableLayer = LayerMask.NameToLayer("Damageable");
            int mask = 0;
            if (playerLayer != -1) mask |= (1 << playerLayer);
            if (damageableLayer != -1) mask |= (1 << damageableLayer);
            targetLayers = mask;
        }

        if (obstacleLayers.value == 0)
        {
            int defLayer = LayerMask.NameToLayer("Default");
            int terrainLayer = LayerMask.NameToLayer("Terrain");
            int obstacleLayer = LayerMask.NameToLayer("Obstacle");
            int mask = 0;
            if (defLayer != -1) mask |= (1 << defLayer);
            if (terrainLayer != -1) mask |= (1 << terrainLayer);
            if (obstacleLayer != -1) mask |= (1 << obstacleLayer);
            obstacleLayers = mask;
        }
    }

    public void SetFireSlashAudio(AudioClip overrideClip)
    {
        runtimeFireSlashClip = overrideClip;
    }

    private void StopFlightAudio()
    {
        if (activeFlightAudioSource != null)
        {
            activeFlightAudioSource.loop = false;
            if (activeFlightAudioSource.isPlaying)
            {
                activeFlightAudioSource.Stop();
            }
            activeFlightAudioSource = null;
        }
    }

    private void OnDestroy()
    {
        StopFlightAudio();
    }

    /// <summary>
    /// Bắn sóng kiếm bay thẳng về phía trước theo launchDirection
    /// </summary>
    public void Launch(Transform attackerRoot, Vector3 launchDirection, float speedOverride = -1f, float damageOverride = -1f, float maxDistanceOverride = -1f)
    {
        attacker = attackerRoot;
        traveledDistance = 0f;

        if (boxCollider != null && attackerRoot != null)
        {
            Collider[] attackerColliders = attackerRoot.GetComponentsInChildren<Collider>();
            foreach (var col in attackerColliders)
            {
                if (col != null) Physics.IgnoreCollision(boxCollider, col, true);
            }
        }

        launchDirection.y = 0f;
        if (launchDirection.sqrMagnitude < 0.001f)
        {
            launchDirection = transform.forward;
        }
        moveDirection = launchDirection.normalized;

        if (speedOverride > 0f) speed = speedOverride;
        if (damageOverride > 0f) damage = damageOverride;
        if (maxDistanceOverride > 0f) maxDistance = maxDistanceOverride;

        // Xoay chuẩn xác theo hướng ngắm (không tilt nghiêng làm méo visual)
        transform.rotation = Quaternion.LookRotation(moveDirection);

        // Kích hoạt tất cả ParticleSystem phát huy trọn vẹn (KHÔNG gọi Clear() tránh mất hiệu ứng)
        ParticleSystem[] particles = GetComponentsInChildren<ParticleSystem>(true);
        foreach (var ps in particles)
        {
            if (ps != null && !ps.isPlaying)
            {
                ps.Play(true);
            }
        }

        // Phát âm thanh sóng lửa bay theo đường kiếm và tự ngắt khi biến mất
        StopFlightAudio();
        AudioClip clipToUse = runtimeFireSlashClip != null ? runtimeFireSlashClip : fireSlashSfxOverride;
        if (AudioManager.HasInstance)
        {
            activeFlightAudioSource = AudioManager.Instance.PlayDarknessIgnisFireSlash(transform.position, clipToUse, loop: true);
        }
        else if (clipToUse != null)
        {
            AudioSource.PlayClipAtPoint(clipToUse, transform.position);
        }
    }

    private void Update()
    {
        if (activeFlightAudioSource != null && activeFlightAudioSource.isPlaying)
        {
            activeFlightAudioSource.transform.position = transform.position;
            if (AudioManager.HasInstance)
            {
                activeFlightAudioSource.volume = AudioManager.Instance.VolDarknessIgnisFireSlash * AudioManager.Instance.EffectiveSfxMultiplier;
            }
        }

        aliveTimer += Time.deltaTime;
        float stepDist = speed * Time.deltaTime;
        if (maxDistance > 0f)
        {
            float remaining = maxDistance - traveledDistance;
            if (remaining <= 0.001f)
            {
                Destroy(gameObject);
                return;
            }
            stepDist = Mathf.Min(stepDist, remaining);
        }

        Vector3 moveStep = transform.forward * stepDist;

        // Dò tia chống xuyên tường đứng (chỉ sau khi qua thời gian spawn an toàn)
        if (aliveTimer > 0.08f && Physics.Raycast(transform.position, transform.forward, out RaycastHit wallHit, stepDist + 0.3f, obstacleLayers))
        {
            if (Vector3.Angle(wallHit.normal, Vector3.up) >= 50f)
            {
                Destroy(gameObject);
                return;
            }
        }

        transform.position += moveStep;
        traveledDistance += stepDist;

        if (maxDistance > 0f && traveledDistance >= maxDistance - 0.001f)
        {
            Destroy(gameObject);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other == null) return;
        if (attacker != null && other.transform.root == attacker) return;

        // Bỏ qua nếu chạm sàn
        if (Physics.Raycast(transform.position, Vector3.down, out RaycastHit floorHit, 1.5f, obstacleLayers))
        {
            if (floorHit.collider == other && Vector3.Angle(floorHit.normal, Vector3.up) < 30f)
            {
                return;
            }
        }

        // Kiểm tra đúng layer mục tiêu hoặc Tag Player
        if ((targetLayers.value & (1 << other.gameObject.layer)) == 0 && !other.CompareTag("Player"))
        {
            // Nếu chạm tường chắn đứng thì hủy đạn
            if ((obstacleLayers.value & (1 << other.gameObject.layer)) != 0)
            {
                if (Physics.Raycast(transform.position, transform.forward, out RaycastHit hit, 0.8f, obstacleLayers))
                {
                    if (Vector3.Angle(hit.normal, Vector3.up) >= 50f)
                    {
                        Destroy(gameObject);
                    }
                }
            }
            return;
        }

        Transform rootTarget = other.transform.root;
        if (damagedTargets.Contains(rootTarget)) return;

        Vector3 hitPoint = GetSafeHitPoint(other);

        // Gây sát thương 1 lần cho đối thủ
        IDamageable damageable = other.GetComponentInParent<IDamageable>();
        if (damageable != null)
        {
            damagedTargets.Add(rootTarget);
            damageable.TakeDamage(damage, hitPoint, transform.forward, knockback, attacker);
            // TIẾP TỤC BAY XUYÊN QUA, KHÔNG DESTROY, KHÔNG DỪNG HẠT!
            return;
        }

        Health targetHealth = other.GetComponentInParent<Health>();
        if (targetHealth != null)
        {
            damagedTargets.Add(rootTarget);
            targetHealth.TakeDamage(damage, hitPoint, transform.forward, knockback, attacker);
            // TIẾP TỤC BAY XUYÊN QUA, KHÔNG DESTROY, KHÔNG DỪNG HẠT!
            return;
        }
    }

    private Vector3 GetSafeHitPoint(Collider other)
    {
        if (other is BoxCollider || other is SphereCollider || other is CapsuleCollider)
        {
            return other.ClosestPoint(transform.position);
        }
        return other.bounds.center;
    }
}
