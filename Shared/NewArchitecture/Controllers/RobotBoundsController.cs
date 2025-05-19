using NUnit.Framework.Internal;
using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

[Serializable]
public struct RobotBounds  {
    public Vector3 min;
    public Vector3 max;

    public Vector3 center { get { return (min + max) / 2; } }
    public Vector3 size { get { return (max - min); } }


    public float width { get { return max.x - min.x; } }
    
}






public class RobotBoundsController : RobotController {

    [Configurable(Configurable.PermissionLevel.Admin)]
    [Persistent]
    public RobotBounds bounds;


    [ExportFunction("CalculateMinimal")]
    public void CalculateMinimal() {
        throw new NotImplementedException();
        SetDirty();
    }

    [ExportFunction("SetBounds")]
    public void SetBounds(RobotBounds newBounds) {
        bounds = newBounds;
        SetDirty();
    }


    public MeshFilter meshFilter;
    public MeshRenderer meshRenderer;
    public override void Initialize() {
        base.Initialize();
        var mesh = CreateCubeMesh (bounds.min, bounds.max, new Color(1,1,0,0.05f));
        if (meshRenderer == null) {
            meshRenderer = gameObject.AddComponent<MeshRenderer>();
            meshRenderer.material = EnvironmentPrefabs.main.transparentMaterial;
        }

        if (meshFilter == null) {
            meshFilter = gameObject.AddComponent<MeshFilter>();
        }
        meshFilter.mesh = mesh;
    }




    public static Mesh CreateCubeMesh(Vector3 min, Vector3 max, Color color) {
        Mesh mesh = new Mesh();


        Vector3[] vertices = new Vector3[8]
        {
            new Vector3(min.x, min.y, min.z), // 0
            new Vector3(max.x, min.y, min.z), // 1
            new Vector3(max.x, max.y, min.z), // 2
            new Vector3(min.x, max.y, min.z), // 3
            new Vector3(min.x, min.y, max.z), // 4
            new Vector3(max.x, min.y, max.z), // 5
            new Vector3(max.x, max.y, max.z), // 6
            new Vector3(min.x, max.y, max.z)  // 7
        };

        int[] triangles = new int[]
        {
            // Bottom
            0, 2, 1,
            0, 3, 2,

            // Top
            4, 5, 6,
            4, 6, 7,

            // Front
            0, 1, 5,
            0, 5, 4,

            // Back
            3, 6, 2,
            3, 7, 6,

            // Left
            0, 4, 7,
            0, 7, 3,

            // Right
            1, 2, 6,
            1, 6, 5
        };

        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.colors = vertices.Select(val => color).ToArray();
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        return mesh;
    }

}

