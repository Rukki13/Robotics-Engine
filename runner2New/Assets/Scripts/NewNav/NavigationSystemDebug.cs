using Navigation;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[ExecuteInEditMode]
public class NavigationSystemDebug : MonoBehaviour
{
    public Texture2D mapTex;
    public Map debugMap;
    public NavigationSystem navigationSystem;

    public bool generatePath;
    public Transform targetTransform;
    public NavigationPath2 path;
    public bool planMotion;

    public int VisStepIndex;
    public bool startwmotionplaning;

    // Start is called before the first frame update
    void OnEnable()
    {
        
        debugMap.SetMapTexture(mapTex);

        
        navigationSystem.SetMap(debugMap);

    }
    // Update is called once per frame
    void Update()
    {
        if (generatePath) {
            generatePath = false;
            GeneratePath(new NavigationPath2.PathPoint(navigationSystem.agent.transform.position.AsVector2(), navigationSystem.agent.transform.forward.AsVector2()), new NavigationPath2.PathPoint(targetTransform.position.AsVector2(), targetTransform.forward.AsVector2()));
            if (startwmotionplaning) {
                navigationSystem.motionPlanning.MotionPlan(path, 0, 1, navigationSystem.agent, navigationSystem.agent.transform.position.AsVector2(), navigationSystem.agent.transform.forward.AsVector2());
            }
        }


        if(path != null && planMotion) {
            planMotion = false;
            bool asdf = true;
            System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();

            for (int i = 0; i < path.poses.Count- 1 && asdf; i++) {

                for (int j = 0; j < 10 && asdf; j++) {
                    Debug.DrawLine(path.EvaluateAtT(j / 10f, i).pos.AsVector3(), path.EvaluateAtT((j + 1) / 10f, i).pos.AsVector3(), Color.blue);
                    var pp = path.EvaluateAtT(j / 10f, i);



                    if(navigationSystem.navigationMap.CheckObstacle(pp.pos, pp.dir, navigationSystem.agent)) {
                        float backDriveDist = 0;
                        Vector2 lp = pp.pos;
                        int sp = 0;
                        for (int k = i; k >= 0; k--) {

                            backDriveDist += (lp - path.poses[k].pos).magnitude;
                            lp = path.poses[k].pos;
                            sp = k;

                            if(backDriveDist > 1) {
                                break;
                            }
                        }
                        var startPos = path.EvaluateAtT(0, sp);
                        navigationSystem.motionPlanning.MotionPlan(path, sp, 2, navigationSystem.agent, startPos.pos, startPos.dir);
                        asdf = false;

                        break;
                    }
                }
                //var pp = path.EvaluateAtT(0.5f, i);
                //navigationSystem.navigationMap.debugDraw = i == 0;
                //DrawRectSized(pp.pos, pp.dir, navigationSystem.agent.state.footprintRect.size * 0.5f, navigationSystem.navigationMap.CheckObstacle(pp.pos, pp.dir, navigationSystem.agent) ? Color.red : Color.green);
            }
            Debug.Log("plan motion took " + sw.ElapsedMilliseconds);
            

        }

        for (int i = 0; i < path.poses.Count; i++) {

            DrawCircle(path.poses[i].pos, 0.01f, Color.blue);
        }
        for (int i = 0; i < path.poses.Count - 1; i++) {

            for (int j = 0; j < 10; j++) {
                Debug.DrawLine(path.EvaluateAtT(j / 10f, i).pos.AsVector3(), path.EvaluateAtT((j + 1) / 10f, i).pos.AsVector3(), path.EvaluateAtT((j + 1) / 10f, i).backward ? Color.red : Color.blue);
                var pp = path.EvaluateAtT(j / 10f, i);
                navigationSystem.navigationMap.debugDraw = i == 0;
                DrawRectSized(pp.pos, pp.dir, navigationSystem.agent.state.footprintRect.size * 0.5f, navigationSystem.navigationMap.CheckObstacle(pp.pos, pp.dir, navigationSystem.agent) ? Color.red : Color.clear);
            }
            //var pp = path.EvaluateAtT(0.5f, i);
            //navigationSystem.navigationMap.debugDraw = i == 0;
            //DrawRectSized(pp.pos, pp.dir, navigationSystem.agent.state.footprintRect.size * 0.5f, navigationSystem.navigationMap.CheckObstacle(pp.pos, pp.dir, navigationSystem.agent) ? Color.red : Color.green);

        }
        {
            var pp = path.EvaluateAtT(0, VisStepIndex);
            DrawRectSized(pp.pos, pp.dir, navigationSystem.agent.state.footprintRect.size * 0.5f, Color.yellow);

        }


    }

    public void GeneratePath(NavigationPath2.PathPoint startPose, NavigationPath2.PathPoint endPose) {
        path = navigationSystem.pathPlanning.GetPath(navigationSystem.agent, startPose, endPose);
        for (int i = 0; i < path.poses.Count - 1; i++) {
            float mag = (path.poses[i].pos - path.poses[i + 1].pos).magnitude;

            int itt = Mathf.CeilToInt(mag / 0.05f);
            for (int j = 0; j < itt; j++) {
                var pathPoint = path.EvaluateAtT((j + 0.5f) / itt, i);


            }
        }
    }

    [System.Diagnostics.Conditional("UNITY_EDITOR")]
    public static void DrawCircle(Vector2 center, float radius, Color color) {
        Vector2 lastPos = center + new Vector2(1, 0) * radius;
        for (int i = 0; i < 7; i++) {
            Vector2 currentPos = center + (Vector2)(Quaternion.Euler(0, 0, (i / 6.0f) * 360) * new Vector2(1, 0) * radius);
            DrawLine(lastPos, currentPos, color);
            lastPos = currentPos;
        }
    }

    [System.Diagnostics.Conditional("UNITY_EDITOR")]
    public static void DrawLine(Vector2 a, Vector2 b, Color col) {
        Debug.DrawLine(new Vector3(a.x, 0, a.y), new Vector3(b.x, 0, b.y), col);
    }

    [System.Diagnostics.Conditional("UNITY_EDITOR")]
    public static void DrawRect(Vector2 center, Vector2 extendA, Vector2 extendB, Color col) {
        Vector2 corner0 = center + extendA + extendB;
        Vector2 corner1 = center + extendA - extendB;
        Vector2 corner2 = center + -extendA - extendB;
        Vector2 corner3 = center + -extendA + extendB;
        DrawLine(corner0, corner1, col);
        DrawLine(corner1, corner2, col);
        DrawLine(corner2, corner3, col);
        DrawLine(corner3, corner0, col);

    }

    [System.Diagnostics.Conditional("UNITY_EDITOR")]
    public static void DrawRectSized(Vector2 center, Vector2 fwd, Vector2 extend, Color col) {
        DrawRect(center, fwd * extend.y, new Vector2(-fwd.y, fwd.x) * extend.x, col);

    }
}
