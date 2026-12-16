using PipiLostGarden.UI;
using UnityEngine;

namespace PipiLostGarden
{
    [RequireComponent(typeof(Camera))]
    public sealed class Level1CameraFollow : MonoBehaviour
    {
        [SerializeField] private Transform target;
        private Level1UIManager _hud;
        private Vector3 _focus;
        private static readonly Quaternion Orbit = Quaternion.Euler(38f, 0f, 0f);

        public static void Configure(Camera camera)
        {
            camera.orthographic = false;
            camera.fieldOfView = 50f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = Mathf.Max(camera.farClipPlane, 250f);
        }

        private void OnEnable()
        {
            if (target == null)
            {
                return;
            }

            Configure(GetComponent<Camera>());
            _hud = FindAnyObjectByType<Level1UIManager>();
            Recenter();
            if (_hud != null)
            {
                _hud.OnCameraResetPressed += Recenter;
            }
        }

        private void OnDisable()
        {
            if (_hud != null)
            {
                _hud.OnCameraResetPressed -= Recenter;
                _hud = null;
            }
        }

        private void LateUpdate()
        {
            if (target != null && Time.deltaTime > 0f)
            {
                PositionCamera(1f - Mathf.Exp(-12f * Time.unscaledDeltaTime));
            }
        }

        public void Recenter()
        {
            if (target != null)
            {
                PositionCamera(1f);
            }
        }

        private void PositionCamera(float blend)
        {
            bool small = _hud != null && _hud.CurrentSizeMode == PipiSizeMode.Small;
            _focus = Vector3.Lerp(_focus, target.position + Vector3.up * (small ? 0.8f : 1.15f), blend);
            transform.SetPositionAndRotation(_focus + Orbit * Vector3.back * 11f, Orbit);
        }
    }
}
