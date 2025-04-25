using Navigation;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Profiling;
using Navigation;
public class PathPlanning : MonoBehaviour
{
    public NavigationMap2 map;

    [Header("Border")]
    public int borderSteps = 9;
    public float borderStepSize = 0.4f;
    public float borderStepCostIncrease = 1;
    public int mapBorderCount = 6;
    [Header("Agent")]
    public float agentRadius;
    public float navMeshAgentRadius;
    public float agentRadiusOffset;

    [Header("Raster")]
    public float rasterResolution = 0.1f;
    [Header("Path Generation")]
    List<NavMeshBuildSource> areaSources = new List<NavMeshBuildSource>();

    List<Mesh> areaMeshes = new List<Mesh>();
    public float pathSubdivisionLength = 0.5f;
    [Range(0, 10)]
    public int pathSmoothingItterations = 10;
    public float pathEdgeCompensation = 0.1f;
    public float pathMaxEdgeCompensation = 0.3f;

    public Mesh baseMesh;


    public List<StaticObstacle> staticObstacles = new List<StaticObstacle>();


    [Serializable]
    public class StaticObstacle {
        public UnityEngine.AI.NavMeshObstacle obstacle;
        public Vector2 position;
        public DateTime firstSeen;
        public DateTime lastSeen;
        public DateTime seeThrough;
        public float radius;
        public bool currentlySeeThrough;
        public bool inCriticalZone;
        public StaticObstacle(Vector2 position, float radius) {
            this.position = position;
            this.radius = radius;
            firstSeen = DateTime.Now;
            lastSeen = firstSeen;
            seeThrough = DateTime.Now;

        }
        public void CreateObstacle() {
            obstacle = new GameObject().AddComponent<UnityEngine.AI.NavMeshObstacle>();
            obstacle.shape = UnityEngine.AI.NavMeshObstacleShape.Capsule;

            obstacle.carving = true;
            obstacle.carveOnlyStationary = false;
            obstacle.carvingTimeToStationary = 0;
            obstacle.transform.position = new Vector3(position.x, 0, position.y);
            UpdateSize(radius);
        }

        public void UpdateSize(float radius) {
            this.radius = radius;
            if (obstacle != null) {
                obstacle.size = new Vector3(radius * 2, 1, radius * 2);
                obstacle.radius = Mathf.Max(radius, 0.1f);
            }
        }

        public void Destroy() {
            if (obstacle != null) {
                GameObject.Destroy(obstacle.gameObject);
            }
        }
    }

    public void SetMap(NavigationMap2 map) {
        this.map = map;
        for (int i = 0; i < staticObstacles.Count; i++) {
            staticObstacles[i].Destroy();
            staticObstacles.RemoveAt(i);
            i--;
        }
        GenerateNavigationMap();
    }

