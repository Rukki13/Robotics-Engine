using Newtonsoft.Json;

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEditor;
#if ROBOT
using PclSharp;
using TruMachineServerMessages;
#endif
[ExecuteInEditMode]
[ModuleName("TirePicking", "#F1CE1F")]
public class TirePickingModule : Module<PickingRealtimeInfo, ModuleRealtimeControllPlaceholder> {
#if ROBOT

    public static TirePickingModule main;
    // Start is called before the first frame update
    void Start() {
        main = this;
    }
    public bool test;
    public bool extract;
    public bool caputre;
    public bool pick;
    public int DEBUGIndex;
    public Vector3 pickPosition;
    public Vector3 pickNormal;
    public Vector3 pickTangent;

    public OutPinAddress suctionPin;

    public MeshFilter newTireReference;
    public bool generateNewTireReference;
    public float newTireReferenceHeight;
    public float newTireReferenceRadius;
    public Mesh tireReference;
    public int newTireDownsampleFactor;
    public void GenerateNewTireReference() {
        Matrix4x4 mat = newTireReference.transform.localToWorldMatrix;
       
        PointCloudOfXYZ pcl = ToPointCloud(newTireReference.mesh.vertices.Where((x, i) => i % newTireDownsampleFactor == 0).Select(val => mat.MultiplyPoint(val)).Where(val => new Vector2(val.x, val.z).magnitude < newTireReferenceRadius && -newTireReferenceHeight < val.y).ToArray());
        //PointCloudOfXYZ pclDownsampled = new PointCloudOfXYZ();
       // pcl.Downsample(newTireDownsampleFactor, pcl);
        
        tireReference = new Mesh();
        tireReference.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        tireReference.vertices = pcl.Points.Select(val => new Vector3(val.X, val.Y, val.Z)).ToArray();
        tireReference.SetIndices(Enumerable.Range(0, tireReference.vertices.Length).ToArray(), MeshTopology.Points, 0);
    }

    PointCloudOfXYZ ToPointCloud(Vector3[] points) {

        var pointcloud = new PointCloudOfXYZ();
        for (int i = 0; i < points.Length; i++) {
            var point = points[i];

            var p = new PclSharp.Struct.PointXYZ();
            p.X = point.x;
            p.Y = point.y;
            p.Z = point.z;
            pointcloud.Add(p);
        }
        return pointcloud;
    }

    public static Vector3 CalculateTCPRotationQuaternion(Vector3 forward, Vector3 up) {


        // Step 2: Compute the Right vector (cross product of Up and Forward)
        Vector3 right = Vector3.Normalize(Vector3.Cross(up, forward));

        // Step 3: Recompute the Up vector to ensure orthogonality
        up = Vector3.Normalize(Vector3.Cross(forward, right));

        // Step 4: Create the rotation matrix
        System.Numerics.Matrix4x4 rotationMatrix = new System.Numerics.Matrix4x4(
            right.x, right.y, right.z, 0,
            up.x, up.y, up.z, 0,
            forward.x, forward.y, forward.z, 0,
            0, 0, 0, 1
        );

        // Step 5: Convert the rotation matrix to Euler angles (roll, pitch, yaw)
        Vector3 eulerAngles = RotationMatrixToEulerAngles(rotationMatrix);

        return eulerAngles;
    }

    static Vector3 RotationMatrixToEulerAngles(System.Numerics.Matrix4x4 m) {
        // Assuming the rotation order is ZYX (Yaw, Pitch, Roll)

        float sy = Mathf.Sqrt(m.M11 * m.M11 + m.M21 * m.M21);

        bool singular = sy < 1e-6;

        float x, y, z; // Roll, Pitch, Yaw

        if (!singular) {
            x = MathF.Atan2(m.M32, m.M33);
            y = MathF.Atan2(-m.M31, sy);
            z = MathF.Atan2(m.M21, m.M11);
        } else {
            x = MathF.Atan2(-m.M23, m.M22);
            y = MathF.Atan2(-m.M31, sy);
            z = 0;
        }

        return new Vector3(x, y, z);
    }

    public Vector4 pickUserUV;
    public Texture2D capturedColor;
    public string capturedImage_Base64;
    public IEnumerator PickUserAssisted(Mission context = null) {
        using (context?.EnterStatusScope("Picking: Caputre Scene")) {
            ZividClient.CaptureRGBA(out var p, out var cols);

            if (capturedColor == null) {
                capturedColor = new Texture2D(captureRes.x, captureRes.y);
            }
            capturedColor.SetPixels32(cols);
            capturedColor.Apply();
            capturedImage_Base64 = System.Convert.ToBase64String(capturedColor.EncodeToJPG());
            context?.ChangeStatus("Picking: Wait For User: Pick Selection");
            pickUserUV = Vector4.zero;
            while (true) {
                while (pickUserUV == Vector4.zero) {
                    yield return new WaitForEndOfFrame();
                }

                if (ExtractUser(p.ToList())) {
                    break;
                } else {
                    pickUserUV = Vector4.zero;
                    yield return context.WaitForErrorResolve("User defined point is not valid");
                }
            }
            context?.ChangeStatus("Picking: Grip Surface");
            yield return Pick();
        }
    }

    public bool ExtractUser(List<Vector3> p) {


        p = p.Select(val => val != Vector3.zero ? refPoints.transform.TransformPoint(val) : val).ToList();
        Vector3[,] rasterizedPointCloud = new Vector3[captureRes.x, captureRes.y];
        int pi = 0;
        for (int y = 0; y < captureRes.y; y++) {
            for (int x = 0; x < captureRes.x; x++, pi++) {
                rasterizedPointCloud[x, y] = p[pi];
            }
        }



        Vector2Int dsRes = captureRes;
        Vector3[,] dsPointCloud = rasterizedPointCloud;
        for (int i = 0; i < dsItt; i++) {
            dsPointCloud = DownsamplePointCloud(dsPointCloud, ref dsRes);
        }

        var normals = GetNormals(dsPointCloud, dsRes);




        Vector2Int userGrid = new Vector2Int(Mathf.RoundToInt(pickUserUV.x * dsRes.x), Mathf.RoundToInt(pickUserUV.y * dsRes.y));

        pickPosition = dsPointCloud[userGrid.x, userGrid.y];
        pickNormal = normals[userGrid.x, userGrid.y];

        pickTangent = Vector3.Cross(pickNormal, tcpTransform.TransformDirection(new Vector3(pickUserUV.z, pickUserUV.w, 0))).normalized;
        pickTangent *= -Mathf.Sign(Vector3.Dot(tcpTransform.right, pickTangent));


        return pickPosition != Vector3.zero && pickNormal != Vector3.zero;
    }


    public IEnumerator PickSurface(Mission context = null) {
        using (context?.EnterStatusScope("Picking: Caputre Scene")) {
            var p = ZividClient.Capture();
            context?.ChangeStatus("Picking: Process Scene");
            Extract(p.ToList());
            context?.ChangeStatus("Picking: Grip Surface");
            yield return Pick();
        }

    }
    public IEnumerator Release() {
        suctionPin.value = false;
        yield return new WaitForSecondsRealtime(1);
    }
    public IEnumerator SUCK() {
        suctionPin.value = true;
        yield return new WaitForSecondsRealtime(1);
    }

    public Transform targetRotTrans;
    IEnumerator Pick() {
        var s = pickPosition + pickNormal * gripperTransform.localPosition.z;
        var fwd = -pickNormal;
        var rgt = pickTangent;// Vector3.Cross(s, fwd).normalized;
        var up = Vector3.Cross(fwd, rgt).normalized;
        //yield return  KinovaModule.main.MoveTo(new Vector3(s.z, -s.x,s.y), CalculateTCPRotationAngles(new Vector3(pickNormal.z, -pickNormal.x, pickNormal.y)));
        //var r = CalculateTCPRotationQuaternion(new Vector3(targetRotTrans.forward.z, -targetRotTrans.forward.x, targetRotTrans.forward.y), new Vector3(targetRotTrans.up.z, -targetRotTrans.up.x, targetRotTrans.up.y)) * Mathf.Rad2Deg;
        //yield return  KinovaModule.main.MoveTo(new Vector3(targetRotTrans.position.z, -targetRotTrans.position.x, targetRotTrans.position.y), new Vector3(debugrotConv.x != 0 ? Mathf.Sign(debugrotConv.x) * r[Mathf.Abs(debugrotConv.x)-1] : KinovaModule.main.tcpRot.x,
        //    debugrotConv.y != 0 ? Mathf.Sign(debugrotConv.y) * r[Mathf.Abs(debugrotConv.y)-1] : KinovaModule.main.tcpRot.y,
        //    debugrotConv.z != 0 ? Mathf.Sign(debugrotConv.z) * r[Mathf.Abs(debugrotConv.z) - 1] : KinovaModule.main.tcpRot.z));
        var r = Quaternion.LookRotation(rgt, fwd).eulerAngles;//CalculateTCPRotationQuaternion(new Vector3(targetRotTrans.forward.z, -targetRotTrans.forward.x, targetRotTrans.forward.y), new Vector3(targetRotTrans.up.z, -targetRotTrans.up.x, targetRotTrans.up.y)) * Mathf.Rad2Deg;
        r = new Vector3(-r.z, r.x, -r.y);
        for (int i = 0; i < 3; i++) {
            if (r[i] > 180) {
                r[i] = r[i] - 360;
            } else if (r[i] < -180) {
                r[i] = r[i] + 360;
            }
        }
        yield return KinovaModule.main.MoveTo(new Vector3(s.z, -s.x, s.y) + new Vector3(pickNormal.z, -pickNormal.x, pickNormal.y) * 0.2f, r);
        suctionPin.value = true;
        yield return KinovaModule.main.MoveTo(new Vector3(s.z, -s.x, s.y), r);
        yield return new WaitForSecondsRealtime(3);
        yield return KinovaModule.main.MoveTo(new Vector3(s.z, -s.x, s.y) + new Vector3(pickNormal.z, -pickNormal.x, pickNormal.y) * 0.2f, r);

    }

