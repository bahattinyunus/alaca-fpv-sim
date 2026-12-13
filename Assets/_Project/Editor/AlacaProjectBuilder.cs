using System;
using System.IO;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Alaca.Core.Environment;
using Alaca.Core.Events;
using Alaca.Core.Input;
using Alaca.Core.Interfaces;
using Alaca.Core.Telemetry;
using Alaca.FlightPhysics.Controllers;
using Alaca.FlightPhysics.Data;
using Alaca.FlightPhysics.Propulsion;
using Alaca.SensorsAndHUD.Audio;
using Alaca.SensorsAndHUD.Rendering;
using Alaca.SensorsAndHUD.UI;
using Alaca.TacticalAI.Combat;
using Alaca.TacticalAI.EW;
using Alaca.TacticalAI.StateMachines;

namespace Alaca.Editor
{
    /// <summary>
    /// ALACA-FPV Faz 5 & Faz 6 otomatik proje kurucu:
    /// URP Pipeline, SensorPostProcessFeature, tüm ScriptableObject varlıkları, materyaller,
    /// 3D prefablar, NavMesh ve Main_TacticalRange.unity sahnesini tek komutla üretir.
    /// </summary>
    public static class AlacaProjectBuilder
    {
        private const string SoDir = "Assets/_Project/ScriptableObjects";
        private const string MatDir = "Assets/_Project/Materials";
        private const string PrefabDir = "Assets/_Project/Prefabs";
        private const string SceneDir = "Assets/_Project/Scenes";
        private const string SettingsDir = "Assets/_Project/Settings";
        private const string ModelDir = "Assets/_Project/Models";
        private const string TextureDir = "Assets/_Project/Textures";
        private const string AudioDir = "Assets/_Project/Audio";