    public float maxObstacleDistance = 4;
    private void Update() {

        var navigationAgentRadius = FindObjectOfType<NavigationAgent>().state.radius;
        var navigationAgentPos = FindObjectOfType<NavigationAgent>().state.position;
        var navigationAgentForward = FindObjectOfType<NavigationAgent>().state.forward;


        Profiler.BeginSample("Grab Laser Input");
        var laserPoints = FindObjectOfType<NavigationAgent>().state.laserPoints.Where(val => val != Vector2.zero).ToList();
        //var originalLaserPoints = laserPoints.ToList();
        float maxObstacleDistanceSqr = maxObstacleDistance * maxObstacleDistance;
        laserPoints = laserPoints.Where(val => (navigationAgentPos - val).sqrMagnitude < maxObstacleDistanceSqr).ToList();

        Profiler.EndSample();


        //Downsample To Grid
        Profiler.BeginSample("Downsample");

        laserPoints = laserPoints.Select(val => new Vector2(Mathf.Round(val.x * 10) / 10, Mathf.Round(val.y * 10) / 10)).Distinct().Where(val => !map.CheckObstacle(val, 0.01f)).ToList();



        Profiler.EndSample();


        Profiler.BeginSample("Create Obstacles");


        for (int i = 0; i < laserPoints.Count; i++) {
            var match = staticObstacles.FirstOrDefault(val => val.position == laserPoints[i]);
            if (match == null) {
                var newObstacle = new StaticObstacle(laserPoints[i], navigationAgentRadius - navMeshAgentRadius);
                staticObstacles.Add(newObstacle);
                

            } else {
                match.lastSeen = DateTime.Now;

            }
        }
        for (int i = 0; i < staticObstacles.Count; i++) {
            var match = staticObstacles[i];
            if (match.obstacle == null && match.firstSeen == match.lastSeen && (DateTime.Now - match.firstSeen).TotalMilliseconds > 300) {
                staticObstacles[i].Destroy();
                staticObstacles.RemoveAt(i);
                i--;
            }
            //create world Obstacle
            if (match.obstacle == null && !match.inCriticalZone && (match.lastSeen - match.firstSeen).TotalMilliseconds > 300) {
                if (match.obstacle == null) {
                    match.CreateObstacle();
                }
            }
        }

        Profiler.EndSample();


        Profiler.BeginSample("Update Obstacles");

        for (int i = 0; i < laserPoints.Count; i++) {
            var match = staticObstacles.FirstOrDefault(val => val.position == laserPoints[i]);
            if (match != null) {
                match.lastSeen = DateTime.Now;
            }
        }
        for (int i = 0; i < staticObstacles.Count; i++) {
            if ((DateTime.Now - staticObstacles[i].lastSeen).TotalSeconds >= 5) {
                staticObstacles[i].Destroy();
                staticObstacles.RemoveAt(i);
                i--;
            }
        }
        Profiler.EndSample();

        for (int i = 0; i < staticObstacles.Count; i++) {
            staticObstacles[i].currentlySeeThrough = false;
        }
        ApplyVisibilityMask(new Vector2(FindObjectOfType<NavigationAgent>().frontLaserTransform.position.x, FindObjectOfType<NavigationAgent>().frontLaserTransform.position.z),
            FindObjectOfType<NavigationAgent>().state.unfilteredLaserPointsFront);
        ApplyVisibilityMask(new Vector2(FindObjectOfType<NavigationAgent>().backLaserTransform.position.x, FindObjectOfType<NavigationAgent>().backLaserTransform.position.z),
            FindObjectOfType<NavigationAgent>().state.unfilteredLaserPointsBack);

        for (int i = 0; i < staticObstacles.Count; i++) {
            var currentObstacle = staticObstacles[i];
            if (currentObstacle.currentlySeeThrough) {
                if ((DateTime.Now - currentObstacle.seeThrough).TotalSeconds > 1) {
                    staticObstacles[i].Destroy();
                    staticObstacles.RemoveAt(i);
                    i--;
                }
            } else {
                currentObstacle.seeThrough = DateTime.Now;
            }
        }


        for (int i = 0; i < staticObstacles.Count; i++) {
            staticObstacles[i].currentlySeeThrough = false;
        }
        for (int i = 0; i < staticObstacles.Count; i++) {
            if (staticObstacles[i].obstacle != null) {
                NavigationDebug.DrawCircle(staticObstacles[i].position, navigationAgentRadius, Color.yellow);
            }
        }
        if (StartTruOS.main != null) {
            StartTruOS.main.truOSInformation.mapDynamicObstacles = staticObstacles.Where(val => val.obstacle != null).Select(val => new Vector2(Mathf.Round(val.position.x * 100), Mathf.Round(val.position.y * 100))).ToList();
        }
    }



