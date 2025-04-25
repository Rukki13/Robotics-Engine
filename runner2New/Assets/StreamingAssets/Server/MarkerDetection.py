import threading
import numpy as np
import cv2 as cv2
import time


class TruMarkerDetection:
 
    def __init__(self) :
        self.do_not_update_image = False
        self.img = None
        self.camera_matrix = None
        self.dist_coeffs = None
        self.update_camera_update()
        self.show_log = True        
        self.camera_is_running = False
        
        t1 = threading.Thread(target=self.run_camera, daemon = True)
        t1.start()

    def update_camera_update(self):
        #self.camera_matrix = np.array([[1297.672904, 0.00000, 620.914026],
        #          [0.00000, 1298.631344, 238.280325],
        #          [0, 0, 1]])
        self.camera_matrix = np.array([[2612.345961, 0.00000, 946.433817],
                  [0.00000, 2609.465641, 96.968156],
                  [0, 0, 1]])                  
        self.dist_coeffs = np.array([[0.0, 0.0, 0.0, 0.0, 0.0 ]])
    
    def drawDetectedCornersCharuco(self, t_img, corners, ids):
        if ids.size > 0:
            id_color = (255, 255, 0)
            #corners = corners.reshape((corners.shape[0], 1, corners.shape[1]))
            #ids = ids.reshape((ids.size, 1))
            cv2.aruco.drawDetectedCornersCharuco(t_img, corners, ids, id_color) 
     
    def run_camera(self) :
        try :
            cap = cv2.VideoCapture('rtsp://192.168.1.10/color')
            cap.set(cv2.CAP_PROP_FRAME_WIDTH, 1280)
            cap.set(cv2.CAP_PROP_FRAME_HEIGHT,720)
            while cap.isOpened() :
               self.camera_is_running = True
               if self.do_not_update_image == False :
                   ret, self.img = cap.read()
               cv2.waitKey(20)
        except:
            print ("camera is not running")
            
        self.camera_is_running = False           
        cap.release()
        cv2.destroyAllWindows()
    
    def get_charuco_board_pose(self):
        self.do_not_update_image = True
        dictionary = cv2.aruco.getPredefinedDictionary(cv2.aruco.DICT_6X6_250)
        board = cv2.aruco.CharucoBoard_create(7,9, 0.024, 0.016, dictionary)

        charuco_corners = np.array([])
        charuco_ids = np.array([])
        rvec = np.array([])
        tvec = np.array([])
        ids = None
        t_tranlation = [0,0,0]
        t_rotation = [0,0,0]

        if self.camera_is_running :  
            # Detect QR codes (markers)
            (corners, ids, _) = cv2.aruco.detectMarkers(self.img, dictionary)
        print (self.camera_is_running)
        # Any marker is detected
        if ids is not None and self.img is not None:
            # Read chessboard corners between markers
            (_, c_corners, c_ids) = cv2.aruco.interpolateCornersCharuco(corners, ids,self.img, board)
            
            # Any corner is detected
            if c_ids is not None:
                charuco_corners = c_corners[:, 0]
                charuco_ids = c_ids[:, 0]    
            # Estimate Pose

            charuco_corners = charuco_corners.reshape((charuco_corners.shape[0], 1, charuco_corners.shape[1]))
            charuco_ids = charuco_ids.reshape((charuco_ids.size, 1))
    
            retval, rvec, tvec = cv2.aruco.estimatePoseCharucoBoard(
                charucoCorners=charuco_corners,
                charucoIds=charuco_ids,
                board=board,
                cameraMatrix=self.camera_matrix,
                distCoeffs=self.dist_coeffs,
                rvec=rvec,
                tvec=tvec)
    
    
            if retval :
               t_tranlation = [tvec[0][0], tvec[1][0], tvec[2][0]]
               t_rotation = [rvec[0][0], rvec[1][0], rvec[2][0]]

            if retval and self.show_log:
                print ("translation: " + str(t_tranlation[0]) + " " + str(t_tranlation[1]) + " " + str(t_tranlation[2]))
                print ("rotation: " + str(t_rotation[0]) + " " + str(t_rotation[1]) + " " + str(t_rotation[2]))
                img_final = cv2.aruco.drawAxis(self.img, self.camera_matrix, self.dist_coeffs, rvec, tvec, 0.25)  # axis length 100 can be changed according to your requirement   
                # Draw corners
                self.drawDetectedCornersCharuco(img_final, charuco_corners, charuco_ids)                
                cv2.namedWindow('finalImg', cv2.WINDOW_NORMAL)
                cv2.imshow("finalImg", img_final)
                cv2.waitKey(0)

                
        self.do_not_update_image = False
        return t_tranlation, t_rotation

if __name__ == "__main__":
    m = TruMarkerDetection()
     
    time.sleep(10)
    m.show_log = True 
    m.get_charuco_board_pose()