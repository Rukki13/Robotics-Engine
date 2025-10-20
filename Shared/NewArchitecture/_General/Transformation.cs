using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
[Serializable]
public struct Transformation 
{


    public Vector3 translation;
    public Vector3 rotation;


    public  bool IsNan () {
        return translation.IsNan() || rotation.IsNan();
    }
    public static readonly Transformation Nan = new Transformation() { translation = new Vector3(float.NaN, float.NaN, float.NaN), rotation = new Vector3(float.NaN, float.NaN, float.NaN) };

    public Transformation(Vector3 position, Vector3 rotation) {
        this.translation = position;
        this.rotation = rotation;
    }


    public static explicit operator Matrix4x4(Transformation t) {
        return Matrix4x4.TRS(t.translation, Quaternion.Euler(t.rotation), Vector3.one);
    }
    public static explicit operator Transformation(Matrix4x4 t) {
        return new Transformation(t.GetPosition(), t.rotation.eulerAngles);
    }

}
