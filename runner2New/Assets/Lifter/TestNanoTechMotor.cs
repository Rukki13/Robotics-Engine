using System.Threading;
using UnityEngine;

public class TestNanoTechMotor : MonoBehaviour
{
    [Header("DEBUG")]
    public bool DEBUG_Reference;
    public float DEBUG_TargetPosition;
    public bool DEBUG_PositionMove;
    public bool DEBUG_Stop;

    public bool DEBUG_Initialize;
    public Nanotec.NanoTecMotorConmands motorcommands;
    public float DEBUG_CurrentPos;

    Thread referenceThread;
    Thread positionThread;
    Thread statusThread;
    void Start()
    {
        statusThread?.Abort();
        statusThread = new Thread(ReadStatus);
        statusThread.Start();
    }



    private void Update()
    {
        if (DEBUG_Reference)
        {
            DEBUG_Reference = false;
            referenceThread?.Abort();
            referenceThread = new Thread(Reference);
            referenceThread.Start();
        }
        if (DEBUG_PositionMove)
        {
            DEBUG_PositionMove = false;
            positionThread?.Abort();
            positionThread = new Thread(GoToPos);
            positionThread.Start();
        }
        if (DEBUG_Stop)
        {
            DEBUG_Stop = false;
            Stop();
        }

        if (DEBUG_Initialize)
        {
            DEBUG_Initialize = false;
            motorcommands.InitialStateMachine();
        }
    }

    private void Reference()
    {
        Debug.Log("StartReference");
        try
        {
            motorcommands.StartReference();
        }
        catch (ThreadAbortException e)
        {
            motorcommands.SetQuickStop();
        }
        Debug.Log("EndReference");
    }
    private void GoToPos()
    {
        Debug.Log("Start PositionMove");
        try
        {
            motorcommands.StartPositionMove(Mathf.RoundToInt(DEBUG_TargetPosition * 1000));
        }
        catch (ThreadAbortException e)
        {
            motorcommands.SetQuickStop();
        }
        Debug.Log("End  PositionMove");
    }
    private void ReadStatus()
    {
        while (true)
        {
            DEBUG_CurrentPos = motorcommands.GetCurrentPosition() / 1000.0f;
        }
    }
    //private IEnumerator MoveVel(float speed) {
    //   //Wird erstmal nicht gebraucht
    //}
    public void Stop()
    {

        //motorcommands.SetQuickStop();
        /*
        referenceThread?.Abort();
        positionThread?.Abort();
        statusThread?.Abort();*/
    }

    private void OnApplicationQuit()
    {
        Stop();
    }


}
