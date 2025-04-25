using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public abstract class SerialPortClient : MonoBehaviour
{
    public abstract bool connected { get; }
    public abstract void Connect();
    public abstract void Disconnect();
    public abstract string ReadLine();
    public abstract void WriteLine(string message);
}
