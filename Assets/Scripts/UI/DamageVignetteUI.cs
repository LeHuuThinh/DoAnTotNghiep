using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace InfiniteLabyrinth.UI
{
  /// <summary>
  /// Hiển thị hiệu ứng nháy viền đỏ dạng gradient ở rìa màn hình khi người chơi dính đòn gây GetHit.
  /// Sử dụng texture gradient sinh sẵn bằng code nên hoạt động ổn định ở mọi mức đồ họa (PC & Android).
  /// </summary>
  [DisallowMultipleComponent]
  [RequireComponent(typeof(RawImage))]
  public class DamageVignetteUI : MonoBehaviour
  {
    [Header("=== MÀU SẮC & CƯỜNG ĐỘ ===")]
    [SerializeField] private Color flashColor = new Color(0.85f, 0.04f, 0.04f, 1f);
    [Range(0.1f, 1f)]
    [SerializeField] private float maxAlpha = 0.68f;

    [Header("=== THỜI GIAN NHÁY ===")]
    [SerializeField] private float fadeInDuration = 0.06f;
    [SerializeField] private float fadeOutDuration = 0.45f;

    [Header("=== HÌNH DÁNG GRADIENT RÌA ===")]
    [Tooltip("Vùng trong suốt ở giữa màn hình (0..1, càng lớn thì viền đỏ càng thu sát ra mép)")]
    [Range(0.2f, 0.85f)]
    [SerializeField] private float innerClearRadius = 0.45f;
    [Tooltip("Độ gắt của chuyển tiếp gradient (lớn hơn = chuyển mượt và tập trung ở rìa hơn)")]
    [Range(1f, 4f)]
    [SerializeField] private float gradientExponent = 2.0f;

    private RawImage vignetteImage;
    private Texture2D gradientTexture;
    private Coroutine flashCoroutine;
    private float currentAlpha = 0f;

    private void Awake()
    {
      vignetteImage = GetComponent<RawImage>();
      vignetteImage.raycastTarget = false;
      EnsureGradientTexture();
      SetAlpha(0f);
    }

    private void OnEnable()
    {
      PlayerFeedback.OnPlayerGetHit += TriggerFlash;
    }

    private void OnDisable()
    {
      PlayerFeedback.OnPlayerGetHit -= TriggerFlash;
      if (flashCoroutine != null)
      {
        StopCoroutine(flashCoroutine);
        flashCoroutine = null;
      }
      SetAlpha(0f);
    }

    private void OnDestroy()
    {
      if (gradientTexture != null)
      {
        Destroy(gradientTexture);
        gradientTexture = null;
      }
    }

    public void TriggerFlash()
    {
      if (!isActiveAndEnabled) return;
      if (flashCoroutine != null)
      {
        StopCoroutine(flashCoroutine);
      }
      flashCoroutine = StartCoroutine(FlashRoutine());
    }

    private IEnumerator FlashRoutine()
    {
      // 1. Bùng sáng nhanh lên đỉnh
      float startAlpha = currentAlpha;
      float inDur = Mathf.Max(0.01f, fadeInDuration);
      float elapsed = 0f;
      while (elapsed < inDur)
      {
        elapsed += Time.unscaledDeltaTime;
        float t = Mathf.Clamp01(elapsed / inDur);
        SetAlpha(Mathf.Lerp(startAlpha, maxAlpha, t));
        yield return null;
      }
      SetAlpha(maxAlpha);

      // 2. Tan dần mượt mà về 0
      float outDur = Mathf.Max(0.05f, fadeOutDuration);
      elapsed = 0f;
      while (elapsed < outDur)
      {
        elapsed += Time.unscaledDeltaTime;
        float t = Mathf.Clamp01(elapsed / outDur);
        float eased = 1f - Mathf.Pow(1f - t, 2f);
        SetAlpha(Mathf.Lerp(maxAlpha, 0f, eased));
        yield return null;
      }

      SetAlpha(0f);
      flashCoroutine = null;
    }

    private void SetAlpha(float alpha)
    {
      currentAlpha = Mathf.Clamp01(alpha);
      if (vignetteImage == null) return;
      Color c = flashColor;
      c.a = currentAlpha;
      vignetteImage.color = c;
    }

    private void EnsureGradientTexture()
    {
      if (gradientTexture != null) return;

      const int size = 256;
      gradientTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
      {
        name = "DamageVignetteGradient",
        wrapMode = TextureWrapMode.Clamp,
        filterMode = FilterMode.Bilinear
      };

      Color32[] pixels = new Color32[size * size];
      for (int y = 0; y < size; y++)
      {
        float ny = ((y + 0.5f) / size) * 2f - 1f; // -1..1
        for (int x = 0; x < size; x++)
        {
          float nx = ((x + 0.5f) / size) * 2f - 1f; // -1..1

          // Kết hợp khoảng cách elip và khoảng cách cạnh để rìa trên/dưới/trái/phải và 4 góc đều đỏ mượt
          float radial = Mathf.Sqrt(nx * nx + ny * ny) / 1.41421356f;
          float boxEdge = Mathf.Max(Mathf.Abs(nx), Mathf.Abs(ny));
          float edgeFactor = Mathf.Lerp(radial, boxEdge, 0.55f);

          float t = Mathf.InverseLerp(innerClearRadius, 1.0f, edgeFactor);
          float alpha = Mathf.Pow(Mathf.Clamp01(t), gradientExponent);

          byte aByte = (byte)Mathf.RoundToInt(alpha * 255f);
          pixels[y * size + x] = new Color32(255, 255, 255, aByte);
        }
      }

      gradientTexture.SetPixels32(pixels);
      gradientTexture.Apply(false, true);
      vignetteImage.texture = gradientTexture;
    }
  }
}
