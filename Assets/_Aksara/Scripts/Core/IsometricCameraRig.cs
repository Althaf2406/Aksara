using UnityEngine;

namespace Aksara.Core
{
    public class IsometricCameraRig : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private Transform target;

        [Header("Follow Settings")]
        [SerializeField] private float smoothTime = 0.14f;
        [SerializeField] private Vector3 lookOffset = new Vector3(0f, 1.0f, 0f);
        [SerializeField] private float distance = 18f;
        [SerializeField] private Vector3 cameraEuler = new Vector3(48f, 45f, 0f);
        [SerializeField] private float fieldOfView = 30f;

        private Vector3 _velocity;
        private Camera _cam;

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
            if (target != null)
            {
                SnapToTarget();
            }
        }

        private void Awake()
        {
            _cam = GetComponentInChildren<Camera>();
            ApplyCameraSettings();
        }

        private void Start()
        {
            if (target != null)
            {
                SnapToTarget();
            }
        }

        private void LateUpdate()
        {
            if (target == null) return;

            Vector3 desiredPosition = ComputeDesiredPosition();
            transform.position = Vector3.SmoothDamp(transform.position, desiredPosition, ref _velocity, smoothTime);
        }

        public void ApplyCameraSettings()
        {
            transform.rotation = Quaternion.Euler(cameraEuler);
            if (_cam == null) _cam = GetComponentInChildren<Camera>();
            if (_cam != null)
            {
                _cam.orthographic = false;
                _cam.fieldOfView = fieldOfView;
                _cam.transform.localPosition = Vector3.zero;
                _cam.transform.localRotation = Quaternion.identity;
            }
        }

        public void SnapToTarget()
        {
            ApplyCameraSettings();
            if (target != null)
            {
                transform.position = ComputeDesiredPosition();
                _velocity = Vector3.zero;
            }
        }

        private Vector3 ComputeDesiredPosition()
        {
            Quaternion rot = Quaternion.Euler(cameraEuler);
            Vector3 forward = rot * Vector3.forward;
            return (target.position + lookOffset) - forward * distance;
        }
    }
}
