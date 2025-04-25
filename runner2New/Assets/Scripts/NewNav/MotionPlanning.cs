using Navigation;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;





[ExecuteInEditMode]
public class MotionPlanning : MonoBehaviour
{
    public NavigationMap2 map;
    public Vector2 position;
    public Vector2 heading;

    public Vector2Int gridPosition;

    public int gridsize;
    public float pixelSize;
    public Texture2D occupiedDEBUG;
    public Texture2D headingTargetDebug;
    public NavMesher navMesher;
    public MeshRenderer occupiedDEBUGRenderer;
    bool[,] occupiedGrid;
    float[,] obstacleDistanceField;
    float[,] distanceFieldPath;
    float[,] flowfieldTarget;
    Vector2[,] flowfieldHeading;
    float[,] costGrid;
    float[,] heuristicsGrid;
    float[,] headingHeuristicsGrid;
    Vector2[,][] colGrid;
    Node[,] targetPoses;
    Vector2[,] targetPosePathLocation;

    public Transform DEBUG_InitialPath;

    public List<Vector2> currentPath = new List<Vector2>();
    // Start is called before the first frame update

    public bool DEBUG_InitializePath;
    public bool DEBUG_AlwaysInitializePath;


    private void Start() {
        DEBUG_InitializePath = true;
    }
    public DEBUGPerf perf;
    [Serializable]
    public class DEBUGPerf {
        public int staticObstacleDf;
        public int pathDF;
        public int targetFF;
        public int colG;
        public int astar;
        public int astarExpandedCount;
    }

    public float posAcc = 1;
    public float rotAcc = 0.1f;

    public bool stepAgent;

        public float cVel = 0;
    float endHeading;
    public bool DEBUG_recurrentInitialize;

    public Texture2D mapTex;

    float DEBUGflowfieldMax;



