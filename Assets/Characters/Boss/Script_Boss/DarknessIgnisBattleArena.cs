using System.Collections;
using UnityEngine;

/// <summary>
/// Quản lý đấu trường giao chiến giữa Người Chơi (Player) và Boss Darkness Ignis (ML-Agents).
/// Cung cấp cơ chế đấu hiệp liên hoàn (Endless Sparring Rounds):
/// - Khi Player sắp cạn máu (<= 5 HP), hệ thống chặn lại, trao chiến thắng cho Boss (+5.0),
///   tự động hồi máu cho cả hai rồi xếp lại vị trí để bắt đầu hiệp mới.
/// - Khi Boss cạn máu (<= 0 HP), hệ thống trao chiến thắng cho Player,
///   phạt Boss (-3.0), hồi sinh Boss và xếp lại vị trí.
/// - ĐẢM BẢO TUYỆT ĐỐI: Không bao giờ làm chết kẹt Player, không sinh lỗi Game Over,
///   và không cần phải tải lại Scene (Reload Scene).
/// </summary>
public class DarknessIgnisBattleArena : MonoBehaviour
{
    [Header("=== THAM CHIẾU CHIẾN ĐẤU ===")]
    [Tooltip("Agent ML của Boss Darkness Ignis")]
    [SerializeField] private DarknessIgnisAgent bossAgent;
    [Tooltip("Transform của Boss")]
    [SerializeField] private Transform bossTransform;
    [Tooltip("Transform của Player")]
    [SerializeField] private Transform playerTransform;

    [Header("=== ĐIỂM XUẤT PHÁT HIỆP ĐẤU ===")]
    [Tooltip("Vị trí xuất phát của Boss ở đầu mỗi hiệp đấu")]
    [SerializeField] private Transform bossSpawnPoint;
    [Tooltip("Vị trí xuất phát của Player ở đầu mỗi hiệp đấu")]
    [SerializeField] private Transform playerSpawnPoint;
    [Tooltip("Khoảng cách mặc định giữa Player và Boss nếu không đặt SpawnPoint (mét)")]
    [SerializeField] private float defaultResetDistance = 12f;

    [Header("=== CÀI ĐẶT HỒI SINH (RESPAWN) ===")]
    [Tooltip("Nếu false, khi Boss chết sẽ nằm gục luôn, không hồi sinh để tiếp tục train")]
    [SerializeField] private bool respawnBossOnDeath = true;

    [Header("=== CÀI ĐẶT HIỆP ĐẤU ===")]
    [Tooltip("Ngưỡng máu bảo hiểm của Player (dưới ngưỡng này tính là Boss thắng hiệp)")]
    [SerializeField] private float playerDefeatHpThreshold = 5f;
    [Tooltip("Thời gian nghỉ giữa 2 hiệp đấu (giây)")]
    [SerializeField] private float roundResetDelay = 1.2f;

    private Health bossHealth;
    private Health playerHealth;
    private PlayerStats playerStats;
    private bool isRoundTransitioning = false;
    private int roundCount = 1;
    private float roundStartTime;
    private int bossWins = 0;
    private int playerWins = 0;
    private float totalRoundDuration = 0f;

    // Tự động ghi nhớ vị trí và hướng nhìn chuẩn ban đầu trên sàn đấu
    private Vector3 initialBossPosition;
    private Quaternion initialBossRotation;
    private Vector3 initialPlayerPosition;
    private Quaternion initialPlayerRotation;
    private bool hasSavedInitialTransforms = false;

    private void Start()
    {
        AutoFindReferences();
        if (bossAgent == null && bossHealth == null)
        {
            // Trong Scene không có Darkness Ignis -> Tắt arena này để tránh quét liên tục và tránh xung đột
            Debug.Log("<color=gray>[DarknessIgnisBattleArena]</color> Không tìm thấy Darkness Ignis trong Scene này. Tự động tắt để tránh xung đột.");
            enabled = false;
            return;
        }

        if (playerStats != null)
        {
            playerStats.RefillSpiritToFull();
        }

        roundStartTime = Time.time;
    }

    private void AutoFindReferences()
    {
        if (bossAgent == null) bossAgent = FindAnyObjectByType<DarknessIgnisAgent>();
        if (bossAgent != null)
        {
            bossAgent.SetRespawnOnDeath(respawnBossOnDeath);
            bossAgent.SetManagedByArena(true);
            bossTransform = bossAgent.transform;
            bossHealth = bossAgent.BossHealth;
            if (bossHealth == null) bossHealth = bossAgent.GetComponent<Health>();
        }

        if (playerTransform == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj == null) playerObj = GameObject.Find("Player");
            if (playerObj != null)
            {
                playerTransform = playerObj.transform;
                playerHealth = playerObj.GetComponent<Health>();
            }
        }
        else if (playerHealth == null)
        {
            playerHealth = playerTransform.GetComponent<Health>();
        }

        if (playerStats == null && playerTransform != null)
        {
            playerStats = playerTransform.GetComponent<PlayerStats>();
            if (playerStats == null) playerStats = playerTransform.GetComponentInParent<PlayerStats>();
        }

