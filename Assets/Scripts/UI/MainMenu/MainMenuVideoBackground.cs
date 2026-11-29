using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Video;

namespace InfiniteLabyrinth.UI
{
  /// <summary>
  /// Điều khiển phát video nền ngẫu nhiên cho MainMenu (BackgroundEffect -> BackgroundVideo).
  /// Mỗi lần mở MainMenu sẽ chọn ngẫu nhiên 1 video trong danh sách (Land / Dungeon)
  /// và đồng bộ AudioManager phát playlist BGM tương ứng (Land hoặc 2 bài thám hiểm Dungeon).
  /// </summary>
  [DisallowMultipleComponent]
  [RequireComponent(typeof(UnityEngine.UI.RawImage))]
  public class MainMenuVideoBackground : MonoBehaviour
  {
    public enum MenuBackgroundTheme
    {
      Land = 0,
      Dungeon = 1
    }

    [Serializable]
    public struct MenuVideoEntry
    {
      public VideoClip clip;
      public MenuBackgroundTheme theme;
      [Tooltip("Vị trí bắt đầu phát theo tỉ lệ (0 = đầu video, 0.5 = chính giữa video). Sau đó vẫn loop từ đầu như bình thường.")]
      [Range(0f, 0.95f)]
      public float startNormalizedTime;
    }

    [Header("=== VIDEO PLAYLIST (RANDOM ON MENU OPEN) ===")]
    [Tooltip("Danh sách video nền quay cảnh trong game để random mỗi lần mở MainMenu")]
    [SerializeField] private MenuVideoEntry[] videoPlaylist;

    [Tooltip("Video đơn dự phòng nếu danh sách videoPlaylist để trống")]
    [SerializeField] private VideoClip backgroundVideoClip;

    [Header("=== COMPONENT REFERENCES ===")]
    [SerializeField] private UnityEngine.UI.RawImage targetRawImage;
    [SerializeField] private VideoPlayer videoPlayer;
    [SerializeField] private UnityEngine.UI.Image fallbackBackgroundImage;

    [Header("=== FADE & PLAYBACK ===")]
    [SerializeField] private bool fadeInOnReady = true;
    [SerializeField] private float fadeDuration = 0.45f;
    [Range(0.25f, 2f)]
    [SerializeField] private float playbackSpeed = 1.0f;

    private RenderTexture runtimeRenderTexture;
    private Coroutine fadeRoutine;
    private Coroutine seekFallbackRoutine;
    private bool isPreparedAndShown;
    private bool hasRevealedVisuals;
    private VideoClip selectedClip;
    private MenuBackgroundTheme selectedTheme = MenuBackgroundTheme.Land;
    private float selectedStartNormalizedTime;

    private void Awake()
    {
      AutoFindReferences();
      SelectRandomVideoAndNotifyAudio();
      SetupInitialVisuals();
    }

    private void OnValidate()
    {
      AutoFindReferences();
    }

    private void Start()
    {
      if (AudioManager.HasInstance)
      {
        AudioManager.Instance.SetMenuBgmTheme(selectedTheme == MenuBackgroundTheme.Dungeon);
      }
      StartVideoPlayback();
    }

    private void OnDestroy()
    {
      if (videoPlayer != null)
      {
        videoPlayer.prepareCompleted -= HandleVideoPrepared;
        videoPlayer.seekCompleted -= HandleSeekCompleted;
      }

      if (runtimeRenderTexture != null)
      {
        if (videoPlayer != null && videoPlayer.targetTexture == runtimeRenderTexture)
        {
          videoPlayer.targetTexture = null;
        }
        if (targetRawImage != null && targetRawImage.texture == runtimeRenderTexture)
        {
          targetRawImage.texture = null;
        }
        runtimeRenderTexture.Release();
        Destroy(runtimeRenderTexture);
        runtimeRenderTexture = null;
      }
    }

    private void AutoFindReferences()
    {
      if (targetRawImage == null)
      {
        targetRawImage = GetComponent<UnityEngine.UI.RawImage>();
      }

      if (videoPlayer == null)
      {
        videoPlayer = GetComponent<VideoPlayer>();
      }

      if (fallbackBackgroundImage == null && transform.parent != null)
      {
        Transform fallbackT = transform.parent.Find("BackgroundImg");
        if (fallbackT != null)
        {
          fallbackBackgroundImage = fallbackT.GetComponent<UnityEngine.UI.Image>();
        }
      }
    }

    private void SelectRandomVideoAndNotifyAudio()
    {
      selectedClip = null;
      selectedTheme = MenuBackgroundTheme.Land;
      selectedStartNormalizedTime = 0f;

      if (videoPlaylist != null && videoPlaylist.Length > 0)
      {
        List<MenuVideoEntry> valid = new List<MenuVideoEntry>(videoPlaylist.Length);
        for (int i = 0; i < videoPlaylist.Length; i++)
        {
          if (videoPlaylist[i].clip != null)
          {
            valid.Add(videoPlaylist[i]);
          }
        }

        if (valid.Count > 0)
        {
          int pick = UnityEngine.Random.Range(0, valid.Count);
          selectedClip = valid[pick].clip;
          selectedTheme = valid[pick].theme;
          selectedStartNormalizedTime = Mathf.Clamp(valid[pick].startNormalizedTime, 0f, 0.95f);
        }
      }

      if (selectedClip == null)
      {
        selectedClip = backgroundVideoClip != null
          ? backgroundVideoClip
          : (videoPlayer != null ? videoPlayer.clip : null);
      }

      AudioManager.SetPendingMenuBgmTheme(selectedTheme == MenuBackgroundTheme.Dungeon);
    }

