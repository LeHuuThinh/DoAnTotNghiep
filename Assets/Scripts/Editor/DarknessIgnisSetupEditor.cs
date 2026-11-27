#if UNITY_EDITOR
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using Unity.MLAgents;
using Unity.MLAgents.Policies;
using Unity.MLAgents.Actuators;
using InfiniteLabyrinth.UI;

namespace InfiniteLabyrinth.EditorTools
{
    /// <summary>
    /// Công cụ 1-Click Unity Editor cấu hình toàn diện cho Boss Darkness Ignis (IgnisTim):
    /// 1. Tự động sao chép và thiết lập hoạt ảnh IdleDI
    /// 2. Cấu hình Animator Controller (DarkNightAnimator.controller) với đầy đủ 4 hướng di chuyển, 4 kỹ năng chiến đấu & cái chết
    /// 3. Cấu hình Prefab Boss_DarknessIgnis (CharacterController, Health 1200 HP, DarknessIgnisController, Cloth Motion)
    /// 4. Gắn Thanh Máu World Space Souls-like (EnemyHealthBar) trên đầu Boss
    /// 5. Cấu hình ML-Agents (DarknessIgnisAgent, BehaviorParameters, DecisionRequester)
    /// 6. Thiết lập Đấu trường vô tận DarknessIgnisBattleArena
    /// </summary>
    [InitializeOnLoad]
    public static class DarknessIgnisSetupEditor
    {
        private const string PrefabPath = "Assets/Characters/Boss/IgnisTim/Boss_DarknessIgnis.prefab";
        private const string ControllerPath = "Assets/Characters/Boss/IgnisTim/DarkNightAnimator.controller";
        private const string AnimDir = "Assets/Characters/Boss/IgnisTim/Animation/Animation/";
        private const string HealthBarPrefabPath = "Assets/Prefabs/RPG/EnemyHealthBar.prefab";
        private const string PlayerPrefabPath = "Assets/Characters/Player/Player.prefab";

        [MenuItem("Infinite Labyrinth/Boss/Darkness Ignis/1. Cấu Hình Toàn Diện Darkness Ignis (1-Click)", false, 40)]
        public static void ExecuteFullSetupMenu()
        {
            ExecuteFullSetup(true);
        }

        [MenuItem("Infinite Labyrinth/Boss/Darkness Ignis/2. Cấu Hình ML-Agents Cho Boss Darkness Ignis (1-Click)", false, 41)]
        public static void SetupMLAgentsForBossMenu()
        {
            SetupMLAgentsForBoss(true);
        }

        [MenuItem("Infinite Labyrinth/Boss/Darkness Ignis/3. Thiết Lập Đấu Trường Tập Luyện (DarknessIgnisBattleArena)", false, 42)]
        public static void SetupBattleArenaMenu()
        {
            SetupBattleArena(true);
        }

        [MenuItem("Infinite Labyrinth/Boss/Darkness Ignis/4. Gắn Bot AI Cho Player (Phím B Bật/Tắt Sparring)", false, 43)]
        public static void AttachPlayerBotAIMenu()
        {
            AttachPlayerBotAI(true);
        }

        [MenuItem("Infinite Labyrinth/Boss/Darkness Ignis/5. Cấu Hình Hắc Hỏa Kiếm Tím Đen (DarknessIgnis_Sword_Flame)", false, 44)]
        public static void SetupDarknessSwordFlameMenu()
        {
            SetupDarknessSwordFlame(true);
        }

        [InitializeOnLoadMethod]
        private static void AutoCheckAndSetup()
        {
            EditorApplication.delayCall += () =>
            {
                if (!File.Exists(PrefabPath)) return;
                SetupMLAgentsForBoss(false);
                SetupBattleArena(false);
                AttachPlayerBotAI(false);
                SetupDarknessSwordFlame(false);
            };
        }

        public static void ExecuteFullSetup(bool showDialog = false)
        {
            Debug.Log("<color=purple>[Darkness Ignis Setup]</color> === BẮT ĐẦU CẤU HÌNH TOÀN DIỆN DARKNESS IGNIS ===");

            // 1. Chuẩn bị clip IdleDI
            EnsureIdleClip();

            // 2. Cấu hình Animator Controller
            SetupAnimatorController();

            // 3. Cấu hình Prefab Boss_DarknessIgnis và Scene Instance
            SetupBossPrefabAndInstance();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("<color=green>[Darkness Ignis Setup] HOÀN TẤT 100%! Đã cấu hình xong: Animator Controller, Locomotion 4 hướng, 3 Kỹ năng, Health (1200 HP), Thanh máu World Space & Cloth Motion!</color>");

            if (showDialog)
            {
                EditorUtility.DisplayDialog(
                    "Cấu Hình Hoàn Tất (Darkness Ignis)",
                    "Đã cấu hình thành công Boss Darkness Ignis:\n\n" +
                    "1. Animator: DarkNightAnimator.controller (IdleDI, WalkDN, WalkBackDI, WalkLeftDI, WalkRightDI, HorizontalSlashDI, JumpAttackDI, ComboAttackDI, DeadDI)\n" +
                    "2. Controller: DarknessIgnisController (Locomotion, 3 Skills, Timing Mixup, KHÔNG kích hoạt 50% HP)\n" +
                    "3. Thanh Máu: Health (1200 HP, 25 Def) & Thanh Máu World Space (EnemyHealthBar)\n" +
                    "4. Vật lý Áo choàng & Tóc: DarknessIgnisClothMotion (11 SpringBones, 16 Colliders)\n\n" +
                    "Kiểm tra ngay trên Prefab: " + PrefabPath,
                    "Tuyệt vời!"
                );
            }
        }

        private static void EnsureIdleClip()
        {
            string idlePath = AnimDir + "IdleDI.anim";
            if (!File.Exists(idlePath))
            {
                string srcIdle = "Assets/Characters/Boss/IgnisDo/animation/Animation/IdleRI.anim";
                if (File.Exists(srcIdle))
                {
                    AssetDatabase.CopyAsset(srcIdle, idlePath);
                    AssetDatabase.ImportAsset(idlePath);
                    Debug.Log($"<color=cyan>[Darkness Ignis Setup]</color> Đã tạo {idlePath} từ {srcIdle}");
                }
            }
        }

        public static void SetupAnimatorController()
        {
            // Tải hoặc tạo AnimatorController
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            }

            // Xóa hết layer cũ để dựng lại từ đầu cho chuẩn xác
            while (controller.layers.Length > 0)
            {
                controller.RemoveLayer(0);
            }

            // Tạo Base Layer mới
            controller.AddLayer("Base Layer");
            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            sm.entryPosition = new Vector3(50, 100, 0);
            sm.anyStatePosition = new Vector3(550, -120, 0);

            // 1. Đảm bảo các Parameters
            EnsureParameter(controller, "MoveType", AnimatorControllerParameterType.Int);
            EnsureParameter(controller, "Speed", AnimatorControllerParameterType.Float);
            EnsureParameter(controller, "WalkSpeed", AnimatorControllerParameterType.Float, 1f);
            EnsureParameter(controller, "MoveX", AnimatorControllerParameterType.Float);
            EnsureParameter(controller, "MoveZ", AnimatorControllerParameterType.Float);
            EnsureParameter(controller, "HorizontalSlash", AnimatorControllerParameterType.Trigger);
            EnsureParameter(controller, "JumpAttack", AnimatorControllerParameterType.Trigger);
            EnsureParameter(controller, "ComboAttack", AnimatorControllerParameterType.Trigger);
            EnsureParameter(controller, "TeleportSlash", AnimatorControllerParameterType.Trigger);
            EnsureParameter(controller, "AttackSlash", AnimatorControllerParameterType.Trigger);
            EnsureParameter(controller, "Dead", AnimatorControllerParameterType.Trigger);
            EnsureParameter(controller, "Weaken", AnimatorControllerParameterType.Trigger);

