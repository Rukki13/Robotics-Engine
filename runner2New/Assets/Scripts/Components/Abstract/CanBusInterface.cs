using Newtonsoft.Json.Converters;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using UnityEngine;


public abstract class CanBusInterface : MonoBehaviour
{
    public Baudrate baudrate;

    private Dictionary<ushort, IPDOMapping> pdoMappings = new Dictionary<ushort, IPDOMapping>();
    public abstract bool ready { get; }

    public bool useReceiveThread = true;
    public void RegisterPdoMapping(byte nodeId, byte index, IPDOMapping mapping)
    {
        pdoMappings.Add(Conversion.CastBytes<ushort>(new byte[] { nodeId, index }), mapping);
    }
    public void RemovePdoMapping(byte nodeId, byte index)
    {
        pdoMappings.Remove(Conversion.CastBytes<ushort>(new byte[] { nodeId, index }));
    }

    public bool WriteSdo<R, W>(ushort nodeId, SDO<R, W> sdo, W data, int timeout = 1000)
    {
        while (!ready) { Thread.Sleep(1); }
        var request = WriteSdoAsync(nodeId, sdo, data, timeout);
        while (!request.done)
        {
            Thread.Sleep(1);
        }
        return request.response != null && !request.response.hasError;
    }

    public R ReadSdo<R, W>(ushort nodeId, SDO<R, W> sdo, int timeout = 1000)
    {
        while (!ready) { Thread.Sleep(1); }
        var request = ReadSdoAsync(nodeId, sdo, timeout);
        while (!request.done)
        {
            Thread.Sleep(1);
        }
        if(request.response == null) {
            throw new Exception($"Can Response for request ({request.nodeId} > {request.index:X4}:{request.subIndex:X2}) timed out({request.timeout}ms)!");
        }
        return request.response.DataAs<R>();
    }

    public CanSdoRequest WriteSdoAsync<R, W>(ushort nodeId, SDO<R, W> sdo, W data, int timeout = 1000)
    {
        CanSdoRequest request = new CanSdoRequest(nodeId, sdo.index, sdo.subIndex, CanSdoRequest.Access.Write, Conversion.GetBytes(data), timeout);
        lock (requestQueue)
        {
            requestQueue.Add(request);
        }
        request.sendTime = System.DateTime.Now;
        Send(request);
        return request;
    }

    public CanSdoRequest<R> ReadSdoAsync<R, W>(ushort canId, SDO<R, W> sdo, int timeout = 1000)
    {
        var request = new CanSdoRequest<R>(canId, sdo.index, sdo.subIndex, CanSdoRequest.Access.Read, null, timeout);
        lock (requestQueue)
        {
            requestQueue.Add(request);
        }
        request.sendTime = System.DateTime.Now;
        Send(request);
        return request;
    }

    protected abstract void Send(CanSdoRequest request);

    protected virtual bool TryReceive(out CanMessage message) { message = null; return false; }

    private List<CanSdoRequest> requestQueue = new List<CanSdoRequest>();

    private Thread receiveThread;

    protected virtual void Start()
    {
        if (useReceiveThread)
        {
            receiveThread = new Thread(ReceiveThread);
            receiveThread.Start();
        }
    }

