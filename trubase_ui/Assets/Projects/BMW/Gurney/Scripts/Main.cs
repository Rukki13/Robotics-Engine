using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TruOS.Projects.BMW.Gurney
{
    public class Main : MonoBehaviour
    {
        [SerializeField] private ArukoDetectionClient _arucoClient;
        [SerializeField] private RawImage _cameraFeedImage;
        private RectTransform _cameraFeedRect;
        [SerializeField] private Transform _arucoPrefab;
        [Tooltip("The real-world edge length of the Aruco marker in meters")]
        [SerializeField] private float _arucoEdgeLength = 0.45f;

        [Tooltip("Perspective correction scalar. 1 = linear (orthographic). Increase to push edge markers outward, decrease to pull them inward.")]
        [SerializeField] private float _perspectiveCorrection = 1f;

        private readonly Dictionary<int, ArukoMarker> _arucoMarkers = new();
        private int _currentFrame = 0;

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

        private void OnMarkersUpdate(IReadOnlyList<MarkerData> markersData)
        {
            _currentFrame++;

            // Get the texture dimensions (original image resolution)
            Texture tex = _cameraFeedImage.texture;
            float imageWidth = tex.width;
            float imageHeight = tex.height;

            // Resize the camera feed image so the detected marker occupies exactly
            // _arucoEdgeLength world units in both X and Z.
            if (markersData.Count > 0)
                ResizeCameraFeedToMarker(markersData[0], imageWidth, imageHeight);

            // Process detected markers
            foreach (var data in markersData)
            {
                if (!_arucoMarkers.TryGetValue(data.Id, out ArukoMarker marker))
                {
                    // Create a new marker and parent it to the RawImage
                    Transform newTransform = Instantiate(_arucoPrefab, Vector3.zero, Quaternion.identity);
                    newTransform.localScale = new(_arucoEdgeLength, newTransform.localScale.y, _arucoEdgeLength);
                    newTransform.SetParent(transform, true);
                    marker = new ArukoMarker    
                    {
                        Transform = newTransform,
                        Data = data
                    };
                    _arucoMarkers[data.Id] = marker;
                }

                // Update marker data and position
                marker.Data = data;
                marker.LastSeenFrame = _currentFrame;

                // Convert pixel coordinates to world position, then into this transform's local space.
                Vector3 worldPos = PixelToWorldPosition(data.PixelX, data.PixelY, imageWidth, imageHeight);
                marker.Transform.SetLocalPositionAndRotation(
                    transform.InverseTransformPoint(worldPos),
                    Quaternion.Euler(0f, data.RotationDeg, 0f)
                );

                // Ensure the marker is visible
                if (!marker.Transform.gameObject.activeSelf)
                    marker.Transform.gameObject.SetActive(true);
            }

            // Hide markers that were not seen this frame
            foreach (var marker in _arucoMarkers.Values)
            {
                if (marker.LastSeenFrame != _currentFrame && marker.Transform.gameObject.activeSelf)
                    marker.Transform.gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// Resizes _cameraFeedImage so that <paramref name="marker"/>’s pixel footprint
        /// maps to exactly _arucoEdgeLength world units in both X and Z.
        /// Uses SetSizeWithCurrentAnchors so localScale is never touched.
        /// </summary>
        private void ResizeCameraFeedToMarker(MarkerData marker, float imageWidth, float imageHeight)
        {
            if (marker.WidthPx <= 0 || marker.HeightPx <= 0) return;

            // Single scale factor derived from the marker (a known square).
            // Averaging width and height guards against minor per-frame noise.
            float markerSizePx = (marker.WidthPx + marker.HeightPx) * 0.5f;
            float pixelsPerUnit = markerSizePx / _arucoEdgeLength;

            // Apply uniformly so worldW/worldH == texWidth/texHeight (aspect ratio preserved).
            float worldW = imageWidth / pixelsPerUnit;
            float worldH = imageHeight / pixelsPerUnit;

            // lossyScale converts between rect-space units and world-space units.
            Vector3 ls = _cameraFeedRect.lossyScale;
            float rectW = ls.x > 0 ? worldW / ls.x : worldW;
            float rectH = ls.y > 0 ? worldH / ls.y : worldH;

            _cameraFeedRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, rectW);
            _cameraFeedRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, rectH);
        }

        /// <summary>
        /// Converts pixel coordinates (top-left origin, camera space) to a world position
        /// on the image plane. UV deviation from center is scaled by _perspectiveCorrection
        /// to compensate for perspective distortion without needing camera intrinsics.
        /// </summary>
        private Vector3 PixelToWorldPosition(float pixelX, float pixelY, float imageW, float imageH)
        {
            // GetWorldCorners order: [0]=BL, [1]=TL, [2]=TR, [3]=BR
            var corners = new Vector3[4];
            _cameraFeedRect.GetWorldCorners(corners);

            float u = pixelX / imageW;
            float v = pixelY / imageH; // 0=top, 1=bottom in camera/pixel space

            // Scale UV deviation from center — this is the tunable perspective correction.
            u = 0.5f + (u - 0.5f) * _perspectiveCorrection;
            v = 0.5f + (v - 0.5f) * _perspectiveCorrection;

            Vector3 left  = Vector3.Lerp(corners[1], corners[0], v); // TL → BL
            Vector3 right = Vector3.Lerp(corners[2], corners[3], v); // TR → BR
            return Vector3.Lerp(left, right, u);
        }

        void OnDrawGizmos()
        {
            if (_arucoMarkers.Count < 4) return;

            Gizmos.color = Color.green;
            Gizmos.DrawLine(_arucoMarkers[0].Transform.position, _arucoMarkers[2].Transform.position);
            Gizmos.DrawLine(_arucoMarkers[1].Transform.position, _arucoMarkers[3].Transform.position);
        }

        private class ArukoMarker
        {
            public Transform Transform;
            public MarkerData Data;
            public int LastSeenFrame;
        }
    }
}