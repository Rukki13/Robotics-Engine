using TruOS.Shared;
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
            return;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        if (!TryGetComponent<MeshFilter>(out var meshFilter))
        {
            meshFilter = gameObject.AddComponent<MeshFilter>();
        }
        meshFilter.mesh = mesh;

        if (!TryGetComponent<MeshRenderer>(out var meshRenderer))
        {
            meshRenderer = gameObject.AddComponent<MeshRenderer>();
        }
        meshRenderer.material = EnvironmentPrefabs.main.defaultMaterial;

        if (!TryGetComponent<MeshCollider>(out var meshCollider))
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
        
        if (!TryGetComponent<MeshFilter>(out var meshFilter)) {
            meshFilter = gameObject.AddComponent<MeshFilter>();
        }
        meshFilter.mesh = mesh;

        if (!TryGetComponent<MeshRenderer>(out var meshRenderer)) {
            meshRenderer = gameObject.AddComponent<MeshRenderer>();
        }
        meshRenderer.material = EnvironmentPrefabs.main.defaultMaterial;

        if (!TryGetComponent<MeshCollider>(out var meshCollider)) {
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

    #region Editor

    [UnityEngine.ContextMenu("Copy Mesh from MeshFilter")]
    private void CopyMeshFromFilter()
    {
        if(TryGetComponent<MeshFilter>(out var meshFilter))
        {
            mesh = meshFilter.sharedMesh;
        }
    }

    #endregion
}
