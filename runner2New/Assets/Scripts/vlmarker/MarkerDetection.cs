using Intel.RealSense;
using Navigation;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using PclSharp;
using static MiControl;
using UnityEngine.Profiling;

[ExecuteInEditMode]
public class MarkerDetection : MonoBehaviour
{
    public static MarkerDetection main;




    [Serializable]
    public class Marker {
        public string name;
        public List<Vector2> lines;
        public List<Vector3> circles;
        public List<Vector2> points;
        public float subpointsRadius = 0.001f;

        [Header("SearchStrategy")]
        public float clusterCutoffDistance = 0.05f;
        public float minFittness = 0.05f;
        public float minPoints;
        public bool useClusters = true;

        public bool testDetection;

        public bool generateFromLines;
        public bool draw;

    }

    public List<Marker> markers = new List<Marker>();

    public Transform initialTransformTest;
    public bool testFoundMarker = false;
    public List<Vector2> debugPoints;


    private void Awake() {
        main = this;
    }

    // Update is called once per frame
    void Update()
    {
        main = this;


#if UNITY_EDITOR
        for (int i = 0; i < markers.Count; i++) {
            var marker = markers[i];
            if (marker.draw) {
                for (int j = 0; j < marker.lines.Count - 1; j++) {
                    Debug.DrawLine(marker.lines[j].AsVector3(), marker.lines[j + 1].AsVector3(), Color.red);
                }
                for (int j = 0; j < marker.circles.Count; j++) {
                    Vector2 center = new Vector2(marker.circles[j].x, marker.circles[j].y);
                    float radius = marker.circles[j].z;
                    NavigationDebug.DrawCircle(center, radius, Color.red, 24);
                    //int segments = Mathf.CeilToInt((radius * Mathf.PI * 2) / marker.subpointsRadius);
                    //for (int k = 0; k < segments; k++) {
                    //    Vector2 currentPos = center + (Vector2)(Quaternion.Euler(0, 0, (k / (segments - 1.0f)) * 360) * new Vector2(1, 0) * radius);
                    //    Debug.DrawLine(Vector3.zero, new Vector3(0,0,1), Color.blue);
                    //    DrawLine(lastPos, currentPos, color);
                    //    lastPos = currentPos;
                    //}
                }

                Debug.DrawLine(Vector3.zero, new Vector3(0,0,1), Color.blue);
                for (int j = 0; j < marker.points.Count; j++) {
                    NavigationDebug.DrawCircle(marker.points[j], marker.subpointsRadius / 2, Color.yellow);
                }
            }
            if (marker.generateFromLines) {
                marker.generateFromLines = false;
                marker.points.Clear();
                for (int j = 0;j < marker.lines.Count -1; j++) {
                    float length = (marker.lines[j] - marker.lines[j + 1]).magnitude;
                    int subpoints = Mathf.FloorToInt(length / marker.subpointsRadius);
                    for (int k = 0; k < subpoints; k++) {
                        marker.points.Add(Vector2.Lerp(marker.lines[j], marker.lines[j + 1], k / (float)subpoints));
                    }

                }

                if(marker.lines.Count > 0) {

                marker.points.Add(marker.lines[marker.lines.Count - 1]);
                }


                for (int j = 0; j < marker.circles.Count; j++) {
                    Vector2 center = new Vector2(marker.circles[j].x, marker.circles[j].y);
                    float radius = marker.circles[j].z;
                    int segments = Mathf.CeilToInt((radius * Mathf.PI * 2) / marker.subpointsRadius);
                    for (int k = 0; k < segments; k++) {
                        Vector2 currentPos = center + (Vector2)(Quaternion.Euler(0, 0, (k / (segments - 1.0f)) * 360) * new Vector2(1, 0) * radius);
                        marker.points.Add(currentPos);
                    }
                }
            }
            if (marker.testDetection) {

                if (Application.isPlaying) {
                    debugPoints = AgvInterface.main.sensorFront.worldPoints.Concat(AgvInterface.main.sensorBack.worldPoints).Where(val => (val - initialTransformTest.position.AsVector2()).magnitude < 1).ToList();
                }
               //for (int j = 0; j < debugPoints.Count - 1; j++) {
               //    Debug.DrawLine(debugPoints[j].AsVector3(), debugPoints[j + 1].AsVector3(), Color.cyan);
               //}
               //for (int j = 0; j < marker.points.Count; j++) {
               //    NavigationDebug.DrawCircle(initialTransformTest.localToWorldMatrix.MultiplyPoint( marker.points[j].AsVector3()).AsVector2(), marker.subpointsRadius / 2, Color.blue);
               //}
                testFoundMarker = DetectMarker(marker.name, debugPoints, initialTransformTest.localToWorldMatrix, out var resultTranform);
                
                 var pos = resultTranform.GetPosition();
                //NavigationDebug.DrawCircle(pos.AsVector2(), marker.subpointsRadius / 2, Color.green);
                //
                //
                //for (int j = 0; j < marker.points.Count; j++) {
                //    NavigationDebug.DrawCircle(resultTranform.MultiplyPoint( marker.points[j].AsVector3()).AsVector2(), marker.subpointsRadius / 2, Color.blue);
                //}
            }
        }

       
#endif
    }


