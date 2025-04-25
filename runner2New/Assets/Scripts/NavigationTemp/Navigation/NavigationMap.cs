using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using System.Linq;
using System.IO;
using UnityEngine.Profiling;
using System;

namespace Navigation {
    [DefaultExecutionOrder(100000)]
    public class NavigationMap : MonoBehaviour {
        private static NavigationMap _main;

        public static NavigationMap main {
            get {
                if(_main == null) {
                    _main = FindObjectOfType<NavigationMap>(false);
                }
                return _main;
            }
        }

        [Header("Border")]
        public int borderSteps = 9;
        public float borderStepSize = 0.4f;
        public float borderStepCostIncrease = 1;
        public int mapBorderCount = 6;
        [Header("Agent")]
        public float agentRadius;
        public float navMeshAgentRadius;
        [Header("Raster")]
        public Material whiteMaterial;
        public ComputeShader expandRasterBorder;
        public float rasterResolution = 0.1f;
        public Texture2D rasterMap;
        public Vector2Int rasterSize;
        public Vector2 rasterTranslation;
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
        public Transform obstacleRoot;

        public class Obstacle : IComparer<Obstacle> {
            public int id;
            public Vector2 position;
            public DateTime firstSeen;
            public DateTime lastSeen;
            public Obstacle(Vector2 position, int id) {
                this.position = position;
                this.id = id;
                firstSeen = DateTime.Now;
                lastSeen = DateTime.Now;
            }

            public static int GenerateId(Vector2Int gridPosition) {
                return (short)gridPosition.x + (((short)gridPosition.y) << 16);
            }
            public int Compare(Obstacle x, Obstacle y) {
                return x.id.CompareTo(y.id);
            }
        }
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
            public void CreateObstacle(Transform obstacleRoot) {
                obstacle = new GameObject().AddComponent<UnityEngine.AI.NavMeshObstacle>();
                obstacle.transform.parent = obstacleRoot;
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
                    obstacle.radius = Mathf.Max(radius,0.1f);
                }
            }

