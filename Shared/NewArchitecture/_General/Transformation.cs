using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
[Serializable]
public struct Transformation 
{


    public Vector3 position;
    public Vector3 rotation;


    public  bool IsNan () {
        return position.IsNan() || rotation.IsNan();
    }
    public static readonly Transformation Nan = new Transformation() { position = new Vector3(float.NaN, float.NaN, float.NaN), rotation = new Vector3(float.NaN, float.NaN, float.NaN) };

    public Transformation(Vector3 position, Vector3 rotation) {
        this.position = position;
        this.rotation = rotation;
    }

   
}
