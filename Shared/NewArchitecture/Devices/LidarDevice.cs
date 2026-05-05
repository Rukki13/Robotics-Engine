using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TruOS.Shared;
using UnityEngine;

public class LidarDevice : RobotDevice {
    public ILidarDriver lidarDriver { get { return driver as ILidarDriver; } }

    [Realtime(Realtime.RealtimeLevel.Timed, 0.1f)]
    public List<Vector2> _worldPoints = new List<Vector2>();

    public List<Vector2> _localPoints = new List<Vector2>();
    //public List<Vector2> worldPoints { get { return _worldPoints.ToList(); } }
    //public List<Vector2> localPoints { get { return _localPoints.ToList(); } }

    public DateTime lastDataUpdate;


    public override void Initialize() {
        base.Initialize();
        operationState = OperationState.Ready;
    }

    public void SetWorldPoints(List<Vector2> points) {
        //local2world = robotTransform.localToWorldMatrix;
        //world2local = robotTransform.worldToLocalMatrix;
        if (points != null && points.Count > 0) {
            this._worldPoints = points;
            this._localPoints = points.Select(val => world2local.MultiplyPoint(val.AsVector3()).AsVector2()).ToList();
            lastDataUpdate = DateTime.Now;
        }
    }
    public void SetLocalPoints(List<Vector2> points) {
        //local2world = robotTransform.localToWorldMatrix;
        //world2local = robotTransform.worldToLocalMatrix;
        if (points != null && points.Count > 0) {
            this._localPoints = points;
            this._worldPoints = points.Select(val => local2world.MultiplyPoint(val.AsVector3()).AsVector2()).ToList();
            lastDataUpdate = DateTime.Now;
        }
    }

    Matrix4x4 local2world;
    Matrix4x4 world2local;

    protected override void Update() {
        if(operationState != OperationState.Ready) { return; }
        local2world = transform.localToWorldMatrix;
        world2local = transform.worldToLocalMatrix;

        for (int i = 0; i < _worldPoints.Count -1; i++) {
            Debug.DrawLine(_worldPoints[i].AsVector3(), _worldPoints[i +1].AsVector3(), Color.red);
        }

        if(previewMesh != null) {
            Graphics.DrawMesh(previewMesh, Matrix4x4.identity, EnvironmentPrefabs.main.pointsMaterial, 0);
        }
    }

    Mesh previewMesh;

    public override void OnReltimeUpdate() {
        base.OnReltimeUpdate();
        if (previewMesh == null) {
            previewMesh = new Mesh();
            
        }
        previewMesh.Clear();
        float y = transform.position.y;
        previewMesh.vertices = _worldPoints.Select(val => new Vector3(val.x, y, val.y)).ToArray();
        previewMesh.SetIndices(Enumerable.Range(0, previewMesh.vertexCount).ToArray(), MeshTopology.Points, 0);
    }



}
