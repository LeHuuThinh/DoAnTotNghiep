using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using InfiniteLabyrinth.UI;

namespace InfiniteLabyrinth.Core
{
    /// <summary>
    /// Chế độ Chụp Ảnh / Ẩn UI & Player (Phím '/'):
    /// - Bấm '/' để ẩn toàn bộ UI (Screen Space & World Space) và mô hình Player (kèm vũ khí/VFX trên người).
    /// - Vẫn giữ nguyên toàn bộ điều khiển di chuyển, xoay camera và tương tác (F) bình thường.
    /// - Tự động duy trì trạng thái xuyên Scene (LandScene <-> DungeonScene), trừ LoadingScreen và PauseMenu khi đang Pause.
    /// </summary>
    public class PhotoModeController : MonoBehaviour
    {
        public static PhotoModeController Instance { get; private set; }
        public static bool IsPhotoModeActive => Instance != null && Instance.isHidden;

        private bool isHidden = false;
        private Transform cachedPlayerTransform;
        private float nextScanTime = 0f;

        private readonly Dictionary<Canvas, bool> suppressedCanvases = new Dictionary<Canvas, bool>();
        private readonly Dictionary<Renderer, bool> suppressedRenderers = new Dictionary<Renderer, bool>();
        private readonly List<Canvas> cachedSceneCanvases = new List<Canvas>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootstrap()
        {
            if (Instance != null) return;

            var existing = FindFirstObjectByType<PhotoModeController>();
            if (existing != null)
            {
                Instance = existing;
                if (existing.transform.parent == null)
                {
                    DontDestroyOnLoad(existing.gameObject);
                }
                return;
            }

            GameObject go = new GameObject("[PhotoModeController]");
            Instance = go.AddComponent<PhotoModeController>();
            DontDestroyOnLoad(go);
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            if (transform.parent == null)
            {
                DontDestroyOnLoad(gameObject);
            }
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                RestoreAll();
                Instance = null;
            }
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            cachedPlayerTransform = null;
            suppressedCanvases.Clear();
            suppressedRenderers.Clear();
            cachedSceneCanvases.Clear();
            nextScanTime = 0f;

            if (isHidden)
            {
                RefreshSceneCanvases();
                ApplySuppression();
            }
        }

        private void Update()
        {
            // Tránh xung đột khi đang gõ tìm kiếm trong Admin Console
            if (AdminCheatManager.IsOpen) return;

            bool slashPressed = false;
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.slashKey.wasPressedThisFrame)
            {
                slashPressed = true;
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.Slash))
            {
                slashPressed = true;
            }
#endif

            if (slashPressed)
            {
                TogglePhotoMode();
            }
        }

        private void LateUpdate()
        {
            if (!isHidden) return;

            if (Time.unscaledTime >= nextScanTime)
            {
                nextScanTime = Time.unscaledTime + 0.25f;
                RefreshSceneCanvases();
            }

            ApplySuppression();
        }

        public void TogglePhotoMode()
        {
            SetPhotoMode(!isHidden);
        }

        public void SetPhotoMode(bool hidden)
        {
            if (isHidden == hidden) return;
            isHidden = hidden;

            if (isHidden)
            {
                nextScanTime = 0f;
                RefreshSceneCanvases();
                ApplySuppression();
                Debug.Log("<color=cyan>[PhotoMode]</color> 📷 Đã ẨN toàn bộ UI & Player (bấm '/' lần nữa để hiện lại).");
            }
            else
            {
                RestoreAll();
                Debug.Log("<color=cyan>[PhotoMode]</color> 👁️ Đã HIỆN lại toàn bộ UI & Player.");
            }
        }

        private void RefreshSceneCanvases()
        {
            cachedSceneCanvases.Clear();
            Canvas[] allCanvases = FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < allCanvases.Length; i++)
            {
                if (allCanvases[i] != null)
                {
                    cachedSceneCanvases.Add(allCanvases[i]);
                }
            }
        }

        private Transform GetPlayerTransform()
        {
            if (cachedPlayerTransform != null) return cachedPlayerTransform;

            GameObject playerObj = GameObject.FindWithTag("Player");
            if (playerObj != null)
            {
                cachedPlayerTransform = playerObj.transform;
                return cachedPlayerTransform;
            }

            PlayerController pc = FindFirstObjectByType<PlayerController>();
            if (pc != null)
            {
                cachedPlayerTransform = pc.transform;
                return cachedPlayerTransform;
            }

            return null;
        }

        private static bool ShouldExcludeCanvas(Canvas c)
        {
            if (c == null) return true;

            // Luôn giữ Loading Screen khi chuyển cảnh LandScene <-> DungeonScene
            if (c.GetComponent<LoadingScreenUI>() != null || c.GetComponentInParent<LoadingScreenUI>() != null || c.name.Contains("LoadingScreen"))
            {
                return true;
            }

            // Giữ PauseMenu nếu người chơi chủ động bấm Esc để tạm dừng
            if (PauseMenuController.IsPaused && (c.GetComponent<PauseMenuController>() != null || c.GetComponentInParent<PauseMenuController>() != null))
            {
                return true;
            }

            return false;
        }

        private void ApplySuppression()
        {
            // 1. Ẩn toàn bộ Canvas (Screen Space & World Space) trừ các Canvas ngoại lệ
            for (int i = 0; i < cachedSceneCanvases.Count; i++)
            {
                Canvas c = cachedSceneCanvases[i];
                if (c == null) continue;

                if (ShouldExcludeCanvas(c))
                {
                    if (suppressedCanvases.TryGetValue(c, out bool prevState))
                    {
                        c.enabled = prevState;
                        suppressedCanvases.Remove(c);
                    }
                    continue;
                }

                if (c.enabled)
                {
                    if (!suppressedCanvases.ContainsKey(c))
                    {
                        suppressedCanvases[c] = true;
                    }
                    c.enabled = false;
                }
            }

            // 2. Ẩn toàn bộ Renderer của Player (giữ nguyên CharacterController, Collider, Interaction, Animator)
            Transform playerTr = GetPlayerTransform();
            if (playerTr != null)
            {
                Renderer[] renderers = playerTr.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                {
                    Renderer r = renderers[i];
                    if (r == null) continue;

                    if (r.enabled)
                    {
                        if (!suppressedRenderers.ContainsKey(r))
                        {
                            suppressedRenderers[r] = true;
                        }
                        r.enabled = false;
                    }
                }
            }
        }

        private void RestoreAll()
        {
            foreach (var kvp in suppressedCanvases)
            {
                if (kvp.Key != null)
                {
                    kvp.Key.enabled = kvp.Value;
                }
            }
            suppressedCanvases.Clear();

            foreach (var kvp in suppressedRenderers)
            {
                if (kvp.Key != null)
                {
                    kvp.Key.enabled = kvp.Value;
                }
            }
            suppressedRenderers.Clear();
        }
    }
}
