using UnityEngine;

namespace TruOS.Features.TransformationSpaces
{
    public class TransformationSpaceChild : MonoBehaviour
    {
        [SerializeField] private TransformationSpace _parentSpace;
        private Transform _transform;
        private bool _isInitialized = false;

        public Vector3 LocalPosition
        {
            get
            {
                if (!_parentSpace)
                    return Vector3.zero;
                TryInit();
                return _parentSpace.InverseTransformPoint(_transform.position);
            }
        }

        private void TryInit()
        {
            if (_isInitialized)
                return;
            _transform = transform;
            _isInitialized = true;
        }
    }
}