            // 2. Tải Animation Clips
            AnimationClip clipIdle = AssetDatabase.LoadAssetAtPath<AnimationClip>(AnimDir + "IdleDI.anim");
            AnimationClip clipWalkDN = AssetDatabase.LoadAssetAtPath<AnimationClip>(AnimDir + "WalkDN.anim");
            AnimationClip clipWalkBack = AssetDatabase.LoadAssetAtPath<AnimationClip>(AnimDir + "WalkBackDI.anim");
            AnimationClip clipWalkLeft = AssetDatabase.LoadAssetAtPath<AnimationClip>(AnimDir + "WalkLeftDI.anim");
            AnimationClip clipWalkRight = AssetDatabase.LoadAssetAtPath<AnimationClip>(AnimDir + "WalkRightDI.anim");
            AnimationClip clipHorizontalSlash = AssetDatabase.LoadAssetAtPath<AnimationClip>(AnimDir + "HorizontalSlashDI.anim");
            AnimationClip clipJumpAttack = AssetDatabase.LoadAssetAtPath<AnimationClip>(AnimDir + "JumpAttackDI.anim");
            AnimationClip clipComboAttack = AssetDatabase.LoadAssetAtPath<AnimationClip>(AnimDir + "ComboAttackDI.anim");
            AnimationClip clipTeleportSlash = AssetDatabase.LoadAssetAtPath<AnimationClip>(AnimDir + "TeleportSlash.anim");
            AnimationClip clipAttackSlash = AssetDatabase.LoadAssetAtPath<AnimationClip>(AnimDir + "AttackSlashDI.anim");
            AnimationClip clipDead = AssetDatabase.LoadAssetAtPath<AnimationClip>(AnimDir + "DeadDI.anim");
            AnimationClip clipWeakenFront = AssetDatabase.LoadAssetAtPath<AnimationClip>(AnimDir + "WeakenFrontDI.anim");
            AnimationClip clipWeakenBack = AssetDatabase.LoadAssetAtPath<AnimationClip>(AnimDir + "WeakenBackDI.anim");

            // 3. Tạo các States
            AnimatorState stateIdle = sm.AddState("IdleDI", new Vector3(300, 100, 0));
            stateIdle.motion = clipIdle;
            sm.defaultState = stateIdle;

            AnimatorState stateWalkDN = sm.AddState("WalkDN", new Vector3(300, -20, 0));
            stateWalkDN.motion = clipWalkDN;
            stateWalkDN.speedParameterActive = true;
            stateWalkDN.speedParameter = "WalkSpeed";

            AnimatorState stateWalkBack = sm.AddState("WalkBackDI", new Vector3(300, 220, 0));
            stateWalkBack.motion = clipWalkBack;
            stateWalkBack.speedParameterActive = true;
            stateWalkBack.speedParameter = "WalkSpeed";

            AnimatorState stateWalkLeft = sm.AddState("WalkLeftDI", new Vector3(60, 100, 0));
            stateWalkLeft.motion = clipWalkLeft;
            stateWalkLeft.speedParameterActive = true;
            stateWalkLeft.speedParameter = "WalkSpeed";

            AnimatorState stateWalkRight = sm.AddState("WalkRightDI", new Vector3(540, 100, 0));
            stateWalkRight.motion = clipWalkRight;
            stateWalkRight.speedParameterActive = true;
            stateWalkRight.speedParameter = "WalkSpeed";

            AnimatorState stateHorizontalSlash = sm.AddState("HorizontalSlashDI", new Vector3(800, -40, 0));
            stateHorizontalSlash.motion = clipHorizontalSlash;

            AnimatorState stateJumpAttack = sm.AddState("JumpAttackDI", new Vector3(800, 40, 0));
            stateJumpAttack.motion = clipJumpAttack;

            AnimatorState stateComboAttack = sm.AddState("ComboAttackDI", new Vector3(800, 120, 0));
            stateComboAttack.motion = clipComboAttack;

            AnimatorState stateDead = sm.AddState("DeadDI", new Vector3(800, 200, 0));
            stateDead.motion = clipDead;

            AnimatorState stateTeleportSlash = sm.AddState("TeleportSlashDI", new Vector3(800, 280, 0));
            stateTeleportSlash.motion = clipTeleportSlash;

            AnimatorState stateAttackSlash = sm.AddState("AttackSlashDI", new Vector3(800, 360, 0));
            stateAttackSlash.motion = clipAttackSlash;

            AnimatorState stateWeakenFront = sm.AddState("WeakenFrontDI", new Vector3(800, 440, 0));
            stateWeakenFront.motion = clipWeakenFront;

            AnimatorState stateWeakenBack = sm.AddState("WeakenBackDI", new Vector3(800, 520, 0));
            stateWeakenBack.motion = clipWeakenBack;

            // 4. Locomotion Transitions (MoveType: 0 = Idle, 1 = Tới, 2 = Lùi, 3 = Trái, 4 = Phải)
            AddTransition(stateIdle, stateWalkDN, "MoveType", AnimatorConditionMode.Equals, 1, 0.10f, false);
            AddTransition(stateWalkDN, stateIdle, "MoveType", AnimatorConditionMode.Equals, 0, 0.10f, false);

            AddTransition(stateIdle, stateWalkBack, "MoveType", AnimatorConditionMode.Equals, 2, 0.10f, false);
            AddTransition(stateWalkBack, stateIdle, "MoveType", AnimatorConditionMode.Equals, 0, 0.10f, false);

            AddTransition(stateIdle, stateWalkLeft, "MoveType", AnimatorConditionMode.Equals, 3, 0.10f, false);
            AddTransition(stateWalkLeft, stateIdle, "MoveType", AnimatorConditionMode.Equals, 0, 0.10f, false);

            AddTransition(stateIdle, stateWalkRight, "MoveType", AnimatorConditionMode.Equals, 4, 0.10f, false);
            AddTransition(stateWalkRight, stateIdle, "MoveType", AnimatorConditionMode.Equals, 0, 0.10f, false);

            // Chuyển hướng trực tiếp giữa các hướng đi bộ
            AddTransition(stateWalkDN, stateWalkBack, "MoveType", AnimatorConditionMode.Equals, 2, 0.10f, false);
            AddTransition(stateWalkDN, stateWalkLeft, "MoveType", AnimatorConditionMode.Equals, 3, 0.10f, false);
            AddTransition(stateWalkDN, stateWalkRight, "MoveType", AnimatorConditionMode.Equals, 4, 0.10f, false);

            AddTransition(stateWalkBack, stateWalkDN, "MoveType", AnimatorConditionMode.Equals, 1, 0.10f, false);
            AddTransition(stateWalkBack, stateWalkLeft, "MoveType", AnimatorConditionMode.Equals, 3, 0.10f, false);
            AddTransition(stateWalkBack, stateWalkRight, "MoveType", AnimatorConditionMode.Equals, 4, 0.10f, false);

            AddTransition(stateWalkLeft, stateWalkDN, "MoveType", AnimatorConditionMode.Equals, 1, 0.10f, false);
            AddTransition(stateWalkLeft, stateWalkBack, "MoveType", AnimatorConditionMode.Equals, 2, 0.10f, false);
            AddTransition(stateWalkLeft, stateWalkRight, "MoveType", AnimatorConditionMode.Equals, 4, 0.10f, false);

            AddTransition(stateWalkRight, stateWalkDN, "MoveType", AnimatorConditionMode.Equals, 1, 0.10f, false);
            AddTransition(stateWalkRight, stateWalkBack, "MoveType", AnimatorConditionMode.Equals, 2, 0.10f, false);
            AddTransition(stateWalkRight, stateWalkLeft, "MoveType", AnimatorConditionMode.Equals, 3, 0.10f, false);

