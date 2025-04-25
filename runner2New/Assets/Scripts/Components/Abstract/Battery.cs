using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;

public abstract class Battery : ILogable {
    public float updateInterval;
    [LogParameter]
    public int batteryPercentage;
    public virtual bool isCharging { get { return false; } }

    private void OnEnable() {
        if (updateThread == null) {
            updateThread = new Thread(UpdateLoop);
            updateThread.Start();
        }
    }

    private void OnDisable() {
        updateThread?.Abort();
        updateThread = null;

    }

    public void OnApplicationQuit() {
        updateThread?.Abort();
        updateThread = null;

    }
    private Thread updateThread;

    private void UpdateLoop() {
        while (true) {
            try {
                UpdateValues();
            } catch (Exception e) {
                Debug.LogException(e);
            }
            Thread.Sleep(Mathf.RoundToInt(updateInterval * 1000));
        }
    }

    protected abstract void UpdateValues();

}
