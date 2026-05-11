"""ArUco Detection Server.

Reads camera frames from the Windows named shared memory published by
CameraDriver.cs (Unity), runs ArUco marker detection on each new frame,
and streams the results as newline-delimited JSON to all connected TCP clients.

Wire format (one JSON object per line, UTF-8):
    {"frame": <int>, "ts": <int64 ticks>, "markers": [{"Id": <int>, "PixelX": <float>, "PixelY": <float>, "RotationDeg": <float>, "WidthPx": <float>, "HeightPx": <float>}, ...]}

Usage:
    python server.py
"""
from __future__ import annotations

import ctypes
import json
import mmap
import socket
import struct
import threading
import time

import cv2
import numpy as np

from aruco_detector import ArucoDetector
from config import (
    FLIP_VERTICAL,
    SERVER_HOST,
    SERVER_PORT,
    SHARED_MEMORY_MUTEX_NAME,
    SHARED_MEMORY_NAME,
)

# FrameHeader layout from CameraDriver.cs (StructLayout Pack=1, little-endian):
#   int width, int height, int pixelFormat, int bytesPerPixel, int stride, long timestampTicks
_HEADER_FMT = "<iiiiiq"
_HEADER_SIZE = struct.calcsize(_HEADER_FMT)  # 28 bytes

_KERNEL32 = ctypes.WinDLL("kernel32", use_last_error=True)
_WAIT_OBJECT_0 = 0
_MUTEX_ALL_ACCESS = 0x001F0001

# How long (seconds) with no new timestamp before we treat the shared memory as dead.
_STALE_TIMEOUT_S = 10.0

# How often (attempts) to log "still waiting" messages during the retry loop.
_LOG_EVERY_N_ATTEMPTS = 5


# ---------------------------------------------------------------------------
# Sentinel exception — hard failure inside read_frame()
# ---------------------------------------------------------------------------

class _SharedMemoryError(Exception):
    """Raised by read_frame() when the mapping is no longer usable."""


# ---------------------------------------------------------------------------
# Shared memory reader
# ---------------------------------------------------------------------------

class SharedMemoryReader:
    """Opens the named shared memory written by CameraDriver.cs and reads frames."""

    def __init__(self, name: str, mutex_name: str) -> None:
        self._name = name
        self._mutex_name = mutex_name
        self._mm: mmap.mmap | None = None
        self._mutex: int | None = None
        self._width = 0
        self._height = 0
        self._bpp = 3
        self._full_size = 0

    # ------------------------------------------------------------------
    def open(self) -> None:
        """Block indefinitely until the shared memory is available, then open it.

        Retries forever — call this both at startup and after a reconnect.
        """
        attempt = 0
        while True:
            try:
                self._connect()
                return
            except Exception as exc:
                attempt += 1
                if attempt == 1 or attempt % _LOG_EVERY_N_ATTEMPTS == 0:
                    print(f"[SharedMemory] Waiting for '{self._name}' ({exc})")
                time.sleep(1.0)

    def _connect(self) -> None:
        # Phase 1 — map just the header to read the actual frame dimensions.
        mm_hdr = mmap.mmap(-1, _HEADER_SIZE, tagname=self._name, access=mmap.ACCESS_READ)
        try:
            mm_hdr.seek(0)
            hdr_bytes = mm_hdr.read(_HEADER_SIZE)
        finally:
            mm_hdr.close()

        w, h, _pf, bpp, _stride, _ts = struct.unpack(_HEADER_FMT, hdr_bytes)
        if w <= 0 or h <= 0 or bpp not in (3, 4):
            raise ValueError(f"invalid header: {w}x{h} bpp={bpp} — Unity not ready yet")

        # Phase 2 — map the full region (header + pixel data).
        full_size = _HEADER_SIZE + w * h * bpp
        self._mm = mmap.mmap(-1, full_size, tagname=self._name, access=mmap.ACCESS_READ)
        self._width = w
        self._height = h
        self._bpp = bpp
        self._full_size = full_size
        print(f"[SharedMemory] Opened '{self._name}': {w}x{h} bpp={bpp} "
              f"({full_size / 1024:.1f} KB)")

        # Open the companion mutex (non-fatal if unavailable).
        handle = _KERNEL32.OpenMutexW(_MUTEX_ALL_ACCESS, False, self._mutex_name)
        self._mutex = handle if handle else None
        if not self._mutex:
            print(f"[SharedMemory] Warning: mutex '{self._mutex_name}' not found "
                  "— proceeding without synchronisation")

    # ------------------------------------------------------------------
    def close(self) -> None:
        if self._mm:
            try:
                self._mm.close()
            except Exception:
                pass
            self._mm = None
        if self._mutex:
            _KERNEL32.CloseHandle(self._mutex)
            self._mutex = None

    # ------------------------------------------------------------------
    def read_frame(self) -> tuple[np.ndarray, int]:
        """Return (BGR frame, timestamp_ticks).

        Raises:
            _SharedMemoryError: mapping is closed, read failed, or frame
                dimensions changed (caller should close() then open() to reconnect).
        """
        if self._mm is None:
            raise _SharedMemoryError("reader is not open")

        got_mutex = False
        if self._mutex:
            got_mutex = (_KERNEL32.WaitForSingleObject(self._mutex, 10) == _WAIT_OBJECT_0)

        try:
            try:
                self._mm.seek(0)
                raw = self._mm.read(self._full_size)
            except (ValueError, OSError) as exc:
                raise _SharedMemoryError(f"mmap read failed: {exc}") from exc
        finally:
            if got_mutex:
                _KERNEL32.ReleaseMutex(self._mutex)

        w, h, _pf, bpp, _stride, ts = struct.unpack(_HEADER_FMT, raw[:_HEADER_SIZE])

        if w <= 0 or h <= 0:
            raise _SharedMemoryError(f"header reports invalid dimensions {w}x{h}")

        # Dimensions changed → the mapping layout no longer matches our view.
        if w != self._width or h != self._height or bpp != self._bpp:
            raise _SharedMemoryError(
                f"frame dimensions changed: {w}x{h} bpp={bpp} "
                f"(was {self._width}x{self._height} bpp={self._bpp})"
            )

        frame_bytes = raw[_HEADER_SIZE: _HEADER_SIZE + w * h * bpp]
        arr = np.frombuffer(frame_bytes, dtype=np.uint8).reshape(h, w, bpp)
        frame = cv2.cvtColor(arr, cv2.COLOR_RGBA2BGR if bpp == 4 else cv2.COLOR_RGB2BGR)

        # Unity's GetPixels32() / sync readback writes rows bottom-up (OpenGL origin).
        if FLIP_VERTICAL:
            frame = cv2.flip(frame, 0)

        return frame, ts