    void ApplyVisibilityMask(Vector2 laserPos, List<Vector2> laserPoints) {

        Profiler.BeginSample("Generate Laser Mask");
        //Remove Dynamic with LaserMask
        float[] distancesForAngle = Enumerable.Repeat(0.0f, 360).ToArray();
        var rasterizedLaserPoints = laserPoints.ToList();// FindObjectOfType<NavigationAgent>().state.unfilteredLaserPointsFront;//.Select(val => new Vector2(Mathf.Round(val.x * 10) / 10, Mathf.Round(val.y * 10) / 10)).Distinct().ToList();
        if (rasterizedLaserPoints.Count == 0) {
            return;
        }

        Vector2 laserStartNormal = (rasterizedLaserPoints[0] - laserPos).normalized;
        float angleRange = Mathf.Clamp(Mathf.RoundToInt(Vector2.SignedAngle(laserStartNormal, rasterizedLaserPoints.Last() - laserPos) + 180), 0, 360);

        for (int i = 0; i < rasterizedLaserPoints.Count; i++) {
            Vector2 currentLaserPoint = rasterizedLaserPoints[i];
            Vector2 relativeLaserPoint = currentLaserPoint - laserPos;
            float currentDistance = relativeLaserPoint.magnitude;
            int angle = Mathf.Clamp(Mathf.RoundToInt(Vector2.SignedAngle(laserStartNormal, relativeLaserPoint) + 180), 0, 359);
            float lastAngleDistance = distancesForAngle[angle];
            if (lastAngleDistance == 0 || lastAngleDistance > currentDistance) {
                distancesForAngle[angle] = currentDistance;
            }
        }


        Profiler.EndSample();
#if UNITY_EDITOR
        if (NavigationDebug.DebugDraw) {
            var laserMaskPositions = new Vector2[360];
            for (int i = 0; i < distancesForAngle.Length; i++) {
                int angle = i - 180;
                laserMaskPositions[i] = (Vector2)(Quaternion.Euler(0, 0, angle) * laserStartNormal) * distancesForAngle[i];

            }

            for (int i = 0; i < laserMaskPositions.Length; i++) {
                NavigationDebug.DrawLine(laserPos + laserMaskPositions[i], laserPos + laserMaskPositions[(i + 1) % laserMaskPositions.Length], Color.red);
            }
        }
#endif


        //TODO maybe put laserpoints into buckets so error near laser gets canceled
        Profiler.BeginSample("Update Obstacles Visibility");
        for (int i = 0; i < staticObstacles.Count; i++) {
            var currentObstacle = staticObstacles[i];
            Vector2 relativeObstaclePosition = currentObstacle.position - laserPos;
            float obstacleDistance = relativeObstaclePosition.magnitude;
            int angle = Mathf.Clamp(Mathf.RoundToInt(Vector2.SignedAngle(laserStartNormal, relativeObstaclePosition) + 180), 0, 359);
            float maskDistance = distancesForAngle[angle];
            currentObstacle.currentlySeeThrough = currentObstacle.currentlySeeThrough || (obstacleDistance < maskDistance - 0.1f);
        }
        Profiler.EndSample();
    }


    public void GenerateNavigationMap() {

        Transform buildRoot = new GameObject("NavmeshBuildRoot").transform;
        var floorCollider = buildRoot.gameObject.AddComponent<BoxCollider>();
        floorCollider.size = new Vector3(map.size.x + 2, 1, map.size.y + 2);
        floorCollider.center = new Vector3((map.size.x + 2) / 2, -0.5f, (map.size.y + 2) / 2);

        var obstacle = new GameObject("Static Obstacle");
        
        var obstacleCollider = obstacle.AddComponent<BoxCollider>();
        obstacleCollider.transform.localScale = new Vector3(Mathf.Max(0.15f, map.pixelSize), 1, Mathf.Max(0.15f, map.pixelSize));
        bool[,] obstacles = map.obstacles;
        for (int x = 0; x < map.resolution.x; x++){
            for (int y = 0; y < map.resolution.y; y++) {
                if (obstacles[x,y]) {
                    Instantiate(obstacle, new Vector3((x + 0.5f) * map.pixelSize, 0, (y + 0.5f) * map.pixelSize), Quaternion.identity, buildRoot);
                }
            }
        }

        buildRoot.position = map.offset.AsVector3();
        GenerateNavigationMap(buildRoot);
        if (Application.isPlaying) {
            Destroy(buildRoot.gameObject);
            Destroy(obstacle);
        } else {
            DestroyImmediate(buildRoot.gameObject);
            DestroyImmediate(obstacle);
        }
    }