            // 5. AnyState Attacks & Dead
            AddAnyStateTrigger(sm, stateHorizontalSlash, "HorizontalSlash", 0.08f);
            AddReturnToIdle(stateHorizontalSlash, stateIdle, 0.85f, 0.2f);

            AddAnyStateTrigger(sm, stateJumpAttack, "JumpAttack", 0.08f);
            AddReturnToIdle(stateJumpAttack, stateIdle, 0.88f, 0.2f);

            AddAnyStateTrigger(sm, stateComboAttack, "ComboAttack", 0.08f);
            AddReturnToIdle(stateComboAttack, stateIdle, 0.90f, 0.2f);

            AddAnyStateTrigger(sm, stateTeleportSlash, "TeleportSlash", 0.08f);
            AddReturnToIdle(stateTeleportSlash, stateIdle, 0.88f, 0.2f);

            AddAnyStateTrigger(sm, stateAttackSlash, "AttackSlash", 0.08f);
            AddReturnToIdle(stateAttackSlash, stateIdle, 0.88f, 0.2f);

            AddAnyStateTrigger(sm, stateDead, "Dead", 0.10f);

            AddAnyStateTrigger(sm, stateWeakenFront, "Weaken", 0.08f);
            AddReturnToIdle(stateWeakenFront, stateWeakenBack, 0.96f, 0.15f);
            AddReturnToIdle(stateWeakenBack, stateIdle, 0.95f, 0.2f);

            EditorUtility.SetDirty(controller);
            Debug.Log("<color=cyan>[Darkness Ignis Setup] Đã cấu hình xong DarkNightAnimator.controller!</color>");
        }

