using System.Collections.Generic;
using TruOS.Features.ComputerVision.Markers;
using TruOS.Features.Hardware.UniversalRobots;
using TruOS.Shared.Utilities.Logging;
using UnityEngine;
using UnityEngine.UI;

namespace TruOS.Projects.BMW.Gurney
{
    public class Main : MonoBehaviour
    {
        [SerializeField] private MarkerDetectionClient _arucoClient;
        [SerializeField] private RawImage _cameraFeedImage;
        private RectTransform _cameraFeedRect;
        [SerializeField] private Transform _arucoPrefab;
        [Tooltip("The real-world edge length of the Aruco marker in meters")]
        [SerializeField] private float _arucoEdgeLength = 0.45f;

        [Tooltip("Perspective correction scalar. 1 = linear (orthographic). Increase to push edge markers outward, decrease to pull them inward.")]
        [SerializeField] private float _perspectiveCorrection = 1f;
        [SerializeField] private URDriver _urDriver;
        [SerializeField] private float _totalDistances;

        [Header("Lens Distortion Calibration")]
        [Tooltip("Enable lens distortion correction using calibrated coefficients")]
        [SerializeField] private bool _useLensCalibration = true;
        [Tooltip("Focal length in pixels (horizontal)")]
        [SerializeField] private float _fx = 2063.77579f;
        [Tooltip("Focal length in pixels (vertical)")]
        [SerializeField] private float _fy = 2063.80665f;
        [Tooltip("Principal point x (pixels)")]
        [SerializeField] private float _cx = 905.438023f;
        [Tooltip("Principal point y (pixels)")]
        [SerializeField] private float _cy = 646.763825f;
        [Tooltip("Radial distortion k1")]
        [SerializeField] private float _k1 = -0.28361579f;
        [Tooltip("Radial distortion k2")]
        [SerializeField] private float _k2 = 0.23617063f;
        [Tooltip("Tangential distortion p1")]
        [SerializeField] private float _p1 = -0.00363962f;
        [Tooltip("Tangential distortion p2")]
        [SerializeField] private float _p2 = 0.00983973f;
        [Tooltip("Radial distortion k3")]
        [SerializeField] private float _k3 = -0.26151587f;

        [Header("Logging")]
        [SerializeField] private MyLogger<Main> _logger;

        private readonly Dictionary<int, Marker> _arucoMarkers = new();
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

            if (markersData.Count > 0)
            {
                float avgMarkerSizePx = ComputeAverageMarkerSizePx(markersData);
                ResizeCameraFeedToMarker(avgMarkerSizePx, imageWidth, imageHeight);
            }

            // Process detected markers
            foreach (var data in markersData)
            {
                if (!_arucoMarkers.TryGetValue(data.Id, out Marker marker))
                {
                    Transform newTransform = Instantiate(_arucoPrefab, Vector3.zero, Quaternion.identity);
                    newTransform.localScale = new(_arucoEdgeLength, newTransform.localScale.y, _arucoEdgeLength);
                    newTransform.SetParent(transform, true);
                    marker = new Marker
                    {
                        Transform = newTransform,
                        Data = data
                    };
                    _arucoMarkers[data.Id] = marker;
                }

                marker.Data = data;
                marker.LastSeenFrame = _currentFrame;

                Vector3 worldPos = PixelToWorldPosition(data.PixelX, data.PixelY, imageWidth, imageHeight);
                marker.Transform.SetLocalPositionAndRotation(
                    transform.InverseTransformPoint(worldPos),
                    Quaternion.Euler(0f, data.RotationDeg, 0f)
                );

                if (!marker.Transform.gameObject.activeSelf)
                    marker.Transform.gameObject.SetActive(true);
            }

            foreach (var marker in _arucoMarkers.Values)
            {
                if (marker.LastSeenFrame != _currentFrame && marker.Transform.gameObject.activeSelf)
                    marker.Transform.gameObject.SetActive(false);
            }

