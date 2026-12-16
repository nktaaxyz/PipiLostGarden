using System;
using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace PipiLostGarden.UI
{
    /// <summary>
    /// Ergonomic virtual joystick for Android touch movement with optional keyboard fallback for Editor/PC testing.
    /// </summary>
    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [Header("References")]
        [SerializeField] private RectTransform backgroundRing;
        [SerializeField] private RectTransform handleKnob;

        [Header("Tuning")]
        [SerializeField] private float handleRangeRatio = 0.42f;
        [SerializeField] private float deadZone = 0.12f;
        [SerializeField] private float returnLerpSpeed = 16f;
        [SerializeField] private bool readKeyboardFallback = true;

        public Vector2 Direction { get; private set; }
        public bool IsTouchActive { get; private set; }

        public event Action<Vector2> OnDirectionChanged;

        private Vector2 _touchDirection;
        private Vector2 _lastBroadcast;
        private Canvas _rootCanvas;
        private Camera _uiCamera;

        private void Awake()
        {
            _rootCanvas = GetComponentInParent<Canvas>();
            if (_rootCanvas != null && _rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
            {
                _uiCamera = _rootCanvas.worldCamera;
            }
        }

        private void OnDisable()
        {
            IsTouchActive = false;
            Direction = _touchDirection = _lastBroadcast = Vector2.zero;
            if (handleKnob != null) handleKnob.anchoredPosition = Vector2.zero;
        }

        private void Update()
        {
            Vector2 targetDir = _touchDirection;

            if (!IsTouchActive && readKeyboardFallback)
            {
                Vector2 kb = ReadKeyboardAxis();
                if (kb.sqrMagnitude > 0.001f)
                {
                    targetDir = kb;
                }
            }

            Direction = targetDir.magnitude < deadZone ? Vector2.zero : Vector2.ClampMagnitude(targetDir, 1f);

            if ((Direction - _lastBroadcast).sqrMagnitude > 0.0001f)
            {
                _lastBroadcast = Direction;
                OnDirectionChanged?.Invoke(Direction);
            }

            UpdateKnobVisual(Direction);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            IsTouchActive = true;
            OnDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (backgroundRing == null)
            {
                return;
            }

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                backgroundRing, eventData.position, _uiCamera, out Vector2 localPoint))
            {
                float radius = Mathf.Max(1f, backgroundRing.rect.width * 0.5f * handleRangeRatio * 2f);
                Vector2 normalized = localPoint / radius;
                _touchDirection = Vector2.ClampMagnitude(normalized, 1f);
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            IsTouchActive = false;
            _touchDirection = Vector2.zero;
        }

        private void UpdateKnobVisual(Vector2 dir)
        {
            if (handleKnob == null || backgroundRing == null)
            {
                return;
            }

            float maxOffset = backgroundRing.rect.width * 0.5f * handleRangeRatio;
            Vector2 targetPos = dir * maxOffset;

            if (IsTouchActive)
            {
                handleKnob.anchoredPosition = targetPos;
            }
            else
            {
                handleKnob.anchoredPosition = Vector2.Lerp(
                    handleKnob.anchoredPosition,
                    targetPos,
                    Time.unscaledDeltaTime * returnLerpSpeed);
            }
        }

        private static Vector2 ReadKeyboardAxis()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            if (kb == null)
            {
                return Vector2.zero;
            }

            float x = 0f;
            float y = 0f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) x -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) x += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) y -= 1f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) y += 1f;

            Vector2 v = new Vector2(x, y);
            return v.sqrMagnitude > 1f ? v.normalized : v;
#else
            float x = Input.GetAxisRaw("Horizontal");
            float y = Input.GetAxisRaw("Vertical");
            Vector2 v = new Vector2(x, y);
            return v.sqrMagnitude > 1f ? v.normalized : v;
#endif
        }
    }
}
