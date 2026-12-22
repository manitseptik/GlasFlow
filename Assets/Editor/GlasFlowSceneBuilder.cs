#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;
using TMPro;

namespace GlasFlow.Editor
{
    /// <summary>
    /// Tek tıkla (GlasFlow -> Sahneyi Kur) tüm GlasFlow vitrin sahnesini,
    /// yüksek kontrastlı renk paletini, metalik gümüş makineyi, Türkçe destekli dinamik TMP fontunu,
    /// prosedürel ikon sprite'larını ve tam oyun döngüsü arayüzünü
    /// (Ana Menü -> 10 Şehir -> 100'lü Bölüm Grid'i -> Oynanış -> Kutlama) kuran editör aracı.
    /// </summary>
    public static class GlasFlowSceneBuilder
    {
        private const string RootGenFolder = "Assets/GlasFlowGenerated";
        private const string TexFolder = RootGenFolder + "/Textures";
        private const string MatFolder = RootGenFolder + "/Materials";
        private const string FontFolder = RootGenFolder + "/Fonts";
        private const string ProfileFolder = RootGenFolder + "/PostProcess";
        private const string ScenePath = "Assets/Scenes/GlasFlowScene.unity";

        // Referans görsele uyumlu cam/jel ana renk üçlüsü
        private static readonly Color ElectricBlue = new Color(0.11f, 0.64f, 0.93f); // #1CA3ED
        private static readonly Color VividMagenta = new Color(0.91f, 0.15f, 0.45f); // #E82673
        private static readonly Color AmberGold = new Color(0.96f, 0.72f, 0.18f);    // #F5B82E

        [MenuItem("GlasFlow/Sahneyi Kur", false, 1)]
        public static void BuildScene()
        {
            if (!EditorUtility.DisplayDialog("Uyarı", "Mevcut sahne sıfırlanacak, emin misiniz?", "Evet, Sıfırla", "İptal"))
                return;

            EnsureFolders();

            // 1. Türkçe karakter destekli dinamik TMP fontu oluştur (sıfır sarı font uyarısı!)
            TMP_FontAsset uiFont = CreateOrLoadTurkishTMPFont();

            // 2. Prosedürel stüdyo dokularını ve ikon sprite'larını üret
            Sprite roundedSprite = CreateAndImportRoundedSprite(TexFolder + "/SoftRounded.png", 128, 128, 30, true);
            Sprite circleSprite = CreateAndImportRoundedSprite(TexFolder + "/SoftCircle.png", 128, 128, 62, false);
            Sprite starSprite = CreateAndImportStarSprite(TexFolder + "/StudioStar.png", 128);
            Sprite resetIcon = CreateAndImportResetIcon(TexFolder + "/ResetIcon.png", 128);
            Sprite lockIcon = CreateAndImportLockIcon(TexFolder + "/LockIcon.png", 128);
            Sprite gearIcon = CreateAndImportGearIcon(TexFolder + "/GearIcon.png", 128);
            Sprite cityIcon = CreateAndImportCityIcon(TexFolder + "/CityIcon.png", 128);
            Sprite homeIcon = CreateAndImportHomeIcon(TexFolder + "/HomeIcon.png", 128);
            Sprite arrowRightIcon = CreateAndImportArrowIcon(TexFolder + "/ArrowRightIcon.png", 128, true);
            Sprite arrowLeftIcon = CreateAndImportArrowIcon(TexFolder + "/ArrowLeftIcon.png", 128, false);
            Sprite gelGlossSprite = CreateAndImportGelGlossSprite(TexFolder + "/GelGloss.png", 128);

            Texture2D backdropTex = CreateAndImportTexture(TexFolder + "/StudioBackdrop.png", GenerateVibrantBackdropTexture(512, 1024), true);
            Texture2D marbleTex = CreateAndImportTexture(TexFolder + "/MarblePodium.png", GenerateMarbleTexture(512, 512), false);
            Texture2D sparkleTex = CreateAndImportTexture(TexFolder + "/SparkleParticle.png", GenerateSparkleTexture(128, 128), true);
            Texture2D goldStarTex = CreateAndImportTexture(TexFolder + "/GoldStarParticle.png", GenerateGoldStarTexture(128), true);

            // 3. Temiz yeni sahne oluştur
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 4. Stüdyo kalitesinde URP materyalleri
            Material backdropMat = CreateUnlitTextureMaterial(MatFolder + "/Mat_StudioBackdrop.mat", backdropTex, Color.white);
            Material marbleMat = CreateLitMaterial(MatFolder + "/Mat_MarblePodium.mat", new Color(0.97f, 0.96f, 0.95f), 0.42f, 0.0f, marbleTex);
            Material goldTrimMat = CreateLitMaterial(MatFolder + "/Mat_GoldTrim.mat", new Color(0.96f, 0.78f, 0.34f), 0.90f, 0.92f, null);

            // Fırçalanmış parlak gümüş/metalik makine gövdesi
            Material machineSilverMat = CreateLitMaterial(MatFolder + "/Mat_MachineSilver.mat", new Color(0.84f, 0.86f, 0.90f), 0.82f, 0.90f, null);
            Material machineChromeMat = CreateLitMaterial(MatFolder + "/Mat_MachineChrome.mat", new Color(0.93f, 0.95f, 0.98f), 0.95f, 0.96f, null);
            Material nozzleTipMat = CreateLitMaterial(MatFolder + "/Mat_NozzleTip.mat", new Color(0.42f, 0.44f, 0.49f), 0.92f, 0.92f, null);
            Material indicatorBaseMat = CreateLitMaterial(MatFolder + "/Mat_IndicatorBase.mat", ElectricBlue, 0.96f, 0.08f, null);

            // Gerçekçi şeffaf cam kavanoz materyalleri
            Material glassJarMat = CreateGlassMaterial(MatFolder + "/Mat_GlassJar.mat", new Color(0.92f, 0.96f, 1.00f, 0.14f), 0.99f);
            Material glassRimMat = CreateGlassMaterial(MatFolder + "/Mat_GlassRim.mat", new Color(0.98f, 0.99f, 1.00f, 0.46f), 0.99f);
            Material glassGlintMat = CreateGlassMaterial(MatFolder + "/Mat_GlassGlint.mat", new Color(1.00f, 1.00f, 1.00f, 0.34f), 1.0f);

            // Yarı şeffaf, parlak cam/jel sıvı baz materyali
            Material baseResinMat = CreateResinGelMaterial(MatFolder + "/Mat_ResinBase.mat", new Color(VividMagenta.r, VividMagenta.g, VividMagenta.b, 0.88f), 0.99f);

            // Partikül materyalleri
            Material sparkleParticleMat = CreateParticleMaterial(MatFolder + "/Mat_SparkleParticle.mat", sparkleTex, true);
            Material goldStarParticleMat = CreateParticleMaterial(MatFolder + "/Mat_GoldStarParticle.mat", goldStarTex, true);
            Material mistParticleMat = CreateParticleMaterial(MatFolder + "/Mat_MistParticle.mat", sparkleTex, false);
            Material confettiMat = CreateParticleMaterial(MatFolder + "/Mat_ConfettiParticle.mat", null, false);

            // 5. Kamera, 3 noktalı ışıklandırma, Global Volume ve canlı gradyan arka plan
            Camera mainCam = SetupCamera();
            SetupThreePointLighting();
            SetupPostProcessing();
            Renderer backdropRenderer = SetupBackdrop(backdropMat);

            // 6. Mermer Döner Stand + Cam Kavanoz
            SetupPodiumAndGlassJar(marbleMat, goldTrimMat, glassJarMat, glassRimMat, glassGlintMat,
                out Transform turntablePivot, out Transform jarSquashRoot,
                out Transform fillContainer, out Transform fillBottomPoint);

            // 7. Üstte 3 Uçlu Metalik Gümüş Döküm Makinesi (arka koyu direk yok!)
            PourController.NozzleRig[] nozzleRigs = SetupPourMachine(machineSilverMat, machineChromeMat, nozzleTipMat, indicatorBaseMat, baseResinMat, mistParticleMat);

            // 8. Altın Parıltı (#FFE57F), Yüzey Işıltısı ve Konfeti Partikülleri
            ParticleSystem impactSparkles = CreateImpactSparkleSystem(sparkleParticleMat);
            ParticleSystem goldenStarBurst = CreateGoldenStarBurstSystem(goldStarParticleMat);
            ParticleSystem confettiSystem = CreateCelebrationConfettiSystem(confettiMat);

            // 9. Sistem Yöneticileri
            GameObject systemsRoot = new GameObject("GlasFlow_Systems");
            SaveManager saveManager = systemsRoot.AddComponent<SaveManager>();
            CityManager cityManager = systemsRoot.AddComponent<CityManager>();
            systemsRoot.AddComponent<SoundManager>();
            MatchEvaluator matchEvaluator = systemsRoot.AddComponent<MatchEvaluator>();
            PourController pourController = systemsRoot.AddComponent<PourController>();
            GameManager gameManager = systemsRoot.AddComponent<GameManager>();

            // CityManager arka plan referansı
            SerializedObject cmSO = new SerializedObject(cityManager);
            cmSO.FindProperty("backdropRenderer").objectReferenceValue = backdropRenderer;
            cmSO.ApplyModifiedPropertiesWithoutUndo();

            // PourController referansları
            SerializedObject pourSO = new SerializedObject(pourController);
            SerializedProperty nozzlesProp = pourSO.FindProperty("nozzles");
            nozzlesProp.arraySize = 3;
            for (int i = 0; i < 3; i++)
            {
                SerializedProperty elem = nozzlesProp.GetArrayElementAtIndex(i);
                elem.FindPropertyRelative("nozzlePivot").objectReferenceValue = nozzleRigs[i].nozzlePivot;
                elem.FindPropertyRelative("tipPoint").objectReferenceValue = nozzleRigs[i].tipPoint;
                elem.FindPropertyRelative("colorIndicatorRenderer").objectReferenceValue = nozzleRigs[i].colorIndicatorRenderer;
                elem.FindPropertyRelative("streamTransform").objectReferenceValue = nozzleRigs[i].streamTransform;
                elem.FindPropertyRelative("streamRenderer").objectReferenceValue = nozzleRigs[i].streamRenderer;
                elem.FindPropertyRelative("tipMistParticles").objectReferenceValue = nozzleRigs[i].tipMistParticles;
            }
            pourSO.FindProperty("turntablePivot").objectReferenceValue = turntablePivot;
            pourSO.FindProperty("jarSquashRoot").objectReferenceValue = jarSquashRoot;
            pourSO.FindProperty("fillContainer").objectReferenceValue = fillContainer;
            pourSO.FindProperty("fillBottomPoint").objectReferenceValue = fillBottomPoint;
            pourSO.FindProperty("cameraTransform").objectReferenceValue = mainCam.transform;
            pourSO.FindProperty("baseResinMaterial").objectReferenceValue = baseResinMat;
            pourSO.FindProperty("impactSparkleParticles").objectReferenceValue = impactSparkles;
            pourSO.FindProperty("goldenStarBurstParticles").objectReferenceValue = goldenStarBurst;
            pourSO.FindProperty("celebrationConfettiParticles").objectReferenceValue = confettiSystem;
            pourSO.ApplyModifiedPropertiesWithoutUndo();

            // 10. Tam Oyun Döngüsü Arayüzü
            UIController uiController = SetupFullUI(
                pourController, uiFont,
                roundedSprite, circleSprite, starSprite,
                resetIcon, lockIcon, gearIcon, cityIcon, homeIcon,
                arrowRightIcon, arrowLeftIcon, gelGlossSprite
            );

            // GameManager referansları
            SerializedObject gmSO = new SerializedObject(gameManager);
            gmSO.FindProperty("pourController").objectReferenceValue = pourController;
            gmSO.FindProperty("matchEvaluator").objectReferenceValue = matchEvaluator;
            gmSO.FindProperty("uiController").objectReferenceValue = uiController;
            gmSO.FindProperty("cityManager").objectReferenceValue = cityManager;
            gmSO.FindProperty("saveManager").objectReferenceValue = saveManager;
            gmSO.ApplyModifiedPropertiesWithoutUndo();

            // 11. Kaydet ve Build Settings'e ekle
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);

