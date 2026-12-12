using PipiLostGarden.UI;
using UnityEngine;

namespace PipiLostGarden
{
    [RequireComponent(typeof(Camera))]
    public sealed class Level1CameraFollow : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField, Min(1f)] private float followDistance = 14f;
        [SerializeField, Min(1f)] private float orthographicSize = 6.5f;
        [SerializeField, Min(0.01f)] private float smoothTime = 0.22f;

        private Level1UIManager _hud;
        private Vector3 _followOffset;
        private Vector3 _velocity;

        private Vector3 FollowPosition => target.position + _followOffset;

        private void Awake()
        {
            _followOffset = -transform.forward * followDistance + Vector3.up * 0.7f;
        }

        private void OnEnable()
        {
            if (target == null)
            {
                return;
            }

            GetComponent<Camera>().orthographicSize = orthographicSize;
            Recenter();

            _hud = FindAnyObjectByType<Level1UIManager>();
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
                transform.position = Vector3.SmoothDamp(transform.position, FollowPosition, ref _velocity, smoothTime);
            }
        }

        public void Recenter()
        {
            if (target != null)
            {
                _velocity = Vector3.zero;
                transform.position = FollowPosition;
            }
        }
    }
}
