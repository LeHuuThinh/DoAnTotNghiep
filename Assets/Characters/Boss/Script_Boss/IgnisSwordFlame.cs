using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Quản lý hiệu ứng ngọn lửa bao quanh thanh kiếm của Red Ignis (Ignis_Sword_Flame).
/// Bao gồm: Bầu lửa ở chuôi/đốc kiếm (Hilt Aura), lửa ôm sát thân kiếm (Blade Flame),
/// tia lửa (Sparks), khói (Smoke) và nguồn sáng lửa (Point Light).
/// Tự động bốc cháy khi xuất chiêu và dập tắt khi trở về trạng thái bình thường hoặc bị hạ gục.
/// </summary>
public class IgnisSwordFlame : MonoBehaviour
{
    [Header("=== SWORD FLAME COMPONENTS ===")]
    [Tooltip("Tất cả các hệ thống hạt ParticleSystem trên kiếm")]
    [SerializeField] private ParticleSystem[] particleSystems;

    [Tooltip("Nguồn sáng lửa phát quang trên đốc kiếm")]
    [SerializeField] private Light swordLight;

    [Header("=== THÔNG SỐ ÁNH SÁNG & HIỆU ỨNG ===")]
    [Tooltip("Cường độ ánh sáng tối đa khi kiếm bốc cháy rực rỡ")]
    [SerializeField] private float maxLightIntensity = 2.0f;

    [Tooltip("Thời gian làm mờ/chuyển đổi ánh sáng khi bật/tắt (giây)")]
    [SerializeField] private float lightTransitionDuration = 0.3f;

    [Tooltip("Tự động bốc cháy liên tục ngay khi game bắt đầu để xem trước hiệu ứng (Tắt để giữ kiếm thường trước 50% máu)")]
    [SerializeField] private bool autoIgniteOnStart = true;

    [Header("=== ĐIỀU CHỈNH ĐỘ DÀY & BAO PHỦ LUỒNG KHÍ (INSPECTOR) ===")]
    [Tooltip("Hệ số mật độ luồng khí (Emission Rate). Mặc định: 1.35")]
    [Range(0.2f, 3.5f)]
    [SerializeField] private float auraDensityMultiplier = 1.35f;

    [Tooltip("Hệ số kích thước hạt khí (Particle Size). Mặc định: 1.25 (ôm trọn lưỡi kiếm)")]
    [Range(0.2f, 3.5f)]
    [SerializeField] private float auraSizeMultiplier = 1.25f;

    [Tooltip("Độ đậm / độ trong suốt của luồng khí tím và đen (Alpha / Opacity). Mặc định: 1.20")]
    [Range(0.2f, 3.5f)]
    [SerializeField] private float auraAlphaMultiplier = 1.20f;

    [System.Serializable]
    public class ParticleSnapshot
    {
        public ParticleSystem ps;
        public float baseRateOverTime = 25f;
        public float baseStartSizeMin = 0.3f;
        public float baseStartSizeMax = 0.5f;
        public ParticleSystemCurveMode sizeMode = ParticleSystemCurveMode.TwoConstants;
        public Color baseColorMin = Color.white;
        public Color baseColorMax = Color.white;
        public ParticleSystemGradientMode colorMode = ParticleSystemGradientMode.Color;
        public int baseMaxParticles = 80;
    }

    [System.NonSerialized]
    private List<ParticleSnapshot> snapshots = new List<ParticleSnapshot>();

    private bool isIgnited = false;
    private Coroutine lightFadeRoutine;

    private void Awake()
    {
        CacheComponents();
        CaptureSnapshotsIfEmpty();
        ApplyAuraSettings();

        if (autoIgniteOnStart)
        {
            SetFlame(true, instant: true);
        }
        else
        {
            SetFlame(false, instant: true);
        }
    }

    private void OnEnable()
    {
        if (autoIgniteOnStart)
        {
            SetFlame(true, instant: true);
        }
    }

    private void Start()
    {
        if (autoIgniteOnStart && !isIgnited)
        {
            SetFlame(true, instant: true);
        }
    }

    private void OnValidate()
    {
        CacheComponents();
        CaptureSnapshotsIfEmpty();
        ApplyAuraSettings();
    }