    public void MotionPlan(NavigationPath2 path, int index, float d, NavigationAgent agent, Vector2 startPos, Vector2 startDir) {
        this.navigationPath = path;
        path.currentIndex = index;
        agentDynamics.halfWidth = agent.state.footprintRect.width * 0.5f;
        agentDynamics.halfLength = agent.state.footprintRect.height * 0.5f;
        agentDynamics.outerRadius = Mathf.Sqrt(agentDynamics.halfWidth * agentDynamics.halfWidth + agentDynamics.halfLength * agentDynamics.halfLength);
        agentDynamics.innerRadius = Mathf.Min(agentDynamics.halfWidth, agentDynamics.halfLength);


        transform.position = startPos.AsVector3();
        transform.rotation = Quaternion.Euler(0, (-Vector2.SignedAngle(new Vector2(0, 1), startDir) + 360) % 360,0 );

        occupiedDEBUGRenderer.transform.position = ((Vector2)gridPosition * pixelSize).AsVector3();
        occupiedDEBUGRenderer.transform.rotation = Quaternion.Euler(0, 180, 0);
        occupiedDEBUGRenderer.transform.localScale = new Vector3((pixelSize * gridsize) / 10, 1, (pixelSize * gridsize) / 10);

        position = startPos;
        heading = startDir;
        gridPosition = new Vector2Int(Mathf.RoundToInt(position.x / pixelSize), Mathf.RoundToInt(position.y / pixelSize));


        var mapOffset = gridPosition * 2 - new Vector2Int(gridsize, gridsize);
        List<Vector2Int> obstacles = new List<Vector2Int>();
        for (int x = 0; x < gridsize; x++) {
            for (int y = 0; y < gridsize; y++) {
                //bool occupied = mapImg.GetPixel(mapOffset.x + x * 2, mapOffset.y + y * 2).r > 0.5f ||
                //                mapImg.GetPixel(mapOffset.x + x * 2 + 1, mapOffset.y + y * 2).r > 0.5f ||
                //                mapImg.GetPixel(mapOffset.x + x * 2 + 1, mapOffset.y + y * 2 + 1).r > 0.5f ||
                //                mapImg.GetPixel(mapOffset.x + x * 2, mapOffset.y + y * 2 + 1).r > 0.5f;
                bool occupied = map.obstacles[mapOffset.x + x * 2, mapOffset.y + y * 2] ||
                                map.obstacles[mapOffset.x + x * 2 + 1, mapOffset.y + y * 2] ||
                                map.obstacles[mapOffset.x + x * 2 + 1, mapOffset.y + y * 2 + 1] ||
                                map.obstacles[mapOffset.x + x * 2, mapOffset.y + y * 2 + 1];
                occupiedGrid[x, y] = occupied;
                if (occupied) {
                    obstacles.Add(new Vector2Int(x, y));
                }
            }
        }
        var sw = System.Diagnostics.Stopwatch.StartNew();


        NavigationHelper.GererateCollisionGrid(colGrid, occupiedGrid, new Vector2Int(gridsize, gridsize), agentDynamics.innerRadius / pixelSize, agentDynamics.outerRadius / pixelSize);


        perf.colG = (int)sw.ElapsedMilliseconds;
        sw.Restart();

        NavigationHelper.GenerateDistanceField(obstacleDistanceField, new Vector2Int(gridsize, gridsize), 100, obstacles);
        perf.staticObstacleDf = (int)sw.ElapsedMilliseconds;
        sw.Restart();

        List<Vector2Int> pathRasterized = new List<Vector2Int>();
        List<Vector2> pathRasterizedCorrespondingPoints = new List<Vector2>();
        List<Vector2> pathRasterizedCorrespondingDirections = new List<Vector2>();
        Vector2 startPoint = new Vector2Int(gridsize / 2, gridsize / 2);


        pathRasterized = RasterizePath(startPoint, navigationPath.currentIndex);


        NavigationHelper.GenerateDistanceField(distanceFieldPath, new Vector2Int(gridsize, gridsize), 20, pathRasterized, true);
        perf.pathDF = (int)sw.ElapsedMilliseconds;
        sw.Restart();
        bool[,] targetObstacels = new bool[gridsize, gridsize];
        float targetObstacleCutoff = agentDynamics.innerRadius / pixelSize;
        for (int x = 0; x < gridsize; x++) {
            for (int y = 0; y < gridsize; y++) {
                targetObstacels[x, y] = obstacleDistanceField[x, y] < targetObstacleCutoff || distanceFieldPath[x, y] >= 1;
            }
        }
        

        DEBUGflowfieldMax =  NavigationHelper.GenerateFlowField(flowfieldTarget, targetObstacels, new Vector2Int(gridsize, gridsize), pathRasterized.Skip(Mathf.Min(Mathf.FloorToInt(d / pixelSize), Mathf.Max(0, pathRasterized.Count - 5))).ToList());

        NavigationHelper.GenerateFlowField(flowfieldHeading, flowfieldTarget, new Vector2Int(gridsize, gridsize));


        perf.targetFF = (int)sw.ElapsedMilliseconds;
        sw.Restart();

        for (int x = 0; x < gridsize; x++) {
            for (int y = 0; y < gridsize; y++) {
                costGrid[x, y] = distanceFieldPath[x, y] / 20;// Mathf.Clamp01(1 - (obstacleDistanceField[x, y] / 10)) + distanceFieldPath[x, y] *2 / 20.0f;//
                                                              // costGrid[x, y] = Mathf.Clamp01(1 - (obstacleDistanceField[x, y] / 10)) + distanceFieldPath[x, y]  *2 / 20.0f;//
                                                              //costGrid[x, y] = 0;
            }
        }

        for (int x = 0; x < gridsize; x++) {
            for (int y = 0; y < gridsize; y++) {
                heuristicsGrid[x, y] = Mathf.Min(flowfieldTarget[x, y], 10000);
                //heuristicsGrid[x, y] = Mathf.Min(flowfieldTarget[x, y], 10000);
                //heuristicsGrid[x, y] = Mathf.Min(flowfieldTarget[x, y] + ((Vector2)pathRasterized[pathRasterized.Count - 3] - new Vector2(x,y)).magnitude, 10000); //+Mathf.Clamp01(1 - (obstacleDistanceField[x, y] / 10)) * agentDynamics.obstacleCost
            }
        }



        Vector2 finalHeading;
        Vector2 finalPos;
        if (pathRasterized.Count > 6) {
            finalHeading = ((Vector2)(pathRasterized[pathRasterized.Count - 1] - pathRasterized[pathRasterized.Count - 6])).normalized;
            for (int x = 0; x < gridsize; x++) {
                for (int y = 0; y < gridsize; y++) {
                    //headingHeuristicsGrid[x, y] = Mathf.Lerp(((-Vector2.SignedAngle(new Vector2(0, 1), finalHeading) + 360) % 360) * Mathf.Deg2Rad, ((-Vector2.SignedAngle(new Vector2(0, 1), flowfieldHeading[x,y]) + 360) % 360) * Mathf.Deg2Rad,  heuristicsGrid[x, y] / 10);
                    headingHeuristicsGrid[x, y] = ((-Vector2.SignedAngle(new Vector2(0, 1), finalHeading) + 360) % 360) * Mathf.Deg2Rad;
                }
            }
            finalPos = pathRasterized[pathRasterized.Count - 3];
        } else {
            var endPoint = DEBUG_InitialPath.GetChild(DEBUG_InitialPath.childCount - 1);
            finalHeading = new Vector2((endPoint.position.x) / pixelSize - gridPosition.x + gridsize / 2, (endPoint.position.z) / pixelSize - gridPosition.y + gridsize / 2);
            finalPos = new Vector2(endPoint.position.x / pixelSize - gridPosition.x - gridsize / 2, endPoint.position.y / pixelSize - gridPosition.y - gridsize / 2);
        }
        sw.Restart();


        GenerateTargetPoses(path, index, startPoint, d);


        DEBUGResultPath = GeneratePath(new Node() { position = new Vector2((transform.position.x) / pixelSize - gridPosition.x + gridsize / 2, (transform.position.z) / pixelSize - gridPosition.y + gridsize / 2), heading = NavigationHelper.WrapAngleInRadians(transform.rotation.eulerAngles.y * Mathf.Deg2Rad), velocity = cVel },
            new Node() { position = finalPos, heading = ((-Vector2.SignedAngle(new Vector2(0, 1), finalHeading) + 360) % 360) * Mathf.Deg2Rad },
            posAcc, rotAcc, out var endPathIndex, out var endPathPos);

        perf.astar = (int)sw.ElapsedMilliseconds;



        //modify path 
        //DEBUGResultPath[DEBUGResultPath.Count - 1].position = (endPathPos + DEBUGResultPath[DEBUGResultPath.Count - 1].position) * 0.5f;
        bool lastBwd = DEBUGResultPath[DEBUGResultPath.Count - 1].isReversing;
        var lp = path.poses[endPathIndex + 1];

        path.poses[endPathIndex + 1] = new NavigationPath2.PathPoint(lp.pos, lp.dir, lastBwd);

        DEBUGResultPath.RemoveAt(DEBUGResultPath.Count - 1);
        path.poses = path.poses.Take(index).Concat(DEBUGResultPath.Select(val => new NavigationPath2.PathPoint(LocalToGlobalPosition(val.position), (Quaternion.Euler(0, val.heading * Mathf.Rad2Deg, 0) * new Vector3(0, 0, pixelSize)).AsVector2().normalized, val.isReversing)).Concat(path.poses.Skip(endPathIndex + 1))).ToList();
        Debug.DrawRay(((finalPos * pixelSize) + (new Vector2(-gridsize / 2, -gridsize / 2) + gridPosition) * pixelSize).AsVector3(),
                        Quaternion.Euler(0, ((-Vector2.SignedAngle(new Vector2(0, 1), finalHeading) + 360) % 360), 0) * new Vector3(0, 0, pixelSize), Color.magenta);




    }




