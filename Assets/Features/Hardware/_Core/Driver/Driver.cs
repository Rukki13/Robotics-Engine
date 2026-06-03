using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

public abstract class Driver : RobotBehaviour
{
    private Action _routine;
    private int _interval;
    private Thread _asyncThread;

    protected void StartAsyncRoutine(int interval, Action routine)
    {
        if (_asyncThread == null)
        {
            _interval = interval;
            _routine = routine;
            _asyncThread = new(UpdateLoop);
            _asyncThread.Start();
        }
        else
        {
            throw new("already started _asyncRoutine");
        }
    }

    protected void StopAsyncRoutine()
    {
        _asyncThread?.Abort();
        _asyncThread = null;
    }

    protected override void OnApplicationQuit()
    {
        base.OnApplicationQuit();
        StopAsyncRoutine();
    }

    private void UpdateLoop()
    {
        while (true)
        {
            try
            {
                _routine.Invoke();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
            Thread.Sleep(Mathf.RoundToInt(_interval));
        }
    }
}