        [MenuItem("Alaca/Build Complete Project (Assets + Prefabs + Scene)")]
        public static void BuildAll()
        {
            Debug.Log("[AlacaBuilder] Starting full ALACA-FPV project generation...");

            EnsureFolders();
            ConfigurePhysicsTimeStep(0.01f); // 100 Hz FPV physics

            // 1. Materials & URP Pipeline
            var thermalMat = CreateShaderMaterial($"{MatDir}/ThermalSensorMat.mat", "Alaca/Sensors/ThermalURP");
            var staticMat = CreateShaderMaterial($"{MatDir}/AnalogStaticMat.mat", "Alaca/Sensors/AnalogStatic");
            SetupURPPipeline(thermalMat, staticMat);

            var groundMat = CreateLitMaterial($"{MatDir}/Mat_Ground.mat", new Color(0.85f, 0.85f, 0.85f), 0.12f, false, $"{TextureDir}/Tex_TacticalTerrain_Albedo.png", new Vector2(36f, 36f));
            var roadMat = CreateLitMaterial($"{MatDir}/Mat_Road.mat", Color.white, 0.2f, false, $"{TextureDir}/Tex_AsphaltRoad_Albedo.png", new Vector2(24f, 1f));
            var concreteMat = CreateLitMaterial($"{MatDir}/Mat_Concrete.mat", new Color(0.45f, 0.44f, 0.41f), 0.2f);
            var droneFrameMat = CreateLitMaterial($"{MatDir}/Mat_DroneCarbon.mat", Color.white, 0.55f, false, $"{TextureDir}/Tex_CarbonFiber_Albedo.png", new Vector2(4f, 4f));
            var propMat = CreateLitMaterial($"{MatDir}/Mat_Propeller.mat", new Color(0.88f, 0.24f, 0.08f), 0.4f);
            var armorMat = CreateLitMaterial($"{MatDir}/Mat_ArmorOlive.mat", Color.white, 0.3f, false, $"{TextureDir}/Tex_ArmorCamo_Albedo.png", new Vector2(2f, 2f));
            var thermalHotMat = CreateLitMaterial($"{MatDir}/Mat_ThermalEngineHot.mat", new Color(0.95f, 0.22f, 0.08f), 0.4f, true);
            var jammerMat = CreateLitMaterial($"{MatDir}/Mat_JammerMetal.mat", new Color(0.35f, 0.37f, 0.40f), 0.65f);
            var accentYellowMat = CreateLitMaterial($"{MatDir}/Mat_HelipadYellow.mat", Color.white, 0.25f, false, $"{TextureDir}/Tex_Helipad_Albedo.png", Vector2.one);

            // 2. ScriptableObjects
            var inputReader = CreateInputReader();
            var telemetryCh = CreateOrLoadSO<FlightTelemetryChannelSO>($"{SoDir}/FlightTelemetryChannel.asset");
            var signalCh = CreateOrLoadSO<SignalStrengthChannelSO>($"{SoDir}/SignalStrengthChannel.asset");
            var cameraCh = CreateOrLoadSO<CameraModeChannelSO>($"{SoDir}/CameraModeChannel.asset");
            var failsafeCh = CreateOrLoadSO<VoidEventChannelSO>($"{SoDir}/FailsafeEventChannel.asset");
            var envCh = CreateOrLoadSO<EnvironmentStateChannelSO>($"{SoDir}/EnvironmentStateChannel.asset");

            var pid5 = CreatePidPreset($"{SoDir}/PIDPreset_5Inch.asset", 0.018f, 0.004f, 0.0025f, 670f, 420f);
            var pid7 = CreatePidPreset($"{SoDir}/PIDPreset_7Inch.asset", 0.022f, 0.005f, 0.0032f, 480f, 360f);
            var pid10 = CreatePidPreset($"{SoDir}/PIDPreset_10Inch.asset", 0.028f, 0.006f, 0.0040f, 320f, 260f);

            var profile5 = CreateDroneProfile($"{SoDir}/DroneProfile_5Inch.asset", "ALACA-5X Freestyle", DroneAirframeClass.FiveInchFreestyle, 0.72f, 0.125f, 12.5f, 6, 1550f, pid5);
            CreateDroneProfile($"{SoDir}/DroneProfile_7Inch.asset", "ALACA-7L Long Range", DroneAirframeClass.SevenInchLongRange, 1.35f, 0.175f, 18.0f, 6, 4000f, pid7);
            CreateDroneProfile($"{SoDir}/DroneProfile_10Inch.asset", "ALACA-10H Heavy Payload", DroneAirframeClass.TenInchHeavyPayload, 2.80f, 0.250f, 32.0f, 6, 6200f, pid10);

            AssetDatabase.SaveAssets();

            // 3. Prefabs
            var dronePrefab = BuildDronePrefab(inputReader, profile5, telemetryCh, signalCh, cameraCh, failsafeCh, droneFrameMat, propMat);
            var convoyPrefab = BuildConvoyVehiclePrefab(armorMat, thermalHotMat, jammerMat);
            var jammerPrefab = BuildJammerPrefab($"{PrefabDir}/EW_JammerTower.prefab", "EW_JammerTower", JammerType.Omnidirectional, 110f, jammerMat, thermalHotMat);
            var spooferPrefab = BuildJammerPrefab($"{PrefabDir}/EW_GnssSpoofer.prefab", "EW_GnssSpoofer", JammerType.GnssSpoofer, 140f, armorMat, accentYellowMat);
            var osdPrefab = BuildOsdCanvasPrefab(inputReader, telemetryCh, cameraCh, envCh);

            // 4. Main Tactical Range Scene
            BuildMainTacticalRangeScene(
                dronePrefab, convoyPrefab, jammerPrefab, spooferPrefab, osdPrefab,
                inputReader, telemetryCh, envCh,
                groundMat, roadMat, concreteMat, accentYellowMat);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[AlacaBuilder] ALACA-FPV project build completed successfully!");
        }

        private static void EnsureFolders()
        {
            string[] folders = { SoDir, MatDir, PrefabDir, SceneDir, SettingsDir };
            foreach (string folder in folders)
            {
                if (!Directory.Exists(folder))
                {
                    Directory.CreateDirectory(folder);
                }
            }
            AssetDatabase.Refresh();
        }

        private static T CreateOrLoadSO<T>(string path) where T : ScriptableObject
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;

            var instance = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(instance, path);
            return instance;
        }

        private static InputReaderSO CreateInputReader()
        {
            var reader = CreateOrLoadSO<InputReaderSO>($"{SoDir}/InputReader.asset");
            var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/_Project/Core/Input/AlacaControls.inputactions");
            if (actions != null)
            {
                var so = new SerializedObject(reader);
                so.FindProperty("inputActions").objectReferenceValue = actions;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(reader);
            }
            else
            {
                Debug.LogWarning("[AlacaBuilder] AlacaControls.inputactions not found.");
            }
            return reader;
        }

