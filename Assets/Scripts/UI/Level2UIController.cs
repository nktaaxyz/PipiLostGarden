using System;
using UnityEngine;
using PipiLostGarden.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

public sealed class Level2UIController : MonoBehaviour
{
    private const string FirstLevelSceneName = "pipiLostGarden";

    private UIDocument _document;
    private VisualElement _root;
    public Level1UIManager Hud { get; private set; }
    private VisualElement _startPanel;
    private VisualElement _levelSelectPanel;
    private VisualElement _completePanel;
    private VisualElement _gameOverPanel;
    private ScreenState _state;

    public event Action LevelStarted;
    public bool IsPlaying => _state == ScreenState.Playing && !Hud.IsPaused;
    public Vector2 MoveInput => Hud.MoveInput;

    private enum ScreenState
    {
        Start,
        LevelSelect,
        Playing,
        Complete,
        GameOver
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void RegisterForLevelLoads()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!Level2SceneBootstrap.IsTargetScene(scene) || GameObject.Find("Level2UI") != null)
        {
            return;
        }

        var visualTree = Resources.Load<VisualTreeAsset>("Level2UI");
        if (visualTree == null)
        {
            Debug.LogError("Level2UI.uxml was not found in a Resources folder.");
            return;
        }

        var theme = Resources.Load<ThemeStyleSheet>("Level2Theme");
        if (theme == null)
        {
            Debug.LogError("Level2Theme.tss was not found in a Resources folder.");
            return;
        }

        var panelSettings = ScriptableObject.CreateInstance<PanelSettings>();
        panelSettings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
        panelSettings.referenceResolution = new Vector2Int(1920, 1080);
        panelSettings.themeStyleSheet = theme;

        var uiObject = new GameObject("Level2UI");
        uiObject.SetActive(false);
        var document = uiObject.AddComponent<UIDocument>();
        document.panelSettings = panelSettings;
        document.visualTreeAsset = visualTree;
        document.sortingOrder = 100;
        uiObject.AddComponent<Level2UIController>();
        uiObject.SetActive(true);
    }

    private void Awake()
    {
        _document = GetComponent<UIDocument>();
        if (_document == null)
        {
            Debug.LogError("Level2UI requires a configured UIDocument.");
            enabled = false;
            return;
        }

        _document.enabled = false;
        _document.enabled = true;
        if (_document.rootVisualElement == null)
        {
            Debug.LogError("Level2UI could not create the UIDocument visual tree.");
            enabled = false;
            return;
        }

        _root = _document.rootVisualElement;
        var prefab = Resources.Load<GameObject>("Level1_UIRoot");
        Hud = Instantiate(prefab).GetComponent<Level1UIManager>();
        Hud.name = "CandyRiverHUD";
        Hud.ConfigurePuzzleHud("Level 2 \u00b7 Candy River", "Ulangi Level 2");
        Hud.OnRestartRequested += RestartLevel;
        Hud.OnMainMenuRequested += OpenLevelSelect;
        _startPanel = _root.Q<VisualElement>("start-panel");
        _levelSelectPanel = _root.Q<VisualElement>("level-select-panel");
        _completePanel = _root.Q<VisualElement>("complete-panel");
        _gameOverPanel = _root.Q<VisualElement>("game-over-panel");
        BindButtons();
        ShowState(ScreenState.Start);
    }

    private void OnDestroy()
    {
        if (Hud != null) Destroy(Hud.gameObject);
        Time.timeScale = 1f;
        if (_document != null && _document.panelSettings != null)
        {
            Destroy(_document.panelSettings);
        }
    }

    public void ResetPuzzleStatus()
    {
        Hud.SetSizeMode(PipiSizeMode.Big, instant: true);
        Hud.SetInteractAvailable(false);
        Hud.ShowTutorialMessage("Dekati balok lalu tekan F atau tombol Dorong.");
    }

    public void CompleteLevel()
    {
        ShowState(ScreenState.Complete);
    }

    public void ShowGameOver()
    {
        ShowState(ScreenState.GameOver);
    }

    private void BindButtons()
    {
        _root.Q<Button>("start-button").clicked += StartLevel;
        _root.Q<Button>("open-levels-button").clicked += OpenLevelSelect;
        _root.Q<Button>("retry-button").clicked += RestartLevel;
        _root.Q<Button>("complete-restart-button").clicked += RestartLevel;
        _root.Q<Button>("level-one-button").clicked += LoadFirstLevel;
        _root.Q<Button>("level-two-button").clicked += StartLevel;
        _root.Q<Button>("levels-back-button").clicked += ReturnToStart;
        _root.Q<Button>("complete-levels-button").clicked += OpenLevelSelect;
        _root.Q<Button>("game-over-levels-button").clicked += OpenLevelSelect;
    }

    private void StartLevel()
    {
        ShowState(ScreenState.Playing);
        LevelStarted?.Invoke();
    }

    private void RestartLevel()
    {
        Time.timeScale = 1f;
        var scene = SceneManager.GetActiveScene();
        if (scene.buildIndex >= 0)
        {
            SceneManager.LoadScene(scene.buildIndex);
        }
        else
        {
            SceneManager.LoadScene(scene.name);
        }
    }

    private void LoadFirstLevel()
    {
        if (Application.CanStreamedLevelBeLoaded(FirstLevelSceneName))
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(FirstLevelSceneName);
        }
        else
        {
            Debug.LogError(FirstLevelSceneName + " is not included in Build Settings.");
        }
    }

    private void OpenLevelSelect()
    {
        ShowState(ScreenState.LevelSelect);
    }

    private void ReturnToStart()
    {
        ShowState(ScreenState.Start);
    }

    private void ShowState(ScreenState state)
    {
        _state = state;
        bool playing = state == ScreenState.Playing;
        _root.style.display = playing ? DisplayStyle.None : DisplayStyle.Flex;
        Hud.gameObject.SetActive(playing);
        if (playing) Hud.SetPaused(false);
        _startPanel.style.display = state == ScreenState.Start ? DisplayStyle.Flex : DisplayStyle.None;
        _levelSelectPanel.style.display = state == ScreenState.LevelSelect ? DisplayStyle.Flex : DisplayStyle.None;
        _completePanel.style.display = state == ScreenState.Complete ? DisplayStyle.Flex : DisplayStyle.None;
        _gameOverPanel.style.display = state == ScreenState.GameOver ? DisplayStyle.Flex : DisplayStyle.None;
        Time.timeScale = state == ScreenState.Playing ? 1f : 0f;
    }
}
