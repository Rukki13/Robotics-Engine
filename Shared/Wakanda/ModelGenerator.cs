#if UNITY_EDITOR 
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
[ExecuteInEditMode]
public class ModelGenerator : MonoBehaviour
{
    public Transform root;
    public bool generate;
    public bool save;
    public string savePath;
    public Mesh resultMesh;

    public RobotModel target;
    public float normalScale = 0;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        var meshes = root.GetComponentsInChildren<MeshFilter>().ToList();
        meshes.Remove(GetComponent<MeshFilter>());

        for (int i = 0; i < meshes.Count; i++) {
            if (meshes[i].GetComponent<ModelMeshColor>() == null) {
                meshes[i].gameObject.AddComponent<ModelMeshColor>();
            }
        }
        if (generate) {
            generate = false;
            resultMesh = new Mesh();

            List<Vector3> verts = new List<Vector3>();
            List<Color> cols = new List<Color>();
            List<int> tris = new List<int>();

            for (int i = 0; i < meshes.Count; i++) {
                var mesh = meshes[i].mesh;
                mesh.RecalculateNormals();
                var meshNormals = mesh.normals;
                var trans = meshes[i].transform;
                Color col = meshes[i].GetComponent<ModelMeshColor>().col;
                var meshVerts = mesh.vertices;
                if(normalScale != 0) {
                    for (int j = 0; j < meshVerts.Length; j++) {
                        meshVerts[j] = meshVerts[j] + meshNormals[j] * normalScale;
                    }
                }
                
                tris.AddRange(mesh.triangles.Select(val => val + verts.Count));
                verts.AddRange(meshVerts.Select(val => root.InverseTransformPoint(trans.TransformPoint(val))));
                cols.AddRange(mesh.vertices.Select(val => col));
            }

            resultMesh.vertices = verts.ToArray();
            resultMesh.colors = cols.ToArray();
            resultMesh.triangles = tris.ToArray();
            resultMesh.RecalculateNormals();
            GetComponent<MeshFilter>().mesh = resultMesh;
            if (target != null) {
                target.mesh = resultMesh;
            }
        }

        if (save) {
            save = false;
            AssetDatabase.CreateAsset(resultMesh, savePath + "/" + root.name + ".asset");
        }

    }
}
#endif