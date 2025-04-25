using Navigation;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

[Serializable]
public class NavigationPath2 {


    public NavigationStatus status = NavigationStatus.Planning;
    [Serializable]
    public struct PathPoint {
        public Vector2 pos;
        public Vector2 dir;
        public bool backward;
        public PathPoint(Vector2 pos, Vector2 dir, bool backward = false) {
            this.pos = pos;
            this.dir = dir;
            this.backward = backward;
        }
    }

    public bool allowReplanning = true;
    public NavigationAgent agent;
    public Vector2 targetPosition;
    public Vector2 targetDirection;

    public bool valid;

    public List<PathPoint> poses = new List<PathPoint>();
    public int currentIndex;

    public bool initialRotation;
    public bool targetReached;
    public bool done;
    public bool aborted;
    public bool backward;

    //public NavigationPath2(Vector2 targetPos, NavigationAgent agent, List<Vector2> positions, Vector2 finalDirection, bool allowReplaning = true) {//, List<float> edgeDistances
    //    initialRotation = false;
    //    targetReached = false;
    //    this.valid = positions != null;
    //    this.agent = agent;
    //    this.positions = positions;
    //    this.targetDirection = finalDirection;
    //    this.allowReplanning = allowReplaning;
    //    replanStopwatch.Start();
    //
    //
    //    targetPosition = targetPos;
    //
    //    if (!valid) {
    //        return;
    //    }
    //    currentIndex = 0;
    //}

    public NavigationPath2(NavigationAgent agent, List<PathPoint> positions, bool allowReplaning = true) {//, List<float> edgeDistances
        initialRotation = false;
        targetReached = false;
        this.valid = positions != null;
        this.agent = agent;
        this.poses = positions;
        this.allowReplanning = allowReplaning;
        replanStopwatch.Start();

        if (!valid) {
            return;
        }
        currentIndex = 0;
    }


    System.Diagnostics.Stopwatch replanStopwatch = new System.Diagnostics.Stopwatch();


    public bool Replan() {
        //if (replanStopwatch.ElapsedMilliseconds < 1000) {
        //    return false;
        //}
        //replanStopwatch.Restart();
        //var newPath = NavigationMap2.main.GetPath(agent, targetPosition, targetDirection);
        //valid = newPath.valid;
        //currentIndex = 0;
        //poses = newPath.poses;
        //initialRotation = false;
        //targetReached = false;
        //return valid;
        return false;
    }


    public float GetRemainingDistance(Vector2 agentPos) {
        if (done || targetReached) {
            return 0;
        }

        var pathPoint = GetCurrentPathPoint(agentPos);
        float remainingDistance = 0;
        Vector2 lastPoint = pathPoint.pos;
        for (int i = currentIndex + 1; i < poses.Count; i++) {
            remainingDistance += (poses[i].pos - lastPoint).magnitude;
            lastPoint = poses[i].pos;
        }
        return remainingDistance;
    }