    public bool DetectMarker(string markerName, List<LidarDevice> lidarDevices, Matrix4x4 initialTransform, out Matrix4x4 resultTransform) {
        Debug.Log("TODO Create a robotcomponent and assign lidar sensors");
        Vector2 initialPos = initialTransform.GetPosition().AsVector2();
        var cropedLaserPoints = lidarDevices.SelectMany(val => val._worldPoints).Where(val => (val - initialPos).magnitude < 0.5f).ToList();
        PlayerLoopActionManager.main.AddPlayerLoopAction(delegate () {
            NavigationDebug.DrawCircle(initialPos.AsVector3(), 0.5f, Color.blue);
            for (int i = 0; i < cropedLaserPoints.Count - 1; i++) {
                Debug.DrawLine(cropedLaserPoints[i].AsVector3(), cropedLaserPoints[i + 1].AsVector3(), Color.cyan);
            }
        });
        return DetectMarker(markerName, cropedLaserPoints, initialTransform, out resultTransform); 
    }

    public bool DetectMarker(string name, List<Vector2> laserPoints, Matrix4x4 initialTransform, out Matrix4x4 resultTransform) {
        Debug.Log("TODO Create a robotcomponent and assign lidar sensors");
        Profiler.BeginSample("Detect Marker");
        var marker = markers.FirstOrDefault(val => val.name == name);
        if (marker.draw) {
            for (int j = 0; j < marker.points.Count; j++) {
                NavigationDebug.DrawCircle(initialTransform.MultiplyPoint(marker.points[j].AsVector3()).AsVector2(), marker.subpointsRadius / 2, Color.cyan);
            }
        }
        if (laserPoints.Count == 0) {
            resultTransform = Matrix4x4.identity;
            return false;
        }
        List<Vector2[]> clusters = new List<Vector2[]>();
        List<Bounds> clusterBounds = new List<Bounds>();

        if (marker.useClusters) {
            List<Vector2> currentCluster = new List<Vector2>();
            currentCluster.Add(laserPoints[0]);
            Vector2 prevPoint = laserPoints[0];
            for (int i = 1; i < laserPoints.Count; i++) {
                Vector2 currentPoint = laserPoints[i];
                float distance = (prevPoint - currentPoint).magnitude;
                prevPoint = currentPoint;

                if (distance < marker.clusterCutoffDistance) {
                    currentCluster.Add(laserPoints[i]);
                } else {
                    if (currentCluster.Count >= marker.minPoints) {
                        clusters.Add(currentCluster.ToArray());
                        currentCluster = new List<Vector2>();
                        currentCluster.Add(laserPoints[i]);
                    }
                }
            }
            if (currentCluster.Count > 0) {
                clusters.Add(currentCluster.ToArray());
            }
        } else {
            clusters.Add(laserPoints.ToArray());
        }
        
        for (int i = 0; i < clusters.Count; i++) {
            var cluster = clusters[i];
            Bounds currentBounds = new Bounds();
            currentBounds.min = new Vector3(cluster.Select(val => val.x).Min(), 0, cluster.Select(val => val.y).Min());
            currentBounds.max = new Vector3(cluster.Select(val => val.x).Max(), 0, cluster.Select(val => val.y).Max());
            clusterBounds.Add(currentBounds);
        }


        if (marker.useClusters) {
            UnityEngine.Profiling.Profiler.BeginSample("CombineClusters");
            for (int i = 0; i < clusters.Count; i++) {
                var clusterA = clusters[i];
                var boundsA = clusterBounds[i];
                Bounds ba = new Bounds();
                ba.min = boundsA.min - (Vector3.one * 0.01f);
                ba.max = boundsA.max + (Vector3.one * 0.01f);
                for (int j = i + 1; j < clusters.Count; j++) {
                    var clusterB = clusters[j];
                    var boundsB = clusterBounds[j];
                    Bounds bb = new Bounds();
                    bb.min = boundsB.min - (Vector3.one * 0.01f);
                    bb.max = boundsB.max + (Vector3.one * 0.01f);
                    if (ba.Intersects(bb)) {
                        for (int k = 0; k < clusterB.Length; k++) {
                            if ((clusterA[0] - clusterB[k]).magnitude < marker.clusterCutoffDistance ||
                                (clusterA[clusterA.Length - 1] - clusterB[k]).magnitude < marker.clusterCutoffDistance) {

                                boundsA.Encapsulate(boundsB);
                                clusterBounds[i] = boundsA;
                                clusters[i] = clusterA.Concat(clusterB).ToArray();

                                clusters.RemoveAt(j);
                                clusterBounds.RemoveAt(j);
                                j--;
                                break;
                            }
                        }
                    }
                    //


                }
            }
        }
        UnityEngine.Profiling.Profiler.EndSample();

        float bestFitFittness = float.MaxValue;
        Matrix4x4 bestFitMatrix = Matrix4x4.identity;

        for (int i = 0; i < clusters.Count; i++) {
            var cluster = clusters[i];
            var centroid = ComputeCentroid(cluster);
            var currentBounds = clusterBounds[i];
            UnityEngine.Profiling.Profiler.BeginSample("query");

            var target = new ItterativeClosestPoint.QueryStructure(cluster.Select(val => val.AsVector3()).ToArray(), currentBounds, 0.1f);
            UnityEngine.Profiling.Profiler.EndSample();
            UnityEngine.Profiling.Profiler.BeginSample("ICP");

            //var resultTransformation = ItterativeClosestPoint.Align(marker.points.Select(val => val.AsVector3()).ToArray(), target, initialTransform, out float fitness, debugItterations);
            Align(marker.points, cluster.ToList(), Matrix4x4.TRS(initialTransform.GetPosition(), initialTransform.rotation, Vector3.one), out var resultTransformation);
            //resultTransformation = Matrix4x4.Translate(centroid.AsVector3()) * initialTransform;
            UnityEngine.Profiling.Profiler.EndSample();

            Vector3[] currentSource = new Vector3[marker.points.Count];
            // Step 7: Apply transformation
            for (int j = 0; j < marker.points.Count; j++) {
                //currentSource[i] = System.Numerics.Vector3.Transform(currentSource[i].ToSystemGeneric(), transform).ToUnity();
                currentSource[j] = resultTransformation.MultiplyPoint(marker.points[j].AsVector3());// System.Numerics.Vector3.Transform(currentSource[i].ToSystemGeneric(), transform).ToUnity();
            }

            var debugPointsClosest = ItterativeClosestPoint.FindClosestPoints(currentSource, target, out var fitness);
            //for (int j = 0; j < currentSource.Length; j++) {
            //    Debug.DrawLine(currentSource[j], debugPointsClosest[j], UnityEngine.Color.white);
            //}

            if (fitness < bestFitFittness) {
                bestFitFittness = fitness;
                bestFitMatrix = resultTransformation;
            }

            if (marker.draw) {
                NavigationDebug.DrawRect(currentBounds.min.AsVector2(), currentBounds.max.AsVector2(), Color.yellow);
            }
        }

        resultTransform = bestFitMatrix;
        if (marker.draw) {
            Debug.DrawLine(initialTransform.GetPosition(), resultTransform.GetPosition());
        }
        debugFittness = bestFitFittness;
        if (bestFitFittness <= marker.minFittness) {

            if (marker.draw) {
                for (int j = 0; j < marker.points.Count; j++) {
                    NavigationDebug.DrawCircle(resultTransform.MultiplyPoint(marker.points[j].AsVector3()).AsVector2(), marker.subpointsRadius / 2, Color.blue);
                }
            }
            return true;
        } else {
            return false;
        }

        UnityEngine.Profiling.Profiler.EndSample();


    }
    public int debugItterations = 1;

