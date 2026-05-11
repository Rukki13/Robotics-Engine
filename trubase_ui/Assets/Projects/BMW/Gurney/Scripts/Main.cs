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

            // Process detected markers
            foreach (var data in markersData)
            {
                Debug.Log($"Marker detected: ID={data.Id} at pixel ({data.PixelX}, {data.PixelY})");
                if (!_arucoMarkers.TryGetValue(data.Id, out ArukoMarker marker))
                {
                    Debug.Log($"New marker detected: ID={data.Id} at pixel ({data.PixelX}, {data.PixelY})");
                    // Create a new marker and parent it to the RawImage
                    Transform newTransform = Instantiate(_arucoPrefab, Vector3.zero, Quaternion.identity);
                    newTransform.localScale = new(_arucoEdgeLength, newTransform.localScale.y, _arucoEdgeLength);
                    newTransform.SetParent(_cameraFeedRect, true);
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

                // Convert pixel coordinates (bottom‑left origin) to local position inside the RawImage
                Vector2 localPos = PixelToLocalPosition(data.PixelX, data.PixelY, imageWidth, imageHeight);
                marker.Transform.SetLocalPositionAndRotation(
                    new(localPos.x, -localPos.y, 0),
                    Quaternion.Euler(-data.RotationDeg, -90f, 90f)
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
        /// Converts pixel coordinates (with origin bottom‑left) to local position
        /// inside the RawImage’s RectTransform, accounting for pivot.
        /// </summary>
        private Vector2 PixelToLocalPosition(float pixelX, float pixelY, float imageW, float imageH)
        {
            // Normalised coordinates (0…1) from bottom‑left
            float normX = pixelX / imageW;
            float normY = pixelY / imageH;

            // Convert to local position based on RectTransform pivot
            float localX = (normX - _cameraFeedRect.pivot.x) * _cameraFeedRect.rect.width;
            float localY = (normY - _cameraFeedRect.pivot.y) * _cameraFeedRect.rect.height;

            return new Vector2(localX, localY);
        }

        private class ArukoMarker
        {
            public Transform Transform;
            public MarkerData Data;
            public int LastSeenFrame;
        }
    }
}