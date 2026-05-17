using UnityEngine;

namespace TruOS.Projects.BMW.Gurney
{
    public partial class Main
    {
        [Header("Pick Items 1 & 2")]
        [SerializeField] private TCPConfig _items12Config;

        [SerializeField] private Transform _palletDirectionT;
        [SerializeField] private Transform _tcpDirectionT;

        [SerializeField] private Transform _worldRotT;
        [SerializeField] private Transform _robotRotT;
        void Update()
        {
            if (!ComputeBoardCenter(out Vector3 center))
                return;

            if (!AreAllMarkersPresent())
            {
                _logger.LogWarning("Cannot compute forward direction: not all markers are present.");
                return;
            }

            _items12Config.ItemHandle.position = center;
            Vector3 targetPosition = _items12Config.TCPPose.position;

            Marker m1 = _arucoMarkers[1];
            Marker m3 = _arucoMarkers[3];
            Vector3 forward = m1.Transform.position - m3.Transform.position;
            forward = new Vector3(forward.x, 0f, forward.z).normalized;
            // Rotate forward by _zRotationOffset around Y axis
            forward = Quaternion.Euler(0, _rotationZOffset, 0) * forward;

            Quaternion yaw = Quaternion.LookRotation(forward, Vector3.up);
            Quaternion worldRot = yaw * Quaternion.Euler(0, 180, 0);
            Quaternion robotRot = _urDriver.TransformationSpace.InverseTransformRotationCorrected(worldRot);
            _worldRotT.rotation = worldRot;
            _robotRotT.rotation = robotRot;
        }

        [ContextMenu("Move to Items 1&2")]
        private void MoveToItems12()
        {
            if (!ComputeBoardCenter(out Vector3 center))
                return;

            if (!AreAllMarkersPresent())
            {
                _logger.LogWarning("Cannot compute forward direction: not all markers are present.");
                return;
            }

            _items12Config.ItemHandle.position = center;
            Vector3 targetPosition = _items12Config.TCPPose.position;

            Marker m1 = _arucoMarkers[1];
            Marker m3 = _arucoMarkers[3];
            Vector3 forward = m1.Transform.position - m3.Transform.position;
            forward = new Vector3(forward.x, 0f, forward.z).normalized;
            forward = Quaternion.Euler(0, _rotationZOffset, 0) * forward;

            Quaternion yaw = Quaternion.LookRotation(forward, Vector3.up);
            Quaternion worldRot = yaw * Quaternion.Euler(0, 180, 0);
            Quaternion robotRot = _urDriver.TransformationSpace.InverseTransformRotationCorrected(worldRot);
            robotRot = _urDriver.TransformationSpace.InverseTransformRotation(robotRot);

            Vector3 robotPos = _urDriver.TransformationSpace.InverseTransformPoint(targetPosition);
            Vector3 rotVec = _urDriver.QuaternionToURRotation(robotRot);

            _urDriver.UrControl.MoveL_BaseSpace(robotPos.x, robotPos.y, robotPos.z,
                                                rotVec.x, rotVec.y, rotVec.z,
                                                0.1f, 0.1f);
        }
    }
}
