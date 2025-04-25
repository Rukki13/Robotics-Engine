using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MirrorRobot : MonoBehaviour
{
    public Tru3DInverseKinematics ghostIK;
    SocketClientRebel socketClient;
    CriControllerRebel criController;

    private void Start()
    {
        socketClient = GetComponent<SocketClientRebel>();
        criController = GetComponent<CriControllerRebel>();
    }

    private void Update()
    {
        if(socketClient.isconnected)
        {
            ghostIK.SetJointValues(criController.currentJointValue);
        }
    }
}
