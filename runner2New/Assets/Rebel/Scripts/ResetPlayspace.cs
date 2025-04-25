using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ResetPlayspace : MonoBehaviour
{
    public Transform head, OVRPlayer;
    public Transform origin;

    public void Recenter()
    {
        OVRPlayer.rotation = origin.rotation;

        var offset = head.localPosition;
        offset.y = 0;

        OVRPlayer.position = origin.position - OVRPlayer.TransformVector(offset);
    }
}
