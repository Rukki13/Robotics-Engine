using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
#if ROBOT
using static Python.Runtime.Py;
using Python.Runtime;
#endif
public class PickByExample : MonoBehaviour
{
#if ROBOT

    public string exampleImagePath;
    public string queryImagePath;
    static PyModule scope;
    static GILState gil;
    // Start is called before the first frame update
    void Start()
    {
        if (!PythonEngine.IsInitialized) {
            Runtime.PythonDLL = "C:/Users/baeum/AppData/Local/Programs/Python/Python39/python39.dll";
            PythonEngine.Initialize();
            PythonEngine.BeginAllowThreads();

            gil = Py.GIL();
            scope = Py.CreateScope();
            scope.Exec(@"
import numpy as np
import cv2 as cv
from matplotlib import pyplot as plt
");
            GenerateKeyPoints(exampleImagePath, "ref");
        }
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void Pick() {
        ZividClient.CaptureRGBA(out var p, out var c);
        Texture2D tex = new Texture2D(ZividClient.captureRes.x, ZividClient.captureRes.y);
        tex.SetPixels32(c);
        File.WriteAllBytes(queryImagePath, tex.EncodeToPNG());
        Match("ref", "query");

    }

    public Vector2[] Match(string refName, string queryName) {
        scope.Eval($@"
FLANN_INDEX_KDTREE = 1
index_params = dict(algorithm = FLANN_INDEX_KDTREE, trees = 5)
search_params = dict(checks = 50)
flann = cv.FlannBasedMatcher(index_params, search_params)
matches = flann.knnMatch(des1,des2,k=2)

good = []

matchesMask = [[0,0] for i in range(len(matches))]

for i,(m,n) in enumerate(matches):
    if m.distance < 0.7*n.distance:
        good.append(m)
        matchesMask[i]=[1,0]
 
draw_params = dict(matchColor = (0,255,0),
                   singlePointColor = (255,0,0),
                   matchesMask = matchesMask,
                   flags = cv.DrawMatchesFlags_DEFAULT)
 


if len(good)>MIN_MATCH_COUNT:
    src_pts = np.float32([ kp1[m.queryIdx].pt for m in good ]).reshape(-1,1,2)
    dst_pts = np.float32([ kp2[m.trainIdx].pt for m in good ]).reshape(-1,1,2)
    M, mask = cv.findHomography(src_pts, dst_pts, cv.RANSAC,5.0)
    matchesMask = mask.ravel().tolist()
    h,w = img1.shape
    pts = np.float32([ [0,0],[0,h-1],[w-1,h-1],[w-1,0] ]).reshape(-1,1,2)
    dst = cv.perspectiveTransform(pts,M)
    print(dst.flatten())
    img2 = cv.polylines(img2,[np.int32(dst)],True,255,3, cv.LINE_AA)
else:
    print( ""Not enough matches are found - {{}}/{{}}"".format(len(good), MIN_MATCH_COUNT) )



");
        return null;

    }


    void GenerateKeyPoints(string imagePath, string name) {
        scope.Exec(@$"
img1 = cv.imread('{imagePath}',cv.IMREAD_GRAYSCALE)     
sift = cv.SIFT_create()
kp{name}, des{name} = sift.detectAndCompute(img1,None)
");
    }
#endif
}
