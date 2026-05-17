using System.Collections.Generic;
using TruOS.Features.Hardware.UniversalRobots;
using TruOS.Shared.Utilities.Logging;
using UnityEngine;

namespace TruOS.Projects.BMW.Gurney
{
    public partial class Main : MonoBehaviour
    {
        [SerializeField] private URDriver _urDriver;
        [SerializeField] private float _rotationZOffset;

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

        [System.Serializable]
        private struct TCPConfig
        {
            public Transform ItemHandle;
            public Transform TCPPose;
        }
    }
}
