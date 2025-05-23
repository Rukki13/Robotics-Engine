using NUnit.Framework.Internal;
using System;
using System.Linq;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.Rendering;

[Serializable]
public struct RobotBounds  {
    public Vector3 min;
    public Vector3 max;

    public Vector3 center { get { return (min + max) / 2; } }
    public Vector3 size { get { return (max - min); } }


    public float width { get { return max.x - min.x; } }


   


    public static RobotBounds FromSize(Vector3 size) {
        return new RobotBounds() { min = -size * 0.5f, max = size * 0.5f };
    }

    public static RobotBounds FromSizeOffset(Vector3 size, Vector3 offset) {
        return new RobotBounds() { min = -size * 0.5f + offset, max = size * 0.5f + offset };
    }

    public static bool operator ==(RobotBounds a, RobotBounds b) {
        return a.min == b.min && a.max == b.max;
    }

    public static bool operator !=(RobotBounds a, RobotBounds b) {
        return !(a == b);
    }

    public override bool Equals(object obj) {
        if (!(obj is RobotBounds)) return false;
        RobotBounds other = (RobotBounds)obj;
        return this == other;
    }
    public void Encapsulate(Vector3 point) {
        min = Vector3.Min(min, point);
        max = Vector3.Max(max, point);
    }

    public bool Contains(Vector3 point) {
        return point.x >= min.x && point.x <= max.x &&
               point.y >= min.y && point.y <= max.y &&
               point.z >= min.z && point.z <= max.z;
    }
    public bool Contains2D(Vector2 point) {
        return point.x >= min.x && point.x <= max.x &&
               point.y >= min.z && point.y <= max.z;
    }
}






public class RobotBoundsController : RobotController, IBoundsSupplier {

    [Realtime(Realtime.RealtimeLevel.Always)]
    public RobotBounds bounds;
    [Configurable(Configurable.PermissionLevel.Admin)]
    [Persistent]
    public RobotBounds selfBounds;

    [ExportFunction("SetMinimal")]
    public void CalculateMinimal() {


    }

    [ExportFunction("SetBounds")]
    public void SetBounds(RobotBounds newBounds) {
        selfBounds = newBounds;
        CalculateMinimal();
    }


    public MeshFilter meshFilter;
    public MeshRenderer meshRenderer;
    public override void Initialize() {
        base.Initialize();
        
        var mesh = CreateWireframeCube(bounds.min, bounds.max, new Color(1,1,0,0.5f));
        if (meshRenderer == null) {
            meshRenderer = gameObject.AddComponent<MeshRenderer>();
            meshRenderer.material = EnvironmentPrefabs.main.transparentMaterial;
        }

        if (meshFilter == null) {
            meshFilter = gameObject.AddComponent<MeshFilter>();
        }
        meshFilter.mesh = mesh;
        diplayedBouds = bounds;
    }


    RobotBounds diplayedBouds;

    RobotBounds IBoundsSupplier.bounds { get { return selfBounds; } }

    protected override void Update() {
        base.Update();
        
        if(diplayedBouds != bounds) {
            diplayedBouds = bounds;
            meshFilter.mesh.vertices = GetCubeVerts(bounds.min, bounds.max);
        }
        if (ownership == Ownership.Local) {
            var boundsSuppliers = GetComponentsInChildren<IBoundsSupplier>();
            RobotBounds temp = selfBounds;
            for (int i = 0; i < boundsSuppliers.Length; i++) {
                var current = boundsSuppliers[i];
                var verts = GetCubeVerts(current.bounds.min, current.bounds.max);
                var component = boundsSuppliers[i] as RobotComponent;
                Vector3 relPos = Vector3.zero;
                Quaternion relRot = Quaternion.identity;
                if (component != this) {
                    GetRelativeTransformation(component.robotTransform, out relPos, out relRot);
                }
                for (int j = 0; j < verts.Length; j++) {

                    temp.Encapsulate(relPos + relRot * verts[j]);
                }
            }
            bounds = temp;
        }
    }

    public void GetRelativeTransformation(RobotTransform current, out Vector3 globalPos, out Quaternion globalRot) {
        if (current.parent.GetComponent<RobotBoundsController>() == this) {
            globalPos = current.localPosition;
            globalRot = current.localRotation;
        } else {
            GetRelativeTransformation(current.parent, out var parentPos, out var parentRot);
            globalPos = parentPos + parentRot * current.localPosition;
            globalRot = parentRot * current.localRotation;
        }
    }


    public static Vector3[] GetCubeVerts(Vector3 min, Vector3 max) {
        return new Vector3[8]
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
    }

    public static Mesh CreateWireframeCube(Vector3 min, Vector3 max, Color color) {
        // Define the 8 vertices of the cube based on min and max
        Vector3[] vertices = GetCubeVerts(min, max);

        // Define the 12 edges of the cube (2 vertices per edge)
        int[] edges = new int[24]
        {
            0, 1, 1, 2, 2, 3, 3, 0, // Bottom face
            4, 5, 5, 6, 6, 7, 7, 4, // Top face
            0, 4, 1, 5, 2, 6, 3, 7  // Side edges
        };

        Mesh mesh = new Mesh();
        mesh.MarkDynamic();
        mesh.vertices = vertices;
        mesh.colors = vertices.Select(val => color).ToArray();
        mesh.SetIndices(edges, MeshTopology.Lines, 0);

        return mesh;
    }

}

