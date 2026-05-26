using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using TruOS.Shared;
using UnityEngine;

public interface ICanDriver : IDriver
{
    public enum BaudRate
    {
        BAUD_128k = 128,
        BAUD_250k = 250,
        BAUD_500k = 500,
        BAUD_1M = 1000,
    }

    public BaudRate baudRate { get; set; }

    public void Send(CanSdoRequest request);
    public void Send(CanMessage message);
    public void SetReceiveEvent(Action<CanMessage> onMessage);
}

[ExecuteInEditMode]
public class CanMasterDevice : RobotDevice
{
    public ICanDriver canDriver { get { return driver as ICanDriver; } }

    public Baudrate baudrate;

    private Dictionary<ushort, IPDOMapping> pdoMappings = new Dictionary<ushort, IPDOMapping>();


    [Configurable]
    public bool isSyncProducer;

    [Configurable]
    public float syncCycleTime = 0.01f;


    Thread syncThread;


    public int debugMinWait = int.MaxValue;
    public int debugMaxWait;
    public override void Initialize()
    {
        base.Initialize();
        OperationState = OperationState.Initializing;
        canDriver.SetReceiveEvent(ProcessMessage);
        if (isSyncProducer)
        {
            syncThread = new Thread(SyncThread);
            syncThread.Start();
        }
    }