            public void Destroy() {
                if(obstacle != null) {
                    GameObject.Destroy(obstacle.gameObject);
                }
            }
        }
        public bool drawObstacles = true;
        public float maxObstacleDistance = 4;

        private void Start() {
            obstacleRoot = new GameObject("Obstacles").transform;
        }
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

            laserPoints = laserPoints.Select(val => new Vector2(Mathf.Round(val.x * 10) / 10, Mathf.Round(val.y * 10) / 10)).Distinct().Where(val => !NavigationMap.main.SamplePosition(val)).ToList();
            //for (int i = 0; i < laserPoints.Count; i++) {
            //    NavigationDebug.DrawCircle(laserPoints[i], navigationAgentRadius , Color.yellow);
            //}

            for (int i = 0; i < laserPoints.Count; i++) {
                //trackedObstacles.BinarySearch()
            }



            
            //for (int i = 0; i < staticObstacles.Count; i++) {
            //    staticObstacles[i].Destroy();
            //}
            //staticObstacles.Clear();
            Profiler.EndSample();


            Profiler.BeginSample("Create Obstacles");

            
            for (int i = 0; i < laserPoints.Count; i++) {
                var match = staticObstacles.FirstOrDefault(val => val.position == laserPoints[i]);
                if (match == null) {
                    var newObstacle = new StaticObstacle(laserPoints[i], navigationAgentRadius - navMeshAgentRadius);
                    staticObstacles.Add(newObstacle);
                    newObstacle.inCriticalZone = SampleCriticalZone(laserPoints[i]);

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
                if (match.obstacle == null && !match.inCriticalZone &&  (match.lastSeen - match.firstSeen).TotalMilliseconds > 300) {
                    if (match.obstacle == null) {
                        match.CreateObstacle(obstacleRoot);
                    }
                }
            }

            Profiler.EndSample();

            //for (int i = 0; i < staticObstacles.Count; i++) {
            //    if(staticObstacles[i].obstacle != null) {
            //        staticObstacles[i].obstacle.enabled = enableObstacles;
            //    }
            //}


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
            if (drawObstacles) {
                for (int i = 0; i < staticObstacles.Count; i++) {
                    if (staticObstacles[i].obstacle != null) {
                        NavigationDebug.DrawCircle(staticObstacles[i].position, navigationAgentRadius, Color.yellow);
                    }
                }
            }
            if(StartTruOS.main != null) {
                StartTruOS.main.truOSInformation.mapDynamicObstacles = staticObstacles.Where(val => val.obstacle != null).Select(val => new Vector2(Mathf.Round(val.position.x * 100), Mathf.Round(val.position.y * 100))).ToList();
            }
        }



        void ApplyVisibilityMask(Vector2 laserPos, List<Vector2> laserPoints) {

            Profiler.BeginSample("Generate Laser Mask");
            //Remove Dynamic with LaserMask
            float[] distancesForAngle = Enumerable.Repeat(0.0f, 360).ToArray();
            var rasterizedLaserPoints = laserPoints.ToList();// FindObjectOfType<NavigationAgent>().state.unfilteredLaserPointsFront;//.Select(val => new Vector2(Mathf.Round(val.x * 10) / 10, Mathf.Round(val.y * 10) / 10)).Distinct().ToList();
            if(rasterizedLaserPoints.Count == 0) {
                return;
            }
            
            //Vector2 laserPosFront = new Vector2(FindObjectOfType<NavigationAgent>().frontLaserTransform.position.x, FindObjectOfType<NavigationAgent>().frontLaserTransform.position.z);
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

            //float[] distancesForAngleExpanded = distancesForAngle.ToArray();
            //float rasterDiameter = Mathf.Sqrt((0.1f * 0.1f) * 2) / 2;
            //for (int i = 0; i < angleRange; i++) {
            //    float currentDistance = distancesForAngle[i];
            //    int s = Mathf.CeilToInt(rasterDiameter / (currentDistance * Mathf.Tan(1)));
            //    for (int j = Mathf.Max(i - s,0); j <= Mathf.Min(i + s,359); j++) {
            //        if (distancesForAngleExpanded[j] == 0 || distancesForAngleExpanded[j] > currentDistance) {
            //            distancesForAngleExpanded[j] = currentDistance;
            //        }
            //    }
            //}
            //distancesForAngle = distancesForAngleExpanded;

            //for (int i = 0; i < angleRange; i++) {
            //    int startIndex = i;
            //    int endIndex = i - 1;
            //    for (int j = i; j < angleRange && distancesForAngle[j] == 0; j++) {
            //        endIndex = j;
            //    }
            //
            //    float start = distancesForAngle[(startIndex - 1 + 360) % 360];
            //    float end = distancesForAngle[(endIndex + 1) % 360];
            //
            //    int count = endIndex - startIndex + 2;
            //    if (count >= 2) {
            //        int k = 1;
            //        for (int j = startIndex; j <= endIndex; j++, k++) {
            //            distancesForAngle[j] = Mathf.Lerp(start, end, k / (float)count);
            //        }
            //        i = endIndex;
            //    }
            //
            //}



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


        public void GenerateNavigationMap(Texture2D mapSrc, Vector2 offset, Vector2 size) {
            Debug.Log("GenerateNavigationMap ");
            Transform buildRoot = new GameObject("NavmeshBuildRoot").transform;
            var floorCollider = buildRoot.gameObject.AddComponent<BoxCollider>();
            floorCollider.size = new Vector3(size.x + 2,1, size.y +2);
            floorCollider.center = new Vector3((size.x + 2) / 2, -0.5f, (size.y +2) / 2) ;
            
            var obstacle = new GameObject("Static Obstacle");
            Vector2 texelSize = size / new Vector2(mapSrc.width, mapSrc.height);
            var obstacleCollider = obstacle.AddComponent<BoxCollider>();
            obstacleCollider.transform.localScale = new Vector3(Mathf.Max(0.15f, texelSize.x), 1, Mathf.Max(0.15f, texelSize.y));
            bool[] obstaclePixels = mapSrc.GetPixels32().Select(val => val.r > 128 || (val.b & (uint)MapAreaType.Forbidden) > 0).ToArray();
            int pixelIndex = 0;
            for (int y = 0; y < mapSrc.height; y++) {
                for (int x = 0; x < mapSrc.width; x++, pixelIndex++) {
                    if (obstaclePixels[pixelIndex]) {
                        Instantiate(obstacle, new Vector3((x + 0.5f) * texelSize.x, 0, (y + 0.5f) * texelSize.y), Quaternion.identity, buildRoot);
                    }
                }
            }
           
            buildRoot.position = new Vector3(offset.x, 0, offset.y);
            GenerateNavigationMap(buildRoot);
            if (Application.isPlaying) {
                Destroy(buildRoot.gameObject);
                Destroy(obstacle);
            } else {
                DestroyImmediate(buildRoot.gameObject);
                DestroyImmediate(obstacle);
            }
           



            rasterSize = new Vector2Int(Mathf.CeilToInt(size.x / rasterResolution), Mathf.CeilToInt(size.y / rasterResolution));
            rasterTranslation = offset;// new Vector2(baseMesh.bounds.center.x - baseMesh.bounds.extents.x, baseMesh.bounds.center.z - baseMesh.bounds.extents.z);
            rasterMap = ScaleTexture(mapSrc, rasterSize.x, rasterSize.y);//

        }


        private Texture2D ScaleTexture(Texture2D source, int targetWidth, int targetHeight) {
            UnityEngine.Profiling.Profiler.BeginSample("asdf");
            Texture2D downsampled = new Texture2D(targetWidth, targetHeight, source.format, true);
            
            //int mip =  Mathf.CeilToInt(Mathf.Log(source.width / (float)targetWidth, 2));
            //Debug.Log(mip);
            //
            //Vector2Int s = new Vector2Int(source.width, source.height);
            //for (int m = 0; m < mip; m++) {
            //    s = s / 2;
            //}
            //
            //var t = new Texture2D(s.x, s.y);
            //t.SetPixels(source.GetPixels(mip));
            //t.Apply();
            //
            //
            //Color[] rpixels = result.GetPixels(0);
            //float incX = (1.0f / (float)targetWidth);
            //float incY = (1.0f / (float)targetHeight);
            //int i = 0;
            //for (int y = 0; y < targetHeight; y++) {
            //    for (int x = 0; x < targetWidth; x++, i++) {
            //        rpixels[i] = t.GetPixelBilinear(incX * x, incY * y, 0);
            //        rpixels[i] = rpixels[i].r < 1 ? Color.black : Color.white;
            //    }
            //}
            //result.SetPixels(rpixels, 0);
            //result.Apply();

            //Scale
            Vector2Int sourceSize = new Vector2Int(source.width, source.height);
            Vector2Int targetSize = new Vector2Int(targetWidth, targetHeight);
            Vector2Int texelMultiplier = new Vector2Int(Mathf.CeilToInt(sourceSize.x / (float)targetSize.x), Mathf.CeilToInt(sourceSize.y / (float)targetSize.y));
            for (int x = 0; x < targetWidth; x++) {
                for (int y = 0; y < targetHeight; y++) {
                    Vector2 uvMin = new Vector2(x,y) / targetSize;
                    Vector2Int srcStart = new Vector2Int(Mathf.FloorToInt(uvMin.x * sourceSize.x), Mathf.FloorToInt(uvMin.y * sourceSize.y));

                    bool occupied = false;

                    uint areas = 0;
                    for (int x1 = 0; x1 < texelMultiplier.x; x1++) {
                        for (int y1 = 0; y1 < texelMultiplier.y; y1++) {
                            Color srcValue = source.GetPixel(srcStart.x + x1, srcStart.y + y1);

                            if(srcValue.r > 0) {
                                occupied = true;
                                break;
                            }

                            areas |= (uint)(srcValue.b * 255);
                        }
                    }


                    downsampled.SetPixel(x, y, new Color(occupied ? 1 : 0, 0, areas / 255.0f));
                }
            }

            //expand
            Texture2D result = new Texture2D(targetWidth, targetHeight, source.format, true);
            for (int x = 0; x < targetWidth; x++) {
                for (int y = 0; y < targetHeight; y++) {
                    bool occupied = false;
                    for (int x1 = -1; x1 <= 1; x1++) {
                        for (int y1 = -1; y1 <= 1; y1++) {
                            Color srcValue = downsampled.GetPixel(x + x1, y + y1);

                            if (srcValue.r > 0) {
                                occupied = true;
                                break;
                            }
                        }
                    }
                    var src = downsampled.GetPixel(x, y);
                    result.SetPixel(x, y, new Color(occupied ? 1 : 0, src.g, src.b));



                }
            }
            result.Apply();
            UnityEngine.Profiling.Profiler.EndSample();

            return result;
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

                if(i == 0) {
                    baseMesh = mesh;
                }
            }





           // Camera.SetupCurrent(null);
           //
           // RenderTexture prevRT = RenderTexture.active;
           // rasterSize = new Vector2Int(Mathf.CeilToInt((baseMesh.bounds.extents.x * 2) / rasterResolution), Mathf.CeilToInt((baseMesh.bounds.extents.z * 2) / rasterResolution));
           // rasterTranslation = new Vector2(baseMesh.bounds.center.x - baseMesh.bounds.extents.x, baseMesh.bounds.center.z - baseMesh.bounds.extents.z);
           // RenderTexture rt = new RenderTexture(rasterSize.x, rasterSize.y, 0);
           // rt.enableRandomWrite = true;
           // rt.Create();
           // RenderTexture.active = rt;
           // whiteMaterial.SetPass(0);
           // GL.PushMatrix();
           // Matrix4x4 projectionMatrix = Matrix4x4.Ortho(0, rasterSize.x * rasterResolution, 0, rasterSize.y * rasterResolution, -100, 100);
           // GL.LoadProjectionMatrix(projectionMatrix);
           // GL.Clear(true, true, Color.black);
           // Graphics.DrawMeshNow(baseMesh, Matrix4x4.TRS(baseMesh.bounds.center- baseMesh.bounds.extents, Quaternion.Euler(90, 0, 0), Vector3.one).inverse);//
           // GL.PopMatrix();
           // GetComponent<MeshFilter>().sharedMesh = baseMesh;
           // //TODO just use the Original map
           // RenderTexture rt2 = new RenderTexture(rasterSize.x, rasterSize.y,0);
           // rt2.enableRandomWrite = true;
           // rt2.Create();
           // expandRasterBorder.SetTexture(0, "_Src", rt);
           // expandRasterBorder.SetTexture(0, "_Target", rt2);
           // expandRasterBorder.Dispatch(0, Mathf.CeilToInt(rasterSize.x / 8.0f), Mathf.CeilToInt(rasterSize.y / 8.0f), 1);
           // expandRasterBorder.SetTexture(0, "_Src", rt2);
           // expandRasterBorder.SetTexture(0, "_Target", rt);
           // expandRasterBorder.Dispatch(0, Mathf.CeilToInt(rasterSize.x / 8.0f), Mathf.CeilToInt(rasterSize.y / 8.0f), 1);
           // rt2.Release();
           //
           //
           // RenderTexture.active = rt;
           // Texture2D readbackTex = new Texture2D(rasterSize.x, rasterSize.y);
           // readbackTex.ReadPixels(new Rect(0, 0, rasterSize.x, rasterSize.y), 0, 0);
           // readbackTex.Apply();
           // rt.Release();
           // RenderTexture.active = prevRT;
           // rasterMap = readbackTex;

            SetAgent(NavigationAgent.main);
        }

        public bool SamplePosition(Vector2 position) {
            //NavMesh.SamplePosition(new Vector3(position.x, 0, position.y), out NavMeshHit hit, 5, NavMesh.AllAreas);
            //return hit.distance  > agentRadius;
            position -= rasterTranslation;
            if(rasterMap == null) { return false; };
            return rasterMap.GetPixel(Mathf.RoundToInt(position.x / rasterResolution +0.5f), Mathf.RoundToInt(position.y / rasterResolution +0.5f)).r > 0;// NavMesh.SamplePosition(new Vector3(position.x, 0, position.y), out var hit, NavMesh.AllAreas,);
        }

        public bool SampleCriticalZone(Vector2 position) {
            //NavMesh.SamplePosition(new Vector3(position.x, 0, position.y), out NavMeshHit hit, 5, NavMesh.AllAreas);
            //return hit.distance  > agentRadius;
            position -= rasterTranslation;
            if (rasterMap == null) { return false; };

            Color pixel = rasterMap.GetPixel(Mathf.RoundToInt(position.x / rasterResolution + 0.5f), Mathf.RoundToInt(position.y / rasterResolution + 0.5f));
            uint areas = (uint)(pixel.b * 255);
            uint matches = (areas & (uint)MapAreaType.Critical);
            return matches > 0;// NavMesh.SamplePosition(new Vector3(position.x, 0, position.y), out var hit, NavMesh.AllAreas,);

        }

        public void SetAgent(NavigationAgent agent) {
            agentRadius = agent.state.radius;


            if(areaMeshes.Count == 0) {
                return;
            }
           

            //Register Border Areas
            int startArea = Mathf.Min(mapBorderCount -1, Mathf.FloorToInt(agentRadius / borderStepSize));
            int areaCount = Mathf.Min(mapBorderCount, borderSteps - startArea);
            navMeshAgentRadius = agentRadius - (startArea * borderStepSize);


            for (int i = 0; i < staticObstacles.Count; i++) {
                staticObstacles[i].UpdateSize(agentRadius - navMeshAgentRadius);
            }
            // NavMesh.SetAreaCost(0, borderStepCostIncrease);
            for (int i = 0; i < areaCount; i++) {
                NavMesh.SetAreaCost(i + startArea + 3, (areaCount- i) * borderStepCostIncrease);
            }
            areaSources.Clear();

            for (int i = 0; i < areaCount; i++) {
                areaSources.Add(new NavMeshBuildSource() { area = 3 + startArea + i, shape = NavMeshBuildSourceShape.Mesh, sourceObject = areaMeshes[startArea + i], size = areaMeshes[startArea + i].bounds.size, transform = Matrix4x4.identity });
            }
          //  areaSources.Add(new NavMeshBuildSource() { area = 0, shape = NavMeshBuildSourceShape.Mesh, sourceObject = areaMeshes[startArea + areaCount -1], size = areaMeshes[startArea + areaCount - 1].bounds.size, transform = Matrix4x4.Translate(Vector3.up * 0.1f) });



            NavMeshBuildSettings settings = new NavMeshBuildSettings() { agentRadius = navMeshAgentRadius, agentClimb = 0.1f, agentHeight = 2, agentSlope = 0 };

            //Bake Navigation Mesh
            NavMeshData areaData = NavMeshBuilder.BuildNavMeshData(settings, areaSources, new Bounds(Vector3.zero, Vector3.one * 1000), Vector3.zero, Quaternion.identity);
            NavMesh.RemoveAllNavMeshData();
            NavMesh.AddNavMeshData(areaData);
        }

        public bool enableObstacles;
        public NavigationPath GetPath(NavigationAgent agent, Vector2 to, Vector2 direction, bool allowReplaning = true) {
            if(agentRadius != agent.state.radius) {
                SetAgent(agent);
            }
            //for (int i = 0; i < staticObstacles.Count; i++) {
            //    if (staticObstacles[i].obstacle != null) {
            //        staticObstacles[i].obstacle.enabled = allowReplaning;
            //    }
            //}

            NavMeshPath path = new NavMeshPath();
            Debug.Log("GOTO 0: " + to);


            NavMesh.CalculatePath(agent.transform.position, new Vector3(to.x, 0, to.y), NavMesh.AllAreas, path);

            Debug.Log("GOTO 1: " + path.status);
            if (path.status != NavMeshPathStatus.PathComplete) {

                var invalidPath = new NavigationPath(to, agent, null, direction, allowReplaning);
                Debug.Log("GOTO 2: " + JsonUtility.ToJson(invalidPath));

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
                        edgeHitNormal = (tangent * Vector3.Dot(tangent, edgeHitNormal));// Vector3.Reflect(edgeHit.normal, dir);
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




            //List<float> edgeDistances = new List<float>();
            //for (int j = 0; j < corners.Count; j++) {
            //    var p0 = corners[j];
            //    NavMesh.FindClosestEdge(new Vector3(p0.x, 0, p0.y), out NavMeshHit edgeHit, NavMesh.AllAreas);
            //    NavigationDebug.DrawCircle(new Vector2(edgeHit.position.x, edgeHit.position.z), 1, Color.magenta);
            //    edgeDistances.Add(edgeHit.distance);
            //}



            return new NavigationPath(to, agent, corners, direction, allowReplaning); //edgeDistances

        }



    }
}