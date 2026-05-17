using System.Threading.Tasks;
using UnityEngine;

namespace TruOS.Projects.BMW.Gurney
{
    public partial class Main
    {
        [Header("Pick Item 4")]
        [SerializeField] private TCPConfig _item4Config;
        [SerializeField] private float _item4RotX = -46.5f;

        [ContextMenu("Move to Item 4")]
        private async Task MoveToItem4()
        {
            if (!ComputeBoardCenter(out Vector3 center))
                return;

            _item4Config.ItemHandle.position = center;
            Vector3 targetPosition = _item4Config.TCPPose.position;

            if (!AreAllMarkersPresent())
            {
                _logger.LogError("Cannot compute forward direction: not all markers are present.");
                return;
            }

            Marker m1 = _arucoMarkers[1];
            Marker m3 = _arucoMarkers[3];
            Vector3 forward = m1.Transform.position - m3.Transform.position;
            forward = new Vector3(forward.x, 0f, forward.z).normalized;
            forward = Quaternion.Euler(0, _rotationZOffset, 0) * forward;

            Quaternion yaw = Quaternion.LookRotation(forward, Vector3.up);
            Quaternion worldRot = yaw * Quaternion.Euler(0, 180, 0);
            // Apply X tilt in world space around UR's X axis before frame conversion
            worldRot = Quaternion.AngleAxis(_item4RotX, _urDriver.TransformationSpace.Right) * worldRot;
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