# ---------------------------------------------------------------------------
# TCP broadcast server
# ---------------------------------------------------------------------------

class DetectionServer:
    def __init__(self) -> None:
        self._shm = SharedMemoryReader(SHARED_MEMORY_NAME, SHARED_MEMORY_MUTEX_NAME)
        self._detector = ArucoDetector()
        self._clients: list[socket.socket] = []
        self._clients_lock = threading.Lock()
        self._running = False
        self._frame_counter = 0

    # ------------------------------------------------------------------
    def start(self) -> None:
        self._shm.open()
        self._running = True

        accept_thread = threading.Thread(target=self._accept_loop, daemon=True, name="ArukoAccept")
        accept_thread.start()

        print(f"[Server] Detection loop started (dictionary: {__import__('config').ARUCO_DICT_NAME})")
        self._detection_loop()

    # ------------------------------------------------------------------
    def _reconnect_shm(self) -> None:
        """Close the current shared memory mapping and block until it comes back."""
        self._shm.close()
        print("[Server] Waiting for shared memory to reappear...")
        self._shm.open()  # infinite retry
        print("[Server] Shared memory reconnected — resuming detection")

    # ------------------------------------------------------------------
    def _accept_loop(self) -> None:
        srv = socket.socket(socket.AF_INET, socket.SOCK_STREAM)
        srv.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1)
        srv.bind((SERVER_HOST, SERVER_PORT))
        srv.listen(8)
        srv.settimeout(1.0)
        print(f"[Server] TCP listening on {SERVER_HOST}:{SERVER_PORT}")

        while self._running:
            try:
                conn, addr = srv.accept()
                conn.setsockopt(socket.IPPROTO_TCP, socket.TCP_NODELAY, 1)
                print(f"[Server] Client connected: {addr}")
                with self._clients_lock:
                    self._clients.append(conn)
            except TimeoutError:
                pass
            except Exception as exc:
                if self._running:
                    print(f"[Server] Accept error: {exc}")

        srv.close()

    # ------------------------------------------------------------------
    def _detection_loop(self) -> None:
        last_ts = -1
        last_ts_change = time.monotonic()

        while self._running:

            # --- Read frame --------------------------------------------------
            try:
                frame, ts = self._shm.read_frame()
            except _SharedMemoryError as exc:
                print(f"[Server] Shared memory error: {exc}")
                self._reconnect_shm()
                last_ts = -1
                last_ts_change = time.monotonic()
                continue

            now = time.monotonic()

            # --- Stale-frame detection ---------------------------------------
            # Handles the case where Unity has stopped writing (e.g. CameraDriver
            # disabled) without invalidating the mapping itself.
            if ts == last_ts:
                if now - last_ts_change > _STALE_TIMEOUT_S:
                    print(f"[Server] No new frame for {_STALE_TIMEOUT_S:.0f}s "
                          "— shared memory appears stale, reconnecting...")
                    self._reconnect_shm()
                    last_ts = -1
                    last_ts_change = time.monotonic()
                else:
                    time.sleep(0.001)
                continue

            last_ts = ts
            last_ts_change = now

            # --- Detect & broadcast ------------------------------------------
            detection = self._detector.detect(frame, ts)
            self._frame_counter += 1

            payload = {
                "frame": self._frame_counter,
                "ts": ts,
                "markers": [
                    {
                        "Id": m.Id,
                        "PixelX": round(m.PixelX, 2),
                        "PixelY": round(m.PixelY, 2),
                        "RotationDeg": round(m.RotationDeg, 2),
                        "WidthPx": round(m.WidthPx, 2),
                        "HeightPx": round(m.HeightPx, 2),
                    }
                    for m in detection.markers
                ],
            }
            self._broadcast((json.dumps(payload) + "\n").encode())

            if self._frame_counter % 100 == 0:
                print(f"[Server] Frame {self._frame_counter}: "
                      f"{len(detection.markers)} marker(s) detected")

    # ------------------------------------------------------------------
    def _broadcast(self, data: bytes) -> None:
        dead: list[socket.socket] = []
        with self._clients_lock:
            for conn in self._clients:
                try:
                    conn.sendall(data)
                except Exception:
                    dead.append(conn)
            for conn in dead:
                self._clients.remove(conn)
                print("[Server] Client disconnected")

    # ------------------------------------------------------------------
    def stop(self) -> None:
        self._running = False
        self._shm.close()


# ---------------------------------------------------------------------------

if __name__ == "__main__":
    srv = DetectionServer()
    try:
        srv.start()
    except KeyboardInterrupt:
        print("\n[Server] Shutting down")
        srv.stop()