            // Calculate the total distances if all markers are present
            if (_arucoMarkers.Count >= 8 &&
                _arucoMarkers.TryGetValue(0, out var m0) &&
                _arucoMarkers.TryGetValue(1, out var m1) &&
                _arucoMarkers.TryGetValue(2, out var m2) &&
                _arucoMarkers.TryGetValue(3, out var m3) &&
                _arucoMarkers.TryGetValue(5, out var m5) &&
                _arucoMarkers.TryGetValue(6, out var m6) &&
                _arucoMarkers.TryGetValue(7, out var m7) &&
                _arucoMarkers.TryGetValue(8, out var m8))
            {
                float d01 = Vector3.Distance(m0.Transform.position, m1.Transform.position);
                float d12 = Vector3.Distance(m1.Transform.position, m2.Transform.position);
                float d23 = Vector3.Distance(m2.Transform.position, m3.Transform.position);
                float d35 = Vector3.Distance(m3.Transform.position, m5.Transform.position);
                float d56 = Vector3.Distance(m5.Transform.position, m6.Transform.position);
                float d67 = Vector3.Distance(m6.Transform.position, m7.Transform.position);
                float d78 = Vector3.Distance(m7.Transform.position, m8.Transform.position);
                _totalDistances = d01 + d12 + d23 + d35 + d56 + d67 + d78;
            }
        }

        /// <summary>
        /// Computes the average marker size (average of (width+height)/2) over all detected markers.
        /// </summary>
        private float ComputeAverageMarkerSizePx(IReadOnlyList<MarkerData> markersData)
        {
            if (markersData.Count == 0) return 0f;
            float total = 0f;
            foreach (var data in markersData)
            {
                total += (data.WidthPx + data.HeightPx) * 0.5f;
            }
            return total / markersData.Count;
        }