    private void SetupInitialVisuals()
    {
      if (targetRawImage != null)
      {
        targetRawImage.raycastTarget = false;
        Color c = targetRawImage.color;
        c.a = 0f;
        targetRawImage.color = c;
        targetRawImage.enabled = false;
      }

      if (fallbackBackgroundImage != null)
      {
        fallbackBackgroundImage.gameObject.SetActive(true);
      }
    }

    private void StartVideoPlayback()
    {
      if (selectedClip == null)
      {
        return;
      }

      if (videoPlayer == null)
      {
        videoPlayer = gameObject.AddComponent<VideoPlayer>();
      }

      int width = selectedClip.width > 0 ? (int)selectedClip.width : 1920;
      int height = selectedClip.height > 0 ? (int)selectedClip.height : 1080;

      if (runtimeRenderTexture == null || runtimeRenderTexture.width != width || runtimeRenderTexture.height != height)
      {
        if (runtimeRenderTexture != null)
        {
          runtimeRenderTexture.Release();
          Destroy(runtimeRenderTexture);
        }
        runtimeRenderTexture = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32)
        {
          name = "MainMenuBackground_RT",
          wrapMode = TextureWrapMode.Clamp,
          filterMode = FilterMode.Bilinear
        };
        runtimeRenderTexture.Create();
      }

      videoPlayer.playOnAwake = false;
      videoPlayer.clip = selectedClip;
      videoPlayer.isLooping = true;
      videoPlayer.playbackSpeed = playbackSpeed;
      videoPlayer.renderMode = VideoRenderMode.RenderTexture;
      videoPlayer.aspectRatio = VideoAspectRatio.FitOutside;
      videoPlayer.audioOutputMode = VideoAudioOutputMode.None;
      videoPlayer.skipOnDrop = true;
      videoPlayer.targetTexture = runtimeRenderTexture;

      if (targetRawImage != null)
      {
        targetRawImage.texture = runtimeRenderTexture;
      }

      videoPlayer.prepareCompleted -= HandleVideoPrepared;
      videoPlayer.prepareCompleted += HandleVideoPrepared;
      videoPlayer.Prepare();
    }

    private void HandleVideoPrepared(VideoPlayer source)
    {
      if (source == null || isPreparedAndShown) return;
      isPreparedAndShown = true;

      if (selectedStartNormalizedTime > 0.001f && source.canSetTime && source.length > 0.1)
      {
        source.seekCompleted -= HandleSeekCompleted;
        source.seekCompleted += HandleSeekCompleted;
        source.time = source.length * selectedStartNormalizedTime;
        source.Play();

        if (seekFallbackRoutine != null) StopCoroutine(seekFallbackRoutine);
        seekFallbackRoutine = StartCoroutine(SeekFallbackRevealRoutine());
        return;
      }

      source.Play();
      RevealVideoVisuals();
    }

    private void HandleSeekCompleted(VideoPlayer source)
    {
      if (source != null)
      {
        source.seekCompleted -= HandleSeekCompleted;
      }
      if (seekFallbackRoutine != null)
      {
        StopCoroutine(seekFallbackRoutine);
        seekFallbackRoutine = null;
      }
      RevealVideoVisuals();
    }

    private IEnumerator SeekFallbackRevealRoutine()
    {
      yield return new WaitForSecondsRealtime(0.45f);
      seekFallbackRoutine = null;
      RevealVideoVisuals();
    }

    private void RevealVideoVisuals()
    {
      if (hasRevealedVisuals) return;
      hasRevealedVisuals = true;

      if (targetRawImage != null)
      {
        targetRawImage.enabled = true;
        if (fadeInOnReady && fadeDuration > 0.01f)
        {
          if (fadeRoutine != null) StopCoroutine(fadeRoutine);
          fadeRoutine = StartCoroutine(FadeInVideoRoutine());
        }
        else
        {
          Color c = targetRawImage.color;
          c.a = 1f;
          targetRawImage.color = c;
        }
      }
    }

    private IEnumerator FadeInVideoRoutine()
    {
      float elapsed = 0f;
      while (elapsed < fadeDuration)
      {
        elapsed += Time.unscaledDeltaTime;
        float t = UITransitionHelper.EaseOutQuad(elapsed / fadeDuration);
        if (targetRawImage != null)
        {
          Color c = targetRawImage.color;
          c.a = t;
          targetRawImage.color = c;
        }
        yield return null;
      }

      if (targetRawImage != null)
      {
        Color c = targetRawImage.color;
        c.a = 1f;
        targetRawImage.color = c;
      }
      fadeRoutine = null;
    }
  }
}
