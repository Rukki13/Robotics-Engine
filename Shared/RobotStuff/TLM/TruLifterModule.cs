using System;
using System.Collections;
using System.Threading;
using UnityEngine;

public class TruLifterModule : LifterModule
{
#if ROBOT



    public Nanotec.NanoTecMotorConmands nanotechMotor;
    public Vector2 minMax = new Vector2(0, 0.66f);
    public float gearRatio = -1000000;
    public float offset = 0;

    public bool DEBUG_reference;
    public bool DEBUG_gotoPosition;
    public float DEBUG_targetPosition;
    public float DEBUG_targetVelocity;

    [ModuleInitializationOrder(100)]
    public override void Initialize()
    {

    }

    Thread statusThread;

    private void Start()
    {
        statusThread?.Abort();
        statusThread = new Thread(ReadStatus);
        statusThread.Start();

    }
    private void ReadStatus()
    {

        Thread.Sleep(5000);
        Debug.Log("nanotechMotor.IsReferenced()" + nanotechMotor.IsReferenced());
        if (!nanotechMotor.IsReferenced())
        {
            nanotechMotor.StartReference();
            Debug.Log("Referencing");
            while (!nanotechMotor.IsReferenced())
            {
                if (!nanotechMotor.MotorReady())
                {
                    nanotechMotor.ResetFault();
                    nanotechMotor.StartReference();
                }
            }
            Debug.Log("Rererencing done");

        }



        while (true)
        {
            lifterHeight = nanotechMotor.GetCurrentPosition() / gearRatio + offset;

            Thread.Sleep(100);
        }
    }

    private void Update()
    {

    }




    private void OnApplicationQuit()
    {
        OnStop();
        statusThread?.Abort();
    }


    public override void SetLifterSpeed(float speed, Mission context = null)
    {

    }
    Thread actionThread;
    public override IEnumerator SetLifterHeight(float height, Mission context)
    {
        actionThread?.Abort();
        actionThread = null;
        height = Mathf.Min(Mathf.Max(height, minMax.x), minMax.y);
        bool done = false;
        bool success = false;
        actionThread = new Thread(delegate ()
        {
            try
            {
                try
                {
                    nanotechMotor.StartPositionMove(Mathf.RoundToInt((height - offset) * gearRatio));

                    while (Mathf.Abs(lifterHeight - height) > 0.001f)
                    {
                        if (!nanotechMotor.MotorReady())
                        {
                            nanotechMotor.ResetFault();
                            nanotechMotor.StartPositionMove(Mathf.RoundToInt((height - offset) * gearRatio));

                        }
                    }

                    success = true;
                    done = true;

                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                    nanotechMotor.SetQuickStop();
                }
            }
            catch (Exception e)
            {
                Debug.LogException(e);

            }
            finally
            {
                done = true;

            }
        });
        actionThread.Start();

        while (!done)
        {
            yield return new WaitForEndOfFrame();
        }
        if (!success)
        {
            yield return context.WaitForErrorResolve("Did not reach target position");
        }
    }




    public override void OnStop()
    {
        base.OnStop();
        actionThread?.Abort();

        actionThread = null;
    }
    public float lifterHeight;
    public override float GetLifterHeight()
    {
        return lifterHeight;
    }

    public override IEnumerator Homing(Mission context)
    {
        throw new NotImplementedException();
    }


#endif



}