    // Update is called once per frame
    void Update()
    {
        /* TODO
         */

        
       
        //if (DEBUG_InitializePath || DEBUG_AlwaysInitializePath) {
        //    DEBUG_InitializePath = false;
        //    //currentPath = Enumerable.Range(0,DEBUG_InitialPath.childCount).Select(val => DEBUG_InitialPath.GetChild(val).position.AsVector2()).ToList();
        //    currentPath = NavigationAgent.main.state.path.positions;
        //    navigationPath = NavigationAgent.main.state.path;
        //}
        //if (DEBUG_recurrentInitialize) {
        //    //DEBUG_recurrentInitialize = false;
        //    float mindist = float.MaxValue;
        //    int minInd = 0;
        //    var ep = ((DEBUGResultPath[DEBUGResultPath.Count - 1].position * pixelSize) + (new Vector2(-gridsize / 2, -gridsize / 2) + gridPosition) * pixelSize);
        //    for (int i = 0; i < currentPath.Count; i++) {
        //        if ((currentPath[i] - ep).magnitude < mindist) {
        //            mindist = (currentPath[i] - ep).magnitude;
        //            minInd = i;
        //        }
        //    }
        //    currentPath = DEBUGResultPath.Select(node => ((node.position * pixelSize) + (new Vector2(-gridsize / 2, -gridsize / 2) + gridPosition) * pixelSize)).Concat(currentPath.Skip(minInd+1)).ToList(); //NavigationAgent.main.state.path.positions;
        //
        //}
        //if (stepAgent) {
        //    //stepAgent = false;
        //    try {
        //        transform.position = ((DEBUGResultPath[1].position * pixelSize) + (new Vector2(-gridsize / 2, -gridsize / 2) + gridPosition) * pixelSize).AsVector3();
        //        transform.rotation = Quaternion.Euler(0, DEBUGResultPath[1].heading * Mathf.Rad2Deg, 0);
        //        cVel = DEBUGResultPath[1].velocity;
        //    }catch (Exception e) {
        //        Debug.LogException(e);  
        //    }
        //}

       
        for (int i = -gridsize / 2; i <= gridsize/2; i++) {
            Debug.DrawLine((((Vector2)gridPosition * pixelSize) + (new Vector2(i, -gridsize / 2)) * pixelSize).AsVector3(), (((Vector2)gridPosition * pixelSize) + (new Vector2(i, gridsize / 2)) * pixelSize).AsVector3(), new Color(1, 1, 1, 0.1f));
            Debug.DrawLine((((Vector2)gridPosition * pixelSize) + (new Vector2(-gridsize / 2, i)) * pixelSize).AsVector3(), (((Vector2)gridPosition * pixelSize) + (new Vector2(gridsize / 2, i)) * pixelSize).AsVector3(), new Color(1, 1, 1, 0.1f));
        }
        Debug.DrawLine((((Vector2)gridPosition * pixelSize) + (new Vector2(0, -gridsize / 2)) * pixelSize).AsVector3(), (((Vector2)gridPosition * pixelSize) + (new Vector2(0, gridsize / 2)) * pixelSize).AsVector3(), new Color(1, 1, 1, 0.5f));
        Debug.DrawLine((((Vector2)gridPosition * pixelSize) + (new Vector2(-gridsize / 2, 0)) * pixelSize).AsVector3(), (((Vector2)gridPosition * pixelSize) + (new Vector2(gridsize / 2, 0)) * pixelSize).AsVector3(), new Color(1, 1, 1, 0.5f));
       

        for (int i = 0; i < navigationPath.poses.Count -1; i++) {
         //   Debug.DrawLine(navigationPath.poses[i].pos.AsVector3(), navigationPath.poses[i+1].pos.AsVector3(), new Color(0, 1, 0, 1));
        }

        

        bool generateNew = false;
        
        if (occupiedGrid == null || occupiedGrid.Length != gridsize * gridsize) {
            occupiedGrid = new bool[gridsize, gridsize];
            costGrid = new float[gridsize, gridsize];
            obstacleDistanceField = new float[gridsize, gridsize];
            distanceFieldPath = new float[gridsize, gridsize];
            flowfieldTarget = new float[gridsize, gridsize];
            heuristicsGrid = new float[gridsize, gridsize];
            flowfieldHeading = new Vector2[gridsize, gridsize];
            headingHeuristicsGrid = new float[gridsize, gridsize];
            colGrid = new Vector2[gridsize, gridsize][];
            targetPoses = new Node[gridsize, gridsize];
            targetPosePathLocation = new Vector2[gridsize, gridsize];
            generateNew = true;
        }

        if (occupiedDEBUG == null || occupiedDEBUG.width != gridsize || occupiedDEBUG.height != gridsize) {
            occupiedDEBUG = new Texture2D(gridsize, gridsize, TextureFormat.RGBA32, false);
            occupiedDEBUG.filterMode = FilterMode.Point;
            occupiedDEBUGRenderer.material.mainTexture = occupiedDEBUG;
            headingTargetDebug = new Texture2D(gridsize, gridsize, TextureFormat.RGBA32, false);
            headingTargetDebug.filterMode = FilterMode.Point;
            generateNew = true;
        }
     

        if (transform.hasChanged) {
            generateNew = true;
            Debug.Log("transformChanged");
        }


        if (generateNew) {
           

          
        }


        //for (int x = 0; x < gridsize; x++) {
        //    for (int y = 0; y < gridsize; y++) {
        //        bool occupied = occupiedGrid[x, y];
        //        Color dirHeading = headingTargetDebug.GetPixel(x, y);
        //        Vector2 dir = new Vector2(dirHeading.r * 2 - 1, dirHeading.g * 2 - 1);
        //        Debug.DrawLine(((new Vector2(x +0.5f, y+0.5f) * pixelSize) + (new Vector2(-gridsize / 2, -gridsize / 2) + gridPosition) * pixelSize).AsVector3(),
        //                       ((new Vector2(x + 0.5f, y + 0.5f) * pixelSize) + (new Vector2(-gridsize / 2, -gridsize / 2) + gridPosition + dir) * pixelSize).AsVector3(),
        //           Color.cyan);
        //    }
        //}


        for (int x = 0; x < gridsize; x++) {
            for (int y = 0; y < gridsize; y++) {
                bool occupied = occupiedGrid[x, y];
                headingTargetDebug.SetPixel(x, y, new Color(flowfieldHeading[x, y].x * 0.5f + 0.5f, flowfieldHeading[x, y].y * 0.5f + 0.5f, 0, 1));
            }
        }
        headingTargetDebug.Apply();

        for (int x = 0; x < gridsize; x++) {
            for (int y = 0; y < gridsize; y++) {
                bool occupied = occupiedGrid[x, y];
                occupiedDEBUG.SetPixel(x, y, new Color(occupied ? 1 : obstacleDistanceField[x, y] / 40, 1 - distanceFieldPath[x, y], flowfieldTarget[x, y] / DEBUGflowfieldMax, 1));
            }
        }
        occupiedDEBUG.Apply();

        for (int i = 0; i < DEBUG_ExpandedNodes.Count; i++) {
            var node = DEBUG_ExpandedNodes[i];
            if(node.previousNode != null) {
                var parent = node.previousNode;
                Debug.DrawLine(((node.position * pixelSize) + (new Vector2(-gridsize / 2, -gridsize / 2)+ gridPosition) * pixelSize).AsVector3(), 
                               ((parent.position * pixelSize) + (new Vector2(-gridsize / 2, -gridsize / 2) + gridPosition) * pixelSize).AsVector3(), new Color(1, 1, 1, 0.5f));
                Debug.DrawRay(((node.position * pixelSize) + (new Vector2(-gridsize / 2, -gridsize / 2)+ gridPosition) * pixelSize).AsVector3(),
                              Quaternion.Euler(0, node.heading * Mathf.Rad2Deg, 0) * new Vector3(0,0,pixelSize), new Color(0, 1, 0, 0.5f));
            }
        }
        for (int i = 0; i < DEBUGResultPath.Count; i++) {
            var node = DEBUGResultPath[i];
            if (node.previousNode != null) {
                var parent = node.previousNode;
                Debug.DrawLine(((node.position * pixelSize) + (new Vector2(-gridsize / 2, -gridsize / 2)+ gridPosition) * pixelSize).AsVector3(), (((Vector2)parent.position * pixelSize) + (new Vector2(-gridsize / 2, -gridsize / 2) + gridPosition) * pixelSize).AsVector3(),
                    node.isReversing ? Color.red :Color.blue);
                Debug.DrawRay(((node.position * pixelSize) + (new Vector2(-gridsize / 2, -gridsize / 2) + gridPosition) * pixelSize).AsVector3(),
                             Quaternion.Euler(0, node.heading * Mathf.Rad2Deg, 0) * new Vector3(0, 0, pixelSize), node.isReversing ? Color.red : Color.blue);
            }
        }
        perf.astarExpandedCount = DEBUG_ExpandedNodes.Count;
        for (int i = 0; i < collisions.Count; i++) {
            var node = collisions[i];
            Vector2 nodeFwd = new Vector2(Mathf.Sin(node.heading), Mathf.Cos(node.heading));
            Vector2 nodeRgt = new Vector2(-nodeFwd.y, nodeFwd.x);
            nodeRgt *= agentDynamics.halfWidth / pixelSize;
            nodeFwd *= agentDynamics.halfLength / pixelSize;

            Vector2 fr = node.position + nodeFwd + nodeRgt;
            Vector2 fl = node.position + nodeFwd - nodeRgt;
            Vector2 br = node.position - nodeFwd + nodeRgt;
            Vector2 bl = node.position - nodeFwd - nodeRgt;

            Debug.DrawLine(((fr * pixelSize) + (new Vector2(-gridsize / 2, -gridsize / 2) + gridPosition) * pixelSize).AsVector3(),
                           ((fl * pixelSize) + (new Vector2(-gridsize / 2, -gridsize / 2) + gridPosition) * pixelSize).AsVector3(), new Color(1,0,0,0.1f));
            Debug.DrawLine(((fl * pixelSize) + (new Vector2(-gridsize / 2, -gridsize / 2) + gridPosition) * pixelSize).AsVector3(),
                           ((bl * pixelSize) + (new Vector2(-gridsize / 2, -gridsize / 2) + gridPosition) * pixelSize).AsVector3(), new Color(1, 0, 0, 0.1f));
            Debug.DrawLine(((bl * pixelSize) + (new Vector2(-gridsize / 2, -gridsize / 2) + gridPosition) * pixelSize).AsVector3(),
                           ((br * pixelSize) + (new Vector2(-gridsize / 2, -gridsize / 2) + gridPosition) * pixelSize).AsVector3(), new Color(1, 0, 0, 0.1f));
            Debug.DrawLine(((br * pixelSize) + (new Vector2(-gridsize / 2, -gridsize / 2) + gridPosition) * pixelSize).AsVector3(),
                           ((fr * pixelSize) + (new Vector2(-gridsize / 2, -gridsize / 2) + gridPosition) * pixelSize).AsVector3(), new Color(1, 0, 0, 0.1f));
        }

        for (int x = 0; x < gridsize; x++) {
            for (int y = 0; y < gridsize; y++) {
                var tp = targetPoses[x, y];
                if(tp != null) {
                    NavigationSystemDebug.DrawRect(LocalToGlobalPosition(tp.gridIndex + new Vector2(0.5f, 0.5f)), new Vector2(pixelSize * 0.5f,0), new Vector2(0, pixelSize * 0.5f), Color.cyan);
                    NavigationDebug.DrawCircle(LocalToGlobalPosition(tp.position), pixelSize * 0.2f, Color.cyan);
                    Debug.DrawRay(((tp.position * pixelSize) + (new Vector2(-gridsize / 2, -gridsize / 2) + gridPosition) * pixelSize).AsVector3(),
                            Quaternion.Euler(0, tp.heading * Mathf.Rad2Deg, 0) * new Vector3(0, 0, pixelSize), Color.cyan);
                }
            }
        }
    }

   




