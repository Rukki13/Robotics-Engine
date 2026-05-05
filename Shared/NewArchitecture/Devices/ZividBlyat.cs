using System;
using System.Collections;
using System.Collections.Generic;
using System.Net.Sockets;
using UnityEngine;
using System.Linq;
using System.Threading;
using UnityEditor;
using TruOS.Shared;
public class ZividBlyat: RobotDevice {
    public static ZividBlyat main;
    public bool DEBUGCapture;
    public bool DEBUGCaptureRGB;
    public Texture2D debugTex;
    public bool saveMesh;
    public string saveMeshPath = "Assets/zividCaputre.asset";
    public static Vector2Int captureRes = new Vector2Int(1944, 1200);
    
    public bool setCalibrationMat;
    public string calibrationOutput = "0.172572, -0.209198,  0.962525,  298.451111], \r\n  [-0.714509, -0.699219, -0.023865,  21.362930], \r\n  [ 0.678009, -0.683614, -0.270140, -59.195988], \r\n  [ 0.000000,  0.000000,  0.000000,  1.000000";
    public float[] calibrationValues = new float[] {
        0.99908f ,  -0.00704f,    0.04227f , -70.10532f,
     0.04054f ,  -0.16444f   ,-0.98555f ,-213.42789f,
     0.01388f,    0.98636f ,  -0.164f ,   -93.10307f,
     0.0f ,        0.0f   ,     0.0f     ,    1.0f
    };
    //[[   0.99908   -0.00704    0.04227  -70.10532]
    //[   0.04054   -0.16444   -0.98555 -213.42789]
    //[   0.01388    0.98636   -0.164    -93.10307]
    //[   0.         0.         0.         1.     ]]

    public override void Initialize() {
        base.Initialize();
        main = this;
        zividServerIP = ip;
    }
   
    public int downsampleFactor =1;

    [ExportFunction("CaptureDepth")]
    public void CaptureDepth() {
        try {
            Capture(zividServerIP, "D", out Vector3[] p, out _);

        } catch (Exception e) {
            Debug.LogException(e);
        }
    }

    //public bool logURCalibrationMatrix;
    //public string urCalibrationMatrix;
    //public List<Matrix4x4> clibrationMatricesList;
    protected override void Update() {
        base.Update();
        //if (logURCalibrationMatrix) {
        //    var urRobotState = FindObjectOfType<URRobotManager>().urRobotState;
        //    //Quaternion rot = URRobotManager.URRotationToQuaternion(urRobotState.Tcp[3], urRobotState.Tcp[4], urRobotState.Tcp[5]);
        //    //var urPos = new Vector3(-urRobotState.Tcp[0], urRobotState.Tcp[1], urRobotState.Tcp[2]);
        //    //Quaternion urRot = new Quaternion(rot.x, -rot.y, -rot.z, rot.w);
        //    var urPos = new Vector3(urRobotState.Tcp[0], urRobotState.Tcp[1], urRobotState.Tcp[2]);
        //    Quaternion rot = Quaternion.Euler(urRobotState.Tcp[3] * Mathf.Rad2Deg, urRobotState.Tcp[4] * Mathf.Rad2Deg, urRobotState.Tcp[5] * Mathf.Rad2Deg);
        //    var currentMatrix = Matrix4x4.TRS(urPos * 1000, rot, Vector3.one);
        //    clibrationMatricesList.Add(currentMatrix);
        //    urCalibrationMatrix = 
        //        currentMatrix.m00 + " " + currentMatrix.m01 + " " + currentMatrix.m02 + " " + currentMatrix.m03 + " " +
        //        currentMatrix.m10 + " " + currentMatrix.m11 + " " + currentMatrix.m12 + " " + currentMatrix.m13 + " " +
        //        currentMatrix.m20 + " " + currentMatrix.m21 + " " + currentMatrix.m22 + " " + currentMatrix.m23 + " " +
        //        currentMatrix.m30 + " " + currentMatrix.m31 + " " + currentMatrix.m32 + " " + currentMatrix.m33;
        //}
        if (setCalibrationMat) {
            setCalibrationMat = false;
            calibrationValues = calibrationOutput.Replace("\r", "").Replace("\n", "").Replace("[", "").Replace("]", "").Split(" ", StringSplitOptions.RemoveEmptyEntries).Select(val => float.Parse(val)).ToArray();
            Matrix4x4 calMatUnity = new Matrix4x4();
            calMatUnity.m00 = calibrationValues[0];
            calMatUnity.m01 = -calibrationValues[1];
            calMatUnity.m02 = -calibrationValues[2];
            calMatUnity.m03 = -calibrationValues[3] / 1000;

            calMatUnity.m10 = -calibrationValues[4];
            calMatUnity.m11 = calibrationValues[5];
            calMatUnity.m12 = calibrationValues[6];
            calMatUnity.m13 = calibrationValues[7] / 1000;

            calMatUnity.m20 = -calibrationValues[8];
            calMatUnity.m21 = calibrationValues[9];
            calMatUnity.m22 = calibrationValues[10];
            calMatUnity.m23 = calibrationValues[11] / 1000;

            calMatUnity.m30 = -calibrationValues[12];
            calMatUnity.m31 = calibrationValues[13];
            calMatUnity.m32 = calibrationValues[14];
            calMatUnity.m33 = calibrationValues[15];

            transform.localPosition = calMatUnity.GetPosition();
            transform.localRotation = calMatUnity.rotation;
        }
        if (DEBUGCapture) {
            DEBUGCapture = false;
            var points = Capture(downsampleFactor);
            Mesh mesh = new Mesh();
            mesh.vertices = points.ToArray();
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetIndices(Enumerable.Range(0, mesh.vertices.Length).ToArray(), MeshTopology.Points, 0);

            GetComponent<MeshFilter>().mesh = mesh; 
        }
        if (DEBUGCaptureRGB) {
            DEBUGCaptureRGB = false;
            Mesh mesh = new Mesh();
            CaptureRGBA(out var verts, out var cols);
            mesh.vertices = verts;
            mesh.colors32 = cols;
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetIndices(Enumerable.Range(0, mesh.vertices.Length).ToArray(), MeshTopology.Points, 0);
            GetComponent<MeshFilter>().mesh = mesh;
            debugTex = new Texture2D(1944, 1200);
            debugTex.SetPixels32(cols);
            debugTex.Apply();
        }

        if (saveMesh) {
            saveMesh = false;
#if UNITY_EDITOR
            AssetDatabase.CreateAsset(GetComponent<MeshFilter>().mesh, saveMeshPath);

#endif
        }
    }
    public  string ip = "127.0.0.1";

