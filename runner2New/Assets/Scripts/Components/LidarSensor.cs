using Intel.RealSense;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public  class LidarSensor : MonoBehaviour
{

    public bool DEBUG_Draw;
    [SerializeField]
    List<Vector2> _worldPoints = new List<Vector2>();
    [SerializeField]
    List<Vector2> _localPoints = new List<Vector2>();
    public List<Vector2> worldPoints { get { return _worldPoints.ToList(); } }
   public List<Vector2> localPoints { get { return _localPoints.ToList(); } }

    public DateTime lastDataUpdate;
    public void SetWorldPoints(List<Vector2> points) {
        if(points != null && points.Count > 0) {
            this._worldPoints = points;
            this._localPoints = points.Select(val => world2local.MultiplyPoint(val.AsVector3()).AsVector2()).ToList();
            lastDataUpdate = DateTime.Now;
        }
    }
    public void SetLocalPoints(List<Vector2> points) {
        if (points != null && points.Count > 0) {
            this._localPoints = points;
            this._worldPoints = points.Select(val => local2world.MultiplyPoint(val.AsVector3()).AsVector2()).ToList();
            lastDataUpdate = DateTime.Now;
        }
    }

    Matrix4x4 local2world;
    Matrix4x4 world2local;

    private void Update() {
        local2world = transform.localToWorldMatrix;
        world2local = transform.worldToLocalMatrix;
        if (DEBUG_Draw) {
            var p = worldPoints;
            for (int i = 0; i < p.Count -1; i++) {
                if((p[i] - p[i + 1]).magnitude / (p[i] + p[i + 1]).magnitude  < 0.01) {
                    Debug.DrawLine(p[i].AsVector3(), p[i + 1].AsVector3(), Color.white);

                } else {
                    Debug.DrawLine(p[i].AsVector3(), p[i + 1].AsVector3(), Color.gray);

                }
            }
        }
    }
}
