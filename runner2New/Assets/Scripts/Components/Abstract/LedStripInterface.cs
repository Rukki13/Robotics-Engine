using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;

public abstract class LedStripInterface : MonoBehaviour
{
    public Color[] colors;

    public float updateInterval;

    private void OnEnable() {
        if(updateThread == null) {
            updateThread = new Thread(SetLedsLoop);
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

    private void SetLedsLoop() {
        while (true) {
            try {
                SetLeds();
            } catch (Exception e) {
                Debug.LogException(e);
            }
            Thread.Sleep(Mathf.RoundToInt(updateInterval * 1000));
        }
    }

    protected abstract void SetLeds();

}