    public static string zividServerIP = "127.0.0.1";
    public static Vector3[] Capture(int downsampleFactor = 1) {
        //Thread.Sleep(500);
        //return ZividClient.Capture("127.0.0.1", "capture").Select(val => val == Vector3.zero ? val : cameraTransform.TransformPoint(new Vector3(val.x * 1.002f, val.y / 1.002f, val.z))).ToArray();
        Capture(zividServerIP, "D", out Vector3[] p, out _);
        if(downsampleFactor > 1) {
            List<Vector3> downsampled = new List<Vector3>();
            int i = 0;
            for (int y = 0; y < captureRes.y / downsampleFactor; y++) {
                for (int x = 0; x < captureRes.x / downsampleFactor; x++) {
                    downsampled.Add(p[x * downsampleFactor + y * captureRes.x * downsampleFactor]);
                    i += downsampleFactor;
                }
                i += captureRes.x * downsampleFactor;

            }
            return downsampled.ToArray();
        }
        return p;
    }
    public static void CaptureRGBA(out Vector3[] p, out Color32[] c) {
       // Thread.Sleep(500);
        //return ZividClient.Capture("127.0.0.1", "capture").Select(val => val == Vector3.zero ? val : cameraTransform.TransformPoint(new Vector3(val.x * 1.002f, val.y / 1.002f, val.z))).ToArray();
        Capture(zividServerIP, "CD", out p, out c);
    }
    public static void Capture(String server, String message, out Vector3[] points, out Color32[] colors) {
        try {

            // Create a TcpClient.
            // Note, for this client to work you need to have a TcpServer
            // connected to the same address as specified by the server, port
            // combination.
            Int32 port = 52321;
            // Prefer using declaration to ensure the instance is Disposed later.
            using TcpClient client = new TcpClient(server, port);
            client.ReceiveTimeout = 30000;
            client.SendTimeout = 30000;
            // Translate the passed message into ASCII and store it as a Byte array.
            Byte[] data = System.Text.Encoding.ASCII.GetBytes(message);

            // Get a client stream for reading and writing.
            NetworkStream stream = client.GetStream();

            // Send the message to the connected TcpServer.
            stream.Write(data, 0, data.Length);

            Console.WriteLine("Sent: {0}", message);

            // Receive the server response.

            // Buffer to store the response bytes.
            if (message.StartsWith("D")) {
                data = new Byte[27993600];
            } else if (message.StartsWith("C")) {
                data = new Byte[27993600 + 9331200];
            }
            // String to store the response ASCII representation.
            String responseData = String.Empty;

            // Read the first batch of the TcpServer response bytes.
            Int32 bytes = stream.Read(data, 0, data.Length);

            var floatArray2 = new float[27993600 / 4];
            Buffer.BlockCopy(data, 0, floatArray2, 0, 27993600);
            points = new Vector3[floatArray2.Length / 3];
            for (int i = 0; i < floatArray2.Length; i += 3) {
                //float x = floatArray2[i];
                //float y = -floatArray2[i + 2];
                //float z = -floatArray2[i + 1];
                float x = -floatArray2[i];
                float y = floatArray2[i + 1];
                float z = floatArray2[i + 2];
                if (float.IsNaN(x) || float.IsNaN(y) || float.IsNaN(z)) {
                    points[i / 3] = new Vector3();
                } else {
                    points[i / 3] = new Vector3(x, y, z) * 0.001f;
                }

            }

            if (message.StartsWith("C")) {
                colors = new Color32[9331200 / 4];
                byte[] colorsBytes = new byte[9331200];
                Buffer.BlockCopy(data, 27993600, colorsBytes, 0, 9331200);
                for (int i = 0; i < colors.Length; i++) {
                    colors[i] = new Color32(colorsBytes[i * 4 + 0], colorsBytes[i * 4 + 1], colorsBytes[i * 4 + 2], colorsBytes[i * 4 + 3]);
                }
            } else {
                colors = null;
            }
            client.Dispose();
            return;
            // Explicit close is not necessary since TcpClient.Dispose() will be
            // called automatically.
            // stream.Close();
            // client.Close();
        } catch (ArgumentNullException e) {
            Console.WriteLine("ArgumentNullException: {0}", e);
            Debug.LogException(e);
        } catch (SocketException e) {
            Console.WriteLine("SocketException: {0}", e);
            Debug.LogException(e);
        }
        points = null;
        colors = null;
        Console.WriteLine("\n Press Enter to continue...");
        Console.Read();
    }
   
}
