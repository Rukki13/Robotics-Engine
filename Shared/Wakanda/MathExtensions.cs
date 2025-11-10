using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class MathExtensions 
{
    public static Vector3 AsVector3(this Vector2 v) {
        return new Vector3(v.x, 0, v.y);
    }
    public static Vector2 AsVector2(this Vector3 v) {
        return new Vector2(v.x, v.z);
    }
    public static bool IsNan(this Vector3 v) {
        return float.IsNaN(v.x) || float.IsNaN(v.y) || float.IsNaN(v.z);
    }
}
