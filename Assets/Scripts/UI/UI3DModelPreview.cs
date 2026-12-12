using UnityEngine;
using UnityEngine.UI;

namespace PipiLostGarden.UI
{
    /// <summary>
    /// Renders a 3D asset prefab inside an isolated offscreen stage onto a UI RawImage via RenderTexture.
    /// Falls back cleanly to a 2D Graphic if the 3D asset has no renderable geometry (e.g. unpulled LFS pointer).
    /// </summary>
    [RequireComponent(typeof(RawImage))]
    public class UI3DModelPreview : MonoBehaviour
    {
        private const int StageLayer = 8; // UI Model Preview in TagManager.asset
        public const int StageCullingMask = 1 << StageLayer;
        private const uint StageLightingMask = 1u << 1;

        [Header("3D Asset Source")]
        [SerializeField] private GameObject modelPrefab;
        [SerializeField] private Graphic fallbackGraphic;

        [Header("Stage & Framing")]
        [SerializeField] private int textureSize = 256;
        [SerializeField] private Vector3 modelRotationOffset = new Vector3(12f, -25f, 0f);
        [SerializeField] private float framingPadding = 1.35f;
        [SerializeField] private float spinDegreesPerSecond = 28f;
        [SerializeField] private float bobAmplitude = 0.04f;
        [SerializeField] private float bobFrequency = 1.6f;

        [Header("Dynamic Scale (for Pipi Small/Big preview)")]
        [SerializeField] private float baseUniformScale = 1f;
        [SerializeField] private float scaleSmoothSpeed = 10f;

        private static int _nextStageIndex;

        private RawImage _rawImage;
        private RenderTexture _renderTexture;
        private GameObject _stageRoot;
        private GameObject _modelPivot;
        private GameObject _instance;
        private Camera _previewCamera;
        private float _targetScaleMultiplier = 1f;
        private float _currentScaleMultiplier = 1f;
        private Vector3 _normalizedBaseScale = Vector3.one;
        private Vector3 _pivotRestPosition;
        private bool _hasValidGeometry;

        private void Awake()
        {
            _rawImage = GetComponent<RawImage>();
        }

        private void Start()
        {
            BuildStage();
        }

        private void OnEnable()
        {
            if (_stageRoot != null)
            {
                _stageRoot.SetActive(true);
            }
        }

        private void OnDisable()
        {
            if (_stageRoot != null)
            {
                _stageRoot.SetActive(false);
            }
        }

        private void Update()
        {
            if (!_hasValidGeometry || _modelPivot == null)
            {
                return;
            }

            if (Mathf.Abs(spinDegreesPerSecond) > 0.01f)
            {
                _modelPivot.transform.Rotate(Vector3.up, spinDegreesPerSecond * Time.unscaledDeltaTime, Space.World);
            }

            if (bobAmplitude > 0.0001f)
            {
                float offsetY = Mathf.Sin(Time.unscaledTime * bobFrequency) * bobAmplitude;
                _modelPivot.transform.localPosition = _pivotRestPosition + new Vector3(0f, offsetY, 0f);
            }

            _currentScaleMultiplier = Mathf.Lerp(
                _currentScaleMultiplier,
                _targetScaleMultiplier,
                Time.unscaledDeltaTime * scaleSmoothSpeed);
            _modelPivot.transform.localScale = _normalizedBaseScale * _currentScaleMultiplier;
        }

        private void OnDestroy()
        {
            ReleaseStage();
        }

        private void ReleaseStage()
        {
            _hasValidGeometry = false;
            if (_rawImage != null)
            {
                _rawImage.texture = null;
            }

            if (_stageRoot != null)
            {
                _stageRoot.SetActive(false);
                Destroy(_stageRoot);
                _stageRoot = null;
            }

            if (_renderTexture != null)
            {
                _renderTexture.Release();
                Destroy(_renderTexture);
                _renderTexture = null;
            }
        }

        /// <summary>
        /// Smoothly scales the 3D preview (used by Transform button to show Pipi Small vs Big).
        /// </summary>
        public void SetPreviewScaleMultiplier(float multiplier)
        {
            _targetScaleMultiplier = Mathf.Clamp(multiplier, 0.35f, 1.35f);
        }

        public void SetModelPrefab(GameObject prefab)
        {
            modelPrefab = prefab;
            if (Application.isPlaying && _stageRoot != null)
            {
                ReleaseStage();
                BuildStage();
                if (!isActiveAndEnabled && _stageRoot != null)
                {
                    _stageRoot.SetActive(false);
                }
            }
        }

