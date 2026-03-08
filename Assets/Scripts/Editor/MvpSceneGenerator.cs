#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VanPursuit.Gameplay;
using VanPursuit.Lobby;
using VanPursuit.Networking;

namespace VanPursuit.EditorTools
{
    public static class MvpSceneGenerator
    {
        private const string ScenesDir = "Assets/Scenes";
        private const string ModelsDir = "Assets/Art/Models";
        private const string TexturesDir = "Assets/Art/Textures";

        private const string VanModelPath = ModelsDir + "/van_low_poly.glb";
        private const string ScooterModelPathA = ModelsDir + "/electric_scooter.glb";
        private const string ScooterModelPathB = ModelsDir + "/scooter_low_poly.glb";
        private const string BenchModelPath = ModelsDir + "/bench_low_poly.glb";
        private const string TreeModelPath = ModelsDir + "/laurel_tree_low_poly.glb";
        private const string LampModelPath = ModelsDir + "/low_poly_psx_street_lamp.glb";
        private const string BuildingModelPathA = ModelsDir + "/low_poly_building.glb";
        private const string BuildingModelPathB = ModelsDir + "/low_poly_building_1.glb";
        private const string BuildingModelPathC = ModelsDir + "/low_poly_building_assets_18.glb";
        private const string BuildingModelPathD = ModelsDir + "/brooklyn_street_twin_buildings_low_poly.glb";
        private const string RoadTexturePath = TexturesDir + "/road_texture.png";

        private static Font _cachedFont;

        [MenuItem("Van Pursuit/Generate MVP Scenes")]
        public static void Generate()
        {
            if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("Stop Play mode first, then run Van Pursuit > Generate MVP Scenes.");
                return;
            }

            EnsureTmpEssentialsImported();

            if (!Directory.Exists(ScenesDir))
            {
                Directory.CreateDirectory(ScenesDir);
            }

            CreateBootstrapScene();
            CreateTvLobbyScene();
            CreatePhoneControllerScene();
            CreateGameplayScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("MVP scenes generated in Assets/Scenes.");
        }

        private static void CreateBootstrapScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scene.name = "Bootstrap";

            var networkManager = new GameObject("NetworkManager");
            networkManager.AddComponent<Unity.Netcode.NetworkManager>();
            networkManager.AddComponent<Unity.Netcode.Transports.UTP.UnityTransport>();
            networkManager.AddComponent<NetworkBootstrap>();

            var bootstrap = new GameObject("BootstrapRouter");
            bootstrap.AddComponent<SceneBootstrapRouter>();

