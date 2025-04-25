using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;

[Serializable]
public class  OutPinAddress
{
    public IOPinInterface iOPinInterface;
    public int index;

    public bool value { get { return iOPinInterface.pinsOut[index]; } set {  iOPinInterface.pinsOut[index] = value; } }
}



[Serializable]
public class InPinAddress {
    public IOPinInterface iOPinInterface;
    public int index;

    public bool value { get { return iOPinInterface.pinsIn[index]; } }
}

public abstract class IOPinInterface : MonoBehaviour
{
    public bool[] pinsIn;
    public bool[] pinsOut;
    public bool useUpdateLoop = true;
    public float updateInterval;

    public abstract bool ready { get; protected set; }
    protected virtual void Start() {

    }

    
    protected virtual void OnEnable() {
        if (useUpdateLoop) {
            Debug.Log("Enable IO " + this.GetType().Name);
            readWriteThread?.Abort();
            readWriteThread = new Thread(ReadWriteLoop);
            readWriteThread.Start();
        }
    }

    protected virtual void OnDisable() {
        Debug.Log("Ending RW Thread");
        readWriteThread?.Abort();
    }
    protected virtual void OnApplicationQuit() {
        Debug.Log("Ending RW Thread");
        readWriteThread?.Abort();
    }

    private Thread readWriteThread;

    private void ReadWriteLoop() {
        while (true) {
            try {
                SetPins(pinsOut);
                pinsIn = ReadPins();
            } catch (Exception e) {
                Debug.LogException(e);
            }
            Thread.Sleep(Mathf.RoundToInt(updateInterval * 1000));
        }
    }
    protected abstract void SetPins(bool[] outPins);
    protected abstract bool[] ReadPins();

    public abstract IEnumerator SyncInputs();
    public abstract IEnumerator SyncOutputs();

    protected static byte[] BoolArrayToBytes(bool[] bools) {
        var bytes = new byte[Mathf.CeilToInt(bools.Length / 8.0f)];
        int k = 0;
        for (int i = 0; i < bytes.Length; i++) {
            byte currentByte = 0;
            for (int j = 0; j < 8 && k < bools.Length; j++, k++) {
                currentByte += (byte)(bools[k] ? (1 << j) : 0);
            }
            bytes[i] = currentByte;
        }
        return bytes;
    }

    protected static bool[] BytesToBoolArray(byte[] bytes) {
        var bools = new bool[bytes.Length * 8];
        int k = 0;
        for (int i = 0; i < bytes.Length; i++) {
            byte currentByte = bytes[i];
            for (int j = 0; j < 8 && k < bools.Length; j++, k++) {
                bools[k] = (currentByte & (1 << j)) > 0;
            }
        }
        return bools;
    }

}