        private static PIDPresetSO CreatePidPreset(string path, float p, float i, float d, float maxRate, float yawRate)
        {
            var preset = CreateOrLoadSO<PIDPresetSO>(path);
            preset.PitchGains = new PIDAxisGains(p, i, d, 20f);
            preset.RollGains = new PIDAxisGains(p, i, d, 20f);
            preset.YawGains = new PIDAxisGains(p * 1.35f, i * 1.4f, d * 0.2f, 15f);
            preset.MaxPitchRateDeg = maxRate;
            preset.MaxRollRateDeg = maxRate;
            preset.MaxYawRateDeg = yawRate;
            EditorUtility.SetDirty(preset);
            return preset;
        }

        private static DroneProfileSO CreateDroneProfile(
            string path, string name, DroneAirframeClass airframeClass,
            float massKg, float armLen, float maxThrust, int cells, float mah, PIDPresetSO pid)
        {
            var profile = CreateOrLoadSO<DroneProfileSO>(path);
            profile.ProfileName = name;
            profile.AirframeClass = airframeClass;
            profile.MassKg = massKg;
            profile.ArmLengthMeters = armLen;
            profile.MaxThrustPerMotorNewtons = maxThrust;
            profile.CellCount = cells;
            profile.CapacityMah = mah;
            profile.PidPreset = pid;
            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static Material CreateShaderMaterial(string path, string shaderName)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader = Shader.Find(shaderName);
            if (shader == null)
            {
                Debug.LogWarning($"[AlacaBuilder] Shader '{shaderName}' not found; falling back to URP/Lit.");
                shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            }

            if (existing != null)
            {
                existing.shader = shader;
                EditorUtility.SetDirty(existing);
                return existing;
            }

            var mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static Material CreateLitMaterial(string path, Color baseColor, float smoothness, bool emissive = false, string albedoTexPath = null, Vector2? tiling = null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }

            mat.SetColor("_BaseColor", baseColor);
            mat.color = baseColor;
            mat.SetFloat("_Smoothness", smoothness);
            if (!string.IsNullOrEmpty(albedoTexPath))
            {
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(albedoTexPath);
                if (tex != null)
                {
                    mat.SetTexture("_BaseMap", tex);
                    mat.mainTexture = tex;
                    if (tiling.HasValue)
                    {
                        mat.SetTextureScale("_BaseMap", tiling.Value);
                        mat.mainTextureScale = tiling.Value;
                    }
                }
            }
            if (emissive)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", baseColor * 2.2f);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void ConfigurePhysicsTimeStep(float fixedDt)
        {
            var timeManagers = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TimeManager.asset");
            if (timeManagers != null && timeManagers.Length > 0)
            {
                var so = new SerializedObject(timeManagers[0]);
                var prop = so.FindProperty("Fixed Timestep");
                if (prop != null)
                {
                    prop.floatValue = fixedDt;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }

        private static GameObject CreateMeshOrPrimitive(
            string name, string objPath, PrimitiveType fallback, Transform parent,
            Vector3 localPos, Vector3 fallbackScale, Material mat, bool keepCollider)
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(objPath);
            if (mesh != null)
            {
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                go.transform.localPosition = localPos;
                var mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                if (keepCollider)
                {
                    var mc = go.AddComponent<MeshCollider>();
                    mc.sharedMesh = mesh;
                }
                return go;
            }

            return CreatePrimitiveChild(name, fallback, parent, localPos, fallbackScale, mat, keepCollider);
        }

        private static void SetupURPPipeline(Material thermalMat, Material staticMat)
        {
            string rendererPath = $"{SettingsDir}/AlacaURPRenderer.asset";
            string pipelinePath = $"{SettingsDir}/AlacaURPAsset.asset";

            var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
            if (rendererData == null)
            {
                rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(rendererData, rendererPath);
            }

            // SensorPostProcessFeature ekle veya güncelle
            SensorPostProcessFeature sensorFeature = null;
            foreach (var f in rendererData.rendererFeatures)
            {
                if (f is SensorPostProcessFeature existingFeature)
                {
                    sensorFeature = existingFeature;
                    break;
                }
            }

            if (sensorFeature == null)
            {
                sensorFeature = ScriptableObject.CreateInstance<SensorPostProcessFeature>();
                sensorFeature.name = "SensorPostProcessFeature";
                AssetDatabase.AddObjectToAsset(sensorFeature, rendererData);

                var rdSo = new SerializedObject(rendererData);
                var featuresProp = rdSo.FindProperty("m_RendererFeatures");
                int idx = featuresProp.arraySize;
                featuresProp.InsertArrayElementAtIndex(idx);
                featuresProp.GetArrayElementAtIndex(idx).objectReferenceValue = sensorFeature;

                var mapProp = rdSo.FindProperty("m_RendererFeatureMap");
                if (mapProp != null)
                {
                    mapProp.InsertArrayElementAtIndex(mapProp.arraySize);
                    mapProp.GetArrayElementAtIndex(mapProp.arraySize - 1).longValue = sensorFeature.GetInstanceID();
                }

                rdSo.ApplyModifiedPropertiesWithoutUndo();
            }

            var sfSo = new SerializedObject(sensorFeature);
            var settingsProp = sfSo.FindProperty("settings");
            if (settingsProp != null)
            {
                settingsProp.FindPropertyRelative("ThermalMaterial").objectReferenceValue = thermalMat;
                settingsProp.FindPropertyRelative("AnalogStaticMaterial").objectReferenceValue = staticMat;
            }
            sfSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(sensorFeature);
            EditorUtility.SetDirty(rendererData);

            var urpAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath);
            if (urpAsset == null)
            {
                urpAsset = UniversalRenderPipelineAsset.Create(rendererData);
                AssetDatabase.CreateAsset(urpAsset, pipelinePath);
            }

            GraphicsSettings.defaultRenderPipeline = urpAsset;
            QualitySettings.renderPipeline = urpAsset;
            EditorUtility.SetDirty(urpAsset);
        }

        private static GameObject BuildDronePrefab(
            InputReaderSO inputReader,
            DroneProfileSO profile,
            FlightTelemetryChannelSO telemetryCh,
            SignalStrengthChannelSO signalCh,
            CameraModeChannelSO cameraCh,
            VoidEventChannelSO failsafeCh,
            Material frameMat,
            Material propMat)
        {
            var root = new GameObject("ALACA_5X_FPVDrone");
            root.tag = "Player";

            var rb = root.AddComponent<Rigidbody>();
            rb.mass = profile.MassKg;
            rb.linearDamping = 0.05f;
            rb.angularDamping = 0.25f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            var col = root.AddComponent<BoxCollider>();
            col.size = new Vector3(0.32f, 0.10f, 0.32f);

            // Gövde (Carbon 3D OBJ Frame veya fallback)
            CreateMeshOrPrimitive("ALACA_5X_Frame", $"{ModelDir}/ALACA_5X_Frame.obj", PrimitiveType.Cube, root.transform, Vector3.zero, new Vector3(0.14f, 0.045f, 0.20f), frameMat, false);

            // 4 Pervane (MotorMixer Quad-X: 0=FR, 1=RR, 2=RL, 3=FL)
            Vector3[] motorOffsets =
            {
                new(0.125f, 0.022f, 0.125f),   // 0: Front-Right (CCW)
                new(0.125f, 0.022f, -0.125f),  // 1: Rear-Right (CW)
                new(-0.125f, 0.022f, -0.125f), // 2: Rear-Left (CCW)
                new(-0.125f, 0.022f, 0.125f)   // 3: Front-Left (CW)
            };

            var props = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                var prop = CreateMeshOrPrimitive($"Propeller_{i}", $"{ModelDir}/ALACA_Propeller.obj", PrimitiveType.Cylinder, root.transform, motorOffsets[i], new Vector3(0.12f, 0.004f, 0.02f), propMat, false);
                props[i] = prop.transform;
            }

            // FPV Kamera (25° uptilt)
            var camObj = new GameObject("FPV_Camera");
            camObj.tag = "MainCamera";
            camObj.transform.SetParent(root.transform, false);
            camObj.transform.localPosition = new Vector3(0f, 0.03f, 0.11f);
            camObj.transform.localRotation = Quaternion.Euler(-20f, 0f, 0f);

            var cam = camObj.AddComponent<Camera>();
            cam.fieldOfView = 135f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 1500f;
            var urpCamData = camObj.AddComponent<UniversalAdditionalCameraData>();
            urpCamData.renderPostProcessing = true;
            camObj.AddComponent<AudioListener>();

            var sensorCtrl = camObj.AddComponent<CameraSensorController>();
            SetSerializedField(sensorCtrl, "inputReader", inputReader);
            SetSerializedField(sensorCtrl, "cameraModeChannel", cameraCh);
            SetSerializedField(sensorCtrl, "fpvCamera", cam);

            var telemetryBinder = camObj.AddComponent<TelemetryBinder>();
            SetSerializedField(telemetryBinder, "signalStrengthChannel", signalCh);

            // Flight Controller & Warhead
            var flightCtrl = root.AddComponent<DroneFlightController>();
            SetSerializedField(flightCtrl, "inputReader", inputReader);
            SetSerializedField(flightCtrl, "droneProfile", profile);
            SetSerializedField(flightCtrl, "telemetryChannel", telemetryCh);
            SetSerializedField(flightCtrl, "signalStrengthChannel", signalCh);
            SetSerializedField(flightCtrl, "failsafeChannel", failsafeCh);

            var warhead = root.AddComponent<WarheadController>();
            var explosionClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioDir}/Warhead_Explosion.wav");
            if (explosionClip != null) SetSerializedField(warhead, "detonationClip", explosionClip);

