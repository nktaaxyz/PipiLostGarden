using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

public sealed class Level2UIController : MonoBehaviour
{
    private const string FirstLevelSceneName = "pipiLostGarden";

    private UIDocument _document;
    private VisualElement _root;
    private VisualElement _hud;
    private VisualElement _objective;
    private VisualElement _movementStick;
    private VisualElement _movementStickKnob;
    private VisualElement _startPanel;
    private VisualElement _levelSelectPanel;
    private VisualElement _pausePanel;
    private VisualElement _completePanel;
    private VisualElement _gameOverPanel;
    private Label _puzzleStatusLabel;
    private Label _controlHintLabel;
    private Label _sizeLabel;
    private ScreenState _state;
    private int _movementPointerId = -1;
    private Vector2 _movementInput;

    public event Action LevelStarted;
    public bool IsPlaying => _state == ScreenState.Playing;
    public Vector2 MoveInput => _movementInput;

    private enum ScreenState
    {
        Start,
        LevelSelect,
        Playing,
        Paused,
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
        _hud = _root.Q<VisualElement>("hud");
        _objective = _root.Q<VisualElement>("objective");
        _movementStick = _root.Q<VisualElement>("movement-stick");
        _movementStickKnob = _root.Q<VisualElement>("movement-stick-knob");
        _startPanel = _root.Q<VisualElement>("start-panel");
        _levelSelectPanel = _root.Q<VisualElement>("level-select-panel");
        _pausePanel = _root.Q<VisualElement>("pause-panel");
        _completePanel = _root.Q<VisualElement>("complete-panel");
        _gameOverPanel = _root.Q<VisualElement>("game-over-panel");
        _puzzleStatusLabel = _root.Q<Label>("puzzle-status-label");
        _controlHintLabel = _root.Q<Label>("control-hint-label");
        _sizeLabel = _root.Q<Label>("size-label");

        BindButtons();
        BindMovementStick();
        ResetPuzzleStatus();
        ShowState(ScreenState.Start);
    }

    private void OnDestroy()
    {
        Time.timeScale = 1f;
        if (_document != null && _document.panelSettings != null)
        {
            Destroy(_document.panelSettings);
        }
    }

    private void Update()
    {
        if (_state == ScreenState.Playing && Keyboard.current != null &&
            Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            PauseLevel();
        }
    }

    public void SetPuzzleStatus(string status, string hint)
    {
        _puzzleStatusLabel.text = status;
        _controlHintLabel.text = hint;
    }

    public void SetPuzzleCompleted()
    {
        SetPuzzleStatus("Paw Switch aktif! Jembatan sudah terbuka.", "Seberangi jembatan dan capai gerbang di ujung taman.");
    }

    public void SetSizeMode(bool small)
    {
        _sizeLabel.text = small ? "UKURAN KECIL" : "UKURAN BESAR";
    }

    public void ResetPuzzleStatus()
    {
        SetPuzzleStatus("Dorong balok ke Paw Switch untuk membuka jembatan.", "Balok ada di depan: joystick / WASD  ·  F mode dorong");
        _sizeLabel.text = "UKURAN BESAR";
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
        _root.Q<Button>("pause-button").clicked += PauseLevel;
        _root.Q<Button>("resume-button").clicked += ResumeLevel;
        _root.Q<Button>("restart-button").clicked += RestartLevel;
        _root.Q<Button>("retry-button").clicked += RestartLevel;
        _root.Q<Button>("complete-restart-button").clicked += RestartLevel;
        _root.Q<Button>("level-one-button").clicked += LoadFirstLevel;
        _root.Q<Button>("level-two-button").clicked += StartLevel;
        _root.Q<Button>("levels-back-button").clicked += ReturnToStart;
        _root.Q<Button>("pause-levels-button").clicked += OpenLevelSelect;
        _root.Q<Button>("complete-levels-button").clicked += OpenLevelSelect;
        _root.Q<Button>("game-over-levels-button").clicked += OpenLevelSelect;
    }

