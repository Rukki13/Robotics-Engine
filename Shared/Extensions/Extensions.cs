using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

public static class Extensions 
{
   public static void DestroyChildren(this RectTransform self) {
        for (int i = self.childCount - 1; i >= 0; i--) {
            GameObject.Destroy(self.GetChild(i).gameObject);
        }
    }
    public static Quaternion InverseTransformRotation(this Transform self, Quaternion worldRotation) {
        return Quaternion.Inverse(self.rotation) * worldRotation;
    }


}
