"""Identify the ArUco dictionary + IDs in an image.

Tries every common predefined dictionary and reports which ones match.
Pass the path to a clear, well-lit photo of the workspace (all 4 markers visible).

Usage: .venv/bin/python tools/identify_markers.py path/to/frame.png
"""
from __future__ import annotations

import sys

import cv2

DICTS = [
    "DICT_4X4_50", "DICT_4X4_100", "DICT_4X4_250", "DICT_4X4_1000",
    "DICT_5X5_50", "DICT_5X5_100", "DICT_5X5_250", "DICT_5X5_1000",
    "DICT_6X6_50", "DICT_6X6_100", "DICT_6X6_250", "DICT_6X6_1000",
    "DICT_7X7_50", "DICT_7X7_100", "DICT_7X7_250", "DICT_7X7_1000",
    "DICT_ARUCO_ORIGINAL", "DICT_ARUCO_MIP_36h12",
    "DICT_APRILTAG_16h5", "DICT_APRILTAG_25h9",
    "DICT_APRILTAG_36h10", "DICT_APRILTAG_36h11",
]


def main(path: str) -> int:
    img = cv2.imread(path)
    if img is None:
        print(f"cannot read {path}")
        return 1
    h, w = img.shape[:2]
    print(f"image: {w}x{h}px")
    gray = cv2.cvtColor(img, cv2.COLOR_BGR2GRAY)

    best: tuple[str, list[int]] | None = None
    for name in DICTS:
        if not hasattr(cv2.aruco, name):
            continue
        d = cv2.aruco.getPredefinedDictionary(getattr(cv2.aruco, name))
        _, ids, _ = cv2.aruco.ArucoDetector(d).detectMarkers(gray)
        if ids is not None:
            found = sorted(int(x) for x in ids.flatten())
            print(f"{name}: {len(found)} markers -> {found}")
            if best is None or len(found) > len(best[1]):
                best = (name, found)

    if best is None:
        print("no markers detected in any dictionary; try a higher-res, better-lit frame")
        return 2
    print(f"\nBest: {best[0]} ({len(best[1])} markers): {best[1]}")
    return 0


if __name__ == "__main__":
    if len(sys.argv) != 2:
        print("usage: identify_markers.py <image_path>")
        raise SystemExit(64)
    raise SystemExit(main(sys.argv[1]))
