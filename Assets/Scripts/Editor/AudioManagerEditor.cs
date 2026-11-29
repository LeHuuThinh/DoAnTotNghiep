#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Custom Inspector nâng cao cho AudioManager - Cung cấp Giao diện Bảng Cân Bằng Âm Lượng (Sound Balance Matrix)
/// Hỗ trợ Live Tuning thời gian thực trong lúc Play Mode và nút 1-Click lưu trực tiếp vào Prefabs.
/// </summary>
[CustomEditor(typeof(AudioManager))]
public class AudioManagerEditor : Editor
{
    // Trạng thái gập mở các nhóm Foldout
    private static bool foldoutMaster = true;
    private static bool foldoutCombat = true;
    private static bool foldoutSkills = true;
    private static bool foldoutIdle = true;
    private static bool foldoutMonsters = true;
    private static bool foldoutEnv = true;
    private static bool foldoutUI = true;
    private static bool foldoutStory = true;
    private static bool foldoutIceGolem = true;
    private static bool foldoutRedIgnis = true;
    private static bool foldoutDarknessIgnis = true;
    private static bool foldoutClips = false;

    // Serialized Properties
    private SerializedProperty masterVolumeProp;
    private SerializedProperty bgmVolumeProp;
    private SerializedProperty voiceVolumeProp;
    private SerializedProperty sfxVolumeProp;
    private SerializedProperty uiVolumeProp;
    private SerializedProperty loadSavedSettingsProp;

