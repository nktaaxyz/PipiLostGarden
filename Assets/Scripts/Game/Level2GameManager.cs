using PipiLostGarden;
using PipiLostGarden.UI;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditor;
#endif

public sealed class Level2GameManager : MonoBehaviour
{
    private const float LevelWidth = 72f;
    private const float LevelDepth = 86f;
    private const float RiverZ = 0f;
    private const float RiverHalfWidth = 2.4f;
    private const float BridgeHalfWidth = 1.6f;
    private const float BridgeHalfLength = 3.6f;
    private const float StartZ = -36.5f;
    private const float GoalZ = 27f;
    private const float DefaultCameraPitch = 38f;
    private const float DefaultCameraDistance = 11f;

    private readonly List<Material> _runtimeMaterials = new List<Material>();
    private readonly List<Mesh> _runtimeMeshes = new List<Mesh>();

    private Level2UIController _ui;
    private Transform _player;
    private Transform _characterModel;
    private CharacterController _characterController;
    private Camera _camera;
    private Transform _levelRoot;
    private Rigidbody _blockBody;
    private Level2PlayerPusher _playerPusher;
    private Level2PressurePlate _pressurePlate;
    private LevelSoundEffects _sounds;
    private GameObject _bridge;
    private readonly List<Transform> _ponds = new List<Transform>();
    private float _groundHeight;
    private float _spawnHeight;
    private float _verticalVelocity;
    private float _cameraYaw;
    private float _lookSpeed = 1f;
    private float _cameraPitch = DefaultCameraPitch;
    private float _cameraDistance = DefaultCameraDistance;
    private Vector3 _cameraTarget;
    private Vector3 _modelBaseScale;
    private Vector3 _modelBasePosition;
    private Vector3 _switchPosition;
    private bool _smallMode;
    private bool _pushMode;
    private bool _bridgeUnlocked;
    private bool _levelCompleted;

