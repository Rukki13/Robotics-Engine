using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ResetTCPs : MonoBehaviour
{
    public Transform realTCP_right, realTCP_left;

    public Vector3 rotR, rotL;

    public void ResetTCP()
    {
        realTCP_left.localPosition = Vector3.zero;
        realTCP_right.localPosition = Vector3.zero;

        realTCP_right.eulerAngles = rotR;
        realTCP_left.eulerAngles = rotL;
    }
}