        // Tự động ghi nhớ vị trí ban đầu của 2 bên trên sàn đấu (không cần căn chỉnh thủ công GameObject Arena)
        if (!hasSavedInitialTransforms && bossTransform != null && playerTransform != null)
        {
            initialBossPosition = bossTransform.position;
            initialBossRotation = bossTransform.rotation;
            initialPlayerPosition = playerTransform.position;
            initialPlayerRotation = playerTransform.rotation;
            hasSavedInitialTransforms = true;
        }
    }

    private void Update()
    {
        if (isRoundTransitioning) return;

        if (bossHealth == null || playerHealth == null)
        {
            AutoFindReferences();
            return;
        }

        // 1. Kiểm tra Boss thắng hiệp (Player cạn máu)
        if (playerHealth.CurrentHealth <= playerDefeatHpThreshold)
        {
            StartCoroutine(RoundEndRoutine(isBossWinner: true));
        }
        // 2. Kiểm tra Player thắng hiệp (Boss cạn máu)
        else if (bossHealth.CurrentHealth <= 0.1f)
        {
            if (respawnBossOnDeath)
            {
                StartCoroutine(RoundEndRoutine(isBossWinner: false));
            }
            else
            {
                isRoundTransitioning = true;
                enabled = false;
            }
        }
    }

    private IEnumerator RoundEndRoutine(bool isBossWinner)
    {
        isRoundTransitioning = true;
        float roundDuration = Time.time - roundStartTime;
        totalRoundDuration += roundDuration;

        if (isBossWinner)
        {
            bossWins++;
            Debug.Log($"<color=cyan>[Đấu Trường Darkness Ignis - Hiệp {roundCount}]</color> 🏆 Boss Darkness Ignis đã đánh bại Player! (Thời lượng: {roundDuration:F2}s)");
            if (bossAgent != null)
            {
                bossAgent.AddReward(5.0f);
            }
        }
        else
        {
            playerWins++;
            Debug.Log($"<color=yellow>[Đấu Trường Darkness Ignis - Hiệp {roundCount}]</color> ⚔️ Bạn đã hạ gục Boss Darkness Ignis! (Thời lượng: {roundDuration:F2}s)");
            if (bossAgent != null)
            {
                bossAgent.AddReward(-3.0f);
            }
        }

        if (roundCount % 5 == 0)
        {
            float avgDuration = totalRoundDuration / 5f;
            Debug.Log($"<color=lime>[Tổng Kết Darkness Ignis - N=5 hiệp]</color> Tỷ số thắng (Boss / Bot): {bossWins} / {playerWins} | Thời lượng TB: {avgDuration:F2}s");
            bossWins = 0;
            playerWins = 0;
            totalRoundDuration = 0f;
        }

        yield return new WaitForSeconds(roundResetDelay);

        // Hồi sinh và hồi phục toàn bộ máu cho Player và Boss
        if (playerHealth != null)
        {
            playerHealth.Revive();
            playerHealth.SetInvulnerable(false);
        }

        if (bossHealth != null)
        {
            float maxHp = (bossAgent != null && bossAgent.Controller != null) ? bossAgent.Controller.BossMaxHealth : bossHealth.MaxHealth;
            bossHealth.Revive(maxHp);
        }

        // Hồi phục toàn bộ Thể lực (Stamina) và Năng lượng kỹ năng (Spirit) 100% cho Player hiệp mới
        if (playerStats != null)
        {
            playerStats.RestoreStamina(playerStats.MaxStamina);
            playerStats.RefillSpiritToFull();
        }

        // Đảm bảo Reset toàn bộ Cooldown và phục hồi trạng thái Boss cho hiệp mới
        if (bossAgent != null && bossAgent.Controller != null)
        {
            bossAgent.Controller.Revive();
            bossAgent.Controller.ResetAllCooldowns();
        }

        // Reset vị trí của Player và Boss
        ResetPositions();

        roundCount++;
        Debug.Log($"<color=purple>[Đấu Trường Darkness Ignis]</color> 👉 BẮT ĐẦU HIỆP ĐẤU THỨ {roundCount}! Chúc may mắn!");

        // Thông báo cho ML-Agent bắt đầu Episode mới
        if (bossAgent != null)
        {
            bossAgent.EndEpisode();
        }

        roundStartTime = Time.time;
        isRoundTransitioning = false;
    }

    public void ResetPositions()
    {
        // 1. Reset vị trí Boss
        if (bossSpawnPoint != null && bossTransform != null)
        {
            bossTransform.position = bossSpawnPoint.position;
            bossTransform.rotation = bossSpawnPoint.rotation;
        }
        else if (hasSavedInitialTransforms && bossTransform != null)
        {
            bossTransform.position = initialBossPosition;
            bossTransform.rotation = initialBossRotation;
        }

        // 2. Reset vị trí Player
        if (playerSpawnPoint != null && playerTransform != null)
        {
            CharacterController cc = playerTransform.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            playerTransform.position = playerSpawnPoint.position;
            playerTransform.rotation = playerSpawnPoint.rotation;
            if (cc != null) cc.enabled = true;
        }
        else if (hasSavedInitialTransforms && playerTransform != null)
        {
            CharacterController cc = playerTransform.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            playerTransform.position = initialPlayerPosition;
            playerTransform.rotation = initialPlayerRotation;
            if (cc != null) cc.enabled = true;
        }
        else if (bossTransform != null && playerTransform != null)
        {
            Vector3 center = (bossTransform.position + playerTransform.position) * 0.5f;
            Vector3 bossPos = center + Vector3.forward * (defaultResetDistance * 0.5f);
            Vector3 playerPos = center - Vector3.forward * (defaultResetDistance * 0.5f);

            bossTransform.position = bossPos;
            bossTransform.LookAt(new Vector3(playerPos.x, bossPos.y, playerPos.z));

            CharacterController cc = playerTransform.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            playerTransform.position = playerPos;
            playerTransform.LookAt(new Vector3(bossPos.x, playerPos.y, bossPos.z));
            if (cc != null) cc.enabled = true;
        }
    }
}