            var audioCtrl = root.AddComponent<DroneAudioController>();
            SetSerializedField(audioCtrl, "telemetryChannel", telemetryCh);
            SetSerializedField(audioCtrl, "motorLoopClip", AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioDir}/FPV_Motor_Loop.wav"));
            SetSerializedField(audioCtrl, "ewStaticLoopClip", AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioDir}/EW_Static_Loop.wav"));
            SetSerializedField(audioCtrl, "lowBatteryBeepClip", AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioDir}/LowBattery_Beep.wav"));

            var propVisual = root.AddComponent<PropellerVisualController>();
            SetSerializedField(propVisual, "flightController", flightCtrl);
            var pvSo = new SerializedObject(propVisual);
            var propArr = pvSo.FindProperty("propellers");
            propArr.arraySize = 4;
            for (int i = 0; i < 4; i++)
            {
                propArr.GetArrayElementAtIndex(i).objectReferenceValue = props[i];
            }
            pvSo.ApplyModifiedPropertiesWithoutUndo();

            string path = $"{PrefabDir}/ALACA_5X_FPVDrone.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildConvoyVehiclePrefab(Material armorMat, Material hotMat, Material metalMat)
        {
            var root = new GameObject("ArmoredConvoyVehicle");

            var agent = root.AddComponent<NavMeshAgent>();
            agent.speed = 8f;
            agent.angularSpeed = 90f;
            agent.acceleration = 6f;
            agent.radius = 2.2f;
            agent.height = 2.6f;

            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 1.3f, 0f);
            col.size = new Vector3(2.8f, 2.4f, 6.2f);

