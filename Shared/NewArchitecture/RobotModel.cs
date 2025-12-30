using UnityEngine;

[ExecuteInEditMode]
public class RobotModel : RobotBehaviour
{
    [Configurable]
    public Mesh mesh;

    [Configurable]
    public bool selectable;

    [Configurable]
    public RobotBehaviour componentPointer;

    [Configurable]
    public RobotEvent onSelectEvent;

    [Configurable]
    public RobotEvent onDeSlectEvent;

    public override void Initialize()
    {
        base.Initialize();
        if (mesh == null)
        {
            return;
        }
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        MeshFilter meshFilter = GetComponent<MeshFilter>();
        if (meshFilter == null)
        {
            meshFilter = gameObject.AddComponent<MeshFilter>();
        }
        meshFilter.mesh = mesh;

        MeshRenderer meshRenderer = GetComponent<MeshRenderer>();
        if (meshRenderer == null)
        {
            meshRenderer = gameObject.AddComponent<MeshRenderer>();
        }
        meshRenderer.material = EnvironmentPrefabs.main.defaultMaterial;

        MeshCollider meshCollider = GetComponent<MeshCollider>();
        if (meshCollider == null)
        {
            meshCollider = gameObject.AddComponent<MeshCollider>();
        }
        meshCollider.sharedMesh = mesh;
    }

    public void SetMesh(Mesh mesh) {
        this.mesh = mesh;
        if (mesh != null) {
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
        }
        
        MeshFilter meshFilter = GetComponent<MeshFilter>();
        if (meshFilter == null) {
            meshFilter = gameObject.AddComponent<MeshFilter>();
        }
        meshFilter.mesh = mesh;

        MeshRenderer meshRenderer = GetComponent<MeshRenderer>();
        if (meshRenderer == null) {
            meshRenderer = gameObject.AddComponent<MeshRenderer>();
        }

        MeshCollider meshCollider = GetComponent<MeshCollider>();
        if (meshCollider == null) {
            meshCollider = gameObject.AddComponent<MeshCollider>();
        }
        meshCollider.sharedMesh = mesh;
    }

    public void OnSelect()
    {

    }

    public void OnDeselect()
    {

    }
}