    private GameObject _pipiPrefab;
    private GameObject _flowerPrefab;
    private GameObject _rockPrefab;
    private GameObject _grassPrefab;
    private GameObject _shrubPrefab;
    private GameObject _treePrefab;
    private GameObject _mushroomPrefab;
    private GameObject _lampPrefab;
    private GameObject _riverPrefab;
    private GameObject _switchPrefab;
    private GameObject _blockPrefab;
    private GameObject _bridgePrefab;
    private GameObject _gatePrefab;
    private GameObject _pathPrefab;
    private GameObject _candyCanePrefab;
    private GameObject _lollipopPrefab;
    private GameObject _fencePrefab;
    private GameObject _signpostPrefab;
    private GameObject _benchPrefab;
    private GameObject _blossomTreePrefab;
    private GameObject _pineTreePrefab;
    private GameObject _orchardTreePrefab;
    private GameObject _pinkFlowerPrefab;
    private GameObject _mixedFlowerPrefab;
    private GameObject _daisyPrefab;
    private GameObject _mushroomPatchPrefab;
    private GameObject _gardenLanternPrefab;
    private GameObject _birdhousePrefab;
    private GameObject _flowerArchPrefab;
    private GameObject _lilyPadPrefab;
    private GameObject _pondTilePrefab;
    private GameObject _cliffEdgePrefab;
    private GameObject _flowerGrassPatchPrefab;
    private GameObject _steppingStonePrefab;
    private GameObject _magicTreePrefab;
    private Material _grassMaterial;
    private Material _soilMaterial;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void RegisterForLevelLoads()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (Level2SceneBootstrap.IsTargetScene(scene) && GameObject.Find("Level2GameManager") == null)
        {
            new GameObject("Level2GameManager").AddComponent<Level2GameManager>();
        }
    }

    private void Start()
    {
        _groundHeight = FindGroundHeight();
        CreateMaterials();
        if (!LoadGardenModels())
        {
            enabled = false;
            return;
        }

        EnsurePlatform();
        _levelRoot = new GameObject("Level2CandyRiver").transform;
        _levelRoot.SetParent(transform, false);
        CreatePlayer();
        SpawnGardenPath();
        SpawnGardenDecorations();
        CreateCandyRiverPuzzle();
        _sounds = gameObject.AddComponent<LevelSoundEffects>();

        _ui = FindAnyObjectByType<Level2UIController>();
        if (_ui == null)
        {
            Debug.LogError("Level2GameManager could not find the Level 2 UI.");
            enabled = false;
            return;
        }

        _ui.LevelStarted += ResetRun;
        _ui.Hud.OnCameraResetPressed += ResetCamera;
        _ui.Hud.OnJumpPressed += Jump;
        _ui.Hud.OnTransformRequested += ApplySize;
        _ui.Hud.OnInteractPressed += HandleInteractions;
        _ui.Hud.OnSettingsChanged += ApplySettings;
        _sounds.SetVolume(PlayerPrefs.GetFloat("Pipi_SfxVolume", 0.9f));
        _lookSpeed = Mathf.Lerp(0.4f, 1.6f, PlayerPrefs.GetFloat("Pipi_CamSensitivity", 0.5f));
        ResetRun();
        _camera = Camera.main;
        if (_camera == null)
        {
            _camera = FindAnyObjectByType<Camera>();
        }

        if (_camera == null)
        {
            Debug.LogError("Level2GameManager could not find a scene camera.");
        }
        else
        {
            _camera.orthographic = false;
            _camera.fieldOfView = 50f;
            _camera.nearClipPlane = 0.1f;
            _camera.farClipPlane = Mathf.Max(_camera.farClipPlane, 250f);
            _camera.cullingMask = (_camera.cullingMask | 1) & ~UI3DModelPreview.StageCullingMask;
            if (FindAnyObjectByType<AudioListener>() == null)
            {
                _camera.gameObject.AddComponent<AudioListener>();
            }

            PositionCamera(true);
        }
    }

    private void OnDestroy()
    {
        if (_ui != null)
        {
            _ui.LevelStarted -= ResetRun;
            _ui.Hud.OnCameraResetPressed -= ResetCamera;
            _ui.Hud.OnJumpPressed -= Jump;
            _ui.Hud.OnTransformRequested -= ApplySize;
            _ui.Hud.OnInteractPressed -= HandleInteractions;
            _ui.Hud.OnSettingsChanged -= ApplySettings;
        }

        Time.timeScale = 1f;
        foreach (var material in _runtimeMaterials)
        {
            if (material != null)
            {
                Destroy(material);
            }
        }

        foreach (var mesh in _runtimeMeshes)
        {
            if (mesh != null)
            {
                Destroy(mesh);
            }
        }
    }

    private void Update()
    {
        if (_ui == null || !_ui.IsPlaying || _characterController == null || _levelCompleted)
        {
            return;
        }

        ReadCameraInput();
        MovePlayer();
        bool submerged = TouchingWater();
        if (_player.position.y < _groundHeight - 5f || submerged)
        {
            if (submerged) _sounds.PlaySplash();
            else _sounds.PlayFall();
            _ui.ShowGameOver();
            return;
        }
        UpdatePuzzleStatus();
        if (_bridgeUnlocked && !_levelCompleted &&
                 Vector3.Distance(_player.position, new Vector3(0f, _spawnHeight, GoalZ)) < 2.2f)
        {
            _levelCompleted = true;
            _sounds.PlayComplete();
            _ui.CompleteLevel();
        }
    }

    private void LateUpdate()
    {
        if (_camera == null || _player == null)
        {
            return;
        }

        PositionCamera(false);
    }

    private void ReadCameraInput()
    {
        var keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.rKey.wasPressedThisFrame)
            {
                ResetCamera();
                return;
            }

            var turn = (keyboard.cKey.isPressed ? 1f : 0f) - (keyboard.qKey.isPressed ? 1f : 0f);
            _cameraYaw += turn * 100f * Time.deltaTime;
        }

        var mouse = Mouse.current;
        if (mouse != null)
        {
            if (mouse.rightButton.isPressed)
            {
                var delta = mouse.delta.ReadValue();
                _cameraYaw += delta.x * 0.18f * _lookSpeed;
                _cameraPitch = Mathf.Clamp(_cameraPitch - delta.y * 0.12f * _lookSpeed, 28f, 65f);
            }

            var scroll = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f)
            {
                _cameraDistance = Mathf.Clamp(_cameraDistance - Mathf.Sign(scroll) * 0.8f, 8f, 17f);
            }
        }

        _cameraYaw = Mathf.Repeat(_cameraYaw, 360f);
    }

    private void ResetCamera()
    {
        _cameraYaw = 0f;
        _cameraPitch = DefaultCameraPitch;
        _cameraDistance = DefaultCameraDistance;
        if (_camera != null)
        {
            PositionCamera(true);
        }
    }

    private void PositionCamera(bool snap)
    {
        var target = _player.position + Vector3.up * (_smallMode ? 0.8f : 1.15f);
        var blend = snap ? 1f : 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime);
        _cameraTarget = Vector3.Lerp(_cameraTarget, target, blend);
        var orbit = Quaternion.Euler(_cameraPitch, _cameraYaw, 0f);
        _camera.transform.SetPositionAndRotation(
            _cameraTarget + orbit * Vector3.back * _cameraDistance, orbit);
    }

    private float FindGroundHeight()
    {
        var terrain = GameObject.Find("Cube");
        var terrainCollider = terrain == null ? null : terrain.GetComponent<Collider>();
        return terrainCollider == null ? 0f : terrainCollider.bounds.max.y;
    }

    private void CreateMaterials()
    {
        _grassMaterial = CreateMaterial("Pastel Grass Runtime", new Color(0.56f, 0.79f, 0.48f));
        _soilMaterial = CreateMaterial("Light Soil Runtime", new Color(0.72f, 0.52f, 0.34f));
    }

    private bool LoadGardenModels()
    {
        _pipiPrefab = LoadGardenModel("PipiCharacter");
        _flowerPrefab = LoadGardenModel("FlowerClump");
        _rockPrefab = LoadGardenModel("RockCluster");
        _grassPrefab = LoadGardenModel("GrassTuft");
        _shrubPrefab = LoadGardenModel("FloweringShrub");
        _treePrefab = LoadGardenModel("PastelGardenTree");
        _mushroomPrefab = LoadGardenModel("FantasyMushroom");
        _lampPrefab = LoadGardenModel("FairyGardenLamp");
        _riverPrefab = LoadGardenModel("CandyRiverSection");
        _switchPrefab = LoadGardenModel("PawSwitch");
        _blockPrefab = LoadGardenModel("PushablePuzzleBlock");
        _bridgePrefab = LoadGardenModel("PathBridge");
        _gatePrefab = LoadGardenModel("GardenGate");
        _pathPrefab = LoadGardenModel("PathStraight");
        _candyCanePrefab = LoadGardenModel("CandyCaneProp");
        _lollipopPrefab = LoadGardenModel("LollipopProp");
        _fencePrefab = LoadGardenModel("PastelFenceSegment");
        _signpostPrefab = LoadGardenModel("GardenSignpost");
        _benchPrefab = LoadGardenModel("GardenBench");
        _blossomTreePrefab = LoadGardenModel("BlossomRoundTree", true);
        _pineTreePrefab = LoadGardenModel("TallPineTree", true);
        _orchardTreePrefab = LoadGardenModel("TinyOrchardTree", true);
        _pinkFlowerPrefab = LoadGardenModel("PinkFlowerCluster", true);
        _mixedFlowerPrefab = LoadGardenModel("MixedFlowerCluster", true);
        _daisyPrefab = LoadGardenModel("WhiteDaisyCluster", true);
        _mushroomPatchPrefab = LoadGardenModel("PastelMushroomPatch", true);
        _gardenLanternPrefab = LoadGardenModel("GardenLantern", true);
        _birdhousePrefab = LoadGardenModel("GardenBirdhouse", true);
        _flowerArchPrefab = LoadGardenModel("FlowerGardenArch", true);
        _lilyPadPrefab = LoadGardenModel("LilyPad", true);
        _pondTilePrefab = LoadGardenModel("PastelPondTile", true);
        _cliffEdgePrefab = LoadGardenModel("GrassCliffEdge", true);
        _flowerGrassPatchPrefab = LoadGardenModel("FlowerGrassPatch", true);
        _steppingStonePrefab = LoadGardenModel("SteppingStoneCluster", true);
        _magicTreePrefab = LoadGardenModel("CandyGardenMagicTree", true);
        return _pipiPrefab != null
            && _flowerPrefab != null
            && _rockPrefab != null
            && _grassPrefab != null
            && _shrubPrefab != null
            && _treePrefab != null
            && _mushroomPrefab != null
            && _lampPrefab != null
            && _riverPrefab != null
            && _switchPrefab != null
            && _blockPrefab != null
            && _bridgePrefab != null
            && _gatePrefab != null
            && _pathPrefab != null
            && _candyCanePrefab != null
            && _lollipopPrefab != null
            && _fencePrefab != null
            && _signpostPrefab != null
            && _benchPrefab != null;
    }

    private GameObject LoadGardenModel(string modelName, bool optional = false)
    {
        var prefab = Resources.Load<GameObject>("Level2Models/" + modelName);
#if UNITY_EDITOR
        if (prefab == null && modelName == "PipiCharacter")
        {
            prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/charpipi.fbx");
        }
#endif
        if (prefab == null)
        {
            var message = "Level2GameManager could not load the generated garden model prefab: " + modelName + ".";
            if (optional)
            {
                Debug.LogWarning(message);
            }
            else
            {
                Debug.LogError(message);
            }
        }

        return prefab;
    }

    private Material CreateMaterial(string materialName, Color color)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }

        if (shader == null)
        {
            Debug.LogError("No compatible Unity material shader was found.");
            return null;
        }

        var material = new Material(shader) { name = materialName };
        if (material.HasProperty("_BaseColor"))
        {
            material.SetColor("_BaseColor", color);
        }
        else
        {
            material.color = color;
        }

        if (material.HasProperty("_Smoothness"))
        {
            material.SetFloat("_Smoothness", 0.2f);
        }

        _runtimeMaterials.Add(material);
        return material;
    }

    private void EnsurePlatform()
    {
        var platform = GameObject.Find("PastelGardenPlatform");
        if (platform == null)
        {
            platform = CreateRuntimePlatform();
        }
        else
        {
            platform.transform.position = new Vector3(0f, _groundHeight, 0f);
            platform.transform.localScale = new Vector3(LevelWidth / 7f, 1f, LevelDepth / 5.4f);
        }

        var box = platform.GetComponent<BoxCollider>();
        var top = box == null
            ? platform.transform.position.y + 0.48f
            : platform.transform.position.y + box.center.y + box.size.y * 0.5f;
        _spawnHeight = top + 0.03f;
    }

    private GameObject CreateRuntimePlatform()
    {
        var root = new GameObject("PastelGardenPlatform");
        root.transform.position = new Vector3(0f, _groundHeight, 0f);

        var soilMesh = CreateRoundedPrismMesh(new Vector3(LevelWidth, 0.34f, LevelDepth), 4.8f, 3);
        var grassMesh = CreateRoundedPrismMesh(new Vector3(LevelWidth - 0.12f, 0.14f, LevelDepth - 0.12f), 4.68f, 3);
        _runtimeMeshes.Add(soilMesh);
        _runtimeMeshes.Add(grassMesh);

        CreateMeshPart(root.transform, "LightBrown_Soil", soilMesh, _soilMaterial, 0.17f);
        CreateMeshPart(root.transform, "PastelGreen_Grass", grassMesh, _grassMaterial, 0.41f);

        var collider = root.AddComponent<BoxCollider>();
        collider.center = new Vector3(0f, 0.24f, 0f);
        collider.size = new Vector3(LevelWidth, 0.48f, LevelDepth);
        return root;
    }

    private static Mesh CreateRoundedPrismMesh(Vector3 size, float radius, int segments)
    {
        var outline = new List<Vector3>();
        var halfX = size.x * 0.5f;
        var halfZ = size.z * 0.5f;
        var centers = new[]
        {
            new Vector2(halfX - radius, -halfZ + radius),
            new Vector2(halfX - radius, halfZ - radius),
            new Vector2(-halfX + radius, halfZ - radius),
            new Vector2(-halfX + radius, -halfZ + radius)
        };
        var starts = new[] { -90f, 0f, 90f, 180f };
        for (var corner = 0; corner < 4; corner++)
        {
            for (var step = 0; step <= segments; step++)
            {
                var angle = (starts[corner] + 90f * step / segments) * Mathf.Deg2Rad;
                outline.Add(new Vector3(
                    centers[corner].x + radius * Mathf.Cos(angle),
                    0f,
                    centers[corner].y + radius * Mathf.Sin(angle)));
            }
        }

        var vertices = new List<Vector3>();
        var normals = new List<Vector3>();
        var triangles = new List<int>();
        var halfY = size.y * 0.5f;
        var topCenter = vertices.Count;
        vertices.Add(new Vector3(0f, halfY, 0f));
        normals.Add(Vector3.up);
        var topStart = vertices.Count;
        foreach (var point in outline)
        {
            vertices.Add(new Vector3(point.x, halfY, point.z));
            normals.Add(Vector3.up);
        }

        for (var i = 0; i < outline.Count; i++)
        {
            var next = (i + 1) % outline.Count;
            triangles.Add(topCenter);
            triangles.Add(topStart + next);
            triangles.Add(topStart + i);
        }

        var bottomCenter = vertices.Count;
        vertices.Add(new Vector3(0f, -halfY, 0f));
        normals.Add(Vector3.down);
        var bottomStart = vertices.Count;
        foreach (var point in outline)
        {
            vertices.Add(new Vector3(point.x, -halfY, point.z));
            normals.Add(Vector3.down);
        }

        for (var i = 0; i < outline.Count; i++)
        {
            var next = (i + 1) % outline.Count;
            triangles.Add(bottomCenter);
            triangles.Add(bottomStart + i);
            triangles.Add(bottomStart + next);
        }

        for (var i = 0; i < outline.Count; i++)
        {
            var next = (i + 1) % outline.Count;
            var a = outline[i];
            var b = outline[next];
            var sideNormal = new Vector3(b.z - a.z, 0f, a.x - b.x).normalized;
            var start = vertices.Count;
            vertices.Add(new Vector3(a.x, -halfY, a.z));
            vertices.Add(new Vector3(a.x, halfY, a.z));
            vertices.Add(new Vector3(b.x, halfY, b.z));
            vertices.Add(new Vector3(b.x, -halfY, b.z));
            normals.Add(sideNormal);
            normals.Add(sideNormal);
            normals.Add(sideNormal);
            normals.Add(sideNormal);
            triangles.Add(start);
            triangles.Add(start + 1);
            triangles.Add(start + 2);
            triangles.Add(start);
            triangles.Add(start + 2);
            triangles.Add(start + 3);
        }

        var mesh = new Mesh { name = "PastelGardenPlatform_RuntimeMesh" };
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    private static void CreateMeshPart(Transform parent, string partName, Mesh mesh, Material material, float localY)
    {
        var part = new GameObject(partName);
        part.transform.SetParent(parent, false);
        part.transform.localPosition = new Vector3(0f, localY, 0f);
        part.AddComponent<MeshFilter>().sharedMesh = mesh;
        part.AddComponent<MeshRenderer>().sharedMaterial = material;
    }

    private void CreatePlayer()
    {
        var sceneModel = FindSceneCharacterModel();
        var playerObject = new GameObject("PipiPlayer");
        _player = playerObject.transform;
        _player.SetParent(_levelRoot, true);
        _player.position = new Vector3(0f, _spawnHeight, StartZ);

        var characterModel = Instantiate(_pipiPrefab, _player.position, Quaternion.identity, _player);
        characterModel.name = "PipiModel";
        characterModel.SetActive(true);
        var renderers = characterModel.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            Debug.LogError("Level2GameManager loaded the Pipi model prefab without any renderers.");
            enabled = false;
            return;
        }

        foreach (var renderer in renderers)
        {
            renderer.gameObject.SetActive(true);
            renderer.enabled = true;
            renderer.forceRenderingOff = false;
        }

        var bounds = GetRendererBounds(renderers);
        if (bounds.size.y <= 0.001f)
        {
            Debug.LogError("Level2GameManager loaded the Pipi model prefab with invalid bounds.");
            enabled = false;
            return;
        }

        characterModel.transform.localScale *= Level1PipiSpawn.DefaultHeight / bounds.size.y;
        bounds = GetRendererBounds(renderers);
        characterModel.transform.position += new Vector3(
            _player.position.x - bounds.center.x,
            _spawnHeight - bounds.min.y,
            _player.position.z - bounds.center.z);
        _characterModel = characterModel.transform;
        _modelBaseScale = _characterModel.localScale;
        _modelBasePosition = _characterModel.localPosition;

        _characterController = playerObject.AddComponent<CharacterController>();
        _characterController.slopeLimit = 50f;
        ApplySize(PipiSizeMode.Big);
        _playerPusher = playerObject.AddComponent<Level2PlayerPusher>();

        if (sceneModel != null && sceneModel != characterModel)
        {
            sceneModel.SetActive(false);
        }
    }

    private GameObject FindSceneCharacterModel()
    {
        var scene = SceneManager.GetActiveScene();
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var candidate in root.GetComponentsInChildren<Transform>(false))
            {
                if (candidate.name == "charpipi")
                {
                    return candidate.gameObject;
                }
            }
        }

        return null;
    }

    private static Bounds GetRendererBounds(Renderer[] renderers)
    {
        var bounds = renderers[0].bounds;
        for (var i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }

        return bounds;
    }

    private void SpawnGardenPath()
    {
        for (var section = -5; section <= 5; section++)
        {
            if (section == 0)
            {
                continue;
            }

            var path = SpawnModel(
                _pathPrefab,
                "GardenPath_" + (section + 6).ToString("00"),
                new Vector3(0f, _spawnHeight - 0.02f, section * 6f),
                Quaternion.identity,
                new Vector3(3.2f, 1f, 3f));
            var pathBounds = GetRendererBounds(path.GetComponentsInChildren<Renderer>());
            path.transform.position += Vector3.up * (_spawnHeight - 0.015f - pathBounds.max.y);
        }
    }

    private void SpawnGardenDecorations()
    {
        for (var side = -1; side <= 1; side += 2)
        {
            foreach (var z in new[] { -30f, -12f, 12f, 30f })
            {
                SpawnDecoration(_treePrefab, "PastelGardenTree", new Vector2(side * 17f, z), 2.4f, side * 18f);
            }

            foreach (var z in new[] { -24f, -14f, 14f, 24f })
            {
                SpawnDecoration(_shrubPrefab, "FloweringShrub", new Vector2(side * 10f, z), 2.8f, side * 25f);
                SpawnDecoration(_lampPrefab, "FairyGardenLamp", new Vector2(side * 7.2f, z), 1.8f, 0f);
            }

            foreach (var z in new[] { -27f, -21f, -15f, -9f, 9f, 15f, 21f, 27f })
            {
                SpawnDecoration(_flowerPrefab, "CandyGardenFlowers", new Vector2(side * 5.2f, z), 2.6f, z * 9f);
                SpawnDecoration(_grassPrefab, "GardenGrassTuft", new Vector2(side * 8.6f, z + 2f), 3f, z * 13f);
            }

            foreach (var z in new[] { -27f, -18f, -9f, 9f, 18f, 27f })
            {
                SpawnModel(
                    _fencePrefab,
                    "PastelFence",
                    new Vector3(side * 4.5f, _spawnHeight - 0.02f, z),
                    Quaternion.Euler(0f, 90f, 0f),
                    new Vector3(1f, 1.5f, 1f));
            }

            foreach (var z in new[] { -19f, -10f, 10f, 19f })
            {
                SpawnDecoration(_lollipopPrefab, "CandyLollipop", new Vector2(side * 13f, z), 2.2f, side * 12f);
                SpawnDecoration(_mushroomPrefab, "FantasyMushroom", new Vector2(side * 23f, z), 2.5f, z * 11f);
            }
        }

        SpawnOptionalDecoration(_flowerArchPrefab, "CandyGardenEntranceArch", new Vector2(0f, -34.1f), Level1GardenDecor.ArchScale, 0f);
        SpawnOptionalDecoration(_flowerArchPrefab, "CandyGardenExitArch", new Vector2(0f, 34f), Level1GardenDecor.ArchScale, 180f);
        SpawnOptionalDecoration(_magicTreePrefab, "CandyGardenLandmarkTree", new Vector2(0f, 40f), 1.7f, 0f);

        for (var side = -1; side <= 1; side += 2)
        {
            foreach (var z in new[] { -30f, -18f, -6f, 6f, 18f, 30f })
            {
                SpawnOptionalDecoration(_blossomTreePrefab, "BlossomTree", new Vector2(side * 22f, z), 2.1f, z * side * 5f);
            }

            foreach (var z in new[] { -24f, -8f, 8f, 24f })
            {
                SpawnOptionalDecoration(_pineTreePrefab, "PastelPineTree", new Vector2(side * 27f, z), 1.65f, side * 20f);
                SpawnOptionalDecoration(_orchardTreePrefab, "TinyOrchardTree", new Vector2(side * 14f, z + 4f), 1.8f, z * 7f);
                SpawnOptionalDecoration(_birdhousePrefab, "GardenBirdhouse", new Vector2(side * 19f, z - 3f), 1.45f, side * 12f);
            }

            foreach (var z in new[] { -30f, -22f, -14f, -6f, 6f, 14f, 22f, 30f })
            {
                SpawnOptionalDecoration(_flowerGrassPatchPrefab, "FlowerGrassPatch", new Vector2(side * 8.5f, z), 1.8f, z * side * 9f);
            }

            foreach (var z in new[] { -26f, -16f, 16f, 26f })
            {
                SpawnOptionalDecoration(_pinkFlowerPrefab, "PinkFlowerCluster", new Vector2(side * 6.8f, z), 2.2f, z * 11f);
                SpawnOptionalDecoration(_mixedFlowerPrefab, "MixedFlowerCluster", new Vector2(side * 13f, z - 3f), 1.9f, z * 19f);
                SpawnOptionalDecoration(_daisyPrefab, "DaisyCluster", new Vector2(side * 11f, z + 3f), 1.8f, z * 17f);
                SpawnOptionalDecoration(_mushroomPatchPrefab, "PastelMushroomPatch", new Vector2(side * 17f, z - 2f), 2f, z * 13f);
            }

            foreach (var z in new[] { -3f, 3f })
            {
                var pond = SpawnOptionalModel(
                    _pondTilePrefab,
                    "CandyRiverSidePond",
                    new Vector3(side * 16f, _spawnHeight - 0.015f, z),
                    Quaternion.Euler(0f, side * 15f, 0f),
                    Vector3.one * 2.2f);
                if (pond != null) _ponds.Add(pond.transform);
            }

            SpawnOptionalDecoration(_lilyPadPrefab, "PondLilyPad", new Vector2(side * 15f, -1.5f), 1.7f, side * 35f);
            SpawnOptionalDecoration(_lilyPadPrefab, "PondLilyPad", new Vector2(side * 17f, 2f), 1.35f, side * 70f);
            SpawnOptionalDecoration(_steppingStonePrefab, "RiverbankSteppingStones", new Vector2(side * 10f, 0f), 1.8f, side * 12f);
        }

        foreach (var z in new[] { -39f, -31f, -23f, -15f, -7f, 7f, 15f, 23f, 31f, 39f })
        {
            foreach (var side in new[] { -1f, 1f })
            {
                SpawnOptionalModel(
                    _cliffEdgePrefab,
                    "PastelIslandCliff",
                    new Vector3(side * 34f, _spawnHeight - 0.02f, z),
                    Quaternion.identity,
                    new Vector3(2.2f, 1.8f, 2.2f));
            }
        }

        foreach (var x in new[] { -27f, -18f, -9f, 0f, 9f, 18f, 27f })
        {
            foreach (var z in new[] { -41f, 41f })
            {
                SpawnOptionalModel(
                    _cliffEdgePrefab,
                    "PastelIslandCliff",
                    new Vector3(x, _spawnHeight - 0.02f, z),
                    Quaternion.identity,
                    new Vector3(2.2f, 1.8f, 2.2f));
            }
        }

        SpawnGardenLantern(new Vector2(-7f, -22f), new Color(1f, 0.73f, 0.69f));
        SpawnGardenLantern(new Vector2(7f, -22f), new Color(1f, 0.86f, 0.58f));
        SpawnGardenLantern(new Vector2(-7f, -10f), new Color(0.73f, 0.9f, 1f));
        SpawnGardenLantern(new Vector2(7f, 10f), new Color(1f, 0.73f, 0.83f));
        SpawnGardenLantern(new Vector2(-7f, 22f), new Color(1f, 0.86f, 0.58f));
        SpawnGardenLantern(new Vector2(7f, 22f), new Color(0.73f, 0.9f, 1f));

        SpawnDecoration(_signpostPrefab, "CandyGardenSignpost", new Vector2(6f, -31f), 2f, 0f);
        SpawnDecoration(_benchPrefab, "GardenBench", new Vector2(-12f, -4f), 2f, 0f);
        SpawnDecoration(_benchPrefab, "GardenBench", new Vector2(12f, 4f), 2f, 180f);
        SpawnDecoration(_candyCanePrefab, "CandyCane", new Vector2(-9f, -4f), 2f, 0f);
        SpawnDecoration(_candyCanePrefab, "CandyCane", new Vector2(9f, 4f), 2f, 180f);
        SpawnDecoration(_rockPrefab, "CandyRiverRock", new Vector2(-8f, 4f), 2.2f, 50f);
        SpawnDecoration(_rockPrefab, "CandyRiverRock", new Vector2(8f, -4f), 2.2f, 220f);
    }

    private GameObject SpawnGardenLantern(Vector2 location, Color glowColor)
    {
        if (_gardenLanternPrefab == null)
        {
            return null;
        }

        var lantern = SpawnDecoration(_gardenLanternPrefab, "GlowingGardenLantern", location, 1.65f, 0f);
        var glow = new GameObject("LanternGlow");
        glow.transform.SetParent(lantern.transform, false);
        glow.transform.localPosition = Vector3.up * 1.35f;
        var light = glow.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = glowColor;
        light.intensity = 0.75f;
        light.range = 5f;
        light.shadows = LightShadows.None;
        return lantern;
    }

    private GameObject SpawnOptionalDecoration(GameObject prefab, string objectName, Vector2 location, float scale, float yaw)
    {
        return prefab == null ? null : SpawnDecoration(prefab, objectName, location, scale, yaw);
    }

    private GameObject SpawnOptionalModel(GameObject prefab, string objectName, Vector3 position, Quaternion rotation, Vector3 scale)
    {
        return prefab == null ? null : SpawnModel(prefab, objectName, position, rotation, scale);
    }

    private GameObject SpawnDecoration(GameObject prefab, string objectName, Vector2 location, float scale, float yaw)
    {
        var position = new Vector3(location.x, _spawnHeight - 0.03f, location.y);
        var decoration = Instantiate(prefab, position, Quaternion.Euler(0f, yaw, 0f), _levelRoot);
        decoration.name = objectName;
        decoration.transform.localScale = Vector3.one * scale;
        return decoration;
    }

    private bool TouchingWater()
    {
        var feet = _player.position;
        if (feet.y > _spawnHeight + 0.17f) return false;

        var z = Mathf.Abs(feet.z - RiverZ);
        if (_bridgeUnlocked && Mathf.Abs(feet.x) <= BridgeHalfWidth && z <= BridgeHalfLength)
            return false;

        if (feet.y <= _spawnHeight + 0.08f && z <= RiverHalfWidth && Mathf.Abs(feet.x) <= LevelWidth * 0.5f)
            return true;

        foreach (var pond in _ponds)
        {
            var local = pond.InverseTransformPoint(feet);
            if (local.y <= 0.08f && Mathf.Abs(local.x) <= 1f && Mathf.Abs(local.z) <= 1f) return true;
        }
        return false;
    }

    private void CreateCandyRiverPuzzle()
    {
        // The river model is four units long with water extending 0.725 units on each side.
        const int sections = 12;
        const float length = LevelWidth / sections;
        for (var i = 0; i < sections; i++)
        {
            float x = (i + 0.5f) * length - LevelWidth * 0.5f;
            SpawnModel(_riverPrefab, "CandyRiverSection_" + i, new Vector3(x, _spawnHeight - 0.02f, RiverZ),
                Quaternion.Euler(0f, 90f, 0f), new Vector3(RiverHalfWidth / 0.725f, 0.34f, length / 4f));
        }

        _bridge = SpawnModel(_bridgePrefab, "CandyRiverBridge", new Vector3(0f, _spawnHeight - 0.05f, RiverZ),
            Quaternion.identity, new Vector3(BridgeHalfWidth / 0.86f, 0.5f, BridgeHalfLength));
        var bridgeCollider = _bridge.AddComponent<BoxCollider>();
        bridgeCollider.center = new Vector3(0f, 0.21f, 0f);
        bridgeCollider.size = new Vector3(1.72f, 0.42f, 2f);
        _bridge.SetActive(false);

        _switchPosition = new Vector3(0f, _spawnHeight - 0.02f, -4.8f);
        var pawSwitch = SpawnModel(_switchPrefab, "PawSwitch", _switchPosition, Quaternion.identity, Vector3.one * 1.25f);
        var switchCollider = pawSwitch.AddComponent<BoxCollider>();
        switchCollider.center = new Vector3(0f, 0.3f, 0f);
        switchCollider.size = new Vector3(0.9f, 0.45f, 0.9f);
        switchCollider.isTrigger = true;

        var switchMarker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        switchMarker.name = "PawSwitchMarker";
        switchMarker.transform.SetParent(_levelRoot, false);
        switchMarker.transform.position = _switchPosition + Vector3.up * 0.02f;
        switchMarker.transform.localScale = new Vector3(2f, 0.06f, 2f);
        Destroy(switchMarker.GetComponent<Collider>());
        var markerMaterial = CreateMaterial("Paw Switch Marker", new Color(0.957f, 0.620f, 0.718f));
        if (markerMaterial.HasProperty("_EmissionColor"))
        {
            markerMaterial.SetColor("_EmissionColor", new Color(0.957f, 0.620f, 0.718f) * 0.15f);
            markerMaterial.EnableKeyword("_EMISSION");
        }
        switchMarker.GetComponent<Renderer>().sharedMaterial = markerMaterial;

        var triggerObject = new GameObject("PawSwitchPressureArea");
        triggerObject.transform.SetParent(_levelRoot, false);
        triggerObject.transform.position = _switchPosition;
        var trigger = triggerObject.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = new Vector3(1.7f, 1.2f, 1.7f);
        _pressurePlate = triggerObject.AddComponent<Level2PressurePlate>();

        var block = SpawnModel(_blockPrefab, "PushablePuzzleBlock", new Vector3(0f, _spawnHeight + 0.52f, -7f),
            Quaternion.identity, Vector3.one);
        var blockCollider = block.AddComponent<BoxCollider>();
        blockCollider.size = Vector3.one * 0.88f;
        _blockBody = block.AddComponent<Rigidbody>();
        _blockBody.mass = 2f;
        _blockBody.linearDamping = 1.5f;
        _blockBody.angularDamping = 8f;
        _blockBody.constraints = RigidbodyConstraints.FreezeRotation;
        _blockBody.collisionDetectionMode = CollisionDetectionMode.Continuous;
        _playerPusher.SetBlock(_blockBody);
        _pressurePlate.SetAcceptedBody(_blockBody);

        SpawnModel(_gatePrefab, "CandyGardenExit", new Vector3(0f, _spawnHeight - 0.02f, GoalZ),
            Quaternion.identity, Vector3.one * Level1GardenDecor.GateScale);
    }

    private GameObject SpawnModel(GameObject prefab, string objectName, Vector3 position, Quaternion rotation, Vector3 scale)
    {
        var instance = Instantiate(prefab, position, rotation, _levelRoot);
        instance.name = objectName;
        instance.transform.localScale = scale;
        return instance;
    }

    private void HandleInteractions()
    {
        if (!_ui.IsPlaying || _bridgeUnlocked) return;
        if (CanOpenBridge)
        {
            _bridgeUnlocked = true;
            _bridge.SetActive(true);
            _pushMode = false;
            _playerPusher.PushMode = false;
            _sounds.PlayReward();
            UpdatePuzzleStatus();
            return;
        }

        if (NearBlock || _pushMode)
        {
            _pushMode = !_pushMode;
            _playerPusher.PushMode = _pushMode;
            _sounds.PlayToggle();
        }
    }

    private bool NearBlock => Vector3.Distance(_player.position, _blockBody.position) <= 3f;
    private bool CanOpenBridge => _pressurePlate.IsOccupied && Vector3.Distance(_player.position, _switchPosition) <= 3f;

    private void UpdatePuzzleStatus()
    {
        bool open = CanOpenBridge;
        _ui.Hud.SetInteractAvailable(!_bridgeUnlocked && (open || _pushMode || NearBlock),
            open ? "Buka" : _pushMode ? "Lepas" : "Dorong");
        string message = _bridgeUnlocked
            ? (_player.position.z > RiverZ + BridgeHalfLength
                ? "Ikuti jalan tengah menuju gerbang untuk menang!"
                : "Jembatan terbuka! Seberangi sungai menuju gerbang.")
            : open ? "Tekan F atau Buka untuk membuka jembatan."
            : _pressurePlate.IsOccupied ? "Dekati Paw Switch untuk membuka jembatan."
            : _pushMode ? "Dorong balok ke Paw Switch. Tekan F atau Lepas untuk berhenti."
            : NearBlock ? "Tekan F atau Dorong, lalu maju ke Paw Switch."
            : "Dekati balok dan dorong ke Paw Switch.";
        _ui.Hud.ShowTutorialMessage(message);
    }

    private void ApplySettings(float music, float sfx, float sensitivity)
    {
        _sounds.SetVolume(sfx);
        _lookSpeed = Mathf.Lerp(0.4f, 1.6f, sensitivity);
    }

    private void Jump()
    {
        if (!_ui.IsPlaying || !_characterController.isGrounded) return;
        _verticalVelocity = 7f;
        _sounds.PlayJump();
    }

    private void ApplySize(PipiSizeMode mode)
    {
        _smallMode = mode == PipiSizeMode.Small;
        float scale = _smallMode ? Level1PipiSpawn.SmallScale : 1f;
        float height = Level1PipiSpawn.DefaultHeight * scale;
        _characterModel.localScale = _modelBaseScale * scale;
        _characterModel.localPosition = _modelBasePosition * scale;
        _characterController.radius = Level1PipiSpawn.GetRadius(height);
        _characterController.height = height;
        _characterController.center = Vector3.up * (height * 0.5f);
        _characterController.skinWidth = Mathf.Max(0.01f, _characterController.radius * 0.1f);
        // The bridge lip is 0.19 units high even when Pipi is small.
        _characterController.stepOffset = Mathf.Max(0.22f, height * 0.14f);
    }

    private void MovePlayer()
    {
        var moveInput = _ui.MoveInput;
        var cameraRotation = Quaternion.Euler(0f, _cameraYaw, 0f);
        var direction = (cameraRotation * new Vector3(moveInput.x, 0f, moveInput.y)).normalized;
        var deltaTime = Time.deltaTime;

        if (_characterController.isGrounded && _verticalVelocity < 0f)
        {
            _verticalVelocity = -1f;
        }

        _verticalVelocity += -22f * deltaTime;
        var moveSpeed = _smallMode ? 4.2f : 5.5f;
        _characterController.Move((direction * moveSpeed + Vector3.up * _verticalVelocity) * deltaTime);
        _playerPusher.ApplyPushInput(direction);
        if (direction.sqrMagnitude > 0.01f)
        {
            _player.rotation = Quaternion.Slerp(
                _player.rotation,
                Quaternion.LookRotation(direction, Vector3.up),
                1f - Mathf.Exp(-12f * deltaTime));
        }
    }

    private void ResetRun()
    {
        if (_player == null || _characterController == null)
        {
            return;
        }

        _characterController.enabled = false;
        _player.position = new Vector3(0f, _spawnHeight, StartZ);
        _player.rotation = Quaternion.identity;
        _characterController.enabled = true;
        _verticalVelocity = 0f;
        _pushMode = false;
        _playerPusher.PushMode = false;
        _bridgeUnlocked = false;
        _levelCompleted = false;
        ApplySize(PipiSizeMode.Big);
        _bridge.SetActive(false);
        _blockBody.position = new Vector3(0f, _spawnHeight + 0.52f, -7f);
        _blockBody.rotation = Quaternion.identity;
        _blockBody.linearVelocity = Vector3.zero;
        _blockBody.angularVelocity = Vector3.zero;
        _pressurePlate.ResetPlate();
        ResetCamera();
        _ui.ResetPuzzleStatus();
    }
}