     public NavigationPath2 navigationPath;


    
   void GenerateTargetPoses(NavigationPath2 path, int index, Vector2 startPoint, float d) {
       for (int x = 0; x < gridsize; x++) {
           for (int y = 0; y < gridsize; y++) {
               targetPoses[x, y] = null;
           }
       }
        d /= pixelSize;

        List<Vector2Int> lineGridPoints = new List<Vector2Int>();
       Vector2 lastPoint = startPoint;
       float pathDist = 0;
       pathDist += (startPoint - lastPoint).magnitude;
       int lastIndex = index;
       float subDist = 0;
       for (int i = index + 1; i < navigationPath.poses.Count -1; i++) {
           Vector2 p1 = GlobalToLocalPosition(navigationPath.poses[i].pos);
           bool br = false;
           subDist = (lastPoint - p1).magnitude;
           if (pathDist + subDist > d) {
               subDist = (d - pathDist);
               p1 = lastPoint + (p1 - lastPoint).normalized * (d - pathDist);
   
               br = true;
           }
           pathDist += subDist;
   
           lastPoint = p1;
           lastIndex = i;
           if (br || p1.x < 0 || p1.x >= gridsize || p1.y < 0 || p1.y >= gridsize) {
               break;
           }
       }
   
       float delta = subDist / (GlobalToLocalPosition(navigationPath.poses[lastIndex].pos) - GlobalToLocalPosition(navigationPath.poses[lastIndex + 1].pos)).magnitude;
       
       for (int i = lastIndex; i < navigationPath.poses.Count -1; i++) {
           Vector2 p0 = GlobalToLocalPosition(navigationPath.poses[i].pos);
           Vector2 p1 = GlobalToLocalPosition(navigationPath.poses[i +1].pos);
           float mag = (p0 - p1).magnitude;
           float deltaInc = 0.5f / mag;
   
          
   
   
           while(delta <= 1) {
   
               var pp = path.EvaluateAtT(delta, i);
               float heading = NavigationHelper.GetHeadingAngle(pp.dir);
               Vector2 pc = GlobalToLocalPosition(pp.pos);
               Vector2Int pI = Vector2Int.FloorToInt(pc);
                //for (int x = -1; x < 2; x++) {
                //    for (int y = -1; y < 2; y++) {
                //        targetPoses[pI.x + x, pI.y + y] = new Node(null, pc, heading, new Vector2Int(pI.x + x, pI.y + y), false);
                //    }
                //}
                var node = new Node(null, pc, heading, new Vector2Int(pI.x, pI.y), false);
                if (!IsCellWithinGrid(node.gridIndex)) {
                    return;
                }
                if (!CollisionCheck(node)) {
                    targetPoses[pI.x, pI.y] = node;
                    targetPosePathLocation[pI.x, pI.y] = new Vector2(i, delta);
                }



                if (delta < 1) {
                   delta = Mathf.Min(delta + deltaInc, 1);
               } else {
                   break;
               }
   
           }
   
           delta = 0;
           lastPoint = p1;
       }
   }

