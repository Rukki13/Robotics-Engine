using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

[ExecuteInEditMode]
public class ModelMeshImporter : MonoBehaviour
{

    public GameObject model;
    public Mesh resultMesh;
    public bool asdf;
    public bool import;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {
        if (asdf)
        {
            asdf = false;
            AssetDatabase.CreateAsset(Instantiate(model.GetComponent<MeshFilter>().mesh), "Assets/Test2.mesh");
        }
        if (import)
        {
            import = false;

            resultMesh = new Mesh();
            var inputMesh = model.GetComponent<MeshFilter>().mesh;
            Color[] submeshColors = model.GetComponent<MeshRenderer>().materials.Select(val => val.color).ToArray();
            var inputMeshVerts = inputMesh.vertices;
            List<Vector3> verts = inputMesh.vertices.Select(val => model.transform.TransformPoint(val)).ToList();
            List<Color> cols = verts.Select(val => Color.white).ToList();
            List<int> tris = inputMesh.triangles.ToList();

            for (int i = 0; i < inputMesh.subMeshCount; i++)
            {
                if (i < submeshColors.Length)
                {
                    var color = submeshColors[i];
                    var submesh = inputMesh.GetSubMesh(i);
                    var subIndices = inputMesh.GetIndices(i);

                    for (int j = 0; j < subIndices.Length; j++)
                    {
                        cols[subIndices[j]] = color;
                    }
                }
            }
            resultMesh.vertices = verts.ToArray();
            resultMesh.colors = cols.ToArray();
            resultMesh.triangles = tris.ToArray();




            GetComponent<MeshFilter>().mesh = resultMesh;

        }
    }

    private float quality = 0.5f;
}


public class ModifyReadWrite : MonoBehaviour
{
#if UNITY_EDITOR
    [MenuItem("Assets/Modify Read/Write To False")]
    static void ModifySelectedAssetsToFalse()
    {
        // Get all currently selected objects in the Unity Editor
        Object[] selectedObjects = Selection.objects;

        foreach (Object selectedObject in selectedObjects)
        {
            if (selectedObject != null)
            {
                // Get the path of the selected asset
                string assetPath = AssetDatabase.GetAssetPath(selectedObject);

                // Read the content of the asset as text
                string[] lines = File.ReadAllLines(assetPath);

                bool modified = false;

                // Modify the content as needed
                for (int i = 0; i < lines.Length; i++)
                {
                    if (lines[i].Contains("m_IsReadable: 1"))
                    {
                        // Modify the value here (change 1 to 0)
                        lines[i] = lines[i].Replace("m_IsReadable: 1", "m_IsReadable: 0");
                        modified = true;
                    }
                    else if (lines[i].Contains("m_IsReadable: 0"))
                    {
                        // If already "m_IsReadable: 0", skip this line
                        continue;
                    }
                }

                if (modified)
                {
                    // Write the modified content back to the asset
                    File.WriteAllLines(assetPath, lines);

                    // Refresh the asset database to reflect the changes in the Unity Editor
                    AssetDatabase.Refresh();
                }
            }
        }
    }

    [MenuItem("Assets/Modify Read/Write To True")]
    static void ModifySelectedAssetsToTrue()
    {
        // Get all currently selected objects in the Unity Editor
        Object[] selectedObjects = Selection.objects;

        foreach (Object selectedObject in selectedObjects)
        {
            if (selectedObject != null)
            {
                // Get the path of the selected asset
                string assetPath = AssetDatabase.GetAssetPath(selectedObject);

                // Read the content of the asset as text
                string[] lines = File.ReadAllLines(assetPath);

                bool modified = false;

                // Modify the content as needed
                for (int i = 0; i < lines.Length; i++)
                {
                    if (lines[i].Contains("m_IsReadable: 0"))
                    {
                        // Modify the value here (change 0 to 1)
                        lines[i] = lines[i].Replace("m_IsReadable: 0", "m_IsReadable: 1");
                        modified = true;
                    }
                    else if (lines[i].Contains("m_IsReadable: 1"))
                    {
                        // If already "m_IsReadable: 1", skip this line
                        continue;
                    }
                }

                if (modified)
                {
                    // Write the modified content back to the asset
                    File.WriteAllLines(assetPath, lines);

                    // Refresh the asset database to reflect the changes in the Unity Editor
                    AssetDatabase.Refresh();
                }
            }
        }
    }
#endif
}