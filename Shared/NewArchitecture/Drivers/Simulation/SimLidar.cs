using System.Collections.Generic;
using System.Collections;
using System.Linq;
using UnityEngine;
using TruOS.Shared;

public class SimLidar : Driver, ILidarDriver
{

    [Configurable]
    public LidarDevice lidarDevice;

    [Configurable]
    public int numPoints;
    [Configurable]
    public float minAngle;
    [Configurable]
    public float maxAngle;
    [Configurable]
    public string lidarTransformId;
    public Transform simulatedLidarTransform;
    [Configurable]
    public float noise = 0.01f;

    public List<Vector3> worldHits = new List<Vector3>();
    public List<Vector2> localHits = new List<Vector2>();

    public Vector2 debugPoint;
    public override void Initialize() {
        base.Initialize();
        if (ownership == Ownership.Local) {


            simulatedLidarTransform = GameObject.Find(lidarTransformId).transform;
            operationState = OperationState.Ready;
        }
    }

    public bool useNoAlloc;
    RaycastHit[] hits = new RaycastHit[1];
    // Update is called once per frame
    protected override void Update()
    {
        if (operationState != OperationState.Ready) { return; }

        base.Update();
#if ROBOT
        worldHits.Clear();
        localHits.Clear();
        if (useNoAlloc) {
            for (int i = 0; i < numPoints; i++) {
                Vector3 dir = Quaternion.Euler(0, Mathf.Lerp(minAngle, maxAngle, i / (float)(numPoints - 1)), 0) * simulatedLidarTransform.forward;
                if (Physics.RaycastNonAlloc(new Ray(simulatedLidarTransform.position, dir), hits, 20) > 0) {
                    var hit = hits[0];
                    worldHits.Add(hit.point + dir * Random.Range(-noise, noise) * hit.distance);

                }
            }
        } else {
            for (int i = 0; i < numPoints; i++) {
                Vector3 dir = Quaternion.Euler(0, Mathf.Lerp(minAngle, maxAngle, i / (float)(numPoints - 1)), 0) * simulatedLidarTransform.forward;
                if (Physics.Raycast(new Ray(simulatedLidarTransform.position, dir), out RaycastHit hit, 20)) {
                    worldHits.Add(hit.point + dir * Random.Range(-noise, noise) * hit.distance);

                }
            }
        }

        localHits = worldHits.Select(val => simulatedLidarTransform.InverseTransformPoint(val).AsVector2()).ToList();
        lidarDevice.SetLocalPoints(localHits.ToList());
        for (int i = 0; i < worldHits.Count - 1; i++) {
            Debug.DrawLine(worldHits[i], worldHits[i+1], Color.red);
        }

        for (int i = 0; i < localHits.Count - 1; i++) {
            Debug.DrawLine(simulatedLidarTransform.TransformPoint(localHits[i].AsVector3()), simulatedLidarTransform.TransformPoint(localHits[i + 1].AsVector3()), Color.blue);
        }
#endif
    }
}