        private void BuildStage()
        {
            if (modelPrefab == null)
            {
                ActivateFallback();
                return;
            }

            int stageIdx = _nextStageIndex++;
            _stageRoot = new GameObject($"UI3DStage_{gameObject.name}_{stageIdx}");
            _stageRoot.transform.position = new Vector3(stageIdx * 30f, -600f, 0f);

            _modelPivot = new GameObject("ModelPivot");
            _modelPivot.transform.SetParent(_stageRoot.transform, false);

            _instance = Instantiate(modelPrefab, _modelPivot.transform);
            _instance.transform.localPosition = Vector3.zero;
            _instance.transform.localRotation = Quaternion.identity;

            foreach (Transform node in _instance.GetComponentsInChildren<Transform>(true))
            {
                node.gameObject.layer = StageLayer;
            }
            foreach (Renderer renderer in _instance.GetComponentsInChildren<Renderer>(true))
            {
                renderer.renderingLayerMask = StageLightingMask;
            }

            foreach (Collider col in _instance.GetComponentsInChildren<Collider>(true))
            {
                Destroy(col);
            }

            if (!TryComputeCombinedBounds(_instance, out Bounds bounds))
            {
                Destroy(_stageRoot);
                _stageRoot = null;
                ActivateFallback();
                return;
            }

            _hasValidGeometry = true;
            if (fallbackGraphic != null)
            {
                fallbackGraphic.enabled = false;
            }

            // Measure the center in the unscaled pivot space before normalizing the model.
            Vector3 localCenter = _modelPivot.transform.InverseTransformPoint(bounds.center);
            float maxExtent = Mathf.Max(0.01f, Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z));
            float normFactor = (1.25f / maxExtent) * baseUniformScale;
            _normalizedBaseScale = Vector3.one * normFactor;
            _modelPivot.transform.localScale = _normalizedBaseScale * _currentScaleMultiplier;

            // Center the mesh bounds at the pivot origin so spin rotates cleanly around visual center.
            _instance.transform.localPosition = -localCenter;
            _pivotRestPosition = Vector3.zero;
            _modelPivot.transform.localRotation = Quaternion.Euler(modelRotationOffset);

            // Dedicated soft key + fill lights for pastel readability.
            CreateStageLight("KeyLight", new Vector3(0.9f, 1.4f, 1.4f), new Color(1f, 0.97f, 0.92f), 3f);
            CreateStageLight("FillLight", new Vector3(-1.2f, 0.6f, 0.8f), new Color(0.85f, 0.92f, 1f), 1.5f);

            GameObject camObj = new GameObject("PreviewCamera");
            camObj.transform.SetParent(_stageRoot.transform, false);
            camObj.transform.localPosition = new Vector3(0f, 0.08f, 2.4f * framingPadding);
            camObj.transform.LookAt(_modelPivot.transform.position);

            _previewCamera = camObj.AddComponent<Camera>();
            _previewCamera.clearFlags = CameraClearFlags.SolidColor;
            _previewCamera.backgroundColor = new Color(0f, 0f, 0f, 0f);
            _previewCamera.fieldOfView = 30f;
            _previewCamera.nearClipPlane = 0.05f;
            _previewCamera.farClipPlane = 20f;
            _previewCamera.allowHDR = false;
            _previewCamera.cullingMask = StageCullingMask;

            _renderTexture = new RenderTexture(textureSize, textureSize, 16, RenderTextureFormat.ARGB32)
            {
                antiAliasing = 2
            };
            _renderTexture.Create();
            _previewCamera.targetTexture = _renderTexture;

            _rawImage.enabled = true;
            _rawImage.texture = _renderTexture;
            _rawImage.color = Color.white;
        }

        private void CreateStageLight(string lightName, Vector3 localPos, Color color, float intensity)
        {
            GameObject lightObj = new GameObject(lightName);
            lightObj.transform.SetParent(_stageRoot.transform, false);
            lightObj.transform.localPosition = localPos;
            Light l = lightObj.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = 5f;
            l.cullingMask = StageCullingMask;
            l.renderingLayerMask = (int)StageLightingMask;
            l.color = color;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
        }

        private void ActivateFallback()
        {
            _hasValidGeometry = false;
            if (_rawImage != null)
            {
                _rawImage.enabled = false;
            }
            if (fallbackGraphic != null)
            {
                fallbackGraphic.enabled = true;
            }
        }

        private static bool TryComputeCombinedBounds(GameObject root, out Bounds combined)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            bool initialized = false;
            combined = new Bounds(root.transform.position, Vector3.zero);

            foreach (Renderer r in renderers)
            {
                if (r.bounds.size.sqrMagnitude <= 0.000001f)
                {
                    continue;
                }

                if (!initialized)
                {
                    combined = r.bounds;
                    initialized = true;
                }
                else
                {
                    combined.Encapsulate(r.bounds);
                }
            }

            return initialized;
        }
    }
}
