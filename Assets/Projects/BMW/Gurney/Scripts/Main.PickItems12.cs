using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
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

        // void Update()
        // {
        //     if (!ComputeBoardCenter(out Vector3 center))
        //         return;

        //     if (!AreAllMarkersPresent())
        //     {
        //         _logger.LogWarning("Cannot compute forward direction: not all markers are present.");
        //         return;
        //     }

        //     _items12Config.ItemHandle.position = center;
        //     Vector3 targetPosition = _items12Config.TCPPose.position;

        //     Marker m1 = _arucoMarkers[1];
        //     Marker m3 = _arucoMarkers[3];
        //     Vector3 forward = m1.Transform.position - m3.Transform.position;
        //     forward = new Vector3(forward.x, 0f, forward.z).normalized;
        //     forward = Quaternion.Euler(0, _rotationZOffset, 0) * forward;

        //     Quaternion yaw = Quaternion.LookRotation(forward, Vector3.up);
        //     Quaternion worldRot = yaw * Quaternion.Euler(0, 180, 0);
        //     Quaternion robotRot = _urDriver.TransformationSpace.InverseTransformRotationCorrected(worldRot);
        //     _worldRotT.rotation = worldRot;
        //     _robotRotT.rotation = robotRot;
        // }

        [ContextMenu("Move to Items 1&2")]
        private async void MoveToItems12() => await PickItems12Async(destroyCancellationToken);

        private async UniTask PickItems12Async(CancellationToken ct)
        {
            Vector3 robotPos;
            Vector3 rotVec;
            Vector3 worldPos;
            Quaternion worldRot;

            if (!_moveViaRegisters)
            {
                _logger.Log("Moving to items 1&2 directly (URScript)...");
                if (!ComputeItems12Pose(out robotPos, out rotVec,
                    out worldPos, out worldRot))
                {
                    _logger.Log("Failed to compute items 1&2 pose. Aborting.");
                    return;
                }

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

            if (!ComputeItems12Pose(out robotPos, out rotVec,
                    out worldPos, out worldRot))
            {
                _logger.Log("Failed to compute items 1&2 pose. Aborting.");
                return;
            }

            _logger.Log("Sending lower & hover poses for items 1&2 via double registers[0..11]...");
            await EnsureIdle(ct);
            WriteHoverPosRegisters(robotPos.x, robotPos.y, robotPos.z - 0.15f, rotVec.x, rotVec.y, rotVec.z);
            WriteLowerPosRegisters(robotPos.x, robotPos.y, robotPos.z, rotVec.x, rotVec.y, rotVec.z);
            WriteCommand(CMD_HANDLE_ITEMS_12);
            await WaitForState(STATE_HANDLING_ITEMS_12, ct);
            _logger.Log("Command received by TP, waiting for TP to complete items 1&2 handling...");
            await WaitForState(STATE_DONE, ct);

            _logger.Log("Items 1&2 pick completed.");
        }

        private async UniTask EnsureAtSearch(CancellationToken ct)
        {
            if (ReadPosition() == POS_SEARCH)
                return;

            await SendCommand(CMD_GO_TO_SEARCH, ct);
            await WaitForState(STATE_DONE, ct);
        }

        private bool ComputeItems12Pose(out Vector3 robotPos, out Vector3 rotVec,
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

            _items12Config.ItemHandle.position = center;
            Vector3 targetPosition = _items12Config.TCPPose.position;

            Marker m1 = _arucoMarkers[1];
            Marker m3 = _arucoMarkers[3];
            Vector3 forward = m3.Transform.position - m1.Transform.position;
            forward = new Vector3(forward.x, 0f, forward.z).normalized;
            forward = Quaternion.Euler(0, _rotationZOffset, 0) * forward;

            Quaternion yaw = Quaternion.LookRotation(forward, Vector3.up);
            worldRot = yaw * Quaternion.Euler(0, 180, 0);
            Quaternion robotRot = _urDriver.TransformationSpace.InverseTransformRotationCorrected(worldRot);
            robotRot = _urDriver.TransformationSpace.InverseTransformRotation(robotRot);

            worldPos = targetPosition;
            robotPos = _urDriver.TransformationSpace.InverseTransformPoint(targetPosition);
            rotVec = _urDriver.QuaternionToURRotation(robotRot);
            return true;
        }

        [ContextMenu("Write Command 0")]
        private void WriteCommandGoSearch()
        {
            WriteCommand(0);
        }

        [ContextMenu("Write Command -1")]
        private void WriteCommandFlush()
        {
            WriteCommand(-1);
        }

        [ContextMenu("Read State")]
        private void PrintState()
        {
            _logger.Log($"Current state: {ReadState()}");
        }

        [ContextMenu("Read Position")]
        private void PrintPosition()
        {
            _logger.Log($"Current position: {ReadPosition()}");
        }
    }
}