    /// <summary>
    /// Chụp lại thông số gốc của các Particle System trên kiếm để làm mốc nhân tỷ lệ
    /// </summary>
    public void CaptureSnapshotsIfEmpty()
    {
        CacheComponents();
        if (particleSystems == null || particleSystems.Length == 0) return;

        bool needsCapture = (snapshots == null || snapshots.Count != particleSystems.Length);
        if (!needsCapture && snapshots != null)
        {
            for (int i = 0; i < snapshots.Count; i++)
            {
                if (snapshots[i] == null || snapshots[i].ps == null)
                {
                    needsCapture = true;
                    break;
                }
            }
        }

        if (needsCapture)
        {
            snapshots = new List<ParticleSnapshot>();
            foreach (var ps in particleSystems)
            {
                if (ps == null) continue;
                var snap = new ParticleSnapshot();
                snap.ps = ps;

                var main = ps.main;
                snap.sizeMode = main.startSize.mode;
                snap.colorMode = ParticleSystemGradientMode.Color;
                snap.baseColorMin = Color.white;
                snap.baseColorMax = Color.white;

                // Chuẩn hóa thông số gốc chuẩn luồng khí huyền ảo tím đen đẹp mắt
                if (ps.name == "Blade_Ethereal_Mist")
                {
                    snap.baseRateOverTime = 32f;
                    snap.baseStartSizeMin = 0.28f;
                    snap.baseStartSizeMax = 0.42f;
                    snap.baseMaxParticles = 80;
                    snap.sizeMode = ParticleSystemCurveMode.TwoConstants;
                }
                else if (ps.name == "Blade_Dark_Tendrils")
                {
                    snap.baseRateOverTime = 26f;
                    snap.baseStartSizeMin = 0.26f;
                    snap.baseStartSizeMax = 0.40f;
                    snap.baseMaxParticles = 70;
                    snap.sizeMode = ParticleSystemCurveMode.TwoConstants;
                }
                else if (ps.name == "Blade_Shadow_Vapor")
                {
                    snap.baseRateOverTime = 16f;
                    snap.baseStartSizeMin = 0.35f;
                    snap.baseStartSizeMax = 0.52f;
                    snap.baseMaxParticles = 50;
                    snap.sizeMode = ParticleSystemCurveMode.TwoConstants;
                }
                else
                {
                    var em = ps.emission;
                    float curRate = em.rateOverTime.constant;
                    if (curRate <= 0.001f && em.rateOverTime.constantMax > 0.001f) curRate = em.rateOverTime.constantMax;
                    if (curRate <= 0.001f && em.burstCount == 0) curRate = 25f;
                    snap.baseRateOverTime = curRate > 0.001f ? curRate / Mathf.Max(0.1f, auraDensityMultiplier) : 0f;

                    float minS = main.startSize.constantMin;
                    float maxS = main.startSize.constantMax;
                    if (maxS <= 0.001f) maxS = main.startSize.constant;
                    if (maxS <= 0.001f) maxS = 0.35f;
                    snap.baseStartSizeMin = minS / Mathf.Max(0.1f, auraSizeMultiplier);
                    snap.baseStartSizeMax = maxS / Mathf.Max(0.1f, auraSizeMultiplier);
                    snap.baseMaxParticles = Mathf.RoundToInt(main.maxParticles / Mathf.Max(0.1f, auraDensityMultiplier));
                    snap.colorMode = main.startColor.mode;
                    snap.baseColorMin = main.startColor.colorMin;
                    snap.baseColorMax = main.startColor.colorMax;
                }

                snapshots.Add(snap);
            }
        }
    }

    /// <summary>
    /// Áp dụng hệ số điều chỉnh độ dày (Density), độ lớn (Size) và độ đậm (Alpha) trực tiếp vào các ParticleSystem
    /// </summary>
    public void ApplyAuraSettings()
    {
        if (Mathf.Approximately(auraDensityMultiplier, 1f)
            && Mathf.Approximately(auraSizeMultiplier, 1f)
            && Mathf.Approximately(auraAlphaMultiplier, 1f))
        {
            return;
        }

        if (snapshots == null || snapshots.Count == 0)
        {
            CaptureSnapshotsIfEmpty();
        }

        if (snapshots == null) return;

        foreach (var snap in snapshots)
        {
            if (snap == null || snap.ps == null) continue;

            // 1. Mật độ sinh hạt & Giới hạn tối đa
            var em = snap.ps.emission;
            if (snap.baseRateOverTime > 0f)
            {
                em.rateOverTime = new ParticleSystem.MinMaxCurve(snap.baseRateOverTime * auraDensityMultiplier);
            }

            var main = snap.ps.main;
            main.maxParticles = Mathf.Max(10, Mathf.RoundToInt(snap.baseMaxParticles * auraDensityMultiplier));

            // 2. Kích thước hạt ôm quanh kiếm
            if (snap.sizeMode == ParticleSystemCurveMode.TwoConstants)
            {
                main.startSize = new ParticleSystem.MinMaxCurve(
                    snap.baseStartSizeMin * auraSizeMultiplier,
                    snap.baseStartSizeMax * auraSizeMultiplier
                );
            }
            else
            {
                main.startSize = new ParticleSystem.MinMaxCurve(snap.baseStartSizeMax * auraSizeMultiplier);
            }

            // 3. Độ đậm / độ trong suốt (Alpha) — bảo toàn sắc độ gốc của từng prefab (Đỏ lửa vs Tím hắc ám)
            if (snap.colorMode == ParticleSystemGradientMode.TwoColors)
            {
                Color cMin = snap.baseColorMin;
                Color cMax = snap.baseColorMax;
                cMin.a = Mathf.Clamp01(cMin.a * auraAlphaMultiplier);
                cMax.a = Mathf.Clamp01(cMax.a * auraAlphaMultiplier);
                main.startColor = new ParticleSystem.MinMaxGradient(cMin, cMax);
            }
            else
            {
                Color c = Color.white;
                c.a = Mathf.Clamp01(auraAlphaMultiplier);
                main.startColor = new ParticleSystem.MinMaxGradient(c);
            }
        }
    }