        public static void SetupBossPrefabAndInstance()
        {
            string vfxDir = "Assets/Characters/Boss/IgnisDo/VFX/";
            string timVfxDir = "Assets/Characters/Boss/IgnisTim/VFX/";
            GameObject horizSlash = AssetDatabase.LoadAssetAtPath<GameObject>(timVfxDir + "SlashSkill1.prefab");
            if (horizSlash == null) horizSlash = AssetDatabase.LoadAssetAtPath<GameObject>(vfxDir + "Ignis_Slash_Horizontal.prefab");
            GameObject impactSlash = AssetDatabase.LoadAssetAtPath<GameObject>(vfxDir + "Ignis_Slash_Impact.prefab");
            GameObject jumpImpact = AssetDatabase.LoadAssetAtPath<GameObject>(vfxDir + "Ignis_Jump_Impact.prefab");
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            GameObject healthBarPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(HealthBarPrefabPath);

            // 1. Cấu hình trên Prefab
            GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
            if (root != null)
            {
                try
                {
                    ConfigureDarknessIgnisObject(root, controller, horizSlash, impactSlash, jumpImpact, healthBarPrefab);
                    DarknessIgnisClothMotion.ConfigureClothRig(root, applyPresetValues: true);
                    PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                    Debug.Log("<color=cyan>[Darkness Ignis Setup] Đã cấu hình Boss_DarknessIgnis.prefab thành công!</color>");
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            // 2. Cấu hình Scene Instance nếu có trong Scene
            GameObject sceneBoss = GameObject.Find("Boss_DarknessIgnis");
            if (sceneBoss != null)
            {
                ConfigureDarknessIgnisObject(sceneBoss, controller, horizSlash, impactSlash, jumpImpact, healthBarPrefab);
                DarknessIgnisClothMotion.ConfigureClothRig(sceneBoss, applyPresetValues: true);
                EditorUtility.SetDirty(sceneBoss);
                Debug.Log("<color=cyan>[Darkness Ignis Setup] Đã cấu hình Boss_DarknessIgnis trong Scene hiện tại thành công!</color>");
            }
        }

        private static void ConfigureDarknessIgnisObject(
            GameObject go,
            AnimatorController controller,
            GameObject horizSlash,
            GameObject impactSlash,
            GameObject jumpImpact,
            GameObject healthBarPrefab)
        {
            go.tag = "Enemy";
            int enemyLayer = LayerMask.NameToLayer("Enemy");
            if (enemyLayer != -1) go.layer = enemyLayer;

            // 1. Gỡ bỏ Animator thừa trên cha nếu có
            Animator parentAnim = go.GetComponent<Animator>();
            if (parentAnim != null)
            {
                UnityEngine.Object.DestroyImmediate(parentAnim, true);
            }

            // 2. Đảm bảo Animator nằm trên con IgnisTim
            Transform childIgnisTim = go.transform.Find("IgnisTim");
            if (childIgnisTim == null)
            {
                var childAnimCheck = go.GetComponentInChildren<Animator>();
                if (childAnimCheck != null && childAnimCheck.gameObject != go) childIgnisTim = childAnimCheck.transform;
            }

            if (childIgnisTim != null)
            {
                Animator childAnim = childIgnisTim.GetComponent<Animator>();
                if (childAnim == null) childAnim = childIgnisTim.gameObject.AddComponent<Animator>();
                if (controller != null) childAnim.runtimeAnimatorController = controller;
                childAnim.applyRootMotion = false;
                childAnim.enabled = true;
            }

            // 3. Gỡ bỏ colliders thừa trên root
            CapsuleCollider extraCap = go.GetComponent<CapsuleCollider>();
            if (extraCap != null) UnityEngine.Object.DestroyImmediate(extraCap, true);

            BoxCollider extraBox = go.GetComponent<BoxCollider>();
            if (extraBox != null) UnityEngine.Object.DestroyImmediate(extraBox, true);

            // 4. CharacterController chuẩn kích thước scale 2.0 (World height: 2.9m, radius: 0.7m)
            CharacterController cc = go.GetComponent<CharacterController>();
            if (cc == null) cc = go.AddComponent<CharacterController>();
            cc.center = new Vector3(0f, 0.725f, 0f);
            cc.height = 1.45f;
            cc.radius = 0.35f;
            cc.stepOffset = 0.3f;
            cc.skinWidth = 0.08f;

            // 5. SlashSpawnPoint
            Transform spawnPoint = go.transform.Find("SlashSpawnPoint");
            if (spawnPoint == null)
            {
                GameObject spGo = new GameObject("SlashSpawnPoint");
                spGo.transform.SetParent(go.transform, false);
                spawnPoint = spGo.transform;
            }
            spawnPoint.localPosition = new Vector3(0.08f, 0.75f, 0.70f);
            spawnPoint.localScale = Vector3.one;

            // 6. Health Component (1200 HP, 25 Def)
            Health health = go.GetComponent<Health>();
            if (health == null) health = go.AddComponent<Health>();

            var maxHpF = typeof(Health).GetField("maxHealth", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public);
            if (maxHpF != null) maxHpF.SetValue(health, 1200f);

            var curHpF = typeof(Health).GetField("currentHealth", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public);
            if (curHpF != null) curHpF.SetValue(health, 1200f);

            var baseHpF = typeof(Health).GetField("baseMaxHealth", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public);
            if (baseHpF != null) baseHpF.SetValue(health, 1200f);

            health.SetBaseDefense(25f);

            // 7. DarknessIgnisController Component
            DarknessIgnisController bossCtrl = go.GetComponent<DarknessIgnisController>();
            if (bossCtrl == null) bossCtrl = go.AddComponent<DarknessIgnisController>();

            SerializedObject so = new SerializedObject(bossCtrl);
            so.Update();

            SetDefaultFloatIfUnset(so, "bossMaxHealth", 1200f);
            SetDefaultFloatIfUnset(so, "bossDefense", 25f);
            SetDefaultFloatIfUnset(so, "maxPoise", 400f);
            SetDefaultFloatIfUnset(so, "currentPoise", 400f);
            SetDefaultFloatIfUnset(so, "weakenFrontDuration", 4.27f);
            SetDefaultFloatIfUnset(so, "weakenBackDuration", 3.63f);
            SetDefaultFloatIfUnset(so, "moveSpeed", 4.2f);
            SetDefaultFloatIfUnset(so, "backwardSpeed", 1.8f);
            SetDefaultFloatIfUnset(so, "strafeSpeed", 1.9f);
            so.FindProperty("alwaysFacePlayer").boolValue = true;
            so.FindProperty("autoFindPlayer").boolValue = true;
            SetDefaultFloatIfUnset(so, "gravity", -20f);
            SetDefaultFloatIfUnset(so, "groundedGravity", -5f);

            // Kỹ năng 1: HorizontalSlashDI
            SetDefaultFloatIfUnset(so, "horizontalSlashDamage", 50f);
            SetDefaultFloatIfUnset(so, "horizontalSlashCooldown", 10.0f);
            SetDefaultFloatIfUnset(so, "horizontalSlashDelay", 0.40f);
            SetDefaultFloatIfUnset(so, "horizontalSlashProjectileSpeed", 20f);
            SetDefaultFloatIfUnset(so, "horizontalSlashTiltAngle", 0f);
            SetDefaultFloatIfUnset(so, "horizontalSlashTotalDuration", 1.6f);
            if (horizSlash != null) so.FindProperty("horizontalSlashPrefab").objectReferenceValue = horizSlash;
            if (impactSlash != null) so.FindProperty("horizontalSlashImpactVfxPrefab").objectReferenceValue = impactSlash;

            // Kỹ năng 2: JumpAttackDI
            SetDefaultFloatIfUnset(so, "jumpAttackDamage", 80f);
            SetDefaultFloatIfUnset(so, "jumpAttackCooldown", 12.0f);
            SetDefaultFloatIfUnset(so, "jumpAttackWindupDelay", 0.25f);
            SetDefaultFloatIfUnset(so, "jumpAttackLeapDuration", 0.85f);
            SetDefaultFloatIfUnset(so, "jumpLeapSpeed", 12.0f);
            SetDefaultFloatIfUnset(so, "jumpLeapDistance", 25.0f);
            SetDefaultFloatIfUnset(so, "jumpAttackMinDistance", 10.0f);
            SetDefaultFloatIfUnset(so, "jumpStopOffset", 1.3f);
            SetDefaultFloatIfUnset(so, "jumpAttackApexHeight", 1.8f);
            SetDefaultFloatIfUnset(so, "jumpAttackRadius", 2.4f);
            SetDefaultFloatIfUnset(so, "jumpAttackFacingOffset", 0f);
            SetDefaultFloatIfUnset(so, "jumpAttackRecoveryDuration", 0.85f);
            if (jumpImpact != null) so.FindProperty("jumpImpactVfxPrefab").objectReferenceValue = jumpImpact;

            // Kỹ năng 3: ComboAttackDI
            SetDefaultFloatIfUnset(so, "comboHitDamage", 35f);
            SetDefaultFloatIfUnset(so, "comboAttackCooldown", 10.0f);
            SetDefaultFloatIfUnset(so, "comboLungeDistance", 0.55f);
            SetDefaultFloatIfUnset(so, "comboHitRadius", 3.2f);
            SetDefaultFloatIfUnset(so, "comboAttackFacingOffset", 0f);
            SetDefaultFloatIfUnset(so, "weakenFrontFacingOffset", 20f);
            SetDefaultFloatIfUnset(so, "weakenBackFacingOffset", 20f);
            SetDefaultFloatIfUnset(so, "comboAttackReach", 2.4f);
            SetDefaultFloatIfUnset(so, "comboAttackMaxAngle", 65f);
            SetDefaultFloatIfUnset(so, "comboRecoveryDuration", 0.90f);

            // Tìm weapon socket
            Transform weaponSocketTransform = null;
            Transform[] allChildren = go.GetComponentsInChildren<Transform>(true);
            foreach (var c in allChildren)
            {
                if (c.name == "KiemTim" || c.name == "Hand_R_Weapon")
                {
                    weaponSocketTransform = c;
                    so.FindProperty("weaponSocket").objectReferenceValue = c;
                    break;
                }
            }

            so.ApplyModifiedProperties();

            // 8. Cấu hình Thanh Máu World Space (EnemyHealthBar) trên đầu Boss
            ConfigureBossHealthBarUI(go, healthBarPrefab);
        }

        private static void ConfigureBossHealthBarUI(GameObject bossRoot, GameObject healthBarPrefab)
        {
            if (healthBarPrefab == null) return;

            Transform existingBar = bossRoot.transform.Find("EnemyHealthBar");
            GameObject barObj = null;

            if (existingBar == null)
            {
                barObj = (GameObject)PrefabUtility.InstantiatePrefab(healthBarPrefab, bossRoot.transform);
                barObj.name = "EnemyHealthBar";
            }
            else
            {
                barObj = existingBar.gameObject;
            }

            if (barObj != null)
            {
                // Cân chỉnh độ cao thanh máu trên đầu Boss (Scale 2.0 -> heightOffset ~2.85m)
                EnemyHealthBarUI barUI = barObj.GetComponent<EnemyHealthBarUI>();
                if (barUI != null)
                {
                    SerializedObject soBar = new SerializedObject(barUI);
                    soBar.Update();
                    SerializedProperty pHeight = soBar.FindProperty("heightOffset");
                    if (pHeight != null) pHeight.floatValue = 2.85f;
                    SerializedProperty pHideFull = soBar.FindProperty("hideWhenFullHealth");
                    if (pHideFull != null) pHideFull.boolValue = false; // Luôn hiển thị thanh máu Boss khi nhìn thấy
                    soBar.ApplyModifiedProperties();
                }

                // Đặt local position an toàn
                barObj.transform.localPosition = new Vector3(0f, 1.45f, 0f);
                barObj.transform.localRotation = Quaternion.identity;
                barObj.transform.localScale = Vector3.one * 0.01f; // Chuẩn World Space UI
            }
        }

        private static void SetDefaultFloatIfUnset(SerializedObject so, string propName, float defaultVal)
        {
            var p = so.FindProperty(propName);
            if (p != null && Mathf.Abs(p.floatValue) < 0.0001f)
            {
                p.floatValue = defaultVal;
            }
        }

        private static void EnsureParameter(AnimatorController controller, string name, AnimatorControllerParameterType type, float defaultFloat = 0f)
        {
            foreach (var p in controller.parameters)
            {
                if (p.name == name) return;
            }
            controller.AddParameter(new AnimatorControllerParameter
            {
                name = name,
                type = type,
                defaultFloat = defaultFloat
            });
        }

        private static void AddTransition(AnimatorState src, AnimatorState dst, string paramName, AnimatorConditionMode mode, float threshold, float duration, bool hasExitTime)
        {
            var trans = src.AddTransition(dst);
            trans.hasExitTime = hasExitTime;
            trans.duration = duration;
            trans.AddCondition(mode, threshold, paramName);
        }

        private static void AddAnyStateTrigger(AnimatorStateMachine sm, AnimatorState dst, string triggerName, float duration)
        {
            var trans = sm.AddAnyStateTransition(dst);
            trans.hasExitTime = false;
            trans.duration = duration;
            trans.canTransitionToSelf = false;
            trans.AddCondition(AnimatorConditionMode.If, 0, triggerName);
        }

        private static void AddReturnToIdle(AnimatorState attackState, AnimatorState idleState, float exitTime, float duration)
        {
            var trans = attackState.AddTransition(idleState);
            trans.hasExitTime = true;
            trans.exitTime = exitTime;
            trans.duration = duration;
        }

        /// <summary>
        /// Cấu hình ML-Agents trên Prefab Boss_DarknessIgnis và Scene Instance nếu có
        /// </summary>
        public static void SetupMLAgentsForBoss(bool showDialog)
        {
            if (!File.Exists(PrefabPath))
            {
                if (showDialog) EditorUtility.DisplayDialog("Lỗi", $"Không tìm thấy Prefab tại: {PrefabPath}", "OK");
                return;
            }

            // 1. Cấu hình trên Prefab
            GameObject prefab = PrefabUtility.LoadPrefabContents(PrefabPath);
            if (prefab != null)
            {
                ConfigureBossMLAgentsComponents(prefab);
                PrefabUtility.SaveAsPrefabAsset(prefab, PrefabPath);
                PrefabUtility.UnloadPrefabContents(prefab);
            }

            // 2. Cấu hình trên Scene Instance nếu có trong Scene hiện tại
            GameObject sceneBoss = GameObject.Find("Boss_DarknessIgnis");
            if (sceneBoss == null) sceneBoss = GameObject.Find("Boss_DarkNight");
            if (sceneBoss != null)
            {
                ConfigureBossMLAgentsComponents(sceneBoss);
            }

            Debug.Log("<color=green>[Darkness Ignis ML Setup] Đã cấu hình thành công ML-Agents cho Boss Darkness Ignis!</color>");

            if (showDialog)
            {
                EditorUtility.DisplayDialog(
                    "Cấu Hình ML-Agents Hoàn Tất (Darkness Ignis)",
                    "Đã cấu hình thành công ML-Agents cho Boss Darkness Ignis:\n\n" +
                    "- Component DarknessIgnisAgent (Souls-like Duelist Reinforcement Learning)\n" +
                    "- Component BehaviorParameters (Behavior: DarknessIgnisSoulsAI, Vector Obs: 29, Discrete Actions: [5, 6, 2])\n" +
                    "- Component DecisionRequester (Decision Period: 5, TakeActions: true)\n\n" +
                    "Prefab đã được lưu tại: " + PrefabPath,
                    "Tuyệt vời!"
                );
            }
        }

        private static void ConfigureBossMLAgentsComponents(GameObject go)
        {
            // Dọn dẹp các BehaviorParameters trùng lặp cũ
            BehaviorParameters[] allParams = go.GetComponents<BehaviorParameters>();
            for (int i = 1; i < allParams.Length; i++)
            {
                if (allParams[i] != null) Undo.DestroyObjectImmediate(allParams[i]);
            }

            // Dọn dẹp các component Agent cũ nếu không phải DarknessIgnisAgent
            Agent[] oldAgents = go.GetComponents<Agent>();
            foreach (var a in oldAgents)
            {
                if (a != null && !(a is DarknessIgnisAgent))
                {
                    Undo.DestroyObjectImmediate(a);
                }
            }

            // 1. DarknessIgnisAgent
            var agent = go.GetComponent<DarknessIgnisAgent>();
            if (agent == null) agent = Undo.AddComponent<DarknessIgnisAgent>(go);

            // 2. BehaviorParameters
            var behaviorParams = go.GetComponent<BehaviorParameters>();
            if (behaviorParams == null) behaviorParams = Undo.AddComponent<BehaviorParameters>(go);

            behaviorParams.BehaviorName = "DarknessIgnisSoulsAI";
            behaviorParams.BrainParameters.VectorObservationSize = 29;
            behaviorParams.BrainParameters.NumStackedVectorObservations = 1;
            behaviorParams.BrainParameters.ActionSpec = ActionSpec.MakeDiscrete(new int[] { 5, 6, 2 });

            // 3. DecisionRequester
            var requester = go.GetComponent<DecisionRequester>();
            if (requester == null) requester = Undo.AddComponent<DecisionRequester>(go);
            requester.DecisionPeriod = 5;
            requester.TakeActionsBetweenDecisions = true;

            EditorUtility.SetDirty(go);
        }

        /// <summary>
        /// Tạo hoặc cập nhật GameObject DarknessIgnis_BattleArena trong Scene hiện tại
        /// </summary>
        public static void SetupBattleArena(bool showDialog)
        {
            GameObject boss = GameObject.Find("Boss_DarknessIgnis");
            if (boss == null) boss = GameObject.Find("Boss_DarkNight");
            if (boss == null)
            {
                var ctrl = Object.FindAnyObjectByType<DarknessIgnisController>();
                if (ctrl != null) boss = ctrl.gameObject;
            }

            // Nếu chạy ngầm mà trong Scene hiện tại không có Boss Darkness Ignis -> không tự động chèn Arena vào Scene của Boss khác
            if (!showDialog && boss == null)
            {
                return;
            }

            DarknessIgnisBattleArena arena = Object.FindAnyObjectByType<DarknessIgnisBattleArena>();
            if (arena == null)
            {
                GameObject arenaGo = new GameObject("DarknessIgnis_BattleArena");
                Undo.RegisterCreatedObjectUndo(arenaGo, "Create DarknessIgnis_BattleArena");
                arena = arenaGo.AddComponent<DarknessIgnisBattleArena>();
            }
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player == null) player = GameObject.Find("Player");

            if (boss != null && player != null)
            {
                arena.transform.position = (boss.transform.position + player.transform.position) * 0.5f;
            }
            else if (boss != null)
            {
                arena.transform.position = boss.transform.position;
            }
            else if (player != null)
            {
                arena.transform.position = player.transform.position;
            }

            EditorUtility.SetDirty(arena.gameObject);
            Debug.Log("<color=green>[Darkness Ignis Arena] Đã thiết lập GameObject DarknessIgnis_BattleArena trong Scene thành công!</color>");

            if (showDialog)
            {
                EditorUtility.DisplayDialog(
                    "Thiết Lập Đấu Trường Thành Công",
                    "Đã thiết lập DarknessIgnisBattleArena trong Scene hiện tại!\n\n" +
                    "- Tự động quản lý hiệp đấu vô tận (Endless Rounds).\n" +
                    "- Khi Player <= 5HP -> Boss thắng hiệp (+5.0 thưởng ML).\n" +
                    "- Khi Boss <= 0HP -> Player thắng hiệp (-3.0 phạt ML).\n" +
                    "- Tự động hồi phục 100% máu và reset cự ly 12m cho hiệp mới.",
                    "OK"
                );
            }
        }

        /// <summary>
        /// Gắn PlayerBotAI lên Player để làm Sparring Partner tự động
        /// </summary>
        public static void AttachPlayerBotAI(bool showDialog)
        {
            int attachedCount = 0;

            if (File.Exists(PlayerPrefabPath))
            {
                GameObject pPrefab = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
                if (pPrefab != null)
                {
                    var bot = pPrefab.GetComponent<PlayerBotAI>();
                    if (bot == null)
                    {
                        Undo.AddComponent<PlayerBotAI>(pPrefab);
                        attachedCount++;
                    }
                    PrefabUtility.SaveAsPrefabAsset(pPrefab, PlayerPrefabPath);
                    PrefabUtility.UnloadPrefabContents(pPrefab);
                }
            }

            GameObject scenePlayer = GameObject.FindGameObjectWithTag("Player");
            if (scenePlayer == null) scenePlayer = GameObject.Find("Player");

            if (scenePlayer != null)
            {
                var sBot = scenePlayer.GetComponent<PlayerBotAI>();
                if (sBot == null)
                {
                    sBot = Undo.AddComponent<PlayerBotAI>(scenePlayer);
                    EditorUtility.SetDirty(scenePlayer);
                    attachedCount++;
                }
            }

            if (showDialog)
            {
                EditorUtility.DisplayDialog(
                    "Cấu Hình Player Bot AI Thành Công",
                    "Đã gắn thành công component PlayerBotAI cho Darkness Ignis Sparring:\n\n" +
                    "- Phím [B]: Bật / Tắt chế độ Bot tự động chiến đấu.\n" +
                    "- Phím [T]: Chuyển đổi tốc độ game (1x -> 2x -> 5x) để train nhanh gấp bội.\n" +
                    "- Tự động né chiêu kiếm bay, vờn cự ly và kích hoạt cửa sổ uống máu cho Boss học.",
                    "OK"
                );
            }
        }

        public static void SetupDarknessSwordFlame(bool showDialog)
        {
            string vfxDir = "Assets/Characters/Boss/IgnisTim/VFX/";
            string prefabPath = vfxDir + "DarknessIgnis_Sword_Flame.prefab";

            GameObject flamePrefab = null;
            if (!showDialog && File.Exists(prefabPath))
            {
                flamePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            }
            if (flamePrefab == null)
            {
                flamePrefab = CreateDarknessSwordFlamePrefab();
            }
            if (flamePrefab == null) return;

            // 1. Gắn vào Prefab Boss_DarknessIgnis
            if (File.Exists(PrefabPath))
            {
                GameObject pRoot = PrefabUtility.LoadPrefabContents(PrefabPath);
                if (pRoot != null)
                {
                    AttachFlameToBossHierarchy(pRoot, flamePrefab);
                    PrefabUtility.SaveAsPrefabAsset(pRoot, PrefabPath);
                    PrefabUtility.UnloadPrefabContents(pRoot);
                }
            }

            // 2. Gắn vào Scene Instance nếu có trong Scene
            GameObject sceneBoss = GameObject.Find("Boss_DarknessIgnis");
            if (sceneBoss == null) sceneBoss = GameObject.Find("Boss_DarkNight");
            if (sceneBoss != null)
            {
                AttachFlameToBossHierarchy(sceneBoss, flamePrefab);
            }

            Debug.Log("<color=purple>[Darkness Ignis VFX]</color> ✅ Đã cấu hình Luồng Khí Huyền Ảo Tím Đen (DarknessIgnis_Sword_Flame) hoàn tất 100%! Không còn vệt lửa, không còn cục khí đen!");

            if (showDialog)
            {
                EditorUtility.DisplayDialog(
                    "Cấu Hình Luồng Khí Huyền Ảo Thành Công",
                    "Đã cấu hình thành công hiệu ứng Luồng Khí Huyền Ảo Tím Đen cho Kiếm Boss Darkness Ignis:\n\n" +
                    "- Tầng 1: Lớp Khí Ma Huyễn Mềm Mại (Blade_Ethereal_Mist) ôm sát lưỡi kiếm, hiệu ứng UV Distortion huyền ảo.\n" +
                    "- Tầng 2: Những Dải Luồng Khí Đen Tím (Blade_Dark_Tendrils) uốn lượn mượt mà tuôn trào dọc thân kiếm ra mũi kiếm.\n" +
                    "- Tầng 3: Làn Tà Khí Mờ Ảo Tản Nhẹ (Blade_Shadow_Vapor) mềm như sương mù, tuyệt đối không vón cục đen.\n" +
                    "- Tầng 4: Ánh sáng tím huyền bí (Point Light) rọi nhẹ lên thân kiếm.\n" +
                    "- Tầng 5: Vệt chém kiếm (Sword Trail) tím đen khi ra đòn.\n" +
                    "- ĐẶC BIỆT: Chuôi cầm (Handle) hoàn toàn sạch sẽ, lộ rõ bàn tay cầm kiếm!\n" +
                    "- Đã loại bỏ hoàn toàn các tia lửa nhọn và các cục khói đen tròn.",
                    "Tuyệt vời!"
                );
            }
        }

        public static GameObject CreateDarknessSwordFlamePrefab()
        {
            string vfxDir = "Assets/Characters/Boss/IgnisTim/VFX/";
            if (!Directory.Exists(vfxDir)) Directory.CreateDirectory(vfxDir);
            string prefabPath = vfxDir + "DarknessIgnis_Sword_Flame.prefab";

            string cfxrGfx = "Assets/VFX/Origin/JMO Assets/Cartoon FX Remaster/CFXR Assets/Graphics/";
            Material steamMat = AssetDatabase.LoadAssetAtPath<Material>(cfxrGfx + "cfxr steam blur dissolve hdr add.mat");
            if (steamMat == null) steamMat = AssetDatabase.LoadAssetAtPath<Material>(cfxrGfx + "cfxr cloud blur add.mat");

            Material streamerMat = AssetDatabase.LoadAssetAtPath<Material>(cfxrGfx + "cfxr stretch smoke fume blur ab.mat");
            if (streamerMat == null) streamerMat = AssetDatabase.LoadAssetAtPath<Material>(cfxrGfx + "cfxr aura rays hdr ab nosp.mat");

            Material softSmokeMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/VFX/Matthew Guz/Status and Auras FREE/Materials/Aura/Smoke 1.mat");
            if (softSmokeMat == null) softSmokeMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/VFX/Matthew Guz/Status and Auras FREE/Materials/Aura Smoke/Smoke.mat");
            if (softSmokeMat == null) softSmokeMat = steamMat;

            Material trailMat = AssetDatabase.LoadAssetAtPath<Material>(vfxDir + "DarknessIgnis_Sword_Trail.mat");
            if (trailMat == null) trailMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Characters/Boss/IgnisDo/VFX/Ignis_Sword_Trail.mat");

            GameObject root = new GameObject("DarknessIgnis_Sword_Flame");
            IgnisSwordFlame flameCtrl = root.AddComponent<IgnisSwordFlame>();

            // VỊ TRÍ BAO QUANH LƯỠI KIẾM (KHÔNG DÍNH TAY CẦM):
            // - Chuôi & Tay cầm (Handle / Grip): Z = 0.00m -> 0.42m (Chuôi sạch hoàn toàn)
            // - Quai kiếm (Crossguard): Z = 0.42m -> 0.46m
            // - Thân lưỡi kiếm: Bắt đầu từ Z = 0.52m đến mũi kiếm Z = 1.80m
            Vector3 bladeCenter = new Vector3(0f, 0f, 1.16f);
            Vector3 bladeBoxScale = new Vector3(0.24f, 0.08f, 1.28f);

            // =========================================================================
            // 1. Blade_Ethereal_Mist (LỚP KHÍ MA HUYỄN TÍM MỀM MẠI ÔM SÁT LƯỠI KIẾM)
            // =========================================================================
            GameObject mistObj = new GameObject("Blade_Ethereal_Mist");
            mistObj.transform.SetParent(root.transform, false);
            mistObj.transform.localPosition = bladeCenter;
            mistObj.transform.localRotation = Quaternion.identity;

            ParticleSystem psMist = mistObj.AddComponent<ParticleSystem>();
            var mm = psMist.main;
            mm.duration = 1.0f;
            mm.loop = true;
            mm.playOnAwake = true;
            mm.simulationSpace = ParticleSystemSimulationSpace.Local;
            mm.startLifetime = new ParticleSystem.MinMaxCurve(0.75f, 1.15f);
            mm.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.05f);
            mm.startSize = new ParticleSystem.MinMaxCurve(0.28f, 0.42f);
            mm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            mm.startColor = new ParticleSystem.MinMaxGradient(Color.white);
            mm.maxParticles = 80;

            var mEmission = psMist.emission;
            mEmission.enabled = true;
            mEmission.rateOverTime = 32f;

            var mShape = psMist.shape;
            mShape.enabled = true;
            mShape.shapeType = ParticleSystemShapeType.Box;
            mShape.scale = bladeBoxScale;
            mShape.randomDirectionAmount = 0.12f;

            var mVel = psMist.velocityOverLifetime;
            mVel.enabled = true;
            mVel.space = ParticleSystemSimulationSpace.Local;
            mVel.x = new ParticleSystem.MinMaxCurve(-0.02f, 0.02f);
            mVel.y = new ParticleSystem.MinMaxCurve(0.10f, 0.22f); // Bốc lên trên
            mVel.z = new ParticleSystem.MinMaxCurve(0.06f, 0.14f); // Nhẹ nhàng dọc sống kiếm
            mVel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
            mVel.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
            mVel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            mVel.radial = new ParticleSystem.MinMaxCurve(0f, 0f);

            var mNoise = psMist.noise;
            mNoise.enabled = true;
            mNoise.strength = 0.18f;
            mNoise.frequency = 0.45f;

            var mSize = psMist.sizeOverLifetime;
            mSize.enabled = true;
            AnimationCurve curveMist = new AnimationCurve();
            curveMist.AddKey(0f, 0.75f);
            curveMist.AddKey(0.4f, 1.15f);
            curveMist.AddKey(1f, 0.65f);
            mSize.size = new ParticleSystem.MinMaxCurve(1f, curveMist);

            var mColor = psMist.colorOverLifetime;
            mColor.enabled = true;
            Gradient gradMist = new Gradient();
            gradMist.SetKeys(
                new GradientColorKey[] {
                    new GradientColorKey(new Color(0.35f, 0.04f, 0.60f), 0f),
                    new GradientColorKey(new Color(0.68f, 0.16f, 0.98f), 0.35f),
                    new GradientColorKey(new Color(0.20f, 0.01f, 0.35f), 1f)
                },
                new GradientAlphaKey[] {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(0.32f, 0.20f),
                    new GradientAlphaKey(0.22f, 0.65f),
                    new GradientAlphaKey(0f, 1f)
                }
            );
            mColor.color = new ParticleSystem.MinMaxGradient(gradMist);

            ParticleSystemRenderer rendMist = mistObj.GetComponent<ParticleSystemRenderer>();
            rendMist.material = (steamMat != null) ? steamMat : softSmokeMat;
            rendMist.renderMode = ParticleSystemRenderMode.Billboard;

            // =========================================================================
            // 2. Blade_Dark_Tendrils (NHỮNG LUỒNG KHÍ ĐEN TÍM UỐN LƯỢN TUÔN TRÀO DỌC KIẾM)
            // =========================================================================
            GameObject tendrilsObj = new GameObject("Blade_Dark_Tendrils");
            tendrilsObj.transform.SetParent(root.transform, false);
            tendrilsObj.transform.localPosition = bladeCenter;
            tendrilsObj.transform.localRotation = Quaternion.identity;

            ParticleSystem psTendrils = tendrilsObj.AddComponent<ParticleSystem>();
            var tm = psTendrils.main;
            tm.duration = 1.0f;
            tm.loop = true;
            tm.playOnAwake = true;
            tm.simulationSpace = ParticleSystemSimulationSpace.Local;
            tm.startLifetime = new ParticleSystem.MinMaxCurve(0.65f, 1.05f);
            tm.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.05f);
            tm.startSize = new ParticleSystem.MinMaxCurve(0.26f, 0.40f);
            tm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            tm.startColor = new ParticleSystem.MinMaxGradient(Color.white);
            tm.maxParticles = 70;

