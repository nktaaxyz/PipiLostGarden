using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace PipiLostGarden.UI
{
    public enum PipiSizeMode
    {
        Small,
        Big
    }

    public enum Level1TutorialStep
    {
        None,
        Move,
        TransformToSmall,
        PassSmallGap,
        TransformToBig,
        PressPawSwitch,
        CollectFlower
    }

    /// <summary>
    /// Controls all UI screens and HUD feedback for Level 1 (The Flower Garden) per the GDD:
    /// HUD (Joystick, Transform + cooldown + blocked feedback, Jump, Contextual Interact, Energy, Pause, Reset Cam),
    /// hidden-tutorial contextual prompt pill, Pause + Settings overlay, and Level Complete overlay.
    /// </summary>
    public class Level1UIManager : MonoBehaviour
    {
        private const string PrefMusicVolume = "Pipi_MusicVolume";
        private const string PrefSfxVolume = "Pipi_SfxVolume";
        private const string PrefCamSensitivity = "Pipi_CamSensitivity";
        private const string PrefHudScale = "Pipi_HudScale";

        [Header("Safe Area & Scaling")]
        [SerializeField] private RectTransform safeAreaContainer;
        [SerializeField] private RectTransform controlsScaleContainer;

        [Header("HUD - Top Left (Level & Energy)")]
        [SerializeField] private Text levelTitleText;
        [SerializeField] private Text energyCountText;
        [SerializeField] private RectTransform energyPillRect;
        [SerializeField] private int totalEnergyInLevel = 3;

        [Header("HUD - Top Center (Tutorial Prompt Pill)")]
        [SerializeField] private CanvasGroup tutorialPromptGroup;
        [SerializeField] private Text tutorialPromptText;
        [SerializeField] private Level1TutorialStep initialTutorialStep = Level1TutorialStep.Move;

        [Header("HUD - Top Right (Utilities)")]
        [SerializeField] private Button pauseButton;
        [SerializeField] private Button cameraResetButton;

        [Header("HUD - Bottom Left (Movement)")]
        [SerializeField] private VirtualJoystick virtualJoystick;

        [Header("HUD - Bottom Right (Actions)")]
        [SerializeField] private Button transformButton;
        [SerializeField] private RectTransform transformButtonRect;
        [SerializeField] private Image transformButtonBackground;
        [SerializeField] private Image transformCooldownRadial;
        [SerializeField] private Image transformBlockedXIcon;
        [SerializeField] private Text transformModeBadgeText;
        [SerializeField] private UI3DModelPreview pipiTransformPreview;

        [SerializeField] private Button jumpButton;
        [SerializeField] private Button interactButton;
        [SerializeField] private CanvasGroup interactButtonGroup;
        [SerializeField] private Text interactLabelText;

        [Header("Overlays")]
        [SerializeField] private GameObject pauseOverlayRoot;
        [SerializeField] private GameObject settingsSubPanel;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button settingsToggleButton;
        [SerializeField] private Button closeSettingsButton;
        [SerializeField] private Button mainMenuButton;

        [Header("Settings Controls")]
        [SerializeField] private Slider musicVolumeSlider;
        [SerializeField] private Slider sfxVolumeSlider;
        [SerializeField] private Slider cameraSensitivitySlider;
        [SerializeField] private Slider hudScaleSlider;

        [Header("Level Complete Overlay")]
        [SerializeField] private GameObject levelCompleteOverlayRoot;
        [SerializeField] private Text levelCompleteSummaryText;
        [SerializeField] private Button nextLevelButton;
        [SerializeField] private Button replayLevelButton;
        [SerializeField] private Button completeMainMenuButton;

        [Header("GDD Parameters & Pastel Palette")]
        [SerializeField] private float transformCooldownSeconds = 0.5f;
        [SerializeField] private Color smallModeColor = new Color(0.576f, 0.812f, 0.694f, 1f); // Mint #93CFB1
        [SerializeField] private Color bigModeColor = new Color(0.957f, 0.620f, 0.718f, 1f);   // Pastel Pink #F49EB7

        public PipiSizeMode CurrentSizeMode { get; private set; } = PipiSizeMode.Big;
        public int CollectedEnergy { get; private set; }
        public bool IsPaused { get; private set; }
        public Vector2 MoveInput => virtualJoystick != null ? virtualJoystick.Direction : Vector2.zero;

        public event Action OnJumpPressed;
        public event Action<PipiSizeMode> OnTransformRequested;
        public event Action OnInteractPressed;
        public event Action OnCameraResetPressed;
        public event Action OnRestartRequested;
        public event Action OnNextLevelRequested;
        public event Action OnMainMenuRequested;
        public event Action<float, float, float> OnSettingsChanged;

        private Rect _lastSafeArea;
        private float _cooldownRemaining;
        private Coroutine _blockedFeedbackRoutine;
        private Coroutine _energyBounceRoutine;
        private Vector2 _transformBaseAnchoredPos;

        private LevelSoundEffects _sounds;
        private AudioSource _music;
        private float _musicVolume;

        public void PlayJumpSound() => _sounds.PlayJump();
        public void PlayFallSound() => _sounds.PlayFall();

        private void UpdateMusicVolume()
        {
            _music.volume = Mathf.Clamp01(_musicVolume) * (IsPaused ? 0.045f : 0.18f);
        }

        private void Awake()
        {
            // ScreenSpaceOverlay canvases must keep a non-zero root scale.
            // This also repairs older prefabs that may have serialized the root as (0,0,0).
            RectTransform rootRect = transform as RectTransform;
            if (rootRect != null)
            {
                rootRect.localScale = Vector3.one;
            }

            if (transformButtonRect != null)
            {
                _transformBaseAnchoredPos = transformButtonRect.anchoredPosition;
            }

            _sounds = gameObject.AddComponent<LevelSoundEffects>();
            _sounds.SetVolume(PlayerPrefs.GetFloat(PrefSfxVolume, 0.9f));
            _music = gameObject.AddComponent<AudioSource>();
            _music.playOnAwake = false;
            _music.loop = true;
            _music.spatialBlend = 0f;
            _musicVolume = PlayerPrefs.GetFloat(PrefMusicVolume, 0.8f);
            LoadSettings();
            BindButtons();
            ApplySafeArea();
        }

        private bool _usesPuzzleHud;

        public void ConfigurePuzzleHud(string title, string restartLabel)
        {
            _usesPuzzleHud = true;
            var restartText = restartButton.GetComponentInChildren<Text>(true);
            if (restartText != null) restartText.text = restartLabel;
            var menuText = mainMenuButton.GetComponentInChildren<Text>(true);
            if (menuText != null) menuText.text = "Pilih Level";
            if (levelTitleText != null) levelTitleText.text = title;
            if (energyPillRect != null) energyPillRect.gameObject.SetActive(false);
        }

        private void Start()
        {
            if (!_usesPuzzleHud && levelTitleText != null)
            {
                levelTitleText.text = "Level 1 · The Flower Garden";
            }

            SetEnergyCount(0, totalEnergyInLevel);
            SetSizeMode(PipiSizeMode.Big, instant: true);
            SetInteractAvailable(false);
            SetPaused(false);

            if (levelCompleteOverlayRoot != null)
            {
                levelCompleteOverlayRoot.SetActive(false);
            }

            if (transformBlockedXIcon != null)
            {
                transformBlockedXIcon.gameObject.SetActive(false);
            }

            if (transformCooldownRadial != null)
            {
                transformCooldownRadial.fillAmount = 0f;
            }

            if (!_usesPuzzleHud) SetTutorialStep(initialTutorialStep);
        }

        private void Update()
        {
            if (_lastSafeArea != Screen.safeArea)
            {
                ApplySafeArea();
            }

            UpdateCooldown();
            HandleKeyboardTestingInput();
        }

        private void BindButtons()
        {
            if (pauseButton != null) pauseButton.onClick.AddListener(TogglePause);
            if (cameraResetButton != null) cameraResetButton.onClick.AddListener(() => OnCameraResetPressed?.Invoke());
            if (transformButton != null) transformButton.onClick.AddListener(HandleTransformClicked);
            if (jumpButton != null) jumpButton.onClick.AddListener(() => OnJumpPressed?.Invoke());
            if (interactButton != null) interactButton.onClick.AddListener(() => OnInteractPressed?.Invoke());

            if (resumeButton != null) resumeButton.onClick.AddListener(() => SetPaused(false));
            if (restartButton != null) restartButton.onClick.AddListener(HandleRestartClicked);
            if (settingsToggleButton != null) settingsToggleButton.onClick.AddListener(ToggleSettingsPanel);
            if (closeSettingsButton != null) closeSettingsButton.onClick.AddListener(CloseSettingsPanel);
            if (mainMenuButton != null) mainMenuButton.onClick.AddListener(() => OnMainMenuRequested?.Invoke());

            if (nextLevelButton != null) nextLevelButton.onClick.AddListener(HandleNextLevelClicked);
            if (replayLevelButton != null) replayLevelButton.onClick.AddListener(HandleRestartClicked);
            if (completeMainMenuButton != null) completeMainMenuButton.onClick.AddListener(() => OnMainMenuRequested?.Invoke());

            if (musicVolumeSlider != null) musicVolumeSlider.onValueChanged.AddListener(_ => SaveAndBroadcastSettings());
            if (sfxVolumeSlider != null) sfxVolumeSlider.onValueChanged.AddListener(_ => SaveAndBroadcastSettings());
            if (cameraSensitivitySlider != null) cameraSensitivitySlider.onValueChanged.AddListener(_ => SaveAndBroadcastSettings());
            if (hudScaleSlider != null) hudScaleSlider.onValueChanged.AddListener(ApplyHudScale);
        }

        private void HandleKeyboardTestingInput()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            if (kb.escapeKey.wasPressedThisFrame)
            {
                TogglePause();
                return;
            }

            if (IsPaused) return;

            if (kb.spaceKey.wasPressedThisFrame) OnJumpPressed?.Invoke();
            if (kb.eKey.wasPressedThisFrame) HandleTransformClicked();
            if (kb.fKey.wasPressedThisFrame && interactButton != null && interactButton.interactable)
            {
                OnInteractPressed?.Invoke();
            }
#else
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                TogglePause();
                return;
            }

            if (IsPaused) return;

            if (Input.GetKeyDown(KeyCode.Space)) OnJumpPressed?.Invoke();
            if (Input.GetKeyDown(KeyCode.E)) HandleTransformClicked();
            if (Input.GetKeyDown(KeyCode.F) && interactButton != null && interactButton.interactable)
            {
                OnInteractPressed?.Invoke();
            }
#endif
        }

        private void HandleTransformClicked()
        {
            if (_cooldownRemaining > 0f || IsPaused)
            {
                return;
            }

            PipiSizeMode nextMode = CurrentSizeMode == PipiSizeMode.Big ? PipiSizeMode.Small : PipiSizeMode.Big;
            SetSizeMode(nextMode);
            _cooldownRemaining = transformCooldownSeconds;
            OnTransformRequested?.Invoke(nextMode);
            if (CurrentSizeMode == nextMode) _sounds.PlayToggle();
        }

        public void SetSizeMode(PipiSizeMode mode, bool instant = false)
        {
            CurrentSizeMode = mode;

            if (transformModeBadgeText != null)
            {
                transformModeBadgeText.text = mode == PipiSizeMode.Small ? "SMALL 0.5x" : "BIG 1.6x";
            }

            if (transformButtonBackground != null)
            {
                transformButtonBackground.color = mode == PipiSizeMode.Small ? smallModeColor : bigModeColor;
            }

            if (pipiTransformPreview != null)
            {
                pipiTransformPreview.SetPreviewScaleMultiplier(mode == PipiSizeMode.Small ? 0.58f : 1.08f);
            }

            if (instant && transformCooldownRadial != null)
            {
                transformCooldownRadial.fillAmount = 0f;
            }
        }

        /// <summary>
        /// GDD Section 5 feedback when growing to Big Mode is blocked in a narrow space (micro-shake + coral X icon).
        /// </summary>
        public void TriggerTransformBlockedFeedback()
        {
            if (_blockedFeedbackRoutine != null)
            {
                StopCoroutine(_blockedFeedbackRoutine);
            }
            _blockedFeedbackRoutine = StartCoroutine(PlayBlockedFeedbackRoutine());
        }

        private IEnumerator PlayBlockedFeedbackRoutine()
        {
            if (transformBlockedXIcon != null)
            {
                transformBlockedXIcon.gameObject.SetActive(true);
            }

            float elapsed = 0f;
            const float duration = 0.35f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                if (transformButtonRect != null)
                {
                    float offsetX = Mathf.Sin(elapsed * 55f) * 10f * (1f - elapsed / duration);
                    transformButtonRect.anchoredPosition = _transformBaseAnchoredPos + new Vector2(offsetX, 0f);
                }
                yield return null;
            }

            if (transformButtonRect != null)
            {
                transformButtonRect.anchoredPosition = _transformBaseAnchoredPos;
            }

            if (transformBlockedXIcon != null)
            {
                transformBlockedXIcon.gameObject.SetActive(false);
            }
        }

        public void SetInteractAvailable(bool available, string promptLabel = "Sentuh")
        {
            if (interactButton != null)
            {
                interactButton.interactable = available;
            }

            if (interactButtonGroup != null)
            {
                interactButtonGroup.alpha = available ? 1f : 0f;
                interactButtonGroup.blocksRaycasts = available;
            }

            if (interactLabelText != null)
            {
                interactLabelText.text = promptLabel;
            }
        }

        public void AddEnergy(int delta = 1)
        {
            SetEnergyCount(CollectedEnergy + delta, totalEnergyInLevel);
        }

        public void SetEnergyCount(int current, int total)
        {
            if (current > CollectedEnergy && current < total) _sounds.PlayReward();
            CollectedEnergy = Mathf.Max(0, current);
            totalEnergyInLevel = Mathf.Max(1, total);

            if (energyCountText != null)
            {
                energyCountText.text = $"{CollectedEnergy} / {totalEnergyInLevel}";
            }

            if (energyPillRect != null && gameObject.activeInHierarchy)
            {
                if (_energyBounceRoutine != null) StopCoroutine(_energyBounceRoutine);
                _energyBounceRoutine = StartCoroutine(BounceRectRoutine(energyPillRect));
            }
        }

        public void SetTutorialStep(Level1TutorialStep step)
        {
            string message = step switch
            {
                Level1TutorialStep.Move => "WASD / Joystick  \u00b7  Temukan 3 kristal tersembunyi",
                Level1TutorialStep.TransformToSmall => "Tekan tombol Transform (E) untuk mengecil ke Small Mode",
                Level1TutorialStep.PassSmallGap => "Bagus! Sekarang lewati celah kecil pada pagar bunga",
                Level1TutorialStep.TransformToBig => "Membesar kembali ke Big Mode untuk menekan tombol berat",
                Level1TutorialStep.PressPawSwitch => "Injak Paw Switch saat Big Mode untuk membuka gerbang taman",
                Level1TutorialStep.CollectFlower => "Bunga ajaib mulai mekar! Masuk ke area bunga untuk selesai",
                _ => string.Empty
            };

            ShowTutorialMessage(message);
        }

        public void ShowTutorialMessage(string message)
        {
            if (tutorialPromptGroup == null || tutorialPromptText == null)
            {
                return;
            }

            bool hasMsg = !string.IsNullOrEmpty(message);
            tutorialPromptText.text = message;
            tutorialPromptGroup.alpha = hasMsg ? 1f : 0f;
            tutorialPromptGroup.blocksRaycasts = false;
        }

        public void TogglePause()
        {
            if (levelCompleteOverlayRoot != null && levelCompleteOverlayRoot.activeSelf)
            {
                return;
            }

            SetPaused(!IsPaused);
        }

        public void SetPaused(bool paused)
        {
            IsPaused = paused;
            Time.timeScale = paused ? 0f : 1f;
            UpdateMusicVolume();
            if (!paused && !_music.isPlaying && isActiveAndEnabled)
            {
                if (_music.clip == null)
                    _music.clip = Resources.Load<AudioClip>(_usesPuzzleHud ? "PipiCandyRiver" : "PipiFlowerGarden");
                if (_music.clip != null) _music.Play();
            }

            if (pauseOverlayRoot != null)
            {
                pauseOverlayRoot.SetActive(paused);
            }

            if (!paused && settingsSubPanel != null)
            {
                settingsSubPanel.SetActive(false);
            }
        }

        public void ShowLevelComplete()
        {
            _music.Stop();
            _sounds.PlayComplete();
            Time.timeScale = 0f;
            IsPaused = true;

            if (pauseOverlayRoot != null)
            {
                pauseOverlayRoot.SetActive(false);
            }

            if (levelCompleteOverlayRoot != null)
            {
                levelCompleteOverlayRoot.SetActive(true);
            }

            if (levelCompleteSummaryText != null)
            {
                levelCompleteSummaryText.text =
                    $"Taman bunga kembali bermekaran!\nEnergi Kehidupan Terkumpul: {CollectedEnergy} / {totalEnergyInLevel}";
            }
        }

        private void ToggleSettingsPanel()
        {
            if (settingsSubPanel != null)
            {
                settingsSubPanel.SetActive(!settingsSubPanel.activeSelf);
            }
        }

        private void CloseSettingsPanel()
        {
            if (settingsSubPanel != null)
            {
                settingsSubPanel.SetActive(false);
            }
        }

        private void HandleRestartClicked()
        {
            Time.timeScale = 1f;
            if (OnRestartRequested != null)
            {
                OnRestartRequested.Invoke();
            }
            else
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
        }

        private void HandleNextLevelClicked()
        {
            Time.timeScale = 1f;
            if (OnNextLevelRequested != null)
            {
                OnNextLevelRequested.Invoke();
                return;
            }

            if (Application.CanStreamedLevelBeLoaded("Level2CandyRiver"))
            {
                SceneManager.LoadScene("Level2CandyRiver");
            }
            else
            {
                Debug.LogError("Level2CandyRiver is not included in Build Settings.");
            }
        }

        private void UpdateCooldown()
        {
            if (_cooldownRemaining <= 0f)
            {
                return;
            }

            _cooldownRemaining = Mathf.Max(0f, _cooldownRemaining - Time.unscaledDeltaTime);
            if (transformCooldownRadial != null && transformCooldownSeconds > 0f)
            {
                transformCooldownRadial.fillAmount = _cooldownRemaining / transformCooldownSeconds;
            }
        }

        private void ApplySafeArea()
        {
            _lastSafeArea = Screen.safeArea;
            if (safeAreaContainer == null || Screen.width <= 0 || Screen.height <= 0)
            {
                return;
            }

            Vector2 anchorMin = _lastSafeArea.position;
            Vector2 anchorMax = _lastSafeArea.position + _lastSafeArea.size;
            anchorMin.x /= Screen.width;
            anchorMin.y /= Screen.height;
            anchorMax.x /= Screen.width;
            anchorMax.y /= Screen.height;

            safeAreaContainer.anchorMin = anchorMin;
            safeAreaContainer.anchorMax = anchorMax;
            safeAreaContainer.offsetMin = Vector2.zero;
            safeAreaContainer.offsetMax = Vector2.zero;
        }

        private void LoadSettings()
        {
            if (musicVolumeSlider != null) musicVolumeSlider.SetValueWithoutNotify(_musicVolume);
            if (sfxVolumeSlider != null) sfxVolumeSlider.value = PlayerPrefs.GetFloat(PrefSfxVolume, 0.9f);
            if (cameraSensitivitySlider != null) cameraSensitivitySlider.value = PlayerPrefs.GetFloat(PrefCamSensitivity, 0.5f);
            if (hudScaleSlider != null)
            {
                float s = PlayerPrefs.GetFloat(PrefHudScale, 1f);
                hudScaleSlider.value = s;
                ApplyHudScale(s);
            }
        }

        private void SaveAndBroadcastSettings()
        {
            float music = musicVolumeSlider != null ? musicVolumeSlider.value : 0.8f;
            float sfx = sfxVolumeSlider != null ? sfxVolumeSlider.value : 0.9f;
            float sens = cameraSensitivitySlider != null ? cameraSensitivitySlider.value : 0.5f;

            PlayerPrefs.SetFloat(PrefMusicVolume, music);
            _musicVolume = music;
            UpdateMusicVolume();
            PlayerPrefs.SetFloat(PrefSfxVolume, sfx);
            _sounds.SetVolume(sfx);
            PlayerPrefs.SetFloat(PrefCamSensitivity, sens);
            PlayerPrefs.Save();

            OnSettingsChanged?.Invoke(music, sfx, sens);
        }

        private void ApplyHudScale(float scale)
        {
            float clamped = Mathf.Clamp(scale, 0.85f, 1.2f);
            PlayerPrefs.SetFloat(PrefHudScale, clamped);
            if (controlsScaleContainer != null)
            {
                controlsScaleContainer.localScale = Vector3.one * clamped;
            }
        }

        private static IEnumerator BounceRectRoutine(RectTransform target)
        {
            float t = 0f;
            const float dur = 0.22f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float s = 1f + Mathf.Sin((t / dur) * Mathf.PI) * 0.14f;
                target.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            target.localScale = Vector3.one;
        }
    }
}
