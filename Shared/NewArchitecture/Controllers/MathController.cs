using UnityEngine;

public class MathController : RobotController
{
    [ExportFunction("Multiply")]
    public Transformation Multiply(Transformation a, Transformation b) {
        return (Transformation)((Matrix4x4)a * (Matrix4x4)b);
    }
    [ExportFunction("Inverse")]
    public Transformation Inverse(Transformation a) {
        return (Transformation)((Matrix4x4)a).inverse;
    }
    [ExportFunction("LocalToWorld")]
    public Transformation TransformLocalToWorld(RobotTransform a, Transformation b) {
        return (Transformation)(a.localToWorldMatrix * (Matrix4x4)b);
    }
    [ExportFunction("WorldToLocal")]
    public Transformation TransformWorldToLocal(RobotTransform a, Transformation b) {
        return (Transformation)(a.worldToLocalMatrix * (Matrix4x4)b);

    }
}
