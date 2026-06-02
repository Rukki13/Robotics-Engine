using UnityEngine;

namespace TruOS.Features.Utilities.Transforms
{
    [ExecuteAlways]
    public class CopyAnotherTransform : MonoBehaviour
    {
        [SerializeField] private Transform _target;
        [SerializeField] private bool _matchPosition;
        [SerializeField] private Vector3 _posOffset;
        [SerializeField] private bool _matchRotation;
        [SerializeField] private Vector3 _rotOffset;
        private Transform _transform;

        void Update()
        {
            if (!_target)
                return;
            if (!_transform)
                _transform = transform;

            if (_matchPosition)
            {
                _transform.position = _target.position + new Vector3(
                    _posOffset.x * _target.right.x + _posOffset.y * _target.up.x + _posOffset.z * _target.forward.x,
                    _posOffset.x * _target.right.y + _posOffset.y * _target.up.y + _posOffset.z * _target.forward.y,
                    _posOffset.x * _target.right.z + _posOffset.y * _target.up.z + _posOffset.z * _target.forward.z
                );
            }

            if (_matchRotation)
            {
                _transform.rotation = _target.rotation * Quaternion.Euler(_rotOffset);
            }
        }
    }
}

