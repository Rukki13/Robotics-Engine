using System;
using UnityEngine;
[Serializable]
public struct Transformation
{
    public Vector3 translation;
    public Vector3 rotation;

    public static readonly Transformation Nan = new Transformation() { translation = new Vector3(float.NaN, float.NaN, float.NaN), rotation = new Vector3(float.NaN, float.NaN, float.NaN) };
    public static readonly Transformation Zero = new Transformation() { translation = new Vector3(), rotation = new Vector3() };
    
    public bool IsNan()
    {
        return translation.IsNan() || rotation.IsNan();
    }

    public bool IsZero()
    {
        return translation == Vector3.zero || rotation == Vector3.zero;
    }
    public Transformation(Vector3 position, Vector3 rotation)
    {
        this.translation = position;
        this.rotation = rotation;
    }

    public static explicit operator Matrix4x4(Transformation t)
    {
        return Matrix4x4.TRS(t.translation, Quaternion.Euler(t.rotation), Vector3.one);
    }

    public static explicit operator Transformation(Matrix4x4 t)
    {
        return new Transformation(t.GetPosition(), t.rotation.eulerAngles);
    }

    public override string ToString()
    {
        return $"Linear: {translation:F5} -- Rotation: {rotation:F5}";
    }
}