    List<Vector2Int> RasterizePath(Vector2 startPoint, int startIndex) {

        List<Vector2Int> lineGridPoints = new List<Vector2Int>();
        Vector2 lastPoint = startPoint;
        float pathDist = 0;
        
        pathDist += (startPoint - lastPoint).magnitude;
        
        for (int i = startIndex +1; i < navigationPath.poses.Count; i++) {
            Vector2 p1 = GlobalToLocalPosition(navigationPath.poses[i].pos);
            bool br = false;
            float subDist = (lastPoint - p1).magnitude;
            if (pathDist + subDist > gridsize / 2) {
                subDist = ((gridsize / 2) - pathDist);
                p1 = lastPoint + (p1 - lastPoint).normalized * ((gridsize / 2) - pathDist);

                br = true;
            }
            pathDist += subDist;
            lineGridPoints.AddRange(NavigationHelper.RasterizeLine(lastPoint, p1, gridsize));


            lastPoint = p1;
            if (br || p1.x < 0 || p1.x >= gridsize || p1.y < 0 || p1.y >= gridsize) {
                break;
            }
        }
        return lineGridPoints;
    }


    public Vector2 GlobalToLocalPosition(Vector2 pos) {
        return pos / pixelSize - (gridPosition - new Vector2Int(gridsize / 2, gridsize / 2));
    }
    public Vector2 LocalToGlobalPosition(Vector2 pos) {
        return (pos + new Vector2(-gridsize / 2, -gridsize / 2) + gridPosition) * pixelSize;
    }


    public float asdf;
    private List<Node> DEBUGResultPath = new List<Node>();
    
    public AgentDynamics agentDynamics;
    [Serializable]
    public class AgentDynamics {
        public float turningCost = 0.2f;
        public float obstacleCost = 1.0f;
        public float reverseCost = 2f;
        public float velocityCost = -0.1f;
        public float switchingDirectionOfMovementCost = 0.5f;
        public float baseCost = 1;
        public float headingResolution;
        public float[] driveDistances;
        public float[] steeringAngles;


        public float halfWidth;
        public float halfLength;
        public float outerRadius;
        public float innerRadius;
        /// <summary>
        /// //Calculate the position of the car after driving distance d with steering angle beta
        /// </summary>
        /// <param name="theta">The car's heading (=rotation) [rad]</param>
        /// <param name="beta">Vehicle slip angle [rad]</param>
        /// <param name="d">Driving distance</param>
        /// <param name="rearWheelPos">Current position of the car's rear wheels</param>
        /// <returns>The cars's new rear wheel position</returns>
        public  Vector2 CalculateNewPosition(float theta, float beta, float d, Vector2 rearWheelPos) {
            Vector2 newRearWheelPos = Vector2.zero;

            //Two different calculations depending on the size of the turning angle beta

            //Move forward
            if (Mathf.Abs(beta) < 0.00001f) {
                newRearWheelPos.x = rearWheelPos.x + d * Mathf.Sin(theta);
                newRearWheelPos.y = rearWheelPos.y + d * Mathf.Cos(theta);
            }
            //Turn
            else {
                //Turning radius 
                float R = d / beta;

                float cx = rearWheelPos.x + Mathf.Cos(theta) * R;
                float cz = rearWheelPos.y - Mathf.Sin(theta) * R;

                newRearWheelPos.x = cx - Mathf.Cos(theta + beta) * R;
                newRearWheelPos.y = cz + Mathf.Sin(theta + beta) * R;
            }

            return newRearWheelPos;
        }



