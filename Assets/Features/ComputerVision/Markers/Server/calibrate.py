import cv2
import numpy as np
import os
import time

# ==================================================
# CONFIGURATION – CHANGE THESE TO MATCH YOUR BOARD
# ==================================================

# Number of INNER corners (intersections) – NOT the number of squares
CHECKERBOARD_SIZE = (10, 7)   # <-- VERIFY THIS CAREFULLY

# Real-world size of one square on your printed checkerboard (in meters)
SQUARE_SIZE_M = 0.0215

# Camera index (0 for built-in, 1 for USB, etc.)
CAMERA_INDEX = 0

# Desired resolution (width, height) – set None for default
DESIRED_RESOLUTION = (1920, 1080)

# Folder to save successful calibration images
IMAGE_FOLDER = "calibration_images"

# Minimum number of good images required for calibration
MIN_IMAGES = 15

# ==================================================

def create_folder():
    if not os.path.exists(IMAGE_FOLDER):
        os.makedirs(IMAGE_FOLDER)
        print(f"📁 Created folder: {IMAGE_FOLDER}")

def count_existing_images(folder):
    """Return number of image files already in the folder."""
    if not os.path.exists(folder):
        return 0
    files = [f for f in os.listdir(folder) if f.lower().endswith(('.png', '.jpg', '.jpeg'))]
    return len(files)

def set_resolution(cap, width, height):
    if width and height:
        cap.set(cv2.CAP_PROP_FRAME_WIDTH, width)
        cap.set(cv2.CAP_PROP_FRAME_HEIGHT, height)
        actual_w = int(cap.get(cv2.CAP_PROP_FRAME_WIDTH))
        actual_h = int(cap.get(cv2.CAP_PROP_FRAME_HEIGHT))
        print(f"📷 Requested: {width}x{height} → Actual: {actual_w}x{actual_h}")
        return actual_w, actual_h
    else:
        w = int(cap.get(cv2.CAP_PROP_FRAME_WIDTH))
        h = int(cap.get(cv2.CAP_PROP_FRAME_HEIGHT))
        print(f"📷 Using default resolution: {w}x{h}")
        return w, h

def calibrate_from_images(image_folder):
    objp = np.zeros((CHECKERBOARD_SIZE[0] * CHECKERBOARD_SIZE[1], 3), np.float32)
    objp[:, :2] = np.mgrid[0:CHECKERBOARD_SIZE[0], 0:CHECKERBOARD_SIZE[1]].T.reshape(-1, 2)
    objp *= SQUARE_SIZE_M

    objpoints = []
    imgpoints = []
    img_paths = [os.path.join(image_folder, f) for f in os.listdir(image_folder)
                 if f.lower().endswith(('.png', '.jpg', '.jpeg'))]

    if len(img_paths) < MIN_IMAGES:
        print(f"⚠️ Only {len(img_paths)} images. Need at least {MIN_IMAGES}.")
        return False

    criteria = (cv2.TERM_CRITERIA_EPS + cv2.TERM_CRITERIA_MAX_ITER, 30, 0.001)
    successful = 0

    print("🔍 Validating saved images...")
    for path in img_paths:
        img = cv2.imread(path)
        if img is None:
            print(f"⚠️ Could not read {os.path.basename(path)} – skipping.")
            continue
        gray = cv2.cvtColor(img, cv2.COLOR_BGR2GRAY)
        ret, corners = cv2.findChessboardCorners(gray, CHECKERBOARD_SIZE, None)
        if ret:
            corners_refined = cv2.cornerSubPix(gray, corners, (11,11), (-1,-1), criteria)
            objpoints.append(objp)
            imgpoints.append(corners_refined)
            successful += 1
            # Optional: quick preview
            cv2.drawChessboardCorners(img, CHECKERBOARD_SIZE, corners_refined, ret)
            cv2.imshow("Verifying", img)
            cv2.waitKey(30)
        else:
            print(f"⚠️ No pattern in {os.path.basename(path)}")
    cv2.destroyWindow("Verifying")

    if successful < MIN_IMAGES:
        print(f"❌ Only {successful} good images out of {len(img_paths)}. Need at least {MIN_IMAGES}.")
        return False

    print(f"✅ Found {successful} good images. Calibrating...")
    ret, mtx, dist, rvecs, tvecs = cv2.calibrateCamera(objpoints, imgpoints, gray.shape[::-1], None, None)

    if ret:
        total_error = 0
        for i in range(len(objpoints)):
            imgpoints2, _ = cv2.projectPoints(objpoints[i], rvecs[i], tvecs[i], mtx, dist)
            error = cv2.norm(imgpoints[i], imgpoints2, cv2.NORM_L2) / len(imgpoints2)
            total_error += error
        mean_error = total_error / len(objpoints)

        print("\n" + "="*60)
        print("✅ CALIBRATION SUCCESSFUL")
        print("="*60)
        print(f"Reprojection error: {mean_error:.4f} pixels")
        print("\nCamera matrix (3x3):")
        print(mtx)
        print("\nDistortion coefficients (k1,k2,p1,p2,k3):")
        print(dist.flatten())

        print("\n📋 COPY INTO UNITY:")
        fx, fy = mtx[0,0], mtx[1,1]
        cx, cy = mtx[0,2], mtx[1,2]
        k1,k2,p1,p2,k3 = dist.flatten()
        print(f"float fx = {fx:.6f}f; float fy = {fy:.6f}f;")
        print(f"float cx = {cx:.6f}f; float cy = {cy:.6f}f;")
        print(f"float k1 = {k1:.8f}f; float k2 = {k2:.8f}f; float p1 = {p1:.8f}f; float p2 = {p2:.8f}f; float k3 = {k3:.8f}f;")

        with open("camera_calibration_results.txt", "w") as f:
            f.write(f"Reprojection error: {mean_error}\n")
            f.write(f"Camera matrix:\n{mtx}\n")
            f.write(f"Distortion coefficients:\n{dist.flatten()}\n")
        print("\n💾 Saved to camera_calibration_results.txt")
        return True
    else:
        print("❌ Calibration failed.")
        return False

