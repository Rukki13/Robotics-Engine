using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using TruOS.Features.Hardware.UniversalRobots;
using TruOS.Features.Utilities.Logging;
using UnityEngine;

namespace TruOS.Projects.BMW.Gurney
{
    public partial class Main : MonoBehaviour
    {
        [SerializeField] private URDriver _urDriver;
        [SerializeField] private float _rotationZOffset;

        [Tooltip("When true, Main sends target pose via RTDE registers and lets the TP move the arm. " +
                 "When false, Main moves the arm directly via URScript (interrupts any running TP program).")]
        [SerializeField] private bool _moveViaRegisters = true;

        [Header("Logging")]
        [SerializeField] private MyLogger<Main> _logger;

        private readonly Dictionary<int, Marker> _arucoMarkers = new();

        private enum State
        {
            Idle,
            PickItems12,
            PlaceItems12OnGurney,
            PickItem3,
            PickItem4,
            PlaceItems34OnGurney,
            MoveGurney,
            Done
        }

        private State _currentState = State.Idle;

        private void Awake()
        {
            _cameraFeedRect = _cameraFeedImage.GetComponent<RectTransform>();
            _arucoClient.OnMarkersDetected += OnMarkersUpdate;
        }

        private void OnDestroy()
        {
            if (_arucoClient != null)
                _arucoClient.OnMarkersDetected -= OnMarkersUpdate;
        }

        [ContextMenu("Pick All Items")]
        private async void PickAllItems()
        {
            CancellationToken ct = destroyCancellationToken;

            _logger.Log("=== Starting full pick sequence ===");

            _logger.Log("--- Pick Items 1&2 ---");
            await PickItems12Async(ct);

            _logger.Log("--- Pick Item 3 ---");
            await PickItem3Async(ct);

            _logger.Log("--- Pick Item 4 ---");
            await PickItem4Async(ct);

            _logger.Log("=== All items picked ===");
        }

        [System.Serializable]
        private struct TCPConfig
        {
            public Transform ItemHandle;
            public Transform TCPPose;
        }
    }
}
