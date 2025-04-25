using Navigation;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public static class NavigationHelper {


    struct DistanceFieldNode {
        public int x;
        public int y;
        public int xClosest;
        public int yClosest;
        public float dist;

        public DistanceFieldNode(int x, int y, int xClosest, int yClosest) {
            this.x = x;
            this.y = y;
            this.xClosest = xClosest;
            this.yClosest = yClosest;
            dist = Mathf.Sqrt((x - xClosest) * (x - xClosest) + (y - yClosest) * (y - yClosest));
        }
        public DistanceFieldNode(Vector2Int pos, Vector2Int closest) {
            this.x = pos.x;
            this.y = pos.y;
            this.xClosest = closest.x;
            this.yClosest = closest.y;
            dist = Mathf.Sqrt((x - xClosest) * (x - xClosest) + (y - yClosest) * (y - yClosest));
        }

    }
    public static float[,] GenerateDistanceField(Vector2Int dim, float maxDist, List<Vector2Int> startCoords, bool normalize = false) {
        var distanceField = new float[dim.x,dim.y];
        GenerateDistanceField(distanceField, dim, maxDist, startCoords, normalize);
        return distanceField;
    }

    public static void GenerateDistanceField(float[,] distanceField,  Vector2Int dim, float maxDist, List<Vector2Int> startCoords, bool normalize = false) {

        //var sw = System.Diagnostics.Stopwatch.StartNew();
        //Initialize
        for (int x = 0; x < dim.x; x++) {
            for (int y = 0; y < dim.y; y++) {
                distanceField[x, y] = float.MaxValue;
            }
        }

        for (int i = 0; i < startCoords.Count; i++) {
            distanceField[startCoords[i].x, startCoords[i].y] = 0;
        }


        List<MapPathPoint> resultPath = new List<MapPathPoint>();
        PriorityQueue<DistanceFieldNode, float> OpenList = new PriorityQueue<DistanceFieldNode, float>();

        bool[,] closed = new bool[dim.x, dim.y];

        // add start node to Open List
        for (int i = 0; i < startCoords.Count; i++) {
            OpenList.Enqueue(new DistanceFieldNode(startCoords[i], startCoords[i]), 0);
        }
        //ebug.Log("Init took " + sw.ElapsedMilliseconds);
        //w.Restart();
        //ebug.Log("TODO DEBUG_InstantClose");

        while (OpenList.Count != 0) {
            DistanceFieldNode current = OpenList.Dequeue();
            if (!closed[current.x, current.y]) {
                closed[current.x, current.y] = true;
                for (int x1 = -1; x1 <= 1; x1++) {
                    int xc = current.x + x1;
                    if (xc >= 0 && xc < dim.x) {
                        for (int y1 = -1; y1 <= 1; y1++) {
                            int yc = current.y + y1;
                            if (yc >= 0 && yc < dim.y) {
                                if (!closed[xc, yc]) {


                                    var neigbor = new DistanceFieldNode(xc, yc, current.xClosest, current.yClosest);
                                    if (neigbor.dist < maxDist) {
                                        if (distanceField[xc, yc] > neigbor.dist) {
                                            distanceField[xc, yc] = neigbor.dist;
                                            OpenList.Enqueue(neigbor, neigbor.dist);
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }
        //Debug.Log("Expand took " + sw.ElapsedMilliseconds);
        //
        //sw.Restart();
        if (normalize) {
            float invMaxDist = 1 / maxDist;
            for (int x = 0; x < dim.x; x++) {
                for (int y = 0; y < dim.y; y++) {
                    distanceField[x, y] = Mathf.Clamp01(distanceField[x, y] * invMaxDist);
                }
            }
        }
        //Debug.Log("Normalize took " + sw.ElapsedMilliseconds);
    }


    static Vector2Int GetFlowOnGrid(int x, int y, float[,] distanceField, Vector2Int dim) {
        Vector2Int dir = new Vector2Int();
        if(x >= 0 && x < dim.x && y >= 0 && y < dim.y) {
            float val = distanceField[x, y];
            for (int x1 = -1; x1 <= 1; x1++) {
                int xc = x + x1;
                if (xc >= 0 && xc < dim.x) {
                    for (int y1 = -1; y1 <= 1; y1++) {
                        int yc = y + y1;
                        if (yc >= 0 && yc < dim.y) {
                            float valC = distanceField[xc, yc];
                            if (valC < val) {
                                val = valC;
                                dir = new Vector2Int(x1, y1);
                            }
                        }
                    }
                }
            }
        }
        
        return dir;
    }

    public static void GenerateFlowField(Vector2[,] flowField, float[,] distanceField, Vector2Int dim) {

        for (int x = 0; x < dim.x; x++) {
            for (int y = 0; y < dim.y; y++) {

                Vector2Int dir = GetFlowOnGrid(x,y,distanceField,dim);
                dir += GetFlowOnGrid(x + dir.x, y + dir.y, distanceField, dim);
                dir += GetFlowOnGrid(x + dir.x, y + dir.y, distanceField, dim);
                dir += GetFlowOnGrid(x + dir.x, y + dir.y, distanceField, dim);
                
                flowField[x,y] = ((Vector2)dir).normalized;
            }
        }
    }


    struct FlowFieldNode {
        public int x;
        public int y;

        public float dist;

        public FlowFieldNode(int x, int y, float dist) {
            this.x = x;
            this.y = y;
            this.dist = dist;
        }
        public FlowFieldNode(Vector2Int pos, float dist) {
            this.x = pos.x;
            this.y = pos.y;
            this.dist = dist;
        }

    }
    public static float GenerateFlowField(float[,] distanceField, bool[,] obstacles, Vector2Int dim, List<Vector2Int> startCoords) {

        //var sw = System.Diagnostics.Stopwatch.StartNew();
        //Initialize
        for (int x = 0; x < dim.x; x++) {
            for (int y = 0; y < dim.y; y++) {
                distanceField[x, y] = float.MaxValue;
            }
        }

        for (int i = 0; i < startCoords.Count; i++) {
            distanceField[startCoords[i].x, startCoords[i].y] = 0;
        }


        List<MapPathPoint> resultPath = new List<MapPathPoint>();
        PriorityQueue<FlowFieldNode, float> OpenList = new PriorityQueue<FlowFieldNode, float>();

        bool[,] closed = obstacles;

        // add start node to Open List
        for (int i = 0; i < startCoords.Count; i++) {
            OpenList.Enqueue(new FlowFieldNode(startCoords[i],0), 0);
        }
        //ebug.Log("Init took " + sw.ElapsedMilliseconds);
        //w.Restart();
        //ebug.Log("TODO DEBUG_InstantClose");
        float maxDist = 0;
        while (OpenList.Count != 0) {
            FlowFieldNode current = OpenList.Dequeue();
            if (!closed[current.x, current.y]) {
                closed[current.x, current.y] = true;
                for (int x1 = -1; x1 <= 1; x1++) {
                    int xc = current.x + x1;
                    if (xc >= 0 && xc < dim.x) {
                        for (int y1 = -1; y1 <= 1; y1++) {
                            int yc = current.y + y1;
                            if (yc >= 0 && yc < dim.y) {
                                if (!closed[xc, yc]) {

                                    var neigbor = new FlowFieldNode(xc, yc, current.dist + Mathf.Sqrt(x1 * x1 + y1 * y1));
                                    maxDist = Mathf.Max(maxDist, neigbor.dist);

                                    if (distanceField[xc, yc] > neigbor.dist) {
                                        distanceField[xc, yc] = neigbor.dist;
                                        OpenList.Enqueue(neigbor, neigbor.dist);
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }
        //Debug.Log("Expand took " + sw.ElapsedMilliseconds);
        //
        //sw.Restart();

       
        //Debug.Log("Normalize took " + sw.ElapsedMilliseconds);
        return maxDist;
    }

    public static int RoundValue(float value, float roundValue) {//TODO use byte for overflow 
        int roundedValue = (int)(Mathf.Round(value / roundValue));
        
        return roundedValue;
    }

    public static float GetHeadingAngle(Vector2 heading) {
        return ((-Vector2.SignedAngle(new Vector2(0, 1), heading) + 360) % 360) * Mathf.Deg2Rad;
    }

    //Wrap angle in radians, is called M in the report
    //http://www.technologicalutopia.com/sourcecode/xnageometry/mathhelper.cs.htm
    public static float WrapAngleInRadians(float angle) {//TODO use byte for overflow 
        float PI = Mathf.PI;
        float TWO_PI = PI * 2f;

        angle = (float)System.Math.IEEERemainder((double)angle, (double)TWO_PI);

        //if (angle <= -PI)
        //{
        //    angle += TWO_PI;
        //}
        //else if (angle > PI)
        //{
        //    angle -= TWO_PI;
        //}

        if (angle > 2f * PI) {
            angle = angle - 2f * PI;
        }
        if (angle < 0f) {
            angle = 2f * PI + angle;
        }

        return angle;
    }

    static void PlotLine(int x0, int y0, int x1, int y1, int limit, List<Vector2Int> points) {
        int dx = Mathf.Abs(x1 - x0);
        int sx = x0 < x1 ? 1 : -1;
        int dy = -Mathf.Abs(y1 - y0);
        int sy = y0 < y1 ? 1 : -1;
        int error = dx + dy;

        while (true) {
            if (x0 < 0 ||x0 >= limit || y0 < 0 || y0 >= limit) {
                break;
            }
            points.Add(new Vector2Int(x0, y0));
            if (x0 == x1 && y0 == y1) break;
            int e2 = 2 * error;
            if (e2 >= dy) {
                if (x0 == x1) break;
                error += dy;
                x0 += sx;
            }
            if (e2 <= dx) {
                if (y0 == y1) break;
                error += dx;
                y0 += sy;
            }
        }
    }
    
    public static void RasterizeLineWithCorrespondindances(Vector2 start, Vector2 end, List<Vector2Int> rasterized, int limit, List<Vector2> points, List<Vector2> directions) {
        var r = RasterizeLine(start, end, limit);
        rasterized.AddRange(r);
        for (int i = 0; i < r.Count; i++) {

        }
    }
    public static List<Vector2Int> RasterizeLine(Vector2 start, Vector2 end,  int limit) {
        List<Vector2Int> rasterized = new List<Vector2Int>();
        int x0 = Mathf.FloorToInt(start.x);
        int y0 = Mathf.FloorToInt(start.y);
        int x1 = Mathf.FloorToInt(end.x);
        int y1 = Mathf.FloorToInt(end.y);

        PlotLine(x0, y0, x1, y1, limit, rasterized);
        return rasterized;
    }
    public static Vector2 ClosestPointOnLine(Vector2 p0, Vector2 p1, Vector2 p) {
        var rel = p - p0;
        var comp = p1 - p0;
        float mag = comp.magnitude;
        return Mathf.Clamp01(Vector2.Dot(rel, comp) / mag / mag) * comp+ p0;
    }
    public static float PointLineDistance(Vector2 p0, Vector2 p1, Vector2 p) {
        var pc = ClosestPointOnLine(p0, p1, p);
        return  (p - pc).magnitude;
    }

    public static float PointLineDelta(Vector2 p0, Vector2 p1, Vector2 p) {
        var rel = p - p0;
        var comp = p1 - p0;
        float mag = comp.magnitude;
        return Mathf.Clamp01(Vector2.Dot(rel, comp) / mag / mag);
    }
    public static void GererateCollisionGrid(Vector2[,][] colGrid, bool[,] obstacles, Vector2Int dim, float minRadius, float maxRadius) {
        int checkRange = Mathf.CeilToInt(maxRadius) * 2 + 1;
        List<Vector2Int> checkRelPos = new List<Vector2Int>();
        for (int x = -checkRange; x <= checkRange; x++) {
            for (int y = -checkRange; y <= checkRange; y++) {
                if(new Vector2(x, y).magnitude >= minRadius && new Vector2(x, y).magnitude <= maxRadius) {
                    checkRelPos.Add(new Vector2Int(x, y));
                }
            }
        }

        var asdf = checkRelPos.OrderBy(val => val.sqrMagnitude).ToArray();

        for (int x = 0; x < dim.x; x++) {
            for (int y = 0; y < dim.y; y++) {
               var l = new List<Vector2>();
               for(int i = 0; i < asdf.Length; i++) {
                    var checkpos = asdf[i] + new Vector2Int(x,y);
                    if(checkpos.x < dim.x && checkpos.y < dim.y && checkpos.x >= 0 &&  checkpos.y >= 0) {
                        if (obstacles[checkpos.x, checkpos.y]) {
                            l.Add(checkpos +new Vector2(0.5f, 0.5f));
                        }
                    }
                }
                colGrid[x, y] = l.ToArray();
            }
        }
    }

}