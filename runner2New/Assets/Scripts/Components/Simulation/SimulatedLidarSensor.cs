using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[ExecuteInEditMode]
public class SimulatedLidarSensor : LidarSensor
{
   
    // Update is called once per frame
    void FixedUpdate()
    {
    }

    private void Update() {
        var p = worldPoints;
        SetWorldPoints(DEBUG_GenerateLaserInput(transform.position, transform.forward));

        for (int i = 0; i < p.Count; i++) {
            var p0 = p[i].AsVector3();
            var p1 = p[(i + 1) % p.Count].AsVector3();
            if((p0-p1).magnitude < 0.1f) {
                Debug.DrawLine(p0,p1, Color.white);

            }
        }
    }


    List<Vector2> DEBUG_GenerateLaserInput(Vector3 laserPos, Vector3 startDir) {
        //laserPos.y = 0.1f;
        int laserCount = 300;
        var points = new List<Vector2>();
        for (int i = 0; i < laserCount; i++) {
            Vector3 dir = Quaternion.Euler(new Vector3(0, (i / (float)laserCount) * 270, 0)) * startDir;

            var hit = Physics.Raycast(new Ray(laserPos, dir), out RaycastHit hitInfo, 10);
            if (hit) {
                var hitPoint = new Vector2(hitInfo.point.x + UnityEngine.Random.Range(-0.01f, 0.01f), hitInfo.point.z + UnityEngine.Random.Range(-0.01f, 0.01f));
                points.Add(hitPoint + new Vector2(hitInfo.normal.x, hitInfo.normal.z).normalized * 0.02f);
            } else {
                points.Add(new Vector2((transform.position + dir * 100).x, (transform.position + dir * 100).z));
            }
        }
        return points;
    }
}
