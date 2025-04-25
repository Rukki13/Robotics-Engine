using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class RectTransformExtensions 
{
   public static Rect GetRect(this RectTransform rectTransform){
        Vector3[] corners = new Vector3[4];
        rectTransform.GetWorldCorners(corners);
        var rect = new Rect(new Vector2(corners[0].x, Screen.height - corners[0].y), corners[2] - corners[0]);
        return rect;
    }

    public static Rect GetWorldRect(this RectTransform rectTransform) {
        Vector3[] corners = new Vector3[4];
        rectTransform.GetWorldCorners(corners);
        var rect = new Rect(new Vector2(corners[0].x, corners[0].y), corners[2] - corners[0]);
        return rect;
    }
}