            EditorSceneManager.SaveScene(scene, $"{ScenesDir}/Bootstrap.unity");
        }

        private static void CreateTvLobbyScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            scene.name = "TVLobby";
            RemoveTemplateGlobalVolume();

            var lobby = new GameObject("LobbyCoordinator");
            lobby.AddComponent<LobbyCoordinator>();

            var canvas = CreateCanvas("TVLobbyCanvas");
            var ipText = CreateText("IpPortText", canvas.transform, "Join: 0.0.0.0:7777", new Vector2(15, -15), TextAnchor.UpperLeft);
            var playersText = CreateText("PlayersText", canvas.transform, "Waiting for players...", new Vector2(15, -60), TextAnchor.UpperLeft);
            var readyText = CreateText("ReadyStateText", canvas.transform, "Waiting", new Vector2(15, -300), TextAnchor.UpperLeft);

            var hostInfo = canvas.gameObject.AddComponent<LanHostInfo>();
            hostInfo.GetType().GetField("ipPortText", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(hostInfo, ipText);

            var tvUi = canvas.gameObject.AddComponent<TvLobbyStatusUI>();
            tvUi.GetType().GetField("playersText", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(tvUi, playersText);
            tvUi.GetType().GetField("readyStateText", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(tvUi, readyText);

            EditorSceneManager.SaveScene(scene, $"{ScenesDir}/TVLobby.unity");
        }

        private static void CreatePhoneControllerScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            scene.name = "PhoneController";
            RemoveTemplateGlobalVolume();

            var canvas = CreateCanvas("PhoneControllerCanvas");
            var ipInput = CreateInputField("IpInput", canvas.transform, "TV IP", new Vector2(0, 180));
            var portInput = CreateInputField("PortInput", canvas.transform, "7777", new Vector2(0, 120));
            var statusText = CreateText("StatusText", canvas.transform, "Enter TV IP and Port.", new Vector2(0, 70), TextAnchor.MiddleCenter);

            var connectButton = CreateButton("ConnectButton", canvas.transform, "Connect", new Vector2(0, 20));
            var percyButton = CreateButton("PercyButton", canvas.transform, "Percy", new Vector2(-200, -50));
            var banditAButton = CreateButton("BanditAButton", canvas.transform, "Bandit A", new Vector2(-80, -50));
            var banditBButton = CreateButton("BanditBButton", canvas.transform, "Bandit B", new Vector2(40, -50));
            var tangoButton = CreateButton("TangoButton", canvas.transform, "Tango", new Vector2(160, -50));
            var bravoButton = CreateButton("BravoButton", canvas.transform, "Bravo", new Vector2(280, -50));
            var readyButton = CreateButton("ReadyButton", canvas.transform, "Ready", new Vector2(0, -120));

            var ui = canvas.gameObject.AddComponent<PhoneLobbyControllerUI>();
            SetPrivateField(ui, "ipInput", ipInput);
            SetPrivateField(ui, "portInput", portInput);
            SetPrivateField(ui, "statusText", statusText);
            SetPrivateField(ui, "percyButton", percyButton);
            SetPrivateField(ui, "banditAButton", banditAButton);
            SetPrivateField(ui, "banditBButton", banditBButton);
            SetPrivateField(ui, "tangoButton", tangoButton);
            SetPrivateField(ui, "bravoButton", bravoButton);
            SetPrivateField(ui, "readyButton", readyButton);

            connectButton.onClick.AddListener(ui.Connect);

            EditorSceneManager.SaveScene(scene, $"{ScenesDir}/PhoneController.unity");
        }

        private static void CreateGameplayScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            scene.name = "Gameplay";
            RemoveTemplateGlobalVolume();
            ConfigureCartoonSky();

            var cityRoot = new GameObject("CityEnvironment").transform;
            CreateRoadAndSidewalk(cityRoot);
            CreateProps(cityRoot);
            CreateBuildings(cityRoot);

            var van = CreateModelOrPrimitive(
                VanModelPath,
                PrimitiveType.Cube,
                "VanVehicle",
                new Vector3(0, 0f, 40f),
                new Vector3(2.2f, 1.8f, 4.5f),
                new Vector3(0f, 0f, 0f),
                new Color(0.86f, 0.2f, 0.2f),
                alignBottomToGround: true);
            var vanController = van.AddComponent<VehicleController>();
            SetPrivateField(vanController, "forwardSpeed", 18.8f);
            SetPrivateField(vanController, "maxLateralOffset", 4.7f);
            SetPrivateField(vanController, "maxTiltAngle", 12f);

            var tango = CreateModelOrPrimitive(
                ScooterModelPathA,
                PrimitiveType.Capsule,
                "TangoVehicle",
                new Vector3(-2, 0f, 0f),
                new Vector3(1f, 1.2f, 1f),
                new Vector3(0f, 180f, 0f),
                new Color(0.2f, 0.65f, 0.95f),
                alignBottomToGround: true);
            var tangoController = tango.AddComponent<VehicleController>();
            SetPrivateField(tangoController, "forwardSpeed", 18f);
            SetPrivateField(tangoController, "maxLateralOffset", 5.2f);
            SetPrivateField(tangoController, "maxTiltAngle", 16f);

            var bravo = CreateModelOrPrimitive(
                ScooterModelPathB,
                PrimitiveType.Capsule,
                "BravoVehicle",
                new Vector3(2, 0f, 0f),
                new Vector3(1f, 1.2f, 1f),
                new Vector3(0f, 180f, 0f),
                new Color(0.95f, 0.82f, 0.1f),
                alignBottomToGround: true);
            var bravoController = bravo.AddComponent<VehicleController>();
            SetPrivateField(bravoController, "forwardSpeed", 18f);
            SetPrivateField(bravoController, "maxLateralOffset", 5.2f);
            SetPrivateField(bravoController, "maxTiltAngle", 16f);

            var throwOrigin = new GameObject("BanditThrowOrigin").transform;
            throwOrigin.SetParent(van.transform, false);
            throwOrigin.localPosition = new Vector3(0f, 1.25f, -2.2f);
            throwOrigin.localRotation = Quaternion.Euler(0f, 180f, 0f);

            var obstacleTemplate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obstacleTemplate.name = "ObstacleTemplate";
            obstacleTemplate.transform.position = new Vector3(0f, -100f, 0f);
            obstacleTemplate.transform.localScale = new Vector3(0.8f, 0.8f, 0.8f);
            Colorize(obstacleTemplate, new Color(0.95f, 0.4f, 0.12f));
            var obstacleBody = obstacleTemplate.AddComponent<Rigidbody>();
            obstacleBody.mass = 0.8f;
            obstacleBody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            var obstaclePenalty = obstacleTemplate.AddComponent<ObstacleHitPenalty>();
            obstacleTemplate.SetActive(false);

            var banditThrow = van.AddComponent<BanditThrowController>();
            SetPrivateField(banditThrow, "throwOrigin", throwOrigin);
            SetPrivateField(banditThrow, "obstaclePrefab", obstacleTemplate);
            SetPrivateField(banditThrow, "throwForce", 10.5f);
            SetPrivateField(banditThrow, "cooldownSeconds", 1.25f);

            var autoThrow = van.AddComponent<AutoBanditObstacleSpawner>();
            SetPrivateField(autoThrow, "throwController", banditThrow);
            SetPrivateField(autoThrow, "throwEverySeconds", 2.2f);

            var gameplay = new GameObject("GameplaySystems");
            var aiFill = gameplay.AddComponent<AIFillController>();
            var match = gameplay.AddComponent<MatchStateController>();
            var gadget = gameplay.AddComponent<GadgetCooldown>();

            if (Camera.main != null)
            {
                Camera.main.transform.position = new Vector3(0f, 6f, -12f);
                Camera.main.transform.rotation = Quaternion.Euler(18f, 0f, 0f);
                var follow = Camera.main.gameObject.AddComponent<PursuitCameraController>();
                follow.Configure(van.transform, tango.transform, bravo.transform);
                Camera.main.farClipPlane = 5000f;
            }

            var hud = CreateGameplayHud();

            SetPrivateField(match, "vanVehicle", vanController);
            SetPrivateField(match, "tangoVehicle", tangoController);
            SetPrivateField(match, "bravoVehicle", bravoController);
            SetPrivateField(match, "vanTarget", van.transform);
            SetPrivateField(match, "tangoTarget", tango.transform);
            SetPrivateField(match, "bravoTarget", bravo.transform);
            SetPrivateField(match, "aiFillController", aiFill);
            SetPrivateField(match, "matchDurationSeconds", 180f);
            SetPrivateField(match, "catchDistance", 3.2f);
            SetPrivateField(match, "deactivateRangeMeters", 7.5f);

            obstaclePenalty.SetMatchController(match);

            SetPrivateField(aiFill, "matchStateController", match);
            SetPrivateField(aiFill, "percyVehicle", vanController);
            SetPrivateField(aiFill, "tangoVehicle", tangoController);
            SetPrivateField(aiFill, "bravoVehicle", bravoController);

            SetPrivateField(gadget, "matchStateController", match);

            SetPrivateField(hud, "matchState", match);

            CreateGlobalVolumeWithDof();

            EditorSceneManager.SaveScene(scene, $"{ScenesDir}/Gameplay.unity");
        }

        private static PursuitHudController CreateGameplayHud()
        {
            var canvas = CreateCanvas("GameplayHudCanvas");
            var tangoText = CreateText("TangoDistanceText", canvas.transform, "Tango: 0m", new Vector2(30f, -740f), TextAnchor.MiddleLeft);
            var bravoText = CreateText("BravoDistanceText", canvas.transform, "Bravo: 0m", new Vector2(1600f, -740f), TextAnchor.MiddleRight);
            var rangeText = CreateText("RangeText", canvas.transform, "DEACTIVATE RANGE: OFF", new Vector2(760f, -740f), TextAnchor.MiddleCenter);
            var timerText = CreateText("TimerText", canvas.transform, "Time: 00:00", new Vector2(760f, -28f), TextAnchor.UpperCenter);
            var fpsText = CreateText("FpsText", canvas.transform, "FPS: 0", new Vector2(-24f, -22f), TextAnchor.UpperRight);

            tangoText.fontSize = 34;
            bravoText.fontSize = 34;
            rangeText.fontSize = 44;
            timerText.fontSize = 34;
            fpsText.fontSize = 28;
            tangoText.color = Color.white;
            bravoText.color = Color.white;
            rangeText.color = new Color(1f, 0.78f, 0.22f);
            timerText.color = Color.white;
            fpsText.color = Color.white;

            ConfigureHudRect(tangoText.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(24f, 34f), new Vector2(560f, 70f), new Vector2(0f, 0f));
            ConfigureHudRect(bravoText.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-24f, 34f), new Vector2(560f, 70f), new Vector2(1f, 0f));
            ConfigureHudRect(rangeText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 36f), new Vector2(840f, 80f), new Vector2(0.5f, 0f));
            ConfigureHudRect(timerText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(420f, 70f), new Vector2(0.5f, 1f));
            ConfigureHudRect(fpsText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-20f, -22f), new Vector2(210f, 55f), new Vector2(1f, 1f));

            AddHudBackdrop(canvas.transform, "TangoBg", tangoText.rectTransform, new Color(0f, 0f, 0f, 0.35f));
            AddHudBackdrop(canvas.transform, "BravoBg", bravoText.rectTransform, new Color(0f, 0f, 0f, 0.35f));
            AddHudBackdrop(canvas.transform, "RangeBg", rangeText.rectTransform, new Color(0f, 0f, 0f, 0.4f));
            AddHudBackdrop(canvas.transform, "TimerBg", timerText.rectTransform, new Color(0f, 0f, 0f, 0.35f));
            AddHudBackdrop(canvas.transform, "FpsBg", fpsText.rectTransform, new Color(0f, 0f, 0f, 0.35f));

            var hud = canvas.gameObject.AddComponent<PursuitHudController>();
            SetPrivateField(hud, "tangoDistanceText", tangoText);
            SetPrivateField(hud, "bravoDistanceText", bravoText);
            SetPrivateField(hud, "rangeHintText", rangeText);
            SetPrivateField(hud, "timerText", timerText);

            var fps = canvas.gameObject.AddComponent<FpsCounterUI>();
            SetPrivateField(fps, "fpsText", fpsText);
            return hud;
        }

        private static void ConfigureHudRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPosition, Vector2 size, Vector2 pivot)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;
        }

        private static void AddHudBackdrop(Transform parent, string name, RectTransform referenceRect, Color color)
        {
            var backdrop = new GameObject(name);
            backdrop.transform.SetParent(parent, false);
            var image = backdrop.AddComponent<Image>();
            image.color = color;
            backdrop.transform.SetSiblingIndex(referenceRect.GetSiblingIndex());

            var rect = backdrop.GetComponent<RectTransform>();
            rect.anchorMin = referenceRect.anchorMin;
            rect.anchorMax = referenceRect.anchorMax;
            rect.pivot = referenceRect.pivot;
            rect.anchoredPosition = referenceRect.anchoredPosition;
            rect.sizeDelta = referenceRect.sizeDelta;
        }

        private static void RemoveTemplateGlobalVolume()
        {
            var globalVolume = GameObject.Find("Global Volume");
            if (globalVolume != null)
            {
                Object.DestroyImmediate(globalVolume);
            }
        }

        private static void CreateGlobalVolumeWithDof()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/DefaultVolumeProfile.asset");
            if (profile == null) return;

            var volumeGo = new GameObject("Global Volume");
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 0f;
            volume.profile = profile;
        }

        private static void EnsureTmpEssentialsImported()
        {
            const string tmpSettingsPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
            var tmpSettings = AssetDatabase.LoadAssetAtPath<Object>(tmpSettingsPath);
            if (tmpSettings != null)
            {
                return;
            }

            // Use reflection to avoid a hard compile dependency on TMPro editor APIs.
            var utilitiesType = System.Type.GetType("TMPro.EditorUtilities.TMP_PackageUtilities, Unity.TextMeshPro.Editor");
            if (utilitiesType == null)
            {
                return;
            }

            var importMethod =
                utilitiesType.GetMethod("ImportProjectResourcesMenu", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static) ??
                utilitiesType.GetMethod("ImportEssentialResources", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);

            if (importMethod == null)
            {
                return;
            }

            importMethod.Invoke(null, null);
            AssetDatabase.Refresh();
        }

        private static void CreateRoadAndSidewalk(Transform root)
        {
            var roadsRoot = new GameObject("RoadSystem").transform;
            roadsRoot.SetParent(root, false);
            var roadMaterial = CreateRoadMaterial();

            int segmentCount = 120;
            float segmentLength = 20f;
            for (int i = 0; i < segmentCount; i++)
            {
                float z = i * segmentLength;

                var road = GameObject.CreatePrimitive(PrimitiveType.Cube);
                road.name = $"Road_{i:000}";
                road.transform.SetParent(roadsRoot, false);
                road.transform.position = new Vector3(0f, 0f, z);
                road.transform.localScale = new Vector3(14f, 0.1f, segmentLength);
                if (roadMaterial != null && road.TryGetComponent<Renderer>(out var roadRenderer))
                {
                    roadRenderer.sharedMaterial = roadMaterial;
                }
                else
                {
                    Colorize(road, new Color(0.12f, 0.12f, 0.12f));
                }

                var sidewalkLeft = GameObject.CreatePrimitive(PrimitiveType.Cube);
                sidewalkLeft.name = $"Sidewalk_L_{i:000}";
                sidewalkLeft.transform.SetParent(roadsRoot, false);
                sidewalkLeft.transform.position = new Vector3(-8.7f, 0.15f, z);
                sidewalkLeft.transform.localScale = new Vector3(3f, 0.3f, segmentLength);
                Colorize(sidewalkLeft, new Color(0.55f, 0.55f, 0.55f));

                var sidewalkRight = GameObject.CreatePrimitive(PrimitiveType.Cube);
                sidewalkRight.name = $"Sidewalk_R_{i:000}";
                sidewalkRight.transform.SetParent(roadsRoot, false);
                sidewalkRight.transform.position = new Vector3(8.7f, 0.15f, z);
                sidewalkRight.transform.localScale = new Vector3(3f, 0.3f, segmentLength);
                Colorize(sidewalkRight, new Color(0.55f, 0.55f, 0.55f));
            }
        }

        private static void CreateProps(Transform root)
        {
            var propsRoot = new GameObject("Props").transform;
            propsRoot.SetParent(root, false);

            for (int i = 0; i < 70; i++)
            {
                float z = 8f + i * 24f;
                CreateLamp(propsRoot, new Vector3(-8.9f, 0f, z), $"lamp_L_{i:000}", new Color(0.75f, 0.75f, 0.82f));
                CreateLamp(propsRoot, new Vector3(8.9f, 0f, z + 12f), $"lamp_R_{i:000}", new Color(0.75f, 0.75f, 0.82f));

                CreateBin(propsRoot, new Vector3(-9.4f, 0f, z + 4f), $"bin_L_{i:000}", new Color(0.15f, 0.55f, 0.2f));
                CreateBin(propsRoot, new Vector3(9.4f, 0f, z + 9f), $"bin_R_{i:000}", new Color(0.15f, 0.55f, 0.2f));
                CreateBench(propsRoot, new Vector3(-8.3f, 0f, z + 6f), $"bench_L_{i:000}", new Color(0.45f, 0.25f, 0.12f), -90f);
                CreateBench(propsRoot, new Vector3(8.3f, 0f, z + 15f), $"bench_R_{i:000}", new Color(0.45f, 0.25f, 0.12f), 90f);

                CreatePlant(propsRoot, new Vector3(-9.0f, 0f, z + 10f), $"plant_L_{i:000}");
                CreatePlant(propsRoot, new Vector3(9.0f, 0f, z + 16f), $"plant_R_{i:000}");
            }
        }

        private static void CreateBuildings(Transform root)
        {
            var buildingsRoot = new GameObject("Buildings").transform;
            buildingsRoot.SetParent(root, false);

            Color[] buildingColors =
            {
                new(0.68f, 0.34f, 0.34f),
                new(0.34f, 0.66f, 0.84f),
                new(0.82f, 0.74f, 0.28f),
                new(0.38f, 0.72f, 0.46f),
                new(0.64f, 0.48f, 0.82f),
                new(0.8f, 0.5f, 0.32f),
                new(0.58f, 0.62f, 0.72f)
            };

            Vector3[] buildingScales =
            {
                new(8f, 10f, 10f),
                new(9f, 14f, 11f),
                new(7f, 18f, 9f),
                new(10f, 12f, 12f),
                new(8f, 16f, 10f),
                new(9f, 20f, 11f),
                new(11f, 13f, 12f)
            };

            string[] buildingModelPaths =
            {
                BuildingModelPathA,
                BuildingModelPathB,
                BuildingModelPathD,
                BuildingModelPathA,
                BuildingModelPathB,
                BuildingModelPathD,
                BuildingModelPathA
            };

            for (int i = 0; i < 120; i++)
            {
                int variant = i % 7;
                float z = i * 18f;
                string buildingName = $"building_{variant + 1:00}";
                bool useDetailedModel = i < 30;

                var left = CreateModelOrPrimitive(
                    useDetailedModel ? buildingModelPaths[variant] : string.Empty,
                    PrimitiveType.Cube,
                    $"{buildingName}_L_{i:000}",
                    new Vector3(-17f, 0f, z),
                    buildingScales[variant],
                    Vector3.zero,
                    buildingColors[variant],
                    alignBottomToGround: true);
                left.transform.SetParent(buildingsRoot, true);

                var right = CreateModelOrPrimitive(
                    useDetailedModel ? buildingModelPaths[variant] : string.Empty,
                    PrimitiveType.Cube,
                    $"{buildingName}_R_{i:000}",
                    new Vector3(17f, 0f, z + 9f),
                    buildingScales[variant],
                    Vector3.zero,
                    buildingColors[variant],
                    alignBottomToGround: true);
                right.transform.SetParent(buildingsRoot, true);
            }
        }

        private static void CreateLamp(Transform parent, Vector3 basePosition, string name, Color color)
        {
            var lamp = CreateModelOrPrimitive(
                LampModelPath,
                PrimitiveType.Cylinder,
                name,
                basePosition,
                new Vector3(1.2f, 1.2f, 1.2f),
                Vector3.zero,
                color,
                alignBottomToGround: true);
            lamp.transform.SetParent(parent, true);
        }

        private static void CreateBin(Transform parent, Vector3 basePosition, string name, Color color)
        {
            var bin = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            bin.name = name;
            bin.transform.SetParent(parent, false);
            bin.transform.position = basePosition + new Vector3(0f, 0.5f, 0f);
            bin.transform.localScale = new Vector3(0.45f, 0.5f, 0.45f);
            Colorize(bin, color);
        }

        private static void CreateBench(Transform parent, Vector3 basePosition, string name, Color color, float yRotationDegrees)
        {
            var bench = CreateModelOrPrimitive(
                BenchModelPath,
                PrimitiveType.Cube,
                name,
                basePosition,
                new Vector3(1.2f, 1.2f, 1.2f),
                new Vector3(0f, yRotationDegrees, 0f),
                color,
                alignBottomToGround: true);
            bench.transform.SetParent(parent, true);
        }

        private static void CreatePlant(Transform parent, Vector3 basePosition, string name)
        {
            var plant = CreateModelOrPrimitive(
                TreeModelPath,
                PrimitiveType.Sphere,
                name,
                basePosition,
                new Vector3(1.6f, 1.6f, 1.6f),
                Vector3.zero,
                new Color(0.28f, 0.7f, 0.3f),
                alignBottomToGround: true);
            plant.transform.SetParent(parent, true);
        }

        private static GameObject CreateModelOrPrimitive(
            string modelPath,
            PrimitiveType fallbackType,
            string objectName,
            Vector3 worldPosition,
            Vector3 worldScale,
            Vector3 worldRotationEuler,
            Color fallbackColor,
            bool alignBottomToGround = false)
        {
            GameObject go = null;
            var modelPrefab = LoadBestGameObjectFromAsset(modelPath);
            if (modelPrefab != null)
            {
                go = PrefabUtility.InstantiatePrefab(modelPrefab) as GameObject;
            }

            if (go == null)
            {
                go = GameObject.CreatePrimitive(fallbackType);
                Colorize(go, fallbackColor);
                float y = alignBottomToGround ? worldPosition.y + worldScale.y * 0.5f : worldPosition.y;
                go.transform.position = new Vector3(worldPosition.x, y, worldPosition.z);
                go.transform.rotation = Quaternion.Euler(worldRotationEuler);
                go.transform.localScale = worldScale;
            }
            else
            {
                NormalizeModelToTargetBounds(go, modelPath, worldPosition, worldScale, Quaternion.Euler(worldRotationEuler), alignBottomToGround);
            }

            go.name = objectName;

            EnsureAnyCollider(go);
            OptimizeRenderers(go);
            return go;
        }

        private static GameObject LoadBestGameObjectFromAsset(string modelPath)
        {
            var main = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (main != null)
            {
                return main;
            }

            var all = AssetDatabase.LoadAllAssetsAtPath(modelPath);
            GameObject best = null;
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] is not GameObject go)
                {
                    continue;
                }

                // Prefer non-preview helper objects and the deepest valid scene root candidate.
                if (go.name.StartsWith("__preview__", System.StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                best = go;
                if (go.transform.parent == null)
                {
                    return go;
                }
            }

            return best;
        }

        private static void EnsureAnyCollider(GameObject go)
        {
            if (go.GetComponentInChildren<Collider>() != null)
            {
                return;
            }

            var collider = go.AddComponent<BoxCollider>();
            collider.center = Vector3.zero;
            collider.size = Vector3.one;
        }

        private static void NormalizeModelToTargetBounds(
            GameObject go,
            string modelPath,
            Vector3 targetPosition,
            Vector3 targetSize,
            Quaternion targetRotation,
            bool alignBottomToGround)
        {
            var renderers = go.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                go.transform.position = targetPosition;
                go.transform.rotation = targetRotation;
                go.transform.localScale = targetSize;
                return;
            }

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }

            float sizeX = Mathf.Max(bounds.size.x, 0.001f);
            float sizeY = Mathf.Max(bounds.size.y, 0.001f);
            float sizeZ = Mathf.Max(bounds.size.z, 0.001f);

            float scaleX = targetSize.x / sizeX;
            float scaleY = targetSize.y / sizeY;
            float scaleZ = targetSize.z / sizeZ;
            float uniformScale = Mathf.Min(scaleX, scaleY, scaleZ);
            uniformScale *= GetScaleCorrection(modelPath);
            uniformScale = Mathf.Clamp(uniformScale, 0.001f, 1000f);

            go.transform.rotation = targetRotation * Quaternion.Euler(GetRotationCorrection(modelPath));
            go.transform.localScale = Vector3.one * uniformScale;

            renderers = go.GetComponentsInChildren<Renderer>(true);
            bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }

            float targetY = alignBottomToGround ? targetPosition.y + bounds.extents.y : targetPosition.y;
            Vector3 corrected = new Vector3(targetPosition.x, targetY, targetPosition.z);
            Vector3 delta = corrected - bounds.center;
            go.transform.position += delta;
        }

        private static Vector3 GetRotationCorrection(string modelPath)
        {
            string path = modelPath.ToLowerInvariant();
            if (path.Contains("van_low_poly"))
            {
                // Van model forward axis is sideways in source.
                return new Vector3(0f, 90f, 0f);
            }

            if (path.Contains("electric_scooter"))
            {
                return Vector3.zero;
            }

            if (path.Contains("scooter_low_poly"))
            {
                return Vector3.zero;
            }

            return Vector3.zero;
        }

        private static float GetScaleCorrection(string modelPath)
        {
            string path = modelPath.ToLowerInvariant();
            if (path.Contains("electric_scooter"))
            {
                return 0.95f;
            }

            if (path.Contains("scooter_low_poly"))
            {
                return 1.15f;
            }

            if (path.Contains("van_low_poly"))
            {
                return 1.05f;
            }

            return 1f;
        }

        private static void OptimizeRenderers(GameObject root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i].shadowCastingMode = ShadowCastingMode.Off;
                renderers[i].receiveShadows = false;
                renderers[i].lightProbeUsage = LightProbeUsage.Off;
                renderers[i].reflectionProbeUsage = ReflectionProbeUsage.Off;
                renderers[i].motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            }
        }

        private static Material CreateRoadMaterial()
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            var material = new Material(shader);
            var roadTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(RoadTexturePath);
            if (roadTexture == null)
            {
                material.color = new Color(0.12f, 0.12f, 0.12f);
                return material;
            }

            material.mainTexture = roadTexture;
            // Rotate perceived texture direction by swapping tiling axes.
            material.mainTextureScale = new Vector2(4f, 1f);
            if (material.HasProperty("_BaseMap"))
            {
                material.SetTexture("_BaseMap", roadTexture);
            }

            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", Color.white);
            }

            return material;
        }

        private static void ConfigureCartoonSky()
        {
            var skyboxShader = Shader.Find("Skybox/Procedural");
            if (skyboxShader == null)
            {
                return;
            }

            var skyMaterial = new Material(skyboxShader);
            skyMaterial.SetColor("_SkyTint", new Color(0.36f, 0.66f, 1f));
            skyMaterial.SetColor("_GroundColor", new Color(0.73f, 0.82f, 0.95f));
            skyMaterial.SetFloat("_AtmosphereThickness", 0.45f);
            skyMaterial.SetFloat("_Exposure", 1.3f);
            skyMaterial.SetFloat("_SunSize", 0.09f);
            skyMaterial.SetFloat("_SunSizeConvergence", 6f);
            RenderSettings.skybox = skyMaterial;
            DynamicGI.UpdateEnvironment();
        }

        private static void Colorize(GameObject go, Color color)
        {
            if (!go.TryGetComponent<Renderer>(out var renderer))
            {
                return;
            }

            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            var material = new Material(shader)
            {
                color = color
            };

            renderer.sharedMaterial = material;
        }

        private static Canvas CreateCanvas(string name)
        {
            var go = new GameObject(name);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            go.AddComponent<CanvasScaler>();
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        private static Text CreateText(string name, Transform parent, string value, Vector2 anchoredPos, TextAnchor anchor)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<Text>();
            text.text = value;
            text.font = GetSafeBuiltinFont();
            text.fontSize = 24;
            text.alignment = anchor;
            text.color = Color.white;

            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = new Vector2(1000, 100);
            return text;
        }

        private static InputField CreateInputField(string name, Transform parent, string text, Vector2 anchoredPos)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            var image = root.AddComponent<Image>();
            image.color = new Color(1f, 1f, 1f, 0.9f);
            var input = root.AddComponent<InputField>();

            var textGo = new GameObject("Text");
            textGo.transform.SetParent(root.transform, false);
            var inputText = textGo.AddComponent<Text>();
            inputText.font = GetSafeBuiltinFont();
            inputText.color = Color.black;
            inputText.alignment = TextAnchor.MiddleLeft;
            inputText.text = text;

            var placeholderGo = new GameObject("Placeholder");
            placeholderGo.transform.SetParent(root.transform, false);
            var placeholder = placeholderGo.AddComponent<Text>();
            placeholder.font = GetSafeBuiltinFont();
            placeholder.color = Color.gray;
            placeholder.alignment = TextAnchor.MiddleLeft;
            placeholder.text = text;

            input.textComponent = inputText;
            input.placeholder = placeholder;
            input.text = text;

            var rect = root.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = new Vector2(400, 48);

            var textRect = inputText.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(10, 6);
            textRect.offsetMax = new Vector2(-10, -6);

            var placeholderRect = placeholder.GetComponent<RectTransform>();
            placeholderRect.anchorMin = Vector2.zero;
            placeholderRect.anchorMax = Vector2.one;
            placeholderRect.offsetMin = new Vector2(10, 6);
            placeholderRect.offsetMax = new Vector2(-10, -6);

            return input;
        }

        private static Button CreateButton(string name, Transform parent, string label, Vector2 anchoredPos)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            var image = root.AddComponent<Image>();
            image.color = new Color(0.15f, 0.45f, 0.9f, 1f);
            var button = root.AddComponent<Button>();

            var text = CreateText("Label", root.transform, label, Vector2.zero, TextAnchor.MiddleCenter);
            text.alignment = TextAnchor.MiddleCenter;
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = Vector2.zero;
            text.rectTransform.offsetMax = Vector2.zero;

            var rect = root.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = new Vector2(110, 42);
            return button;
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (field != null)
            {
                field.SetValue(target, value);
            }
        }

        private static Font GetSafeBuiltinFont()
        {
            if (_cachedFont != null)
            {
                return _cachedFont;
            }

            _cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            return _cachedFont;
        }
    }
}
#endif
