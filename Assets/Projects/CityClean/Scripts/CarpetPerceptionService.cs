using System;
using System.Collections.Concurrent;
using System.Threading;
using UnityEngine;

namespace TruOS.Projects.CityClean
{
    /// <summary>
    /// Drives the two carpet-perception detection servers and surfaces their
    /// results on the Unity main thread:
    ///   * CarpetClient  -> side-view grab-furrow ("CRPT", port 9879)
    ///   * TopViewClient -> top-view fold-crease  ("TPVW", port 9880)
    ///
    /// The servers are request/response (they never push), so this polls them on a
    /// fixed interval. Each server gets its own background thread that runs the
    /// blocking socket call; results are marshalled back to the main thread via a
    /// queue drained in Update() (the same pattern as HandEyePhaseACalibrator), so
    /// the event handlers run on the main thread and may touch Unity objects.
    ///
    /// Assign the point-cloud providers with something that returns the latest cloud
    /// in the CAMERA frame, metres — the frame the Python detectors were tuned on.
    /// Do NOT pass Unity world-space points unless the camera sits at the origin.
    /// Providers are invoked on the MAIN thread (safe to read Unity components).
    /// </summary>
    public class CarpetPerceptionService : MonoBehaviour
    {
        [Header("Server")]
        [SerializeField] private string _host = "127.0.0.1";
        [SerializeField] private int _carpetPort = 9879;
        [SerializeField] private int _topViewPort = 9880;

        [Header("Polling")]
        [SerializeField] private bool _pollCarpet = true;
        [SerializeField] private bool _pollTopView = true;
        [Tooltip("Seconds between detection requests for each enabled server.")]
        [SerializeField, Min(0.05f)] private float _pollInterval = 0.5f;

        /// <summary>Latest side-view cloud (CAMERA frame, metres). Return null/empty to skip a tick.</summary>
        public Func<Vector3[]> CarpetPointCloudProvider;

        /// <summary>Latest top-view cloud (CAMERA frame, metres). Return null/empty to skip a tick.</summary>
        public Func<Vector3[]> TopViewPointCloudProvider;

        /// <summary>Fired on the main thread with each side-view furrow result.</summary>
        public event Action<CarpetFurrowDto> FurrowDetected;

        /// <summary>Fired on the main thread with each top-view crease result.</summary>
        public event Action<TopViewDto> CreaseDetected;

        /// <summary>Fired on the main thread when a detection round fails.</summary>
        public event Action<string> DetectionFailed;

        private readonly ConcurrentQueue<Action> _mainThreadActions = new();

        private CloudMailbox _carpetMail;
        private CloudMailbox _topViewMail;
        private Thread _carpetThread;
        private Thread _topViewThread;

        private float _nextCarpetPoll;
        private float _nextTopViewPoll;

        private void OnEnable()
        {
            _nextCarpetPoll = 0f;
            _nextTopViewPoll = 0f;

            if (_pollCarpet)
            {
                _carpetMail = new CloudMailbox();
                _carpetThread = new Thread(CarpetWorker) { IsBackground = true, Name = "CarpetDetect" };
                _carpetThread.Start();
            }
            if (_pollTopView)
            {
                _topViewMail = new CloudMailbox();
                _topViewThread = new Thread(TopViewWorker) { IsBackground = true, Name = "TopViewDetect" };
                _topViewThread.Start();
            }
        }

        private void OnDisable()
        {
            _carpetMail?.Stop();
            _topViewMail?.Stop();
            _carpetThread?.Join(500);
            _topViewThread?.Join(500);
            _carpetThread = _topViewThread = null;
            _carpetMail = _topViewMail = null;

            // Drop any results that arrived after the last Update so they don't leak
            // into the next enable.
            while (_mainThreadActions.TryDequeue(out _)) { }
        }

        private void Update()
        {
            // Marshal worker results onto the main thread.
            while (_mainThreadActions.TryDequeue(out Action action))
                action();

            float now = Time.time;
            if (_pollCarpet && now >= _nextCarpetPoll)
            {
                _nextCarpetPoll = now + _pollInterval;
                Vector3[] cloud = CarpetPointCloudProvider?.Invoke();   // main thread
                if (cloud != null && cloud.Length > 0) _carpetMail?.Submit(cloud);
            }
            if (_pollTopView && now >= _nextTopViewPoll)
            {
                _nextTopViewPoll = now + _pollInterval;
                Vector3[] cloud = TopViewPointCloudProvider?.Invoke();  // main thread
                if (cloud != null && cloud.Length > 0) _topViewMail?.Submit(cloud);
            }
        }

        private void Post(Action a) => _mainThreadActions.Enqueue(a);

        // ── workers (background threads) ───────────────────────────────────

        private void CarpetWorker()
        {
            using var client = new CarpetClient(_host, _carpetPort);
            while (_carpetMail.Take(out Vector3[] cloud))
            {
                try
                {
                    CarpetFurrowDto dto = client.Detect(cloud);
                    Post(() => FurrowDetected?.Invoke(dto));
                }
                catch (Exception e)
                {
                    client.Close();   // force reconnect on the next request
                    Post(() => DetectionFailed?.Invoke($"Carpet: {e.Message}"));
                }
            }
        }

        private void TopViewWorker()
        {
            using var client = new TopViewClient(_host, _topViewPort);
            while (_topViewMail.Take(out Vector3[] cloud))
            {
                try
                {
                    TopViewDto dto = client.Detect(cloud);
                    Post(() => CreaseDetected?.Invoke(dto));
                }
                catch (Exception e)
                {
                    client.Close();   // force reconnect on the next request
                    Post(() => DetectionFailed?.Invoke($"TopView: {e.Message}"));
                }
            }
        }

        /// <summary>
        /// Single-slot, latest-wins handoff from the main thread to a worker. If a
        /// detection is still running when a new cloud arrives, the pending cloud is
        /// simply overwritten — the worker always processes the most recent frame and
        /// we never build a backlog of stale clouds.
        /// </summary>
        private sealed class CloudMailbox
        {
            private readonly object _gate = new();
            private readonly AutoResetEvent _ready = new(false);
            private Vector3[] _cloud;
            private volatile bool _alive = true;

            public void Submit(Vector3[] cloud)
            {
                lock (_gate) _cloud = cloud;
                _ready.Set();
            }

            /// <returns>false once the mailbox has been stopped.</returns>
            public bool Take(out Vector3[] cloud)
            {
                while (_alive)
                {
                    _ready.WaitOne();
                    if (!_alive) break;
                    lock (_gate) { cloud = _cloud; _cloud = null; }
                    if (cloud != null) return true;
                }
                cloud = null;
                return false;
            }

            public void Stop()
            {
                _alive = false;
                _ready.Set();
            }
        }
    }
}
