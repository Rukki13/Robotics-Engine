using System.Collections.Generic;
using System.Collections;
using System.Linq;
using UnityEngine;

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
    public Transform lidarTransform;
   
    public List<Vector3> worldHits = new List<Vector3>();
    public List<Vector2> localHits = new List<Vector2>();
    public override void Initialize() {
        base.Initialize();
        lidarTransform = GameObject.Find(lidarTransformId).transform;
    }
    // Update is called once per frame
    void Update()
    {
#if ROBOT
        worldHits.Clear();
        for (int i = 0; i < numPoints; i++) {
            Vector3 dir = Quaternion.Euler(0, Mathf.Lerp(minAngle, maxAngle, i / (float)(numPoints - 1)), 0) * lidarTransform.forward;
            if (Physics.Raycast(new Ray(lidarTransform.position, dir),  out RaycastHit hit, 20)) {
                worldHits.Add(hit.point + dir * Random.Range(-0.002f, 0.002f) * hit.distance);
            }
        }
        localHits = worldHits.Select(val => lidarTransform.InverseTransformPoint(val).AsVector2()).ToList();
        lidarDevice.SetLocalPoints(localHits);
        for (int i = 0; i < worldHits.Count - 1; i++) {
            Debug.DrawLine(worldHits[i], worldHits[i+1], Color.red);
        }
#endif
    }
}