            var tEmission = psTendrils.emission;
            tEmission.enabled = true;
            tEmission.rateOverTime = 26f;

            var tShape = psTendrils.shape;
            tShape.enabled = true;
            tShape.shapeType = ParticleSystemShapeType.Box;
            tShape.scale = new Vector3(bladeBoxScale.x * 1.15f, bladeBoxScale.y * 1.25f, bladeBoxScale.z);
            tShape.randomDirectionAmount = 0.12f;

            var tVel = psTendrils.velocityOverLifetime;
            tVel.enabled = true;
            tVel.space = ParticleSystemSimulationSpace.Local;
            tVel.x = new ParticleSystem.MinMaxCurve(-0.03f, 0.03f);
            tVel.y = new ParticleSystem.MinMaxCurve(0.14f, 0.28f); // Cuộn mạnh bốc lên trên cùng làn khí tím
            tVel.z = new ParticleSystem.MinMaxCurve(0.06f, 0.14f); // Nhẹ nhàng dọc sống kiếm
            tVel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
            tVel.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
            tVel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            tVel.radial = new ParticleSystem.MinMaxCurve(0f, 0f);

            var tNoise = psTendrils.noise;
            tNoise.enabled = true;
            tNoise.strength = 0.28f;
            tNoise.frequency = 0.55f; // Sóng uốn lượn mượt mà như dải lụa ma thuật

