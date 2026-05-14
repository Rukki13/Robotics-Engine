"""ArUco marker detector — dynamic, no fixed marker-ID requirement."""
from __future__ import annotations

from dataclasses import dataclass, field

import cv2
import numpy as np

from config import ARUCO_DICT_NAME


@dataclass
class MarkerDetection:
    Id: int
    PixelX: float       # pixel-space centre X
    PixelY: float       # pixel-space centre Y
    RotationDeg: float  # in-plane rotation of the marker (degrees, CCW from +X)
    WidthPx: float      # true pixel width of the square (mean of top+bottom edges)
    HeightPx: float     # true pixel height of the square (mean of left+right edges)


@dataclass
class DetectionResult:
    markers: list[MarkerDetection] = field(default_factory=list)
    timestamp_ticks: int = 0


class ArucoDetector:
    def __init__(self) -> None:
        dict_id = getattr(cv2.aruco, ARUCO_DICT_NAME)
        aruco_dict = cv2.aruco.getPredefinedDictionary(dict_id)
        self._detector = cv2.aruco.ArucoDetector(aruco_dict)

    def detect(self, frame: np.ndarray, timestamp_ticks: int = 0) -> DetectionResult:
        """Detect all ArUco markers in *frame* (BGR) and return their pixel centres."""
        gray = cv2.cvtColor(frame, cv2.COLOR_BGR2GRAY)
        corners, ids, _ = self._detector.detectMarkers(gray)

        markers: list[MarkerDetection] = []
        if ids is not None:
            for marker_corners, marker_id in zip(corners, ids.flatten()):
                pts = marker_corners.reshape(-1, 2)  # [TL, TR, BR, BL]
                centre = pts.mean(axis=0)

                # In-plane rotation: angle of the top edge (TL→TR) from +X axis.
                dx, dy = pts[1] - pts[0]
                rotation_deg = float(np.degrees(np.arctan2(dy, dx)))

                # True side lengths — computed directly from corners so rotation
                # doesn't collapse the size into the bounding-box projection.
                top    = float(np.linalg.norm(pts[1] - pts[0]))
                right  = float(np.linalg.norm(pts[2] - pts[1]))
                bottom = float(np.linalg.norm(pts[3] - pts[2]))
                left   = float(np.linalg.norm(pts[0] - pts[3]))

                markers.append(
                    MarkerDetection(
                        Id=int(marker_id),
                        PixelX=float(centre[0]),
                        PixelY=float(centre[1]),
                        RotationDeg=rotation_deg,
                        WidthPx=(top + bottom) / 2.0,
                        HeightPx=(right + left) / 2.0,
                    )
                )

        return DetectionResult(markers=markers, timestamp_ticks=timestamp_ticks)