        /// <summary>
        /// Calculate the car's new heading
        /// </summary>
        /// <param name="theta">The car's heading (= rotation) [rad]</param>
        /// <param name="beta">Steering angle [rad]</param>
        /// <returns>The car's new heading</returns>
        public  float CalculateNewHeading(float theta, float beta) {
            //Change heading
            theta = theta + beta;

            //Clamp heading - is sometimes causing infinite loop so dont use the old version
            theta = NavigationHelper.WrapAngleInRadians(theta);

           
            return theta;
        }

        /// <summary>
        /// Calculate the car's new heading
        /// </summary>
        /// <param name="theta">The car's heading (= rotation) [rad]</param>
        /// <param name="beta">Steering angle [rad]</param>
        /// <returns>The car's new heading</returns>
        public float CalculateTurningAngleFromSteeringAngle(float alpha) {
            //float beta = (driveDistance / carData.WheelBase) * Mathf.Tan(alpha);

            return alpha;
        }



        /// <summary>
        /// Calculate the heading of a trailer attached to a drag vehicle
        /// </summary>
        /// <param name="thetaOld">The trailers old heading [rad]</param>
        /// <param name="thetaOldDragVehicle">The drag vehicles old heading [rad]</param>
        /// <param name="D">Drive distance [m]. Should be negative if we reverse</param>
        /// <param name="d">Distance between trailer attachment point and trailer rear axle [m]</param>
        /// <returns>The trailer's new heading [rad]</returns>
        public  float CalculateNewTrailerHeading(float thetaOld, float thetaOldDragVehicle, float D, float d) {
            //According to some D is velocity of the drag vehicle but is not really working
            //From "Planning algorithms" which is different from http://planning.cs.uiuc.edu/node661.html#77556
            //where (thetaOldDragVehicle - thetaOld) is the opposite which gives a mirrored result
            //float theta = thetaOld + (D / d) * Mathf.Sin(thetaOldDragVehicle - thetaOld);

            float theta = thetaOld + ((D / d) * Mathf.Sin(thetaOldDragVehicle - thetaOld));

            //Clamp heading - is sometimes causing infinite loop so dont use?
            theta = NavigationHelper.WrapAngleInRadians(theta);

            return theta;
        }

    }

    //
    // Calculate costs
    //
    private  float CostToReachNode(Node previousNode, Node node) {


        //Cost 0 - how far have we driven so far
        float costSoFar = previousNode.gCost;

        //Cost 1 - driving distance to reach this node
        //Cant use driveDistance because sometimes we take steps smaller than than when generating Reeds-Shepp curves
        float distanceCost = (node.position - previousNode.position).magnitude;//todo can be passed from drivingdistance in getchildren

        //Cost 2 - avoid obstacles by using the voronoi field
        float voronoiCost = agentDynamics.obstacleCost * costGrid[node.gridIndex.x, node.gridIndex.y];

        //Cost 3 - reversing because its better to drive forward
        float reverseCost = node.isReversing ? agentDynamics.reverseCost : 0f;

        //Cost 4 - changing direction of motion from forward to reverse or the opposite because its annoying to sit in such a car
        float switchMotionCost = 0f;

        if ((node.isReversing && !previousNode.isReversing) || (!node.isReversing && previousNode.isReversing)) {
            switchMotionCost = agentDynamics.switchingDirectionOfMovementCost;
        }

        float turningCost = agentDynamics.turningCost * WrapedAngleDiff(previousNode.heading, node.heading);//

        //Calculate the final cost
        float cost = agentDynamics.baseCost + costSoFar + distanceCost * (voronoiCost + 1f + reverseCost)  + switchMotionCost + turningCost + node.velocity * agentDynamics.velocityCost;


        return cost;
    }
    private List<Node> GetChildrenToNode(Node currentNode, Node targetNode) {
        List<Node> childNodes = new List<Node>();

        //To be able to expand we need the simulated vehicle's heading and position
        float heading = currentNode.heading;

        //Expand both forward and reverse
        for (int i = 0; i < agentDynamics.driveDistances.Length; i++) {
            float driveDistance = agentDynamics.driveDistances[i];// + currentNode.velocity;

            //Expand all steering angles
            for (int j = 0; j < agentDynamics.steeringAngles.Length; j++) {
                //Steering angle
                float alpha = agentDynamics.steeringAngles[j];// / (Mathf.Abs(driveDistance * 2) + 1);

                //Turning angle
                float beta = agentDynamics.CalculateTurningAngleFromSteeringAngle(alpha);

                //Simulate the car driving forward by using a mathematical car model
                Vector3 newPosition = agentDynamics.CalculateNewPosition(heading, beta, driveDistance, currentNode.position);

                float newHeading = agentDynamics.CalculateNewHeading(heading, beta);

                //In which cell did we end up?
                Vector2Int cellPos = Vector2Int.FloorToInt(newPosition);

                //Because we are doing obstacle detection later, we have to check if this pos is within the map
                if (!IsCellWithinGrid(cellPos)) {
                    continue;
                }

                //Generate a new child node
                Node childNode = new Node(
                   previousNode: currentNode,
                   position: newPosition,
                   heading: newHeading,
                   cellPos,
                   
                   isReversing: driveDistance < 0f ? true : false);
                childNode.velocity = driveDistance;

                float heuristics = CalculateHeuristics(cellPos.x, cellPos.y, newHeading, targetNode.heading); 

                childNode.AddCosts(
                    gCost: CostToReachNode(currentNode, childNode),
                    hCost: heuristics);


                childNodes.Add(childNode);
            }
        }




        return childNodes;
    }
   

