using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class JointController : MonoBehaviour
{
    public enum Axis {x,y,z};
    public Axis axis;
    public Vector3 offset = Vector3.zero;

    public MeshRenderer renderer;
    public int[] materialindex;
    public void SetRotation(float value)
    {
        float angle = value / 180f * 3.1415927f;
        switch (axis)
        {
            case Axis.x:
                transform.localEulerAngles = new Vector3(value, 0, 0) + offset;
                break;
            case Axis.y:
                transform.localEulerAngles = new Vector3(0, value,0) + offset;
                break;
            case Axis.z:
                transform.localEulerAngles = new Vector3(0, 0, value) + offset;
                break;
        }

    }
    public float GetRotation()
    {
        float angle = 0;
        switch (axis)
        {
            case Axis.x:
                angle = transform.localEulerAngles.x - offset.x;
                break;
            case Axis.y:
                angle = transform.localEulerAngles.y - offset.y;
                break;
            case Axis.z:
                angle = transform.localEulerAngles.z - offset.z;
                break;
        }
        angle = (angle > 180) ? angle - 360 : angle;
        angle = (int)(angle * 100) / 100f; 

        return angle;
    }

    public void Rotate(float speed)
    {
        speed = speed / 20;
        switch (axis)
        {
            case Axis.x:
                transform.localEulerAngles += new Vector3(speed, 0, 0);
                break;
            case Axis.y:
                transform.localEulerAngles += new Vector3(0, speed, 0);
                break;
            case Axis.z:
                transform.localEulerAngles += new Vector3(0, 0, speed);
                break;
        }
    }

    public void ChangeColor(Color color)
    {
        var materials = renderer.materials;
        foreach(var index in materialindex)
        {
            materials[index].color = color;
        }
    }
}
