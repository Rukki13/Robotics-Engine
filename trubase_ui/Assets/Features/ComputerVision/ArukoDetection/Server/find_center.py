"""Detect the 4 markers and report the centre — vision-only, no robot.

Usage:
    .venv/bin/python find_center.py <image_path>
        Analyse a saved frame; print the pixel centre and save an overlay
        as <image_path stem>_overlay.png.

    .venv/bin/python find_center.py --live
        Open the ELP camera and stream overlay; press q to quit, s to save.
        Only works where the camera is accessible (usually Windows-native,
        not WSL — WSL2 has no USB camera access without usbipd-win).
"""
from __future__ import annotations

import argparse
import sys
import time
from pathlib import Path

import cv2

from camera_driver import CameraDriver


def run_on_image(path: Path) -> int:
    frame = cv2.imread(str(path))
    if frame is None:
        print(f"cannot read {path}")
        return 1

    # Offline analysis: skip camera open; just use detect() + helpers.
    cam = CameraDriver.__new__(CameraDriver)
    CameraDriver.__init__(cam)
    det = cam.detect(frame)

    seen = sorted(det.markers.keys())
    print(f"image: {frame.shape[1]}x{frame.shape[0]}px")
    print(f"markers detected: {seen}")
    for mid, (u, v) in sorted(det.markers.items()):
        print(f"  id {mid}: pixel ({u:7.2f}, {v:7.2f})")

    try:
        cu, cv_ = CameraDriver.pixel_center(det)
        print(f"\nCENTRE (pixels): ({cu:.2f}, {cv_:.2f})")
    except RuntimeError as e:
        print(f"\ncentre unavailable: {e}")

    out = path.with_name(path.stem + "_overlay.png")
    cv2.imwrite(str(out), CameraDriver.debug_overlay(det))
    print(f"overlay saved: {out}")
    return 0


def run_live(camera_index: int | None = None) -> int:
    cam = CameraDriver(source=camera_index) if camera_index is not None else CameraDriver()
    with cam:
        while True:
            frame = cam.grab()
            det = cam.detect(frame)
            view = CameraDriver.debug_overlay(det)
            try:
                cu, cv_ = CameraDriver.pixel_center(det)
                label = f"centre: ({cu:.0f}, {cv_:.0f})"
            except RuntimeError:
                label = f"seen: {sorted(det.markers.keys())}"
            cv2.putText(view, label, (20, 40),
                        cv2.FONT_HERSHEY_SIMPLEX, 0.8, (0, 255, 255), 2)
            cv2.imshow("find_center (q=quit, s=save)", view)
            key = cv2.waitKey(1) & 0xFF
            if key == ord("q"):
                break
            if key == ord("s"):
                Path("captures").mkdir(exist_ok=True)
                out = Path("captures") / f"snap_{int(time.time())}.png"
                cv2.imwrite(str(out), view)
                print(f"saved {out}")
    cv2.destroyAllWindows()
    return 0


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("image", nargs="?", help="path to a saved frame")
    ap.add_argument("--live", action="store_true", help="open ELP camera")
    ap.add_argument("--camera", type=int, default=None,
                    help="camera index override (default: CAMERA_INDEX from config.py)")
    args = ap.parse_args()

    if args.live:
        return run_live(args.camera)
    if not args.image:
        ap.error("pass an image path or --live")
    return run_on_image(Path(args.image))


if __name__ == "__main__":
    sys.exit(main())
