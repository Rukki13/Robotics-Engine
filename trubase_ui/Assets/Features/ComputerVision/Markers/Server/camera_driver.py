"""Camera driver: USB capture + ArUco detection + pixel→base-frame homography."""
from __future__ import annotations

import sys
from dataclasses import dataclass
from typing import Optional

import cv2
import numpy as np

from config import (
    ARUCO_DICT_NAME,
    CAMERA_HEIGHT,
    CAMERA_INDEX,
    CAMERA_WIDTH,
    MARKER_BASE_XY,
    MARKER_CAL_PIXELS,
    MARKER_IDS,
    Z_PICK_MM,
)


@dataclass
class Detection:
    markers: dict[int, tuple[float, float]]  # id -> (u, v) pixel centre
    H: Optional[np.ndarray]                  # 3x3 pixel -> base-frame (mm); None if <4 markers
    frame: np.ndarray                        # BGR frame the detection was run on


class CameraDriver:
    def __init__(self, source: int = CAMERA_INDEX):
        self._source = source
        self._cap: Optional[cv2.VideoCapture] = None
        dict_id = getattr(cv2.aruco, ARUCO_DICT_NAME)
        self._aruco_dict = cv2.aruco.getPredefinedDictionary(dict_id)
        self._detector = cv2.aruco.ArucoDetector(self._aruco_dict)
        self._H_cal: Optional[np.ndarray] = self._build_cal_homography()

    def open(self) -> None:
        # On Windows, DirectShow negotiates ELP/UVC cameras more reliably than MSMF.
        backend = cv2.CAP_DSHOW if sys.platform == "win32" else cv2.CAP_ANY
        self._cap = cv2.VideoCapture(self._source, backend)
        if not self._cap.isOpened():
            raise RuntimeError(f"could not open camera index {self._source}")
        # ELP cameras only expose their high resolutions over MJPG; YUY2 caps ~640x480.
        self._cap.set(cv2.CAP_PROP_FOURCC, cv2.VideoWriter_fourcc(*"MJPG"))
        self._cap.set(cv2.CAP_PROP_FRAME_WIDTH, CAMERA_WIDTH)
        self._cap.set(cv2.CAP_PROP_FRAME_HEIGHT, CAMERA_HEIGHT)
        actual_w = int(self._cap.get(cv2.CAP_PROP_FRAME_WIDTH))
        actual_h = int(self._cap.get(cv2.CAP_PROP_FRAME_HEIGHT))
        print(f"camera open: {actual_w}x{actual_h}")

    def close(self) -> None:
        if self._cap is not None:
            self._cap.release()
            self._cap = None

    def __enter__(self) -> "CameraDriver":
        self.open()
        return self

    def __exit__(self, *_exc) -> None:
        self.close()

    def grab(self) -> np.ndarray:
        assert self._cap is not None, "open() first"
        ok, frame = self._cap.read()
        if not ok:
            raise RuntimeError("frame grab failed")
        return frame

    def detect(self, frame: np.ndarray) -> Detection:
        gray = cv2.cvtColor(frame, cv2.COLOR_BGR2GRAY)
        corners, ids, _ = self._detector.detectMarkers(gray)
        markers: dict[int, tuple[float, float]] = {}
        if ids is not None:
            for marker_corners, marker_id in zip(corners, ids.flatten()):
                c = marker_corners.reshape(-1, 2).mean(axis=0)
                markers[int(marker_id)] = (float(c[0]), float(c[1]))
        return Detection(markers=markers, H=self._homography(markers), frame=frame)

    @staticmethod
    def _build_cal_homography() -> Optional[np.ndarray]:
        """Fixed H from calibration pixel positions → world positions.

        Built once at startup from MARKER_CAL_PIXELS (recorded at obs pose).
        This H encodes the camera's projection geometry and stays valid even
        when the platform moves, as long as the robot returns to OBSERVATION_POSE.
        """
        if not MARKER_IDS or MARKER_CAL_PIXELS is None:
            return None
        if not all(i in MARKER_CAL_PIXELS for i in MARKER_IDS):
            return None
        pixel_pts = np.float32([MARKER_CAL_PIXELS[i] for i in MARKER_IDS])
        world_pts = np.float32([MARKER_BASE_XY[i] for i in MARKER_IDS])
        H, _ = cv2.findHomography(pixel_pts, world_pts)
        return H

    def _homography(self, markers: dict[int, tuple[float, float]]) -> Optional[np.ndarray]:
        if not MARKER_IDS or not all(i in markers for i in MARKER_IDS):
            return None
        if self._H_cal is not None:
            return self._H_cal  # use fixed calibration H — valid for any platform position
        # fallback: dynamic H, only correct when platform is at calibration position
        pixel_pts = np.float32([markers[i] for i in MARKER_IDS])
        world_pts = np.float32([MARKER_BASE_XY[i] for i in MARKER_IDS])
        H, _ = cv2.findHomography(pixel_pts, world_pts)
        return H

    @staticmethod
    def pixel_to_base(H: np.ndarray, u: float, v: float) -> tuple[float, float]:
        q = H @ np.array([u, v, 1.0], dtype=np.float64)
        return float(q[0] / q[2]), float(q[1] / q[2])

    @staticmethod
    def pixel_center(det: Detection) -> tuple[float, float]:
        """Centroid of the detected markers in pixels. Requires all 4 markers."""
        missing = [i for i in MARKER_IDS if i not in det.markers]
        if missing:
            raise RuntimeError(f"missing markers {missing}; saw {sorted(det.markers.keys())}")
        pts = [det.markers[i] for i in MARKER_IDS]
        u = sum(p[0] for p in pts) / len(pts)
        v = sum(p[1] for p in pts) / len(pts)
        return (u, v)

    @staticmethod
    def pallet_angle(det: Detection) -> float:
        """Rotation of the pallet about world Z (radians), relative to calibration.

        Maps each detected marker pixel through the homography to get its current
        world-frame XY position, then uses orthogonal Procrustes (SVD) to find the
        planar rotation that best maps the calibration layout to the current one.
        Returns 0.0 when the pallet is at its calibration position.
        """
        if det.H is None:
            raise RuntimeError(f"need all 4 markers; saw {sorted(det.markers.keys())}")
        det_world = np.array(
            [CameraDriver.pixel_to_base(det.H, *det.markers[i]) for i in MARKER_IDS],
            dtype=np.float64,
        )
        ref_world = np.array([MARKER_BASE_XY[i] for i in MARKER_IDS], dtype=np.float64)
        # Center both point sets
        P = ref_world - ref_world.mean(axis=0)
        Q = det_world - det_world.mean(axis=0)
        # Orthogonal Procrustes: find R s.t. P @ R ≈ Q
        M = P.T @ Q
        U, _, Vt = np.linalg.svd(M)
        # Reflection guard: ensure det(R) = +1
        d = float(np.sign(np.linalg.det(U @ Vt)))
        R = U @ np.diag([1.0, d]) @ Vt
        # R ≈ Rz(-θ) when pallet rotated by θ, so negate arctan2 to recover θ
        return float(-np.arctan2(R[1, 0], R[0, 0]))

    def workspace_center(self, det: Detection) -> tuple[float, float, float]:
        """Live centre of the 4 detected markers in UR base frame (mm).

        Uses the homography to map the pixel centroid to robot base-frame XY,
        so the result tracks the platform wherever it moves on the same surface.
        """
        if det.H is None:
            raise RuntimeError(
                f"need all 4 markers; saw {sorted(det.markers.keys())}"
            )
        cu, cv = self.pixel_center(det)
        x, y = self.pixel_to_base(det.H, cu, cv)
        return (x, y, Z_PICK_MM)

    @staticmethod
    def debug_overlay(det: Detection) -> np.ndarray:
        img = det.frame.copy()
        for mid, (u, v) in det.markers.items():
            cv2.circle(img, (int(u), int(v)), 8, (0, 255, 0), 2)
            cv2.putText(img, f"id={mid}", (int(u) + 10, int(v) - 10),
                        cv2.FONT_HERSHEY_SIMPLEX, 0.6, (0, 255, 0), 2)
        if det.markers:
            cu = sum(u for u, _ in det.markers.values()) / len(det.markers)
            cv_ = sum(v for _, v in det.markers.values()) / len(det.markers)
            cv2.drawMarker(img, (int(cu), int(cv_)), (0, 0, 255),
                           cv2.MARKER_CROSS, 24, 2)
        return img