            var tSize = psTendrils.sizeOverLifetime;
            tSize.enabled = true;
            AnimationCurve curveTendrils = new AnimationCurve();
            curveTendrils.AddKey(0f, 0.70f);
            curveTendrils.AddKey(0.5f, 1.25f);
            curveTendrils.AddKey(1f, 1.60f);
            tSize.size = new ParticleSystem.MinMaxCurve(1f, curveTendrils);

            var tColor = psTendrils.colorOverLifetime;
            tColor.enabled = true;
            Gradient gradTendrils = new Gradient();
            gradTendrils.SetKeys(
                new GradientColorKey[] {
                    new GradientColorKey(new Color(0.08f, 0.01f, 0.14f), 0f),
                    new GradientColorKey(new Color(0.25f, 0.04f, 0.42f), 0.35f),
                    new GradientColorKey(new Color(0.04f, 0.00f, 0.07f), 1f)
                },
                new GradientAlphaKey[] {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(0.28f, 0.25f),
                    new GradientAlphaKey(0.18f, 0.65f),
                    new GradientAlphaKey(0f, 1f)
                }
            );
            tColor.color = new ParticleSystem.MinMaxGradient(gradTendrils);

            ParticleSystemRenderer rendTendrils = tendrilsObj.GetComponent<ParticleSystemRenderer>();
            rendTendrils.material = (streamerMat != null) ? streamerMat : softSmokeMat;
            rendTendrils.renderMode = ParticleSystemRenderMode.Billboard;