    protected virtual void Update()
    {
        //List<CanSdoRequest> backup = null;
        lock (requestQueue)
        {
            for (int i = 0; i < requestQueue.Count; i++)
            {
                try
                {

                    var request = requestQueue[i];
                    if ((DateTime.Now - request.sendTime).TotalMilliseconds > request.timeout)
                    {
                        //if (backup == null)
                        //{
                        //    backup = requestQueue.ToList();
                        //}
                        requestQueue.RemoveAt(i);
                        i--;
                        request.response = null;
                        request.timedout = true;
                       // Debug.LogError($"Can Response for request ({request.nodeId} > {request.index:X4}:{request.subIndex:X2}) timed out({request.timeout}ms)!");

                    }
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                }
            }
        }
        //if (backup != null)
        //{
        //    Debug.Log(backup);
        //}

        if (DEBUG_RecordMessages) {
            var asdf = _DEBUG_RecordedMessages.Where(val => DEBUG_Filter.Match(val));
            switch (DEBUG_orderBy) {
                case DEBUG_OrderBy.time:
                    DEBUG_RecordedMessages = asdf.Select(val => val.ToString()).ToList();
                    break;
                case DEBUG_OrderBy.id:
                    DEBUG_RecordedMessages = asdf.OrderBy(val => val.nodeId).Select(val => val.ToString()).ToList();
                    break;
                case DEBUG_OrderBy.service:
                    DEBUG_RecordedMessages = asdf.OrderBy(val => val.serivce).Select(val => val.ToString()).ToList();
                    break;
                default:
                    break;
            }
        }
    }
    protected virtual void OnApplicationQuit()
    {
        receiveThread?.Abort();
    }
    private void ReceiveThread()
    {
        while (true)
        {
            try
            {
                if (TryReceive(out CanMessage message))
                {
                    ProcessMessage(message);
                }
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }
    }
    [Header("------- DEBUG -------")]
    public bool DEBUG_RecordMessages;

     List<CanMessage> _DEBUG_RecordedMessages = new List<CanMessage>();
    public List<string> DEBUG_RecordedMessages = new List<string>();
    public DEBUG_OrderBy DEBUG_orderBy;
    public enum DEBUG_OrderBy {
        time,
        id,
        service
    }
    public DEBUG_MessageFilter DEBUG_Filter;
    [Serializable]
    public class DEBUG_MessageFilter {
        public bool id_;
        public int id;
        public bool index_;
        public int index;
        public bool subindex_;
        public int subindex;
        public bool service_;
        public CanMessage.Serivce service;

        public bool Match(CanMessage message) {
            if (id_ && id != message.nodeId) { return false; }
            if (index_ && index != message.index) { return false; }
            if (subindex_ && subindex != message.subIndex) { return false; }
            if (service_ && service != message.serivce) { return false; }
            if (id_ && id != message.nodeId) { return false; }

            return true;
        }
    }


    protected void ProcessMessage(CanMessage message)
    {
        if (DEBUG_RecordMessages) {
            _DEBUG_RecordedMessages.Add(message);
            
        }
        switch (message.direction)
        {
            case CanMessage.Direction.Transmit:
                switch (message.serivce)
                {
                    case CanMessage.Serivce.PDO:
                        // Debug.Log("Received TxPDO" + message.index + " from node" + message.nodeId);// + " Msg:" + message.debugInfo);

                        if (pdoMappings.TryGetValue(Conversion.CastBytes<ushort>(new byte[] { message.nodeId, (byte)message.index }), out IPDOMapping mapping))
                        {
                            try
                            {
                                mapping.SetData(message.data);
                            }
                            catch (Exception e)
                            {
                                Debug.LogException(e);
                            }
                        }
                        break;


                    case CanMessage.Serivce.SDO:
                        lock (requestQueue)
                        {
                            //Debug.Log($"Received ({message.nodeId} > {message.index.ToString("X4")}:{message.subIndex.ToString("X2")}) !");

                            for (int i = 0; i < requestQueue.Count; i++)
                            {
                                try
                                {

                                    var request = requestQueue[i];
                                    if (request.nodeId == message.nodeId &&
                                        request.index == message.index &&
                                        request.subIndex == message.subIndex)
                                    {
                                        requestQueue.RemoveAt(i);
                                        i--;
                                        request.response = message;
                                    }
                                }
                                catch (Exception e)
                                {
                                    Debug.LogException(e);
                                }
                            }
                        }
                        break;
                }
                break;
            case CanMessage.Direction.Receive:
                break;
        }

    }
}