    public void GenerateNavigationMap(Transform buildRoot, NavMeshCollectGeometry navMeshCollectGeometry = NavMeshCollectGeometry.PhysicsColliders) {
        //Setup
        int layermaskAll = ~0;
        Bounds bounds = new Bounds(Vector3.zero, Vector3.one * 1000);
        NavMeshBuildSettings settings = new NavMeshBuildSettings() { agentClimb = 0.2f, agentHeight = 2, agentSlope = 0.2f, minRegionArea = 0.1f };
        List<NavMeshBuildMarkup> markups = new List<NavMeshBuildMarkup>() {
                new NavMeshBuildMarkup() { area = 0, ignoreFromBuild = false}
            };
        List<NavMeshBuildSource> sources = new List<NavMeshBuildSource>();
        areaSources.Clear();
        areaMeshes.Clear();
        //Prepare Navigation Sources
        //for (int i = 0; i < buildRoot.childCount; i++) {
        //    buildRoot.GetChild(i).gameObject.AddComponent<BoxCollider>();
        //}
        NavMeshBuilder.CollectSources(buildRoot, layermaskAll, navMeshCollectGeometry, 0, markups, sources);

        baseMesh = null;
        //Build Border Areas
        settings.agentRadius = 0;
        var currentSource = sources;
        for (int i = 0; i < borderSteps; i++) {

            NavMeshData data = NavMeshBuilder.BuildNavMeshData(settings, currentSource, bounds, Vector3.zero, Quaternion.identity);
            NavMesh.RemoveAllNavMeshData();
            NavMesh.AddNavMeshData(data);
            NavMeshTriangulation triangulation = NavMesh.CalculateTriangulation();

            Mesh mesh = new Mesh();
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.vertices = triangulation.vertices.Select(val => val.y < 0.2f ? new Vector3(val.x, 0, val.z) : Vector3.zero).ToArray();
            mesh.triangles = triangulation.indices;
            mesh.RecalculateBounds();
            areaMeshes.Add(mesh);
            var meshSource = new NavMeshBuildSource() { area = 3 + i, shape = NavMeshBuildSourceShape.Mesh, sourceObject = mesh, size = mesh.bounds.size, transform = Matrix4x4.identity };
            areaSources.Add(meshSource);
            currentSource = new List<NavMeshBuildSource>() { meshSource };
            settings.agentRadius = borderStepSize;

            if (i == 0) {
                baseMesh = mesh;
            }
        }
        agentRadius = float.NegativeInfinity;
    }

    public void SetAgent(NavigationAgent agent) {
        agentRadius = agent.state.radius - agentRadiusOffset;

        if (areaMeshes.Count == 0) {
            return;
        }
        //Register Border Areas
        int startArea = Mathf.Min(mapBorderCount - 1, Mathf.FloorToInt(agentRadius / borderStepSize));
        int areaCount = Mathf.Min(mapBorderCount, borderSteps - startArea);
        navMeshAgentRadius = agentRadius - (startArea * borderStepSize);


        for (int i = 0; i < staticObstacles.Count; i++) {
            staticObstacles[i].UpdateSize(agentRadius - navMeshAgentRadius);
        }
        for (int i = 0; i < areaCount; i++) {
            NavMesh.SetAreaCost(i + startArea + 3, (areaCount - i) * borderStepCostIncrease);
        }
        areaSources.Clear();

        for (int i = 0; i < areaCount; i++) {
            areaSources.Add(new NavMeshBuildSource() { area = 3 + startArea + i, shape = NavMeshBuildSourceShape.Mesh, sourceObject = areaMeshes[startArea + i], size = areaMeshes[startArea + i].bounds.size, transform = Matrix4x4.identity });
        }



        NavMeshBuildSettings settings = new NavMeshBuildSettings() { agentRadius = navMeshAgentRadius, agentClimb = 0.1f, agentHeight = 2, agentSlope = 0 };

        //Bake Navigation Mesh
        NavMeshData areaData = NavMeshBuilder.BuildNavMeshData(settings, areaSources, new Bounds(Vector3.zero, Vector3.one * 1000), Vector3.zero, Quaternion.identity);
        NavMesh.RemoveAllNavMeshData();
        NavMesh.AddNavMeshData(areaData);
    }

