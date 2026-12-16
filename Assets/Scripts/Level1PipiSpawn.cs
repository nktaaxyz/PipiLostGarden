using PipiLostGarden.UI;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace PipiLostGarden
{
    public sealed class Level1PipiSpawn : MonoBehaviour
    {
        private const float BigMultiplier = 1.6f;
        private const float SmallMultiplier = 0.5f;
        public const float SmallScale = SmallMultiplier / BigMultiplier;
        public const float DefaultHeight = 1.8f;
        public const float GardenWidth = 72f;
        public const float GardenDepth = 86f;
        private const int HazardMask = 1 << 9; // Level Hazard in TagManager.asset
        private const float RespawnDelay = 0.45f;

        [SerializeField] private GameObject modelPrefab;
        [Tooltip("Pipi's height in Big mode.")]
        [SerializeField, Min(0.1f)] private float modelHeight = DefaultHeight;
        [SerializeField, Min(0f)] private float moveSpeed = 4.5f;
        [SerializeField, Min(0f)] private float jumpHeight = 0.85f;

        private Level1UIManager _hud;
        private CharacterController _controller;
        private Transform _visual;
        private float _verticalSpeed;
        private float _respawnRemaining;
        private Vector3 _spawnPosition;
        private PipiSizeMode _sizeMode = PipiSizeMode.Big;

        public bool IsRespawning => _respawnRemaining > 0f;

        private void Awake()
        {
            _spawnPosition = transform.position;
            _controller = gameObject.AddComponent<CharacterController>();
            _controller.minMoveDistance = 0f;
            _visual = new GameObject("Visual").transform;
            _visual.SetParent(transform, false);
            BuildVisual();
            ApplySize(PipiSizeMode.Big);
        }

        private void OnEnable()
        {
            _hud = FindAnyObjectByType<Level1UIManager>();
            if (_hud != null)
            {
                _hud.OnJumpPressed += Jump;
                _hud.OnTransformRequested += ChangeSize;
            }
        }

        private void OnDisable()
        {
            if (_hud != null)
            {
                _hud.OnJumpPressed -= Jump;
                _hud.OnTransformRequested -= ChangeSize;
            }
        }

        private void Update()
        {
            if (Time.deltaTime <= 0f || (_hud != null && _hud.IsPaused))
            {
                return;
            }

            if (_respawnRemaining > 0f)
            {
                _respawnRemaining -= Time.deltaTime;
                if (_respawnRemaining <= 0f)
                {
                    Respawn();
                }
                return;
            }

            Vector2 input = ReadKeyboard();
            if (_hud != null)
            {
                input += _hud.MoveInput;
            }
            input = Vector2.ClampMagnitude(input, 1f);

            Camera camera = Camera.main;
            Vector3 forward = camera != null
                ? Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up).normalized
                : Vector3.forward;
            if (forward == Vector3.zero)
            {
                forward = Vector3.forward;
            }
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            Vector3 direction = right * input.x + forward * input.y;
            Vector3 motion = direction * (moveSpeed * Time.deltaTime);
            if (direction.sqrMagnitude > 0.001f)
            {
                _visual.rotation = Quaternion.LookRotation(direction);
            }

            Vector3 position = transform.position;
            float margin = 0.2f + _controller.radius;
            float edgeX = GardenWidth * 0.5f - margin;
            float edgeZ = GardenDepth * 0.5f - margin;
            motion.x = Mathf.Clamp(position.x + motion.x, -edgeX, edgeX) - position.x;
            motion.z = Mathf.Clamp(position.z + motion.z, -edgeZ, edgeZ) - position.z;

            if (_controller.isGrounded && _verticalSpeed < 0f)
            {
                _verticalSpeed = -2f;
            }
            _verticalSpeed += Physics.gravity.y * Time.deltaTime;
            motion.y = _verticalSpeed * Time.deltaTime;
            if ((_controller.Move(motion) & CollisionFlags.Above) != 0 && _verticalSpeed > 0f)
            {
                _verticalSpeed = 0f;
            }

            Vector3 feet = transform.position;
            float radius = _controller.radius;
            Vector3 lower = feet + Vector3.up * radius;
            Vector3 upper = feet + Vector3.up * (_controller.height - radius);
            if (feet.y < -2f || Physics.CheckCapsule(lower, upper, radius, HazardMask, QueryTriggerInteraction.Collide))
            {
                _respawnRemaining = RespawnDelay;
                _hud?.PlayFallSound();
                _controller.enabled = false;
                _visual.gameObject.SetActive(false);
                _hud?.ShowTutorialMessage("Pipi kembali ke pintu masuk...");
            }
        }

        private void Respawn()
        {
            transform.position = _spawnPosition;
            _verticalSpeed = 0f;
            ApplySize(PipiSizeMode.Big);
            _controller.enabled = true;
            _visual.gameObject.SetActive(true);
            _hud?.SetSizeMode(PipiSizeMode.Big, instant: true);
            _hud?.SetTutorialStep(Level1TutorialStep.Move);

            Camera camera = Camera.main;
            if (camera != null && camera.TryGetComponent(out Level1CameraFollow follow))
            {
                follow.Recenter();
            }
        }

        private void Jump()
        {
            if (_controller.enabled && _controller.isGrounded && (_hud == null || !_hud.IsPaused))
            {
                _verticalSpeed = Mathf.Sqrt(-2f * Physics.gravity.y * jumpHeight);
                _hud?.PlayJumpSound();
            }
        }

        private void ChangeSize(PipiSizeMode mode)
        {
            if (!_controller.enabled)
            {
                _hud.SetSizeMode(_sizeMode);
                return;
            }

            if (mode == PipiSizeMode.Big && _sizeMode == PipiSizeMode.Small)
            {
                float radius = GetRadius(modelHeight);
                Vector3 feet = transform.position;
                Vector3 bottom = feet + Vector3.up * (radius + 0.025f);
                Vector3 top = feet + Vector3.up * (modelHeight - radius);
                foreach (Collider obstacle in Physics.OverlapCapsule(bottom, top, radius, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (!obstacle.transform.IsChildOf(transform))
                    {
                        _hud.SetSizeMode(_sizeMode);
                        _hud.TriggerTransformBlockedFeedback();
                        return;
                    }
                }
            }
            ApplySize(mode);
        }

        private void ApplySize(PipiSizeMode mode)
        {
            _sizeMode = mode;
            float scale = mode == PipiSizeMode.Big ? 1f : SmallScale;
            float height = modelHeight * scale;
            _controller.radius = GetRadius(height);
            _controller.height = height;
            _controller.center = Vector3.up * (height * 0.5f);
            _controller.skinWidth = Mathf.Max(0.01f, _controller.radius * 0.1f);
            _controller.stepOffset = height * 0.14f;
            _visual.localScale = Vector3.one * scale;
        }

        public static float GetRadius(float height) => height * 0.32f;

        private static Vector2 ReadKeyboard()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard keys = Keyboard.current;
            if (keys == null)
            {
                return Vector2.zero;
            }
            return new Vector2(
                (keys.dKey.isPressed ? 1f : 0f) - (keys.aKey.isPressed ? 1f : 0f),
                (keys.wKey.isPressed ? 1f : 0f) - (keys.sKey.isPressed ? 1f : 0f));
#else
            return new Vector2(
                (Input.GetKey(KeyCode.D) ? 1f : 0f) - (Input.GetKey(KeyCode.A) ? 1f : 0f),
                (Input.GetKey(KeyCode.W) ? 1f : 0f) - (Input.GetKey(KeyCode.S) ? 1f : 0f));
#endif
        }

        private void BuildVisual()
        {
            if (modelPrefab == null)
            {
                return;
            }

            GameObject model = Instantiate(modelPrefab, _visual, false);
            Renderer[] renderers = model.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                return;
            }

            Bounds bounds = renderers[0].bounds;
            foreach (Renderer renderer in renderers)
            {
                bounds.Encapsulate(renderer.bounds);
            }

            if (bounds.size.y <= Mathf.Epsilon)
            {
                return;
            }

            float scale = modelHeight / bounds.size.y;
            Vector3 feet = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            Vector3 offset = _visual.InverseTransformPoint(feet);
            model.transform.localScale *= scale;
            model.transform.localPosition = (model.transform.localPosition - offset) * scale;
        }
    }
}