    public Vector3Int debugrotConv;
    public Vector3 debugKinovaRot;
    public Vector3 debugKinovaTargetRot;
    public Vector3 debugKinovaTargetRotOrig;

    public Vector3 targetAngleDebug;

    public Transform tcpTransform;
    public Transform tcpTransform2;
    public string matrixLog;
    public Matrix4x4 logMatrix;
    public static string ConvertToRowMajor(Matrix4x4 columnMajorMatrix) {
        StringBuilder result = new StringBuilder();

        for (int row = 0; row < 4; row++) {
            for (int col = 0; col < 4; col++) {
                result.Append(columnMajorMatrix[row, col].ToString("F6") + " ");
            }
        }

        return result.ToString();
    }

    public static Matrix4x4 ConvertToUnityMatrix(string rowMajorMatrixString, float scaleFactor = 0.001f) {
        try {
            string[] numbers = rowMajorMatrixString.Replace("[", "").Replace("]", "")
                .Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries);

            float[] values = numbers.Select(float.Parse).ToArray();

            if (values.Length != 16) {
                throw new ArgumentException("Input string must contain exactly 16 values.");
            }

            // Create the initial matrix
            Matrix4x4 rightHandedMatrix = new Matrix4x4(
                new Vector4(values[0], values[1], values[2], values[3] * scaleFactor),
                new Vector4(values[4], values[5], values[6], values[7] * scaleFactor),
                new Vector4(values[8], values[9], values[10], values[11] * scaleFactor),
                new Vector4(values[12], values[13], values[14], values[15])
            );

            // Convert from right-handed to left-handed coordinate system
            Matrix4x4 convertToLeftHanded = Matrix4x4.identity;
            convertToLeftHanded[2, 2] = -1; // Flip the Z-axis

            Matrix4x4 unityMatrix = convertToLeftHanded * rightHandedMatrix * convertToLeftHanded;

            // Adjust for Unity's coordinate system
            unityMatrix[0, 2] = -unityMatrix[0, 2];
            unityMatrix[1, 2] = -unityMatrix[1, 2];
            unityMatrix[2, 0] = -unityMatrix[2, 0];
            unityMatrix[2, 1] = -unityMatrix[2, 1];
            unityMatrix[2, 3] = -unityMatrix[2, 3];

            return unityMatrix;
        } catch (Exception e) {
            Debug.LogError($"Error converting matrix: {e.Message}");
            return Matrix4x4.identity;
        }
    }

    public static string ConvertUnityMatrixToString(Matrix4x4 unityMatrix, float scaleFactor = 1000f) {
        // Convert from Unity's left-handed to right-handed coordinate system
        Matrix4x4 convertToRightHanded = Matrix4x4.identity;
        convertToRightHanded[2, 2] = -1; // Flip the Z-axis

        Matrix4x4 rightHandedMatrix = convertToRightHanded * unityMatrix * convertToRightHanded;

        // Adjust for right-handed coordinate system
        rightHandedMatrix[0, 2] = -rightHandedMatrix[0, 2];
        rightHandedMatrix[1, 2] = -rightHandedMatrix[1, 2];
        rightHandedMatrix[2, 0] = -rightHandedMatrix[2, 0];
        rightHandedMatrix[2, 1] = -rightHandedMatrix[2, 1];
        rightHandedMatrix[2, 3] = -rightHandedMatrix[2, 3];

        // Apply scale factor to translation components
        rightHandedMatrix[0, 3] *= scaleFactor;
        rightHandedMatrix[1, 3] *= scaleFactor;
        rightHandedMatrix[2, 3] *= scaleFactor;

        // Build the string representation
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        //sb.Append("[ ");
        for (int row = 0; row < 4; row++) {
            //sb.Append("[ ");
            for (int col = 0; col < 4; col++) {
                sb.Append(rightHandedMatrix[row, col].ToString("F6") + " ");
                //if (col < 3) sb.Append(", ");
            }
            //sb.Append("]");
            //if (row < 3) sb.Append(", ");
        }
        //sb.Append(" ]");

        return sb.ToString();
    }


    // Converts a left-handed matrix to a right-handed matrix.
    public static Matrix4x4 LeftHandedToRightHanded(Matrix4x4 leftHandedMatrix) {
        Matrix4x4 rightHandedMatrix = leftHandedMatrix;

        // Flip the Z-axis for translation.
        rightHandedMatrix.m02 *= -1f;
        rightHandedMatrix.m12 *= -1f;
        rightHandedMatrix.m22 *= -1f;
        rightHandedMatrix.m32 *= -1f;

        // Flip the Z-axis for rotation.
        rightHandedMatrix.m20 *= -1f;
        rightHandedMatrix.m21 *= -1f;
        rightHandedMatrix.m22 *= -1f;
        rightHandedMatrix.m23 *= -1f;

        return rightHandedMatrix;
    }

    public static string UnityToZivid(Matrix4x4 unityMatrix) {
        // Convert to Zivid format (right-handed, row-major, in millimeters)
        float[,] zividMatrix = new float[4, 4];

        // Conversion from meters to millimeters
        const float meterToMillimeter = 1000.0f;

        // Column-major to row-major and unit conversion
        for (int i = 0; i < 4; i++) {
            for (int j = 0; j < 4; j++) {
                zividMatrix[i, j] = unityMatrix[i, j];

                // If it's a translation element, convert from meters to millimeters
                if (i != 3 && j == 3) {
                    zividMatrix[i, j] *= meterToMillimeter;
                }
            }
        }

        // Convert the left-handed coordinate system to a right-handed one
        // This is done by negating the Z-axis values
        for (int i = 0; i < 3; i++) {
            zividMatrix[i, 2] = -zividMatrix[i, 2];
            zividMatrix[2, i] = -zividMatrix[2, i];
        }

        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        // Output the matrix as a single line with 16 space-separated values
        for (int i = 0; i < 4; i++) {
            for (int j = 0; j < 4; j++) {
                sb.Append(zividMatrix[i, j].ToString() + " ");
            }
        }

        return sb.ToString().Trim();
    }

    // Converts a right-handed matrix to a left-handed matrix.
    public static Matrix4x4 RightHandedToLeftHanded(Matrix4x4 rightHandedMatrix) {
        // The inverse operation to flip back to the left-handed system.
        return LeftHandedToRightHanded(rightHandedMatrix);
    }





    public static Vector3 Unity2Ros(Vector3 vector3) {
        return new Vector3(vector3.z, -vector3.x, vector3.y);
    }
    public static Quaternion Unity2Ros(Quaternion quaternion) {
        return new Quaternion(-quaternion.z, quaternion.x, -quaternion.y, quaternion.w);
    }


    public static Quaternion Ros2Unity(Quaternion quaternion) {
        return new Quaternion(quaternion.y, -quaternion.z, -quaternion.x, quaternion.w);
    }
    public static Vector3 Ros2Unity(Vector3 vector3) {
        return new Vector3(-vector3.y, vector3.z, vector3.x);
    }

    public bool goPoseA;
    public bool goPoseB;
    public float[] poseA;
    public float[] poseB;

    public string pos_Out;
    public string rot_Out;

    public Transform gripperTransform;
    public float gripperRadius = 30;

    public bool debugExtractTire;
    public Transform debugMesh;
    public Transform debugMesh2;


    Mesh GenerateMesh(Vector3[] points) {
        Mesh m = new Mesh();
        m.vertices = points;
        m.SetIndices(Enumerable.Range(0, points.Length).ToArray(), MeshTopology.Points, 0);
        return m;
    }
    Mesh GenerateMesh(Vector3[,] points, Vector2Int res) {
        Vector3[] p = new Vector3[res.x * res.y];
        List<Vector3> dsList = new List<Vector3>();
        int i = 0;
        for (int x = 0; x < res.x; x++) {
            for (int y = 0; y < res.y; y++, i++) {
                p[i] = points[x, y];
            }
        }
        return GenerateMesh(p);
    }
    void InstantiateMesh(Vector3[,] points, Vector2Int res, Color color) {
        var inst = Instantiate(debugMesh2);
        var mesh = GenerateMesh(points, res);
        mesh.colors = Enumerable.Repeat(color, mesh.vertices.Length).ToArray();
        inst.GetComponent<MeshFilter>().mesh = mesh;
        debugMeshes.Add(inst);
    }
    void InstantiateMesh(List<Vector3> points, Color color) {
        var inst = Instantiate(debugMesh2);
        var mesh = GenerateMesh(points.ToArray());
        mesh.colors = Enumerable.Repeat(color, mesh.vertices.Length).ToArray();
        inst.GetComponent<MeshFilter>().mesh = mesh;
        debugMeshes.Add(inst);
    }
    public bool testPickPrepos;

    public List<Transform> debugMeshes = new List<Transform>();
    public Transform bestTireFitCenter;
    public static void DrawCircle(Vector3 cent, float radius, Color color, int segments = 7) {
        Vector2 center = new Vector2(cent.x, cent.z);
        Vector2 lastPos = center + new Vector2(1, 0) * radius;
        for (int i = 0; i < segments; i++) {
            Vector2 currentPos = center + (Vector2)(Quaternion.Euler(0, 0, (i / (segments - 1.0f)) * 360) * new Vector2(1, 0) * radius);
            Debug.DrawLine(new Vector3(lastPos.x, cent.y, lastPos.y), new Vector3(currentPos.x, cent.y, currentPos.y) , color);
            lastPos = currentPos;
        }
    }

    public IEnumerator GoPickTire(Mission context = null) {
        while (true) {
            //var points = ZividClient.Capture();
            //points = points.Select(val => val != Vector3.zero ? ZividClient.main.transform.TransformPoint(val) : val).ToArray();
            //var tirePoint = ExtractTire(points);
            Matrix4x4 tireMat = DebugMatchTire(Matrix4x4.TRS(icpInitialGuessDebug.position, Quaternion.LookRotation(Vector3.Cross(Vector3.up, Vector3.Cross(icpInitialGuessDebug.forward, Vector3.up)), Vector3.up), Vector3.one));
            var tirePoint = tireMat.GetPosition();
            
            //yield return context.WaitForErrorResolve("Found Tire " + (icpInitialGuessDebug.position - tirePoint) + " " + (tireMat.rotation * Vector3.up));

            if (tirePoint == Vector3.zero) {
                if (context != null) {
                    context.WaitForErrorResolve("Could not find tire");
                    continue;
                } else {
                    throw new Exception("Could not find tire");
                }
            } else {
                var prepickpos2 = ((tirePoint + new Vector3(0, 0.21f, 0)));//+ new Vector3(0, 0.25f, 0)

                var pickDir = (prepickpos2 - UrModule.main.manager.tcpPositionCoordinateSystem.position).normalized;
                //var pickDir = -UrModule.main.manager.robotCoordinateSystem.up;
                pickDir = new Vector3(pickDir.x, 0, pickDir.z).normalized;

                var prepickpos1 = prepickpos2 - pickDir * 0.4f;
                var pickpos = tirePoint + new Vector3(0, 0.21f, 0);
                var pickRot = Quaternion.LookRotation(Vector3.down, new Vector3(-pickDir.z,0, pickDir.x));

                //yield return UrModule.main.PlayProgram("PayloadGY", context);

                yield return (UrModule.main.controller.MoveTcpToPoint(new UrPathPoint(prepickpos1, pickRot), CoordinateSpace.Global));
                yield return (UrModule.main.controller.MoveTcpToPoint(new UrPathPoint(prepickpos2, pickRot), CoordinateSpace.Global));
                yield return (UrModule.main.controller.MoveTcpToPoint(new UrPathPoint(pickpos, pickRot), CoordinateSpace.Global));
                //yield return UrModule.main.SetGripper(1);
                
                //yield return UrModule.main.PlayProgram("PayloadTire", context);
                //yield return (UrModule.main.controller.MoveTcpToPoint(new UrPathPoint(prepickpos2 + new Vector3(0, 0.07f, 0), pickRot), CoordinateSpace.Global, 0.1f));
                //yield return (UrModule.main.controller.MoveTcpToPoint(new UrPathPoint(prepickpos1 + new Vector3(0, 0.07f, 0), pickRot), CoordinateSpace.Global, 0.1f));

                yield return null;
                yield break;
            }
        }
    }


    Vector3 ExtractTire(Vector3[] p) {
        for (int i = 0; i < debugMeshes.Count; i++) {
            if (Application.isPlaying) {
                Destroy(debugMeshes[i].gameObject);
            } else {
                DestroyImmediate(debugMeshes[i].gameObject);
            }
        }
        debugMeshes.Clear();
       
        Vector3[,] rasterizedPointCloud = new Vector3[captureRes.x, captureRes.y];
        int pi = 0;
        for (int y = 0; y < captureRes.y; y++) {
            for (int x = 0; x < captureRes.x; x++, pi++) {
                rasterizedPointCloud[x, y] = p[pi];
            }
        }




        Vector2Int dsRes = captureRes;
        Vector3[,] dsPointCloud = rasterizedPointCloud;
        for (int i = 0; i < dsItt; i++) {
            dsPointCloud = DownsamplePointCloud(dsPointCloud, ref dsRes);
        }

        var clusters = GenerateOutlines(dsPointCloud, new Vector3[dsRes.x, dsRes.y], dsRes, out var clusterIndices, out _);
        var newClusters = GetBestFitTire(clusters, out Vector3 tireCenter);
        bestTireFitCenter.position = tireCenter;
        InstantiateMesh(dsPointCloud, dsRes, new Color(1, 1, 1, 0.3f));
        for (int i = 0; i < clusters.Count; i++) {
            //InstantiateMesh(clusters[i], UnityEngine.Random.ColorHSV(0,1,1,1,1,1));
        }


        for (int i = 0; i < newClusters.Count; i++) {
            InstantiateMesh(newClusters[i], UnityEngine.Random.ColorHSV(0, 1, 1, 1, 1, 1));
        }

       
        return bestTireFitCenter.position;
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
    public bool icpMatch;
    public Matrix4x4 debugMatchMatrix;
    public Transform icpInitialGuessDebug;
    Matrix4x4 DebugMatchTire(Matrix4x4 initialTransform) {
        Vector3 initialCenter = initialTransform.GetPosition();
        var transformation = initialTransform;

        var points = ZividClient.Capture(4);
        points = points.Where(val => val != Vector3.zero).Select(val => ZividClient.main.transform.TransformPoint(val)).Where(val => (val - initialCenter).sqrMagnitude < 0.5f).ToArray();
        InstantiateMesh(points.ToList(), Color.white);
        InstantiateMesh(tireReference.vertices.Select(val => transformation.MultiplyPoint(val)).ToList(), Color.green);

        var sourcePcl = ToPointCloud(tireReference.vertices.Select(val => transformation.MultiplyPoint(val)).ToArray());
        var targetPcl = ToPointCloud(points);
        
        var icp = new PclSharp.Registration.IterativeClosestPointOfPointXYZ_PointXYZ();

        int itterations = 10;
        System.Diagnostics.Stopwatch sw = new System.Diagnostics.Stopwatch();
        sw.Start();
        for (int i = 0; i < itterations; i++) {
            icp.InputTarget = targetPcl;
            icp.InputSource = sourcePcl;
            float c = i / (float)itterations;
            icp.MaxCorrespondenceDistance = Mathf.Lerp(0.5f, 0.01f, c);//Mathf.Exp(-(i / (float)itterations) * 10)

            Debug.Log("MaxCorrespondenceDistance" + icp.MaxCorrespondenceDistance);
            icp.Align(sourcePcl);
            transformation = EigenToUnity(icp.FinalTransformation) * transformation;
            InstantiateMesh(tireReference.vertices.Select(val => transformation.MultiplyPoint(val)).ToList(), Color.green);
        
        }
        Debug.Log("Align took " + sw.ElapsedMilliseconds);

        return transformation;

    }
    public bool testTirePickCoroutine;
    // Update is called once per frame
    void Update() {


        if (!Application.isPlaying && newTireReference != null) {
            DrawCircle(Vector3.zero, newTireReferenceRadius, Color.yellow, 100);
            DrawCircle(new Vector3(0,-newTireReferenceHeight,0), newTireReferenceRadius, Color.yellow, 100);
            
        }
        DrawCircle(debugMatchMatrix.GetPosition(), newTireReferenceRadius, Color.green, 100);
        DrawCircle(debugMatchMatrix.GetPosition() + new Vector3(0, -newTireReferenceHeight, 0), newTireReferenceRadius, Color.green, 100);
        if (icpMatch) {
            icpMatch = false;
            debugMatchMatrix = DebugMatchTire(icpInitialGuessDebug.localToWorldMatrix);
        }
        if (generateNewTireReference) {
            generateNewTireReference = false;
            GenerateNewTireReference();
        }
        if (testTirePickCoroutine) {
            testTirePickCoroutine = false;
            StartCoroutine(GoPickTire());
        }
        DrawCircle(bestTireFitCenter.position, tireInnerRadius, Color.red, 100);
        if (goPoseA) {
            goPoseA = false;
            StartCoroutine(KinovaModule.main.MoveJoints(poseA));
        }
        if (goPoseB) {
            goPoseB = false;
            StartCoroutine(KinovaModule.main.MoveJoints(poseB));
        }

        if (testPickPrepos) {
            testPickPrepos = false;
            StartCoroutine(UrModule.main.controller.MoveTcpToPoint(new UrPathPoint(bestTireFitCenter.position, bestTireFitCenter.rotation), CoordinateSpace.Global));
        }
        if (debugExtractTire) {
            debugExtractTire = false;
            var p = debugMesh.GetComponent<MeshFilter>().mesh.vertices;

            p = p.Select(val => val != Vector3.zero ? debugMesh.TransformPoint(val) : val).ToArray();
            ExtractTire(p);


        }

        // matrixLog = "";
        // tcpTransform2.rotation = tcpTransform.rotation;
        // tcpTransform2.position = tcpTransform.position;
        //
        //
        //
        // //logMatrix = LeftHandedToRightHanded(tcpTransform2.localToWorldMatrix);
        // //logMatrix = tcpTransform.localToWorldMatrix;// u2z();
        // //var pasdf = Unity2Ros(tcpTransform.position * 1000);
        // //var rasdf = Unity2Ros(tcpTransform.rotation);
        // ////pos_Out = pasdf.x + " " + pasdf.y + " " + pasdf.z;
        // ////rot_Out = rasdf.x + " " + rasdf.y + " " + rasdf.z + " " + rasdf.w;
        // //pos_Out = string.Join(" ", KinovaModule.main.controller.CurrentTcp.Take(3).Select(val => val * 1000));
        // //rot_Out = string.Join(" ", KinovaModule.main.controller.CurrentTcp.Skip(3).Select(val => val * Mathf.Deg2Rad).Take(3));
        // //
        // ////matrixLog = ConvertToRowMajor(logMatrix);
        // //matrixLog = UnityToZivid(logMatrix);
        // //Debug.Log(matrixLog);
        //
        // var s = targetRotTrans.position;
        // var fwd = targetRotTrans.forward;
        // var rgt = Vector3.Cross(s, fwd).normalized;
        // var up = Vector3.Cross(fwd, rgt).normalized;
        // Debug.DrawRay(s, rgt, Color.red);
        // Debug.DrawRay(s, up, Color.green);
        // Debug.DrawRay(s, fwd, Color.blue);
        // debugKinovaRot = CalculateTCPRotationQuaternion(new Vector3(transform.forward.z, -transform.forward.x, transform.forward.y), new Vector3(transform.up.z, -transform.up.x, transform.up.y)) * Mathf.Rad2Deg;
        // debugKinovaTargetRotOrig = Quaternion.LookRotation(targetRotTrans.forward, targetRotTrans.up).eulerAngles;//CalculateTCPRotationQuaternion(new Vector3(targetRotTrans.forward.z, -targetRotTrans.forward.x, targetRotTrans.forward.y), new Vector3(targetRotTrans.up.z, -targetRotTrans.up.x, targetRotTrans.up.y)) * Mathf.Rad2Deg;
        // debugKinovaTargetRotOrig = new Vector3(-debugKinovaTargetRotOrig.z, debugKinovaTargetRotOrig.x, -debugKinovaTargetRotOrig.y);
        // debugKinovaTargetRot = new Vector3(debugKinovaTargetRotOrig.x > 180 ? debugKinovaTargetRotOrig.x - 360 : debugKinovaTargetRotOrig.x,
        //     debugKinovaTargetRotOrig.y > 180 ? debugKinovaTargetRotOrig.y - 360 : debugKinovaTargetRotOrig.y,
        //     debugKinovaTargetRotOrig.z > 180 ? debugKinovaTargetRotOrig.z - 360 : debugKinovaTargetRotOrig.z);
        // //pickPosition = targetRotTrans.position;
        // //pickNormal = targetRotTrans.forward;
        // for (int i = 0; i < 3; i++) {
        //     if (debugKinovaTargetRot[i] > 180) {
        //         debugKinovaTargetRot[i] = debugKinovaTargetRot[i] - 360;
        //     } else if (debugKinovaTargetRot[i] < -180) {
        //         debugKinovaTargetRot[i] = debugKinovaTargetRot[i] + 360;
        //     }
        // }
        // Debug.DrawRay(pickPosition, pickNormal * 0.1f, Color.yellow);
        // Debug.DrawRay(pickPosition, pickTangent * 0.1f, Color.red);
        // if (test) {
        //     test = false;
        //     asdf();
        // }
        //
        // if (pick) {
        //     pick = false;
        //     StartCoroutine(Pick());
        // }
        // //if (caputre) {
        // //    caputre = false;
        // //    var p = ZividClient.Capture();
        // //    var pcd = new PointCloudData();
        // //    pcd.Initialize(p.ToList(), p.Select(val => (Color32)Color.white).ToList());
        // //    //refPoints.gameObject.SetActive(true);
        // //    refPoints.sourceData = pcd;
        // //
        // //}
        // //if (extract) {
        // //    extract = false;
        // //    Extract(refPoints.sourceData._pointData.Select(val => val.position).ToList());
        // //}
#if UNITY_EDITOR
        for (int i = 0; i < circles.Count; i++) {
            var circle = circles[i];
            DrawCircle(new Vector3(circle.Center.x, circle.Center.y, 0.5f), circle.Radius, 360, circle.color);
        }
        for (int i = 0; i < adsfasdf.Count; i++) {
            Debug.DrawRay(adsfasdf[i].p, adsfasdf[i].n * 0.1f, adsfasdf[i].color);
        }

        for (int i = 0; pickCluster != null && pickCluster.points != null && i < pickCluster.points.Count; i++) {
            Debug.DrawRay(pickCluster.points[i], pickCluster.normals[i] * 0.01f, Color.white);
        }
#endif
    }
    public GameObject refPoints;

    public float tireInnerRadius = 0.2f;

    List<List<Vector3>>  GetBestFitTire(List<List<Vector3>> clusters, out Vector3 bestFitCenter) {
        List<List<Vector3>> newClusters = new List<List<Vector3>>();
        float minTittness = float.MaxValue;
        bestFitCenter = new Vector3();
        for (int i = 0; i < clusters.Count; i++) {
            var cluster = clusters[i];
            Vector3 center = new Vector3(cluster.Average(val => val.x), cluster.Average(val => val.y), cluster.Average(val => val.z));
            //cluster.Add(center);
            List<Vector3> resampledPoints = new List<Vector3>();
            List<Vector3> centers = new List<Vector3>();
            centers.Add(center);
            int bucketAnglesize = 4;

            for (int k = 0; k < 100; k++) {
                Vector3[] resampled = new Vector3[360 / bucketAnglesize];
                int[] resampledCount = new int[360 / bucketAnglesize];

                for (int j = 0; j < cluster.Count; j++) {
                    float angle = Vector2.SignedAngle(new Vector2(1, 0), new Vector2(cluster[j].x - center.x, cluster[j].z - center.z)) + 180;
                    int bucket = Mathf.Clamp(Mathf.FloorToInt(angle / (bucketAnglesize)), 0, 360 / bucketAnglesize -1);
                    try {
                        resampled[bucket] += cluster[j];
                        resampledCount[bucket] += 1;
                    } catch (Exception e) {
                        Debug.LogException(e);
                    }

                }
                resampledPoints = new List<Vector3>();
                for (int j = 0; j < resampled.Length; j++) {
                    if (resampledCount[j] > 0) {
                        resampledPoints.Add(resampled[j] / resampledCount[j]);
                    }
                }
                //resampledPoints.Add(center);
                center = new Vector3(resampledPoints.Average(val => val.x), resampledPoints.Average(val => val.y), resampledPoints.Average(val => val.z));
                centers.Add(center);
            }

            float fittness = 0;
            float avgDist = tireInnerRadius;// resampledPoints.Average(val => (val - center).magnitude);
            for (int j = 0; j < resampledPoints.Count; j++) {
                fittness += Mathf.Abs((resampledPoints[j] - center).magnitude - avgDist);
            }
            fittness /= resampledPoints.Count;
            if(resampledPoints.Count > (360 / bucketAnglesize) * 0.9f) {
                if(fittness < minTittness) {
                    minTittness = fittness;
                    bestFitCenter = center;
                }
            }

            resampledPoints.AddRange(centers);
            newClusters.Add(resampledPoints);



        }
        return newClusters;



    }


    List<List<Vector3>> GenerateOutlines(Vector3[,] rasterizedPointCloud, Vector3[,] rasterizedNormals, Vector2Int res, out List<List<Vector2Int>> clusterIndices, out List<List<Vector3>> clusterNormals) {

 

        bool[,] visited = new bool[res.x, res.y];


        FilterMetric[,] filterMetrics = new FilterMetric[res.x, res.y];
        for (int y = 0; y < res.y; y++) {
            for (int x = 0; x < res.x; x++) {
                filterMetrics[x, y] = new FilterMetric(rasterizedPointCloud[x, y].y, rasterizedPointCloud[x, y], rasterizedNormals[x, y]);
            }
        }

        Vector2Int filterMetricRes = res;
        for (int i = 0; i < filterMetricDsItt; i++) {
            filterMetrics = DownsampleFilterMetric(filterMetrics, ref filterMetricRes);
        }
        filterMetrics = ExpandFilterMetric(filterMetrics, filterMetricRes);
        Vector2Int filterMetricFactor = new Vector2Int(res.x / filterMetricRes.x, res.y / filterMetricRes.y);



        bool[,] validPoint = new bool[res.x, res.y];
        for (int y = 0; y < res.y; y++) {
            for (int x = 0; x < res.x; x++) {
                float current = rasterizedPointCloud[x, y].y;
                var normal = rasterizedNormals[x, y];
                FilterMetric filterMetric = filterMetrics[Mathf.Min(x / filterMetricFactor.x, filterMetricRes.x - 1), Mathf.Min(y / filterMetricFactor.y, filterMetricRes.y - 1)];
                validPoint[x, y] = current != 0
                    && (maxFilter == -1 || current > filterMetric.max - maxFilter)
                    && (minFilter == -1 || current < filterMetric.min + minFilter)
                                    //&& (angleFilter == -1 || Vector3.Angle(Vector3.up, normal) < angleFilter)
                                    //&& (angleFilter2 == -1 || Vector3.Angle(normal, filterMetric.normal) < angleFilter2)
                                    ;
                //current > filterMetric.min + 0.001f &&
                //current > filterMetric.max - 0.003f &&
                //current > filterMetric.average - 0.002f;
            }
        }

        for (int i = 0; i < validExpandItt; i++) {
            bool[,] validPoint2 = new bool[res.x, res.y];
            for (int x = 1; x < res.x - 1; x++) {
                for (int y = 1; y < res.y - 1; y++) {

                    bool valid = false;
                    int v = 0;
                    for (int x1 = -1; x1 <= 1; x1++) {
                        for (int y1 = -1; y1 <= 1; y1++) {
                            valid |= validPoint[x + x1, y + y1];
                            v += validPoint[x + x1, y + y1] ? 1 : 0;
                        }
                    }

                    validPoint2[x, y] = v > 6;
                }
            }
            validPoint = validPoint2;
        }
        for (int i = 0; i < validRetractItt; i++) {
            bool[,] validPoint2 = new bool[res.x, res.y];
            for (int x = 1; x < res.x - 1; x++) {
                for (int y = 1; y < res.y - 1; y++) {

                    bool valid = true;
                    for (int x1 = -1; x1 <= 1 && valid; x1++) {
                        for (int y1 = -1; y1 <= 1 && valid; y1++) {
                            valid &= validPoint[x + x1, y + y1];

                        }
                    }
                    validPoint2[x, y] = valid;
                }
            }
            validPoint = validPoint2;
        }
        for (int x = 0; x < res.x; x++) {
            for (int y = 0; y < res.y; y++) {
                validPoint[x, y] &= rasterizedPointCloud[x, y] != Vector3.zero;
            }
        }
        bool[,] outlineValidPoint = new bool[res.x, res.y];

        for (int x = 1; x < res.x -1; x++) {
            for (int y = 1; y < res.y -1; y++) {
                bool valid = validPoint[x, y];
                if (valid) {
                    bool invalidNeighbor = false;
                    invalidNeighbor |= !validPoint[x - 1, y - 1];
                    invalidNeighbor |= !validPoint[x - 1, y];
                    invalidNeighbor |= !validPoint[x - 1, y + 1];

                    invalidNeighbor |= !validPoint[x, y - 1];
                    invalidNeighbor |= !validPoint[x, y ];
                    invalidNeighbor |= !validPoint[x, y + 1];

                    invalidNeighbor |= !validPoint[x + 1, y - 1];
                    invalidNeighbor |= !validPoint[x + 1, y];
                    invalidNeighbor |= !validPoint[x + 1, y + 1];
                    outlineValidPoint[x, y] = valid && invalidNeighbor;
                }
                
            }
        }
        validPoint = outlineValidPoint;
        List<Vector3> asdfasg1 = new List<Vector3>();
        List<Vector3> asdfasg2 = new List<Vector3>();
        List<Vector3> asdfasg3 = new List<Vector3>();
        for (int y = 0; y < filterMetricRes.y; y++) {
            for (int x = 0; x < filterMetricRes.x; x++) {
                asdfasg1.Add(new Vector3(filterMetrics[x, y].pos.x, filterMetrics[x, y].min, filterMetrics[x, y].pos.z));
                asdfasg2.Add(new Vector3(filterMetrics[x, y].pos.x, filterMetrics[x, y].max, filterMetrics[x, y].pos.z));
                asdfasg3.Add(new Vector3(filterMetrics[x, y].pos.x, filterMetrics[x, y].average, filterMetrics[x, y].pos.z));
            }
        }

        //InstantiatePcd(asdfasg1, Color.green);
        //InstantiatePcd(asdfasg2, Color.red);
        //InstantiatePcd(asdfasg3, Color.cyan);
        var clusters = new List<List<Vector3>>();
        clusterIndices = new List<List<Vector2Int>>();
        clusterNormals = new List<List<Vector3>>();
        for (int y = 0; y < res.y; y++) {
            for (int x = 0; x < res.x; x++) {
                if (!visited[x, y] && validPoint[x, y]) {
                    Vector3 avgNormal = Vector3.zero;
                    Queue<Vector2Int> toSearch = new Queue<Vector2Int>();
                    toSearch.Enqueue(new Vector2Int(x, y));
                    List<Vector3> tilePoints = new List<Vector3>();
                    List<Vector2Int> indices = new List<Vector2Int>();
                    List<Vector3> tileNormals = new List<Vector3>();
                    Vector2Int minGridIndex = Vector2Int.one * 10000000;
                    Vector2Int maxGridIndex = -Vector2Int.one * 10000000;
                    int safety = 0;
                    bool isTile = false;
                    while (toSearch.Count > 0 && (safety < (res.x * res.y))) {
                        safety++;
                        Vector2Int current = toSearch.Dequeue();
                        minGridIndex = Vector2Int.Min(current, minGridIndex);
                        maxGridIndex = Vector2Int.Max(current, maxGridIndex);

                        tilePoints.Add(rasterizedPointCloud[current.x, current.y]);
                        tileNormals.Add(rasterizedNormals[current.x, current.y]);
                        indices.Add(current);
                        //tileNormals.Add(rasterizedNormals[current.x, current.y]);
                        //avgNormal += rasterizedNormals[current.x, current.y];
                        visited[current.x, current.y] = true;
                        for (int xn = -1; xn <= 1; xn++) {
                            for (int yn = -1; yn <= 1; yn++) {
                                if (!(xn == 0 && yn == 0)) {
                                    Vector2Int offset = new Vector2Int(xn, yn) + current;
                                    if (offset.x >= 0 && offset.y >= 0 && offset.x < res.x && offset.y < res.y) {
                                        if (!visited[offset.x, offset.y]) {
                                            visited[offset.x, offset.y] = true;
                                            if (validPoint[offset.x, offset.y]) {//rasterizedNormals[offset.x, offset.y] != Vector3.zero &&
                                                toSearch.Enqueue(offset);
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                    if (tilePoints.Count > minClusterSize) {
                        clusters.Add(tilePoints);
                        clusterIndices.Add(indices);
                        clusterNormals.Add(tileNormals);
                    }
                }
            }
        }



        return clusters;
    }
    public void Extract(List<Vector3> p) {

       // for (int i = 0; i < previousRenderers.Count; i++) {
       //     DestroyImmediate(previousRenderers[i].gameObject);
       // }
       // previousRenderers.Clear();

        //List<Vector2> points = new List<Vector2>();
        //System.Random rand = new System.Random(0);
        //
        //// Function to add noise to a point
        //Vector2 AddNoise(Vector2 point, float noiseLevel) {
        //    return point + new Vector2(
        //        (float)(rand.NextDouble() * 2 - 1) * noiseLevel,
        //        (float)(rand.NextDouble() * 2 - 1) * noiseLevel
        //    );
        //}
        //
        //// Full circle with center (0, 0) and radius 10
        //for (float angle = 0; angle < 2 * Math.PI; angle += 0.1f) {
        //    points.Add(AddNoise(new Vector2(10 * (float)Math.Cos(angle), 10 * (float)Math.Sin(angle)), 0.5f));
        //}
        //
        //// Full circle with center (30, 30) and radius 15
        //for (float angle = 0; angle < 2 * Math.PI; angle += 0.1f) {
        //    points.Add(AddNoise(new Vector2(30 + 15 * (float)Math.Cos(angle), 30 + 15 * (float)Math.Sin(angle)), 0.75f));
        //}
        //
        //// Half circle with center (-20, 20) and radius 12
        //for (float angle = 0; angle <= Math.PI; angle += 0.1f) {
        //    points.Add(AddNoise(new Vector2(-20 + 12 * (float)Math.Cos(angle), 20 + 12 * (float)Math.Sin(angle)), 0.6f));
        //}
        //
        //// Quarter circle with center (50, -10) and radius 8
        //for (float angle = 0; angle <= Math.PI / 2; angle += 0.1f) {
        //    points.Add(AddNoise(new Vector2(50 + 8 * (float)Math.Cos(angle), -10 + 8 * (float)Math.Sin(angle)), 0.4f));
        //}
        //
        //// Add some random noise points
        //for (int i = 0; i < 50; i++) {
        //    points.Add(new Vector2((float)rand.NextDouble() * 70 - 20, (float)rand.NextDouble() * 70 - 10));
        //}
        //
        //// Shuffle the points to ensure they're unordered
        //points = points.OrderBy(x => rand.Next()).ToList();
        //points = points.Select(val => val * 0.01f).ToList();
        //// Create CircleFinder and find circles
        //InstantiatePcd(points.Select(val => new Vector3(val.x,val.y,0.5f)).ToList(), (Color32)Color.red);
        //circles = FindCircles(points, minPointsPerCircle: 5);
        //
        //// Output results
        //Debug.Log($"Found {circles.Count} circles:");
        //foreach (var circle in circles) {
        //    Debug.Log($"Center: ({circle.Center.x:F2}, {circle.Center.y:F2}), Radius: {circle.Radius:F2}");
        //}



        p = p.Select(val => val != Vector3.zero ? refPoints.transform.TransformPoint(val) : val).ToList();
        Vector3[,] rasterizedPointCloud = new Vector3[captureRes.x, captureRes.y];
        int pi = 0;
        for (int y = 0; y < captureRes.y; y++) {
            for (int x = 0; x < captureRes.x; x++, pi++) {
                rasterizedPointCloud[x, y] = p[pi];
            }
        }



        Vector2Int dsRes = captureRes;
        Vector3[,] dsPointCloud = rasterizedPointCloud;
        for (int i = 0; i < dsItt; i++) {
            dsPointCloud = DownsamplePointCloud(dsPointCloud, ref dsRes);
        }
        //var edges = SelectEdges(dsPointCloud, dsRes);
        //InstantiatePcd(edges.ToList(), (Color32)Color.red);


        //circles = FindCircles(edges.Select(val => (Vector2)val).ToList(), minPointsPerCircle: 5);
        //
        //// Output results
        //Debug.Log($"Found {circles.Count} circles:");
        //foreach (var circle in circles) {
        //    Debug.Log($"Center: ({circle.Center.x:F2}, {circle.Center.y:F2}), Radius: {circle.Radius:F2}");
        //}
        var normals = GetNormals(dsPointCloud, dsRes);

        var clusters = ExtractClusters(dsPointCloud, normals, dsRes, out var clusterIndices, out var clusterNormals);
        //adsfasdf.Clear();
        //var clusters2 = new List<List<Vector3>>();
        //for (int i = 0; i < clusters.Length; i++) {
        //    var cluster = clusters[i];
        //    (Vector3 pc, Vector3 pn, List<Vector3> o) = FitPlaneRansac(cluster);
        //
        //    adsfasdf.Add(new ADSDAS() { color = UnityEngine.Random.ColorHSV(0, 1, 1, 1, 1, 1), p = pc, n = pn });
        //
        //    var c1 = new List<Vector3>();
        //    var c2 = new List<Vector3>();
        //
        //    for (int j = 0; j < cluster.Count; j++) {
        //        if (Vector3.Dot(cluster[j] - pc, pn) > 0) {
        //            c1.Add(cluster[j]);
        //        } else {
        //            c2.Add(cluster[j]);
        //        }
        //    }
        //    if(c1.Count > minClusterSize) {
        //        clusters2.Add(c1);
        //
        //    }
        //    if (c2.Count > minClusterSize) {
        //        clusters2.Add(c2);
        //    }
        //}

        //Vector3 ce = new Vector3(clusters[DEBUGIndex].Average(val => val.x), clusters[DEBUGIndex].Average(val => val.z), clusters[DEBUGIndex].Average(val => val.z));
        //clusters.Add(clusters[DEBUGIndex].Where(val => Vector2.Angle(val.AsVector2() - ce.AsVector2(), new Vector2(1, 0)) < 1).ToList());


        //for (int i = 0; i < clusters.Count; i++) {
        //    float[,] distanceField = new float[dsRes.x / 2, dsRes.y / 2];
        //    NavigationHelper.GenerateDistanceField(dsRes / 2, )
        //}


        List<Vector3> dsList = new List<Vector3>();
        for (int x = 0; x < dsRes.x; x++) {
            for (int y = 0; y < dsRes.y; y++) {
                dsList.Add(dsPointCloud[x, y]);
            }
        }
        InstantiatePcd(dsList, Color.white);

        for (int i = 0; i < clusters.Count; i++) {

            InstantiatePcd(clusters[i], UnityEngine.Random.ColorHSV(0, 1, 1, 1, 1, 1));
        }

        //clusters = clusters.OrderByDescending(val => val.Count).ToList();
        int biggestIndex = 0;
        float biggestCount = -1000000;
        for (int i = 0; i < clusters.Count; i++) {
            float m = clusters[i].Max(val => val.y);
            if (m > biggestCount) {
                biggestCount = m;
                biggestIndex = i;
            }
        }
        var pcluster = clusters[biggestIndex];
        var pnorm = clusterNormals[biggestIndex];
        var pind = clusterIndices[biggestIndex];
        pickPosition = new Vector3(pcluster.Average(val => val.x), pcluster.Average(val => val.y), pcluster.Average(val => val.z));
        pickNormal = new Vector3(pnorm.Average(val => val.x), pnorm.Average(val => val.y), pnorm.Average(val => val.z)).normalized;
        pickCluster = new Cluster();
        pickCluster.points = pcluster;
        pickCluster.normals = pnorm;
        Vector3 clusterCenter = new Vector3(pcluster.Average(val => val.x), pcluster.Average(val => val.y), pcluster.Average(val => val.z));
        Vector3 clusterNormal = new Vector3(pnorm.Average(val => val.x), pnorm.Average(val => val.y), pnorm.Average(val => val.z));

        bool[,] occ = new bool[dsRes.x, dsRes.y];
        Vector3[,] posR = new Vector3[dsRes.x, dsRes.y];
        Vector3[,] normR = new Vector3[dsRes.x, dsRes.y];
        for (int x = 0; x < dsRes.x; x++) {
            for (int y = 0; y < dsRes.y; y++) {
                occ[x, y] = true;
            }
        }
        for (int i = 0; i < pind.Count; i++) {
            occ[pind[i].x, pind[i].y] = false;
            posR[pind[i].x, pind[i].y] = pcluster[i];
            normR[pind[i].x, pind[i].y] = pnorm[i];
        }
        List<Vector2Int> borders = new List<Vector2Int>();
        for (int x = 1; x < dsRes.x - 1; x++) {
            for (int y = 1; y < dsRes.y - 1; y++) {
                if (!occ[x, y] && (occ[x + 1, y - 1] || occ[x + 1, y + 1] || occ[x - 1, y + 1] || occ[x - 1, y - 1] ||
                                  occ[x + 1, y] || occ[x, y + 1] || occ[x - 1, y] || occ[x, y - 1])) {
                    borders.Add(new Vector2Int(x, y));
                }
            }
        }

        float avgPixelDist = 0;
        int avgPixelCount = 0;
        for (int x = 0; x < dsRes.x - 1; x += 2) {
            for (int y = 0; y < dsRes.y - 1; y += 2) {

                if (!occ[x, y] && !occ[x + 1, y] && !occ[x, y + 1]) {
                    avgPixelDist += (posR[x, y] - posR[x + 1, y]).magnitude + (posR[x, y] - posR[x, y + 1]).magnitude;
                    avgPixelCount += 2;
                }
            }
        }
        avgPixelDist /= avgPixelCount;
        float distanceFieldCutoff = gripperRadius / avgPixelDist;
        var distanceField = new float[dsRes.x, dsRes.y];
        NavigationHelper.GenerateFlowField(distanceField, occ, dsRes, borders);
        debugTex = new Texture2D(dsRes.x, dsRes.y, TextureFormat.RGBA32, false);
        debugTex.filterMode = FilterMode.Point;

        for (int x = 0; x < dsRes.x; x++) {
            for (int y = 0; y < dsRes.y; y++) {
                debugTex.SetPixel(x, y, new Color(distanceField[x, y] / 20, distanceField[x, y] / 20, distanceField[x, y] / 20, 1));
            }
        }
        debugTex.Apply();

        float max = 0;
        float minCenterDist = float.MaxValue;
        Vector2Int pickInd = new Vector2Int();
        for (int x = 0; x < dsRes.x; x++) {
            for (int y = 0; y < dsRes.y; y++) {
                if (distanceField[x, y] != float.MaxValue && Mathf.Min(distanceField[x, y], distanceFieldCutoff) >= max) {

                    if (distanceField[x, y] >= distanceFieldCutoff) {
                        float centerDist = (posR[x, y] - clusterCenter).magnitude;
                        if (centerDist < minCenterDist) {
                            minCenterDist = centerDist;
                            max = distanceFieldCutoff;
                            pickInd = new Vector2Int(x, y);
                        }
                    } else if (minCenterDist == float.MaxValue) {
                        max = distanceField[x, y];
                        pickInd = new Vector2Int(x, y);
                    }

                }
            }
        }

        pickPosition = posR[pickInd.x, pickInd.y];
        pickNormal = clusterNormal; //normR[pickInd.x, pickInd.y];
        pickTangent = Vector3.Cross(pickNormal, (pickPosition - clusterCenter)).normalized;
        pickTangent *= -Mathf.Sign(Vector3.Dot(tcpTransform.right, pickTangent));
    }
    public Texture2D debugTex;
    public struct ADSDAS {
        public Vector3 p;
        public Vector3 n;
        public Color color;
    }
    List<ADSDAS> adsfasdf = new List<ADSDAS>();
    public int validExpandItt = 4;
    public int validRetractItt = 4;
    public int dsItt = 4;
    public List<Circle> circles;
    public Vector2Int captureRes;

    void asdf() {

        //return ZividClient.Capture("127.0.0.1", "capture").Select(val => val == Vector3.zero ? val : cameraTransform.TransformPoint(new Vector3(val.x * 1.002f, val.y / 1.002f, val.z))).ToArray();
        var p = ZividClient.Capture();
        //p = p.Select(val => val == Vector3.zero ? val : cameraTransform.TransformPoint(val)).ToArray();

        InstantiatePcd(p.ToList(), (Color32)Color.white);



    }





    public Vector3[,] GetNormals(Vector3[,] rasterizedPointCloud, Vector2Int res = new Vector2Int()) {
        if (res == new Vector2Int()) {
            res = captureRes;
        }
        System.Diagnostics.Stopwatch sw = new System.Diagnostics.Stopwatch();
        sw.Start();

        Vector3[,] normals = new Vector3[res.x, res.y];

        for (int y = 0; y < res.y; y++) {
            for (int x = 0; x < res.x; x++) {
                Vector3 c = rasterizedPointCloud[x, y];
                //Vector3 e = Vector3.zero;
                //Vector3 s = Vector3.zero;
                //Vector3 n = Vector3.zero;
                //Vector3 w = Vector3.zero;


                var normal = Vector3.zero;
                if (x < res.x - 1 && y < res.y - 1) {
                    Vector3 e = rasterizedPointCloud[x + 1, y];
                    Vector3 n = rasterizedPointCloud[x, y + 1];
                    if (c != Vector3.zero && e != Vector3.zero && n != Vector3.zero) {
                        var rn = -Vector3.Cross((n - c).normalized, (e - c).normalized).normalized;
                        //rn *= Mathf.Sign(Vector3.Dot(rn, Vector3.up));
                        normal += rn;

                    }
                }

                if (x > 0 && y > 0) {
                    Vector3 s = rasterizedPointCloud[x - 1, y];
                    Vector3 w = rasterizedPointCloud[x, y - 1];
                    if (c != Vector3.zero && w != Vector3.zero && s != Vector3.zero) {
                        var rn = Vector3.Cross((c - s).normalized, (c - w).normalized).normalized;
                        // rn *= Mathf.Sign(Vector3.Dot(rn, Vector3.up));
                        normal += rn;

                    }
                }

                if (normal != Vector3.zero) {
                    normals[x, y] = normal.normalized;
                }
            }
        }

        Debug.Log("GetNormals took: " + sw.ElapsedMilliseconds); sw.Restart();
        return normals;
    }
    public FilterMetric[,] DownsampleFilterMetric(FilterMetric[,] original, ref Vector2Int r) {
        r /= 2;
        FilterMetric[,] ds = new FilterMetric[r.x, r.y];
        for (int y = 0; y < r.y; y++) {
            for (int x = 0; x < r.x; x++) {
                List<FilterMetric> valid = new List<FilterMetric>(4);
                FilterMetric c = original[x * 2, y * 2];
                if (c.average != 0) {
                    valid.Add(c);
                }
                c = original[x * 2 + 1, y * 2];
                if (c.average != 0) {
                    valid.Add(c);
                }
                c = original[x * 2, y * 2 + 1];
                if (c.average != 0) {
                    valid.Add(c);
                }
                c = original[x * 2 + 1, y * 2 + 1];
                if (c.average != 0) {
                    valid.Add(c);
                }
                if (valid.Count > 0) {
                    Vector3 p = new Vector3();
                    for (int i = 0; i < valid.Count; i++) {
                        p += valid[i].pos;
                    }
                    p /= valid.Count;

                    Vector3 n = new Vector3();
                    for (int i = 0; i < valid.Count; i++) {
                        n += valid[i].normal;
                    }
                    n /= valid.Count;

                    ds[x, y] = new FilterMetric(valid.Min(val => val.min), valid.Average(val => val.max), valid.Average(val => val.average), p, n);
                }
            }
        }
        return ds;
    }

    public FilterMetric[,] ExpandFilterMetric(FilterMetric[,] original, Vector2Int r) {
        FilterMetric[,] ds = new FilterMetric[r.x, r.y];
        for (int y = 0; y < r.y; y++) {
            for (int x = 0; x < r.x; x++) {
                List<FilterMetric> valid = new List<FilterMetric>(9);
                FilterMetric c;

                for (int oy = -1; oy <= 1; oy++) {
                    for (int ox = -1; ox <= 1; ox++) {
                        int tx = x + ox;
                        int ty = y + oy;
                        if (tx >= 0 && tx < r.x && ty >= 0 && ty < r.y) {
                            c = original[tx, ty];
                            if (c.average != 0) {
                                valid.Add(c);
                            }
                        }

                    }
                }
                if (valid.Count > 0) {
                    ds[x, y] = new FilterMetric(valid.Min(val => val.min), valid.Max(val => val.max), valid.Average(val => val.average), original[x, y].pos, original[x, y].normal);
                }
            }
        }
        return ds;
    }
    public Cluster pickCluster;
    public class Cluster {
        public List<Vector3> points;
        public List<Vector3> normals;
        public List<Vector3> pickPoints;
    }
    public struct FilterMetric {
        public Vector3 pos;
        public Vector3 normal;
        public float min;
        public float max;
        public float average;
        public FilterMetric(float initial, Vector3 pos, Vector3 normal) {
            this.min = initial;
            this.max = initial;
            this.average = initial;
            this.pos = pos;
            this.normal = normal;
        }
        public FilterMetric(float min, float max, float average, Vector3 pos, Vector3 normal) {
            this.min = min;
            this.max = max;
            this.average = average;
            this.pos = pos;
            this.normal = normal;
        }
    }
    public int filterMetricDsItt = 4;

    public float angleFilter = 5f;
    public float angleFilter2 = 5f;
    public float maxFilter = 0.001f;
    public float minFilter = 0.001f;
    public int minClusterSize = 1000;

    public List<List<Vector3>> ExtractClusters(Vector3[,] rasterizedPointCloud, Vector3[,] rasterizedNormals, Vector2Int res, out List<List<Vector2Int>> clusterIndices, out List<List<Vector3>> clusterNormals) {

        bool[,] visited = new bool[res.x, res.y];


        FilterMetric[,] filterMetrics = new FilterMetric[res.x, res.y];
        for (int y = 0; y < res.y; y++) {
            for (int x = 0; x < res.x; x++) {
                filterMetrics[x, y] = new FilterMetric(rasterizedPointCloud[x, y].y, rasterizedPointCloud[x, y], rasterizedNormals[x, y]);
            }
        }

        Vector2Int filterMetricRes = res;
        for (int i = 0; i < filterMetricDsItt; i++) {
            filterMetrics = DownsampleFilterMetric(filterMetrics, ref filterMetricRes);
        }
        filterMetrics = ExpandFilterMetric(filterMetrics, filterMetricRes);
        Vector2Int filterMetricFactor = new Vector2Int(res.x / filterMetricRes.x, res.y / filterMetricRes.y);



        bool[,] validPoint = new bool[res.x, res.y];
        for (int y = 0; y < res.y; y++) {
            for (int x = 0; x < res.x; x++) {
                float current = rasterizedPointCloud[x, y].y;
                var normal = rasterizedNormals[x, y];
                FilterMetric filterMetric = filterMetrics[Mathf.Min(x / filterMetricFactor.x, filterMetricRes.x - 1), Mathf.Min(y / filterMetricFactor.y, filterMetricRes.y - 1)];
                validPoint[x, y] = current != 0
                    && (maxFilter == -1 || current > filterMetric.max - maxFilter)
                    && (minFilter == -1 || current < filterMetric.min + minFilter)
                    //&& (angleFilter == -1 || Vector3.Angle(Vector3.up, normal) < angleFilter)
                    //&& (angleFilter2 == -1 || Vector3.Angle(normal, filterMetric.normal) < angleFilter2)
                                    ;
                //current > filterMetric.min + 0.001f &&
                //current > filterMetric.max - 0.003f &&
                //current > filterMetric.average - 0.002f;
            }
        }

        for (int i = 0; i < validExpandItt; i++) {
            bool[,] validPoint2 = new bool[res.x, res.y];
            for (int x = 1; x < res.x - 1; x++) {
                for (int y = 1; y < res.y - 1; y++) {

                    bool valid = false;
                    int v = 0;
                    for (int x1 = -1; x1 <= 1; x1++) {
                        for (int y1 = -1; y1 <= 1; y1++) {
                            valid |= validPoint[x + x1, y + y1];
                            v += validPoint[x + x1, y + y1] ? 1 : 0;
                        }
                    }

                    validPoint2[x, y] = v > 6;
                }
            }
            validPoint = validPoint2;
        }
        for (int i = 0; i < validRetractItt; i++) {
            bool[,] validPoint2 = new bool[res.x, res.y];
            for (int x = 1; x < res.x - 1; x++) {
                for (int y = 1; y < res.y - 1; y++) {

                    bool valid = true;
                    for (int x1 = -1; x1 <= 1 && valid; x1++) {
                        for (int y1 = -1; y1 <= 1 && valid; y1++) {
                            valid &= validPoint[x + x1, y + y1];

                        }
                    }
                    validPoint2[x, y] = valid;
                }
            }
            validPoint = validPoint2;
        }
        for (int x = 0; x < res.x; x++) {
            for (int y = 0; y < res.y; y++) {
                validPoint[x, y] &= rasterizedPointCloud[x, y] != Vector3.zero;
            }
        }

        List<Vector3> asdfasg1 = new List<Vector3>();
        List<Vector3> asdfasg2 = new List<Vector3>();
        List<Vector3> asdfasg3 = new List<Vector3>();
        for (int y = 0; y < filterMetricRes.y; y++) {
            for (int x = 0; x < filterMetricRes.x; x++) {
                asdfasg1.Add(new Vector3(filterMetrics[x, y].pos.x, filterMetrics[x, y].min, filterMetrics[x, y].pos.z));
                asdfasg2.Add(new Vector3(filterMetrics[x, y].pos.x, filterMetrics[x, y].max, filterMetrics[x, y].pos.z));
                asdfasg3.Add(new Vector3(filterMetrics[x, y].pos.x, filterMetrics[x, y].average, filterMetrics[x, y].pos.z));
            }
        }

        //InstantiatePcd(asdfasg1, Color.green);
        //InstantiatePcd(asdfasg2, Color.red);
        //InstantiatePcd(asdfasg3, Color.cyan);
        var clusters = new List<List<Vector3>>();
        clusterIndices = new List<List<Vector2Int>>();
        clusterNormals = new List<List<Vector3>>();
        for (int y = 0; y < res.y; y++) {
            for (int x = 0; x < res.x; x++) {
                if (!visited[x, y] && validPoint[x, y]) {
                    Vector3 avgNormal = Vector3.zero;
                    Queue<Vector2Int> toSearch = new Queue<Vector2Int>();
                    toSearch.Enqueue(new Vector2Int(x, y));
                    List<Vector3> tilePoints = new List<Vector3>();
                    List<Vector2Int> indices = new List<Vector2Int>();
                    List<Vector3> tileNormals = new List<Vector3>();
                    Vector2Int minGridIndex = Vector2Int.one * 10000000;
                    Vector2Int maxGridIndex = -Vector2Int.one * 10000000;
                    int safety = 0;
                    bool isTile = false;
                    while (toSearch.Count > 0 && (safety < (res.x * res.y))) {
                        safety++;
                        Vector2Int current = toSearch.Dequeue();
                        minGridIndex = Vector2Int.Min(current, minGridIndex);
                        maxGridIndex = Vector2Int.Max(current, maxGridIndex);

                        tilePoints.Add(rasterizedPointCloud[current.x, current.y]);
                        tileNormals.Add(rasterizedNormals[current.x, current.y]);
                        indices.Add(current);
                        //tileNormals.Add(rasterizedNormals[current.x, current.y]);
                        //avgNormal += rasterizedNormals[current.x, current.y];
                        visited[current.x, current.y] = true;
                        for (int xn = -1; xn <= 1; xn++) {
                            for (int yn = -1; yn <= 1; yn++) {
                                if (!(xn == 0 && yn == 0)) {
                                    Vector2Int offset = new Vector2Int(xn, yn) + current;
                                    if (offset.x >= 0 && offset.y >= 0 && offset.x < res.x && offset.y < res.y) {
                                        if (!visited[offset.x, offset.y]) {
                                            visited[offset.x, offset.y] = true;
                                            if (validPoint[offset.x, offset.y]) {//rasterizedNormals[offset.x, offset.y] != Vector3.zero &&
                                                toSearch.Enqueue(offset);
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                    if (tilePoints.Count > minClusterSize) {
                        clusters.Add(tilePoints);
                        clusterIndices.Add(indices);
                        clusterNormals.Add(tileNormals);
                    }
                }
            }
        }



        return clusters;
    }
    public static (Vector3 center, Vector3 normal, List<Vector3> inliers) FitPlaneRansac(List<Vector3> points, int maxIterations = 100, float distanceThreshold = 0.1f) {
        if (points == null || points.Count < 3)
            throw new ArgumentException("At least 3 points are required to fit a plane.");

        System.Random random = new System.Random();
        Vector3 bestNormal = Vector3.zero;
        Vector3 bestCenter = Vector3.zero;
        List<Vector3> bestInliers = new List<Vector3>();
        int maxInliers = 0;

        for (int i = 0; i < maxIterations; i++) {
            // Randomly sample 3 points
            List<Vector3> sample = points.OrderBy(x => random.Next()).Take(3).ToList();

            // Fit a plane to these 3 points
            (Vector3 center, Vector3 normal) = FitPlane(sample);

            // Count inliers
            List<Vector3> inliers = new List<Vector3>();
            foreach (Vector3 point in points) {
                if (Math.Abs(Vector3.Dot(point - center, normal)) < distanceThreshold) {
                    inliers.Add(point);
                }
            }

            // Update best model if we found more inliers
            if (inliers.Count > maxInliers) {
                maxInliers = inliers.Count;
                bestNormal = normal;
                bestCenter = center;
                bestInliers = inliers;
            }
        }

        // Refit using all inliers
        (bestCenter, bestNormal) = FitPlane(bestInliers);

        return (bestCenter, bestNormal, bestInliers);
    }

    private static (Vector3 center, Vector3 normal) FitPlane(List<Vector3> points) {
        // Calculate the center (centroid) of the points
        Vector3 center = Vector3.zero;
        foreach (var point in points)
            center += point;
        center /= points.Count;

        // Calculate the covariance matrix
        float[,] covariance = new float[3, 3];
        foreach (var point in points) {
            Vector3 diff = point - center;
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                    covariance[i, j] += diff[i] * diff[j];
        }

        // Calculate the normal using the cross product of two covariance eigenvectors
        Vector3 v1 = new Vector3(covariance[0, 0], covariance[0, 1], covariance[0, 2]);
        Vector3 v2 = new Vector3(covariance[1, 0], covariance[1, 1], covariance[1, 2]);
        Vector3 normal = Vector3.Normalize(Vector3.Cross(v1, v2));

        // Ensure the normal is pointing "up" (positive Y direction)
        if (normal.y < 0)
            normal = -normal;

        return (center, normal);
    }



    public float edgeDepthDiff = 0.01f;
    public List<Vector3> SelectEdges(Vector3[,] asdfasdf, Vector2Int r) {
        var result = new List<Vector3>();
        for (int y = 0; y < r.y; y++) {
            for (int x = 0; x < r.x; x++) {
                int i = 0;
                var res = new Vector3();
                var current = asdfasdf[x, y];

                if (x + 1 < r.x && y + 1 < r.y) {
                    if (current != Vector3.zero) {

                        var c = asdfasdf[x + 1, y];
                        if (c != Vector3.zero && Mathf.Abs(c.z - current.z) > edgeDepthDiff) {
                            result.Add(current);
                            continue;
                        }
                        c = asdfasdf[x, y + 1];
                        if (c != Vector3.zero && Mathf.Abs(c.z - current.z) > edgeDepthDiff) {
                            result.Add(current);
                            continue;
                        }
                        c = asdfasdf[x + 1, y + 1];
                        if (c != Vector3.zero && Mathf.Abs(c.z - current.z) > edgeDepthDiff) {
                            result.Add(current);
                            continue;
                        }
                    }
                }

            }
        }
        return result;
    }

    public Vector3[,] DownsamplePointCloud(Vector3[,] asdfasdf, ref Vector2Int r) {
        r /= 2;
        Vector3[,] ds = new Vector3[r.x, r.y];
        for (int y = 0; y < r.y; y++) {
            for (int x = 0; x < r.x; x++) {
                int i = 0;
                var res = new Vector3();
                var c = asdfasdf[x * 2, y * 2];
                if (c != Vector3.zero) {
                    res += c;
                    i++;
                }
                c = asdfasdf[x * 2 + 1, y * 2];
                if (c != Vector3.zero) {
                    res += c;
                    i++;
                }
                c = asdfasdf[x * 2, y * 2 + 1];
                if (c != Vector3.zero) {
                    res += c;
                    i++;
                }
                c = asdfasdf[x * 2 + 1, y * 2 + 1];
                if (c != Vector3.zero) {
                    res += c;
                    i++;
                }
                if (i > 0) {
                    ds[x, y] = res / i;
                }
            }
        }
        return ds;
    }





    public void InstantiatePcd(List<Vector3> p, Color32 c) {
        //var pcd = new PointCloudData();
        //pcd.Initialize(p, p.Select(val => c).ToList());
        //var pcdr = Instantiate(pcrPrefab);
        //pcdr.gameObject.SetActive(true);
        //pcdr.sourceData = pcd;
        //previousRenderers.Add(pcdr);
        //return pcdr;
    }
    [Serializable]
    public class Circle {
        public Vector2 Center;
        public float Radius;
        public Color color;
        public Circle(Vector2 center, float radius) {
            Center = center;
            Radius = radius;
        }
    }
    public float eps = 0.0025f;

    public List<Circle> FindCircles(List<Vector2> points, int minPointsPerCircle = 10, float maxRadius = 0.5f, float minRadius = 0.1f) {
        var circles = new List<Circle>();
        var clusters = DBSCAN(points, eps, minPointsPerCircle);
        Debug.Log(clusters.Count);
        foreach (var cluster in clusters) {
            if (cluster.Count < minPointsPerCircle) continue;
            var c = UnityEngine.Random.ColorHSV(0, 1, 1, 1, 1, 1);
            InstantiatePcd(cluster.Select(val => new Vector3(val.x, val.y, 0.5f)).ToList(), c);

            var bestCircle = RansacFitCircle(cluster, 100);
            if (bestCircle != null) {
                var refinedCircle = bestCircle;// RefineCircle(cluster, bestCircle);
                if (refinedCircle.Radius >= minRadius && refinedCircle.Radius <= maxRadius) {
                    refinedCircle.color = c;
                    circles.Add(refinedCircle);
                }
            }
        }

        return circles;
    }


    //public List<PointCloudRenderer> previousRenderers = new List<PointCloudRenderer>();

    public static void DrawCircle(Vector3 position, float radius, int segments, Color color) {
        // If either radius or number of segments are less or equal to 0, skip drawing
        if (radius <= 0.0f || segments <= 0) {
            return;
        }

        // Single segment of the circle covers (360 / number of segments) degrees
        float angleStep = (360.0f / segments);

        // Result is multiplied by Mathf.Deg2Rad constant which transforms degrees to radians
        // which are required by Unity's Mathf class trigonometry methods

        angleStep *= Mathf.Deg2Rad;

        // lineStart and lineEnd variables are declared outside of the following for loop
        Vector3 lineStart = Vector3.zero;
        Vector3 lineEnd = Vector3.zero;

        for (int i = 0; i < segments; i++) {
            // Line start is defined as starting angle of the current segment (i)
            lineStart.x = Mathf.Cos(angleStep * i);
            lineStart.y = Mathf.Sin(angleStep * i);

            // Line end is defined by the angle of the next segment (i+1)
            lineEnd.x = Mathf.Cos(angleStep * (i + 1));
            lineEnd.y = Mathf.Sin(angleStep * (i + 1));

            // Results are multiplied so they match the desired radius
            lineStart *= radius;
            lineEnd *= radius;

            // Results are offset by the desired position/origin 
            lineStart += position;
            lineEnd += position;

            // Points are connected using DrawLine method and using the passed color
            Debug.DrawLine(lineStart, lineEnd, color);
        }
    }

    private List<List<Vector2>> DBSCAN(List<Vector2> points, float eps, int minPts) {
        var clusters = new List<List<Vector2>>();
        var visited = new HashSet<Vector2>();

        foreach (var point in points) {
            if (visited.Contains(point)) continue;

            visited.Add(point);
            var neighbors = GetNeighbors(points, point, eps);

            if (neighbors.Count < minPts) continue;

            var cluster = new List<Vector2> { point };
            ExpandCluster(points, neighbors, cluster, visited, eps, minPts);
            clusters.Add(cluster);
        }

        return clusters;
    }

    private void ExpandCluster(List<Vector2> points, List<Vector2> neighbors, List<Vector2> cluster, HashSet<Vector2> visited, float eps, int minPts) {
        var queue = new Queue<Vector2>(neighbors);

        while (queue.Count > 0) {
            var point = queue.Dequeue();
            if (!visited.Contains(point)) {
                visited.Add(point);
                var newNeighbors = GetNeighbors(points, point, eps);

                if (newNeighbors.Count >= minPts) {
                    queue = new Queue<Vector2>(queue.Concat(newNeighbors.Where(p => !visited.Contains(p))));
                }
            }

            if (!cluster.Contains(point)) {
                cluster.Add(point);
            }
        }
    }

    private List<Vector2> GetNeighbors(List<Vector2> points, Vector2 point, float eps) {
        return points.Where(p => Vector2.Distance(p, point) <= eps).ToList();
    }

    private Circle RansacFitCircle(List<Vector2> points, int iterations) {
        var random = new System.Random();
        Circle bestCircle = null;
        int bestInliers = 0;

        for (int i = 0; i < iterations; i++) {
            var sample = points.OrderBy(x => random.Next()).Take(3).ToList();
            var circle = FitCircle(sample);

            if (circle == null) continue;

            int inliers = points.Count(p => IsPointOnCircle(p, circle, 2f));

            if (inliers > bestInliers) {
                bestInliers = inliers;
                bestCircle = circle;
            }
        }

        return bestCircle;
    }

    private Circle FitCircle(List<Vector2> points) {
        if (points.Count != 3) return null;

        var p1 = points[0];
        var p2 = points[1];
        var p3 = points[2];

        float ma = (p2.y - p1.y) / (p2.x - p1.x);
        float mb = (p3.y - p2.y) / (p3.x - p2.x);

        if (float.IsInfinity(ma) || float.IsInfinity(mb) || Math.Abs(ma - mb) < float.Epsilon) return null;

        float centerX = (ma * mb * (p1.y - p3.y) + mb * (p1.x + p2.x) - ma * (p2.x + p3.x)) / (2 * (mb - ma));
        float centerY = -1 * (centerX - (p1.x + p2.x) / 2) / ma + (p1.y + p2.y) / 2;

        if (float.IsNaN(centerX) || float.IsNaN(centerY)) return null;

        var center = new Vector2(centerX, centerY);
        float radius = Vector2.Distance(center, p1);

        return new Circle(center, radius);
    }

    private bool IsPointOnCircle(Vector2 point, Circle circle, float threshold) {
        float distance = Vector2.Distance(point, circle.Center);
        return Math.Abs(distance - circle.Radius) < threshold;
    }

    private Circle RefineCircle(List<Vector2> points, Circle initialCircle) {
        Vector2 centerSum = Vector2.zero;
        float radiusSum = 0;
        int count = 0;

        foreach (var point in points) {
            if (IsPointOnCircle(point, initialCircle, initialCircle.Radius * 0.1f)) {
                centerSum += point;
                radiusSum += Vector2.Distance(point, initialCircle.Center);
                count++;
            }
        }

        if (count == 0) return initialCircle;

        Vector2 refinedCenter = centerSum / count;
        float refinedRadius = radiusSum / count;

        return new Circle(refinedCenter, refinedRadius);
    }
#endif

    #region commands 


    [CommandCathegory("TirePicking")]
    [CommandName("PickTire")]
    public class PickSurfaceCommand : MissionCommand {
        public PickSurfaceCommand() { }


#if ROBOT
        protected override IEnumerator ExecuteSelf(Mission context) {
            yield return TirePickingModule.main.GoPickTire(context);
        }
#endif

        protected override void SerializeContent(JsonTextWriter writer) {

        }


        protected override void DeserializeContent(JsonReader reader) {

        }
#if UI

        public override void Compile() {
            base.Compile();
        }

        public override void Decompile() {
            base.Decompile();
        }
#endif
    }


    #endregion
}