    private void OnEnable()
    {
        masterVolumeProp = serializedObject.FindProperty("masterVolume");
        bgmVolumeProp = serializedObject.FindProperty("bgmVolume");
        voiceVolumeProp = serializedObject.FindProperty("voiceVolume");
        sfxVolumeProp = serializedObject.FindProperty("sfxVolume");
        uiVolumeProp = serializedObject.FindProperty("uiVolume");
        loadSavedSettingsProp = serializedObject.FindProperty("loadSavedSettingsOnStart");
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        AudioManager am = (AudioManager)target;

        // Header Title
        EditorGUILayout.Space(6);
        GUIStyle headerStyle = new GUIStyle(EditorStyles.boldLabel)
        {
            fontSize = 14,
            alignment = TextAnchor.MiddleCenter
        };
        EditorGUILayout.LabelField("🎵 BẢNG ĐIỀU KHIỂN & CÂN BẰNG ÂM LƯỢNG", headerStyle);
        EditorGUILayout.LabelField("Infinite Labyrinth - Sound Balance Matrix", EditorStyles.centeredGreyMiniLabel);
        EditorGUILayout.Space(8);

        // Banner thông báo trong Play Mode
        if (Application.isPlaying)
        {
            EditorGUILayout.HelpBox("🎮 ĐANG PLAY MODE (LIVE TUNING):\nBạn có thể vừa chơi vừa kéo thanh trượt để nghe âm lượng thay đổi tức thì!\nNhấn nút 'Lưu Thiết Lập Vào Prefabs' bên dưới để lưu vĩnh viễn các giá trị bạn vừa chỉnh.", MessageType.Info);
            
            EditorGUILayout.Space(4);
            GUI.backgroundColor = new Color(0.35f, 0.85f, 0.35f);
            if (GUILayout.Button("💾 LƯU THIẾT LẬP ÂM LƯỢNG VÀO PREFABS", GUILayout.Height(34)))
            {
                SaveRuntimeVolumesToPrefabs(am);
            }
            GUI.backgroundColor = Color.white;
            EditorGUILayout.Space(8);
        }

        // =====================================================================
        // 1. ÂM LƯỢNG CHUNG (GLOBAL VOLUMES)
        // =====================================================================
        DrawSectionHeader(ref foldoutMaster, "🔊 1. ÂM LƯỢNG TỔNG & NHẠC NỀN (MASTER & BGM)", new Color(0.2f, 0.6f, 0.9f));
        if (foldoutMaster)
        {
            EditorGUI.indentLevel++;
            EditorGUILayout.PropertyField(masterVolumeProp, new GUIContent("Master Volume", "Âm lượng tổng của toàn bộ trò chơi"));
            EditorGUILayout.PropertyField(bgmVolumeProp, new GUIContent("BGM Volume", "Âm lượng nhạc nền thám hiểm, chiến đấu và Boss"));
            EditorGUILayout.PropertyField(voiceVolumeProp, new GUIContent("Voice Volume", "Âm lượng giọng nhân vật (hô chém, rên đau, thở dốc, idle)"));
            EditorGUILayout.PropertyField(sfxVolumeProp, new GUIContent("SFX Volume", "Âm lượng hiệu ứng âm thanh chung"));
            EditorGUILayout.PropertyField(uiVolumeProp, new GUIContent("UI Volume", "Âm lượng giao diện, tương tác UI, đe rèn, nhặt đồ"));
            EditorGUILayout.PropertyField(loadSavedSettingsProp, new GUIContent("Load Saved Settings", "Tự động tải lại âm lượng đã lưu từ PlayerPrefs"));
            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField("Nhịp BGM & Khoảng Lặng (Pacing & Fading)", EditorStyles.miniBoldLabel);
            DrawIntervalSlider("silenceGapMin", "Khoảng Lặng Tối Thiểu (Min Silence Gap - s)", 0f, 30f);
            DrawIntervalSlider("silenceGapMax", "Khoảng Lặng Tối Đa (Max Silence Gap - s)", 0f, 30f);
            DrawIntervalSlider("combatGracePeriod", "Thời Gian Chờ Mất Aggro (giây)", 0.5f, 5.0f);
            DrawIntervalSlider("defaultFadeDuration", "Thời Lượng Fade BGM Mặc Định (giây)", 0.5f, 5.0f);
            EditorGUI.indentLevel--;
            EditorGUILayout.Space(4);
        }

        // =====================================================================
        // 2. COMBAT NGƯỜI CHƠI (PLAYER COMBAT)
        // =====================================================================
        DrawSectionHeader(ref foldoutCombat, "⚔️ 2. COMBAT NGƯỜI CHƠI (PLAYER SFX)", new Color(0.85f, 0.35f, 0.35f));
        if (foldoutCombat)
        {
            EditorGUI.indentLevel++;
            DrawVolumeSlider("volPlayerSlash", "Đòn Chém Kiếm (Slash 1..2)");
            DrawVolumeSlider("volPlayerAttackVoice", "Tiếng Hô Chém ('huh', 'ha')");
            DrawVolumeSlider("volPlayerHurtVoice", "Tiếng Rên Đau Vỡ Poise (Hurt 1..5)");
            DrawVolumeSlider("volPlayerParry", "Gạt Đòn Kim Loại (Parry)");
            DrawVolumeSlider("volPlayerCounter", "Bùng Nổ Phản Đòn (Counter)");
            DrawVolumeSlider("volPlayerOutOfStamina", "Thở Dốc Cạn Thể Lực");
            DrawVolumeSlider("volPlayerStaminaAlert", "Tít Trầm Hết Stamina");
            DrawVolumeSlider("volPlayerDeath", "Ngã Gục Tử Trận (Death)");
            DrawVolumeSlider("volPlayerHeal", "Hiệu Ứng Hồi Máu (Healing)");
            EditorGUI.indentLevel--;
            EditorGUILayout.Space(4);
        }

        // =====================================================================
        // 3. KỸ NĂNG NGƯỜI CHƠI (PLAYER SKILLS)
        // =====================================================================
        DrawSectionHeader(ref foldoutSkills, "⚡ 3. KỸ NĂNG NGƯỜI CHƠI (SKILLS SFX)", new Color(0.9f, 0.75f, 0.2f));
        if (foldoutSkills)
        {
            EditorGUI.indentLevel++;
            EditorGUILayout.LabelField("Gồng Tụ Lực (Charge SFX)", EditorStyles.miniBoldLabel);
            DrawVolumeSlider("volSkillECharge", "Skill E Gồng Kiếm Khí (Small)");
            DrawVolumeSlider("volSkillQCharge", "Skill Q Gồng Chấn Địa (Medium)");
            DrawVolumeSlider("volSkillRCharge", "Skill R Gồng Tối Thượng (Big)");

            EditorGUILayout.Space(2);
            EditorGUILayout.LabelField("Va Chạm & Sát Thương (Impact SFX)", EditorStyles.miniBoldLabel);
            DrawVolumeSlider("volSkillEImpact", "Skill E Va Chạm Kiếm Khí (3D)");
            DrawVolumeSlider("volSkillQImpact", "Skill Q Nổ Chấn Địa Mặt Đất");
            DrawVolumeSlider("volSkillRImpact", "Skill R Chém Quét Uy Lực");
            EditorGUI.indentLevel--;
            EditorGUILayout.Space(4);
        }

        // =====================================================================
        // 4. BƯỚC CHÂN & IDLE (FOOTSTEPS & IDLE)
        // =====================================================================
        DrawSectionHeader(ref foldoutIdle, "👟 4. BƯỚC CHÂN & ĐỘNG TÁC IDLE", new Color(0.35f, 0.75f, 0.65f));
        if (foldoutIdle)
        {
            EditorGUI.indentLevel++;
            EditorGUILayout.LabelField("Nhịp Độ Bước Chân Player (Cadence)", EditorStyles.miniBoldLabel);
            DrawIntervalSlider("playerWalkFootstepInterval", "Nhịp Bước Đi Bộ (Walk Interval)", 0.2f, 1.0f);
            DrawIntervalSlider("playerRunFootstepInterval", "Nhịp Bước Chạy (Run Interval)", 0.15f, 0.8f);

            EditorGUILayout.Space(2);
            EditorGUILayout.LabelField("Âm Lượng Bước Chân Player", EditorStyles.miniBoldLabel);
            DrawVolumeSlider("volFootstepsDirt", "Bước Chân Đất Cỏ (Làng Haven)");
            DrawVolumeSlider("volFootstepsRock", "Bước Chân Sàn Đá (Hầm Ngục)");
            DrawIntervalSlider("volPlayerWalkRatio", "Tỷ Lệ Âm Đi Bộ / Chạy (Walk Ratio)", 0.2f, 1.0f);

            EditorGUILayout.Space(2);
            EditorGUILayout.LabelField("Động Tác Idle (Idle Reactions)", EditorStyles.miniBoldLabel);
            DrawVolumeSlider("volIdleChecking", "Ngó Nghiêng (Checking 1..5)");
            DrawVolumeSlider("volIdleWarmup", "Khởi Động Bẻ Khớp (Warmup 1..6)");
            DrawVolumeSlider("volIdleHums", "Thở Khẽ / Ngâm Nga (Hums 1..2)");
            DrawVolumeSlider("volIdleStretching", "Vươn Vai / Ngáp (Stretching)");
            EditorGUI.indentLevel--;
            EditorGUILayout.Space(4);
        }

        // =====================================================================
        // 5. QUÁI VẬT SKELETON (MONSTER SFX)
        // =====================================================================
        DrawSectionHeader(ref foldoutMonsters, "💀 5. QUÁI VẬT SKELETON (MONSTER SFX)", new Color(0.8f, 0.45f, 0.85f));
        if (foldoutMonsters)
        {
            EditorGUI.indentLevel++;
            EditorGUILayout.LabelField("Bước Chân Quái Vật (Monster Footsteps)", EditorStyles.miniBoldLabel);
            DrawVolumeSlider("volMonsterFootstep", "Bước Chân Quái Trên Đá (Footstep)");
            DrawIntervalSlider("monsterWalkFootstepInterval", "Nhịp Bước Quái Đi Bộ / Vờn (giây)", 0.3f, 1.5f);
            DrawIntervalSlider("monsterRunFootstepInterval", "Nhịp Bước Quái Chạy / Truy Đuổi (giây)", 0.2f, 1.0f);

            EditorGUILayout.Space(2);
            EditorGUILayout.LabelField("Hành Động & Tấn Công", EditorStyles.miniBoldLabel);
            DrawVolumeSlider("volMonsterMeleeAttack", "Quái Chém Gió (Melee Attack)");
            DrawVolumeSlider("volMonsterMeleeHit", "Đòn Chém Trúng Da Thịt");
            DrawVolumeSlider("volMonsterArrowShoot", "Cung Thủ Bắn Tên (Shoot)");
            DrawVolumeSlider("volMonsterArrowHit", "Mũi Tên Găm Trúng Đích (Hit)");
            DrawVolumeSlider("volMonsterSpellCast", "Pháp Sư Gồng Niệm Trượng");
            DrawVolumeSlider("volMonsterSpellImpact", "Phép Thuật Nổ Tung");
            DrawVolumeSlider("volMonsterGetHit", "Dính Sát Thương (Rắc Xương)");
            DrawVolumeSlider("volMonsterDeath", "Tử Trận Sụp Đổ Xương");
            EditorGUI.indentLevel--;
            EditorGUILayout.Space(4);
        }

        // =====================================================================
        // 6. MÔI TRƯỜNG & HẦM NGỤC (ENVIRONMENT SFX)
        // =====================================================================
        DrawSectionHeader(ref foldoutEnv, "🏰 6. MÔI TRƯỜNG & HẦM NGỤC (ENVIRONMENT SFX)", new Color(0.7f, 0.6f, 0.4f));
        if (foldoutEnv)
        {
            EditorGUI.indentLevel++;
            DrawVolumeSlider("volBarrelBreak", "Thùng Gỗ Vỡ Vụn");
            DrawVolumeSlider("volVillageBell", "Chuông Thánh Làng Haven");
            DrawVolumeSlider("volDoorOpen", "Mở Cửa Hầm Ngục");
            DrawVolumeSlider("volBossDoorOpen", "Mở Đại Môn Đấu Trường Boss");
            DrawVolumeSlider("volChestOpen", "Mở Rương Báu (Chest Open)");
            DrawVolumeSlider("volChestAura", "Hào Quang Rương Chói Lóa (Aura)");
            DrawVolumeSlider("volCoinPickup", "Nhặt Đồng Tiền Vàng");
            DrawVolumeSlider("volPortal", "Cổng Dịch Chuyển Ma Thuật (Portal Loop)");
            DrawVolumeSlider("volPortalAppear", "Cổng & Rương Giáng Thế Bục Đá (PortalAppear)");
            DrawVolumeSlider("volTorch", "Lửa Đuốc Cháy Lách Tách (Torch Loop)");
            DrawVolumeSlider("volAmbientStinger", "Âm Hưởng Rùng Rợn Hầm Ngục");
            EditorGUI.indentLevel--;
            EditorGUILayout.Space(4);
        }

        // =====================================================================
        // 7. GIAO DIỆN & TƯƠNG TÁC (UI SFX)
        // =====================================================================
        DrawSectionHeader(ref foldoutUI, "🖱️ 7. GIAO DIỆN & TƯƠNG TÁC (UI SFX)", new Color(0.4f, 0.65f, 0.85f));
        if (foldoutUI)
        {
            EditorGUI.indentLevel++;
            DrawVolumeSlider("volUIAnvil", "Đe Rèn Lò Rèn (Upgrade/Craft)");
            DrawVolumeSlider("volUIEquip", "Mặc / Tháo Trang Bị (Equip)");
            DrawVolumeSlider("volUIPotion", "Uống Bình Dược Phẩm (Potion)");
            DrawVolumeSlider("volUIShop", "Giao Dịch Cửa Hàng (Shop)");
            DrawVolumeSlider("volUIDisabled", "Click Nút Bị Khóa / Disable");
            DrawVolumeSlider("volUIItemPickup", "Nhặt Đồ Dưới Đất (Phím F)");
            DrawVolumeSlider("volUIInteract", "Mở Giao Diện (UIInteract 1)");
            DrawVolumeSlider("volUIInteract2", "Toggle / 3D-2D / Thả Slider (UIInteract 2)");
            DrawVolumeSlider("volUIInteract3", "Menu / Tab / Đóng UI (UIInteract 3)");
            DrawVolumeSlider("volUIQuestReceived", "Nhận Nhiệm Vụ (Quest Received)");
            DrawVolumeSlider("volUIQuestCompleted", "Trả / Hoàn Thành Nhiệm Vụ (Quest Completed)");
            DrawVolumeSlider("volUIVictory", "Chiến Thắng Boss (VictorySFX)");
            EditorGUI.indentLevel--;
            EditorGUILayout.Space(4);
        }

        // =====================================================================
        // 8. TRUYỆN TRANH MỞ ĐẦU (STORY COMIC - NHÓM SFX)
        // =====================================================================
        DrawSectionHeader(ref foldoutStory, "📖 8. TRUYỆN TRANH MỞ ĐẦU (STORY COMIC SFX)", new Color(0.95f, 0.68f, 0.35f));
        if (foldoutStory)
        {
            EditorGUI.indentLevel++;
            DrawVolumeSlider("volStoryPanel1", "Panel 1: Qua Đường Nhật Bản (Hums1)");
            DrawVolumeSlider("volStoryPanel2", "Panel 2: Bước Chân Trên Đường (~1s)");
            DrawVolumeSlider("volStoryPanel3", "Panel 3: Xe Bán Tải Lao Tới (TruckHorn)");
            DrawVolumeSlider("volStoryPanel4", "Panel 4: Va Chạm Baam! (Baam)");
            DrawVolumeSlider("volStoryPanel5", "Panel 5: Nằm Dưới Đất Choáng (Dizzy)");
            DrawVolumeSlider("volStoryPanel9", "Panel 9: Chống Tay Đứng Dậy (Confused)");
            EditorGUI.indentLevel--;
            EditorGUILayout.Space(4);
        }

        // =====================================================================
        // 9. BOSS ICE GOLEM (ICE GOLEM SFX)
        // =====================================================================
        DrawSectionHeader(ref foldoutIceGolem, "🧊 9. BOSS ICE GOLEM (ICE GOLEM SFX)", new Color(0.25f, 0.78f, 0.98f));
        if (foldoutIceGolem)
        {
            EditorGUI.indentLevel++;
            EditorGUILayout.LabelField("Di Chuyển & Đứng Yên (Locomotion & Idle)", EditorStyles.miniBoldLabel);
            DrawVolumeSlider("volIceGolemWalk", "Bước Chân Di Chuyển (Walk_IG)");
            DrawIntervalSlider("iceGolemWalkFootstepInterval", "Nhịp Bước Chân (Walk Interval - s)", 0.2f, 2.0f);
            DrawVolumeSlider("volIceGolemIdle", "Âm Thanh Đứng Yên (Idle_IG)");
            DrawIntervalSlider("iceGolemIdleInterval", "Chu Kỳ Phát Idle (Idle Interval - s)", 2.0f, 25.0f);

            EditorGUILayout.Space(2);
            EditorGUILayout.LabelField("Trạng Thái Đặc Biệt (Poise & 50% HP)", EditorStyles.miniBoldLabel);
            DrawVolumeSlider("volIceGolemPoiseBreak", "Cạn Thanh Poise (Poise_IG)");
            DrawVolumeSlider("volIceGolemPhase2", "Về 50% Máu (50%HP_IG)");
            DrawVolumeSlider("volIceGolemDead", "Khi Boss Chết (Dead_IG)");

            EditorGUILayout.Space(2);
            EditorGUILayout.LabelField("7 Kỹ Năng Chiến Đấu (7 Skills)", EditorStyles.miniBoldLabel);
            DrawVolumeSlider("volIceGolemSkill1", "Chiêu 1: Đấm Thường (Skill1_IG)");
            DrawVolumeSlider("volIceGolemSkill2", "Chiêu 2: Đấm Đất Liên Hoàn (Skill2_IG)");
            DrawVolumeSlider("volIceGolemSkill3", "Chiêu 3: Phun Lửa/Băng (Skill3_IG)");
            DrawVolumeSlider("volIceGolemSkill4Start", "Chiêu 4: Nhảy Lên (Skill4_Start_IG)");
            DrawVolumeSlider("volIceGolemSkill4End", "Chiêu 4: Đáp Xuống (Skill4_End_IG)");
            DrawVolumeSlider("volIceGolemSkill5", "Chiêu 5: Chạy Húc (Skill5_IG)");
            DrawVolumeSlider("volIceGolemSkill6", "Chiêu 6: Combo 3 Đòn (Skill6_IG)");
            DrawVolumeSlider("volIceGolemSkill7P1", "Chiêu 7: Cầu Băng 1 (IceBallP1IG)");
            DrawVolumeSlider("volIceGolemSkill7P2", "Chiêu 7: Cầu Băng 2 (IceBallP2IG)");
            DrawVolumeSlider("volIceGolemSkill7P3", "Chiêu 7: Cầu Băng 3 (IceBallP3IG)");

            EditorGUILayout.Space(4);
            GUI.backgroundColor = new Color(0.55f, 0.88f, 1.0f);
            if (GUILayout.Button("🎵 Tự Động Nạp 15 Clip Ice Golem Từ Assets/Audio/Boss/IceGolem", GUILayout.Height(24)))
            {
                AssignIceGolemClips(serializedObject);
            }
            GUI.backgroundColor = Color.white;

            EditorGUI.indentLevel--;
            EditorGUILayout.Space(4);
        }

        // =====================================================================
        // 10. BOSS RED IGNIS (RED IGNIS SFX)
        // =====================================================================
        DrawSectionHeader(ref foldoutRedIgnis, "🔥 10. BOSS RED IGNIS (RED IGNIS SFX)", new Color(0.95f, 0.38f, 0.22f));
        if (foldoutRedIgnis)
        {
            EditorGUI.indentLevel++;
            EditorGUILayout.LabelField("Di Chuyển & Giai Đoạn Đặc Biệt (Walk, Poise & 50% HP)", EditorStyles.miniBoldLabel);
            DrawVolumeSlider("volRedIgnisWalk", "Bước Chân Di Chuyển (Walk_RI)");
            DrawIntervalSlider("redIgnisWalkFootstepInterval", "Nhịp Bước Chân Nếu File Ngắn (Walk Interval - s)", 0.2f, 2.0f);
            DrawVolumeSlider("volRedIgnisPhase2", "Về 50% Máu Thức Tỉnh Kiếm Lửa (50%HP_RI)");
            DrawVolumeSlider("volRedIgnisDead", "Khi Boss Chết (Dead_RI)");

            EditorGUILayout.Space(2);
            EditorGUILayout.LabelField("Cạn Thanh Poise (3 Giai Đoạn Vỡ Thế)", EditorStyles.miniBoldLabel);
            DrawVolumeSlider("volRedIgnisPoiseBreak", "Poise 1: Tiếng Kim Loại Vỡ (WeakenRoutineRI)");
            DrawVolumeSlider("volRedIgnisWeakenKneel", "Poise 2: Tiếng Quỳ Xuống (WeakenFrontRI)");
            DrawVolumeSlider("volRedIgnisWeakenStandUp", "Poise 3: Câu Thoại Đứng Dậy (WeakenBackRI)");

            EditorGUILayout.Space(2);
            EditorGUILayout.LabelField("Kỹ Năng Chiến Đấu (Skills)", EditorStyles.miniBoldLabel);
            DrawVolumeSlider("volRedIgnisSkill1", "Chiêu 1: Chém Dọc Phóng Kiếm Khí (Skill1_RI)");
            DrawVolumeSlider("volRedIgnisSkill2", "Chiêu 2: Chém Ngang Phóng Kiếm Khí (Skill2_RI)");
            DrawVolumeSlider("volRedIgnisFireSlash", "Hiệu Ứng Lửa Bay Chiêu 1 & 2 (FireSlashRI)");
            DrawVolumeSlider("volRedIgnisSkill3Start", "Chiêu 3: Nhảy Bật Lên (Skill3_Start_RI)");
            DrawVolumeSlider("volRedIgnisSkill3End", "Chiêu 3: Chém Dậm Đất (Skill3_End_RI)");
            DrawVolumeSlider("volRedIgnisSkill4Hit1", "Chiêu 4 - Đòn 1 (Skill4_1_RI)");
            DrawVolumeSlider("volRedIgnisSkill4Hit2", "Chiêu 4 - Đòn 2 (Skill4_2_RI)");
            DrawVolumeSlider("volRedIgnisSkill4Hit3", "Chiêu 4 - Đòn 3 (Skill4_3_RI)");
            DrawVolumeSlider("volRedIgnisSkill4Hit4", "Chiêu 4 - Đòn 4 (Skill4_4_RI)");
            DrawVolumeSlider("volRedIgnisSkill5", "Chiêu 5: Kỹ Năng 5 (Skill5_RI)");

            EditorGUILayout.Space(4);
            GUI.backgroundColor = new Color(1.0f, 0.55f, 0.35f);
            if (GUILayout.Button("🔥 Tự Động Nạp 16 Clip Red Ignis Từ Assets/Audio/Boss/RedIgnis", GUILayout.Height(24)))
            {
                AssignRedIgnisClips(serializedObject);
            }
            GUI.backgroundColor = Color.white;

            EditorGUI.indentLevel--;
            EditorGUILayout.Space(4);
        }

        // =====================================================================
        // 11. BOSS DARKNESS IGNIS (DARKNESS IGNIS SFX)
        // =====================================================================
        DrawSectionHeader(ref foldoutDarknessIgnis, "🟣 11. BOSS DARKNESS IGNIS (DARKNESS IGNIS SFX)", new Color(0.62f, 0.35f, 0.95f));
        if (foldoutDarknessIgnis)
        {
            EditorGUI.indentLevel++;
            EditorGUILayout.LabelField("Di Chuyển, Poise & Kết Liễu", EditorStyles.miniBoldLabel);
            DrawVolumeSlider("volDarknessIgnisWalk", "Bước Chân Di Chuyển (Walk_DI)");
            DrawIntervalSlider("darknessIgnisWalkFootstepInterval", "Nhịp Bước Chân Nếu File Ngắn (Walk Interval - s)", 0.2f, 2.0f);
            DrawVolumeSlider("volDarknessIgnisPoiseBreak", "Poise 1: Tiếng Kim Loại Vỡ (WeakenRoutineDI)");
            DrawVolumeSlider("volDarknessIgnisWeakenKneel", "Poise 2: Tiếng Quỳ Xuống (WeakenFrontDI)");
            DrawVolumeSlider("volDarknessIgnisWeakenStandUp", "Poise 3: Câu Thoại Đứng Dậy (WeakenBackDI)");
            DrawVolumeSlider("volDarknessIgnisDead", "Khi Boss Chết (Dead_DI)");

            EditorGUILayout.Space(2);
            EditorGUILayout.LabelField("5 Kỹ Năng Chiến Đấu (5 Skills)", EditorStyles.miniBoldLabel);
            DrawVolumeSlider("volDarknessIgnisSkill1", "Chiêu 1: Chém Ngang Phóng Sóng (Skill1_DI)");
            DrawVolumeSlider("volDarknessIgnisFireSlash", "Chiêu 1: Lửa Bay Ra (FireSlashRI)");
            DrawVolumeSlider("volDarknessIgnisSkill2Start", "Chiêu 2: Nhảy Bật Lên (Skill2_Start_DI)");
            DrawVolumeSlider("volDarknessIgnisSkill2End", "Chiêu 2: Đáp Xuống Chém (Skill2_End_DI)");
            DrawVolumeSlider("volDarknessIgnisSkill3Hit1", "Chiêu 3 - Đòn 1 (Skill3_1_DI)");
            DrawVolumeSlider("volDarknessIgnisSkill3Hit2", "Chiêu 3 - Đòn 2 (Skill3_2_DI)");
            DrawVolumeSlider("volDarknessIgnisSkill3Hit3", "Chiêu 3 - Đòn 3 (Skill3_3_DI)");
            DrawVolumeSlider("volDarknessIgnisSkill4Start", "Chiêu 4: Biến Mất Dịch Chuyển (Skill4_Start_DI)");
            DrawVolumeSlider("volDarknessIgnisSkill4End", "Chiêu 4: Chém Cắm Kiếm (Skill4_End_DI)");
            DrawVolumeSlider("volDarknessIgnisSkill5", "Chiêu 5: Lướt Chém Cận Chiến (Skill5_DI)");

            EditorGUILayout.Space(4);
            GUI.backgroundColor = new Color(0.75f, 0.55f, 1.0f);
            if (GUILayout.Button("🟣 Tự Động Nạp 15 Clip Darkness Ignis Từ Assets/Audio/Boss/DarknessIgnis", GUILayout.Height(24)))
            {
                AssignDarknessIgnisClips(serializedObject);
            }
            GUI.backgroundColor = Color.white;

            EditorGUI.indentLevel--;
            EditorGUILayout.Space(4);
        }

        // =====================================================================
        // CÔNG CỤ RESET VỀ MẶC ĐỊNH
        // =====================================================================
        EditorGUILayout.Space(10);
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("🔄 Khôi Phục Toàn Bộ Về Mặc Định", GUILayout.Height(28)))
        {
            if (EditorUtility.DisplayDialog("Xác nhận", "Bạn có chắc chắn muốn đặt lại toàn bộ thanh trượt cân bằng âm lượng về giá trị mặc định chuẩn không?", "Đồng ý", "Hủy"))
            {
                Undo.RecordObject(am, "Reset Audio Balance Defaults");
                am.ResetSoundBalanceToDefaults();
                EditorUtility.SetDirty(am);
            }
        }
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.Space(8);

