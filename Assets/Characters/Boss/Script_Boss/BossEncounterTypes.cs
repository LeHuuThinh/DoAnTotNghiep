using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public enum BossKind
{
    IceGolem = 0,
    RedIgnis = 1,
    DarknessIgnis = 2
}

/// <summary>
/// Giao diện chuẩn hóa chung cho Bộ Ba Trùm Hầm Ngục (Ice Golem, Red Ignis, Darkness Ignis).
/// Giúp DungeonPropDecorator, BossIntroDirector, BossVictoryDirector, BossHUDController,
/// BossGateController, AudioManager, QuestManager và AdminCheatManager làm việc thống nhất.
/// </summary>
public interface IBossEncounter
{
    BossKind Kind { get; }
    string BossDisplayName { get; }
    bool IsDead { get; }
    bool IsCinematicStandby { get; }
    bool IsOpeningSequence { get; }
    bool HasPoiseSystem { get; }
    bool HasPhase2Marker { get; }
    float CurrentPoise { get; }
    float MaxPoise { get; }
    UnityEvent<float, float> OnPoiseChangedEvent { get; }
    Health BossHealthComponent { get; }
    Transform BossTransform { get; }

    void SetStandbyOnPedestal(bool standby);
    void SetFrozenForDebug(bool frozen);
    void PlayDungeonIntro(Vector3 landingPos, Action onArrived = null);
}

/// <summary>
/// Sự kiện toàn cục thống nhất khi bất kỳ Boss nào trong 3 Boss bị tiêu diệt.
/// </summary>
public static class BossEncounterEvents
{
    public static event Action<IBossEncounter> OnAnyBossDefeated;

    public static void RaiseBossDefeated(IBossEncounter boss)
    {
        OnAnyBossDefeated?.Invoke(boss);
    }
}

/// <summary>
/// Các hàm tiện ích dùng chung cho đấu trường Boss:
/// - Tìm Boss đang hoạt động theo giao diện IBossEncounter
/// - Tìm Socket (loại bỏ khoảng trắng thừa ở tên như "[Ignis_Landing_Socket] ")
/// - Giới hạn vị trí an toàn chống Boss xuyên qua Cửa Đại Môn (BossGate)
/// - Coroutine đi bộ xuống cầu thang chuẩn cho các Boss dạng kiếm sĩ Ignis
/// </summary>
public static class BossArenaBoundsHelper
{
    public static bool HasDungeonCampaign()
    {
#if UNITY_2023_1_OR_NEWER
        return UnityEngine.Object.FindAnyObjectByType<DungeonManager>() != null
            || UnityEngine.Object.FindAnyObjectByType<InfiniteLabyrinth.Interaction.BossArenaTrigger>() != null;
#else
        return UnityEngine.Object.FindObjectOfType<DungeonManager>() != null
            || UnityEngine.Object.FindObjectOfType<InfiniteLabyrinth.Interaction.BossArenaTrigger>() != null;
#endif
    }

    public static IBossEncounter FindActiveBossEncounter()
    {
#if UNITY_2023_1_OR_NEWER
        var ice = UnityEngine.Object.FindFirstObjectByType<IceGolemController>();
        if (ice != null) return ice;
        var red = UnityEngine.Object.FindFirstObjectByType<RedIgnisController>();
        if (red != null) return red;
        var dark = UnityEngine.Object.FindFirstObjectByType<DarknessIgnisController>();
        if (dark != null) return dark;
#else
        var ice = UnityEngine.Object.FindObjectOfType<IceGolemController>();
        if (ice != null) return ice;
        var red = UnityEngine.Object.FindObjectOfType<RedIgnisController>();
        if (red != null) return red;
        var dark = UnityEngine.Object.FindObjectOfType<DarknessIgnisController>();
        if (dark != null) return dark;
#endif
        return null;
    }