            Selection.activeGameObject = systemsRoot;
            Debug.Log("<color=#00C2FF><b>[GlasFlow]</b></color> Vitrin kalitesinde tam oyun döngülü sahne kuruldu: " + ScenePath);
        }

        private static void EnsureFolders()
        {
            Directory.CreateDirectory(TexFolder);
            Directory.CreateDirectory(MatFolder);
            Directory.CreateDirectory(FontFolder);
            Directory.CreateDirectory(ProfileFolder);
            Directory.CreateDirectory("Assets/Scenes");
        }

        private static Camera SetupCamera()
        {
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            camObj.transform.position = new Vector3(0f, 1.85f, -6.1f);
            camObj.transform.rotation = Quaternion.Euler(7.5f, 0f, 0f);

            Camera cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.48f, 0.39f, 0.65f, 1f);
            cam.fieldOfView = 38f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 50f;
            cam.allowHDR = true;

            UniversalAdditionalCameraData urpCamData = camObj.AddComponent<UniversalAdditionalCameraData>();
            urpCamData.renderPostProcessing = true;
            urpCamData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

            camObj.AddComponent<AudioListener>();
            return cam;
        }

        private static void SetupThreePointLighting()
        {
            GameObject lightRoot = new GameObject("Studio_Lighting");

            // Sıcak Ana Işık (Key Light)
            GameObject keyObj = new GameObject("KeyLight_Warm");
            keyObj.transform.SetParent(lightRoot.transform);
            keyObj.transform.rotation = Quaternion.Euler(40f, -30f, 0f);
            Light key = keyObj.AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = new Color(1.00f, 0.96f, 0.90f);
            key.intensity = 1.75f;
            key.shadows = LightShadows.Soft;
            key.shadowStrength = 0.34f;

            // Soğuk Yumuşak Dolgu Işığı (Fill Light)
            GameObject fillObj = new GameObject("FillLight_Cool");
            fillObj.transform.SetParent(lightRoot.transform);
            fillObj.transform.rotation = Quaternion.Euler(24f, 52f, 0f);
            Light fill = fillObj.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = new Color(0.80f, 0.90f, 1.00f);
            fill.intensity = 0.80f;
            fill.shadows = LightShadows.None;

            // Güçlü Kenar Işığı (Rim Light) — cam ve metal parıltısını öne çıkarır
            GameObject rimObj = new GameObject("RimLight_Sparkle");
            rimObj.transform.SetParent(lightRoot.transform);
            rimObj.transform.position = new Vector3(1.9f, 4.0f, 2.6f);
            rimObj.transform.LookAt(new Vector3(0f, 1.3f, 0f));
            Light rim = rimObj.AddComponent<Light>();
            rim.type = LightType.Spot;
            rim.color = new Color(1.00f, 0.97f, 1.00f);
            rim.intensity = 34f;
            rim.range = 16f;
            rim.spotAngle = 64f;
            rim.shadows = LightShadows.None;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.86f, 0.84f, 1.00f);
            RenderSettings.ambientEquatorColor = new Color(0.92f, 0.88f, 0.94f);
            RenderSettings.ambientGroundColor = new Color(0.84f, 0.78f, 0.82f);
            RenderSettings.fog = false;
        }

        private static void SetupPostProcessing()
        {
            string profilePath = ProfileFolder + "/GlasFlowVolumeProfile.asset";
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, profilePath);
            }
            profile.components.Clear();

            Bloom bloom = profile.Add<Bloom>(true);
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 1.05f;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 0.18f;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = 0.45f;

            Tonemapping tonemapping = profile.Add<Tonemapping>(true);
            tonemapping.mode.overrideState = true;
            tonemapping.mode.value = TonemappingMode.ACES;

            ColorAdjustments colorAdj = profile.Add<ColorAdjustments>(true);
            colorAdj.postExposure.overrideState = true;
            colorAdj.postExposure.value = 0.05f;
            colorAdj.contrast.overrideState = true;
            colorAdj.contrast.value = 10f;
            colorAdj.saturation.overrideState = true;
            colorAdj.saturation.value = 12f;

            Vignette vignette = profile.Add<Vignette>(true);
            vignette.intensity.overrideState = true;
            vignette.intensity.value = 0.14f;
            vignette.smoothness.overrideState = true;
            vignette.smoothness.value = 0.48f;

            EditorUtility.SetDirty(profile);

            GameObject volObj = new GameObject("Global Volume");
            Volume vol = volObj.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 1f;
            vol.sharedProfile = profile;
        }

        private static Renderer SetupBackdrop(Material backdropMat)
        {
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Studio_GradientBackdrop";
            quad.transform.position = new Vector3(0f, 1.4f, 6.5f);
            quad.transform.localScale = new Vector3(14f, 20f, 1f);
            Object.DestroyImmediate(quad.GetComponent<Collider>());

            MeshRenderer mr = quad.GetComponent<MeshRenderer>();
            mr.sharedMaterial = backdropMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return mr;
        }

        private static void SetupPodiumAndGlassJar(
            Material marbleMat, Material goldTrimMat,
            Material glassJarMat, Material glassRimMat, Material glassGlintMat,
            out Transform turntablePivot, out Transform jarSquashRoot,
            out Transform fillContainer, out Transform fillBottomPoint)
        {
            GameObject stageRoot = new GameObject("Studio_Stage");

            CreateCleanPrimitive(PrimitiveType.Cylinder, "Podium_LowerBase", stageRoot.transform,
                new Vector3(0f, -0.36f, 0f), new Vector3(3.15f, 0.24f, 3.15f), marbleMat, true, true);

            GameObject turntableObj = new GameObject("Turntable_Pivot");
            turntableObj.transform.SetParent(stageRoot.transform, false);
            turntablePivot = turntableObj.transform;

            CreateCleanPrimitive(PrimitiveType.Cylinder, "Podium_MarbleTop", turntablePivot,
                new Vector3(0f, -0.08f, 0f), new Vector3(2.25f, 0.14f, 2.25f), marbleMat, true, true);

            CreateCleanPrimitive(PrimitiveType.Cylinder, "Podium_GoldTrim", turntablePivot,
                new Vector3(0f, -0.01f, 0f), new Vector3(2.30f, 0.025f, 2.30f), goldTrimMat, false, true);

            GameObject jarRootObj = new GameObject("GlassJar_Root");
            jarRootObj.transform.SetParent(turntablePivot, false);
            jarRootObj.transform.localPosition = new Vector3(0f, 0.07f, 0f);
            jarSquashRoot = jarRootObj.transform;

            CreateCleanPrimitive(PrimitiveType.Cylinder, "Jar_ThickBase", jarSquashRoot,
                new Vector3(0f, 0.06f, 0f), new Vector3(1.22f, 0.08f, 1.22f), glassRimMat, false, true);

            GameObject body = CreateCleanPrimitive(PrimitiveType.Cylinder, "Jar_GlassBody", jarSquashRoot,
                new Vector3(0f, 1.00f, 0f), new Vector3(1.24f, 0.94f, 1.24f), glassJarMat, false, false);
            body.GetComponent<MeshRenderer>().sortingOrder = 10;

            CreateCleanPrimitive(PrimitiveType.Cylinder, "Jar_TopRim", jarSquashRoot,
                new Vector3(0f, 1.94f, 0f), new Vector3(1.29f, 0.045f, 1.29f), glassRimMat, false, false);

            CreateCleanPrimitive(PrimitiveType.Cube, "Jar_SoftboxGlint_L", jarSquashRoot,
                new Vector3(-0.46f, 1.02f, -0.44f), new Vector3(0.08f, 1.56f, 0.01f), glassGlintMat, false, false)
                .transform.localRotation = Quaternion.Euler(0f, 44f, 0f);

            CreateCleanPrimitive(PrimitiveType.Cube, "Jar_SoftboxGlint_R", jarSquashRoot,
                new Vector3(0.49f, 1.06f, -0.41f), new Vector3(0.04f, 1.44f, 0.01f), glassGlintMat, false, false)
                .transform.localRotation = Quaternion.Euler(0f, -46f, 0f);

            GameObject fillObj = new GameObject("FillContainer");
            fillObj.transform.SetParent(jarSquashRoot, false);
            fillObj.transform.localPosition = new Vector3(0f, 0.17f, 0f);
            fillContainer = fillObj.transform;

            GameObject bottomPt = new GameObject("FillBottomPoint");
            bottomPt.transform.SetParent(fillContainer, false);
            fillBottomPoint = bottomPt.transform;
        }

        private static PourController.NozzleRig[] SetupPourMachine(
            Material silverBodyMat, Material chromeMat, Material tipMat, Material indicatorMat,
            Material baseResinMat, Material mistMat)
        {
            GameObject machineRoot = new GameObject("PourMachine");
            machineRoot.transform.position = new Vector3(0f, 3.35f, 0f);

            // Parlak fırçalanmış gümüş/metalik üst döküm gövdesi
            CreateCleanPrimitive(PrimitiveType.Cube, "Machine_Housing", machineRoot.transform,
                new Vector3(0f, 0.42f, 0f), new Vector3(2.85f, 0.62f, 1.02f), silverBodyMat, true, true);

            // Ön parlak krom vurgu şeridi
            CreateCleanPrimitive(PrimitiveType.Cube, "Machine_ChromeBar", machineRoot.transform,
                new Vector3(0f, 0.14f, -0.52f), new Vector3(2.90f, 0.11f, 0.08f), chromeMat, false, true);

            // Cam kavanozun şeffaflığını kapatmaması için arka kalın direk kaldırıldı;
            // yerine üstte zarif ve ince tavan askı kolları yerleştirildi
            CreateCleanPrimitive(PrimitiveType.Cylinder, "Machine_SlimArm_L", machineRoot.transform,
                new Vector3(-1.12f, 1.25f, 0.05f), new Vector3(0.11f, 0.65f, 0.11f), chromeMat, false, true);
            CreateCleanPrimitive(PrimitiveType.Cylinder, "Machine_SlimArm_R", machineRoot.transform,
                new Vector3(1.12f, 1.25f, 0.05f), new Vector3(0.11f, 0.65f, 0.11f), chromeMat, false, true);

            PourController.NozzleRig[] rigs = new PourController.NozzleRig[3];
            float[] xOffsets = { -0.78f, 0f, 0.78f };

            for (int i = 0; i < 3; i++)
            {
                GameObject pivot = new GameObject($"NozzlePivot_{i}");
                pivot.transform.SetParent(machineRoot.transform, false);
                pivot.transform.localPosition = new Vector3(xOffsets[i], -0.02f, 0f);

                CreateCleanPrimitive(PrimitiveType.Cylinder, "PistonShaft", pivot.transform,
                    new Vector3(0f, 0.08f, 0f), new Vector3(0.24f, 0.34f, 0.24f), chromeMat, true, true);

                GameObject indicator = CreateCleanPrimitive(PrimitiveType.Cylinder, "ColorCollar", pivot.transform,
                    new Vector3(0f, -0.18f, 0f), new Vector3(0.37f, 0.14f, 0.37f), indicatorMat, false, true);

                CreateCleanPrimitive(PrimitiveType.Cylinder, "SpoutTip", pivot.transform,
                    new Vector3(0f, -0.40f, 0f), new Vector3(0.20f, 0.16f, 0.20f), tipMat, false, true);

                GameObject tipPoint = new GameObject("TipPoint");
                tipPoint.transform.SetParent(pivot.transform, false);
                tipPoint.transform.localPosition = new Vector3(0f, -0.56f, 0f);

                GameObject stream = CreateCleanPrimitive(PrimitiveType.Cylinder, $"LiquidStream_{i}", machineRoot.transform,
                    Vector3.zero, new Vector3(0.095f, 0.8f, 0.095f), baseResinMat, false, false);
                stream.SetActive(false);

                ParticleSystem mist = CreateTipMistParticles(tipPoint.transform, mistMat);

                rigs[i] = new PourController.NozzleRig
                {
                    nozzlePivot = pivot.transform,
                    tipPoint = tipPoint.transform,
                    colorIndicatorRenderer = indicator.GetComponent<Renderer>(),
                    streamTransform = stream.transform,
                    streamRenderer = stream.GetComponent<Renderer>(),
                    tipMistParticles = mist
                };
            }

            return rigs;
        }

        private static ParticleSystem CreateTipMistParticles(Transform parent, Material mat)
        {
            GameObject go = new GameObject("TipMistParticles");
            go.transform.SetParent(parent, false);

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = 0.42f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.18f, 0.48f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.15f);
            main.startColor = new Color(1f, 1f, 1f, 0.45f);
            main.maxParticles = 30;

            var emission = ps.emission;
            emission.rateOverTime = 24f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 22f;
            shape.radius = 0.05f;
            shape.rotation = new Vector3(90f, 0f, 0f);

            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
            return ps;
        }

        private static ParticleSystem CreateImpactSparkleSystem(Material mat)
        {
            GameObject go = new GameObject("ImpactSparkleParticles");
            go.transform.position = new Vector3(0f, 0.5f, 0f);

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.55f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.45f, 1.35f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.14f);
            main.gravityModifier = 0.42f;
            main.maxParticles = 80;

            var emission = ps.emission;
            emission.rateOverTime = 44f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Hemisphere;
            shape.radius = 0.12f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.90f, 0.50f), 1f) },
                new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0f, 1f) }
            );
            col.color = g;

            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
            return ps;
        }

        private static ParticleSystem CreateGoldenStarBurstSystem(Material mat)
        {
            GameObject go = new GameObject("GoldenStarBurstParticles");
            go.transform.position = new Vector3(0f, 1.45f, 0f);

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 1.4f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.85f, 1.55f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.8f, 4.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.28f);
            main.gravityModifier = 0.25f;
            main.startColor = new Color(1.00f, 0.90f, 0.50f); // #FFE57F
            main.maxParticles = 90;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 48) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.55f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(new Color(1f, 0.95f, 0.72f), 0f), new GradientColorKey(new Color(1f, 0.78f, 0.18f), 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) }
            );
            col.color = g;

            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
            return ps;
        }

        private static ParticleSystem CreateCelebrationConfettiSystem(Material mat)
        {
            GameObject go = new GameObject("CelebrationConfetti");
            go.transform.position = new Vector3(0f, 2.3f, 0f);

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 1.6f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 4.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
            main.gravityModifier = 0.55f;
            main.maxParticles = 120;
            main.startColor = new ParticleSystem.MinMaxGradient(VividMagenta, ElectricBlue);

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 75) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.4f;

            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
            return ps;
        }

        // --- Tam Oyun Döngüsü Arayüzü ---

        private static UIController SetupFullUI(
            PourController pourController, TMP_FontAsset font,
            Sprite roundedSprite, Sprite circleSprite, Sprite starSprite,
            Sprite resetIcon, Sprite lockIcon, Sprite gearIcon, Sprite cityIcon, Sprite homeIcon,
            Sprite arrowRightIcon, Sprite arrowLeftIcon, Sprite gelGlossSprite)
        {
            GameObject esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
            esObj.AddComponent<InputSystemUIInputModule>();

            GameObject canvasObj = new GameObject("GlasFlow_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasObj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;

            UIController ui = canvasObj.AddComponent<UIController>();

            // 1. Oynanış HUD Paneli
            GameObject hudPanel = CreateFullRect("Gameplay_HUD", canvasObj.transform);
            BuildGameplayHUD(hudPanel.transform, pourController, font, roundedSprite, circleSprite, resetIcon, homeIcon, gelGlossSprite,
                out TextMeshProUGUI lvlText, out TextMeshProUGUI coinText, out Button resetBtn, out Button hudHomeBtn,
                out RectTransform targetLayerContainer, out PourHoldButton[] pourButtons, out Image fillProgressImg);

            // 2. Bölüm Sonu Kutlama Paneli
            GameObject compPanel = CreateFullRect("Completion_Panel", canvasObj.transform);
            BuildCompletionPanel(compPanel.transform, font, roundedSprite, starSprite, arrowRightIcon, cityIcon,
                out CanvasGroup compCg, out TextMeshProUGUI matchText, out TextMeshProUGUI rewardText,
                out Image[] starImgs, out Button nextBtn, out Button compCitiesBtn);

            // 3. Ana Menü Paneli (Açılışta görünür!)
            GameObject mainMenuPanel = CreateFullRect("MainMenu_Panel", canvasObj.transform);
            BuildMainMenu(mainMenuPanel.transform, font, roundedSprite, circleSprite, starSprite, gearIcon, cityIcon, gelGlossSprite,
                out TextMeshProUGUI menuStarsText, out TextMeshProUGUI menuCoinsText,
                out Button playBtn, out Button menuCitiesBtn, out Button menuSettingsBtn);

            // 4. 10 Şehir Seçim Paneli
            GameObject citiesPanel = CreateFullRect("Cities_Panel", canvasObj.transform);
            BuildCitiesPanel(citiesPanel.transform, font, roundedSprite, circleSprite, starSprite, arrowLeftIcon,
                out Transform cityListContainer, out TextMeshProUGUI citiesStarsText, out Button citiesBackBtn);

            // 5. 100'lü Bölüm Grid Paneli
            GameObject levelSelectPanel = CreateFullRect("LevelSelect_Panel", canvasObj.transform);
            BuildLevelSelectPanel(levelSelectPanel.transform, font, roundedSprite, circleSprite, starSprite, arrowLeftIcon,
                out TextMeshProUGUI lsCityTitle, out TextMeshProUGUI lsCityStarsText,
                out Transform levelGridContainer, out Button lsBackBtn);

            // 6. Ayarlar Modal Paneli
            GameObject settingsPanel = CreateFullRect("Settings_Panel", canvasObj.transform);
            BuildSettingsPanel(settingsPanel.transform, font, roundedSprite,
                out Button settingsCloseBtn, out Button soundToggleBtn, out TextMeshProUGUI soundLabel, out Image soundBg,
                out Button hapticsToggleBtn, out TextMeshProUGUI hapticsLabel, out Image hapticsBg);

            // UI başlangıç görünürlüğü
            mainMenuPanel.SetActive(true);
            hudPanel.SetActive(false);
            compPanel.SetActive(false);
            citiesPanel.SetActive(false);
            levelSelectPanel.SetActive(false);
            settingsPanel.SetActive(false);

            // UIController tüm serileştirilmiş referanslarını bağla
            SerializedObject uiSO = new SerializedObject(ui);
            uiSO.FindProperty("mainMenuPanel").objectReferenceValue = mainMenuPanel;
            uiSO.FindProperty("citiesPanel").objectReferenceValue = citiesPanel;
            uiSO.FindProperty("levelSelectPanel").objectReferenceValue = levelSelectPanel;
            uiSO.FindProperty("gameplayHudPanel").objectReferenceValue = hudPanel;
            uiSO.FindProperty("settingsPanel").objectReferenceValue = settingsPanel;
            uiSO.FindProperty("completionPanel").objectReferenceValue = compPanel;

            uiSO.FindProperty("menuTotalStarsText").objectReferenceValue = menuStarsText;
            uiSO.FindProperty("menuTotalCoinsText").objectReferenceValue = menuCoinsText;
            uiSO.FindProperty("playButton").objectReferenceValue = playBtn;
            uiSO.FindProperty("menuCitiesButton").objectReferenceValue = menuCitiesBtn;
            uiSO.FindProperty("menuSettingsButton").objectReferenceValue = menuSettingsBtn;

            uiSO.FindProperty("settingsCloseButton").objectReferenceValue = settingsCloseBtn;
            uiSO.FindProperty("soundToggleButton").objectReferenceValue = soundToggleBtn;
            uiSO.FindProperty("soundToggleLabel").objectReferenceValue = soundLabel;
            uiSO.FindProperty("soundToggleBg").objectReferenceValue = soundBg;
            uiSO.FindProperty("hapticsToggleButton").objectReferenceValue = hapticsToggleBtn;
            uiSO.FindProperty("hapticsToggleLabel").objectReferenceValue = hapticsLabel;
            uiSO.FindProperty("hapticsToggleBg").objectReferenceValue = hapticsBg;

            uiSO.FindProperty("cityListContainer").objectReferenceValue = cityListContainer;
            uiSO.FindProperty("citiesTotalStarsText").objectReferenceValue = citiesStarsText;
            uiSO.FindProperty("citiesBackButton").objectReferenceValue = citiesBackBtn;

            uiSO.FindProperty("levelSelectCityTitle").objectReferenceValue = lsCityTitle;
            uiSO.FindProperty("levelSelectCityStarsText").objectReferenceValue = lsCityStarsText;
            uiSO.FindProperty("levelGridContainer").objectReferenceValue = levelGridContainer;
            uiSO.FindProperty("levelSelectBackButton").objectReferenceValue = lsBackBtn;

            uiSO.FindProperty("levelText").objectReferenceValue = lvlText;
            uiSO.FindProperty("coinText").objectReferenceValue = coinText;
            uiSO.FindProperty("resetButton").objectReferenceValue = resetBtn;
            uiSO.FindProperty("hudHomeButton").objectReferenceValue = hudHomeBtn;
            uiSO.FindProperty("targetLayerContainer").objectReferenceValue = targetLayerContainer;
            uiSO.FindProperty("fillProgressBar").objectReferenceValue = fillProgressImg;

            uiSO.FindProperty("completionCanvasGroup").objectReferenceValue = compCg;
            uiSO.FindProperty("matchPercentText").objectReferenceValue = matchText;
            uiSO.FindProperty("rewardCoinText").objectReferenceValue = rewardText;
            uiSO.FindProperty("nextLevelButton").objectReferenceValue = nextBtn;
            uiSO.FindProperty("completionCitiesButton").objectReferenceValue = compCitiesBtn;

            uiSO.FindProperty("roundedSprite").objectReferenceValue = roundedSprite;
            uiSO.FindProperty("circleSprite").objectReferenceValue = circleSprite;
            uiSO.FindProperty("starSprite").objectReferenceValue = starSprite;
            uiSO.FindProperty("lockSprite").objectReferenceValue = lockIcon;
            uiSO.FindProperty("uiFont").objectReferenceValue = font;

            SerializedProperty btnsProp = uiSO.FindProperty("pourButtons");
            btnsProp.arraySize = 3;
            for (int i = 0; i < 3; i++) btnsProp.GetArrayElementAtIndex(i).objectReferenceValue = pourButtons[i];

            SerializedProperty starsProp = uiSO.FindProperty("starImages");
            starsProp.arraySize = 3;
            for (int i = 0; i < 3; i++) starsProp.GetArrayElementAtIndex(i).objectReferenceValue = starImgs[i];

            uiSO.ApplyModifiedPropertiesWithoutUndo();
            return ui;
        }

        private static void BuildMainMenu(
            Transform parent, TMP_FontAsset font, Sprite roundedSprite, Sprite circleSprite,
            Sprite starSprite, Sprite gearIcon, Sprite cityIcon, Sprite gelGlossSprite,
            out TextMeshProUGUI starsText, out TextMeshProUGUI coinsText,
            out Button playBtn, out Button citiesBtn, out Button settingsBtn)
        {
            // Üstte toplam Yıldız & Altın pill'leri
            GameObject starPill = CreatePanel("Menu_StarsPill", parent, roundedSprite, new Color(1f, 1f, 1f, 0.88f));
            RectTransform spRt = starPill.GetComponent<RectTransform>();
            spRt.anchorMin = new Vector2(0f, 1f);
            spRt.anchorMax = new Vector2(0f, 1f);
            spRt.pivot = new Vector2(0f, 1f);
            spRt.anchoredPosition = new Vector2(44f, -72f);
            spRt.sizeDelta = new Vector2(210f, 76f);
            starPill.AddComponent<Shadow>().effectColor = new Color(0.14f, 0.10f, 0.24f, 0.18f);

            GameObject sIcon = CreatePanel("StarIcon", starPill.transform, starSprite, AmberGold);
            RectTransform siRt = sIcon.GetComponent<RectTransform>();
            siRt.anchorMin = new Vector2(0f, 0.5f);
            siRt.anchorMax = new Vector2(0f, 0.5f);
            siRt.anchoredPosition = new Vector2(42f, 0f);
            siRt.sizeDelta = new Vector2(42f, 42f);
            starsText = CreateTMP("StarsText", starPill.transform, "0", 32f, new Color(0.20f, 0.16f, 0.28f), font);
            starsText.rectTransform.anchorMin = new Vector2(0.32f, 0f);
            starsText.rectTransform.anchorMax = new Vector2(0.94f, 1f);
            starsText.rectTransform.offsetMin = Vector2.zero;
            starsText.rectTransform.offsetMax = Vector2.zero;

            GameObject coinPill = CreatePanel("Menu_CoinsPill", parent, roundedSprite, new Color(1f, 1f, 1f, 0.88f));
            RectTransform cpRt = coinPill.GetComponent<RectTransform>();
            cpRt.anchorMin = new Vector2(1f, 1f);
            cpRt.anchorMax = new Vector2(1f, 1f);
            cpRt.pivot = new Vector2(1f, 1f);
            cpRt.anchoredPosition = new Vector2(-44f, -72f);
            cpRt.sizeDelta = new Vector2(210f, 76f);
            coinPill.AddComponent<Shadow>().effectColor = new Color(0.14f, 0.10f, 0.24f, 0.18f);

            GameObject cIcon = CreatePanel("CoinIcon", coinPill.transform, circleSprite, AmberGold);
            RectTransform ciRt = cIcon.GetComponent<RectTransform>();
            ciRt.anchorMin = new Vector2(0f, 0.5f);
            ciRt.anchorMax = new Vector2(0f, 0.5f);
            ciRt.anchoredPosition = new Vector2(42f, 0f);
            ciRt.sizeDelta = new Vector2(36f, 36f);
            coinsText = CreateTMP("CoinsText", coinPill.transform, "0", 32f, new Color(0.20f, 0.16f, 0.28f), font);
            coinsText.rectTransform.anchorMin = new Vector2(0.32f, 0f);
            coinsText.rectTransform.anchorMax = new Vector2(0.94f, 1f);
            coinsText.rectTransform.offsetMin = Vector2.zero;
            coinsText.rectTransform.offsetMax = Vector2.zero;

            // GlasFlow Başlık Logosu (üst-orta, kavanozu kapatmadan parlar)
            TextMeshProUGUI logo = CreateTMP("GlasFlow_Logo", parent, "GlasFlow", 116f, Color.white, font);
            RectTransform lRt = logo.rectTransform;
            lRt.anchorMin = new Vector2(0.5f, 1f);
            lRt.anchorMax = new Vector2(0.5f, 1f);
            lRt.anchoredPosition = new Vector2(0f, -268f);
            lRt.sizeDelta = new Vector2(900f, 145f);
            Shadow logoShadow = logo.gameObject.AddComponent<Shadow>();
            logoShadow.effectColor = new Color(0.22f, 0.14f, 0.45f, 0.35f);
            logoShadow.effectDistance = new Vector2(0f, -8f);

            TextMeshProUGUI studioTag = CreateTMP("Studio_Subtitle", parent, "MuMa Studio", 30f, new Color(1f, 1f, 1f, 0.90f), font);
            RectTransform subRt = studioTag.rectTransform;
            subRt.anchorMin = new Vector2(0.5f, 1f);
            subRt.anchorMax = new Vector2(0.5f, 1f);
            subRt.anchoredPosition = new Vector2(0f, -356f);
            subRt.sizeDelta = new Vector2(520f, 44f);

            // Büyük, parlak, nefes alma (pulse) animasyonlu OYNA butonu
            GameObject playOuter = CreatePanel("Play_Button", parent, roundedSprite, new Color(0.92f, 0.94f, 0.98f, 0.98f));
            RectTransform poRt = playOuter.GetComponent<RectTransform>();
            poRt.anchorMin = new Vector2(0.5f, 0f);
            poRt.anchorMax = new Vector2(0.5f, 0f);
            poRt.anchoredPosition = new Vector2(0f, 326f);
            poRt.sizeDelta = new Vector2(560f, 154f);
            playOuter.AddComponent<Shadow>().effectColor = new Color(0.14f, 0.08f, 0.30f, 0.32f);
            playOuter.AddComponent<PulseAnimation>();
            playBtn = playOuter.AddComponent<Button>();

            GameObject playFill = CreatePanel("PlayFill", playOuter.transform, roundedSprite, VividMagenta);
            playFill.GetComponent<Image>().raycastTarget = false;
            RectTransform pfRt = playFill.GetComponent<RectTransform>();
            pfRt.anchorMin = new Vector2(0.025f, 0.07f);
            pfRt.anchorMax = new Vector2(0.975f, 0.93f);
            pfRt.offsetMin = Vector2.zero;
            pfRt.offsetMax = Vector2.zero;

            GameObject playGloss = CreatePanel("PlayGloss", playFill.transform, gelGlossSprite, new Color(1f, 1f, 1f, 0.36f));
            RectTransform pgRt = playGloss.GetComponent<RectTransform>();
            pgRt.anchorMin = new Vector2(0.08f, 0.56f);
            pgRt.anchorMax = new Vector2(0.92f, 0.92f);
            pgRt.offsetMin = Vector2.zero;
            pgRt.offsetMax = Vector2.zero;
            playGloss.GetComponent<Image>().raycastTarget = false;

            TextMeshProUGUI playLabel = CreateTMP("PlayLabel", playFill.transform, "OYNA", 60f, Color.white, font);
            StretchFull(playLabel.rectTransform);

            // Alt Şehirler & Ayarlar butonları
            GameObject citiesObj = CreatePanel("Menu_CitiesButton", parent, roundedSprite, new Color(1f, 1f, 1f, 0.90f));
            RectTransform cbRt = citiesObj.GetComponent<RectTransform>();
            cbRt.anchorMin = new Vector2(0.5f, 0f);
            cbRt.anchorMax = new Vector2(0.5f, 0f);
            cbRt.anchoredPosition = new Vector2(-158f, 154f);
            cbRt.sizeDelta = new Vector2(280f, 108f);
            citiesObj.AddComponent<Shadow>().effectColor = new Color(0.14f, 0.10f, 0.24f, 0.20f);
            citiesBtn = citiesObj.AddComponent<Button>();

            GameObject cityIc = CreatePanel("Icon", citiesObj.transform, cityIcon, ElectricBlue);
            cityIc.GetComponent<Image>().raycastTarget = false;
            RectTransform cicRt = cityIc.GetComponent<RectTransform>();
            cicRt.anchorMin = new Vector2(0f, 0.5f);
            cicRt.anchorMax = new Vector2(0f, 0.5f);
            cicRt.anchoredPosition = new Vector2(48f, 0f);
            cicRt.sizeDelta = new Vector2(46f, 46f);
            TextMeshProUGUI citiesLbl = CreateTMP("Label", citiesObj.transform, "Şehirler", 34f, new Color(0.18f, 0.15f, 0.28f), font);
            citiesLbl.rectTransform.anchorMin = new Vector2(0.28f, 0f);
            citiesLbl.rectTransform.anchorMax = new Vector2(0.95f, 1f);
            citiesLbl.rectTransform.offsetMin = Vector2.zero;
            citiesLbl.rectTransform.offsetMax = Vector2.zero;

            GameObject settingsObj = CreatePanel("Menu_SettingsButton", parent, roundedSprite, new Color(1f, 1f, 1f, 0.90f));
            RectTransform sbRt = settingsObj.GetComponent<RectTransform>();
            sbRt.anchorMin = new Vector2(0.5f, 0f);
            sbRt.anchorMax = new Vector2(0.5f, 0f);
            sbRt.anchoredPosition = new Vector2(158f, 154f);
            sbRt.sizeDelta = new Vector2(280f, 108f);
            settingsObj.AddComponent<Shadow>().effectColor = new Color(0.14f, 0.10f, 0.24f, 0.20f);
            settingsBtn = settingsObj.AddComponent<Button>();

            GameObject gearIc = CreatePanel("Icon", settingsObj.transform, gearIcon, new Color(0.45f, 0.40f, 0.62f));
            gearIc.GetComponent<Image>().raycastTarget = false;
            RectTransform gicRt = gearIc.GetComponent<RectTransform>();
            gicRt.anchorMin = new Vector2(0f, 0.5f);
            gicRt.anchorMax = new Vector2(0f, 0.5f);
            gicRt.anchoredPosition = new Vector2(48f, 0f);
            gicRt.sizeDelta = new Vector2(44f, 44f);
            TextMeshProUGUI setLbl = CreateTMP("Label", settingsObj.transform, "Ayarlar", 34f, new Color(0.18f, 0.15f, 0.28f), font);
            setLbl.rectTransform.anchorMin = new Vector2(0.28f, 0f);
            setLbl.rectTransform.anchorMax = new Vector2(0.95f, 1f);
            setLbl.rectTransform.offsetMin = Vector2.zero;
            setLbl.rectTransform.offsetMax = Vector2.zero;
        }

        private static void BuildCitiesPanel(
            Transform parent, TMP_FontAsset font, Sprite roundedSprite, Sprite circleSprite,
            Sprite starSprite, Sprite arrowLeftIcon,
            out Transform cityListContainer, out TextMeshProUGUI totalStarsText, out Button backBtn)
        {
            GameObject dim = CreateFullRect("BackdropTint", parent);
            dim.AddComponent<Image>().color = new Color(0.16f, 0.12f, 0.28f, 0.42f);

            // Üst Başlık Çubuğu
            GameObject backObj = CreatePanel("Cities_BackButton", parent, circleSprite, new Color(1f, 1f, 1f, 0.92f));
            RectTransform bRt = backObj.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0f, 1f);
            bRt.anchorMax = new Vector2(0f, 1f);
            bRt.pivot = new Vector2(0f, 1f);
            bRt.anchoredPosition = new Vector2(44f, -72f);
            bRt.sizeDelta = new Vector2(88f, 88f);
            backBtn = backObj.AddComponent<Button>();
            GameObject bIcon = CreatePanel("Arrow", backObj.transform, arrowLeftIcon, new Color(0.20f, 0.16f, 0.30f));
            bIcon.GetComponent<Image>().raycastTarget = false;
            bIcon.GetComponent<RectTransform>().sizeDelta = new Vector2(42f, 42f);

            TextMeshProUGUI title = CreateTMP("Cities_Title", parent, "Şehirler", 54f, Color.white, font);
            RectTransform tRt = title.rectTransform;
            tRt.anchorMin = new Vector2(0.2f, 1f);
            tRt.anchorMax = new Vector2(0.8f, 1f);
            tRt.anchoredPosition = new Vector2(0f, -116f);
            tRt.sizeDelta = new Vector2(0f, 80f);

            GameObject starPill = CreatePanel("Cities_StarPill", parent, roundedSprite, new Color(1f, 1f, 1f, 0.90f));
            RectTransform spRt = starPill.GetComponent<RectTransform>();
            spRt.anchorMin = new Vector2(1f, 1f);
            spRt.anchorMax = new Vector2(1f, 1f);
            spRt.pivot = new Vector2(1f, 1f);
            spRt.anchoredPosition = new Vector2(-44f, -78f);
            spRt.sizeDelta = new Vector2(170f, 76f);
            GameObject si = CreatePanel("Star", starPill.transform, starSprite, AmberGold);
            si.GetComponent<RectTransform>().anchorMin = new Vector2(0f, 0.5f);
            si.GetComponent<RectTransform>().anchorMax = new Vector2(0f, 0.5f);
            si.GetComponent<RectTransform>().anchoredPosition = new Vector2(36f, 0f);
            si.GetComponent<RectTransform>().sizeDelta = new Vector2(36f, 36f);
            totalStarsText = CreateTMP("TotalStarsText", starPill.transform, "0", 28f, new Color(0.20f, 0.16f, 0.28f), font);
            totalStarsText.rectTransform.anchorMin = new Vector2(0.32f, 0f);
            totalStarsText.rectTransform.anchorMax = new Vector2(0.95f, 1f);
            totalStarsText.rectTransform.offsetMin = Vector2.zero;
            totalStarsText.rectTransform.offsetMax = Vector2.zero;

            // ScrollRect
            GameObject scrollObj = new GameObject("Cities_ScrollView", typeof(RectTransform), typeof(ScrollRect), typeof(Image));
            scrollObj.transform.SetParent(parent, false);
            RectTransform scRt = scrollObj.GetComponent<RectTransform>();
            scRt.anchorMin = new Vector2(0.04f, 0.04f);
            scRt.anchorMax = new Vector2(0.96f, 0.88f);
            scRt.offsetMin = Vector2.zero;
            scRt.offsetMax = Vector2.zero;
            scrollObj.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.01f);

            GameObject viewport = CreateFullRect("Viewport", scrollObj.transform);
            viewport.AddComponent<RectMask2D>();

            GameObject content = new GameObject("CityListContent", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            content.transform.SetParent(viewport.transform, false);
            RectTransform ctRt = content.GetComponent<RectTransform>();
            ctRt.anchorMin = new Vector2(0f, 1f);
            ctRt.anchorMax = new Vector2(1f, 1f);
            ctRt.pivot = new Vector2(0.5f, 1f);
            ctRt.sizeDelta = new Vector2(0f, 0f);

            VerticalLayoutGroup vlg = content.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 24f;
            vlg.padding = new RectOffset(14, 14, 18, 38);
            vlg.childControlHeight = false;
            vlg.childControlWidth = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            ContentSizeFitter csf = content.GetComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            ScrollRect sr = scrollObj.GetComponent<ScrollRect>();
            sr.viewport = viewport.GetComponent<RectTransform>();
            sr.content = ctRt;
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Elastic;

            cityListContainer = content.transform;
        }

        private static void BuildLevelSelectPanel(
            Transform parent, TMP_FontAsset font, Sprite roundedSprite, Sprite circleSprite,
            Sprite starSprite, Sprite arrowLeftIcon,
            out TextMeshProUGUI cityTitle, out TextMeshProUGUI cityStarsText,
            out Transform levelGridContainer, out Button backBtn)
        {
            GameObject dim = CreateFullRect("BackdropTint", parent);
            dim.AddComponent<Image>().color = new Color(0.16f, 0.12f, 0.28f, 0.44f);

            GameObject backObj = CreatePanel("LS_BackButton", parent, circleSprite, new Color(1f, 1f, 1f, 0.92f));
            RectTransform bRt = backObj.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0f, 1f);
            bRt.anchorMax = new Vector2(0f, 1f);
            bRt.pivot = new Vector2(0f, 1f);
            bRt.anchoredPosition = new Vector2(44f, -72f);
            bRt.sizeDelta = new Vector2(88f, 88f);
            backBtn = backObj.AddComponent<Button>();
            GameObject bIcon = CreatePanel("Arrow", backObj.transform, arrowLeftIcon, new Color(0.20f, 0.16f, 0.30f));
            bIcon.GetComponent<Image>().raycastTarget = false;
            bIcon.GetComponent<RectTransform>().sizeDelta = new Vector2(42f, 42f);

            cityTitle = CreateTMP("LS_CityTitle", parent, "İstanbul", 52f, Color.white, font);
            RectTransform tRt = cityTitle.rectTransform;
            tRt.anchorMin = new Vector2(0.18f, 1f);
            tRt.anchorMax = new Vector2(0.76f, 1f);
            tRt.anchoredPosition = new Vector2(0f, -116f);
            tRt.sizeDelta = new Vector2(0f, 80f);

            GameObject starPill = CreatePanel("LS_StarPill", parent, roundedSprite, new Color(1f, 1f, 1f, 0.90f));
            RectTransform spRt = starPill.GetComponent<RectTransform>();
            spRt.anchorMin = new Vector2(1f, 1f);
            spRt.anchorMax = new Vector2(1f, 1f);
            spRt.pivot = new Vector2(1f, 1f);
            spRt.anchoredPosition = new Vector2(-44f, -78f);
            spRt.sizeDelta = new Vector2(210f, 76f);
            GameObject si = CreatePanel("Star", starPill.transform, starSprite, AmberGold);
            si.GetComponent<RectTransform>().anchorMin = new Vector2(0f, 0.5f);
            si.GetComponent<RectTransform>().anchorMax = new Vector2(0f, 0.5f);
            si.GetComponent<RectTransform>().anchoredPosition = new Vector2(34f, 0f);
            si.GetComponent<RectTransform>().sizeDelta = new Vector2(34f, 34f);
            cityStarsText = CreateTMP("CityStarsText", starPill.transform, "0/300", 26f, new Color(0.20f, 0.16f, 0.28f), font);
            cityStarsText.rectTransform.anchorMin = new Vector2(0.26f, 0f);
            cityStarsText.rectTransform.anchorMax = new Vector2(0.95f, 1f);
            cityStarsText.rectTransform.offsetMin = Vector2.zero;
            cityStarsText.rectTransform.offsetMax = Vector2.zero;

            // 100 Bölümlük Grid ScrollView (5 sütun x 20 satır)
            GameObject scrollObj = new GameObject("Levels_ScrollView", typeof(RectTransform), typeof(ScrollRect), typeof(Image));
            scrollObj.transform.SetParent(parent, false);
            RectTransform scRt = scrollObj.GetComponent<RectTransform>();
            scRt.anchorMin = new Vector2(0.04f, 0.04f);
            scRt.anchorMax = new Vector2(0.96f, 0.88f);
            scRt.offsetMin = Vector2.zero;
            scRt.offsetMax = Vector2.zero;
            scrollObj.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.01f);

            GameObject viewport = CreateFullRect("Viewport", scrollObj.transform);
            viewport.AddComponent<RectMask2D>();

            GameObject content = new GameObject("LevelGridContent", typeof(RectTransform), typeof(GridLayoutGroup), typeof(ContentSizeFitter));
            content.transform.SetParent(viewport.transform, false);
            RectTransform ctRt = content.GetComponent<RectTransform>();
            ctRt.anchorMin = new Vector2(0f, 1f);
            ctRt.anchorMax = new Vector2(1f, 1f);
            ctRt.pivot = new Vector2(0.5f, 1f);
            ctRt.sizeDelta = new Vector2(0f, 0f);

            GridLayoutGroup glg = content.GetComponent<GridLayoutGroup>();
            glg.cellSize = new Vector2(172f, 148f);
            glg.spacing = new Vector2(18f, 18f);
            glg.padding = new RectOffset(14, 14, 18, 38);
            glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            glg.constraintCount = 5;
            glg.childAlignment = TextAnchor.UpperCenter;

            ContentSizeFitter csf = content.GetComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            ScrollRect sr = scrollObj.GetComponent<ScrollRect>();
            sr.viewport = viewport.GetComponent<RectTransform>();
            sr.content = ctRt;
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Elastic;

            levelGridContainer = content.transform;
        }

        private static void BuildSettingsPanel(
            Transform parent, TMP_FontAsset font, Sprite roundedSprite,
            out Button closeBtn, out Button soundBtn, out TextMeshProUGUI soundLabel, out Image soundBg,
            out Button hapticsBtn, out TextMeshProUGUI hapticsLabel, out Image hapticsBg)
        {
            GameObject dim = CreateFullRect("Settings_Dim", parent);
            dim.AddComponent<Image>().color = new Color(0.12f, 0.08f, 0.22f, 0.52f);

            GameObject card = CreatePanel("Settings_Card", parent, roundedSprite, new Color(1f, 1f, 1f, 0.96f));
            RectTransform cRt = card.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.5f, 0.5f);
            cRt.anchorMax = new Vector2(0.5f, 0.5f);
            cRt.sizeDelta = new Vector2(720f, 560f);
            card.AddComponent<Shadow>().effectColor = new Color(0.12f, 0.08f, 0.22f, 0.28f);

            TextMeshProUGUI title = CreateTMP("Title", card.transform, "Ayarlar", 52f, new Color(0.18f, 0.14f, 0.28f), font);
            title.rectTransform.anchorMin = new Vector2(0.1f, 0.74f);
            title.rectTransform.anchorMax = new Vector2(0.9f, 0.92f);
            title.rectTransform.offsetMin = Vector2.zero;
            title.rectTransform.offsetMax = Vector2.zero;

            // Ses Satırı
            TextMeshProUGUI sRowLbl = CreateTMP("SoundRowLabel", card.transform, "Ses Efektleri", 36f, new Color(0.24f, 0.20f, 0.34f), font);
            sRowLbl.alignment = TextAlignmentOptions.Left;
            sRowLbl.rectTransform.anchorMin = new Vector2(0.08f, 0.50f);
            sRowLbl.rectTransform.anchorMax = new Vector2(0.56f, 0.66f);
            sRowLbl.rectTransform.offsetMin = Vector2.zero;
            sRowLbl.rectTransform.offsetMax = Vector2.zero;

            GameObject sToggle = CreatePanel("SoundToggle", card.transform, roundedSprite, new Color(0.14f, 0.80f, 0.54f));
            RectTransform stRt = sToggle.GetComponent<RectTransform>();
            stRt.anchorMin = new Vector2(0.75f, 0.58f);
            stRt.anchorMax = new Vector2(0.75f, 0.58f);
            stRt.sizeDelta = new Vector2(210f, 78f);
            soundBg = sToggle.GetComponent<Image>();
            soundBtn = sToggle.AddComponent<Button>();
            soundLabel = CreateTMP("Label", sToggle.transform, "AÇIK", 30f, Color.white, font);
            StretchFull(soundLabel.rectTransform);

            // Titreşim Satırı
            TextMeshProUGUI hRowLbl = CreateTMP("HapticsRowLabel", card.transform, "Titreşim", 36f, new Color(0.24f, 0.20f, 0.34f), font);
            hRowLbl.alignment = TextAlignmentOptions.Left;
            hRowLbl.rectTransform.anchorMin = new Vector2(0.08f, 0.30f);
            hRowLbl.rectTransform.anchorMax = new Vector2(0.56f, 0.46f);
            hRowLbl.rectTransform.offsetMin = Vector2.zero;
            hRowLbl.rectTransform.offsetMax = Vector2.zero;

            GameObject hToggle = CreatePanel("HapticsToggle", card.transform, roundedSprite, new Color(0.14f, 0.80f, 0.54f));
            RectTransform htRt = hToggle.GetComponent<RectTransform>();
            htRt.anchorMin = new Vector2(0.75f, 0.38f);
            htRt.anchorMax = new Vector2(0.75f, 0.38f);
            htRt.sizeDelta = new Vector2(210f, 78f);
            hapticsBg = hToggle.GetComponent<Image>();
            hapticsBtn = hToggle.AddComponent<Button>();
            hapticsLabel = CreateTMP("Label", hToggle.transform, "AÇIK", 30f, Color.white, font);
            StretchFull(hapticsLabel.rectTransform);

            // Kapat Butonu
            GameObject closeObj = CreatePanel("CloseButton", card.transform, roundedSprite, ElectricBlue);
            RectTransform clRt = closeObj.GetComponent<RectTransform>();
            clRt.anchorMin = new Vector2(0.5f, 0.14f);
            clRt.anchorMax = new Vector2(0.5f, 0.14f);
            clRt.sizeDelta = new Vector2(300f, 92f);
            closeBtn = closeObj.AddComponent<Button>();
            TextMeshProUGUI clLbl = CreateTMP("Label", closeObj.transform, "Tamam", 36f, Color.white, font);
            StretchFull(clLbl.rectTransform);
        }

        private static void BuildGameplayHUD(
            Transform parent, PourController pourController, TMP_FontAsset font,
            Sprite roundedSprite, Sprite circleSprite, Sprite resetIcon, Sprite homeIcon, Sprite gelGlossSprite,
            out TextMeshProUGUI lvlText, out TextMeshProUGUI coinText,
            out Button resetBtn, out Button homeBtn,
            out RectTransform targetLayerContainer, out PourHoldButton[] pourButtons, out Image fillProgressImg)
        {
            // Sol Üst: TARGET (Hedef Kavanoz) Kartı
            GameObject targetCard = CreatePanel("Target_Card", parent, roundedSprite, new Color(1f, 1f, 1f, 0.88f));
            RectTransform targetRt = targetCard.GetComponent<RectTransform>();
            targetRt.anchorMin = new Vector2(0f, 1f);
            targetRt.anchorMax = new Vector2(0f, 1f);
            targetRt.pivot = new Vector2(0f, 1f);
            targetRt.anchoredPosition = new Vector2(44f, -72f);
            targetRt.sizeDelta = new Vector2(198f, 278f);
            targetCard.AddComponent<Shadow>().effectColor = new Color(0.16f, 0.10f, 0.28f, 0.22f);

            TextMeshProUGUI targetTitle = CreateTMP("Target_Title", targetCard.transform, "TARGET", 24f, new Color(0.24f, 0.20f, 0.34f), font);
            RectTransform ttRt = targetTitle.rectTransform;
            ttRt.anchorMin = new Vector2(0f, 1f);
            ttRt.anchorMax = new Vector2(1f, 1f);
            ttRt.anchoredPosition = new Vector2(0f, -26f);
            ttRt.sizeDelta = new Vector2(0f, 36f);

            GameObject jarFrame = CreatePanel("Target_JarFrame", targetCard.transform, roundedSprite, new Color(0.90f, 0.91f, 0.96f, 0.82f));
            RectTransform jfRt = jarFrame.GetComponent<RectTransform>();
            jfRt.anchorMin = new Vector2(0.5f, 0f);
            jfRt.anchorMax = new Vector2(0.5f, 0f);
            jfRt.pivot = new Vector2(0.5f, 0f);
            jfRt.anchoredPosition = new Vector2(0f, 22f);
            jfRt.sizeDelta = new Vector2(138f, 198f);

            GameObject layerContainerObj = new GameObject("TargetLayerContainer", typeof(RectTransform));
            layerContainerObj.transform.SetParent(jarFrame.transform, false);
            RectTransform lcRt = layerContainerObj.GetComponent<RectTransform>();
            lcRt.anchorMin = new Vector2(0.08f, 0.06f);
            lcRt.anchorMax = new Vector2(0.92f, 0.94f);
            lcRt.offsetMin = Vector2.zero;
            lcRt.offsetMax = Vector2.zero;
            targetLayerContainer = lcRt;

            // Sağ Üst: Bölüm (1-1), Altın ve ikon butonlar
            GameObject lvlPill = CreatePanel("Level_Pill", parent, roundedSprite, new Color(1f, 1f, 1f, 0.88f));
            RectTransform lvlRt = lvlPill.GetComponent<RectTransform>();
            lvlRt.anchorMin = new Vector2(1f, 1f);
            lvlRt.anchorMax = new Vector2(1f, 1f);
            lvlRt.pivot = new Vector2(1f, 1f);
            lvlRt.anchoredPosition = new Vector2(-44f, -72f);
            lvlRt.sizeDelta = new Vector2(190f, 70f);
            lvlPill.AddComponent<Shadow>().effectColor = new Color(0.16f, 0.10f, 0.28f, 0.16f);
            lvlText = CreateTMP("Level_Text", lvlPill.transform, "1-1", 32f, new Color(0.18f, 0.15f, 0.28f), font);
            StretchFull(lvlText.rectTransform);

            GameObject coinPill = CreatePanel("Coin_Pill", parent, roundedSprite, new Color(1f, 1f, 1f, 0.88f));
            RectTransform coinRt = coinPill.GetComponent<RectTransform>();
            coinRt.anchorMin = new Vector2(1f, 1f);
            coinRt.anchorMax = new Vector2(1f, 1f);
            coinRt.pivot = new Vector2(1f, 1f);
            coinRt.anchoredPosition = new Vector2(-44f, -158f);
            coinRt.sizeDelta = new Vector2(190f, 64f);
            GameObject coinDot = CreatePanel("Coin_Icon", coinPill.transform, circleSprite, AmberGold);
            coinDot.GetComponent<RectTransform>().anchorMin = new Vector2(0f, 0.5f);
            coinDot.GetComponent<RectTransform>().anchorMax = new Vector2(0f, 0.5f);
            coinDot.GetComponent<RectTransform>().anchoredPosition = new Vector2(36f, 0f);
            coinDot.GetComponent<RectTransform>().sizeDelta = new Vector2(32f, 32f);
            coinText = CreateTMP("Coin_Text", coinPill.transform, "0", 28f, new Color(0.24f, 0.20f, 0.14f), font);
            coinText.rectTransform.anchorMin = new Vector2(0.26f, 0f);
            coinText.rectTransform.anchorMax = new Vector2(0.94f, 1f);
            coinText.rectTransform.offsetMin = Vector2.zero;
            coinText.rectTransform.offsetMax = Vector2.zero;

            // Sıfırlama İkon Butonu (\u21BB yerine prosedürel ResetIcon sprite -> sıfır uyarı!)
            GameObject resetObj = CreatePanel("Reset_Button", parent, circleSprite, new Color(1f, 1f, 1f, 0.88f));
            RectTransform resetRt = resetObj.GetComponent<RectTransform>();
            resetRt.anchorMin = new Vector2(1f, 1f);
            resetRt.anchorMax = new Vector2(1f, 1f);
            resetRt.pivot = new Vector2(1f, 1f);
            resetRt.anchoredPosition = new Vector2(-44f, -240f);
            resetRt.sizeDelta = new Vector2(76f, 76f);
            resetBtn = resetObj.AddComponent<Button>();
            GameObject resetSpriteObj = CreatePanel("Reset_Icon", resetObj.transform, resetIcon, new Color(0.24f, 0.20f, 0.34f));
            resetSpriteObj.GetComponent<RectTransform>().sizeDelta = new Vector2(42f, 42f);
            resetSpriteObj.GetComponent<Image>().raycastTarget = false;

            // Ana Menüye Dön İkon Butonu
            GameObject homeObj = CreatePanel("Home_Button", parent, circleSprite, new Color(1f, 1f, 1f, 0.88f));
            RectTransform homeRt = homeObj.GetComponent<RectTransform>();
            homeRt.anchorMin = new Vector2(1f, 1f);
            homeRt.anchorMax = new Vector2(1f, 1f);
            homeRt.pivot = new Vector2(1f, 1f);
            homeRt.anchoredPosition = new Vector2(-136f, -240f);
            homeRt.sizeDelta = new Vector2(76f, 76f);
            homeBtn = homeObj.AddComponent<Button>();
            GameObject homeSpriteObj = CreatePanel("Home_Icon", homeObj.transform, homeIcon, new Color(0.24f, 0.20f, 0.34f));
            homeSpriteObj.GetComponent<RectTransform>().sizeDelta = new Vector2(40f, 40f);
            homeSpriteObj.GetComponent<Image>().raycastTarget = false;

            // İnce Doluluk Çubuğu
            GameObject progBg = CreatePanel("FillBar_BG", parent, roundedSprite, new Color(1f, 1f, 1f, 0.50f));
            RectTransform progBgRt = progBg.GetComponent<RectTransform>();
            progBgRt.anchorMin = new Vector2(0.5f, 0f);
            progBgRt.anchorMax = new Vector2(0.5f, 0f);
            progBgRt.anchoredPosition = new Vector2(0f, 344f);
            progBgRt.sizeDelta = new Vector2(760f, 18f);

            GameObject progFill = CreatePanel("FillBar_Progress", progBg.transform, roundedSprite, ElectricBlue);
            StretchFull(progFill.GetComponent<RectTransform>());
            fillProgressImg = progFill.GetComponent<Image>();
            fillProgressImg.type = Image.Type.Filled;
            fillProgressImg.fillMethod = Image.FillMethod.Horizontal;
            fillProgressImg.fillAmount = 0f;

            // Alt 3 Parlak Bombe/Jel Görünümlü & Metalik Gümüş Halkalı Buton
            pourButtons = new PourHoldButton[3];
            float[] btnX = { -290f, 0f, 290f };
            Color[] defaults = { ElectricBlue, VividMagenta, AmberGold };

            for (int i = 0; i < 3; i++)
            {
                // Fırçalanmış metalik gümüş dış halka
                GameObject btnOuter = CreatePanel($"PourButton_{i}", parent, roundedSprite, new Color(0.82f, 0.85f, 0.90f, 1f));
                RectTransform outerRt = btnOuter.GetComponent<RectTransform>();
                outerRt.anchorMin = new Vector2(0.5f, 0f);
                outerRt.anchorMax = new Vector2(0.5f, 0f);
                outerRt.anchoredPosition = new Vector2(btnX[i], 184f);
                outerRt.sizeDelta = new Vector2(236f, 236f);
                btnOuter.AddComponent<Shadow>().effectColor = new Color(0.12f, 0.08f, 0.24f, 0.34f);
                btnOuter.GetComponent<Shadow>().effectDistance = new Vector2(0f, -12f);

                Image ringImg = btnOuter.GetComponent<Image>();

                // Canlı, doygun bombe/jel gövdesi
                GameObject btnCore = CreatePanel("ColorFill", btnOuter.transform, roundedSprite, defaults[i]);
                RectTransform coreRt = btnCore.GetComponent<RectTransform>();
                coreRt.anchorMin = new Vector2(0.085f, 0.085f);
                coreRt.anchorMax = new Vector2(0.915f, 0.915f);
                coreRt.offsetMin = Vector2.zero;
                coreRt.offsetMax = Vector2.zero;
                Image coreImg = btnCore.GetComponent<Image>();

                // Bombe üst jel parlaması
                GameObject gloss = CreatePanel("GelGlossHighlight", btnCore.transform, gelGlossSprite, new Color(1f, 1f, 1f, 0.44f));
                RectTransform gRt = gloss.GetComponent<RectTransform>();
                gRt.anchorMin = new Vector2(0.12f, 0.58f);
                gRt.anchorMax = new Vector2(0.88f, 0.92f);
                gRt.offsetMin = Vector2.zero;
                gRt.offsetMax = Vector2.zero;
                gloss.GetComponent<Image>().raycastTarget = false;

                PourHoldButton holdBtn = btnOuter.AddComponent<PourHoldButton>();
                holdBtn.Initialize(i, pourController);

                SerializedObject hbSO = new SerializedObject(holdBtn);
                hbSO.FindProperty("colorIndex").intValue = i;
                hbSO.FindProperty("pourController").objectReferenceValue = pourController;
                hbSO.FindProperty("colorFillImage").objectReferenceValue = coreImg;
                hbSO.FindProperty("glowRingImage").objectReferenceValue = ringImg;
                hbSO.ApplyModifiedPropertiesWithoutUndo();

                pourButtons[i] = holdBtn;
            }
        }

        private static void BuildCompletionPanel(
            Transform parent, TMP_FontAsset font, Sprite roundedSprite,
            Sprite starSprite, Sprite arrowRightIcon, Sprite cityIcon,
            out CanvasGroup compCg, out TextMeshProUGUI matchText, out TextMeshProUGUI rewardText,
            out Image[] starImgs, out Button nextBtn, out Button citiesBtn)
        {
            compCg = parent.gameObject.AddComponent<CanvasGroup>();
            Image dim = parent.gameObject.AddComponent<Image>();
            dim.color = new Color(0.14f, 0.10f, 0.24f, 0.44f);

            GameObject card = CreatePanel("Completion_Card", parent, roundedSprite, new Color(1f, 1f, 1f, 0.96f));
            RectTransform ccRt = card.GetComponent<RectTransform>();
            ccRt.anchorMin = new Vector2(0.5f, 0.5f);
            ccRt.anchorMax = new Vector2(0.5f, 0.5f);
            ccRt.sizeDelta = new Vector2(780f, 700f);
            card.AddComponent<Shadow>().effectColor = new Color(0.10f, 0.08f, 0.20f, 0.28f);

            matchText = CreateTMP("MatchPercent_Text", card.transform, "MATCH %96", 68f, new Color(0.18f, 0.14f, 0.28f), font);
            matchText.rectTransform.anchorMin = new Vector2(0.05f, 0.72f);
            matchText.rectTransform.anchorMax = new Vector2(0.95f, 0.92f);
            matchText.rectTransform.offsetMin = Vector2.zero;
            matchText.rectTransform.offsetMax = Vector2.zero;

            starImgs = new Image[3];
            float[] starX = { -164f, 0f, 164f };
            float[] starY = { 46f, 72f, 46f };
            for (int s = 0; s < 3; s++)
            {
                GameObject starObj = CreatePanel($"Star_{s}", card.transform, starSprite, AmberGold);
                RectTransform stRt = starObj.GetComponent<RectTransform>();
                stRt.anchorMin = new Vector2(0.5f, 0.5f);
                stRt.anchorMax = new Vector2(0.5f, 0.5f);
                stRt.anchoredPosition = new Vector2(starX[s], starY[s]);
                stRt.sizeDelta = new Vector2(130f, 130f);
                starImgs[s] = starObj.GetComponent<Image>();
            }

            rewardText = CreateTMP("Reward_Coin_Text", card.transform, "+100", 44f, new Color(0.88f, 0.62f, 0.04f), font);
            rewardText.rectTransform.anchorMin = new Vector2(0.2f, 0.34f);
            rewardText.rectTransform.anchorMax = new Vector2(0.8f, 0.46f);
            rewardText.rectTransform.offsetMin = Vector2.zero;
            rewardText.rectTransform.offsetMax = Vector2.zero;

            // Yeşil Sonraki Bölüm butonu (prosedürel sağ ok sprite'ı ile)
            GameObject nextObj = CreatePanel("NextLevel_Button", card.transform, roundedSprite, new Color(0.14f, 0.82f, 0.50f));
            RectTransform nbRt = nextObj.GetComponent<RectTransform>();
            nbRt.anchorMin = new Vector2(0.5f, 0.21f);
            nbRt.anchorMax = new Vector2(0.5f, 0.21f);
            nbRt.sizeDelta = new Vector2(460f, 112f);
            nextObj.AddComponent<Shadow>().effectColor = new Color(0.06f, 0.42f, 0.24f, 0.30f);
            nextBtn = nextObj.AddComponent<Button>();

            TextMeshProUGUI nextLbl = CreateTMP("NextLabel", nextObj.transform, "Sonraki Bölüm", 36f, Color.white, font);
            nextLbl.rectTransform.anchorMin = new Vector2(0.08f, 0f);
            nextLbl.rectTransform.anchorMax = new Vector2(0.78f, 1f);
            nextLbl.rectTransform.offsetMin = Vector2.zero;
            nextLbl.rectTransform.offsetMax = Vector2.zero;

            GameObject nextArrow = CreatePanel("ArrowRight", nextObj.transform, arrowRightIcon, Color.white);
            RectTransform naRt = nextArrow.GetComponent<RectTransform>();
            naRt.anchorMin = new Vector2(0.86f, 0.5f);
            naRt.anchorMax = new Vector2(0.86f, 0.5f);
            naRt.sizeDelta = new Vector2(42f, 42f);
            nextArrow.GetComponent<Image>().raycastTarget = false;

            // Şehirler butonu
            GameObject citiesObj = CreatePanel("Completion_CitiesButton", card.transform, roundedSprite, new Color(0.92f, 0.92f, 0.96f));
            RectTransform cbRt = citiesObj.GetComponent<RectTransform>();
            cbRt.anchorMin = new Vector2(0.5f, 0.08f);
            cbRt.anchorMax = new Vector2(0.5f, 0.08f);
            cbRt.sizeDelta = new Vector2(320f, 76f);
            citiesBtn = citiesObj.AddComponent<Button>();

            GameObject cIc = CreatePanel("CityIcon", citiesObj.transform, cityIcon, ElectricBlue);
            cIc.GetComponent<Image>().raycastTarget = false;
            RectTransform ciRt = cIc.GetComponent<RectTransform>();
            ciRt.anchorMin = new Vector2(0.18f, 0.5f);
            ciRt.anchorMax = new Vector2(0.18f, 0.5f);
            ciRt.sizeDelta = new Vector2(34f, 34f);
            TextMeshProUGUI cLbl = CreateTMP("Label", citiesObj.transform, "Şehirler", 30f, new Color(0.20f, 0.16f, 0.30f), font);
            cLbl.rectTransform.anchorMin = new Vector2(0.26f, 0f);
            cLbl.rectTransform.anchorMax = new Vector2(0.94f, 1f);
            cLbl.rectTransform.offsetMin = Vector2.zero;
            cLbl.rectTransform.offsetMax = Vector2.zero;
        }

        // --- Türkçe Destekli Dinamik TMP Font Üreticisi ---

        private static TMP_FontAsset CreateOrLoadTurkishTMPFont()
        {
            string assetPath = FontFolder + "/GlasFlow_TurkishSDF.asset";
            TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (existing != null)
            {
                return existing;
            }

            Font sourceTtf = AssetDatabase.LoadAssetAtPath<Font>("Assets/TextMesh Pro/Fonts/LiberationSans.ttf");
            if (sourceTtf == null)
            {
                string[] guids = AssetDatabase.FindAssets("t:TMP_FontAsset");
                return guids.Length > 0 ? AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guids[0])) : null;
            }

            TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(
                sourceTtf, 64, 6, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            fontAsset.name = "GlasFlow_TurkishSDF";

            // Temel ASCII + tüm Türkçe karakterleri önceden atlas içine ekle (sıfır uyarı!)
            string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789.,!?+-*/%():#&'\" ÇçĞğİıÖöŞşÜü";
            fontAsset.TryAddCharacters(chars, out _);

            AssetDatabase.CreateAsset(fontAsset, assetPath);
            if (fontAsset.atlasTexture != null)
            {
                fontAsset.atlasTexture.name = "GlasFlow_TurkishSDF_Atlas";
                AssetDatabase.AddObjectToAsset(fontAsset.atlasTexture, fontAsset);
            }
            if (fontAsset.material != null)
            {
                fontAsset.material.name = "GlasFlow_TurkishSDF_Material";
                AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
            }

            EditorUtility.SetDirty(fontAsset);
            AssetDatabase.SaveAssets();
            return fontAsset;
        }

        // --- Yardımcılar ---

        private static GameObject CreateFullRect(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            StretchFull(go.GetComponent<RectTransform>());
            return go;
        }

        private static GameObject CreateCleanPrimitive(PrimitiveType type, string name, Transform parent,
            Vector3 localPos, Vector3 localScale, Material mat, bool castShadows, bool receiveShadows)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            Object.DestroyImmediate(go.GetComponent<Collider>());

            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            mr.receiveShadows = receiveShadows;
            return go;
        }

        private static GameObject CreatePanel(string name, Transform parent, Sprite sprite, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            Image img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.type = sprite != null && sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            img.color = color;
            return go;
        }

        private static TextMeshProUGUI CreateTMP(string name, Transform parent, string text, float size, Color color, TMP_FontAsset font)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            tmp.raycastTarget = false;
            if (font != null) tmp.font = font;
            return tmp;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        // --- Materyaller ---

        private static Material CreateLitMaterial(string path, Color color, float smoothness, float metallic, Texture2D mainTex)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            if (mainTex != null) mat.SetTexture("_BaseMap", mainTex);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateResinGelMaterial(string path, Color color, float smoothness)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 1f);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", 0.08f);
            mat.SetFloat("_SpecularHighlights", 1f);
            mat.SetFloat("_EnvironmentReflections", 1f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent - 10;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateGlassMaterial(string path, Color color, float smoothness)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", 0.08f);
            mat.SetFloat("_SpecularHighlights", 1f);
            mat.SetFloat("_EnvironmentReflections", 1f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateUnlitTextureMaterial(string path, Texture2D tex, Color tint)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", tint);
            if (tex != null) mat.SetTexture("_BaseMap", tex);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateParticleMaterial(string path, Texture2D tex, bool additive)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader s = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                if (s == null) s = Shader.Find("Universal Render Pipeline/Unlit");
                mat = new Material(s);
                AssetDatabase.CreateAsset(mat, path);
            }
            if (tex != null && mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", additive ? 2f : 0f);
            mat.renderQueue = (int)RenderQueue.Transparent + 50;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // --- Prosedürel Doku & İkon Sprite Üreticileri ---

        private static Texture2D GenerateVibrantBackdropTexture(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            // Üst: Yumuşak lavanta-mor, Orta: Pastel leylak, Alt: Sıcak şeftali-krem
            Color top = new Color(0.48f, 0.39f, 0.65f);
            Color mid = new Color(0.68f, 0.56f, 0.76f);
            Color bottom = new Color(0.98f, 0.87f, 0.83f);
            Color glow = new Color(0.98f, 0.92f, 0.94f);

            for (int y = 0; y < h; y++)
            {
                float ny = (float)y / (h - 1);
                Color grad = ny < 0.48f
                    ? Color.Lerp(bottom, mid, ny / 0.48f)
                    : Color.Lerp(mid, top, (ny - 0.48f) / 0.52f);

                for (int x = 0; x < w; x++)
                {
                    float nx = (float)x / (w - 1);
                    float dx = (nx - 0.5f) * 1.45f;
                    float dy = (ny - 0.46f) * 1.12f;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float g = Mathf.Clamp01(1f - dist * 1.08f);
                    g = g * g * 0.20f;
                    tex.SetPixel(x, y, Color.Lerp(grad, glow, g));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D GenerateMarbleTexture(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color baseCol = new Color(0.97f, 0.96f, 0.95f);
            Color veinCol = new Color(0.84f, 0.82f, 0.88f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float nx = (float)x / w;
                    float ny = (float)y / h;
                    float n = Mathf.PerlinNoise(nx * 5f + 1.3f, ny * 5f + 2.7f) * 0.65f
                            + Mathf.PerlinNoise(nx * 12f + 4.1f, ny * 12f + 0.9f) * 0.35f;
                    float vein = Mathf.Pow(Mathf.Abs(Mathf.Sin((nx * 3.2f + ny * 2.1f + n * 1.9f) * Mathf.PI)), 10f);
                    tex.SetPixel(x, y, Color.Lerp(baseCol, veinCol, Mathf.Clamp01(1f - vein) * 0.5f));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D GenerateSparkleTexture(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = (x - w * 0.5f) / (w * 0.5f);
                    float dy = (y - h * 0.5f) / (h * 0.5f);
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float core = Mathf.Clamp01(1f - dist);
                    float rays = Mathf.Clamp01(1f - Mathf.Abs(dx) * 9f) * Mathf.Clamp01(1f - Mathf.Abs(dy))
                               + Mathf.Clamp01(1f - Mathf.Abs(dy) * 9f) * Mathf.Clamp01(1f - Mathf.Abs(dx));
                    float alpha = Mathf.Clamp01(Mathf.Pow(core, 2.2f) + rays * 0.48f * core);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D GenerateGoldStarTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float center = size * 0.5f;
            float outerR = size * 0.45f;
            float innerR = size * 0.20f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float angle = Mathf.Atan2(dy, dx) - Mathf.PI * 0.5f;
                    float sector = Mathf.PI / 5f;
                    float a = Mathf.Repeat(angle + sector, sector * 2f) - sector;
                    float starR = Mathf.Lerp(outerR, innerR, Mathf.Abs(a) / sector);
                    float alpha = Mathf.Clamp01((starR - dist) * 0.9f);
                    tex.SetPixel(x, y, new Color(1f, 0.90f, 0.50f, alpha));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateAndImportTexture(string path, Texture2D source, bool clamp)
        {
            File.WriteAllBytes(path, source.EncodeToPNG());
            Object.DestroyImmediate(source);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti != null)
            {
                ti.wrapMode = clamp ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                ti.mipmapEnabled = !clamp;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Sprite SaveAsSprite(string path, Texture2D tex, int nineSliceBorder = 0)
        {
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti != null)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.spriteBorder = nineSliceBorder > 0
                    ? new Vector4(nineSliceBorder, nineSliceBorder, nineSliceBorder, nineSliceBorder)
                    : Vector4.zero;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Sprite CreateAndImportRoundedSprite(string path, int w, int h, int radius, bool nineSlice)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float cx = Mathf.Clamp(x, radius, w - 1 - radius);
                    float cy = Mathf.Clamp(y, radius, h - 1 - radius);
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy));
                    float alpha = Mathf.Clamp01(radius - dist + 0.5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            return SaveAsSprite(path, tex, nineSlice ? radius : 0);
        }

        private static Sprite CreateAndImportStarSprite(string path, int size)
        {
            Texture2D tex = GenerateGoldStarTexture(size);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Color c = tex.GetPixel(x, y);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, c.a));
                }
            }
            tex.Apply();
            return SaveAsSprite(path, tex);
        }

        private static Sprite CreateAndImportGelGlossSprite(string path, int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                float ny = (float)y / (size - 1);
                for (int x = 0; x < size; x++)
                {
                    float nx = ((float)x / (size - 1) - 0.5f) * 2f;
                    float curve = 1f - nx * nx * 0.85f;
                    float alpha = Mathf.Clamp01(curve) * Mathf.SmoothStep(0f, 1f, ny) * Mathf.SmoothStep(1f, 0.25f, ny);
                    alpha = Mathf.Clamp01(alpha * 1.4f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            return SaveAsSprite(path, tex);
        }

        private static Sprite CreateAndImportResetIcon(string path, int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Vector2 c = new Vector2(size * 0.5f, size * 0.5f);
            float r = size * 0.32f;
            float thick = size * 0.085f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x, y) - c;
                    float d = p.magnitude;
                    float ang = Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg;
                    float ring = (ang > -20f && ang < 265f) ? 1f - Mathf.Clamp01((Mathf.Abs(d - r) - thick * 0.5f) * 0.9f) : 0f;

                    // Sağ üstte küçük ok ucu
                    float tipDist = Vector2.Distance(new Vector2(x, y), c + new Vector2(r * 0.92f, -r * 0.22f));
                    float arrow = (x >= c.x + r * 0.45f && y >= c.y - r * 0.65f && tipDist < size * 0.16f) ? 1f : 0f;

                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(Mathf.Max(ring, arrow))));
                }
            }
            tex.Apply();
            return SaveAsSprite(path, tex);
        }

        private static Sprite CreateAndImportLockIcon(string path, int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                float ny = (float)y / size;
                for (int x = 0; x < size; x++)
                {
                    float nx = (float)x / size;
                    bool body = nx > 0.22f && nx < 0.78f && ny > 0.14f && ny < 0.58f;
                    float dx = nx - 0.5f;
                    float dy = ny - 0.58f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    bool shackle = ny >= 0.55f && d > 0.14f && d < 0.24f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, (body || shackle) ? 1f : 0f));
                }
            }
            tex.Apply();
            return SaveAsSprite(path, tex);
        }

        private static Sprite CreateAndImportGearIcon(string path, int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Vector2 c = new Vector2(size * 0.5f, size * 0.5f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x, y) - c;
                    float d = p.magnitude / (size * 0.5f);
                    float ang = Mathf.Atan2(p.y, p.x);
                    float teeth = Mathf.Cos(ang * 8f) > 0.15f ? 0.84f : 0.66f;
                    float a = (d < teeth && d > 0.26f) ? 1f : 0f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return SaveAsSprite(path, tex);
        }

        private static Sprite CreateAndImportCityIcon(string path, int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                float ny = (float)y / size;
                for (int x = 0; x < size; x++)
                {
                    float nx = (float)x / size;
                    bool b1 = nx > 0.14f && nx < 0.36f && ny > 0.14f && ny < 0.64f;
                    bool b2 = nx > 0.39f && nx < 0.63f && ny > 0.14f && ny < 0.86f;
                    bool b3 = nx > 0.66f && nx < 0.86f && ny > 0.14f && ny < 0.54f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, (b1 || b2 || b3) ? 1f : 0f));
                }
            }
            tex.Apply();
            return SaveAsSprite(path, tex);
        }

        private static Sprite CreateAndImportHomeIcon(string path, int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                float ny = (float)y / size;
                for (int x = 0; x < size; x++)
                {
                    float nx = (float)x / size;
                    bool roof = ny >= 0.48f && ny <= 0.86f && Mathf.Abs(nx - 0.5f) <= (0.86f - ny) * 1.15f;
                    bool baseBox = nx >= 0.24f && nx <= 0.76f && ny >= 0.16f && ny <= 0.54f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, (roof || baseBox) ? 1f : 0f));
                }
            }
            tex.Apply();
            return SaveAsSprite(path, tex);
        }

        private static Sprite CreateAndImportArrowIcon(string path, int size, bool pointRight)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                float ny = (float)y / size;
                for (int x = 0; x < size; x++)
                {
                    float nx = (float)x / size;
                    if (!pointRight) nx = 1f - nx;
                    bool shaft = nx >= 0.16f && nx <= 0.64f && ny >= 0.41f && ny <= 0.59f;
                    bool head = nx >= 0.48f && nx <= 0.86f && Mathf.Abs(ny - 0.5f) <= (0.86f - nx) * 0.95f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, (shaft || head) ? 1f : 0f));
                }
            }
            tex.Apply();
            return SaveAsSprite(path, tex);
        }

        private static void AddSceneToBuildSettings(string scenePath)
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (EditorBuildSettingsScene s in scenes)
            {
                if (s.path == scenePath) return;
            }
            scenes.Insert(0, new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
#endif