def main():
    create_folder()
    # Count existing images from previous sessions
    saved_count = count_existing_images(IMAGE_FOLDER)
    print(f"📸 Found {saved_count} existing calibration images in '{IMAGE_FOLDER}'.")

    cap = cv2.VideoCapture(CAMERA_INDEX)
    if not cap.isOpened():
        print("❌ Cannot open camera.")
        return

    actual_w, actual_h = set_resolution(cap, DESIRED_RESOLUTION[0] if DESIRED_RESOLUTION else None,
                                        DESIRED_RESOLUTION[1] if DESIRED_RESOLUTION else None)

    print("\n===== KEYBOARD CONTROLS =====")
    print("SPACE        – Save current frame (only when pattern is detected)")
    print("C            – Run calibration using all saved images")
    print("ESC  or  Q   – Quit")
    print("================================\n")

    good_frame_count = 0  # counter for consecutive good frames (just for display)

    while True:
        ret, frame = cap.read()
        if not ret:
            print("Failed to grab frame.")
            break

        gray = cv2.cvtColor(frame, cv2.COLOR_BGR2GRAY)
        ret_corners, corners = cv2.findChessboardCorners(gray, CHECKERBOARD_SIZE, None)

        display = frame.copy()
        status_text = ""

        if ret_corners:
            criteria = (cv2.TERM_CRITERIA_EPS + cv2.TERM_CRITERIA_MAX_ITER, 30, 0.001)
            corners_refined = cv2.cornerSubPix(gray, corners, (11,11), (-1,-1), criteria)
            cv2.drawChessboardCorners(display, CHECKERBOARD_SIZE, corners_refined, ret_corners)
            status_text = "PATTERN DETECTED - Press SPACE to save"
            good_frame_count += 1
        else:
            status_text = "No pattern found - adjust board or CHECKERBOARD_SIZE"
            good_frame_count = 0

        # UI overlay
        cv2.putText(display, f"Saved images: {saved_count}   {status_text}",
                    (10, 30), cv2.FONT_HERSHEY_SIMPLEX, 0.6, (0,255,0) if ret_corners else (0,0,255), 2)
        cv2.putText(display, "SPACE=save   C=calibrate   ESC/Q=quit",
                    (10, actual_h - 20), cv2.FONT_HERSHEY_SIMPLEX, 0.5, (255,255,255), 1)

        cv2.imshow("Live Calibration - Show the checkerboard", display)

        key = cv2.waitKey(1) & 0xFF
        if key == 27 or key == ord('q'):
            break
        elif key == ord(' ') and ret_corners:
            # Save only if pattern is detected
            timestamp = int(time.time() * 1000)
            filename = os.path.join(IMAGE_FOLDER, f"calib_{timestamp}.jpg")
            cv2.imwrite(filename, frame)
            saved_count += 1
            print(f"✅ Saved image {saved_count}: {filename}")
        elif key == ord('c'):
            if saved_count < MIN_IMAGES:
                print(f"⚠️ Only {saved_count} images in folder. Need at least {MIN_IMAGES}. Capture more or adjust MIN_IMAGES.")
            else:
                print("🔧 Calibrating using ALL images in folder... please wait.")
                calibrate_from_images(IMAGE_FOLDER)
                print("\nCalibration completed. Press any key to continue live preview.")
        # Space without detection does nothing

    cap.release()
    cv2.destroyAllWindows()

if __name__ == "__main__":
    main()