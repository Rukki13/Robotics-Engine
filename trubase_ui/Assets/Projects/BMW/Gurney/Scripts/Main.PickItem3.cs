using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace TruOS.Projects.BMW.Gurney
{
    public partial class Main
    {
        [Header("Pick Item 3")]
        [SerializeField] private TCPConfig _item3Config;
        [SerializeField] private float _item3RotX = -46.5f;

        [ContextMenu("Move to Item 3")]
        private async void MoveToItem3() => await PickItem3Async(destroyCancellationToken);

        private async UniTask PickItem3Async(CancellationToken ct)
        {
            _logger.Log("Ensuring robot is at search position..");
            await EnsureAtSearch(ct);

            _logger.Log("Robot at search, waiting 2s for detection..");
            await Task.Delay(2000, ct);

            if (!ComputeItem3Pose(out Vector3 robotPos, out Vector3 rotVec,
                    out Vector3 worldPos, out Quaternion worldRot))
            {
                _logger.Log("Failed to compute item 3 pose. Aborting.");
                return;
            }

            if (_moveViaRegisters)
            {
                _logger.Log("Sending position & handle command for item 3 via registers...");
                await EnsureIdle(ct);
                WriteHoverPosRegisters(robotPos.x, robotPos.y, robotPos.z, rotVec.x, rotVec.y, rotVec.z);
                WriteLowerPosRegisters(robotPos.x, robotPos.y, robotPos.z, rotVec.x, rotVec.y, rotVec.z);
                WriteCommand(CMD_HANDLE_ITEM_3);
                await WaitForState(STATE_HANDLING_ITEM_3, ct);
                _logger.Log("Command received by TP, waiting for TP to complete item 3 handling...");
                await WaitForState(STATE_DONE, ct);
            }
            else
            {
                _logger.Log("Moving to item 3 directly (URScript)...");
                _urDriver.UrControl.MoveL_BaseSpace(
                    robotPos.x, robotPos.y, robotPos.z,
                    rotVec.x, rotVec.y, rotVec.z,
                    0.1f, 0.1f);

                await _urDriver.WaitForTCPAtTarget(worldPos, worldRot, ct: ct);
                _logger.Log("Arm reached item 3 position.");

                _logger.Log("Sending handle command for item 3...");
                await SendCommand(CMD_HANDLE_ITEM_3, ct);
                _logger.Log("Waiting for TP to complete item 3 handling...");
                await WaitForState(STATE_DONE, ct);
            }

            _logger.Log("Item 3 pick completed.");
        }

        private bool ComputeItem3Pose(out Vector3 robotPos, out Vector3 rotVec,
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

            _item3Config.ItemHandle.position = center;
            Vector3 targetPosition = _item3Config.TCPPose.position;

            Marker m1 = _arucoMarkers[1];
            Marker m3 = _arucoMarkers[3];
            Vector3 forward = m3.Transform.position - m1.Transform.position;
            forward = new Vector3(forward.x, 0f, forward.z).normalized;
            forward = Quaternion.Euler(0, _rotationZOffset, 0) * forward;

            Quaternion yaw = Quaternion.LookRotation(forward, Vector3.up);
            worldRot = yaw * Quaternion.Euler(0, 180, 0);
            worldRot = Quaternion.AngleAxis(_item3RotX, _urDriver.TransformationSpace.Right) * worldRot;
            Quaternion robotRot = _urDriver.TransformationSpace.InverseTransformRotationCorrected(worldRot);
            robotRot = _urDriver.TransformationSpace.InverseTransformRotation(robotRot);

            worldPos = targetPosition;
            robotPos = _urDriver.TransformationSpace.InverseTransformPoint(targetPosition);
            rotVec = _urDriver.QuaternionToURRotation(robotRot);
            return true;
        }
    }
}