            // Gövde, Kule (3D OBJ) ve Sıcak Motor Bloğu (FLIR imzası)
            CreateMeshOrPrimitive("Hull", $"{ModelDir}/Armored_APC_Hull.obj", PrimitiveType.Cube, root.transform, Vector3.zero, new Vector3(2.7f, 1.4f, 6.0f), armorMat, false);
            CreatePrimitiveChild("EngineBay_ThermalHot", PrimitiveType.Cube, root.transform, new Vector3(0f, 1.68f, -2.15f), new Vector3(1.6f, 0.25f, 1.2f), hotMat, false);

            var turret = new GameObject("Turret");
            turret.transform.SetParent(root.transform, false);
            turret.transform.localPosition = new Vector3(0f, 1.72f, 0.4f);
            CreateMeshOrPrimitive("TurretMesh", $"{ModelDir}/Armored_APC_Turret.obj", PrimitiveType.Cylinder, turret.transform, Vector3.zero, new Vector3(1.4f, 0.35f, 1.4f), armorMat, false);

            var radar = root.AddComponent<RadarSensor>();
            var ai = root.AddComponent<ConvoyVehicleAI>();
            SetSerializedField(ai, "turretTransform", turret.transform);
            SetSerializedField(ai, "attachedRadar", radar);

            string path = $"{PrefabDir}/ArmoredConvoyVehicle.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildJammerPrefab(string path, string name, JammerType type, float radius, Material bodyMat, Material beaconMat)
        {
            var root = new GameObject(name);
            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 3.5f, 0f);
            col.size = new Vector3(2.5f, 7f, 2.5f);

            CreateMeshOrPrimitive("JammerTowerMesh", $"{ModelDir}/EW_Jammer_Tower.obj", PrimitiveType.Cube, root.transform, Vector3.zero, new Vector3(2.4f, 2.4f, 2.4f), bodyMat, false);
            CreatePrimitiveChild("EmitterBeacon", PrimitiveType.Sphere, root.transform, new Vector3(0f, 7.65f, 0f), new Vector3(0.55f, 0.55f, 0.55f), beaconMat, false);