public sealed class Level2PlayerPusher : MonoBehaviour
{
    private const float PushRange = 1.6f;
    private const float PushSpeed = 2.5f;
    private Rigidbody _blockBody;

    public bool PushMode { get; set; }

    public void SetBlock(Rigidbody blockBody)
    {
        _blockBody = blockBody;
    }

    public void ApplyPushInput(Vector3 moveDirection)
    {
        if (!PushMode || _blockBody == null)
        {
            return;
        }

        moveDirection.y = 0f;
        if (moveDirection.sqrMagnitude <= 0.01f)
        {
            return;
        }

        var toBlock = _blockBody.worldCenterOfMass - transform.position;
        toBlock.y = 0f;
        if (toBlock.sqrMagnitude > PushRange * PushRange ||
            Vector3.Dot(moveDirection.normalized, toBlock.normalized) < 0.6f)
        {
            return;
        }

        var velocity = _blockBody.linearVelocity;
        var pushVelocity = moveDirection.normalized * PushSpeed;
        _blockBody.linearVelocity = new Vector3(pushVelocity.x, velocity.y, pushVelocity.z);
    }
}

public sealed class Level2PressurePlate : MonoBehaviour
{
    private Rigidbody _acceptedBody;

    public bool IsOccupied { get; private set; }

    public void SetAcceptedBody(Rigidbody body)
    {
        _acceptedBody = body;
    }

    public void ResetPlate()
    {
        IsOccupied = false;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (_acceptedBody != null && other.attachedRigidbody == _acceptedBody)
        {
            IsOccupied = true;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (_acceptedBody != null && other.attachedRigidbody == _acceptedBody)
        {
            IsOccupied = false;
        }
    }
}
