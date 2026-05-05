using System.Linq;
using TruOS.Shared;
using UnityEngine;
[EnvironmentObjectCreateMenuAttr("Advanced/GenericPayload")]
public class Payload : EnvironmentObject
{
    [Configurable]
    public RobotBounds size = RobotBounds.FromSizeOffset(new Vector3(0.1f,0.1f,0.1f), new Vector3(0,0.05f,0));
    [Configurable] 
    public float weight = 1;
    [Configurable] 
    public string ISBN;
    [Configurable] 
    public string description;
    [Configurable]
    public int priority;
    [Configurable]
    public Mesh form;
    [Configurable]
    public bool scaled = true;
    [Configurable]
    public string destination;
    Mesh mesh;

    RobotBounds _size;
    public override void Initialize() {
        base.Initialize();
        mesh = new Mesh();
        
        if (form != null) { 
            mesh.vertices = form.vertices.Select(val => Vector3.Scale(val, size.size) + size.center).ToArray();
            mesh.triangles = form.triangles;
            mesh.normals = form.normals;
            mesh.colors = form.colors;
        }
        _size.max = new Vector3(float.NaN, 0, 0);
    }
    protected override void Update() {
        base.Update();
        if (scaled) {
            if(size != _size) {
                _size = size;
                var model = GetComponent<RobotModel>();
                if (model != null) {
                    mesh.vertices = form.vertices.Select(val => Vector3.Scale(val, size.size) + size.center).ToArray();
                    model.SetMesh(mesh);
                }
            }
            
        }
       
    }
}
