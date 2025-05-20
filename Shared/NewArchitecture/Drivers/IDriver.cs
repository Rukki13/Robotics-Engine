using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;


public abstract class Driver : RobotBehaviour, IDriver {

    DriverState IDriver.state { get { return _driverState; } }
    [SerializeField]
    protected DriverState _driverState;
    public DriverState driverState { get { return _driverState; } protected set { _driverState = value; } }


    Action routine;
    int interval;
    protected void StartAsyncRoutine(int interval, Action routine) {
        if (asyncThread == null) {
            this.interval = interval;
            this.routine = routine;
            asyncThread = new Thread(UpdateLoop);
            asyncThread.Start();
        } else {
            throw new Exception("already started asyncRoutine");
        }
    }

    protected void StopAsyncRoutine() {
        asyncThread?.Abort();
        asyncThread = null;
    }
   
    protected override void OnApplicationQuit() {
        base.OnApplicationQuit();
        StopAsyncRoutine();
    }
    private Thread asyncThread;


    private void UpdateLoop() {
        while (true) {
            try {
                routine.Invoke();
            } catch (Exception e) {
                Debug.LogException(e);
            }
            Thread.Sleep(Mathf.RoundToInt(interval * 1000));
        }
    }

   
}

public enum DriverState {
    Off,
    Connecting,
    Initializing,
    Ready,
    Fault,
}
public interface IDriver 
{
    public DriverState state { get; }


}

public interface ILidarDriver : IDriver {

    //public List<LidarDevice> lidarComponents { get; set; }


}

public interface IIODriver : IDriver {
    public List<IODevice> ios { get; set; }

}

