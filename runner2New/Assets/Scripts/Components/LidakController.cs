using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;

public class LidakController : MonoBehaviour
{
    public CanBusInterface canBus;
    public ushort nodeId;
    public bool extend;
    public float updateInterval;

    public Status status;
    [Serializable]
    public class Status {
        public bool extended;
    }

    [Header("Debug")]
    [UnityEngine.SerializeField] 
    bool DEBUG_Extend;
    

    public void SetExtended(bool extended) {
        extend = extended;
    }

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

    void UpdateValues() {
        if (!canBus.ready) {
            return;
        }



    }




}