    public static Transform FindSocketRecursive(Transform parent, string socketName)
    {
        if (parent == null || string.IsNullOrEmpty(socketName)) return null;
        string trimmedTarget = socketName.Trim();
        if (parent.name.Trim().Contains(trimmedTarget)) return parent;
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform res = FindSocketRecursive(parent.GetChild(i), trimmedTarget);
            if (res != null) return res;
        }
        return null;
    }

    public static Vector3 ClampToArenaSafeBounds(Vector3 position, Transform selfTransform, float safeMarginFromGate = 2.5f)
    {
        var gate = InfiniteLabyrinth.Interaction.BossGateController.Instance;
        if (gate == null)
        {
#if UNITY_2023_1_OR_NEWER
            gate = UnityEngine.Object.FindAnyObjectByType<InfiniteLabyrinth.Interaction.BossGateController>();
#else
            gate = UnityEngine.Object.FindObjectOfType<InfiniteLabyrinth.Interaction.BossGateController>();
#endif
        }

        if (gate != null)
        {
            Vector3 gatePos = gate.transform.position;
            Vector3 toInside = gate.transform.forward;
            toInside.y = 0f;
            if (toInside.sqrMagnitude < 0.001f && selfTransform != null)
            {
                toInside = selfTransform.position - gatePos;
                toInside.y = 0f;
            }
            if (toInside.sqrMagnitude < 0.001f)
            {
                toInside = Vector3.forward;
            }
            toInside.Normalize();

            Vector3 toPos = position - gatePos;
            toPos.y = 0f;
            float depth = Vector3.Dot(toPos, toInside);

            if (depth < safeMarginFromGate)
            {
                Vector3 projectedPoint = gatePos + toInside * safeMarginFromGate;
                Vector3 right = Vector3.Cross(Vector3.up, toInside).normalized;
                float lateral = Mathf.Clamp(Vector3.Dot(toPos, right), -4.5f, 4.5f);
                Vector3 safePos = projectedPoint + right * lateral;
                safePos.y = position.y;
                return safePos;
            }
        }

        return position;
    }

    public static IEnumerator WalkDownStairsRoutine(
        Transform bossTransform,
        Animator anim,
        CharacterController characterController,
        Vector3 startPos,
        Vector3 landingPos,
        float walkSpeed,
        float referenceAnimSpeed,
        int speedHash,
        int walkSpeedHash,
        int moveTypeHash,
        int moveXHash,
        int moveZHash,
        Action<Vector3> onCompleted)
    {
        if (bossTransform == null)
        {
            onCompleted?.Invoke(landingPos);
            yield break;
        }

        bool wasCcEnabled = characterController != null && characterController.enabled;
        if (characterController != null) characterController.enabled = false;

        Vector3 dirFlat = landingPos - startPos;
        dirFlat.y = 0f;
        if (dirFlat.sqrMagnitude > 0.001f)
        {
            bossTransform.rotation = Quaternion.LookRotation(dirFlat.normalized);
        }

        float totalDistance = Vector3.Distance(startPos, landingPos);
        float speed = Mathf.Max(0.5f, walkSpeed);
        float duration = totalDistance > 0.05f ? (totalDistance / speed) : 0.25f;
        float walkAnimFactor = Mathf.Clamp(speed / Mathf.Max(0.5f, referenceAnimSpeed), 0.55f, 1.35f);

        if (anim != null)
        {
            anim.applyRootMotion = false;
            anim.speed = 1f;
            anim.SetInteger(moveTypeHash, 1);
            anim.SetFloat(speedHash, 1f);
            anim.SetFloat(moveXHash, 0f);
            anim.SetFloat(moveZHash, 1f);
            anim.SetFloat(walkSpeedHash, walkAnimFactor);
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            bossTransform.position = Vector3.Lerp(startPos, landingPos, t);

            if (dirFlat.sqrMagnitude > 0.001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(dirFlat.normalized);
                bossTransform.rotation = Quaternion.RotateTowards(bossTransform.rotation, targetRot, 360f * Time.deltaTime);
            }

            if (anim != null)
            {
                anim.SetInteger(moveTypeHash, 1);
                anim.SetFloat(speedHash, 1f);
                anim.SetFloat(moveXHash, 0f);
                anim.SetFloat(moveZHash, 1f);
                anim.SetFloat(walkSpeedHash, walkAnimFactor);
            }

            yield return null;
        }

        bossTransform.position = landingPos;

        if (anim != null)
        {
            anim.SetInteger(moveTypeHash, 0);
            anim.SetFloat(speedHash, 0f);
            anim.SetFloat(moveXHash, 0f);
            anim.SetFloat(moveZHash, 0f);
            anim.SetFloat(walkSpeedHash, 1f);
        }

        if (characterController != null && wasCcEnabled)
        {
            characterController.enabled = true;
            characterController.Move(Vector3.down * 0.1f);
        }

        onCompleted?.Invoke(landingPos);
    }
}

/// <summary>
/// Tiện ích nháy trắng phát quang GPU dùng chung cho các Boss Ignis (tương đồng với Ice Golem, bảo toàn SRP Batcher).
/// </summary>
public static class BossHitFlashHelper
{
    private static MaterialPropertyBlock sharedFlashMpb;
    private static readonly int BaseMapProp = Shader.PropertyToID("_BaseMap");
    private static readonly int MainTexProp = Shader.PropertyToID("_MainTex");
    private static readonly int BaseColorProp = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorProp = Shader.PropertyToID("_Color");
    private static readonly int EmissionColorProp = Shader.PropertyToID("_EmissionColor");

    public static Renderer[] CollectFlashRenderers(Transform root)
    {
        if (root == null) return Array.Empty<Renderer>();

        Renderer[] raw = root.GetComponentsInChildren<Renderer>(true);
        var filtered = new System.Collections.Generic.List<Renderer>(raw.Length);
        for (int i = 0; i < raw.Length; i++)
        {
            Renderer r = raw[i];
            if (r == null) continue;
            if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
            if (r.GetComponent<IgnisSwordTrail>() != null) continue;
            filtered.Add(r);
        }
        return filtered.ToArray();
    }

    public static void ApplyFlash(Renderer[] renderers, Color flashColor, float emissionIntensity)
    {
        if (renderers == null || renderers.Length == 0) return;
        if (sharedFlashMpb == null) sharedFlashMpb = new MaterialPropertyBlock();

        sharedFlashMpb.SetTexture(BaseMapProp, Texture2D.whiteTexture);
        sharedFlashMpb.SetTexture(MainTexProp, Texture2D.whiteTexture);
        sharedFlashMpb.SetColor(BaseColorProp, flashColor);
        sharedFlashMpb.SetColor(ColorProp, flashColor);

        if (emissionIntensity > 0f)
        {
            sharedFlashMpb.SetColor(EmissionColorProp, flashColor * emissionIntensity);
        }

        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r != null && r.enabled)
            {
                r.SetPropertyBlock(sharedFlashMpb);
            }
        }
    }

    public static void ResetFlash(Renderer[] renderers)
    {
        if (renderers == null) return;
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null)
            {
                renderers[i].SetPropertyBlock(null);
            }
        }
    }
}
