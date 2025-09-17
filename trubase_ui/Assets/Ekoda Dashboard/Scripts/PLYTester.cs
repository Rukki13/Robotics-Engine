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

        mf = gameObject.AddComponent<MeshFilter>();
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
