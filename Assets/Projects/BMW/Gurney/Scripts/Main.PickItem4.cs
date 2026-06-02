using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace TruOS.Projects.BMW.Gurney
{
    public partial class Main
    {
        [Header("Pick Item 4")]
        [SerializeField] private TCPConfig _item4Config;
        [SerializeField] private float _item4RotX = -46.5f;

        [ContextMenu("Move to Item 4")]
        private async void MoveToItem4() => await PickItem4Async(destroyCancellationToken);

        private async UniTask PickItem4Async(CancellationToken ct)
        {
            Vector3 robotPos, rotVec, worldPos;
            Quaternion worldRot;
            if (!_moveViaRegisters)
            {
                if (!ComputeItem4Pose(out robotPos, out rotVec,
                   out worldPos, out worldRot))
                {
                    _logger.Log("Failed to compute item 4 pose. Aborting.");
                    return;
                }
                
                _logger.Log("Moving to item 4 directly (URScript)...");
                _urDriver.UrControl.MoveL_BaseSpace(
                    robotPos.x, robotPos.y, robotPos.z,
                    rotVec.x, rotVec.y, rotVec.z,
                    0.1f, 0.1f);
                return;
            }

            _logger.Log("Ensuring robot is at search position..");
            await EnsureAtSearch(ct);

            _logger.Log("Robot at search, waiting 2s for detection..");
            await Task.Delay(2000, ct);

            if (!ComputeItem4Pose(out robotPos, out rotVec,
                    out worldPos, out worldRot))
            {
                _logger.Log("Failed to compute item 4 pose. Aborting.");
                return;
            }

            _logger.Log("Sending position & handle command for item 4 via registers...");
            await EnsureIdle(ct);
            WriteHoverPosRegisters(robotPos.x, robotPos.y, robotPos.z - 0.23f, rotVec.x, rotVec.y, rotVec.z);
            WriteLowerPosRegisters(robotPos.x, robotPos.y, robotPos.z, rotVec.x, rotVec.y, rotVec.z);
            WriteCommand(CMD_HANDLE_ITEM_4);
            await WaitForState(STATE_HANDLING_ITEM_4, ct);
            _logger.Log("Command received by TP, waiting for TP to complete item 4 handling...");
            await WaitForState(STATE_DONE, ct);

            _logger.Log("Item 4 pick completed.");
        }

        private bool ComputeItem4Pose(out Vector3 robotPos, out Vector3 rotVec,
            out Vector3 worldPos, out Quaternion worldRot)
        {
            robotPos = default;
            rotVec = default;
            worldPos = default;
            worldRot = default;

            if (!ComputeBoardCenter(out Vector3 center))
            {
                _logger.LogWarning("Cannot compute board center.");
                return false;
            }

            if (!AreAllMarkersPresent())
            {
                _logger.LogWarning("Cannot compute forward direction: not all markers are present.");
                return false;
            }

            _item4Config.ItemHandle.position = center;
            Vector3 targetPosition = _item4Config.TCPPose.position;

            Marker m1 = _arucoMarkers[1];
            Marker m3 = _arucoMarkers[3];
            Vector3 forward = m3.Transform.position - m1.Transform.position;
            forward = new Vector3(forward.x, 0f, forward.z).normalized;
            forward = Quaternion.Euler(0, _rotationZOffset, 0) * forward;

            Quaternion yaw = Quaternion.LookRotation(forward, Vector3.up);
            worldRot = yaw * Quaternion.Euler(0, 180, 0);
            worldRot = Quaternion.AngleAxis(_item4RotX, _urDriver.TransformationSpace.Right) * worldRot;
            Quaternion robotRot = _urDriver.TransformationSpace.InverseTransformRotationCorrected(worldRot);
            robotRot = _urDriver.TransformationSpace.InverseTransformRotation(robotRot);

            worldPos = targetPosition;
            robotPos = _urDriver.TransformationSpace.InverseTransformPoint(targetPosition);
            rotVec = _urDriver.QuaternionToURRotation(robotRot);
            return true;
        }
    }
}