    //One node in the A star algorithm
    public class Node {
        public Vector2Int gridIndex;
        //The cost to this node
        public float gCost;
        //The estimated cost to the goal from this node = the heuristics
        //Needed so we can calculate the f cost easier
        public float hCost;

        //The data we need for the car
        //The position the car's rear axle should have when following the path
        public Vector2 position;
        //The position the car's front axle should have when following the path
        //The heading in radians
        public float heading;
        //Is the car reversing when traveling to this node?
        public bool isReversing;

        public float velocity;

        //The node we took to get here so we can get the final path
        public Node previousNode;



        public Node() {

        }


        public Node(Node previousNode, Vector2 position, float heading, Vector2Int gridIndex, bool isReversing) {
            this.previousNode = previousNode;
            this.position = position;
            this.heading = heading;
            this.isReversing = isReversing;
            this.gridIndex = gridIndex;
        }


        //Cant be done in constructor because we need data from this node to calculate the costs
        public void AddCosts(float gCost, float hCost) {
            this.gCost = gCost;
            this.hCost = hCost;
        }



        //The total cost including heuristic (f = g + h)
        public float fCost {
            get { return gCost + hCost; }
        }



      

        //Take the data from this node and add it to another node
        public void StealDataFromThisNode(Node other) {
            other.gCost = gCost;
            other.hCost = hCost;
            other.position = position;
            other.heading = heading;
            other.isReversing = isReversing;
            other.previousNode = previousNode;
        }
    }

    private List<Node> DEBUG_ExpandedNodes;
    public float headingHeurWeight = 1;
    public float CalculateHeuristics(int x, int y, float heading, float targetHeading) {
        float heuristic = heuristicsGrid[x, y];
        float headingHeuristic = Mathf.Lerp(WrapedAngleDiff(heading, headingHeuristicsGrid[x, y]), Mathf.PI, heuristic / 10);
        heuristic += headingHeuristic * headingHeurWeight;
        
        return heuristic;
    }

    float WrapedAngleDiff(float a, float b) {
        return Mathf.Abs(Mathf.Min((a - b + Mathf.PI * 2) % (Mathf.PI * 2), (b - a + Mathf.PI * 2) % (Mathf.PI*2)));
    }

    List<Node> collisions = new List<Node>();