        /// <summary>
        /// Resizes _cameraFeedImage so that the average marker pixel footprint
        /// maps to exactly _arucoEdgeLength world units in both X and Z.
        /// </summary>
        private void ResizeCameraFeedToMarker(float avgMarkerSizePx, float imageWidth, float imageHeight)
        {
            if (avgMarkerSizePx <= 0f) return;

            float pixelsPerUnit = avgMarkerSizePx / _arucoEdgeLength;
            float worldW = imageWidth / pixelsPerUnit;
            float worldH = imageHeight / pixelsPerUnit;

            Vector3 ls = _cameraFeedRect.lossyScale;
            float rectW = ls.x > 0 ? worldW / ls.x : worldW;
            float rectH = ls.y > 0 ? worldH / ls.y : worldH;

            _cameraFeedRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, rectW);
            _cameraFeedRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, rectH);
        }

        /// <summary>
        /// Applies the inverse (undistortion) transformation to a raw pixel coordinate.
        /// </summary>
        private Vector2 UndistortPoint(float pixelX, float pixelY)
        {
            // Step 1: convert to normalized image coordinates (ideal pinhole)
            float xn = (pixelX - _cx) / _fx;
            float yn = (pixelY - _cy) / _fy;

            // Step 2: apply radial + tangential distortion
            float r2 = xn * xn + yn * yn;
            float r4 = r2 * r2;
            float r6 = r4 * r2;

            // Radial factor
            float radial = 1f + _k1 * r2 + _k2 * r4 + _k3 * r6;

            // Tangential correction
            float xn_rad = xn * radial;
            float yn_rad = yn * radial;

            float xn_tan = xn_rad + (2f * _p1 * xn * yn + _p2 * (r2 + 2f * xn * xn));
            float yn_tan = yn_rad + (_p1 * (r2 + 2f * yn * yn) + 2f * _p2 * xn * yn);

            // Step 3: convert back to pixel coordinates
            float xUndist = _fx * xn_tan + _cx;
            float yUndist = _fy * yn_tan + _cy;

            return new Vector2(xUndist, yUndist);
        }

        /// <summary>
        /// Converts a raw pixel coordinate (optionally undistorted) to a world position
        /// on the camera feed rectangle.
        /// </summary>
        private Vector3 PixelToWorldPosition(float pixelX, float pixelY, float imageW, float imageH)
        {
            // Apply lens distortion correction if enabled
            if (_useLensCalibration)
            {
                Vector2 undistortedPx = UndistortPoint(pixelX, pixelY);
                pixelX = undistortedPx.x;
                pixelY = undistortedPx.y;
            }

            // Clamp to image bounds (safety)
            pixelX = Mathf.Clamp(pixelX, 0, imageW);
            pixelY = Mathf.Clamp(pixelY, 0, imageH);

            var corners = new Vector3[4];
            _cameraFeedRect.GetWorldCorners(corners);

            float u = pixelX / imageW;
            float v = pixelY / imageH;

            // Optional perspective scaling (set to 1 when using lens correction)
            u = 0.5f + (u - 0.5f) * _perspectiveCorrection;
            v = 0.5f + (v - 0.5f) * _perspectiveCorrection;

            Vector3 left = Vector3.Lerp(corners[1], corners[0], v);
            Vector3 right = Vector3.Lerp(corners[2], corners[3], v);
            return Vector3.Lerp(left, right, u);
        }

        [SerializeField] private float _rotationZOffset;
        [SerializeField] private TCPConfig _items12Config;
        [SerializeField] private TCPConfig _item3Config;
        [SerializeField] private TCPConfig _item4Config;

        [System.Serializable]
        private struct TCPConfig
        {
            public Transform ItemHandle;
            public Transform TCPPose;
        }

        private Vector3 ClosestPointBetweenLines(Vector3 p1, Vector3 p2, Vector3 p3, Vector3 p4)
        {
            Vector3 d1 = p2 - p1;
            Vector3 d2 = p4 - p3;
            Vector3 r = p1 - p3;
            float a = Vector3.Dot(d1, d1);
            float b = Vector3.Dot(d1, d2);
            float c = Vector3.Dot(d2, d2);
            float d = Vector3.Dot(d1, r);
            float e = Vector3.Dot(d2, r);
            float denom = a * c - b * b;

            float t1, t2;
            if (Mathf.Abs(denom) < 1e-6f)
            {
                t1 = 0f;
                t2 = Mathf.Abs(b) < 1e-6f ? 0f : d / b;
            }
            else
            {
                t1 = (b * e - c * d) / denom;
                t2 = (a * e - b * d) / denom;
            }

            Vector3 closestOnLine1 = p1 + t1 * d1;
            Vector3 closestOnLine2 = p3 + t2 * d2;
            return (closestOnLine1 + closestOnLine2) * 0.5f;
        }

        private bool ComputeBoardCenter(out Vector3 center)
        {
            center = Vector3.zero;
            if(!AreAllMarkersPresent())
            {
                return false;
            }

            Vector3 pos0 = _arucoMarkers[0].Transform.position;
            Vector3 pos1 = _arucoMarkers[1].Transform.position;
            Vector3 pos2 = _arucoMarkers[2].Transform.position;
            Vector3 pos3 = _arucoMarkers[3].Transform.position;
            Vector3 pos5 = _arucoMarkers[5].Transform.position;
            Vector3 pos6 = _arucoMarkers[6].Transform.position;
            Vector3 pos7 = _arucoMarkers[7].Transform.position;
            Vector3 pos8 = _arucoMarkers[8].Transform.position;

            Vector3 outerIntersection = ClosestPointBetweenLines(pos0, pos2, pos1, pos3);
            Vector3 innerIntersection = ClosestPointBetweenLines(pos8, pos7, pos6, pos5);

            center = (outerIntersection + innerIntersection) * 0.5f;
            return true;
        }

        [UnityEngine.ContextMenu("Move to Items 1&2")]
        private void MoveToItems12()
        {
            if (!ComputeBoardCenter(out Vector3 center))
            {
                return;
            }

            if (!AreAllMarkersPresent())
            {
                _logger.LogWarning("Cannot compute forward direction: not all markers are present.");
                return;
            }

            _items12Config.ItemHandle.position = center;
            Vector3 targetPosition = _items12Config.TCPPose.position;

            Marker m1 = _arucoMarkers[1];
            Marker m3 = _arucoMarkers[3];
            Vector3 forward = (m3.Transform.position - m1.Transform.position).normalized;
            float rz = (Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg) + _rotationZOffset;
            _logger.Log($"Calculated RZ: {rz}° (offset {_rotationZOffset})");
            _urDriver.MoveL_BaseSpace(targetPosition, rz);
        }

        [SerializeField] private float _item3RotX = -46.5f;
        [UnityEngine.ContextMenu("Move to Item 3")]
        private void MoveToItem3()
        {
            if (!ComputeBoardCenter(out Vector3 center))
                return;

            _item3Config.ItemHandle.position = center;
            Vector3 targetPosition = _item3Config.TCPPose.position;

            if (!AreAllMarkersPresent())
            {
                _logger.LogError("Cannot compute forward direction: not all markers are present.");
                return;
            }

            Marker m1 = _arucoMarkers[1];
            Marker m3 = _arucoMarkers[3];
            Vector3 forward = (m3.Transform.position - m1.Transform.position).normalized;
            float rz = (Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg) + _rotationZOffset;
            _logger.Log($"Calculated RZ: {rz}° (offset {_rotationZOffset})");
            _urDriver.MoveL_BaseSpace(targetPosition, rz, _item3RotX);
        }

        [SerializeField] private float _item4RotX = -46.5f;
        [UnityEngine.ContextMenu("Move to Item 4")]
        private void MoveToItem4()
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
            Vector3 forward = (m3.Transform.position - m1.Transform.position).normalized;
            float rz = (Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg) + _rotationZOffset;
            _logger.Log($"Calculated RZ: {rz}° (offset {_rotationZOffset})");
            _urDriver.MoveL_BaseSpace(targetPosition, rz, _item4RotX);
        }

        private bool AreAllMarkersPresent()
        {
            for (int i = 0; i <= 8; i++)
            {
                if (i == 4) continue; // skip missing marker
                if (!_arucoMarkers.ContainsKey(i))
                    return false;
            }
            return true;
        }

        void OnDrawGizmos()
        {
            foreach (var marker in _arucoMarkers.Values)
            {
                GUIStyle style = new();
                style.normal.textColor = Color.red;
                style.fontStyle = FontStyle.Bold;
                UnityEditor.Handles.Label(marker.Transform.position, marker.Data.Id.ToString(), style);
            }

            if (ComputeBoardCenter(out Vector3 center))
            {
                Gizmos.color = Color.red;
                Gizmos.DrawSphere(center, 0.02f);
            }

            bool only4 = false; // keep existing debug flag
            if (only4)
            {
                if (_arucoMarkers.TryGetValue(0, out var m0) &&
                    _arucoMarkers.TryGetValue(1, out var m1) &&
                    _arucoMarkers.TryGetValue(2, out var m2) &&
                    _arucoMarkers.TryGetValue(3, out var m3))
                {
                    Vector3 pos0 = m0.Transform.position;
                    Vector3 pos1 = m1.Transform.position;
                    Vector3 pos2 = m2.Transform.position;
                    Vector3 pos3 = m3.Transform.position;

                    Gizmos.color = Color.green;
                    Gizmos.DrawLine(pos0, pos2);
                    Gizmos.DrawLine(pos1, pos3);

                    Vector3 intersection = ClosestPointBetweenLines(pos0, pos2, pos1, pos3);
                    Gizmos.color = Color.red;
                    Gizmos.DrawSphere(intersection, 0.02f);
                }
            }
            else
            {
                if (_arucoMarkers.TryGetValue(0, out var m0) &&
                    _arucoMarkers.TryGetValue(1, out var m1) &&
                    _arucoMarkers.TryGetValue(2, out var m2) &&
                    _arucoMarkers.TryGetValue(3, out var m3) &&
                    _arucoMarkers.TryGetValue(8, out var m8) &&
                    _arucoMarkers.TryGetValue(7, out var m7) &&
                    _arucoMarkers.TryGetValue(6, out var m6) &&
                    _arucoMarkers.TryGetValue(5, out var m5))
                {
                    Vector3 pos0 = m0.Transform.position;
                    Vector3 pos1 = m1.Transform.position;
                    Vector3 pos2 = m2.Transform.position;
                    Vector3 pos3 = m3.Transform.position;
                    Vector3 pos5 = m5.Transform.position;
                    Vector3 pos6 = m6.Transform.position;
                    Vector3 pos7 = m7.Transform.position;
                    Vector3 pos8 = m8.Transform.position;

                    Gizmos.color = Color.green;
                    Gizmos.DrawLine(pos0, pos2);
                    Gizmos.DrawLine(pos1, pos3);
                    Gizmos.DrawLine(pos8, pos7);
                    Gizmos.DrawLine(pos6, pos5);

                    Vector3 outerIntersection = ClosestPointBetweenLines(pos0, pos2, pos1, pos3);
                    Vector3 innerIntersection = ClosestPointBetweenLines(pos8, pos7, pos6, pos5);

                    Gizmos.color = Color.orange;
                    Gizmos.DrawSphere(outerIntersection, 0.01f);
                    Gizmos.DrawSphere(innerIntersection, 0.01f);

                    Gizmos.color = Color.red;
                    Gizmos.DrawLine(outerIntersection, innerIntersection);
                    // The center is drawn already via ComputeBoardCenter, but we can keep this for redundancy
                    Vector3 manualCenter = (outerIntersection + innerIntersection) * 0.5f;
                    Gizmos.DrawSphere(manualCenter, 0.02f);
                }
            }
        }

        private class Marker
        {
            public Transform Transform;
            public MarkerData Data;
            public int LastSeenFrame;
        }
    }
}