    private void BindMovementStick()
    {
        _movementStick.RegisterCallback<PointerDownEvent>(OnMovementPointerDown);
        _movementStick.RegisterCallback<PointerMoveEvent>(OnMovementPointerMove);
        _movementStick.RegisterCallback<PointerUpEvent>(OnMovementPointerUp);
        _movementStick.RegisterCallback<PointerCancelEvent>(OnMovementPointerUp);
    }

    private void OnMovementPointerDown(PointerDownEvent evt)
    {
        if (_movementPointerId != -1)
        {
            return;
        }

        _movementPointerId = evt.pointerId;
        _movementStick.CapturePointer(_movementPointerId);
        UpdateMovementInput(evt.localPosition);
        evt.StopPropagation();
    }

    private void OnMovementPointerMove(PointerMoveEvent evt)
    {
        if (_movementPointerId == evt.pointerId)
        {
            UpdateMovementInput(evt.localPosition);
        }
    }

    private void OnMovementPointerUp(PointerUpEvent evt)
    {
        if (_movementPointerId != evt.pointerId)
        {
            return;
        }

        _movementStick.ReleasePointer(_movementPointerId);
        _movementPointerId = -1;
        UpdateMovementInput(_movementStick.contentRect.center);
        evt.StopPropagation();
    }

    private void OnMovementPointerUp(PointerCancelEvent evt)
    {
        if (_movementPointerId != evt.pointerId)
        {
            return;
        }

        _movementStick.ReleasePointer(_movementPointerId);
        _movementPointerId = -1;
        UpdateMovementInput(_movementStick.contentRect.center);
    }

    private void UpdateMovementInput(Vector2 localPosition)
    {
        var center = _movementStick.contentRect.center;
        var knobSize = _movementStickKnob.resolvedStyle.width;
        var maxTravel = Mathf.Max(1f, (Mathf.Min(_movementStick.contentRect.width, _movementStick.contentRect.height) - knobSize) * 0.5f);
        var direction = Vector2.ClampMagnitude((localPosition - center) / maxTravel, 1f);
        _movementInput = direction.magnitude < 0.12f ? Vector2.zero : direction;

        _movementStickKnob.style.left = center.x - knobSize * 0.5f + _movementInput.x * maxTravel;
        _movementStickKnob.style.top = center.y - knobSize * 0.5f - _movementInput.y * maxTravel;
    }

    private void StartLevel()
    {
        ResetPuzzleStatus();
        ShowState(ScreenState.Playing);
        LevelStarted?.Invoke();
    }

    private void PauseLevel()
    {
        if (_state == ScreenState.Playing)
        {
            ShowState(ScreenState.Paused);
        }
    }

    private void ResumeLevel()
    {
        if (_state == ScreenState.Paused)
        {
            ShowState(ScreenState.Playing);
        }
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
        _hud.style.display = state == ScreenState.Playing || state == ScreenState.Paused
            ? DisplayStyle.Flex
            : DisplayStyle.None;
        _objective.style.display = state == ScreenState.Playing || state == ScreenState.Paused
            ? DisplayStyle.Flex
            : DisplayStyle.None;
        _startPanel.style.display = state == ScreenState.Start ? DisplayStyle.Flex : DisplayStyle.None;
        _levelSelectPanel.style.display = state == ScreenState.LevelSelect ? DisplayStyle.Flex : DisplayStyle.None;
        _pausePanel.style.display = state == ScreenState.Paused ? DisplayStyle.Flex : DisplayStyle.None;
        _completePanel.style.display = state == ScreenState.Complete ? DisplayStyle.Flex : DisplayStyle.None;
        _gameOverPanel.style.display = state == ScreenState.GameOver ? DisplayStyle.Flex : DisplayStyle.None;
        Time.timeScale = state == ScreenState.Playing ? 1f : 0f;
    }
}
