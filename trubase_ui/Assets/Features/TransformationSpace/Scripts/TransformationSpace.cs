using UnityEngine;

namespace TruOS.Features.TransformationSpaces
{
    public class TransformationSpace : MonoBehaviour
    {
        [Header("Inversion")]
        [SerializeField] private Axis _invertedAxis = Axis.None;
        [Header("3D Models")]
        [SerializeField] private Transform _zArrow;
        [SerializeField] private Transform _xArrow;
        [SerializeField] private Transform _yArrow;

        public Axis InvertedAxis
        {
            get => _invertedAxis;
            set
            {
                if (_invertedAxis != value)
                {
                    _invertedAxis = value;
                    UpdateArrows(); // immediate update when changed at runtime
                }
            }
        }

        private Transform _transform;
        private bool _isInitialized = false;

        // Cached directions to avoid unnecessary updates
        private Vector3 _lastRight;
        private Vector3 _lastUp;
        private Vector3 _lastForward;

        // Public properties for corrected axes
        public Vector3 Forward
        {
            get
            {
                TryInit();
                return (_invertedAxis == Axis.Z) ? -_transform.forward : _transform.forward;
            }
        }

        public Vector3 Right
        {
            get
            {
                TryInit();
                return (_invertedAxis == Axis.X) ? -_transform.right : _transform.right;
            }
        }

        public Vector3 Up
        {
            get
            {
                TryInit();
                return (_invertedAxis == Axis.Y) ? -_transform.up : _transform.up;
            }
        }

        public Vector3 TransformPoint(Vector3 localPoint)
        {
            TryInit();
            ApplyInversion(ref localPoint);
            return _transform.TransformPoint(localPoint);
        }

        public Vector3 InverseTransformPoint(Vector3 worldPoint)
        {
            TryInit();
            Vector3 localPoint = _transform.InverseTransformPoint(worldPoint);
            ApplyInversion(ref localPoint);
            return localPoint;
        }

        public Quaternion InverseTransformRotationCorrected(Quaternion rotationInUnityWorld)
        {
            TryInit();
            Quaternion local = Quaternion.Inverse(_transform.rotation) * rotationInUnityWorld;

            if (_invertedAxis == Axis.None)
                return local;

            // Convert handedness by negating the flipped axis component of the rotation axis.
            // Extract axis-angle from the quaternion.
            float angle = 2f * Mathf.Acos(Mathf.Clamp(local.w, -1f, 1f));
            float sinHalf = Mathf.Sin(angle * 0.5f);

            if (sinHalf < 1e-6f)
                return Quaternion.identity;

            float ax = local.x / sinHalf;
            float ay = local.y / sinHalf;
            float az = local.z / sinHalf;

            // Negate the component along the inverted axis to flip handedness
            switch (_invertedAxis)
            {
                case Axis.X: ax = -ax; break;
                case Axis.Y: ay = -ay; break;
                case Axis.Z: az = -az; break;
            }

            float s = Mathf.Sin(angle * 0.5f);
            return new Quaternion(ax * s, ay * s, az * s, Mathf.Cos(angle * 0.5f));
        }

        public Vector3 TransformDirection(Vector3 localDirection)
        {
            TryInit();
            ApplyInversion(ref localDirection);
            return _transform.TransformDirection(localDirection);
        }

        public Quaternion TransformRotation(Quaternion rotationInRobotBase)
        {
            TryInit();
            return _transform.rotation * rotationInRobotBase;
        }

        public Quaternion InverseTransformRotation(Quaternion rotationInUnityWorld)
        {
            TryInit();
            return Quaternion.Inverse(_transform.rotation) * rotationInUnityWorld;
        }

        public Vector3 InverseTransformDirection(Vector3 worldDirection)
        {
            TryInit();
            Vector3 localDirection = _transform.InverseTransformDirection(worldDirection);
            ApplyInversion(ref localDirection);
            return localDirection;
        }

        private void ApplyInversion(ref Vector3 point)
        {
            switch (_invertedAxis)
            {
                case Axis.None:
                    break;
                case Axis.Z:
                    point.z = -point.z;
                    break;
                case Axis.X:
                    point.x = -point.x;
                    break;
                case Axis.Y:
                    point.y = -point.y;
                    break;
            }
        }

        private void Awake() => TryInit();

        private void TryInit()
        {
            if (_isInitialized) return;
            _transform = transform;
            _isInitialized = true;
        }

        private void OnEnable()
        {
            UpdateArrows();
        }

        private void LateUpdate()
        {
            // Check if any corrected direction changed since last frame
            Vector3 currentRight = Right;
            Vector3 currentUp = Up;
            Vector3 currentForward = Forward;

            if (currentRight != _lastRight || currentUp != _lastUp || currentForward != _lastForward)
            {
                UpdateArrows();
                _lastRight = currentRight;
                _lastUp = currentUp;
                _lastForward = currentForward;
            }
        }

        private void UpdateArrows()
        {
            if (_xArrow) _xArrow.forward = Right;
            if (_yArrow) _yArrow.forward = Up;
            if (_zArrow) _zArrow.forward = Forward;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            // Called when script is loaded or a value changes in the inspector
            // Ensures arrows update immediately when inversion is changed in editor.
            UnityEditor.EditorApplication.delayCall += () =>
            {
                if (this) UpdateArrows();
            };
        }

        private void OnDrawGizmosSelected()
        {
            // Optional: also update arrows while moving the transform in edit mode
            // (Gizmos are drawn continuously when selected)
            UpdateArrows();
        }
#endif

        public enum Axis
        {
            None,
            X,   // Flip Right
            Y,   // Flip Up
            Z    // Flip Forward
        }
    }
}