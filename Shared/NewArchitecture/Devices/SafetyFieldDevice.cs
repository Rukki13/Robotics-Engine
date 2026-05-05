using System.Linq;
using TruOS.Shared;
using UnityEngine;

public class SafetyFieldDevice : RobotDevice
{

    public ISafetyFieldDriver safetyFieldDriver { get { return driver as ISafetyFieldDriver; } }

    [Configurable]
    public RobotBounds bounds;

    [Realtime(Realtime.RealtimeLevel.Always)]
    [RealtimeControll("Enabled", ValueDisplayType.Slider, delayCutoff = 0.3f)]
    [Persistent]
    public bool active;



    [Realtime(Realtime.RealtimeLevel.Always)]
    public bool triggered;


    



    [ExportFunction("Enable")]
    public void Enable() {
        active = true;
        safetyFieldDriver.Enable();
    }


    [ExportFunction("Disable")]
    public void Disable(){
        active = false;
        safetyFieldDriver.Disable();
    }




    public MeshFilter meshFilter;
    public MeshRenderer meshRenderer;
    public override void Initialize() {
        base.Initialize();
        operationState = OperationState.Ready;
        var mesh = CreateCubeMesh(bounds.min, bounds.max, new Color(1, 0, 0, 0.05f));
        if (meshRenderer == null) {
            meshRenderer = gameObject.AddComponent<MeshRenderer>();
            meshRenderer.material = EnvironmentPrefabs.main.transparentMaterial;
        }

        if (meshFilter == null) {
            meshFilter = gameObject.AddComponent<MeshFilter>();
        }
        meshFilter.mesh = mesh;
    }


    protected override void Update() {
        base.Update();
        if (operationState == OperationState.Ready) {
            meshRenderer.enabled = active;
        }
        if (active) {
            safetyFieldDriver.Enable();
        } else {
            safetyFieldDriver.Disable();
        }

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


public interface ISafetyFieldDriver {

    public void Enable();
    public void Disable();


}