            // =========================================================================
            // 3. Blade_Shadow_Vapor (LÀN TÀ KHÍ MỜ ẢO TỎA XUNG QUANH - KHÔNG VÓN CỤC)
            // =========================================================================
            GameObject vaporObj = new GameObject("Blade_Shadow_Vapor");
            vaporObj.transform.SetParent(root.transform, false);
            vaporObj.transform.localPosition = bladeCenter;
            vaporObj.transform.localRotation = Quaternion.identity;

            ParticleSystem psVapor = vaporObj.AddComponent<ParticleSystem>();
            var vm = psVapor.main;
            vm.duration = 1.0f;
            vm.loop = true;
            vm.playOnAwake = true;
            vm.simulationSpace = ParticleSystemSimulationSpace.Local;
            vm.startLifetime = new ParticleSystem.MinMaxCurve(0.85f, 1.35f);
            vm.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.04f);
            vm.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.52f);
            vm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            vm.startColor = new ParticleSystem.MinMaxGradient(Color.white);
            vm.maxParticles = 50;

            var vEmission = psVapor.emission;
            vEmission.enabled = true;
            vEmission.rateOverTime = 16f;

            var vShape = psVapor.shape;
            vShape.enabled = true;
            vShape.shapeType = ParticleSystemShapeType.Box;
            vShape.scale = new Vector3(bladeBoxScale.x * 1.30f, bladeBoxScale.y * 1.40f, bladeBoxScale.z);
            vShape.randomDirectionAmount = 0.12f;

            var vVel = psVapor.velocityOverLifetime;
            vVel.enabled = true;
            vVel.space = ParticleSystemSimulationSpace.Local;
            vVel.x = new ParticleSystem.MinMaxCurve(-0.03f, 0.03f);
            vVel.y = new ParticleSystem.MinMaxCurve(0.12f, 0.24f); // Tỏa nhẹ bốc lên trên
            vVel.z = new ParticleSystem.MinMaxCurve(0.05f, 0.12f); // Nhẹ nhàng dọc sống kiếm
            vVel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vVel.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vVel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            vVel.radial = new ParticleSystem.MinMaxCurve(0f, 0f);

            var vRot = psVapor.rotationOverLifetime;
            vRot.enabled = true;
            vRot.separateAxes = false;
            vRot.z = new ParticleSystem.MinMaxCurve(-0.8f, 0.8f);

            var vSize = psVapor.sizeOverLifetime;
            vSize.enabled = true;
            AnimationCurve curveVapor = new AnimationCurve();
            curveVapor.AddKey(0f, 0.8f);
            curveVapor.AddKey(0.6f, 1.3f);
            curveVapor.AddKey(1f, 1.7f);
            vSize.size = new ParticleSystem.MinMaxCurve(1f, curveVapor);

            var vColor = psVapor.colorOverLifetime;
            vColor.enabled = true;
            Gradient gradVapor = new Gradient();
            gradVapor.SetKeys(
                new GradientColorKey[] {
                    new GradientColorKey(new Color(0.15f, 0.03f, 0.25f), 0f),
                    new GradientColorKey(new Color(0.06f, 0.01f, 0.10f), 0.5f),
                    new GradientColorKey(new Color(0.01f, 0.00f, 0.02f), 1f)
                },
                new GradientAlphaKey[] {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(0.16f, 0.30f),
                    new GradientAlphaKey(0.08f, 0.70f),
                    new GradientAlphaKey(0f, 1f)
                }
            );
            vColor.color = new ParticleSystem.MinMaxGradient(gradVapor);

            ParticleSystemRenderer rendVapor = vaporObj.GetComponent<ParticleSystemRenderer>();
            rendVapor.material = (softSmokeMat != null) ? softSmokeMat : streamerMat;
            rendVapor.renderMode = ParticleSystemRenderMode.Billboard;

            // =========================================================================
            // 4. Point Light (ÁNH SÁNG TÍM HUYỀN BÍ CHIẾU RỌI KIẾM VÀ GIÁP)
            // =========================================================================
            Light pointLight = mistObj.AddComponent<Light>();
            pointLight.type = LightType.Point;
            pointLight.color = new Color(0.65f, 0.18f, 1.0f);
            pointLight.range = 3.2f;
            pointLight.intensity = 1.8f;
            pointLight.shadows = LightShadows.None;

            // =========================================================================
            // 5. Sword_Trail (VỆT CHÉM TÍM THEO QUÁN TÍNH ĐÒN ĐÁNH)
            // =========================================================================
            GameObject trailObj = new GameObject("Sword_Trail");
            trailObj.transform.SetParent(root.transform, false);
            trailObj.transform.localPosition = Vector3.zero;
            trailObj.transform.localRotation = Quaternion.identity;

            IgnisSwordTrail swordTrail = trailObj.AddComponent<IgnisSwordTrail>();
            SerializedObject soTrail = new SerializedObject(swordTrail);
            soTrail.Update();
            soTrail.FindProperty("baseOffset").vector3Value = new Vector3(0f, 0f, 0.48f);
            soTrail.FindProperty("tipOffset").vector3Value = new Vector3(0f, 0f, 1.80f);
            soTrail.FindProperty("trailDuration").floatValue = 0.18f;
            soTrail.FindProperty("minVertexDistance").floatValue = 0.02f;
            soTrail.FindProperty("motionSmoothing").floatValue = 0.45f;
            soTrail.FindProperty("verticalJitterDamping").floatValue = 0.35f;
            soTrail.FindProperty("useSplineSmoothing").boolValue = true;
            soTrail.FindProperty("splineSubdivisions").intValue = 3;
            soTrail.FindProperty("minVelocityThreshold").floatValue = 0.35f;
            if (trailMat != null) soTrail.FindProperty("trailMaterial").objectReferenceValue = trailMat;
            soTrail.ApplyModifiedProperties();

            // Cấu hình IgnisSwordFlame: Luôn tự động cháy (autoIgniteOnStart = true)
            SerializedObject soFlame = new SerializedObject(flameCtrl);
            soFlame.Update();
            soFlame.FindProperty("maxLightIntensity").floatValue = 1.8f;
            soFlame.FindProperty("autoIgniteOnStart").boolValue = true;
            soFlame.FindProperty("auraDensityMultiplier").floatValue = 1.0f;
            soFlame.FindProperty("auraSizeMultiplier").floatValue = 1.0f;
            soFlame.FindProperty("auraAlphaMultiplier").floatValue = 1.0f;
            soFlame.ApplyModifiedProperties();

            flameCtrl.CacheComponents();
            flameCtrl.ResetBaseSnapshots();

            // Lưu thành Prefab
            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);

            string resDir = "Assets/Resources/";
            if (!Directory.Exists(resDir)) Directory.CreateDirectory(resDir);
            string resPrefabPath = resDir + "DarknessIgnis_Sword_Flame.prefab";
            File.Copy(prefabPath, resPrefabPath, true);

            return savedPrefab;
        }

        private static void AttachFlameToBossHierarchy(GameObject bossRoot, GameObject flamePrefab)
        {
            Transform weaponSocket = null;
            Transform[] all = bossRoot.GetComponentsInChildren<Transform>(true);
            foreach (var t in all)
            {
                if (t.name == "KiemTim" || t.name == "Hand_R_Weapon")
                {
                    weaponSocket = t;
                    break;
                }
            }

            if (weaponSocket == null)
            {
                Debug.LogWarning("[Darkness Ignis Setup] Không tìm thấy socket KiemTim trên Boss!");
                return;
            }

            // Dọn dẹp bất kỳ instance trùng lặp nào trên weaponSocket
            IgnisSwordFlame[] allFlames = weaponSocket.GetComponentsInChildren<IgnisSwordFlame>(true);
            GameObject flameInstance = null;
            if (allFlames.Length > 0)
            {
                flameInstance = allFlames[0].gameObject;
                for (int i = 1; i < allFlames.Length; i++)
                {
                    if (allFlames[i] != null)
                    {
                        Undo.DestroyObjectImmediate(allFlames[i].gameObject);
                    }
                }
            }
            else
            {
                // Gắn instance mới từ flamePrefab
                flameInstance = (GameObject)PrefabUtility.InstantiatePrefab(flamePrefab);
                if (flameInstance == null) flameInstance = Object.Instantiate(flamePrefab);
                flameInstance.transform.SetParent(weaponSocket, false);
                flameInstance.name = "DarknessIgnis_Sword_Flame";
                flameInstance.transform.localPosition = Vector3.zero;
                flameInstance.transform.localRotation = Quaternion.identity;
                flameInstance.transform.localScale = Vector3.one;
            }

            // Dọn dẹp các instance mồ côi (nếu có) nằm ngoài Boss ở Root Scene
            if (bossRoot.scene.IsValid())
            {
                GameObject[] rootObjects = bossRoot.scene.GetRootGameObjects();
                foreach (var ro in rootObjects)
                {
                    if (ro != null && (ro.name.StartsWith("DarknessIgnis_Sword_Flame") || ro.name.Contains("Sword_Flame")))
                    {
                        Undo.DestroyObjectImmediate(ro);
                    }
                }
            }

            // Nối dây vào DarknessIgnisController
            var controller = bossRoot.GetComponent<DarknessIgnisController>();
            if (controller != null && flameInstance != null)
            {
                SerializedObject so = new SerializedObject(controller);
                so.Update();
                var pFlame = so.FindProperty("weaponFlame");
                if (pFlame != null)
                {
                    pFlame.objectReferenceValue = flameInstance.GetComponent<IgnisSwordFlame>();
                }
                var pTrail = so.FindProperty("weaponTrail");
                if (pTrail != null)
                {
                    pTrail.objectReferenceValue = flameInstance.GetComponentInChildren<IgnisSwordTrail>(true);
                }
                so.ApplyModifiedProperties();
            }

            EditorUtility.SetDirty(bossRoot);
        }
    }
}
#endif