            var emitter = root.AddComponent<JammerEmitter>();
            var so = new SerializedObject(emitter);
            so.FindProperty("jammerType").enumValueIndex = (int)type;
            so.FindProperty("effectiveRadius").floatValue = radius;
            so.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildOsdCanvasPrefab(
            InputReaderSO inputReader,
            FlightTelemetryChannelSO telemetryCh,
            CameraModeChannelSO cameraCh,
            EnvironmentStateChannelSO envCh)
        {
            var root = new GameObject("FPV_OSD_Canvas");
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            root.AddComponent<GraphicRaycaster>();

            var osdGroup = new GameObject("OSD_Root");
            osdGroup.transform.SetParent(root.transform, false);
            var groupRect = osdGroup.AddComponent<RectTransform>();
            groupRect.anchorMin = Vector2.zero;
            groupRect.anchorMax = Vector2.one;
            groupRect.offsetMin = Vector2.zero;
            groupRect.offsetMax = Vector2.zero;

            // Yapay Ufuk & Nişangah
            var horizonObj = new GameObject("ArtificialHorizon");
            horizonObj.transform.SetParent(osdGroup.transform, false);
            var horizonRect = horizonObj.AddComponent<RectTransform>();
            horizonRect.sizeDelta = new Vector2(280f, 3f);
            var horizonImg = horizonObj.AddComponent<Image>();
            horizonImg.color = new Color(0.2f, 1f, 0.35f, 0.75f);

            var crosshair = new GameObject("CenterReticle");
            crosshair.transform.SetParent(osdGroup.transform, false);
            var crossRect = crosshair.AddComponent<RectTransform>();
            crossRect.sizeDelta = new Vector2(18f, 18f);
            var crossImg = crosshair.AddComponent<Image>();
            crossImg.color = new Color(1f, 1f, 1f, 0.65f);

            Color hudGreen = new(0.25f, 1f, 0.4f, 0.95f);
            Color warnRed = new(1f, 0.25f, 0.2f, 1f);

            var headingTxt = CreateHudText("HeadingText", osdGroup.transform, new Vector2(0.5f, 1f), new Vector2(0f, -36f), "HDG 000°", 26, TextAlignmentOptions.Center, hudGreen);
            var altTxt = CreateHudText("AltitudeText", osdGroup.transform, new Vector2(1f, 0.5f), new Vector2(-120f, 20f), "ALT 0.0m", 24, TextAlignmentOptions.Right, hudGreen);
            var spdTxt = CreateHudText("SpeedText", osdGroup.transform, new Vector2(0f, 0.5f), new Vector2(120f, 20f), "GS 0 km/h", 24, TextAlignmentOptions.Left, hudGreen);
            var batTxt = CreateHudText("BatteryText", osdGroup.transform, new Vector2(0f, 0f), new Vector2(210f, 45f), "25.2V (4.20V) | 0 mAh", 22, TextAlignmentOptions.Left, hudGreen);
            var rssiTxt = CreateHudText("RssiLqText", osdGroup.transform, new Vector2(1f, 0f), new Vector2(-240f, 45f), "LQ 100% | -42 dBm | 4ms", 22, TextAlignmentOptions.Right, hudGreen);
            var modeTxt = CreateHudText("FlightModeText", osdGroup.transform, new Vector2(0f, 1f), new Vector2(180f, -36f), "DISARM | ACRO", 22, TextAlignmentOptions.Left, hudGreen);
            var camTxt = CreateHudText("SensorModeText", osdGroup.transform, new Vector2(1f, 1f), new Vector2(-180f, -36f), "CAM: EO-WIDE", 22, TextAlignmentOptions.Right, hudGreen);
            var wxTxt = CreateHudText("WeatherText", osdGroup.transform, new Vector2(1f, 1f), new Vector2(-180f, -68f), "WX: CLEARDAY | WIND 3.7 m/s", 18, TextAlignmentOptions.Right, hudGreen);
            var warnTxt = CreateHudText("WarningBannerText", osdGroup.transform, new Vector2(0.5f, 0.78f), Vector2.zero, "", 30, TextAlignmentOptions.Center, warnRed);

            var osd = root.AddComponent<FPV_OSDController>();
            SetSerializedField(osd, "telemetryChannel", telemetryCh);
            SetSerializedField(osd, "cameraModeChannel", cameraCh);
            SetSerializedField(osd, "environmentChannel", envCh);
            SetSerializedField(osd, "inputReader", inputReader);
            SetSerializedField(osd, "osdRootCanvasGroup", osdGroup);
            SetSerializedField(osd, "artificialHorizon", horizonRect);
            SetSerializedField(osd, "altitudeText", altTxt);
            SetSerializedField(osd, "speedText", spdTxt);
            SetSerializedField(osd, "headingText", headingTxt);
            SetSerializedField(osd, "batteryText", batTxt);
            SetSerializedField(osd, "rssiLqText", rssiTxt);
            SetSerializedField(osd, "flightModeText", modeTxt);
            SetSerializedField(osd, "sensorModeText", camTxt);
            SetSerializedField(osd, "weatherText", wxTxt);
            SetSerializedField(osd, "warningBannerText", warnTxt);

            string path = $"{PrefabDir}/FPV_OSD_Canvas.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static void BuildMainTacticalRangeScene(
            GameObject dronePrefab,
            GameObject convoyPrefab,
            GameObject jammerPrefab,
            GameObject spooferPrefab,
            GameObject osdPrefab,
            InputReaderSO inputReader,
            FlightTelemetryChannelSO telemetryCh,
            EnvironmentStateChannelSO envCh,
            Material groundMat,
            Material roadMat,
            Material concreteMat,
            Material yellowMat)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Güneş Işığı
            var sunObj = new GameObject("Directional Light (Sun)");
            var sun = sunObj.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.45f;
            sun.shadows = LightShadows.Soft;
            sunObj.transform.rotation = Quaternion.Euler(48f, -35f, 0f);