    public PathPoint GetCurrentPathPoint(Vector2 agentPos) {
        float t;

        if (!targetReached) {
            if (currentIndex >= poses.Count) {
                currentIndex = poses.Count - 1;
                targetReached = true;
            }
            while (true) {
                Vector2 c1 = poses[currentIndex].pos;
                Vector2 c2 = poses[currentIndex + 1].pos;

                t = Vector2.Dot((c2 - c1).normalized, agentPos - c1) / (c2 - c1).magnitude;

                if (t >= 1) {
                    currentIndex++;
                    if (currentIndex >= poses.Count - 1) {
                        targetReached = true;
                        break;
                    }
                } else {
                    break;
                }
            }
        } else {
            t = 1;
        }
        return EvaluateAtT(t, currentIndex);
    }
    public void GetIntentionSignals(out bool blinkRight, out bool blinkLeft) {
        blinkRight
            = false;
        blinkLeft = false;
        //float maxAngle = 0;
        //for (int i = currentIndex; i < positions.Count && i < currentIndex + 4; i++) {
        //    var currentAngle = EvaluateAtT(0.5f, i).anglesPerMeter;
        //    if (Mathf.Abs(currentAngle) > Mathf.Abs(maxAngle)) {
        //        maxAngle = currentAngle;
        //    }
        //}
        //if (maxAngle > 20f) {
        //    blinkRight = false;
        //    blinkLeft = true;
        //} else if (maxAngle < -20f) {
        //    blinkRight = true;
        //    blinkLeft = false;
        //} else {
        //    blinkRight = false;
        //    blinkLeft = false;
        //}

    }
    private Vector2 GetPointBicubic(float t, Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3) {
        float cx = 3 * (p1.x - p0.x);
        float cy = 3 * (p1.y - p0.y);
        float bx = 3 * (p2.x - p1.x) - cx;
        float by = 3 * (p2.y - p1.y) - cy;
        float ax = p3.x - p0.x - cx - bx;
        float ay = p3.y - p0.y - cy - by;
        float Cube = t * t * t;
        float Square = t * t;
        float resX = (ax * Cube) + (bx * Square) + (cx * t) + p0.x;
        float resY = (ay * Cube) + (by * Square) + (cy * t) + p0.y;
        return new Vector2(resX, resY);
    }
    public PathPoint EvaluateAtT(float t, int index) {
        float mag = (poses[index].pos - poses[index + 1].pos).magnitude;
        bool bwd = poses[index + 1].backward;
       
        if(index == 0 || index >= poses.Count - 2) {
            float catmullT = t;
           
            Vector2 p0 = poses[index].pos + poses[index].dir * mag * (bwd ? -1 : 1) * 0.25f;
            Vector2 p1 = poses[index].pos;
            Vector2 p2 = poses[index + 1].pos;
            Vector2 p3 = poses[index + 1].pos - poses[index + 1].dir * mag * (bwd ? -1 : 1) * 0.25f;
            var pos = GetPointBicubic(catmullT, p1, p0, p3, p2);
            var dir = (GetPointBicubic(Mathf.Clamp01(catmullT + 0.1f), p1, p0, p3, p2) - GetPointBicubic(Mathf.Clamp01(catmullT - 0.1f), p0, p1, p2, p3)).normalized;


            return new PathPoint(pos, dir * (bwd ? -1 : 1), bwd);
        } else {


            Vector2 p0 = poses[Mathf.Max(index - 1, 0)].pos;
            Vector2 p1 = poses[index].pos;
            Vector2 p2 = poses[Mathf.Min(poses.Count - 1, (index + 1))].pos;
            Vector2 p3 = poses[Mathf.Min(poses.Count - 1, (index + 2))].pos;


            float catmullT = t;
            for (int i = 0; i < 10; i++) {
                Vector2 catmullPos = GetCatmullRomPosition(catmullT, p0, p1, p2, p3);
                float newCatmull = Vector2.Dot((p2 - p1).normalized, catmullPos - p1) / (p2 - p1).magnitude;
                catmullT = Mathf.Clamp01(catmullT + (t - newCatmull));
            }

            CatmullRom(catmullT, p0, p1, p2, p3, out Vector2 pos, out Vector2 deriv);


            return new PathPoint(pos, deriv.normalized * (bwd ? -1 : 1), bwd);

        }


        


    }

    [System.Diagnostics.Conditional("UNITY_EDITOR")]
    public void DebugDraw() {
        if (!valid) { return; }
        for (int i = 0; i < poses.Count; i++) {
            Vector2 p0 = poses[Mathf.Max(i - 1, 0)].pos;
            Vector2 p1 = poses[i].pos;
            Vector2 p2 = poses[Mathf.Min(poses.Count - 1, (i + 1))].pos;
            Vector2 p3 = poses[Mathf.Min(poses.Count - 1, (i + 2))].pos;

          

            Vector2 p0p1 = (p1 - p0).normalized;
            Vector2 p1p2 = (p2 - p1).normalized;
            Vector2 p2p3 = (p3 - p2).normalized;


            Vector2 tangent1 = new Vector2(-(p0p1 + p1p2).y / 2, (p0p1 + p1p2).x / 2);
            Vector2 tangent2 = new Vector2(-(p1p2 + p2p3).y / 2, (p1p2 + p2p3).x / 2);

            if (NavigationDebug.DebugDraw) {

                NavigationDebug.DrawLine(p1 + tangent1 * 2, p2 + tangent2 * 2, Color.green);

                NavigationDebug.DrawLine(p1, p2, Color.blue);

                NavigationDebug.DrawCircle(p1, 0.1f, Color.red);
            }
        }
    }
    Vector2 GetCatmullRomPosition(float t, Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3) {
        Vector2 a = 2f * p1;
        Vector2 b = p2 - p0;
        Vector2 c = 2f * p0 - 5f * p1 + 4f * p2 - p3;
        Vector2 d = -p0 + 3f * p1 - 3f * p2 + p3;
        Vector2 pos = 0.5f * (a + (b * t) + (c * t * t) + (d * t * t * t));
        return pos;
    }

    void CatmullRom(float t, Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, out Vector2 pos, out Vector2 deriv) {
        Vector2 a = 2f * p1;
        Vector2 b = p2 - p0;
        Vector2 c = 2f * p0 - 5f * p1 + 4f * p2 - p3;
        Vector2 d = -p0 + 3f * p1 - 3f * p2 + p3;
        pos = 0.5f * (a + (b * t) + (c * t * t) + (d * t * t * t));
        deriv = 0.5f * (b + t * (2 * c + 3 * d * t));
    }
    float CatmullRom(float t, float p0, float p1, float p2, float p3) {
        float a = 2f * p1;
        float b = p2 - p0;
        float c = 2f * p0 - 5f * p1 + 4f * p2 - p3;
        float d = -p0 + 3f * p1 - 3f * p2 + p3;
        return 0.5f * (a + (b * t) + (c * t * t) + (d * t * t * t));
    }
}