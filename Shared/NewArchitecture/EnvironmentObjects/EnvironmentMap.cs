using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;


public class EnvironmentMap : EnvironmentObject3D
{
    public List<EnvironmentObject> environmentObjects = new List<EnvironmentObject>();

    public Transform mapQuad;
    
    [Configurable]
    public string base64Map;
    [Configurable]
    public Vector2 mapOrigin;
    [Configurable]
    public Vector2 size;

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
        meshRenderer.material.mainTexture = GetMapTexture();
        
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

    }

    public Texture2D GetMapTexture(bool mipMaps = true) {
        var mapTex = new Texture2D(1, 1, TextureFormat.RGBA32, mipMaps, true);
        mapTex.filterMode = FilterMode.Point;
        mapTex.LoadImage(System.Convert.FromBase64String(base64Map));
        return mapTex;
    }


    public static EnvironmentMap CreateDefault() {
        var map = new GameObject().AddComponent<EnvironmentMap>();
        map.ownerId = OwnerShipManager.OwnershipId;
        map.name = "Default Map";
        map.mapOrigin = new Vector2(5,5);
        map.position = new Vector3();
        map.rotation = new Vector3();
        map.size = new Vector2(10, 10);
        Texture2D tex = new Texture2D(200, 200);
        tex.SetPixels(new Color[200 * 200].Select(val => Color.black).ToArray());
        tex.Apply();
        map.SetMapTexture(tex);
        GameObject.Destroy(tex);
        return map;
    }

    public void SetMapTexture(Texture2D mapTex) {
        base64Map = System.Convert.ToBase64String(mapTex.EncodeToPNG());
    }
   


   
}