            // Taktiksel Poligon Zemini + NavMeshSurface
            var envRoot = new GameObject("--- ENVIRONMENT & TACTICAL RANGE ---");
            var ground = CreatePrimitiveChild("TacticalGround", PrimitiveType.Plane, envRoot.transform, Vector3.zero, new Vector3(45f, 1f, 45f), groundMat, true);
            var navSurface = ground.AddComponent<NavMeshSurface>();

            // Ana Yol & Helipad
            CreatePrimitiveChild("ConvoyRoad_Main", PrimitiveType.Cube, envRoot.transform, new Vector3(0f, 0.02f, 90f), new Vector3(260f, 0.05f, 12f), roadMat, true);
            CreatePrimitiveChild("DroneLaunchPad", PrimitiveType.Cylinder, envRoot.transform, new Vector3(0f, 0.05f, 0f), new Vector3(4.5f, 0.08f, 4.5f), yellowMat, true);

            // Taktiksel Yapılar / Sığınaklar (3D OBJ)
            CreateMeshOrPrimitive("Bunker_Alpha", $"{ModelDir}/Tactical_Bunker.obj", PrimitiveType.Cube, envRoot.transform, new Vector3(-45f, 0f, 65f), new Vector3(12f, 6f, 10f), concreteMat, true);
            CreateMeshOrPrimitive("Bunker_Bravo", $"{ModelDir}/Tactical_Bunker.obj", PrimitiveType.Cube, envRoot.transform, new Vector3(55f, 0f, 115f), new Vector3(16f, 8f, 12f), concreteMat, true);
            CreatePrimitiveChild("WatchTower", PrimitiveType.Cube, envRoot.transform, new Vector3(-75f, 9f, 125f), new Vector3(5f, 18f, 5f), concreteMat, true);

            // NavMesh Bake
            navSurface.BuildNavMesh();

            // Hava Durumu & Rüzgar Tüneli
            var weatherRoot = new GameObject("--- WEATHER & WIND SYSTEMS ---");
            var globalWind = weatherRoot.AddComponent<WindZoneField>();
            var weatherCtrl = weatherRoot.AddComponent<WeatherOperationsController>();
            SetSerializedField(weatherCtrl, "environmentChannel", envCh);
            SetSerializedField(weatherCtrl, "inputReader", inputReader);
            SetSerializedField(weatherCtrl, "sunLight", sun);
            SetSerializedField(weatherCtrl, "primaryWindField", globalWind);

            var canyonTunnelObj = new GameObject("LocalWindTunnel_Zone");
            canyonTunnelObj.transform.SetParent(weatherRoot.transform, false);
            canyonTunnelObj.transform.position = new Vector3(0f, 12f, 50f);
            var localTunnel = canyonTunnelObj.AddComponent<WindZoneField>();
            var ltSo = new SerializedObject(localTunnel);
            ltSo.FindProperty("useLocalBounds").boolValue = true;
            ltSo.FindProperty("boundsSize").vector3Value = new Vector3(50f, 24f, 35f);
            ltSo.FindProperty("baseSpeedMps").floatValue = 11f;
            ltSo.FindProperty("gustStrengthMps").floatValue = 4.5f;
            ltSo.ApplyModifiedPropertiesWithoutUndo();

