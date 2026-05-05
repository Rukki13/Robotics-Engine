using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using RosSharp;
using TruOS.Shared;
public class Ros3DCameraDriver : RobotDevice {
    [Configurable]
    public string topicName = "/camera/depth/color/points";

    [Configurable]
    public RosDevice ros;
    void Start() {
        Debug.Log("Subscribe " + topicName);
        ros.Subscribe<RosSharp.RosBridgeClient.MessageTypes.Sensor.PointCloud2>(topicName, OnScan);

    }

    public static List<Vector3> ToVector3List(RosSharp.RosBridgeClient.MessageTypes.Sensor.PointCloud2 msg) {
        var points = new List<Vector3>();

        // --- Determine field offsets ---
        int offsetX = -1, offsetY = -1, offsetZ = -1;
        foreach (var field in msg.fields) {
            if (field.name == "x") offsetX = (int)field.offset;
            if (field.name == "y") offsetY = (int)field.offset;
            if (field.name == "z") offsetZ = (int)field.offset;
        }

        if (offsetX < 0 || offsetY < 0 || offsetZ < 0) {
            Debug.LogError("PointCloud2 message missing x, y, or z fields!");
            return points;
        }

        int pointStep = (int)msg.point_step;
        int rowStep = (int)msg.row_step;
        int height = (int)msg.height;
        int width = (int)msg.width;

        // Convert byte[] to Vector3s
        int totalPoints = width * height;
        byte[] data = msg.data;
        points.Capacity = totalPoints;

        for (int h = 0; h < height; h++) {
            for (int w = 0; w < width; w++) {
                int pointIndex = h * rowStep + w * pointStep;

                float x = BitConverter.ToSingle(data, pointIndex + offsetX);
                float y = BitConverter.ToSingle(data, pointIndex + offsetY);
                float z = BitConverter.ToSingle(data, pointIndex + offsetZ);

                // Optionally filter out invalid points
                if (float.IsNaN(x) || float.IsNaN(y) || float.IsNaN(z))
                    continue;

                points.Add(new Vector3(x, y, z));
            }
        }

        return points;
    }

    void OnScan(RosSharp.RosBridgeClient.MessageTypes.Sensor.PointCloud2 msg) {
        Debug.Log("Receive " + topicName);
        var points = ToVector3List(msg);
        SetLocalPoints(points);
    }



    public bool DEBUG_Draw;
    [SerializeField]
    List<Vector3> _worldPoints = new List<Vector3>();
    [SerializeField]
    List<Vector3> _localPoints = new List<Vector3>();
    public List<Vector3> worldPoints { get { return _worldPoints.ToList(); } }
    public List<Vector3> localPoints { get { return _localPoints.ToList(); } }

    public DateTime lastDataUpdate;
    public void SetWorldPoints(List<Vector3> points) {
        if (points != null && points.Count > 0) {
            this._worldPoints = points;
            this._localPoints = points.Select(val => world2local.MultiplyPoint(val)).ToList();
            lastDataUpdate = DateTime.Now;
        }
    }

    public float maxDist = 5;
    public void SetLocalPoints(List<Vector3> points) {
        points = points.Where(val => val.x < maxDist).ToList();
        if (points != null && points.Count > 0) {
            this._localPoints = points;
            this._worldPoints = points.Select(val => local2world.MultiplyPoint(val)).ToList();
            lastDataUpdate = DateTime.Now;
        }
    }

    Matrix4x4 local2world;
    Matrix4x4 world2local;
    public Mesh m;
    private void Update() {
        local2world = transform.localToWorldMatrix;
        world2local = transform.worldToLocalMatrix;
        if (m == null) {
            m = new Mesh();
            
        }

        m.Clear();
        m.vertices = worldPoints.ToArray();
        m.SetIndices(Enumerable.Range(0, m.vertices.Length).ToArray(), MeshTopology.Points, 0);
        Graphics.DrawMesh(m, Matrix4x4.identity, null, 0);
        if (DEBUG_Draw) {
            var p = worldPoints;
            for (int i = 0; i < p.Count - 1; i++) {
                if ((p[i] - p[i + 1]).magnitude / (p[i] + p[i + 1]).magnitude < 0.01) {
                    Debug.DrawLine(p[i], p[i + 1], Color.white);

                } else {
                    Debug.DrawLine(p[i], p[i + 1], Color.gray);

                }
            }
        }
    }
}