    public  List<Node> GeneratePath(Node startCar, Node endCar, float posAccuracy, float headingAccuracy, out int endPathIndex, out Vector2 endPos) {
        float sqrPosAccuracy = posAccuracy * posAccuracy;
        List<Node> allExpandedNodes = new List<Node>();
        collisions.Clear();
        DEBUG_ExpandedNodes = allExpandedNodes;
        //How many nodes did we prune?
        int prunedNodes = 0;
        //To track max number of nodes in the heap
        int maxNodesInHeap = 0;

        //Init the data structure we need
        //Is faster to cache this than using map.cellData
        

        var sw = System.Diagnostics.Stopwatch.StartNew();
        PriorityQueue<Node, float> openNodes = new PriorityQueue<Node, float>();
        HashSet<int>[,] closedCells = new HashSet<int>[gridsize, gridsize];
        Dictionary<int, Node>[,] lowestCostNodes = new Dictionary<int, Node>[gridsize, gridsize];

        for (int x = 0; x < gridsize; x++) {
            for (int z = 0; z < gridsize; z++) {
                closedCells[x, z] = new HashSet<int>();
                lowestCostNodes[x, z] = new Dictionary<int, Node>();
            }
        }
        //Create the first node
        //Why rear wheel? Because we need that position when simulating the "skeleton" car
        //and then it's easier if everything is done from the rear wheel positions            
        Vector2Int startCellPos = Vector2Int.FloorToInt(startCar.position);

        Node node = new Node(
            previousNode: null,
            position: startCar.position,
            heading: startCar.heading,
            startCellPos,
            isReversing: false);



        node.AddCosts(gCost: 0f, hCost: CalculateHeuristics(startCellPos.x, startCellPos.y, startCar.heading, endCar.heading));

        //openNodes.Add(node);
        openNodes.Enqueue(node, node.fCost + node.hCost * 0.0001f);


        //The end of the path, which we will return
        Node finalNode = null;

        //To break out of the loop if it takes too long time
        int iterations = 0;

        Vector2Int goalCellPos = Vector2Int.FloorToInt(endCar.position);

        Node currentEndCar = null;
        endPos = new Vector2();
        endPathIndex = -1;

        while (openNodes.Count > 0) {
            if (iterations > 400000) {
                Debug.Log("Stuck in infinite loop");
                break;
            }

            iterations += 1;

            if (openNodes.Count > maxNodesInHeap) {
                maxNodesInHeap = openNodes.Count;
            }

            //Get the node with the lowest f cost
            int timeBefore = Environment.TickCount;

            Node nextNode = openNodes.Dequeue();

            //Close this cell
            Vector2Int cellPos = Vector2Int.FloorToInt(nextNode.position);

            int roundedHeading = NavigationHelper.RoundValue(nextNode.heading, agentDynamics.headingResolution);

            HashSet<int> closedHeadingsInThisCell = closedCells[cellPos.x, cellPos.y];

            bool haveAlreadyClosedCell = false;

            //Close the cell, but we can still drive into this cell from another angle
            if (!closedHeadingsInThisCell.Contains(roundedHeading)) {
                closedHeadingsInThisCell.Add(roundedHeading);
            } else {
                haveAlreadyClosedCell = true;
            }
            //We have already expanded a better node with the same heading so dont expand this node
            if (haveAlreadyClosedCell) {
                iterations -= 1;
                continue;
            }

            if (CollisionCheck(nextNode)) {
                iterations -= 1;
                collisions.Add(nextNode);
                continue;
            }

            //For debugging
            allExpandedNodes.Add(nextNode);


            currentEndCar = targetPoses[nextNode.gridIndex.x, nextNode.gridIndex.y];



            ////Check if the vehicle has reached the target
            //float distanceSqrToGoal = (nextNode.position - endCar.position).sqrMagnitude;
            //
            ////But we also need to make sure the vehiclke has correct heading
            //float headingDifference = WrapedAngleDiff(endCar.heading, nextNode.heading);

            //If we end up in the same cell or is within a certain distance from the goal
            //if ((distanceSqrToGoal < sqrPosAccuracy || (cellPos.x == goalCellPos.x && cellPos.y == goalCellPos.y)) && headingDifference < Mathf.Max(headingAccuracy, agentDynamics.headingResolution * 0.5f)) {
            if(currentEndCar != null) {
                Debug.Log(currentEndCar.gridIndex);
            }
            if (currentEndCar != null &&  ((nextNode.position - currentEndCar.position).sqrMagnitude < sqrPosAccuracy ) && WrapedAngleDiff(currentEndCar.heading, nextNode.heading) < Mathf.Max(headingAccuracy, agentDynamics.headingResolution * 0.5f)) {
                finalNode = nextNode;
                endCar = currentEndCar;
                endPathIndex = (int)targetPosePathLocation[currentEndCar.gridIndex.x, currentEndCar.gridIndex.y].x;
                endPos = currentEndCar.position;
                //Make sure the end node has the same position as the target
                //finalNode.position.x = endCar.position.x;
                //finalNode.position.y = endCar.position.y;
                break;
            }
            //If we havent found the goal, then expand this node
            else {
                if(sw.ElapsedMilliseconds >= 5000) {
                    finalNode = nextNode;
                    break;
                }
                //Get all child nodes
                timeBefore = Environment.TickCount;

                List<Node> children = GetChildrenToNode(nextNode, endCar);


                //Should we add any of the child nodes to the open nodes?
                foreach (Node child in children) {
                    Vector2Int childCell = Vector2Int.FloorToInt(child.position);

                    int roundedChildHeading = NavigationHelper.RoundValue(child.heading, agentDynamics.headingResolution);

                    //Has this cell been closed with this heading?
                    //If so, it means we already have a path at this cell with this heading, 
                    //and the existing node is cheaper because we have already expanded it
                    if (closedCells[childCell.x, childCell.y].Contains(roundedChildHeading)) {
                        prunedNodes += 1;

                        continue;
                    }

                    //Have we already expanded a node with lower cost in this cell at this heading?
                    float costSoFar = child.gCost;

                    //The dictionary with lowest cost nodes in this cell
                    Dictionary<int, Node> nodesWithLowestCost = lowestCostNodes[childCell.x, childCell.y];

                    //Have we expanded with this angle to the cell before?
                    if (nodesWithLowestCost.ContainsKey(roundedChildHeading)) {
                        ////If the open node has a large gCost then we need to update that node with data
                        ////from the child node
                        //if (costSoFar < nodesWithLowestCost[roundedChildHeading].gCost) {
                        //    //If this child node is better then we should update the node in the open list
                        //    //which is faster than deleting the old node and adding this child node
                        //    Node existingNode = nodesWithLowestCost[roundedChildHeading];
                        //
                        //    child.StealDataFromThisNode(existingNode);
                        //
                        //    //Modify the heap-position of the node already in the open nodes
                        //    openNodes.Enqueue(existingNode, existingNode.fCost + existingNode.hCost * 0.0001f);
                        //
                        //}
                        ////If the open node has a smaller gCost, then we dont need this child node, so do nothing
                        //
                        //prunedNodes += 1;

                        continue;
                    } else {
                        nodesWithLowestCost[roundedChildHeading] = child;

                    }
                    
                    //Dont add the node if its colliding with an obstacle or is outside of map
                    if (!IsCellWithinGrid(child.gridIndex) || heuristicsGrid[node.gridIndex.x, node.gridIndex.y] > 1000) { 
                     prunedNodes += 1;
                     continue;
                   }

                    openNodes.Enqueue(child, child.fCost + child.hCost * 0.0001f);
                }
            }
        }
        //Generate the final path when Hybrid A* has found the goal
        List<Node> finalPath = GenerateFinalPath(finalNode);
        

        return finalPath;
    }
    bool IsCellWithinGrid(Vector2Int gridIndex) {
        return gridIndex.x >= 0 && gridIndex.x < gridsize && gridIndex.y >= 0 && gridIndex.y < gridsize;
    }
    bool CollisionCheck(Node node) {
        //if (obstacleDistanceField[node.gridIndex.x, node.gridIndex.y] > agentDynamics.outerRadius) {
        //    return false;
        //}
        Vector2 nodeFwd = new Vector2(Mathf.Sin(node.heading), Mathf.Cos(node.heading));
        Vector2 nodeRgt = new Vector2(-nodeFwd.y, nodeFwd.x);
        var pl = colGrid[node.gridIndex.x, node.gridIndex.y];

        for (int i = 0; i < pl.Length; i++) {
            Vector2 p = pl[i];
            if(Mathf.Abs(Vector2.Dot(p - node.position, nodeFwd)) < 0.5f + agentDynamics.halfLength / pixelSize &&
               Mathf.Abs(Vector2.Dot(p - node.position, nodeRgt)) < 0.5f + agentDynamics.halfWidth / pixelSize) {
                return true;
            }
        }

        return false;
    }
    private static List<Node> GenerateFinalPath(Node finalNode) {
        List<Node> finalPath = new List<Node>();

        //Generate the path
        Node currentNode = finalNode;

        //Loop from the end of the path until we reach the start node
        while (currentNode != null) {
            finalPath.Add(currentNode);

            //Get the next node
            currentNode = currentNode.previousNode;
        }

        //If we have found a path 
        if (finalPath.Count > 1) {
            //Reverse the list so the finalNode is the last one in the list
            finalPath.Reverse();

            //Make sure the first node has the same driving direction has the second node
            //We dont really need it but it looks better when debugging
            finalPath[0].isReversing = finalPath[1].isReversing;
        }

        return finalPath;
    }
}
