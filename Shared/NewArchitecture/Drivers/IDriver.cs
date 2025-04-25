using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;


public abstract class Driver : RobotComponent {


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
   
    public void OnApplicationQuit() {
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

public interface IDriver 
{
}

public interface ILidarDriver : IDriver {

    //public List<LidarDevice> lidarComponents { get; set; }


}

public interface IIODriver : IDriver {
    public List<IODevice> ios { get; set; }

}

public interface ICanDriver : IDriver {
    public enum BaudRate {
        BAUD_128k = 128,
        BAUD_250k = 250,
        BAUD_500k = 500,
    }

    public BaudRate baudRate { get; set; }
}
