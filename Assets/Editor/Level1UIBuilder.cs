using System.Collections.Generic;
using System.IO;
using PipiLostGarden.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace PipiLostGarden.Editor
{
    /// <summary>
    /// Editor utility that configures 9-slice UI sprites, links the project's 3D assets
    /// (Pipi, Energy Crystal, Flower Clump, Paw Switch) into UI3DModelPreview slots,
    /// and builds the complete Level 1 (The Flower Garden) UI prefab and scene hierarchy.
    /// </summary>
    public static class Level1UIBuilder
    {
        private const string SpritesDir = "Assets/UI/Sprites";
        private const string PastelGardenPack = "Assets/Models/PastelGardenPack/";
        private const string ExtraGardenPack = "Assets/Models/ExtraPastelGardenPack/";
        private const string GardenObstaclePack = "Assets/Models/GardenObstaclePack/";
        private const string PrefabPath = "Assets/Resources/Level1_UIRoot.prefab";
        private const string GardenLayoutRevisionKey = "PipiLostGarden.Level1GardenLayoutRevision";
        private const int GardenLayoutRevision = 2;

        private const string PipiModelPath = "Assets/Models/charpipi.fbx";
        private const string CrystalModelPath = "Assets/Models/06_Puzzles/18_Energy_Crystal.obj";
        private const string FlowerModelPath = "Assets/Models/03_Vegetation/04_Flower_Clump.obj";
        private const string PawSwitchModelPath = "Assets/Models/06_Puzzles/16_Paw_Switch.obj";

        // Kawaii pastel palette matched to Assets/Pipi_Ground_Kit/Pastel.mtl and Assets/Models/**/*.mtl
        private static readonly Color ColWarmWoodText = new Color(0.361f, 0.239f, 0.157f, 1f); // #5C3D28
        private static readonly Color ColCreamWhite = new Color(1.000f, 0.980f, 0.929f, 1f);   // #FFFAED
        private static readonly Color ColPastelPink = new Color(0.957f, 0.620f, 0.718f, 1f);   // #F49EB7
        private static readonly Color ColMint = new Color(0.576f, 0.812f, 0.694f, 1f);         // #93CFB1
        private static readonly Color ColLavender = new Color(0.714f, 0.643f, 0.886f, 1f);     // #B6A4E2
        private static readonly Color ColButterYellow = new Color(1.000f, 0.855f, 0.482f, 1f); // #FFDA7B
        private static readonly Color ColSkyBlue = new Color(0.522f, 0.769f, 0.867f, 1f);      // #85C4DD
        private static readonly Color ColCoral = new Color(0.902f, 0.494f, 0.569f, 1f);        // #E67E91
        private static readonly Color ColOverlayBackdrop = new Color(0.17f, 0.12f, 0.09f, 0.48f);

        private static Font _cachedFont;

        [InitializeOnLoadMethod]
        private static void EnsureLevel1UIInActiveScene()
        {
            EditorSceneManager.sceneOpened += (scene, _) => ShowGardenDecor(scene);
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode
                    || SceneManager.GetActiveScene().path != "Assets/pipiLostGarden.unity")
                {
                    return;
                }

                if (GameObject.Find("Level1_UIRoot") == null)
                {
                    BuildLevel1UI();
                }

                if (GameObject.Find("Level1_GardenWorld") == null
                    || GameObject.Find("PinkShrubA") == null
                    || EditorPrefs.GetInt(GardenLayoutRevisionKey, 0) < GardenLayoutRevision)
                {
                    BuildLevel1GardenWorld();
                }
                ShowGardenDecor(SceneManager.GetActiveScene());
            };
        }

        private static void ShowGardenDecor(Scene scene)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !scene.isLoaded ||
                scene.path != "Assets/pipiLostGarden.unity") return;

            foreach (var world in scene.GetRootGameObjects())
            {
                if (world.name != "Level1_GardenWorld" || (world.transform.Find("GardenMeadows") != null &&
                    world.transform.Find("GardenWalk") != null && world.transform.Find("Wayside") != null &&
                    world.transform.Find("GardenLandmarks") != null)) continue;
                Undo.RegisterFullObjectHierarchyUndo(world, "Plant Level 1 garden");
                if (!world.TryGetComponent(out Level1GardenDecor decor))
                    decor = Undo.AddComponent<Level1GardenDecor>(world);
                decor.Populate();
                EditorSceneManager.MarkSceneDirty(scene);
                SceneView.RepaintAll();
            }
        }

        [MenuItem("Pipi/Build Level 1 UI", priority = 10)]
        public static void BuildLevel1UI()
        {
            ConfigureSprites();

            GameObject pipiAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PipiModelPath);
            GameObject crystalAsset = AssetDatabase.LoadAssetAtPath<GameObject>(CrystalModelPath);
            GameObject flowerAsset = AssetDatabase.LoadAssetAtPath<GameObject>(FlowerModelPath);
            GameObject pawSwitchAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PawSwitchModelPath);
            GameObject existing = GameObject.Find("Level1_UIRoot");
            if (existing != null)
            {
                Undo.DestroyObjectImmediate(existing);
            }

            GameObject uiRoot = CreateRootCanvas("Level1_UIRoot");
            Undo.RegisterCreatedObjectUndo(uiRoot, "Build Level 1 UI");

            Level1UIManager manager = uiRoot.AddComponent<Level1UIManager>();

            RectTransform safeArea = CreateRect("SafeAreaContainer", uiRoot.transform);
            StretchFull(safeArea);

            RectTransform controlsScale = CreateRect("ControlsScaleContainer", safeArea);
            StretchFull(controlsScale);

            BuildTopLeftCluster(
                safeArea,
                crystalAsset,
                out Text levelTitleText,
                out RectTransform energyPillRect,
                out Text energyCountText);

            BuildTutorialPromptPill(safeArea, out CanvasGroup tutorialGroup, out Text tutorialText);

            BuildTopRightCluster(safeArea, out Button camResetBtn, out Button pauseBtn);

            VirtualJoystick joystick = BuildVirtualJoystick(controlsScale);

            BuildBottomRightControls(
                controlsScale,
                pipiAsset,
                pawSwitchAsset,
                out Button transformBtn,
                out RectTransform transformRect,
                out Image transformBg,
                out Image cooldownRadial,
                out Image blockedXIcon,
                out Text transformBadgeText,
                out UI3DModelPreview pipiPreview,
                out Button jumpBtn,
                out Button interactBtn,
                out CanvasGroup interactGroup,
                out Text interactLabelText);

            BuildPauseOverlay(
                safeArea,
                out GameObject pauseRoot,
                out GameObject settingsPanel,
                out Button resumeBtn,
                out Button restartBtn,
                out Button settingsBtn,
                out Button closeSettingsBtn,
                out Button mainMenuBtn,
                out Slider musicSlider,
                out Slider sfxSlider,
                out Slider camSensSlider,
                out Slider hudScaleSlider);

            BuildLevelCompleteOverlay(
                safeArea,
                flowerAsset,
                out GameObject completeRoot,
                out Text completeSummaryText,
                out Button nextLevelBtn,
                out Button replayBtn,
                out Button completeMenuBtn);

            // Serialize all manager references cleanly
            SerializedObject so = new SerializedObject(manager);
            so.FindProperty("safeAreaContainer").objectReferenceValue = safeArea;
            so.FindProperty("controlsScaleContainer").objectReferenceValue = controlsScale;
            so.FindProperty("levelTitleText").objectReferenceValue = levelTitleText;
            so.FindProperty("energyCountText").objectReferenceValue = energyCountText;
            so.FindProperty("energyPillRect").objectReferenceValue = energyPillRect;
            so.FindProperty("tutorialPromptGroup").objectReferenceValue = tutorialGroup;
            so.FindProperty("tutorialPromptText").objectReferenceValue = tutorialText;
            so.FindProperty("pauseButton").objectReferenceValue = pauseBtn;
            so.FindProperty("cameraResetButton").objectReferenceValue = camResetBtn;
            so.FindProperty("virtualJoystick").objectReferenceValue = joystick;
            so.FindProperty("transformButton").objectReferenceValue = transformBtn;
            so.FindProperty("transformButtonRect").objectReferenceValue = transformRect;
            so.FindProperty("transformButtonBackground").objectReferenceValue = transformBg;
            so.FindProperty("transformCooldownRadial").objectReferenceValue = cooldownRadial;
            so.FindProperty("transformBlockedXIcon").objectReferenceValue = blockedXIcon;
            so.FindProperty("transformModeBadgeText").objectReferenceValue = transformBadgeText;
            so.FindProperty("pipiTransformPreview").objectReferenceValue = pipiPreview;
            so.FindProperty("jumpButton").objectReferenceValue = jumpBtn;
            so.FindProperty("interactButton").objectReferenceValue = interactBtn;
            so.FindProperty("interactButtonGroup").objectReferenceValue = interactGroup;
            so.FindProperty("interactLabelText").objectReferenceValue = interactLabelText;
            so.FindProperty("pauseOverlayRoot").objectReferenceValue = pauseRoot;
            so.FindProperty("settingsSubPanel").objectReferenceValue = settingsPanel;
            so.FindProperty("resumeButton").objectReferenceValue = resumeBtn;
            so.FindProperty("restartButton").objectReferenceValue = restartBtn;
            so.FindProperty("settingsToggleButton").objectReferenceValue = settingsBtn;
            so.FindProperty("closeSettingsButton").objectReferenceValue = closeSettingsBtn;
            so.FindProperty("mainMenuButton").objectReferenceValue = mainMenuBtn;
            so.FindProperty("musicVolumeSlider").objectReferenceValue = musicSlider;
            so.FindProperty("sfxVolumeSlider").objectReferenceValue = sfxSlider;
            so.FindProperty("cameraSensitivitySlider").objectReferenceValue = camSensSlider;
            so.FindProperty("hudScaleSlider").objectReferenceValue = hudScaleSlider;
            so.FindProperty("levelCompleteOverlayRoot").objectReferenceValue = completeRoot;
            so.FindProperty("levelCompleteSummaryText").objectReferenceValue = completeSummaryText;
            so.FindProperty("nextLevelButton").objectReferenceValue = nextLevelBtn;
            so.FindProperty("replayLevelButton").objectReferenceValue = replayBtn;
            so.FindProperty("completeMainMenuButton").objectReferenceValue = completeMenuBtn;
            so.ApplyModifiedPropertiesWithoutUndo();

            EnsureDirectoryForAsset(PrefabPath);
            PrefabUtility.SaveAsPrefabAssetAndConnect(uiRoot, PrefabPath, InteractionMode.AutomatedAction);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());

            Log3DAssetDiagnostic(pipiAsset, PipiModelPath);
            Log3DAssetDiagnostic(crystalAsset, CrystalModelPath);
            Log3DAssetDiagnostic(flowerAsset, FlowerModelPath);
            Log3DAssetDiagnostic(pawSwitchAsset, PawSwitchModelPath);

            Selection.activeGameObject = uiRoot;
            Debug.Log("[Level1UIBuilder] Level 1 UI built & saved to " + PrefabPath);
        }

        [MenuItem("Pipi/Build Level 1 Garden World", priority = 11)]
        public static void BuildLevel1GardenWorld()
        {
            const string levelScenePath = "Assets/pipiLostGarden.unity";
            if (SceneManager.GetActiveScene().path != levelScenePath)
            {
                if (!EditorSceneManager.OpenScene(levelScenePath).IsValid())
                {
                    Debug.LogError("[Level1UIBuilder] Could not open " + levelScenePath);
                    return;
                }
            }

            GameObject existing = GameObject.Find("Level1_GardenWorld");
            if (existing != null)
            {
                Undo.DestroyObjectImmediate(existing);
            }

            foreach (GameObject oldGround in new[] {
                GameObject.Find("Cube"),
                GameObject.Find("Ground"),
                GameObject.Find("Plane")
            })
            {
                if (oldGround != null)
                {
                    Undo.DestroyObjectImmediate(oldGround);
                }
            }

            GameObject world = new GameObject("Level1_GardenWorld");
            Undo.RegisterCreatedObjectUndo(world, "Build Level 1 Garden World");

            PlaceGardenGround(world);
            PlaceVegetation(world.transform);
            PlaceGardenDecoration(world.transform);
            PlacePuzzleProps(world.transform);
            PlaceCosmeticDetails(world.transform);
            PlaceGardenUnderstory(world.transform);
            PlaceFlowerBorders(world.transform);
            PlaceLevelHazards(world.transform);
            Undo.AddComponent<Level1GardenDecor>(world).Populate();

            Camera mainCamera = Camera.main;
            if (mainCamera != null)
            {
                Undo.RecordObject(mainCamera.transform, "Frame Level 1 Garden");
                Undo.RecordObject(mainCamera, "Configure Level 1 Camera");
                mainCamera.transform.localScale = Vector3.one;
                Level1CameraFollow.Configure(mainCamera);
                if (mainCamera.TryGetComponent(out Level1CameraFollow follow)) follow.Recenter();
                mainCamera.cullingMask &= ~UI3DModelPreview.StageCullingMask;
            }

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            EditorPrefs.SetInt(GardenLayoutRevisionKey, GardenLayoutRevision);
            Selection.activeGameObject = world;
            Debug.Log("[Level1UIBuilder] Level 1 garden world built.");
        }

        // Positions in the original layout use a 28 x 28 grid. Keep prop heights unchanged.
        private const float GardenScaleX = Level1PipiSpawn.GardenWidth / 28f;
        private const float GardenScaleZ = Level1PipiSpawn.GardenDepth / 28f;

        private static Vector3 GardenPoint(Vector3 point) =>
            new Vector3(point.x * GardenScaleX, point.y, point.z * GardenScaleZ);

        private static void PlaceGardenGround(GameObject world)
        {
            const string grass = "Assets/Pipi_Ground_Kit/L1_Grass_4x4.obj";
            const string river = "Assets/Models/05_Candy_River/12_Candy_River_Section.obj";
            Transform parent = world.transform;

            for (int x = -12; x <= 12; x += 4)
            {
                for (int z = -12; z <= 12; z += 4)
                {
                    LoadAndPlace(parent, grass, $"Grass_{x}_{z}", new Vector3(x, 0f, z), Quaternion.identity,
                        new Vector3(GardenScaleX, 1f, GardenScaleZ));
                }
            }
            BoxCollider ground = Undo.AddComponent<BoxCollider>(world);
            ground.center = new Vector3(0f, -0.25f, 0f);
            ground.size = new Vector3(Level1PipiSpawn.GardenWidth, 0.5f, Level1PipiSpawn.GardenDepth);

            LoadAndPlace(parent, "Assets/Pipi_Ground_Kit/L3_Tree_Pedestal_4x4.obj",
                "FlowerBed", Vector3.zero, Quaternion.identity);
            LoadAndPlace(parent, PastelGardenPack + "09_Little_Garden_Fountain.obj",
                "FlowerBedFountain", new Vector3(0f, 0.32f, 0f), Quaternion.identity, Vector3.one * 1.6f);

            for (int z = -12; z <= 12; z += 4)
            {
                LoadAndPlace(parent, river, $"CandyRiver_{z}", new Vector3(10f, 0.005f, z), Quaternion.identity,
                    new Vector3(1f, GardenScaleZ, 1f));
            }
            LoadAndPlace(parent, "Assets/Pipi_Ground_Kit/L2_Bridge_2x4.obj",
                "GardenBridge", new Vector3(10f, 0.075f, 0f), Quaternion.Euler(0f, 90f, 0f));
            BoxCollider bridge = Undo.AddComponent<BoxCollider>(world);
            bridge.center = GardenPoint(new Vector3(10f, 0f, 0f));
            bridge.size = new Vector3(4f, 0.15f, 2f);
        }

        private static void PlaceVegetation(Transform parent)
        {
            LoadAndPlace(parent, "Assets/Models/07_Magic_Tree/19_The_Magic_Tree.obj",
                "MagicTree", new Vector3(-8f, 0f, 8f), Quaternion.identity);

            LoadAndPlace(parent, PastelGardenPack + "01_Pastel_Round_Tree.obj",
                "GardenTreeLeft", new Vector3(-10f, 0f, -8f), Quaternion.identity);
            LoadAndPlace(parent, PastelGardenPack + "01_Pastel_Round_Tree.obj",
                "GardenTreeRight", new Vector3(7f, 0f, -10f), Quaternion.identity);

            Vector3[] flowerPositions =
            {
                new Vector3(-12f, 0f, 3f),
                new Vector3(-11f, 0f, -3f),
                new Vector3(-9f, 0f, -4f),
                new Vector3(8f, 0f, 8f),
                new Vector3(6f, 0f, 4f),
                new Vector3(4f, 0f, -8f)
            };

            for (int i = 0; i < flowerPositions.Length; i++)
            {
                LoadAndPlace(parent, "Assets/Models/03_Vegetation/04_Flower_Clump.obj",
                    $"FlowerClump_{i}", flowerPositions[i], Quaternion.identity);
            }

            for (int i = 0; i < 8; i++)
            {
                float x = -10f + (i * 2.8f);
                float z = i % 2 == 0 ? -10f : 10f;
                LoadAndPlace(parent, "Assets/Models/03_Vegetation/03_Grass_Tuft.obj",
                    $"GrassTuft_{i}", new Vector3(x, -0.31f, z), Quaternion.identity);
            }
        }

        private static void PlaceGardenDecoration(Transform parent)
        {
            LoadAndPlace(parent, "Assets/Models/04_Decoration/21_Garden_Gate.obj",
                "GardenGate", new Vector3(-12f, 0f, 0f),
                Quaternion.Euler(0f, 90f, 0f));

            LoadAndPlace(parent, "Assets/Models/04_Decoration/23_Garden_Bench.obj",
                "GardenBench", new Vector3(6f, 0f, 10f),
                Quaternion.Euler(0f, 180f, 0f));

            LoadAndPlace(parent, "Assets/Models/04_Decoration/11_Fairy_Garden_Lamp.obj",
                "LampLeft", new Vector3(-3f, 0f, 2f), Quaternion.identity);
            LoadAndPlace(parent, "Assets/Models/04_Decoration/11_Fairy_Garden_Lamp.obj",
                "LampRight", new Vector3(3f, 0f, 2f), Quaternion.identity);

            LoadAndPlace(parent, PastelGardenPack + "05_Wooden_Fence_Segment.obj",
                "FenceNorthLeft", new Vector3(-8f, 0f, 12f), Quaternion.identity);
            LoadAndPlace(parent, PastelGardenPack + "05_Wooden_Fence_Segment.obj",
                "FenceNorthRight", new Vector3(8f, 0f, 12f), Quaternion.identity);
        }

        private static void PlacePuzzleProps(Transform parent)
        {
            LoadAndPlace(parent, "Assets/Models/06_Puzzles/16_Paw_Switch.obj",
                "PawSwitch", new Vector3(8f, 0f, 6f), Quaternion.identity);
            const string crystalPath = "Assets/Models/06_Puzzles/18_Energy_Crystal.obj";
            GameObject first = LoadAndPlace(parent, crystalPath, "EnergyCrystalOne",
                new Vector3(-9.1f, 0f, 9.2f), Quaternion.identity, Vector3.one * 0.56f);
            GameObject second = LoadAndPlace(parent, crystalPath, "EnergyCrystalTwo",
                new Vector3(12.3f, 0f, 8.8f), Quaternion.identity, Vector3.one * 0.5f);
            GameObject third = LoadAndPlace(parent, crystalPath, "EnergyCrystalThree",
                new Vector3(6f - 0.4f / GardenScaleX, 0f, 10f + 0.05f / GardenScaleZ), Quaternion.identity, Vector3.one * 0.34f);
            if (first != null && second != null && third != null)
            {
                Undo.AddComponent<Level1CrystalHunt>(parent.gameObject)
                    .Configure(new[] { first.transform, second.transform, third.transform });
            }
        }

        private static void PlaceCosmeticDetails(Transform parent)
        {
            LoadAndPlace(parent, "Assets/Models/03_Vegetation/06_Flowering_Shrub.obj",
                "PinkShrubA", new Vector3(-12f, 0.02f, 8f), Quaternion.identity, new Vector3(1.8f, 1.8f, 1.8f));
            LoadAndPlace(parent, "Assets/Models/03_Vegetation/06_Flowering_Shrub.obj",
                "PinkShrubB", new Vector3(-12f, 0.02f, -6f), Quaternion.Euler(0f, 35f, 0f), new Vector3(1.5f, 1.5f, 1.5f));
            LoadAndPlace(parent, "Assets/Models/03_Vegetation/06_Flowering_Shrub.obj",
                "PinkShrubC", new Vector3(9f, 0.02f, 10f), Quaternion.Euler(0f, 145f, 0f), new Vector3(1.7f, 1.7f, 1.7f));

            LoadAndPlace(parent, "Assets/Models/03_Vegetation/07_Rock_Cluster.obj",
                "RockClusterA", new Vector3(-9f, 0.02f, -11f), Quaternion.identity, new Vector3(1.6f, 1.6f, 1.6f));
            LoadAndPlace(parent, "Assets/Models/03_Vegetation/07_Rock_Cluster.obj",
                "RockClusterB", new Vector3(12f, 0.02f, -4f), Quaternion.Euler(0f, 90f, 0f), new Vector3(1.4f, 1.4f, 1.4f));

            LoadAndPlace(parent, "Assets/Models/03_Vegetation/08_Fantasy_Mushroom.obj",
                "MushroomA", new Vector3(-6f, 0.02f, 10f), Quaternion.identity, new Vector3(1.5f, 1.5f, 1.5f));
            LoadAndPlace(parent, "Assets/Models/03_Vegetation/08_Fantasy_Mushroom.obj",
                "MushroomB", new Vector3(-3.5f, 0.02f, 10f), Quaternion.Euler(0f, 80f, 0f), new Vector3(1.2f, 1.2f, 1.2f));

            LoadAndPlace(parent, PastelGardenPack + "06_Garden_Sign.obj",
                "GardenSignpost", new Vector3(-9f, 0.02f, 1.5f), Quaternion.Euler(0f, 180f, 0f), new Vector3(1.4f, 1.4f, 1.4f));

            LoadAndPlace(parent, "Assets/Models/04_Decoration/22_Stepping_Stones.obj",
                "SteppingStoneA", new Vector3(7f, 0.08f, 1.5f), Quaternion.identity, new Vector3(1.3f, 1f, 1.3f));
            LoadAndPlace(parent, "Assets/Models/04_Decoration/22_Stepping_Stones.obj",
                "SteppingStoneB", new Vector3(7f, 0.08f, -1.5f), Quaternion.Euler(0f, 25f, 0f), new Vector3(1.3f, 1f, 1.3f));

            LoadAndPlace(parent, "Assets/Models/05_Candy_River/13_Candy_Cane_Prop.obj",
                "CandyCaneA", new Vector3(12f, 0.05f, -6f), Quaternion.identity, new Vector3(1.5f, 1.5f, 1.5f));
            LoadAndPlace(parent, "Assets/Models/05_Candy_River/14_Lollipop_Prop.obj",
                "LollipopA", new Vector3(12f, 0.05f, -3f), Quaternion.identity, new Vector3(1.5f, 1.5f, 1.5f));
        }

        private static void PlaceGardenUnderstory(Transform parent)
        {
            const string flower = "04_Flower_Clump.obj";
            const string shrub = "06_Flowering_Shrub.obj";
            const string rock = "07_Rock_Cluster.obj";
            const string mushroom = "08_Fantasy_Mushroom.obj";

            var planting = new (string asset, float x, float z, float size, float yaw)[]
            {
                // Northwest grove, around the magic tree.
                (flower, -9.7f, 7.1f, 1.15f, 20f),
                (flower, -8.7f, 6.3f, 0.85f, 112f),
                (mushroom, -9.8f, 8.7f, 0.85f, 68f),
                (shrub, -10.8f, 10.2f, 1.15f, 34f),
                (flower, -11.8f, 10.8f, 0.95f, 71f),
                (flower, -6.9f, 9.4f, 0.9f, 136f),
                (rock, -7.0f, 8.8f, 0.9f, 47f),

                // Northeast meadow and river bank.
                (shrub, 4.2f, 9.5f, 1.2f, 145f),
                (flower, 3.5f, 8.5f, 1.0f, 94f),
                (flower, 5.0f, 8.2f, 0.8f, 210f),
                (mushroom, 5.4f, 9.2f, 0.7f, 25f),
                (flower, 8.1f, 3.1f, 1.05f, 32f),
                (rock, 8.6f, 3.9f, 0.85f, 154f),
                (flower, 12.3f, 4.7f, 0.95f, 145f),
                (flower, 12.9f, 5.6f, 0.75f, 62f),

                // Southwest garden border.
                (shrub, -7.5f, -7.9f, 1.25f, 15f),
                (mushroom, -8.6f, -8.1f, 0.8f, 80f),
                (flower, -7.4f, -9.0f, 1.15f, 205f),
                (flower, -6.2f, -8.7f, 0.9f, 45f),
                (rock, -11.8f, -10.1f, 0.8f, 68f),
                (flower, -12.1f, -10.9f, 1.05f, 93f),
                (flower, -11.0f, -11.6f, 0.8f, 165f),

                // Southeast grove, clear of the starting area and crystal.
                (shrub, 7.6f, -8.3f, 1.2f, 129f),
                (mushroom, 8.1f, -9.0f, 0.75f, 104f),
                (flower, 7.3f, -7.7f, 0.9f, 44f),
                (flower, 5.8f, -10.8f, 1.0f, 184f),
                (flower, 4.7f, -11.2f, 0.85f, 76f),
                (shrub, 3.8f, -12.4f, 1.0f, 98f),
                (flower, 12.0f, -8.3f, 1.05f, 37f),
                (mushroom, 12.7f, -8.8f, 0.7f, 164f),
            };

            for (int i = 0; i < planting.Length; i++)
            {
                var (asset, x, z, size, yaw) = planting[i];
                LoadAndPlace(parent, "Assets/Models/03_Vegetation/" + asset,
                    $"GardenPlanting_{i:00}", new Vector3(x, 0f, z),
                    Quaternion.Euler(0f, yaw, 0f), Vector3.one * size);
            }
        }

        private static void PlaceFlowerBorders(Transform parent)
        {
            const string vegetation = "Assets/Models/03_Vegetation/";
            const string flower = vegetation + "04_Flower_Clump.obj";
            const string pinkFlower = PastelGardenPack + "03_Pink_Garden_Flower.obj";
            const string shrub = PastelGardenPack + "02_Flowering_Bush.obj";
            const string tuft = vegetation + "03_Grass_Tuft.obj";
            const string rock = PastelGardenPack + "04_Rounded_Rock.obj";

            // Follow the lawn borders, the inside of the path, and both river banks.
            var beds = new (float x, float z, int yaw)[]
            {
                (-12.0f, 5.8f, 18), (-12.4f, 8.5f, 95), (-12.4f, 12.1f, 46),
                (-9.1f, 11.7f, 155), (-6.2f, 11.6f, 12), (-3.1f, 10.8f, 117),
                (0.0f, 11.4f, 60), (2.6f, 12.1f, 198), (5.8f, 11.8f, 45),
                (8.1f, 9.8f, 86), (8.0f, 5.7f, 149), (8.1f, -3.5f, 20),
                (8.0f, -7.0f, 0), (8.1f, -11.6f, 31), (12.2f, -11.2f, 141),
                (12.5f, -4.9f, 48), (12.5f, 2.8f, 142), (12.1f, 8.0f, 58),
                (12.4f, 11.4f, 190), (-8.7f, -12.3f, 157), (-5.4f, -11.7f, 70),
                (-1.0f, -12.4f, 136), (1.8f, -10.9f, 54), (-10.7f, -6.1f, 204),
                (-10.2f, -2.1f, 6), (-7.8f, 2.7f, 89), (-5.9f, 3.9f, 42),
                (-1.4f, 5.8f, 152), (1.1f, 7.5f, 15), (3.3f, 5.9f, 101),
                (3.8f, 2.9f, 60), (5.7f, 2.2f, 173),
            };

            var layers = new (string asset, float x, float z, float size, float y, int yaw)[]
            {
                (shrub, 0f, 0f, 1.3f, 0f, 0),
                (pinkFlower, -0.82f, -0.35f, 1.05f, 0f, 120),
                (flower, 0.70f, -0.57f, 0.92f, 0f, 240),
                (tuft, 0.13f, -0.90f, 0.94f, -0.29f, 30),
                (rock, 0.67f, 0.50f, 0.78f, -0.04f, 80),
            };

            for (int i = 0; i < beds.Length; i++)
            {
                var (x, z, yaw) = beds[i];
                Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
                for (int j = 0; j < layers.Length; j++)
                {
                    var (asset, dx, dz, size, y, angle) = layers[j];
                    Vector3 position = new Vector3(x, y, z) + rotation * new Vector3(dx, 0f, dz);
                    LoadAndPlace(parent, asset, $"FlowerBorder_{i:00}_{j}",
                        position, Quaternion.Euler(0f, yaw + angle, 0f), Vector3.one * size);
                }
            }
        }

        private static void PlaceLevelHazards(Transform parent)
        {
            const string crate = "01_Pastel_Crate.obj";
            const string barrel = "02_Barrel.obj";
            const string wall = "03_Low_Stone_Wall.obj";
            const string spikes = "04_Cute_Spike_Trap.obj";
            const string log = "05_Garden_Log_Obstacle.obj";
            const string arch = ExtraGardenPack + "25_Flower_Garden_Arch.obj";
            const string lily = ExtraGardenPack + "27_Lily_Pad.obj";

            LoadAndPlace(parent, arch, "StartingArch", new Vector3(0.6f, 0f, -11.1f),
                Quaternion.identity, Vector3.one * 1.55f);

            var obstacles = new (string asset, float x, float z, float scale, Vector3 bounds)[]
            {
                (crate, 0.4f, -8.8f, 0.78f, new Vector3(0.94f, 0.94f, 1f)),
                (barrel, 2.3f, -8.2f, 0.76f, new Vector3(0.85f, 0.9f, 0.85f)),
                (log, -0.8f, -6.5f, 0.9f, new Vector3(1.9f, 0.72f, 0.68f)),
                (spikes, 3.3f, -6.1f, 0.82f, new Vector3(1.4f, 0.81f, 1.4f)),
                (wall, 4.6f, -3.7f, 0.82f, new Vector3(1.8f, 1.25f, 0.54f)),
                (barrel, 6.3f, -1.7f, 0.76f, new Vector3(0.85f, 0.9f, 0.85f)),
                (crate, 12.1f, 2.3f, 0.85f, new Vector3(0.94f, 0.94f, 1f)),
                (spikes, 7.4f, 2.1f, 0.75f, new Vector3(1.4f, 0.81f, 1.4f)),
            };

            GameObject hazards = new GameObject("Level1_Hazards") { layer = LayerMask.NameToLayer("Level Hazard") };
            hazards.transform.SetParent(parent, false);
            Undo.RegisterCreatedObjectUndo(hazards, "Create Level 1 Hazards");
            for (int i = 0; i < obstacles.Length; i++)
            {
                var (asset, x, z, scale, bounds) = obstacles[i];
                if (LoadAndPlace(parent, GardenObstaclePack + asset, $"DangerObstacle_{i:00}", new Vector3(x, 0f, z),
                    Quaternion.identity, Vector3.one * scale) != null)
                {
                    Vector3 size = bounds * scale;
                    AddHazardVolume(hazards, GardenPoint(new Vector3(x, size.y * 0.5f, z)), size);
                }
            }

            // The opening between the two water volumes lines up with the bridge deck.
            float length = Level1PipiSpawn.GardenDepth * 0.5f - 1.2f;
            foreach (int side in new[] { -1, 1 })
            {
                AddHazardVolume(hazards, new Vector3(10f * GardenScaleX, -0.18f, side * (1.2f + length * 0.5f)),
                    new Vector3(1.44f, 0.55f, length));
            }

            foreach (int z in new[] { -10, -6, -3, 4, 7, 11 })
            {
                LoadAndPlace(parent, lily, $"RiverLily_{z}", new Vector3(10f, 0.07f, z),
                    Quaternion.Euler(0f, z * 23f, 0f), Vector3.one * 0.9f);
            }
        }

        private static void AddHazardVolume(GameObject owner, Vector3 center, Vector3 size)
        {
            BoxCollider trigger = Undo.AddComponent<BoxCollider>(owner);
            trigger.isTrigger = true;
            trigger.center = center;
            trigger.size = size;
        }

        private static GameObject LoadAndPlace(
            Transform parent,
            string assetPath,
            string objectName,
            Vector3 position,
            Quaternion rotation,
            Vector3? localScale = null)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab == null)
            {
                Debug.LogWarning($"[Level1UIBuilder] Missing world asset: {assetPath}");
                return null;
            }

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.name = objectName;
            instance.transform.position = GardenPoint(position);
            // The original garden props were authored Z-up. The ground kit is already Y-up.
            Quaternion assetOrientation = assetPath.StartsWith("Assets/Models/", System.StringComparison.Ordinal)
                ? Quaternion.Euler(-90f, 0f, 0f)
                : Quaternion.identity;
            instance.transform.rotation = rotation * assetOrientation;
            instance.transform.localScale = localScale ?? Vector3.one;
            Undo.RegisterCreatedObjectUndo(instance, $"Create {objectName}");
            return instance;
        }

        private static void ConfigureSprites()
        {
            if (!Directory.Exists(SpritesDir))
            {
                Debug.LogWarning("[Level1UIBuilder] Sprite directory not found: " + SpritesDir);
                return;
            }

            AssetDatabase.Refresh();
            var nineSliceBorders = new Dictionary<string, Vector4>
            {
                { "UI_Pill_Cream.png", new Vector4(44, 44, 44, 44) },
                { "UI_Card_Pastel.png", new Vector4(48, 48, 48, 48) }
            };

            foreach (string file in Directory.GetFiles(SpritesDir, "*.png"))
            {
                string assetPath = file.Replace("\\", "/");
                if (AssetImporter.GetAtPath(assetPath) is TextureImporter importer)
                {
                    bool changed = false;
                    if (importer.textureType != TextureImporterType.Sprite)
                    {
                        importer.textureType = TextureImporterType.Sprite;
                        changed = true;
                    }
                    if (importer.spriteImportMode != SpriteImportMode.Single)
                    {
                        importer.spriteImportMode = SpriteImportMode.Single;
                        changed = true;
                    }
                    if (!importer.alphaIsTransparency)
                    {
                        importer.alphaIsTransparency = true;
                        changed = true;
                    }

                    string fileName = Path.GetFileName(assetPath);
                    if (nineSliceBorders.TryGetValue(fileName, out Vector4 border) && importer.spriteBorder != border)
                    {
                        importer.spriteBorder = border;
                        changed = true;
                    }

                    if (changed)
                    {
                        importer.SaveAndReimport();
                    }
                }
            }
        }

        private static GameObject CreateRootCanvas(string name)
        {
            GameObject go = new GameObject(name);
            RectTransform rootRect = go.AddComponent<RectTransform>();
            rootRect.localScale = Vector3.one;
            rootRect.anchoredPosition = Vector2.zero;

            Canvas canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            CanvasScaler scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            go.AddComponent<GraphicRaycaster>();
            return go;
        }

        private static void EnsureEventSystemInActiveScene()
        {
            if (Object.FindAnyObjectByType<EventSystem>() != null)
            {
                return;
            }

            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            es.AddComponent<InputSystemUIInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
            Undo.RegisterCreatedObjectUndo(es, "Create EventSystem");
        }

        private static void BuildTopLeftCluster(
            Transform parent,
            GameObject crystalAsset,
            out Text levelTitleText,
            out RectTransform energyPillRect,
            out Text energyCountText)
        {
            RectTransform cluster = CreateRect("TopLeftCluster", parent);
            cluster.anchorMin = new Vector2(0f, 1f);
            cluster.anchorMax = new Vector2(0f, 1f);
            cluster.pivot = new Vector2(0f, 1f);
            cluster.anchoredPosition = new Vector2(32f, -28f);
            cluster.sizeDelta = new Vector2(344f, 132f);

            // Level Badge Pill
            RectTransform levelPill = CreateSlicedPanel("LevelBadgePill", cluster, "UI_Pill_Cream.png", Color.white);
            levelPill.anchorMin = new Vector2(0f, 1f);
            levelPill.anchorMax = new Vector2(0f, 1f);
            levelPill.pivot = new Vector2(0f, 1f);
            levelPill.anchoredPosition = Vector2.zero;
            levelPill.sizeDelta = new Vector2(344f, 64f);
            levelPill.GetComponent<Image>().raycastTarget = false;

            levelTitleText = CreateText(
                "LevelTitleText",
                levelPill,
                "Level 1 · The Flower Garden",
                24,
                FontStyle.Bold,
                ColWarmWoodText,
                TextAnchor.MiddleLeft);
            RectTransform titleRt = levelTitleText.rectTransform;
            titleRt.anchorMin = new Vector2(0f, 0f);
            titleRt.anchorMax = new Vector2(1f, 1f);
            titleRt.offsetMin = new Vector2(20f, 6f);
            titleRt.offsetMax = new Vector2(-20f, -6f);
            levelTitleText.raycastTarget = false;
            levelTitleText.resizeTextForBestFit = true;
            levelTitleText.resizeTextMinSize = 18;
            levelTitleText.resizeTextMaxSize = 24;

            // Energy Counter Pill
            energyPillRect = CreateSlicedPanel("EnergyCounterPill", cluster, "UI_Pill_Cream.png", Color.white);
            energyPillRect.anchorMin = new Vector2(0f, 1f);
            energyPillRect.anchorMax = new Vector2(0f, 1f);
            energyPillRect.pivot = new Vector2(0f, 1f);
            energyPillRect.anchoredPosition = new Vector2(0f, -76f);
            energyPillRect.sizeDelta = new Vector2(156f, 56f);
            energyPillRect.GetComponent<Image>().raycastTarget = false;

            Create3DPreviewSlot(
                "EnergyCrystal3D",
                energyPillRect,
                crystalAsset,
                "UI_Icon_CrystalFallback.png",
                ColLavender,
                new Vector2(12f, 0f),
                new Vector2(44f, 44f),
                spinSpeed: 0f,
                anchorLeft: true,
                staticFrontView: true);

            energyCountText = CreateText(
                "EnergyCountText",
                energyPillRect,
                "0 / 3",
                26,
                FontStyle.Bold,
                ColWarmWoodText,
                TextAnchor.MiddleLeft);
            RectTransform energyRt = energyCountText.rectTransform;
            energyRt.anchorMin = new Vector2(0f, 0f);
            energyRt.anchorMax = new Vector2(1f, 1f);
            energyRt.offsetMin = new Vector2(64f, 4f);
            energyRt.offsetMax = new Vector2(-18f, -4f);
            energyCountText.raycastTarget = false;
        }

        private static void BuildTutorialPromptPill(Transform parent, out CanvasGroup group, out Text promptText)
        {
            RectTransform pill = CreateSlicedPanel("TutorialPromptPill", parent, "UI_Pill_Cream.png", Color.white);
            pill.anchorMin = new Vector2(0.5f, 1f);
            pill.anchorMax = new Vector2(0.5f, 1f);
            pill.pivot = new Vector2(0.5f, 1f);
            pill.anchoredPosition = new Vector2(0f, -28f);
            pill.sizeDelta = new Vector2(720f, 76f);

            group = pill.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;

            promptText = CreateText(
                "TutorialPromptText",
                pill,
                "Geser joystick kiri (atau WASD) untuk menjelajahi taman",
                22,
                FontStyle.Bold,
                ColWarmWoodText,
                TextAnchor.MiddleCenter);
            promptText.resizeTextForBestFit = true;
            promptText.resizeTextMinSize = 16;
            promptText.resizeTextMaxSize = 23;
            RectTransform trt = promptText.rectTransform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(28f, 10f);
            trt.offsetMax = new Vector2(-28f, -10f);
        }

        private static void BuildTopRightCluster(Transform parent, out Button camResetBtn, out Button pauseBtn)
        {
            RectTransform cluster = CreateRect("TopRightUtilities", parent);
            cluster.anchorMin = new Vector2(1f, 1f);
            cluster.anchorMax = new Vector2(1f, 1f);
            cluster.pivot = new Vector2(1f, 1f);
            cluster.anchoredPosition = new Vector2(-36f, -28f);
            cluster.sizeDelta = new Vector2(220f, 104f);

            pauseBtn = CreateCircleIconButton(
                "PauseButton",
                cluster,
                new Vector2(0f, 0f),
                new Vector2(98f, 98f),
                ColCreamWhite,
                "UI_Icon_Pause.png",
                ColWarmWoodText,
                anchorRight: true);

            camResetBtn = CreateCircleIconButton(
                "CameraResetButton",
                cluster,
                new Vector2(-114f, -4f),
                new Vector2(88f, 88f),
                ColSkyBlue,
                "UI_Icon_CameraReset.png",
                ColCreamWhite,
                anchorRight: true);
        }

        private static VirtualJoystick BuildVirtualJoystick(Transform parent)
        {
            RectTransform root = CreateRect("VirtualJoystick", parent);
            root.anchorMin = new Vector2(0f, 0f);
            root.anchorMax = new Vector2(0f, 0f);
            root.pivot = new Vector2(0.5f, 0.5f);
            root.anchoredPosition = new Vector2(180f, 180f);
            root.sizeDelta = new Vector2(240f, 240f);

            Image ring = CreateImage("JoystickRing", root, "UI_Joystick_Ring.png", Color.white);
            StretchFull(ring.rectTransform);

            Image knob = CreateImage("JoystickKnob", root, "UI_Joystick_Knob.png", ColPastelPink);
            knob.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            knob.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            knob.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            knob.rectTransform.anchoredPosition = Vector2.zero;
            knob.rectTransform.sizeDelta = new Vector2(106f, 106f);

            VirtualJoystick joystick = root.gameObject.AddComponent<VirtualJoystick>();
            SerializedObject so = new SerializedObject(joystick);
            so.FindProperty("backgroundRing").objectReferenceValue = ring.rectTransform;
            so.FindProperty("handleKnob").objectReferenceValue = knob.rectTransform;
            so.ApplyModifiedPropertiesWithoutUndo();

            return joystick;
        }

        private static void BuildBottomRightControls(
            Transform parent,
            GameObject pipiAsset,
            GameObject pawSwitchAsset,
            out Button transformBtn,
            out RectTransform transformRect,
            out Image transformBg,
            out Image cooldownRadial,
            out Image blockedXIcon,
            out Text transformBadgeText,
            out UI3DModelPreview pipiPreview,
            out Button jumpBtn,
            out Button interactBtn,
            out CanvasGroup interactGroup,
            out Text interactLabelText)
        {
            RectTransform arcRoot = CreateRect("ActionThumbArc", parent);
            arcRoot.anchorMin = new Vector2(1f, 0f);
            arcRoot.anchorMax = new Vector2(1f, 0f);
            arcRoot.pivot = new Vector2(1f, 0f);
            arcRoot.anchoredPosition = new Vector2(-42f, 38f);
            arcRoot.sizeDelta = new Vector2(400f, 360f);

            // Primary Action: Transform Button (168x168) with live 3D Pipi preview
            GameObject tObj = new GameObject("TransformButton");
            tObj.transform.SetParent(arcRoot, false);
            transformRect = tObj.AddComponent<RectTransform>();
            transformRect.anchorMin = new Vector2(1f, 0f);
            transformRect.anchorMax = new Vector2(1f, 0f);
            transformRect.pivot = new Vector2(0.5f, 0.5f);
            transformRect.anchoredPosition = new Vector2(-94f, 100f);
            transformRect.sizeDelta = new Vector2(168f, 168f);

            transformBg = tObj.AddComponent<Image>();
            transformBg.sprite = LoadSprite("UI_Circle_Soft.png");
            transformBg.color = ColPastelPink;

            transformBtn = tObj.AddComponent<Button>();
            transformBtn.targetGraphic = transformBg;

            pipiPreview = Create3DPreviewSlot(
                "Pipi3DPreview",
                transformRect,
                pipiAsset,
                "UI_Icon_PawFallback.png",
                ColCreamWhite,
                Vector2.zero,
                new Vector2(132f, 132f),
                spinSpeed: 18f,
                anchorLeft: false);

            // Cooldown radial fill overlay
            cooldownRadial = CreateImage("CooldownRadial", transformRect, "UI_Radial_Fill.png", new Color(1f, 1f, 1f, 0.52f));
            StretchFull(cooldownRadial.rectTransform, 10f);
            cooldownRadial.type = Image.Type.Filled;
            cooldownRadial.fillMethod = Image.FillMethod.Radial360;
            cooldownRadial.fillOrigin = (int)Image.Origin360.Top;
            cooldownRadial.fillClockwise = false;
            cooldownRadial.fillAmount = 0f;
            cooldownRadial.raycastTarget = false;

            // Blocked Transform X icon overlay
            blockedXIcon = CreateImage("BlockedXIcon", transformRect, "UI_Icon_BlockedX.png", ColCoral);
            blockedXIcon.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            blockedXIcon.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            blockedXIcon.rectTransform.sizeDelta = new Vector2(88f, 88f);
            blockedXIcon.raycastTarget = false;
            blockedXIcon.gameObject.SetActive(false);

            // Mode Badge Pill below Transform button
            RectTransform badgePill = CreateSlicedPanel("TransformModeBadge", transformRect, "UI_Pill_Cream.png", Color.white);
            badgePill.anchorMin = new Vector2(0.5f, 0f);
            badgePill.anchorMax = new Vector2(0.5f, 0f);
            badgePill.pivot = new Vector2(0.5f, 0.5f);
            badgePill.anchoredPosition = new Vector2(0f, -6f);
            badgePill.sizeDelta = new Vector2(138f, 40f);

            transformBadgeText = CreateText(
                "TransformBadgeText",
                badgePill,
                "BIG 1.6x",
                17,
                FontStyle.Bold,
                ColWarmWoodText,
                TextAnchor.MiddleCenter);
            StretchFull(transformBadgeText.rectTransform, 6f);

            // Secondary Action: Jump Button (134x134) in thumb arc to the left of Transform
            jumpBtn = CreateCircleIconButton(
                "JumpButton",
                arcRoot,
                new Vector2(-264f, 76f),
                new Vector2(134f, 134f),
                ColButterYellow,
                "UI_Icon_Jump.png",
                ColWarmWoodText,
                anchorRight: true,
                centeredPivot: true);

            // Contextual Interact Button (122x122) above Transform, hidden by default
            GameObject iObj = new GameObject("InteractButton");
            iObj.transform.SetParent(arcRoot, false);
            RectTransform iRt = iObj.AddComponent<RectTransform>();
            iRt.anchorMin = new Vector2(1f, 0f);
            iRt.anchorMax = new Vector2(1f, 0f);
            iRt.pivot = new Vector2(0.5f, 0.5f);
            iRt.anchoredPosition = new Vector2(-100f, 272f);
            iRt.sizeDelta = new Vector2(122f, 122f);

            Image iBg = iObj.AddComponent<Image>();
            iBg.sprite = LoadSprite("UI_Circle_Soft.png");
            iBg.color = ColMint;

            interactBtn = iObj.AddComponent<Button>();
            interactBtn.targetGraphic = iBg;

            interactGroup = iObj.AddComponent<CanvasGroup>();
            interactGroup.alpha = 0f;
            interactGroup.blocksRaycasts = false;

            Create3DPreviewSlot(
                "PawSwitch3DPreview",
                iRt,
                pawSwitchAsset,
                "UI_Icon_PawFallback.png",
                ColCreamWhite,
                new Vector2(0f, 6f),
                new Vector2(84f, 84f),
                spinSpeed: 24f,
                anchorLeft: false);

            RectTransform interactPill = CreateSlicedPanel("InteractLabelPill", iRt, "UI_Pill_Cream.png", Color.white);
            interactPill.anchorMin = new Vector2(0.5f, 0f);
            interactPill.anchorMax = new Vector2(0.5f, 0f);
            interactPill.pivot = new Vector2(0.5f, 0.5f);
            interactPill.anchoredPosition = new Vector2(0f, -4f);
            interactPill.sizeDelta = new Vector2(114f, 34f);

            interactLabelText = CreateText(
                "InteractLabelText",
                interactPill,
                "Sentuh (F)",
                15,
                FontStyle.Bold,
                ColWarmWoodText,
                TextAnchor.MiddleCenter);
            StretchFull(interactLabelText.rectTransform, 4f);
        }

        private static void BuildPauseOverlay(
            Transform parent,
            out GameObject overlayRoot,
            out GameObject settingsPanel,
            out Button resumeBtn,
            out Button restartBtn,
            out Button settingsBtn,
            out Button closeSettingsBtn,
            out Button mainMenuBtn,
            out Slider musicSlider,
            out Slider sfxSlider,
            out Slider camSensSlider,
            out Slider hudScaleSlider)
        {
            overlayRoot = CreateBackdrop("PauseOverlay", parent);
            RectTransform card = CreateSlicedPanel("PauseCard", overlayRoot.transform, "UI_Card_Pastel.png", Color.white);
            card.anchorMin = new Vector2(0.5f, 0.5f);
            card.anchorMax = new Vector2(0.5f, 0.5f);
            card.sizeDelta = new Vector2(620f, 640f);

            Text header = CreateText("PauseHeader", card, "Permainan Dijeda", 36, FontStyle.Bold, ColWarmWoodText, TextAnchor.MiddleCenter);
            header.rectTransform.anchorMin = new Vector2(0f, 1f);
            header.rectTransform.anchorMax = new Vector2(1f, 1f);
            header.rectTransform.pivot = new Vector2(0.5f, 1f);
            header.rectTransform.anchoredPosition = new Vector2(0f, -34f);
            header.rectTransform.sizeDelta = new Vector2(0f, 56f);

            resumeBtn = CreateMenuButton("ResumeButton", card, "Lanjutkan", ColMint, ColWarmWoodText, new Vector2(0f, 140f));
            restartBtn = CreateMenuButton("RestartButton", card, "Ulangi Level 1", ColButterYellow, ColWarmWoodText, new Vector2(0f, 45f));
            settingsBtn = CreateMenuButton("SettingsButton", card, "Pengaturan", ColLavender, ColWarmWoodText, new Vector2(0f, -50f));
            mainMenuBtn = CreateMenuButton("MainMenuButton", card, "Menu Utama", ColPastelPink, ColWarmWoodText, new Vector2(0f, -145f));

            // Inline Settings SubPanel (toggled by Pengaturan button)
            settingsPanel = new GameObject("SettingsSubPanel");
            settingsPanel.transform.SetParent(card, false);
            RectTransform spRt = settingsPanel.AddComponent<RectTransform>();
            spRt.anchorMin = new Vector2(0.5f, 0.5f);
            spRt.anchorMax = new Vector2(0.5f, 0.5f);
            spRt.sizeDelta = new Vector2(540f, 410f);
            spRt.anchoredPosition = new Vector2(0f, -20f);

            Image spBg = settingsPanel.AddComponent<Image>();
            spBg.sprite = LoadSprite("UI_Pill_Cream.png");
            spBg.type = Image.Type.Sliced;

            musicSlider = CreateLabeledSlider("MusicSlider", spRt, "Volume Musik", 120f);
            sfxSlider = CreateLabeledSlider("SfxSlider", spRt, "Volume SFX", 35f);
            camSensSlider = CreateLabeledSlider("CameraSensitivitySlider", spRt, "Sensitivitas Kamera", -50f);
            hudScaleSlider = CreateLabeledSlider("HudScaleSlider", spRt, "Ukuran Tombol Touch", -135f, minVal: 0.85f, maxVal: 1.2f);

            closeSettingsBtn = CreateMenuButton("CloseSettingsButton", spRt, "Tutup", ColMint, ColWarmWoodText, new Vector2(0f, -172f), 180f, 52f);

            settingsPanel.SetActive(false);
            overlayRoot.SetActive(false);
        }

        private static void BuildLevelCompleteOverlay(
            Transform parent,
            GameObject flowerAsset,
            out GameObject overlayRoot,
            out Text summaryText,
            out Button nextLevelBtn,
            out Button replayBtn,
            out Button mainMenuBtn)
        {
            overlayRoot = CreateBackdrop("LevelCompleteOverlay", parent);
            RectTransform card = CreateSlicedPanel("LevelCompleteCard", overlayRoot.transform, "UI_Card_Pastel.png", Color.white);
            card.anchorMin = new Vector2(0.5f, 0.5f);
            card.anchorMax = new Vector2(0.5f, 0.5f);
            card.sizeDelta = new Vector2(620f, 600f);

            Create3DPreviewSlot(
                "ShowcaseFlower3D",
                card,
                flowerAsset,
                "UI_Icon_PawFallback.png",
                ColPastelPink,
                new Vector2(0f, 191f),
                new Vector2(144f, 144f),
                spinSpeed: 0f,
                anchorLeft: false,
                staticFrontView: true);

            Text title = CreateText("CompleteTitle", card, "Taman Bunga Mekar!", 38, FontStyle.Bold, ColWarmWoodText, TextAnchor.MiddleCenter);
            title.rectTransform.anchoredPosition = new Vector2(0f, 86f);
            title.rectTransform.sizeDelta = new Vector2(540f, 58f);

            summaryText = CreateText(
                "CompleteSummary",
                card,
                "Taman bunga kembali bermekaran!\nEnergi Kehidupan Terkumpul: 3 / 3",
                23,
                FontStyle.Normal,
                ColWarmWoodText,
                TextAnchor.MiddleCenter);
            summaryText.rectTransform.anchoredPosition = new Vector2(0f, 12f);
            summaryText.rectTransform.sizeDelta = new Vector2(540f, 76f);

            nextLevelBtn = CreateMenuButton("NextLevelButton", card, "Lanjut ke Level 2", ColMint, ColWarmWoodText, new Vector2(0f, -76f), 360f, 68f);
            replayBtn = CreateMenuButton("ReplayButton", card, "Main Lagi", ColButterYellow, ColWarmWoodText, new Vector2(0f, -154f), 360f, 60f);
            mainMenuBtn = CreateMenuButton("CompleteMenuButton", card, "Menu Utama", ColPastelPink, ColWarmWoodText, new Vector2(0f, -224f), 360f, 60f);

            overlayRoot.SetActive(false);
        }

        private static UI3DModelPreview Create3DPreviewSlot(
            string name,
            RectTransform parent,
            GameObject modelAsset,
            string fallbackSpriteName,
            Color fallbackTint,
            Vector2 anchoredPos,
            Vector2 size,
            float spinSpeed,
            bool anchorLeft,
            bool staticFrontView = false)
        {
            RectTransform slot = CreateRect(name, parent);
            if (anchorLeft)
            {
                slot.anchorMin = new Vector2(0f, 0.5f);
                slot.anchorMax = new Vector2(0f, 0.5f);
                slot.pivot = new Vector2(0f, 0.5f);
            }
            else
            {
                slot.anchorMin = new Vector2(0.5f, 0.5f);
                slot.anchorMax = new Vector2(0.5f, 0.5f);
                slot.pivot = new Vector2(0.5f, 0.5f);
            }
            slot.anchoredPosition = anchoredPos;
            slot.sizeDelta = size;

            Image fallback = CreateImage(name + "_Fallback", slot, fallbackSpriteName, fallbackTint);
            StretchFull(fallback.rectTransform, 6f);
            fallback.raycastTarget = false;

            GameObject rawObj = new GameObject(name + "_Raw3D");
            rawObj.transform.SetParent(slot, false);
            RectTransform rawRt = rawObj.AddComponent<RectTransform>();
            StretchFull(rawRt);

            RawImage raw = rawObj.AddComponent<RawImage>();
            raw.raycastTarget = false;
            raw.enabled = false;

            UI3DModelPreview preview = rawObj.AddComponent<UI3DModelPreview>();
            SerializedObject so = new SerializedObject(preview);
            so.FindProperty("modelPrefab").objectReferenceValue = modelAsset;
            so.FindProperty("fallbackGraphic").objectReferenceValue = fallback;
            so.FindProperty("spinDegreesPerSecond").floatValue = spinSpeed;
            if (modelAsset != null && AssetDatabase.GetAssetPath(modelAsset).EndsWith(".obj", System.StringComparison.OrdinalIgnoreCase))
            {
                so.FindProperty("modelRotationOffset").vector3Value = new Vector3(-90f, 0f, 0f);
            }
            if (staticFrontView)
            {
                so.FindProperty("bobAmplitude").floatValue = 0f;
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            return preview;
        }

        private static Button CreateCircleIconButton(
            string name,
            Transform parent,
            Vector2 anchoredPos,
            Vector2 size,
            Color bgTint,
            string iconSpriteName,
            Color iconTint,
            bool anchorRight,
            bool centeredPivot = false)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            if (anchorRight)
            {
                float yAnchor = centeredPivot ? 0f : 1f;
                rt.anchorMin = new Vector2(1f, yAnchor);
                rt.anchorMax = new Vector2(1f, yAnchor);
                rt.pivot = centeredPivot ? new Vector2(0.5f, 0.5f) : new Vector2(1f, 1f);
            }
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            Image bg = go.AddComponent<Image>();
            bg.sprite = LoadSprite("UI_Circle_Soft.png");
            bg.color = bgTint;

            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = bg;

            Image icon = CreateImage("Icon", rt, iconSpriteName, iconTint);
            icon.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            icon.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            icon.rectTransform.sizeDelta = size * 0.54f;
            icon.raycastTarget = false;

            return btn;
        }

        private static Button CreateMenuButton(
            string name,
            Transform parent,
            string label,
            Color bgTint,
            Color textColor,
            Vector2 anchoredPos,
            float width = 360f,
            float height = 74f)
        {
            RectTransform rt = CreateSlicedPanel(name, parent, "UI_Pill_Cream.png", bgTint);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(width, height);

            Button btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = rt.GetComponent<Image>();

            Text txt = CreateText("Label", rt, label, 24, FontStyle.Bold, textColor, TextAnchor.MiddleCenter);
            StretchFull(txt.rectTransform, 8f);
            txt.raycastTarget = false;
            return btn;
        }

        private static Slider CreateLabeledSlider(
            string name,
            Transform parent,
            string label,
            float yPos,
            float minVal = 0f,
            float maxVal = 1f)
        {
            RectTransform row = CreateRect(name + "_Row", parent);
            row.anchorMin = new Vector2(0.5f, 0.5f);
            row.anchorMax = new Vector2(0.5f, 0.5f);
            row.anchoredPosition = new Vector2(0f, yPos);
            row.sizeDelta = new Vector2(460f, 64f);

            Text lbl = CreateText("Label", row, label, 20, FontStyle.Bold, ColWarmWoodText, TextAnchor.MiddleLeft);
            lbl.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            lbl.rectTransform.anchorMax = new Vector2(1f, 1f);
            lbl.rectTransform.offsetMin = Vector2.zero;
            lbl.rectTransform.offsetMax = Vector2.zero;

            GameObject sliderObj = new GameObject(name);
            sliderObj.transform.SetParent(row, false);
            RectTransform sRt = sliderObj.AddComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0f, 0f);
            sRt.anchorMax = new Vector2(1f, 0.48f);
            sRt.offsetMin = Vector2.zero;
            sRt.offsetMax = Vector2.zero;

            Image bg = CreateImage("Background", sRt, "UI_Pill_Cream.png", new Color(0.92f, 0.87f, 0.78f, 1f));
            bg.type = Image.Type.Sliced;
            StretchFull(bg.rectTransform, 4f);

            RectTransform fillArea = CreateRect("Fill Area", sRt);
            StretchFull(fillArea, 6f);
            Image fill = CreateImage("Fill", fillArea, "UI_Pill_Cream.png", ColMint);
            fill.type = Image.Type.Sliced;
            StretchFull(fill.rectTransform);

            RectTransform handleArea = CreateRect("Handle Slide Area", sRt);
            StretchFull(handleArea, 8f);
            Image handle = CreateImage("Handle", handleArea, "UI_Joystick_Knob.png", ColPastelPink);
            handle.rectTransform.sizeDelta = new Vector2(28f, 28f);

            Slider slider = sliderObj.AddComponent<Slider>();
            slider.minValue = minVal;
            slider.maxValue = maxVal;
            slider.value = Mathf.Lerp(minVal, maxVal, 0.7f);
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            return slider;
        }

        private static GameObject CreateBackdrop(string name, Transform parent)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            StretchFull(rt);
            Image img = go.AddComponent<Image>();
            img.color = ColOverlayBackdrop;
            return go;
        }

        private static RectTransform CreateSlicedPanel(string name, Transform parent, string spriteName, Color tint)
        {
            Image img = CreateImage(name, parent, spriteName, tint);
            img.type = Image.Type.Sliced;
            return img.rectTransform;
        }

        private static Image CreateImage(string name, Transform parent, string spriteName, Color tint)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            Image img = go.AddComponent<Image>();
            img.sprite = LoadSprite(spriteName);
            img.color = tint;
            return img;
        }

        private static Text CreateText(
            string name,
            Transform parent,
            string content,
            int fontSize,
            FontStyle style,
            Color color,
            TextAnchor alignment)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            Text txt = go.AddComponent<Text>();
            txt.font = GetDefaultFont();
            txt.text = content;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = alignment;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            return txt;
        }

        private static RectTransform CreateRect(string name, Transform parent)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.AddComponent<RectTransform>();
        }

        private static void StretchFull(RectTransform rt, float padding = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padding, padding);
            rt.offsetMax = new Vector2(-padding, -padding);
        }

        private static Sprite LoadSprite(string fileName)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesDir}/{fileName}");
        }

        private static Font GetDefaultFont()
        {
            if (_cachedFont != null)
            {
                return _cachedFont;
            }

            _cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_cachedFont == null)
            {
                _cachedFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }
            if (_cachedFont == null)
            {
                _cachedFont = Font.CreateDynamicFontFromOSFont("Segoe UI", 24);
            }
            return _cachedFont;
        }

        private static void EnsureDirectoryForAsset(string assetPath)
        {
            string dir = Path.GetDirectoryName(assetPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
        }

        private static void Log3DAssetDiagnostic(GameObject asset, string path)
        {
            if (asset == null)
            {
                Debug.LogWarning($"[Level1UIBuilder] 3D asset could not be loaded (check Git LFS): {path}. Fallback 2D icon will be used until pulled.");
                return;
            }

            MeshFilter[] meshes = asset.GetComponentsInChildren<MeshFilter>(true);
            SkinnedMeshRenderer[] skinned = asset.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if (meshes.Length == 0 && skinned.Length == 0)
            {
                Debug.LogWarning($"[Level1UIBuilder] 3D asset has no imported mesh yet (likely a Git LFS pointer — run 'git lfs pull'): {path}. Fallback 2D icon will show automatically.");
            }
        }
    }
}