    /// <summary>
    /// Thiết lập hệ số nhân trực tiếp từ bên ngoài (ví dụ DarknessIgnisController hoặc UI/Inspector)
    /// </summary>
    public void SetAuraMultipliers(float density, float size, float alpha)
    {
        auraDensityMultiplier = Mathf.Max(0.1f, density);
        auraSizeMultiplier = Mathf.Max(0.1f, size);
        auraAlphaMultiplier = Mathf.Max(0.1f, alpha);
        ApplyAuraSettings();
    }

    [ContextMenu("Reset Base Aura Snapshots")]
    public void ResetBaseSnapshots()
    {
        if (snapshots != null) snapshots.Clear();
        CaptureSnapshotsIfEmpty();
        ApplyAuraSettings();
    }

    public float AuraDensityMultiplier => auraDensityMultiplier;
    public float AuraSizeMultiplier => auraSizeMultiplier;
    public float AuraAlphaMultiplier => auraAlphaMultiplier;

    /// <summary>
    /// Thu thập các component cần thiết nếu chưa được gán thủ công trong Inspector
    /// </summary>
    public void CacheComponents()
    {
        if (particleSystems == null || particleSystems.Length == 0)
        {
            particleSystems = GetComponentsInChildren<ParticleSystem>(true);
        }

        if (swordLight == null)
        {
            swordLight = GetComponentInChildren<Light>(true);
        }
    }

    /// <summary>
    /// Bật hoặc tắt ngọn lửa bao quanh thanh kiếm.
    /// </summary>
    /// <param name="active">True = bốc cháy rực rỡ, False = tắt lửa</param>
    /// <param name="instant">True = dập tắt lập tức, False = tàn dần tự nhiên</param>
    public void SetFlame(bool active, bool instant = false)
    {
        isIgnited = active;
        CacheComponents();
        if (active)
        {
            ApplyAuraSettings();
        }

        if (particleSystems != null)
        {
            foreach (var ps in particleSystems)
            {
                if (ps == null) continue;

                if (active)
                {
                    var em = ps.emission;
                    if (!em.enabled) em.enabled = true;
                    if (!ps.isEmitting)
                    {
                        ps.Play(true);
                    }
                }
                else
                {
                    if (instant)
                    {
                        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    }
                    else
                    {
                        ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                    }
                }
            }
        }

        if (swordLight != null)
        {
            if (active)
            {
                swordLight.renderMode = LightRenderMode.ForcePixel;
            }
            if (instant)
            {
                if (lightFadeRoutine != null)
                {
                    StopCoroutine(lightFadeRoutine);
                    lightFadeRoutine = null;
                }
                swordLight.intensity = active ? maxLightIntensity : 0f;
                swordLight.enabled = active;
            }
            else
            {
                if (lightFadeRoutine != null) StopCoroutine(lightFadeRoutine);
                lightFadeRoutine = StartCoroutine(FadeLightRoutine(active ? maxLightIntensity : 0f));
            }
        }
    }

    private IEnumerator FadeLightRoutine(float targetIntensity)
    {
        if (swordLight == null) yield break;

        if (targetIntensity > 0f) swordLight.enabled = true;

        float startIntensity = swordLight.intensity;
        float elapsed = 0f;
        float duration = Mathf.Max(0.05f, lightTransitionDuration);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            swordLight.intensity = Mathf.Lerp(startIntensity, targetIntensity, elapsed / duration);
            yield return null;
        }

        swordLight.intensity = targetIntensity;
        if (targetIntensity <= 0.01f)
        {
            swordLight.enabled = false;
        }
        lightFadeRoutine = null;
    }

    /// <summary>
    /// Kích hoạt thanh kiếm bốc cháy
    /// </summary>
    [ContextMenu("Test Ignite (Bốc cháy)")]
    public void Ignite()
    {
        SetFlame(true, false);
    }

    public void Ignite(bool instant)
    {
        SetFlame(true, instant);
    }

    /// <summary>
    /// Tắt ngọn lửa trên kiếm
    /// </summary>
    [ContextMenu("Test Extinguish (Tắt lửa)")]
    public void Extinguish()
    {
        SetFlame(false, false);
    }

    public void Extinguish(bool instant)
    {
        SetFlame(false, instant);
    }

    public bool IsIgnited => isIgnited;
}
