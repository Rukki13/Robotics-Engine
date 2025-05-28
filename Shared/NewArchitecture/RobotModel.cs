using System;
using UnityEngine;
[ExecuteInEditMode]
public class RobotModel : RobotBehaviour {
    [Configurable]
    public Mesh mesh;
    [Configurable]
    public bool selectable;
    [Configurable]
    public RobotBehaviour componentPointer;

    public override void Initialize() {
        base.Initialize();
        if(mesh == null) {
            return;
        }
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        var meshFilter = GetComponent<MeshFilter>();
        if (meshFilter == null) {
            meshFilter = gameObject.AddComponent<MeshFilter>();
        }
        meshFilter.mesh = mesh;

        var meshRenderer = GetComponent<MeshRenderer>();
        if (meshRenderer == null) {
            meshRenderer = gameObject.AddComponent<MeshRenderer>();
        }
        meshRenderer.material = EnvironmentPrefabs.main.defaultMaterial;


        var meshCollider = GetComponent<MeshCollider>();
        if (meshCollider == null) {
            meshCollider = gameObject.AddComponent<MeshCollider>();
        }
        meshCollider.sharedMesh = mesh;
    }

    [Configurable]
    public RobotEvent onSelectEvent;
    [Configurable]
    public RobotEvent onDeSlectEvent;

    public void OnSelect() {

    }

    public void OnDeselect() {

    }


}
