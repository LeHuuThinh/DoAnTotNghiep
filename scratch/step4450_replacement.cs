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
            mm.playOnAwake = false;
            mm.simulationSpace = ParticleSystemSimulationSpace.Local;
            mm.startLifetime = new ParticleSystem.MinMaxCurve(0.75f, 1.15f);
            mm.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.06f);
            mm.startSize = new ParticleSystem.MinMaxCurve(0.28f, 0.42f);
            mm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            mm.maxParticles = 80;

            var mEmission = psMist.emission;
            mEmission.enabled = true;
            mEmission.rateOverTime = 32f;

            var mShape = psMist.shape;
            mShape.enabled = true;
            mShape.shapeType = ParticleSystemShapeType.Box;
            mShape.scale = bladeBoxScale;
            mShape.randomDirectionAmount = 0.15f;

            var mVel = psMist.velocityOverLifetime;
            mVel.enabled = true;
            mVel.space = ParticleSystemSimulationSpace.Local;
            mVel.z = new ParticleSystem.MinMaxCurve(0.10f, 0.25f);
            mVel.y = new ParticleSystem.MinMaxCurve(0.04f, 0.12f);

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
            tm.playOnAwake = false;
            tm.simulationSpace = ParticleSystemSimulationSpace.Local;
            tm.startLifetime = new ParticleSystem.MinMaxCurve(0.65f, 1.05f);
            tm.startSpeed = new ParticleSystem.MinMaxCurve(0.10f, 0.22f);
            tm.startSize = new ParticleSystem.MinMaxCurve(0.26f, 0.40f);
            tm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            tm.maxParticles = 70;

            var tEmission = psTendrils.emission;
            tEmission.enabled = true;
            tEmission.rateOverTime = 26f;

            var tShape = psTendrils.shape;
            tShape.enabled = true;
            tShape.shapeType = ParticleSystemShapeType.Box;
            tShape.scale = new Vector3(bladeBoxScale.x * 1.15f, bladeBoxScale.y * 1.25f, bladeBoxScale.z);
            tShape.randomDirectionAmount = 0.20f;

            var tVel = psTendrils.velocityOverLifetime;
            tVel.enabled = true;
            tVel.space = ParticleSystemSimulationSpace.Local;
            tVel.z = new ParticleSystem.MinMaxCurve(0.35f, 0.70f); // Tuôn trào dọc sống kiếm ra mũi kiếm
            tVel.y = new ParticleSystem.MinMaxCurve(0.12f, 0.26f); // Cuộn lên trên
            tVel.x = new ParticleSystem.MinMaxCurve(-0.04f, 0.04f);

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
            vm.playOnAwake = false;
            vm.simulationSpace = ParticleSystemSimulationSpace.Local;
            vm.startLifetime = new ParticleSystem.MinMaxCurve(0.85f, 1.35f);
            vm.startSpeed = new ParticleSystem.MinMaxCurve(0.04f, 0.12f);
            vm.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.52f);
            vm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            vm.maxParticles = 50;

            var vEmission = psVapor.emission;
            vEmission.enabled = true;
            vEmission.rateOverTime = 16f;

            var vShape = psVapor.shape;
            vShape.enabled = true;
            vShape.shapeType = ParticleSystemShapeType.Box;
            vShape.scale = new Vector3(bladeBoxScale.x * 1.3f, bladeBoxScale.y * 1.4f, bladeBoxScale.z);
            vShape.randomDirectionAmount = 0.25f;

            var vVel = psVapor.velocityOverLifetime;
            vVel.enabled = true;
            vVel.space = ParticleSystemSimulationSpace.Local;
            vVel.z = new ParticleSystem.MinMaxCurve(0.15f, 0.35f);
            vVel.y = new ParticleSystem.MinMaxCurve(0.08f, 0.20f);

            var vRot = psVapor.rotationOverLifetime;
            vRot.enabled = true;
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
            soFlame.ApplyModifiedProperties();

            flameCtrl.CacheComponents();

            // Lưu thành Prefab
            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);

            string resDir = "Assets/Resources/";
            if (!Directory.Exists(resDir)) Directory.CreateDirectory(resDir);
            string resPrefabPath = resDir + "DarknessIgnis_Sword_Flame.prefab";
            File.Copy(prefabPath, resPrefabPath, true);

            return savedPrefab;
        }