        // =====================================================================
        // 8. DANH SÁCH AUDIO CLIPS & PREFABS (ẨN MẶC ĐỊNH CHO GỌN)
        // =====================================================================
        DrawSectionHeader(ref foldoutClips, "📁 DANH SÁCH AUDIO CLIPS GỐC (ASSETS MAPPING)", new Color(0.5f, 0.5f, 0.5f));
        if (foldoutClips)
        {
            EditorGUI.indentLevel++;
            DrawDefaultInspectorExceptVolumes();
            EditorGUI.indentLevel--;
            EditorGUILayout.Space(4);
        }

        serializedObject.ApplyModifiedProperties();
    }

    private void DrawSectionHeader(ref bool foldout, string title, Color accentColor)
    {
        GUIStyle foldoutStyle = new GUIStyle(EditorStyles.foldout)
        {
            fontStyle = FontStyle.Bold,
            fontSize = 11
        };

        Rect rect = EditorGUILayout.GetControlRect();
        EditorGUI.DrawRect(new Rect(rect.x, rect.y, rect.width, rect.height), new Color(accentColor.r, accentColor.g, accentColor.b, 0.15f));
        foldout = EditorGUI.Foldout(rect, foldout, title, true, foldoutStyle);
    }

    private void DrawVolumeSlider(string propertyName, string label)
    {
        SerializedProperty prop = serializedObject.FindProperty(propertyName);
        if (prop != null)
        {
            EditorGUILayout.Slider(prop, 0f, 2f, new GUIContent(label));
        }
        else
        {
            EditorGUILayout.LabelField(label, $"[Property '{propertyName}' không tồn tại]");
        }
    }

    private void DrawIntervalSlider(string propertyName, string label, float min, float max)
    {
        SerializedProperty prop = serializedObject.FindProperty(propertyName);
        if (prop != null)
        {
            EditorGUILayout.Slider(prop, min, max, new GUIContent(label));
        }
        else
        {
            EditorGUILayout.LabelField(label, $"[Property '{propertyName}' không tồn tại]");
        }
    }

    private void DrawDefaultInspectorExceptVolumes()
    {
        SerializedProperty prop = serializedObject.GetIterator();
        bool enterChildren = true;
        while (prop.NextVisible(enterChildren))
        {
            enterChildren = false;
            // Bỏ qua script reference và các thuộc tính volume đã được vẽ ở trên
            if (prop.name == "m_Script" || 
                prop.name == "masterVolume" || 
                prop.name == "bgmVolume" || 
                prop.name == "voiceVolume" || 
                prop.name == "sfxVolume" || 
                prop.name == "uiVolume" || 
                prop.name == "loadSavedSettingsOnStart" || 
                prop.name == "silenceGapMin" ||
                prop.name == "silenceGapMax" ||
                prop.name == "combatGracePeriod" ||
                prop.name == "defaultFadeDuration" ||
                prop.name.StartsWith("vol") ||
                prop.name.StartsWith("player") ||
                prop.name.StartsWith("monster") ||
                prop.name == "iceGolemWalkFootstepInterval" ||
                prop.name == "iceGolemIdleInterval" ||
                prop.name == "redIgnisWalkFootstepInterval" ||
                prop.name == "darknessIgnisWalkFootstepInterval")
            {
                continue;
            }

            EditorGUILayout.PropertyField(prop, true);
        }
    }

    /// <summary>
    /// Lưu các giá trị âm lượng đang điều chỉnh ở Runtime vào các file Prefab của dự án
    /// </summary>
    private static void SaveRuntimeVolumesToPrefabs(AudioManager runtimeAM)
    {
        string[] targetPaths = new string[]
        {
            "Assets/Prefabs/Audio/AudioManager.prefab",
            "Assets/Prefabs/Core/CoreSystems.prefab",
            "Assets/Resources/CoreSystems.prefab"
        };

        int savedCount = 0;
        foreach (string path in targetPaths)
        {
            if (!File.Exists(path)) continue;

            using (var editScope = new PrefabUtility.EditPrefabContentsScope(path))
            {
                GameObject root = editScope.prefabContentsRoot;
                AudioManager targetAM = root.GetComponentInChildren<AudioManager>();
                if (targetAM != null)
                {
                    Undo.RecordObject(targetAM, "Save Runtime Audio Volumes");
                    targetAM.CopyBalanceSettingsFrom(runtimeAM);
                    EditorUtility.SetDirty(targetAM);
                    savedCount++;
                }
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"<color=green>[AudioManagerEditor]</color> Đã lưu thành công thiết lập âm lượng vào {savedCount} Prefabs!");
        EditorUtility.DisplayDialog("Lưu Thành Công", $"Đã lưu toàn bộ thiết lập âm lượng hiện tại vào {savedCount} Prefab của dự án!\nKhi thoát Play Mode, các thiết lập mới vẫn sẽ được bảo toàn nguyên vẹn.", "Tuyệt vời");
    }

    private static void AssignIceGolemClips(SerializedObject so)
    {
        var mappings = new (string propName, string fileName)[]
        {
            ("iceGolemWalkClip", "Walk_IG"),
            ("iceGolemIdleClip", "Idle_IG"),
            ("iceGolemPoiseClip", "Poise_IG"),
            ("iceGolemPhase2Clip", "50%HP_IG"),
            ("iceGolemDeadClip", "Dead_IG"),
            ("iceGolemSkill1Clip", "Skill1_IG"),
            ("iceGolemSkill2Clip", "Skill2_IG"),
            ("iceGolemSkill3Clip", "Skill3_IG"),
            ("iceGolemSkill4StartClip", "Skill4_Start_IG"),
            ("iceGolemSkill4EndClip", "Skill4_End_IG"),
            ("iceGolemSkill5Clip", "Skill5_IG"),
            ("iceGolemSkill6Clip", "Skill6_IG"),
            ("iceGolemSkill7P1Clip", "IceBallP1IG"),
            ("iceGolemSkill7P2Clip", "IceBallP2IG"),
            ("iceGolemSkill7P3Clip", "IceBallP3IG")
        };

        AssignBossClipsFromFolder(so, "Assets/Audio/Boss/IceGolem", "Boss Ice Golem", mappings);
    }

    private static void AssignRedIgnisClips(SerializedObject so)
    {
        var mappings = new (string propName, string fileName)[]
        {
            ("redIgnisWalkClip", "Walk_RI"),
            ("redIgnisPhase2Clip", "50%HP_RI"),
            ("redIgnisPoiseBreakClip", "WeakenRoutineRI"),
            ("redIgnisWeakenKneelClip", "WeakenFrontRI"),
            ("redIgnisWeakenStandUpClip", "WeakenBackRI"),
            ("redIgnisSkill1Clip", "Skill1_RI"),
            ("redIgnisSkill2Clip", "Skill2_RI"),
            ("redIgnisFireSlashClip", "FireSlashRI"),
            ("redIgnisSkill3StartClip", "Skill3_Start_RI"),
            ("redIgnisSkill3EndClip", "Skill3_End_RI"),
            ("redIgnisSkill4Hit1Clip", "Skill4_1_RI"),
            ("redIgnisSkill4Hit2Clip", "Skill4_2_RI"),
            ("redIgnisSkill4Hit3Clip", "Skill4_3_RI"),
            ("redIgnisSkill4Hit4Clip", "Skill4_4_RI"),
            ("redIgnisSkill5Clip", "Skill5_RI"),
            ("redIgnisDeadClip", "Dead_RI")
        };

        AssignBossClipsFromFolder(so, "Assets/Audio/Boss/RedIgnis", "Boss Red Ignis", mappings);
    }

    private static void AssignDarknessIgnisClips(SerializedObject so)
    {
        var mappings = new (string propName, string fileName)[]
        {
            ("darknessIgnisWalkClip", "Walk_DI"),
            ("darknessIgnisPoiseBreakClip", "WeakenRoutineDI"),
            ("darknessIgnisWeakenKneelClip", "WeakenFrontDI"),
            ("darknessIgnisWeakenStandUpClip", "WeakenBackDI"),
            ("darknessIgnisSkill1Clip", "Skill1_DI"),
            ("darknessIgnisFireSlashClip", "FireSlashRI"),
            ("darknessIgnisSkill2StartClip", "Skill2_Start_DI"),
            ("darknessIgnisSkill2EndClip", "Skill2_End_DI"),
            ("darknessIgnisSkill3Hit1Clip", "Skill3_1_DI"),
            ("darknessIgnisSkill3Hit2Clip", "Skill3_2_DI"),
            ("darknessIgnisSkill3Hit3Clip", "Skill3_3_DI"),
            ("darknessIgnisSkill4StartClip", "Skill4_Start_DI"),
            ("darknessIgnisSkill4EndClip", "Skill4_End_DI"),
            ("darknessIgnisSkill5Clip", "Skill5_DI"),
            ("darknessIgnisDeadClip", "Dead_DI")
        };

        AssignBossClipsFromFolder(so, "Assets/Audio/Boss/DarknessIgnis", "Boss Darkness Ignis", mappings);
    }

    private static void AssignBossClipsFromFolder(SerializedObject so, string folderPath, string bossLabel, (string propName, string fileName)[] mappings)
    {
        int assignedCount = 0;
        string[] extensions = new string[] { ".mp3", ".wav", ".ogg" };

        foreach (var (propName, fileName) in mappings)
        {
            SerializedProperty prop = so.FindProperty(propName);
            if (prop == null) continue;

            AudioClip clip = null;
            foreach (string ext in extensions)
            {
                string path = $"{folderPath}/{fileName}{ext}";
                clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip != null) break;
            }

            if (clip != null)
            {
                prop.objectReferenceValue = clip;
                assignedCount++;
            }
            else
            {
                Debug.LogWarning($"[AudioManagerEditor] Không tìm thấy file âm thanh {bossLabel}: {folderPath}/{fileName}");
            }
        }

        so.ApplyModifiedProperties();
        Debug.Log($"<color=cyan>[AudioManagerEditor]</color> Đã tự động nạp {assignedCount}/{mappings.Length} âm thanh {bossLabel}.");
    }
}
#endif
