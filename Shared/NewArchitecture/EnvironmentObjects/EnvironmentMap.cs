using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;


public class EnvironmentMap : EnvironmentObject3D
{
    public List<EnvironmentObject> environmentObjects = new List<EnvironmentObject>();

    public Transform mapQuad;
    [Configurable]
    public Texture2D mapTexture;
    
    [Configurable]
    public Vector2 mapOrigin;
    [Configurable]
    public Vector2 size;
    [Configurable]
    public long lastRecordingTime;
    //[Configurable]//todo mark persistent instead of Configurable
    public Mesh mapMesh;
    //[Configurable]//todo mark persistent instead of Configurable
    //public string mapImageHash;

    public MeshFilter meshFilter;
    public MeshRenderer meshRenderer;
    public MeshCollider meshCollider;
    public override void Initialize() {
        base.Initialize();
        if(meshRenderer == null) {
            meshRenderer = gameObject.AddComponent<MeshRenderer>();
            meshRenderer.material = EnvironmentPrefabs.main.defaultMaterial;
            meshCollider = gameObject.AddComponent<MeshCollider>();
        }
        meshRenderer.material.mainTexture = mapTexture;
        var mesh = new Mesh();
        mesh.vertices = new Vector3[] { new Vector3(0, 0, 0)- mapOrigin.AsVector3(), new Vector3(size.x, 0, 0) - mapOrigin.AsVector3(), new Vector3(size.x, 0, size.y) - mapOrigin.AsVector3(), new Vector3(0, 0, size.y) - mapOrigin.AsVector3() };
        mesh.triangles = new int[] { 0, 2, 1, 0, 3, 2 };
        mesh.uv = new Vector2[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
        mesh.normals = new Vector3[] { new Vector3(0, 1, 0), new Vector3(0, 1, 0), new Vector3(0, 1, 0), new Vector3(0, 1, 0) };
        if (meshFilter == null) {
            meshFilter = gameObject.AddComponent<MeshFilter>();
        }
        meshFilter.mesh = mesh;
        meshCollider.sharedMesh = mesh;

        if(ownership == Ownership.Local) {
            mapMesh = GenerateMapMesh();

            //Debug.Log("mapHash " + mapTexture.imageContentsHash);
            //string currentMapHash = mapTexture.imageContentsHash.ToString();
            //if (currentMapHash != mapImageHash) {
            //    mapMesh = GenerateMapMesh();
            //    mapImageHash = currentMapHash;
            //    SetDirty();
            //}
        }
    }









    public Mesh GenerateMapMesh() {
        Debug.Log("GenerateNavigationMap ");
        Transform buildRoot = new GameObject("NavmeshBuildRoot").transform;
        var floorCollider = buildRoot.gameObject.AddComponent<BoxCollider>();
        floorCollider.size = new Vector3(size.x + 2, 1, size.y + 2);
        //floorCollider.center = new Vector3((size.x + 2) / 2, -0.5f, (size.y + 2) / 2);
        floorCollider.center = new Vector3(- mapOrigin.x +(size.x ) / 2, -0.5f,- mapOrigin.y +(size.y) / 2);
        
        var obstacle = new GameObject("Static Obstacle");
        Vector2 texelSize = size / new Vector2(mapTexture.width, mapTexture.height);
        var obstacleCollider = obstacle.AddComponent<BoxCollider>();
        obstacleCollider.transform.localScale = new Vector3(Mathf.Max(0.15f, texelSize.x), 1, Mathf.Max(0.15f, texelSize.y));
        bool[] obstaclePixels = mapTexture.GetPixels32().Select(val => val.r > 128 || (val.b & (uint)MapAreaType.Forbidden) > 0).ToArray();
        int pixelIndex = 0;
        for (int y = 0; y < mapTexture.height; y++) {
            for (int x = 0; x < mapTexture.width; x++, pixelIndex++) {
                if (obstaclePixels[pixelIndex]) {
                    Instantiate(obstacle, new Vector3((x + 0.5f) * texelSize.x - mapOrigin.x, 0, (y + 0.5f) * texelSize.y - mapOrigin.y), Quaternion.identity, buildRoot);
                }
            }
        }


        //Setup
        int layermaskAll = ~0;
        Bounds bounds = new Bounds(Vector3.zero, Vector3.one * 1000);
        NavMeshBuildSettings settings = new NavMeshBuildSettings() { agentRadius = 0, agentClimb = 0.2f, agentHeight = 2, agentSlope = 0.2f, minRegionArea = 0.1f };
        List<NavMeshBuildMarkup> markups = new List<NavMeshBuildMarkup>() {
                new NavMeshBuildMarkup() { area = 0, ignoreFromBuild = false}
            };
        List<NavMeshBuildSource> sources = new List<NavMeshBuildSource>();
        
      
        NavMeshBuilder.CollectSources(buildRoot, layermaskAll, NavMeshCollectGeometry.PhysicsColliders, 0, markups, sources);

        //Build Border Areas
        settings.agentRadius = 0;
        var currentSource = sources;
        NavMeshData data = NavMeshBuilder.BuildNavMeshData(settings, currentSource, bounds, Vector3.zero, Quaternion.identity);
        NavMesh.RemoveAllNavMeshData();
        NavMesh.AddNavMeshData(data);
        NavMeshTriangulation triangulation = NavMesh.CalculateTriangulation();

        Mesh mesh = new Mesh();
        mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.vertices = triangulation.vertices.Select(val => val.y < 0.2f ? new Vector3(val.x, 0, val.z) : Vector3.zero).ToArray();
        mesh.triangles = triangulation.indices;
        mesh.RecalculateBounds();



        if (Application.isPlaying) {
            Destroy(buildRoot.gameObject);
            Destroy(obstacle);
        } else {
            DestroyImmediate(buildRoot.gameObject);
            DestroyImmediate(obstacle);
        }


        return mesh;


    }



}
