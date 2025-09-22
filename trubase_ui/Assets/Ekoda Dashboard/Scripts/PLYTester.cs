using UnityEngine;

[ExecuteAlways]
public class PLYTester : MonoBehaviour
{
    public string plyFilePath;

    private MeshFilter mf;
    private MeshRenderer mr;

    void Start()
    {
        Mesh mesh = PLYImporter.ImportPLY(plyFilePath);

        if(!gameObject.TryGetComponent<MeshFilter>(out mf))
            mf = gameObject.AddComponent<MeshFilter>();

        if(!gameObject.TryGetComponent<MeshRenderer>(out mr))
            mr = gameObject.AddComponent<MeshRenderer>();

        mf.mesh = mesh;
        mr.material = new Material(Shader.Find("Unlit/VertexColorShader"));
    }

    private void OnApplicationQuit()
    {
        Destroy(mr);
        Destroy(mf);
    }
}