    void SyncThread()
    {
        Thread.Sleep(1000);
        Debug.Log("Startnodes");
        canDriver.Send(CanMessage.START_NODES_ALL);
        System.Diagnostics.Stopwatch sw = new System.Diagnostics.Stopwatch();
        while (true)
        {
            try
            {
                // Debug.Log("Can sync");
                canDriver.Send(CanMessage.SYNC);
                if (debugMaxWait > 0)
                {
                    debugMinWait = Math.Min(debugMinWait, (int)sw.ElapsedMilliseconds);
                }
                debugMaxWait = Math.Max(debugMaxWait, (int)sw.ElapsedMilliseconds);
                sw.Restart();

                lock (syncActions)
                {
                    for (int i = 0; i < syncActions.Count; i++)
                    {
                        KeyValuePair<ushort, IRxPDOMapping> syncAction = syncActions.ElementAt(i);
                        byte[] bytes = Conversion.GetBytes(syncAction.Key);
                        CanMessage msg = new CanMessage(bytes[0], bytes[1], 0, CanMessage.Serivce.PDO, syncAction.Value.GetData());
                        //Debug.Log($"Can Send {syncAction.Key} {msg.cobId} {string.Join(" ", msg.data)}");
                        canDriver.Send(msg);
                    }
                }
                Thread.Sleep((int)Mathf.Max(0, syncCycleTime * 1000 - sw.ElapsedMilliseconds));
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }
    }



    public void RegisterPdoMapping(byte nodeId, byte index, IPDOMapping mapping)
    {
        pdoMappings.Add(Conversion.CastBytes<ushort>(new byte[] { nodeId, index }), mapping);
    }
    public void RemovePdoMapping(byte nodeId, byte index)
    {
        pdoMappings.Remove(Conversion.CastBytes<ushort>(new byte[] { nodeId, index }));
    }

    private Dictionary<ushort, IRxPDOMapping> syncActions = new Dictionary<ushort, IRxPDOMapping>();

    public void AddSyncAction(byte nodeId, byte index, IRxPDOMapping mapping)
    {
        lock (syncActions)
        {
            syncActions.Add(Conversion.CastBytes<ushort>(new byte[] { nodeId, index }), mapping);
        }

    }
    public void RemoveSyncAction(byte nodeId, byte index)
    {
        lock (syncActions)
        {
            syncActions.Remove(Conversion.CastBytes<ushort>(new byte[] { nodeId, index }));
        }
    }

    public bool WriteSdo<R, W>(ushort nodeId, SDO<R, W> sdo, W data, int timeout = 1000)
    {
        CanSdoRequest request = WriteSdoAsync(nodeId, sdo, data, timeout);

        if (!request.doneEvent.WaitOne(timeout))
        {
            lock (requestQueue)
            {
                requestQueue.Remove(request);//TODO use dict
            }
            throw new Exception($"Can Response for request ({request.nodeId} > {request.index:X4}:{request.subIndex:X2}) timed out({request.timeout}ms)!");
        }


        if (request.response.hasError)
        {
            lock (requestQueue)
            {
                requestQueue.Remove(request);//TODO use dict
            }
            throw new Exception($"Can Response for request ({request.nodeId} > {request.index:X4}:{request.subIndex:X2}) has error code:{request.response.hasError} description: '{request.response.errorDescription}'!");
        }

        return request.response.hasError;
    }

    public R ReadSdo<R, W>(ushort nodeId, SDO<R, W> sdo, int timeout = 1000)
    {

        CanSdoRequest<R> request = ReadSdoAsync(nodeId, sdo, timeout);


        if (!request.doneEvent.WaitOne(timeout))
        {
            lock (requestQueue)
            {
                requestQueue.Remove(request);//TODO use dict
            }
            throw new Exception($"Can Response for request ({request.nodeId} > {request.index:X4}:{request.subIndex:X2}) timed out({request.timeout}ms)!");
        }

        if (request.response.hasError)
        {
            lock (requestQueue)
            {
                requestQueue.Remove(request);//TODO use dict
            }
            throw new Exception($"Can Response for request ({request.nodeId} > {request.index:X4}:{request.subIndex:X2}) has error code:{request.response.hasError} description: '{request.response.errorDescription}'!");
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
        canDriver.Send(request);
        return request;
    }

    public CanSdoRequest<R> ReadSdoAsync<R, W>(ushort canId, SDO<R, W> sdo, int timeout = 1000)
    {
        CanSdoRequest<R> request = new CanSdoRequest<R>(canId, sdo.index, sdo.subIndex, CanSdoRequest.Access.Read, null, timeout);
        lock (requestQueue)
        {
            requestQueue.Add(request);
        }
        request.sendTime = System.DateTime.Now;
        canDriver.Send(request);
        return request;
    }


    protected virtual bool TryReceive(out CanMessage message) { message = null; return false; }


    public class CanRequestQueue
    {
        public Queue<CanSdoRequest> requests = new Queue<CanSdoRequest>();



    }


    private List<CanSdoRequest> requestQueue = new List<CanSdoRequest>();

    public void DebugConstructMessage(CanSdoRequest request)
    {
        Debug.Log(BitConverter.ToString(request.ToBytes()));
    }
    protected override void Update()
    {

        switch (driver.OperationState)
        {
            case OperationState.Off:
                OperationState = OperationState.Initializing;
                break;
            case OperationState.Connecting:
                OperationState = OperationState.Initializing;
                break;
            case OperationState.Initializing:
                OperationState = OperationState.Initializing;
                break;
            case OperationState.Ready:
                OperationState = OperationState.Ready;
                break;
            case OperationState.Fault:
                OperationState = OperationState.Fault;
                break;
            default:
                break;
        }

        //List<CanSdoRequest> backup = null;
        lock (requestQueue)
        {
            for (int i = 0; i < requestQueue.Count; i++)
            {
                try
                {

                    CanSdoRequest request = requestQueue[i];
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
            if (requestQueue.Count > 1000)
            {
                Debug.LogError("Can Requestqueue is large " + requestQueue.Count);
            }
        }


        if (DEBUG_RecordMessages)
        {
            IEnumerable<CanMessage> asdf = _DEBUG_RecordedMessages.Where(val => DEBUG_Filter.Match(val));
            switch (DEBUG_orderBy)
            {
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

    protected override void OnApplicationQuit()
    {
        base.OnApplicationQuit();
        syncThread?.Abort();
    }

    protected void ProcessMessage(CanMessage message)
    {

        if (DEBUG_RecordMessages)
        {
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

                                    CanSdoRequest request = requestQueue[i];
                                    if (request.nodeId == message.nodeId &&
                                        request.index == message.index &&
                                        request.subIndex == message.subIndex)
                                    {
                                        requestQueue.RemoveAt(i);
                                        i--;
                                        request.response = message;
                                        request.doneEvent.Set();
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




    [Header("------- DEBUG -------")]
    public bool DEBUG_RecordMessages;

    List<CanMessage> _DEBUG_RecordedMessages = new List<CanMessage>();
    public List<string> DEBUG_RecordedMessages = new List<string>();
    public DEBUG_OrderBy DEBUG_orderBy;
    public enum DEBUG_OrderBy
    {
        time,
        id,
        service
    }
    public DEBUG_MessageFilter DEBUG_Filter;
    [Serializable]
    public class DEBUG_MessageFilter
    {
        public bool id_;
        public int id;
        public bool index_;
        public int index;
        public bool subindex_;
        public int subindex;
        public bool service_;
        public CanMessage.Serivce service;

        public bool Match(CanMessage message)
        {
            if (id_ && id != message.nodeId) { return false; }
            if (index_ && index != message.index) { return false; }
            if (subindex_ && subindex != message.subIndex) { return false; }
            if (service_ && service != message.serivce) { return false; }
            if (id_ && id != message.nodeId) { return false; }

            return true;
        }
    }

}





public interface IPDOMapping
{

    public void SetData(byte[] data);
}

public interface IRxPDOMapping
{

    public enum SendType
    {
        EverySync,
        Every2ndSync,
        Every4thSync,
        OnChange,
    }
    public SendType sendType { get; set; }
    public byte[] GetData();
}

public enum Baudrate
{
    BAUD_128k = 128,
    BAUD_250k = 250,
    BAUD_500k = 500,
}


public enum CanMessageType
{
    EMCY_Transmit = 0x080,

    PDO1_Transmit = 0x180,
    PDO1_Receive = 0x200,
    PDO2_Transmit = 0x280,
    PDO2_Receive = 0x300,
    PDO3_Transmit = 0x380,
    PDO3_Receive = 0x400,
    PDO4_Transmit = 0x480,
    PDO4_Receive = 0x500,

    SDO_Transmit = 0x580,
    SDO_Receive = 0x600,
}

public class Void { }

public class SDOArray<R, W>
{
    public readonly ushort index;
    public SDOArray(ushort index)
    {
        this.index = index;
    }
    public SDO<byte, byte> count { get { return new SDO<byte, byte>(index); } }
    public SDO<R, W> this[int i]
    {
        get { return new SDO<R, W>(index, (byte)(i + 1)); }
    }
}

public class SDO<R, W>
{
    public readonly ushort index;
    public readonly byte subIndex;
    public readonly Type dataType;

    public uint pdoReadAddress { get { return ((uint)index << 16) + ((uint)subIndex << 8) + (uint)(Marshal.SizeOf<R>() * 8); } }
    public uint pdoWriteAddress { get { return ((uint)index << 16) + ((uint)subIndex << 8) + (uint)(Marshal.SizeOf<W>() * 8); } }
    public SDO(ushort index, byte subIndex = 0x0)
    {
        this.index = index;
        this.subIndex = subIndex;
        dataType = typeof(R);
    }

    public byte[] EncodeData(W data) { return Conversion.GetBytes(data, Conversion.Endianness.Big); }
    public R DecodeData(byte[] data) { return Conversion.CastBytes<R>(data, Conversion.Endianness.Big); }
    public int dataByteCount
    {
        get
        {
            if (typeof(R) == typeof(Void)) { return 0; }
            if (typeof(R).IsEnum)
            {
                return System.Runtime.InteropServices.Marshal.SizeOf(Enum.GetUnderlyingType(typeof(R)));
            }
            else
            {
                return System.Runtime.InteropServices.Marshal.SizeOf(typeof(R));
            }
        }
    }

}

public readonly struct SdoCiA402
{
    public static readonly SDO<ushort, ushort> Controlword = new(0x6040);
    public static readonly SDO<ushort, Void> Statusword = new(0x6041);
    public static readonly SDO<int, int> TargetVelocity = new(0x60FF); // For Velocity Mode

    public static readonly SDO<uint, uint> ReferenceAcceleration = new(0x609A);
    public static readonly SDO<uint, uint> ReferenceSpeedSwitch = new(0x6099, 1);
    public static readonly SDO<uint, uint> ReferenceSpeedZero = new(0x6099, 2);
    public static readonly SDO<uint, uint> ProfileAcceleration = new(0x6083);
    public static readonly SDO<uint, uint> ProfileDeceleration = new(0x6084);
    public static readonly SDO<uint, uint> ProfileVelocity = new(0x6081); // For Profile Position Mode
    public static readonly SDO<uint, uint> MaxMotorSpeed = new(0x6080);

    public static readonly SDO<int, Void> VelocityActualValue = new(0x606C);

    public static readonly SDO<int, Void> PositionActualValue = new(0x6064);

    public static readonly SDO<Void, sbyte> ModeOfOperation = new(0x6060);
    public static readonly SDO<sbyte, Void> ModeOfOperationDisplay = new(0x6061);

    public static readonly SDO<int, int> TargetPosition = new(0x607A);

    public static readonly SDO<short, short> TargetTorque = new(0x6071);

    public static readonly SDO<int, int> HomeOffset = new(0x607C);
    public static readonly SDO<uint, uint> HomingAcceleration = new(0x609A);
    public static readonly SDO<uint, uint> HomingSpeedSearchForSwitch = new(0x6099, 1);
    public static readonly SDO<uint, uint> HomingSpeedSearchForZero = new(0x6099, 2);

    public static readonly SDO<sbyte, sbyte> HomingMethod = new(0x6098);

    public static readonly SDO<uint, Void> DigitalInputs = new(0x60FD);
    public static readonly SDO<uint, uint> DigitalOutputs = new(0x60FE, 1);

    public static readonly SDO<uint, uint> SiUnitPosition = new(0x60A8);
    public static readonly SDO<uint, uint> SiUnitVelocity = new(0x60A9);
    public static readonly SDO<uint, uint> GearRatioMotorRevolutions = new(0x6091, 1);
    public static readonly SDO<uint, uint> GearRatioShaftRevolutions = new(0x6091, 2);
    public static readonly SDO<uint, uint> FeedConstantFeed = new(0x6092, 1);
    public static readonly SDO<uint, uint> FeedConstantShaftRevolutions = new(0x6092, 2);
    public static readonly SDO<uint, uint> MaxProfileVelocity = new(0x607F);
    public static readonly SDO<uint, uint> MaxAcceleration = new(0x60C5);
    public static readonly SDO<uint, uint> MaxDeceleration = new(0x60C6);
    public static readonly SDO<uint, uint> QuickStopDeceleration = new(0x6085);
}

public class CanPDOMessage
{
    public byte nodeId;
    public byte identifier;
    public byte pdoIndex;


    public CanPDOMessage(ushort cobId, byte[] bytes)
    {
        nodeId = (byte)(cobId & 0b0111_1111);


    }

}
[Serializable]
public class CanMessage
{
    public ushort cobId;
    public byte nodeId;
    public Serivce serivce;
    public Direction direction;

    public enum Serivce : ushort
    {
        NMT = 0x00,
        SYNC = 0x080,
        EMCY,
        TIME = 0x100,
        PDO,
        SDO,
        NMT_EC,
        LSS,
    }
    [Flags]
    public enum Direction : byte
    {
        Transmit = 0x00,
        Receive = 0x80
    }

    public ushort index;
    public byte subIndex;
    public byte[] data;
    public byte[] bytes;

    public bool hasError { get { return errorCode != 0; } }
    public uint errorCode;
    public string errorDescription;


    public static readonly CanMessage SYNC = new CanMessage(0, 0, 0, Serivce.SYNC, new byte[0]);
    public static readonly CanMessage START_NODES_ALL = new CanMessage(0, 0, 0, Serivce.NMT, Conversion.GetBytes<ushort>(1));


    static readonly Dictionary<uint, string> errorDescriptions = new Dictionary<uint, string>() {
            {0x00000000,  "no abort, no SDO error (yet) - TERMINAL SPECIFIC !"},
            {0x05030000,  "SDO toggle bit error (protocol violation)"},
            {0x05040000,  "SDO communication timeout (*)"},
            {0x05040001,  "unknown SDO command specified (protocol incompatibility)"},
            {0x05040002,  "invalid SDO block size"},
            {0x05040003,  "invalid sequence number"},
            {0x05040004,  "CRC error (cyclic redundancy code, during block transfer)"},
            {0x05040005,  "out of memory"},
            {0x06010000,  "unsupported access"},
            {0x06010001,  "tried to read a WRITE-ONLY object"},
            {0x06010002,  "tried to write a READ-ONLY object"},
            {0x06020000,  "object does not exist (in the CANopen object dictionary)"},
            {0x06040041,  "object cannot be mapped (into a PDO)"},
            {0x06040042,  "PDO length exceeded (when trying to map an object)"},
            {0x06040043,  "general parameter incompatibililty"},
            {0x06040047,  "general internal incompatibility"},
            {0x06060000,    "access failed due to hardware error"},
            {0x06070010,    "data type and length code do not match"},
            {0x06070012,    "data type problem, length code is too high"},
            {0x06070013,    "data type problem, length code is too low"},
            {0x06090011,    "subindex does not exist"},
            {0x06090030,    "value range exceeded"},
            {0x06090031,    "value range exceeded, too high"},
            {0x06090032,    "value range exceeded, too low"},
            {0x06090036,    "maximum value is less than minimum value"},
            {0x08000000,    "general error"},
            {0x08000020,    "data could not be transferred or stored"},
            {0x08000021,    "data could not be transferred due to 'local control'"},
            {0x08000022,    "data could not be transferred due to 'device state'"},
            {0x08000023,    "object dictionary does not exist"},
};
    public string debugInfo;

    public CanMessage(byte[] bytes, string debugInfo = "") : this((ushort)(((ushort)bytes[0] << 8) + bytes[1]), bytes.Skip(2).ToArray())
    {
        ushort cobId = (ushort)((ushort)bytes[0] << 8);
        cobId += bytes[1];

    }
    public CanMessage(ushort cobId, byte[] bytes, string debugInfo = "")
    {
        this.cobId = cobId;
        nodeId = (byte)(cobId & 0b0111_1111);
        ushort identifier = (ushort)(cobId - nodeId);
        this.bytes = bytes;

        switch (identifier)
        {
            case 0x000:
                serivce = Serivce.NMT;
                direction = Direction.Receive;
                break;
            case 0x080:
                if (nodeId == 0)
                {
                    serivce = Serivce.SYNC;
                    direction = Direction.Transmit | Direction.Receive;
                }
                else
                {
                    serivce = Serivce.EMCY;
                    direction = Direction.Transmit;
                }
                break;
            case 0x100:
                serivce = Serivce.TIME;
                direction = Direction.Transmit | Direction.Receive;
                break;

            case 0x180:
                serivce = Serivce.PDO;
                direction = Direction.Transmit;
                index = 0;
                break;
            case 0x200:
                serivce = Serivce.PDO;
                direction = Direction.Receive;
                index = 0;
                break;
            case 0x280:
                serivce = Serivce.PDO;
                direction = Direction.Transmit;
                index = 1;
                break;
            case 0x300:
                serivce = Serivce.PDO;
                direction = Direction.Receive;
                index = 1;
                break;
            case 0x380:
                serivce = Serivce.PDO;
                direction = Direction.Transmit;
                index = 2;
                break;
            case 0x400:
                serivce = Serivce.PDO;
                direction = Direction.Receive;
                index = 2;
                break;
            case 0x480:
                serivce = Serivce.PDO;
                direction = Direction.Transmit;
                index = 3;
                break;
            case 0x500:
                serivce = Serivce.PDO;
                direction = Direction.Receive;
                index = 3;
                break;

            case 0x580:
                serivce = Serivce.SDO;
                direction = Direction.Transmit;
                break;
            case 0x600:
                serivce = Serivce.SDO;
                direction = Direction.Receive;
                break;

            case 0x680:
                serivce = Serivce.NMT_EC;
                direction = Direction.Transmit;
                break;

            case 0x780:
                serivce = Serivce.LSS;
                direction = Direction.Transmit | Direction.Receive;
                break;
        }

        switch (serivce)
        {
            case Serivce.PDO:

                switch (direction)
                {
                    case Direction.Receive:
                        data = bytes.ToArray();
                        break;
                    case Direction.Transmit:
                        data = bytes.ToArray();
                        break;
                }
                break;

            case Serivce.SDO:
                byte command = bytes[0];
                index = Conversion.CastBytes<ushort>(bytes.Skip(1).Take(2).ToArray());
                subIndex = bytes[3];
                int dataLength = -1;

                switch (direction)
                {
                    case Direction.Receive:

                        switch (command)
                        {
                            case 0x2F: dataLength = 1; break;
                            case 0x2B: dataLength = 2; break;
                            case 0x27: dataLength = 3; break;
                            case 0x23: dataLength = 4; break;
                            case 0x40: break; //read request
                            default:
                                //Ignore for now
                                return;
                        }
                        data = bytes.Skip(4).Take(dataLength).ToArray();

                        break;
                    case Direction.Transmit:

                        bool error = false;
                        switch (command)
                        {
                            case 0x4F: dataLength = 1; break;
                            case 0x4B: dataLength = 2; break;
                            case 0x47: dataLength = 3; break;
                            case 0x43: dataLength = 4; break;
                            case 0x60: break; //Download 0k 
                            case 0x80: error = true; dataLength = 4; break;
                            default:
                                //Ignore for now
                                return;
                        }

                        if (error)
                        {
                            errorCode = Conversion.CastBytes<uint>(bytes.Skip(4).Take(4).ToArray());
                            errorDescriptions.TryGetValue(errorCode, out errorDescription);
                            Debug.LogError($"CanMessage has error ({nodeId} 0x{index:X4}:0x{subIndex:X2}) 0x{errorCode:X}: '{errorDescription}' ");
                        }
                        else
                        {
                            data = bytes.Skip(4).Take(dataLength).ToArray();
                        }
                        break;
                }
                break;
        }

        this.debugInfo = debugInfo;
    }


    public CanMessage(ushort nodeId, ushort index, byte subIndex, Serivce service, byte[] data, Direction direction = Direction.Receive)
    {
        this.nodeId = (byte)nodeId;
        this.serivce = service;
        this.direction = direction;
        this.data = data;

        this.index = index;
        this.subIndex = subIndex;
        if (data == null)
        {
            data = new byte[0];
        }
        this.data = data;





        ushort identifier = 0x000;

        switch (service)
        {
            case Serivce.NMT:
                identifier = 0x000;
                break;
            case Serivce.SYNC:
                identifier = 0x080;
                break;
            case Serivce.EMCY:
                identifier = 0x080;
                break;
            case Serivce.TIME:
                identifier = 0x100;
                break;
            case Serivce.PDO:
                identifier = (ushort)(0x180 + (0x100 * index) + (ushort)direction);
                break;
            case Serivce.SDO:
                identifier = (ushort)(0x580 + (ushort)direction);
                break;
            case Serivce.NMT_EC:
                identifier = 0x680;
                break;
            case Serivce.LSS:
                identifier = 0x780;
                break;
            default:
                break;
        }
        cobId = (ushort)(nodeId + identifier);



        switch (serivce)
        {


            case Serivce.SDO:


                CanSdoRequest.Access access = data.Length == 0 ? CanSdoRequest.Access.Read : CanSdoRequest.Access.Write;

                byte command;
                if (access == CanSdoRequest.Access.Read)
                {
                    data = new byte[4];
                    command = 0x40;
                }
                else
                {
                    switch (data.Length)
                    {
                        case 1: command = 0x2F; break;
                        case 2: command = 0x2B; break;
                        case 3: command = 0x27; break;
                        case 4: command = 0x23; break;
                        default:
                            throw new Exception();
                    }
                }
                if (data.Length > 0 && data.Length < 4)
                {
                    List<byte> asdf = new List<byte>();
                    asdf.AddRange(data);
                    asdf.AddRange(new byte[4 - data.Length]);
                    data = asdf.ToArray();
                }


                List<byte> b = new List<byte>();
                //Expedited Transfer
                {
                    //{//CAN ID
                    //    b.AddRange(Conversion.GetBytes(canId, Conversion.Endianness.Big));
                    //}
                    {//DATA
                     //cmd       byte 0
                        b.Add(command);
                        //Index     byte 1-2
                        b.AddRange(Conversion.GetBytes(index));
                        //SubIndex  byte 3
                        b.Add(subIndex);
                        //Data      byte 4-7
                        b.AddRange(data);
                    }
                }
                bytes = b.ToArray();



                break;
            default:
                bytes = data.ToArray();
                break;
        }

    }



    public T DataAs<T>()
    {
        if (hasError)
        {
            return default(T);
        }
        else
        {
            return Conversion.CastBytes<T>(data);
        }
    }


    public byte[] ToBytes()
    {
        byte[] b = new byte[bytes.Length + 2];
        //tx_msg.can_id = ((uint32_t)payload[0] << 8) | ((uint32_t)payload[1]);
        b[0] = (byte)(cobId >> 8);
        b[1] = (byte)(cobId & 0xff);
        for (int i = 0; i < bytes.Length; i++)
        {
            b[i + 2] = bytes[i];
        }
        return b;
    }

    public override string ToString()
    {

        return $"({nodeId} {index:X4}:{subIndex:X2}) " + direction + " " + serivce + " : " + (data != null ? BitConverter.ToString(data).Replace("-", " ") : "null");
    }


}


//public class CanSdoResponse {
//    public ushort nodeId;
//    public byte command;
//    public ushort index;
//    public byte subIndex;
//    public byte[] data;
//    public byte[] bytes;
//    public readonly bool error = false;
//    public uint errorCode;
//    public string errorDescription;
//
//    static readonly Dictionary<uint, string> defaultErrors = new Dictionary<uint, string>() {
//            {0x00000000,  "no abort, no SDO error (yet) - TERMINAL SPECIFIC !"},
//            {0x05030000,  "SDO toggle bit error (protocol violation)"},
//            {0x05040000,  "SDO communication timeout (*)"},
//            {0x05040001,  "unknown SDO command specified (protocol incompatibility)"},
//            {0x05040002,  "invalid SDO block size"},
//            {0x05040003,  "invalid sequence number"},
//            {0x05040004,  "CRC error (cyclic redundancy code, during block transfer)"},
//            {0x05040005,  "out of memory"},
//            {0x06010000,  "unsupported access"},
//            {0x06010001,  "tried to read a WRITE-ONLY object"},
//            {0x06010002,  "tried to write a READ-ONLY object"},
//            {0x06020000,  "object does not exist (in the CANopen object dictionary)"},
//            {0x06040041,  "object cannot be mapped (into a PDO)"},
//            {0x06040042,  "PDO length exceeded (when trying to map an object)"},
//            {0x06040043,  "general parameter incompatibililty"},
//            {0x06040047,  "general internal incompatibility"},
//            {0x06060000, 	"access failed due to hardware error"},
//            {0x06070010, 	"data type and length code do not match"},
//            {0x06070012, 	"data type problem, length code is too high"},
//            {0x06070013, 	"data type problem, length code is too low"},
//            {0x06090011, 	"subindex does not exist"},
//            {0x06090030, 	"value range exceeded"},
//            {0x06090031, 	"value range exceeded, too high"},
//            {0x06090032, 	"value range exceeded, too low"},
//            {0x06090036, 	"maximum value is less than minimum value"},
//            {0x08000000, 	"general error"},
//            {0x08000020, 	"data could not be transferred or stored"},
//            {0x08000021, 	"data could not be transferred due to 'local control'"},
//            {0x08000022, 	"data could not be transferred due to 'device state'"},
//            {0x08000023, 	"object dictionary does not exist"},
//};
//
//    public T DataAs<T>() {
//        if (error) {
//            return default(T);
//        } else {
//            return Conversion.CastBytes<T>(data);
//        }
//    }
//
//    public CanSdoResponse(bool error) {
//        this.error = error;
//    }
//    public CanSdoResponse(ushort cobId, byte[] bytes) {
//        this.bytes = bytes;
//        nodeId = (ushort)(cobId - 0x580);
//        command = bytes[0];
//        index = Conversion.CastBytes<ushort>(bytes.Skip(1).Take(2).ToArray());
//        subIndex = bytes[3];
//
//        int dataLength = -1;
//        switch (command) {
//            case 0x4F: dataLength = 1; break;
//            case 0x4B: dataLength = 2; break;
//            case 0x47: dataLength = 3; break;
//            case 0x43: dataLength = 4; break;
//            case 0x60: break; //Download 0k 
//            case 0x80: error = true; dataLength = 4; break;
//            default:
//                //Ignore for now
//                return;
//        }
//
//
//
//
//        if (error) {
//            errorCode = Conversion.CastBytes<uint>(bytes.Skip(4).Take(4).ToArray());
//            defaultErrors.TryGetValue(errorCode, out errorDescription);
//            Debug.LogError($"CanMessage has error ({nodeId} {index}:{subIndex}) {errorCode.ToString("X")}: '{errorDescription}' ");
//        } else {
//            data = bytes.Skip(4).Take(dataLength).ToArray();
//        }
//    }
//}


[Serializable]
public class CanSdoRequest<R> : CanSdoRequest
{

    public R responseData { get { return response.DataAs<R>(); } }

    public CanSdoRequest(ushort nodeId, ushort index, byte subIndex, Access access, byte[] data = null, int timeout = 1000) : base(nodeId, index, subIndex, access, data, timeout)
    {

    }



}
[Serializable]
public class CanSdoRequest
{
    public ushort canId;
    public ushort nodeId;
    public ushort index;
    public byte subIndex;
    public Access access;
    public Transfer transfer;
    public byte[] data;
    public byte[] bytes;
    public double timeout;
    public DateTime sendTime = DateTime.MaxValue;


    public bool done { get { return timedout || response != null; } }

    public ManualResetEvent doneEvent = new ManualResetEvent(false);



    public bool timedout;
    public CanMessage response;

    public CanSdoRequest(ushort nodeId, ushort index, byte subIndex, Access access, byte[] data = null, int timeout = 1000)
    {
        this.timeout = timeout;
        this.nodeId = nodeId;
        this.index = index;
        this.subIndex = subIndex;
        this.access = access;

        this.data = data;
        canId = (ushort)(0x600 + nodeId);

        byte command;
        if (access == Access.Read)
        {
            data = new byte[4];
            command = 0x40;
        }
        else
        {
            switch (data.Length)
            {
                case 1: command = 0x2F; break;
                case 2: command = 0x2B; break;
                case 3: command = 0x27; break;
                case 4: command = 0x23; break;
                default:
                    throw new Exception();
            }
        }
        if (data != null && data.Length < 4)
        {
            List<byte> asdf = new List<byte>();
            asdf.AddRange(data);
            asdf.AddRange(new byte[4 - data.Length]);
            data = asdf.ToArray();
        }


        List<byte> b = new List<byte>();
        //Expedited Transfer
        {
            //{//CAN ID
            //    b.AddRange(Conversion.GetBytes(canId, Conversion.Endianness.Big));
            //}
            {//DATA
             //cmd       byte 0
                b.Add(command);
                //Index     byte 1-2
                b.AddRange(Conversion.GetBytes(index));
                //SubIndex  byte 3
                b.Add(subIndex);
                //Data      byte 4-7
                b.AddRange(data);
            }
        }
        bytes = b.ToArray();
    }
    public byte[] ToBytes()
    {
        byte[] b = new byte[bytes.Length + 2];
        //tx_msg.can_id = ((uint32_t)payload[0] << 8) | ((uint32_t)payload[1]);
        b[0] = (byte)(canId >> 8);
        b[1] = (byte)(canId & 0xff);
        for (int i = 0; i < bytes.Length; i++)
        {
            b[i + 2] = bytes[i];
        }
        return b;
    }
    public enum Access : ushort
    {
        Read,
        Write,
    }
    public enum Transfer : ushort
    {
        ExpeditedTransfer,
        NormalTransfer,
        BlockTransfer
    }
}

public static class Conversion
{
    public enum Endianness
    {
        Little,
        Big
    }

    public static byte[] GetBytes<T>(T en, Endianness endianness = Endianness.Little)
    {
        Type type = typeof(T);
        if (type.IsEnum)
        {
            type = Enum.GetUnderlyingType(type);
        }

        byte[] bytes;
        if (type == typeof(byte[]))
        {
            bytes = (byte[])(object)en;
        }
        else if (type == typeof(byte))
        {
            bytes = new byte[] { (byte)(object)en };
        }
        else if (type == typeof(sbyte))
        {
            bytes = new byte[] { unchecked((byte)(sbyte)(object)en) };
        }
        else if (type == typeof(short))
        {
            bytes = BitConverter.GetBytes((short)(object)en);
        }
        else if (type == typeof(ushort))
        {
            bytes = BitConverter.GetBytes((ushort)(object)en);
        }
        else if (type == typeof(uint))
        {
            bytes = BitConverter.GetBytes((uint)(object)en);
        }
        else if (type == typeof(int))
        {
            bytes = BitConverter.GetBytes((int)(object)en);
        }
        else if (type == typeof(float))
        {
            bytes = BitConverter.GetBytes((float)(object)en);
        }
        else if (type == typeof(bool))
        {
            bytes = new byte[] { (bool)(object)en ? (byte)0x01 : (byte)0x00 };
        }
        else
        {
            throw new NotImplementedException(en.GetType().Name);
        }
        return BitConverter.IsLittleEndian && endianness == Endianness.Little ? bytes : bytes.Reverse().ToArray();
    }

    public static T CastBytes<T>(byte[] bytes, Endianness endianness = Endianness.Little)
    {
        bytes = BitConverter.IsLittleEndian && endianness == Endianness.Little ? bytes : bytes.Reverse().ToArray();

        Type type = typeof(T);
        if (type.IsEnum)
        {
            type = Enum.GetUnderlyingType(type);
        }

        if (type == typeof(byte[]))
        {
            return (T)(object)bytes;
        }
        else if (type == typeof(byte))
        {
            return (T)(object)bytes[0];
        }
        else if (type == typeof(sbyte))
        {
            return (T)(object)unchecked((sbyte)bytes[0]);
        }
        else if (type == typeof(short))
        {
            return (T)(object)BitConverter.ToInt16(bytes, 0);
        }
        else if (type == typeof(ushort))
        {
            return (T)(object)BitConverter.ToUInt16(bytes, 0);
        }
        else if (type == typeof(uint))
        {
            return (T)(object)BitConverter.ToUInt32(bytes, 0);
        }
        else if (type == typeof(int))
        {
            return (T)(object)BitConverter.ToInt32(bytes, 0);
        }
        else if (type == typeof(float))
        {
            return (T)(object)BitConverter.ToSingle(bytes, 0);
        }
        else if (type == typeof(bool))
        {
            return (T)(object)(bytes[0] > 0);
        }
        else
        {
            throw new NotImplementedException();
        }
    }
}