            // Drone
            var droneInstance = (GameObject)PrefabUtility.InstantiatePrefab(dronePrefab);
            droneInstance.transform.position = new Vector3(0f, 0.35f, 0f);

            // Konvoy Rotası & Zırhlı Araçlar
            var aiRoot = new GameObject("--- TACTICAL AI & EW ---");
            var wpParent = new GameObject("ConvoyWaypoints");
            wpParent.transform.SetParent(aiRoot.transform, false);
            Vector3[] wpCoords =
            {
                new(-110f, 0.2f, 90f),
                new(0f, 0.2f, 90f),
                new(110f, 0.2f, 90f),
                new(110f, 0.2f, 145f),
                new(-110f, 0.2f, 145f)
            };
            var wpTransforms = new Transform[wpCoords.Length];
            for (int i = 0; i < wpCoords.Length; i++)
            {
                var wp = new GameObject($"WP_{i + 1}");
                wp.transform.SetParent(wpParent.transform, false);
                wp.transform.position = wpCoords[i];
                wpTransforms[i] = wp.transform;
            }

            SpawnConvoyVehicle(convoyPrefab, aiRoot.transform, "Convoy_Lead_APC", new Vector3(-70f, 0.1f, 90f), wpTransforms);
            SpawnConvoyVehicle(convoyPrefab, aiRoot.transform, "Convoy_Escort_APC", new Vector3(-92f, 0.1f, 90f), wpTransforms);

            // EW Jammer & GNSS Spoofer
            var jammerInstance = (GameObject)PrefabUtility.InstantiatePrefab(jammerPrefab);
            jammerInstance.transform.SetParent(aiRoot.transform, false);
            jammerInstance.transform.position = new Vector3(65f, 0f, 95f);

            var spooferInstance = (GameObject)PrefabUtility.InstantiatePrefab(spooferPrefab);
            spooferInstance.transform.SetParent(aiRoot.transform, false);
            spooferInstance.transform.position = new Vector3(-65f, 0f, 125f);

            // OSD & Telemetry Logger
            PrefabUtility.InstantiatePrefab(osdPrefab);

            var telemetryObj = new GameObject("TelemetryLogger");
            var logger = telemetryObj.AddComponent<TelemetryLogger>();
            SetSerializedField(logger, "telemetryChannel", telemetryCh);

            string scenePath = $"{SceneDir}/Main_TacticalRange.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };
        }

        private static void SpawnConvoyVehicle(GameObject prefab, Transform parent, string name, Vector3 pos, Transform[] waypoints)
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.name = name;
            inst.transform.SetParent(parent, false);
            inst.transform.position = pos;

            var ai = inst.GetComponent<ConvoyVehicleAI>();
            if (ai != null)
            {
                var so = new SerializedObject(ai);
                var wpProp = so.FindProperty("waypoints");
                wpProp.arraySize = waypoints.Length;
                for (int i = 0; i < waypoints.Length; i++)
                {
                    wpProp.GetArrayElementAtIndex(i).objectReferenceValue = waypoints[i];
                }
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static GameObject CreatePrimitiveChild(
            string name, PrimitiveType type, Transform parent, Vector3 localPos, Vector3 localScale, Material mat, bool keepCollider)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            if (!keepCollider && go.TryGetComponent<Collider>(out var col))
            {
                UnityEngine.Object.DestroyImmediate(col);
            }
            if (mat != null && go.TryGetComponent<Renderer>(out var rend))
            {
                rend.sharedMaterial = mat;
            }
            return go;
        }

        private static TMP_Text CreateHudText(
            string name, Transform parent, Vector2 anchor, Vector2 anchoredPos, string defaultText,
            float fontSize, TextAlignmentOptions align, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = new Vector2(460f, 44f);

            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = defaultText;
            tmp.fontSize = fontSize;
            tmp.alignment = align;
            tmp.color = color;
            return tmp;
        }

        private static void SetSerializedField(UnityEngine.Object target, string fieldName, UnityEngine.Object value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(fieldName);
            if (prop != null)
            {
                prop.objectReferenceValue = value;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }
}