    private static Vector2 ComputeCentroid(Vector2[] points) {
        Vector2 sum = Vector2.zero;
        foreach (var point in points) {
            sum += point;
        }
        return sum / points.Length;
    }

    public void UpdateMarker(string name, List<Vector2> laserPoints, Bounds bounds, Matrix4x4 initialTransform) {
        var marker = markers.FirstOrDefault(val => val.name == name);
        var target = new ItterativeClosestPoint.QueryStructure(laserPoints.Select(val => val.AsVector3()).ToArray(), bounds, 0.1f);
        var transformation = ItterativeClosestPoint.Align(marker.points.Select(val => (initialTransform.MultiplyPoint(val.AsVector3()))).ToArray(), target, initialTransform, out float fitness);
        transformation = transformation * initialTransform;
    }
    public int itterations;
    public Vector2 ittMinMaxCorrespondance;
    public float debugFittness;
    public float Align(List<Vector2> source, List<Vector2> target, Matrix4x4 initialTransform, out Matrix4x4 resultTransform, float maxCorrespondenceDistance = float.MaxValue) {

        var transformation = initialTransform;
        for (int i = 0; i < itterations; i++) {
            (var translation, var rotation) = ICP2D.Align(source.Select(val => transformation.MultiplyPoint(val.AsVector3()).AsVector2()).ToList(), target);
            //(var translation, var rotation) = ICP2D.Align(source.ToList(), target);
            //Debug.Log(deltaTrans.rotation.eulerAngles + "  " + deltaTrans.GetPosition());

            transformation = Matrix4x4.TRS(translation.AsVector3(), Quaternion.Euler(0, -rotation * Mathf.Rad2Deg, 0), Vector3.one)* transformation;
            //transformation = deltaTrans * transformation;
        }
       


        resultTransform = transformation;

        return 0;
        //var transformation = initialTransform;
        //var sourcePcl = ToPointCloud(source, initialTransform);
        //var targetPcl = ToPointCloud(target, Matrix4x4.identity);
        //
        //var icp = new PclSharp.Registration.IterativeClosestPointOfPointXYZ_PointXYZ();
        //
        //
        //for (int i = 0; i < itterations; i++) {
        //    icp.InputTarget = targetPcl;
        //    icp.InputSource = sourcePcl;
        //    
        //    //icp.MaxCorrespondenceDistance = Mathf.Lerp(ittMinMaxCorrespondance.y, ittMinMaxCorrespondance.x, Mathf.Exp(-(i / (float)itterations) * 10));
        //    icp.Align(sourcePcl);
        //    transformation = EigenToUnity(icp.FinalTransformation) * transformation;
        //}
        //
        //
        //resultTransform = transformation ;
        //
        //return (float)icp.EuclideanFitnessEpsilon;
    }
    Matrix4x4 EigenToUnity(PclSharp.Eigen.Matrix4f m) {
        Matrix4x4 result = new Matrix4x4();
        for (int r = 0; r < 4; r++) {
            for (int c = 0; c < 4; c++) {
                result[r, c] = m[r, c];
            }
        }
        return result;
    }
    PointCloudOfXYZ ToPointCloud(List<Vector2> points, Matrix4x4 initalTransform) {

        var pointcloud = new PointCloudOfXYZ();
        for (int i = 0; i < points.Count; i++) {
            var point = points[i];
            point = initalTransform.MultiplyPoint(point.AsVector3()).AsVector2();

            var p = new PclSharp.Struct.PointXYZ();
            p.X = point.x;
            p.Y = 0;
            p.Z = point.y;
            pointcloud.Add(p);
        }
        return pointcloud;
    }

}
