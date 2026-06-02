"""ArUco Detection Server — configuration."""

# --- ArUco ---------------------------------------------------------------
# Dictionary used for marker detection. Change this if your markers use a
# different dictionary (run identify_markers.py to find the right one).
ARUCO_DICT_NAME = "DICT_APRILTAG_36h11"

# --- Shared memory -------------------------------------------------------
# Must match CameraDriver.cs → sharedMemoryName (and the derived mutex name).
SHARED_MEMORY_NAME = "TruOSCameraFeed"
SHARED_MEMORY_MUTEX_NAME = SHARED_MEMORY_NAME + "_Mutex"

# --- Frame orientation ---------------------------------------------------
# Unity's WebCamTexture.GetPixels32() writes rows bottom-up (OpenGL origin).
# Set True for the synchronous CPU readback path in CameraDriver.cs.
# Set False if CameraDriver uses AsyncGPUReadback into a RenderTexture
# (GPU path already produces top-down rows).
FLIP_VERTICAL = True

# --- TCP server ----------------------------------------------------------
SERVER_HOST = "0.0.0.0"
SERVER_PORT = 5050

# -------------------------------------------------------------------------
# Compatibility shims for camera_driver.py / find_center.py when used as
# standalone USB-camera utilities (not used by the server itself).
# -------------------------------------------------------------------------
CAMERA_INDEX = 0
CAMERA_WIDTH = 1920
CAMERA_HEIGHT = 1080

# Empty tuple → detect all markers dynamically (no fixed-ID requirement).
MARKER_IDS: tuple = ()

# These are only needed if you use camera_driver.py's homography features.
MARKER_BASE_XY: dict = {}
MARKER_CAL_PIXELS: dict | None = None
Z_PICK_MM: float = 0.0