    public bool enableObstacles;
    public NavigationPath2 GetPath(NavigationAgent agent, NavigationPath2.PathPoint startPose, NavigationPath2.PathPoint endPose, bool allowReplaning = true) {
        if (agentRadius != agent.state.radius) {
            SetAgent(agent);
        }


        NavMeshPath path = new NavMeshPath();


        NavMesh.CalculatePath(startPose.pos.AsVector3(), endPose.pos.AsVector3(), NavMesh.AllAreas, path);

        if (path.status != NavMeshPathStatus.PathComplete) {

            var invalidPath = new NavigationPath2(agent, null, allowReplaning);
            return invalidPath;
        }
        var corners = path.corners.Select(val => new Vector2(val.x, val.z)).ToList();

        //subdividePath
        for (int i = 0; i < corners.Count - 1; i++) {
            var p0 = corners[i];
            var p1 = corners[i + 1];
            float length = (p0 - p1).magnitude;

            int subDivs = Mathf.FloorToInt(length / pathSubdivisionLength);

            for (int j = 1; j <= subDivs; j++) {
                corners.Insert(i + 1, Vector2.Lerp(p0, p1, j / (float)(subDivs + 1)));
                i++;
            }
        }

        bool resamplePingPong = false;
        //Processing
        for (int i = 0; i < pathSmoothingItterations; i++) {

            for (int j = 1; j < corners.Count - 1; j++) {
                var p0 = corners[j];
                var p1 = corners[j + 1];
                var dir = (p1 - p0).normalized;
                var tangent = new Vector2(-dir.y, dir.x);
                NavMeshHit edgeHit;
                NavMesh.FindClosestEdge(new Vector3(p0.x, 0, p0.y), out edgeHit, NavMesh.AllAreas);
                if (edgeHit.distance < pathMaxEdgeCompensation) {
                    NavMeshHit moveHit;
                    Vector2 edgeHitNormal = new Vector2(edgeHit.normal.x, edgeHit.normal.z);
                    edgeHitNormal = (tangent * Vector3.Dot(tangent, edgeHitNormal));
                    NavMesh.Raycast(new Vector3(p0.x, 0, p0.y), new Vector3(p0.x, 0, p0.y) + new Vector3(edgeHitNormal.x, 0, edgeHitNormal.y) * 1000, out moveHit, NavMesh.AllAreas);
                    p0 += edgeHitNormal * Mathf.Min(Mathf.Max(0, (moveHit.distance - edgeHit.distance) / 2), pathEdgeCompensation) * (pathMaxEdgeCompensation - Mathf.Min(pathMaxEdgeCompensation, edgeHit.distance)) / pathMaxEdgeCompensation;// Mathf.Min(stopDistance, (edgeHit.distance + moveHit.distance)/2) * ((stopDistance - Mathf.Min(stopDistance, edgeHit.distance)) / stopDistance) ;
                    if (NavigationDebug.DebugDraw) {
                        Debug.DrawRay(edgeHit.position, new Vector3(edgeHitNormal.x, 0, edgeHitNormal.y) * edgeHit.distance, new Color(1, 0.5f, 0));
                    }
                }
                corners[j] = p0;
            }

            var resampled = new List<Vector2>();
            resampled.Add(corners[0]);
            for (int j = (resamplePingPong ? 0 : 1); j < corners.Count - (resamplePingPong ? 1 : 2); j++) {
                resampled.Add((corners[j] + corners[j + 1]) / 2);
            }
            resampled.Add(corners[corners.Count - 1]);
            resamplePingPong = !resamplePingPong;
            corners = resampled;
        }
        List<NavigationPath2.PathPoint> poses = new List<NavigationPath2.PathPoint>();
        poses.Add(startPose);
        for (int i = 1; i < corners.Count -2; i++) {

            poses.Add(new NavigationPath2.PathPoint(corners[i], (corners[i + 1] - corners[i - 1]).normalized));
        }
        poses.Add(endPose);

        return new NavigationPath2(agent, poses, allowReplaning); 

    }
}
