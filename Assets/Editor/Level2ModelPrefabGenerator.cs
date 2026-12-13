using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

[InitializeOnLoad]
internal static class Level2ModelPrefabGenerator
{
    private const string OutputFolder = "Assets/Resources/Level2Models";

    static Level2ModelPrefabGenerator()
    {
        EditorApplication.delayCall += EnsurePrefabs;
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
    }

    [MenuItem("Tools/Pipi/Generate Level 2 Model Prefabs")]
    private static void GenerateFromMenu()
    {
        EnsurePrefabs();
    }

    internal static void GenerateBeforeBuild()
    {
        EnsurePrefabs();
    }

    private static void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredEditMode)
        {
            EditorApplication.delayCall += EnsurePrefabs;
        }
    }

    private static void EnsurePrefabs()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            return;
        }

        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += EnsurePrefabs;
            return;
        }

        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
        {
            AssetDatabase.CreateFolder("Assets", "Resources");
        }

        if (!AssetDatabase.IsValidFolder(OutputFolder))
        {
            AssetDatabase.CreateFolder("Assets/Resources", "Level2Models");
        }

        CreatePrefab("Assets/Models/03_Vegetation/04_Flower_Clump.obj", "FlowerClump");
        CreatePrefab("Assets/Models/03_Vegetation/07_Rock_Cluster.obj", "RockCluster");
        CreatePrefab("Assets/Models/03_Vegetation/03_Grass_Tuft.obj", "GrassTuft");
        CreatePrefab("Assets/Models/03_Vegetation/06_Flowering_Shrub.obj", "FloweringShrub");
        CreatePrefab("Assets/Models/03_Vegetation/05_Pastel_Garden_Tree.obj", "PastelGardenTree");
        CreatePrefab("Assets/Models/03_Vegetation/08_Fantasy_Mushroom.obj", "FantasyMushroom");
        CreatePrefab("Assets/Models/04_Decoration/11_Fairy_Garden_Lamp.obj", "FairyGardenLamp");
        CreatePrefab("Assets/Models/05_Candy_River/12_Candy_River_Section.obj", "CandyRiverSection");
        CreatePrefab("Assets/Models/05_Candy_River/13_Candy_Cane_Prop.obj", "CandyCaneProp");
        CreatePrefab("Assets/Models/05_Candy_River/14_Lollipop_Prop.obj", "LollipopProp");
        CreatePrefab("Assets/Models/01_Paths/01_Path_Straight.obj", "PathStraight");
        CreatePrefab("Assets/Models/06_Puzzles/16_Paw_Switch.obj", "PawSwitch");
        CreatePrefab("Assets/Models/06_Puzzles/17_Pushable_Puzzle_Block.obj", "PushablePuzzleBlock");
        CreatePrefab("Assets/Models/01_Paths/01_Path_Bridge.obj", "PathBridge");
        CreatePrefab("Assets/Models/04_Decoration/21_Garden_Gate.obj", "GardenGate");
        CreatePrefab("Assets/Models/04_Decoration/09_Pastel_Fence_Segment.obj", "PastelFenceSegment");
        CreatePrefab("Assets/Models/04_Decoration/10_Garden_Signpost.obj", "GardenSignpost");
        CreatePrefab("Assets/Models/04_Decoration/23_Garden_Bench.obj", "GardenBench");
        CreatePrefab("Assets/Models/ExtraPastelGardenPack/13_Blossom_Round_Tree.obj", "BlossomRoundTree");
        CreatePrefab("Assets/Models/ExtraPastelGardenPack/14_Tall_Pine_Tree.obj", "TallPineTree");
        CreatePrefab("Assets/Models/ExtraPastelGardenPack/15_Tiny_Orchard_Tree.obj", "TinyOrchardTree");
        CreatePrefab("Assets/Models/ExtraPastelGardenPack/16_Flower_Cluster_Pink.obj", "PinkFlowerCluster");
        CreatePrefab("Assets/Models/ExtraPastelGardenPack/17_Flower_Cluster_Mixed.obj", "MixedFlowerCluster");
        CreatePrefab("Assets/Models/ExtraPastelGardenPack/18_White_Daisy_Cluster.obj", "WhiteDaisyCluster");
        CreatePrefab("Assets/Models/ExtraPastelGardenPack/19_Pastel_Mushroom_Patch.obj", "PastelMushroomPatch");
        CreatePrefab("Assets/Models/ExtraPastelGardenPack/21_Garden_Lantern.obj", "GardenLantern");
        CreatePrefab("Assets/Models/ExtraPastelGardenPack/24_Birdhouse.obj", "GardenBirdhouse");
        CreatePrefab("Assets/Models/ExtraPastelGardenPack/25_Flower_Garden_Arch.obj", "FlowerGardenArch");
        CreatePrefab("Assets/Models/ExtraPastelGardenPack/27_Lily_Pad.obj", "LilyPad");
        CreatePrefab("Assets/Models/ExtraPastelGardenPack/28_Pastel_Pond_Tile.obj", "PastelPondTile");
        CreatePrefab("Assets/Models/ExtraPastelGardenPack/29_Grass_Cliff_Edge.obj", "GrassCliffEdge");
        CreatePrefab("Assets/Models/ExtraPastelGardenPack/31_Flower_Grass_Patch.obj", "FlowerGrassPatch");
        CreatePrefab("Assets/Models/ExtraPastelGardenPack/32_Stepping_Stone_Cluster.obj", "SteppingStoneCluster");
        CreatePrefab("Assets/Models/07_Magic_Tree/19_The_Magic_Tree.obj", "CandyGardenMagicTree");
        CreateCharacterPrefab();
    }

    private static void CreateCharacterPrefab()
    {
        const string modelPath = "Assets/Models/charpipi.fbx";
        const string prefabPath = OutputFolder + "/PipiCharacter.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null)
        {
            return;
        }

        var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
        if (model == null)
        {
            Debug.LogError("Level 2 character prefab generation could not load " + modelPath + ".");
            return;
        }

        var wrapper = new GameObject("PipiCharacter");
        var modelInstance = PrefabUtility.InstantiatePrefab(model) as GameObject;
        if (modelInstance == null)
        {
            Object.DestroyImmediate(wrapper);
            Debug.LogError("Level 2 character prefab generation could not instantiate " + modelPath + ".");
            return;
        }

        modelInstance.name = Path.GetFileNameWithoutExtension(modelPath);
        modelInstance.transform.SetParent(wrapper.transform, false);

        var renderers = modelInstance.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            Object.DestroyImmediate(wrapper);
            Debug.LogError("Level 2 character model has no renderers: " + modelPath + ".");
            return;
        }

        var bounds = renderers[0].bounds;
        for (var i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }

        modelInstance.transform.localPosition = new Vector3(-bounds.center.x, -bounds.min.y, -bounds.center.z);
        PrefabUtility.SaveAsPrefabAsset(wrapper, prefabPath);
        Object.DestroyImmediate(wrapper);
    }

    private static void CreatePrefab(string modelPath, string prefabName)
    {
        var prefabPath = OutputFolder + "/" + prefabName + ".prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null)
        {
            return;
        }

        var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
        if (model == null)
        {
            Debug.LogError("Level 2 model prefab generation could not load " + modelPath + ".");
            return;
        }

        var wrapper = new GameObject(prefabName);
        var modelInstance = PrefabUtility.InstantiatePrefab(model) as GameObject;
        if (modelInstance == null)
        {
            Object.DestroyImmediate(wrapper);
            Debug.LogError("Level 2 model prefab generation could not instantiate " + modelPath + ".");
            return;
        }

        modelInstance.name = Path.GetFileNameWithoutExtension(modelPath);
        modelInstance.transform.SetParent(wrapper.transform, false);
        modelInstance.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);

        var renderers = modelInstance.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            Object.DestroyImmediate(wrapper);
            Debug.LogError("Level 2 model prefab has no renderers: " + modelPath + ".");
            return;
        }

        var bounds = renderers[0].bounds;
        for (var i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }

        modelInstance.transform.localPosition = Vector3.down * bounds.min.y;
        PrefabUtility.SaveAsPrefabAsset(wrapper, prefabPath);
        Object.DestroyImmediate(wrapper);
    }
}

internal sealed class Level2ModelPrefabBuildPreprocessor : IPreprocessBuildWithReport
{
    public int callbackOrder => 0;

    public void OnPreprocessBuild(BuildReport report)
    {
        Level2ModelPrefabGenerator.GenerateBeforeBuild();
    }
}
