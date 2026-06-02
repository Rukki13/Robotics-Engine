using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace TruOS.Features.Hardware.UniversalRobots
{
    public class UrVariableConnection
    {
        private static UrVariableConnection instance = null;

        public bool Connected { get; private set; } = false;

        private Dictionary<IPAddress, UrInformation> urInformations = new();

        private readonly int robotPort;
        private readonly IPAddress serverIp;

        private Socket listener = null;
        private Task connectionTask = null;
        private CancellationTokenSource connectionCancel = new CancellationTokenSource();

        private const string idxSep = "&#";
        private const string msgSep = "!#";
        private const string blockEndMark = "$##";
        private const string blockStartMark = "##$";
        private const char intTypeMark = 'I';
        private const char strTypeMark = 'S';
        private const char boolTypeMark = 'B';
        private const char floatTypeMark = 'F';

        private const char trueChar = 'T';
        private const char falseChar = 'F';

        private readonly Encoding encoding = Encoding.ASCII;
        private readonly object connectionLock = new();
        private bool connecting = false;

        private UrVariableConnection(IPAddress serverIp = null, int robotPort = 31058)
        {
            if (serverIp == null)
            {
                this.serverIp = IPAddress.Any;
            }
            else
            {
                this.serverIp = serverIp;
            }

            this.robotPort = robotPort;
        }

        public static UrVariableConnection Get()
        {
            instance ??= new();
            return instance;
        }

        public void AddRobotIp(IPAddress robotIp)
        {
            urInformations.Add(robotIp, new UrInformation());
        }

        public bool IntsAvailable(IPAddress robotIp)
        {
            if (urInformations.ContainsKey(robotIp))
            {
                return urInformations[robotIp].receivedInts.Length > 0;
            }
            else { throw new Exception($"Unknown robot IP: {robotIp}"); }
        }
        public bool StringsAvailable(IPAddress robotIp)
        {
            if (urInformations.ContainsKey(robotIp))
            {
                return urInformations[robotIp].receivedStrings.Length > 0;
            }
            else { throw new Exception($"Unknown robot IP: {robotIp}"); }
        }
        public bool BoolsAvailable(IPAddress robotIp)
        {
            if (urInformations.ContainsKey(robotIp))
            {
                return urInformations[robotIp].receivedBools.Length > 0;
            }
            else { throw new Exception($"Unknown robot IP: {robotIp}"); }
        }
        public bool FloatsAvailable(IPAddress robotIp)
        {
            if (urInformations.ContainsKey(robotIp))
            {
                return urInformations[robotIp].receivedFloats.Length > 0;
            }
            else { throw new Exception($"Unknown robot IP: {robotIp}"); }
        }

        public int UrIntCnt(IPAddress robotIp)
        {
            if (urInformations.ContainsKey(robotIp))
            {
                return urInformations[robotIp].receivedInts.Length;
            }
            else { throw new Exception($"Unknown robot IP: {robotIp}"); }
        }

        public int UrStringCnt(IPAddress robotIp)
        {
            if (urInformations.ContainsKey(robotIp))
            {
                return urInformations[robotIp].receivedStrings.Length;
            }
            else { throw new Exception($"Unknown robot IP: {robotIp}"); }
        }

        public int UrBoolCnt(IPAddress robotIp)
        {
            if (urInformations.ContainsKey(robotIp))
            {
                return urInformations[robotIp].receivedBools.Length;
            }
            else { throw new Exception($"Unknown robot IP: {robotIp}"); }
        }

        public int UrFloatCnt(IPAddress robotIp)
        {
            if (urInformations.ContainsKey(robotIp))
            {
                return urInformations[robotIp].receivedFloats.Length;
            }
            else { throw new Exception($"Unknown robot IP: {robotIp}"); }
        }

        public int GetUrInt(IPAddress robotIp, int index)
        {
            if (urInformations.ContainsKey(robotIp))
            {
                return urInformations[robotIp].receivedInts[index];
            }
            else { throw new Exception($"Unknown robot IP: {robotIp}"); }
        }

        public string GetUrString(IPAddress robotIp, int index)
        {
            if (urInformations.ContainsKey(robotIp))
            {
                return urInformations[robotIp].receivedStrings[index];
            }
            else { throw new Exception($"Unknown robot IP: {robotIp}"); }
        }

        public bool GetUrBool(IPAddress robotIp, int index)
        {
            if (urInformations.ContainsKey(robotIp))
            {
                return urInformations[robotIp].receivedBools[index];
            }
            else { throw new Exception($"Unknown robot IP: {robotIp}"); }
        }

        public float GetUrFloat(IPAddress robotIp, int index)
        {
            if (urInformations.ContainsKey(robotIp))
            {
                return urInformations[robotIp].receivedFloats[index];
            }
            else { throw new Exception($"Unknown robot IP: {robotIp}"); }
        }

        public void SetUrInt(IPAddress robotIp, int index, int value)
        {
            if (urInformations.ContainsKey(robotIp))
            {
                lock (urInformations[robotIp].writeLock)
                {
                    urInformations[robotIp].sendInts[index] = value;
                    urInformations[robotIp].intNeedsWrite[index] = true;
                }
            }
            else { throw new Exception($"Unknown robot IP: {robotIp}"); }
        }

        public void SetUrString(IPAddress robotIp, int index, string value)
        {
            if (urInformations.ContainsKey(robotIp))
            {
                lock (urInformations[robotIp].writeLock)
                {
                    urInformations[robotIp].sendStrings[index] = value;
                    urInformations[robotIp].stringNeedsWrite[index] = true;
                }
            }
            else { throw new Exception($"Unknown robot IP: {robotIp}"); }
        }

        public void SetUrBool(IPAddress robotIp, int index, bool value)
        {
            if (urInformations.ContainsKey(robotIp))
            {
                lock (urInformations[robotIp].writeLock)
                {
                    urInformations[robotIp].sendBools[index] = value;
                    urInformations[robotIp].boolNeedsWrite[index] = true;
                }
            }
            else { throw new Exception($"Unknown robot IP: {robotIp}"); }
        }

        public void SetUrFloat(IPAddress robotIp, int index, float value)
        {
            if (urInformations.ContainsKey(robotIp))
            {
                lock (urInformations[robotIp].writeLock)
                {
                    urInformations[robotIp].sendFloats[index] = value;
                    urInformations[robotIp].floatNeedsWrite[index] = true;
                }
            }
            else { throw new Exception($"Unknown robot IP: {robotIp}"); }
        }

        public void OpenConnection()
        {
            lock (connectionLock)
            {
                if (connecting)
                {
                    return;
                }
                connecting = true;
            }

            if (listener == null)
            {
                IPEndPoint endPoint = new(serverIp, robotPort);
                listener = new Socket(endPoint.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
                listener.Bind(endPoint);
                listener.Listen(10);
            }

            CancellationToken token = connectionCancel.Token;
            connectionTask = Task.Run(() =>
            {
                Debug.Log("Starting UR Variables connection");

                Socket client = null;
                try
                {
                    Connected = false;
                    List<Task> serverTasks = new();

                    while (!token.IsCancellationRequested)
                    {
                        client = null;
                        Connected = false;

                        Task<Socket> clientWait;
                        try
                        {
                            Debug.Log($"UR Variables: Waiting for connection on {listener.LocalEndPoint}");
                            clientWait = listener.AcceptAsync();
                            clientWait.Wait(token);
                        }
                        catch (TaskCanceledException)
                        {
                            break;
                        }
                        catch (OperationCanceledException)
                        {
                            break;
                        }

                        if (!token.IsCancellationRequested && clientWait.Result != null)
                        {
                            bool started = false;
                            Task newServerTask = new(() =>
                            {
                                Socket newClient = clientWait.Result;
                                started = true;
                                VariableServer(newClient, token);
                            });
                            serverTasks.Add(newServerTask);
                            newServerTask.Start();
                            while (!token.IsCancellationRequested && !started)
                            {
                                Thread.Sleep(10);
                            }
                        }
                    }

                    Debug.Log("UR Variables: Waiting for all connections to terminate");
                    Task.WaitAll(serverTasks.ToArray());
                    Connected = false;
                }
                catch (Exception ex)
                {
                    Debug.LogError($"UR Variables: UR connection exception: {ex}");
                }
                finally
                {
                    client?.Dispose();
                    lock (connectionLock)
                    {
                        connecting = false;
                    }
                }

                Debug.Log("UR Variables: Stopped UR Variables connection");
            });
        }

        private void VariableServer(Socket client, CancellationToken token)
        {
            IPEndPoint remoteIp = null;
            try
            {
                Debug.Log($"UR Variables: Connection from {client.RemoteEndPoint}");

                UrInformation urInformation;
                if (client.RemoteEndPoint is IPEndPoint ipEnd)
                {
                    if (!urInformations.ContainsKey(ipEnd.Address))
                    {
                        throw new Exception($"Unknown IPEndPoint: {client.RemoteEndPoint}.");
                    }
                    remoteIp = ipEnd;
                    urInformation = urInformations[ipEnd.Address];
                }
                else
                {
                    throw new Exception($"Unexpected remote EndPoint: {client.RemoteEndPoint}.");
                }

                List<UrMsg> urMsgs = new();
                while (!token.IsCancellationRequested)
                {
                    byte[] readBuffer = new byte[1024];
                    StringBuilder input = new(string.Empty);

                    int read = 0;
                    while (!(input.ToString().Contains(blockStartMark) && input.ToString().Contains(blockEndMark)) &&
                            !token.IsCancellationRequested)
                    {
                        read = client.Receive(readBuffer);
                        if (read == 0)
                        {
                            break;
                        }
                        string readStr = encoding.GetString(readBuffer, 0, read);
                        input.Append(readStr);
                    }

                    if (read == 0)
                    {
                        Connected = false;
                        client?.Dispose();
                        break;
                    }

                    if (token.IsCancellationRequested)
                    {
                        break;
                    }

                    string fromUr = input.ToString();
                    // ##$I0&#253!#I1&#0!#S0&#!#S1&#!#S2&#!#S3&#Banana 253!#S4&#!#B0&#False!#B1&#False!#D0&#0!#D1&#0!#$##

                    if (!fromUr.StartsWith(blockStartMark))
                    {
                        Debug.LogError($"UR Variables ({remoteIp.Address}): Received message with content before block start mark: \"{fromUr}\"");
                    }

                    if (!fromUr.EndsWith(blockEndMark))
                    {
                        Debug.LogError($"UR Variables ({remoteIp.Address}): Received message with content after block end mark: \"{fromUr}\"");
                    }

                    int blockStartMarkIdx = fromUr.LastIndexOf(blockStartMark) + blockStartMark.Length;
                    int blockEndMarkIdx = fromUr.LastIndexOf(blockEndMark);
                    fromUr = fromUr[blockStartMarkIdx..blockEndMarkIdx];

                    string[] msgSplit = fromUr.Split(msgSep, StringSplitOptions.RemoveEmptyEntries);

                    urMsgs.Clear();

                    int intCnt = 0;
                    int stringCnt = 0;
                    int boolCnt = 0;
                    int floatCnt = 0;

                    foreach (string msg in msgSplit)
                    {
                        // I0&#253
                        string[] idxSplit = msg.Split(idxSep, StringSplitOptions.RemoveEmptyEntries);
                        UrMsg urMsg;

                        try
                        {
                            if (idxSplit.Length == 2)
                            {
                                urMsg = new(
                                    idxSplit[0][0],   // I
                                    idxSplit[0][1..], // 0
                                    idxSplit[1]       // 253
                                    );
                            }
                            else if (idxSplit.Length == 1)
                            {
                                urMsg = new(
                                    idxSplit[0][0],   // S
                                    idxSplit[0][1..], // 0
                                    ""                // 
                                    );
                            }
                            else
                            {
                                Debug.LogError($"UR Variables ({remoteIp.Address}): Error parsing message: \"{msg}\", part of \"{fromUr}\"");
                                continue;
                            }
                        }
                        catch (IndexOutOfRangeException)
                        {
                            Debug.LogError($"UR Variables ({remoteIp.Address}): Error parsing message: \"{msg}\", part of \"{fromUr}\"");
                            continue;
                        }

                        switch (urMsg.typeChar)
                        {
                            case intTypeMark:
                                intCnt++;
                                break;
                            case strTypeMark:
                                stringCnt++;
                                break;
                            case boolTypeMark:
                                boolCnt++;
                                break;
                            case floatTypeMark:
                                floatCnt++;
                                break;
                            default:
                                throw new ArgumentException($"UR Variables ({remoteIp.Address}): Unknown type char: {urMsg.typeChar}");
                        }

                        urMsgs.Add(urMsg);
                    }

                    // We only initialize these arrays once per connection
                    if (urInformation.receivedInts.Length == 0 && intCnt > 0)
                    {
                        urInformation.receivedInts = new int[intCnt];
                        urInformation.sendInts = new int[intCnt];
                        urInformation.intNeedsWrite = new bool[intCnt];
                        Debug.Log($"UR Variables ({remoteIp.Address}): UR set up for {intCnt} ints.");
                    }

                    if (urInformation.receivedStrings.Length == 0 && stringCnt > 0)
                    {
                        urInformation.receivedStrings = new string[stringCnt];
                        urInformation.sendStrings = new string[stringCnt];
                        urInformation.stringNeedsWrite = new bool[stringCnt];
                        Debug.Log($"UR Variables ({remoteIp.Address}): UR set up for {stringCnt} strings.");
                    }

                    if (urInformation.receivedBools.Length == 0 && boolCnt > 0)
                    {
                        urInformation.receivedBools = new bool[boolCnt];
                        urInformation.sendBools = new bool[boolCnt];
                        urInformation.boolNeedsWrite = new bool[boolCnt];
                        Debug.Log($"UR Variables ({remoteIp.Address}): UR set up for {boolCnt} bools.");
                    }

                    if (urInformation.receivedFloats.Length == 0 && floatCnt > 0)
                    {
                        urInformation.receivedFloats = new float[floatCnt];
                        urInformation.sendFloats = new float[floatCnt];
                        urInformation.floatNeedsWrite = new bool[floatCnt];
                        Debug.Log($"UR Variables ({remoteIp.Address}): UR set up for {floatCnt} floats.");
                    }

                    Connected = true;

                    foreach (UrMsg msg in urMsgs)
                    {
                        try
                        {
                            int idx = int.Parse(msg.indexString);
                            switch (msg.typeChar)
                            {
                                case intTypeMark:
                                    urInformation.receivedInts[idx] = int.Parse(msg.contentString);
                                    break;
                                case strTypeMark:
                                    urInformation.receivedStrings[idx] = msg.contentString;
                                    break;
                                case boolTypeMark:
                                    urInformation.receivedBools[idx] = bool.Parse(msg.contentString);
                                    break;
                                case floatTypeMark:
                                    urInformation.receivedFloats[idx] = float.Parse(msg.contentString);
                                    break;
                            }
                        }
                        catch (FormatException)
                        {
                            Debug.Log($"UR Variables ({remoteIp.Address}): Parsing error in UR variable msg. Type {msg.typeChar} -- Index {msg.indexString} -- Content {msg.contentString}");
                        }
                    }

                    // Sending

                    StringBuilder sb = new(string.Empty);

                    sb.Append(blockStartMark);

                    lock (urInformation.writeLock)
                    {
                        for (int i = 0; i < urInformation.sendInts.Length; i++)
                        {
                            if (urInformation.intNeedsWrite[i])
                            {
                                sb.Append(GetMsgString(urInformation.sendInts[i], i, intTypeMark));
                                urInformation.intNeedsWrite[i] = false;
                            }
                        }

                        for (int i = 0; i < urInformation.sendStrings.Length; i++)
                        {
                            if (urInformation.stringNeedsWrite[i])
                            {
                                sb.Append(GetMsgString(urInformation.sendStrings[i], i, strTypeMark));
                                urInformation.stringNeedsWrite[i] = false;
                            }
                        }

                        for (int i = 0; i < urInformation.sendBools.Length; i++)
                        {
                            if (urInformation.boolNeedsWrite[i])
                            {
                                sb.Append(GetMsgString(urInformation.sendBools[i], i, boolTypeMark));
                                urInformation.boolNeedsWrite[i] = false;
                            }
                        }

                        for (int i = 0; i < urInformation.sendFloats.Length; i++)
                        {
                            if (urInformation.floatNeedsWrite[i])
                            {
                                sb.Append(GetMsgString(urInformation.sendFloats[i], i, floatTypeMark));
                                urInformation.floatNeedsWrite[i] = false;
                            }
                        }
                    }

                    sb.Append(blockEndMark);
                    client.Send(encoding.GetBytes(sb.ToString()));
                }

                Connected = false;
                urInformations[remoteIp.Address].Reset();
                Debug.Log($"UR Variables ({remoteIp.Address}): Connection from {remoteIp} closed");
            }
            catch (Exception ex)
            {
                Connected = false;
                urInformations[remoteIp.Address].Reset();
                Debug.LogError($"UR Variables: Error in connection from {(remoteIp == null ? "" : remoteIp)}: {ex}");
            }
        }

        private string GetMsgString(object msg, int idx, char typeMark)
        {
            StringBuilder sb = new(string.Empty);

            sb.Append(typeMark);
            sb.Append(idx);
            sb.Append(idxSep);
            if (typeMark != boolTypeMark)
            {
                sb.Append(msg.ToString());
            }
            else
            {
                if ((bool)msg)
                {
                    sb.Append(trueChar);
                }
                else
                {
                    sb.Append(falseChar);
                }
            }
            sb.Append(msgSep);
            return sb.ToString();
        }

        public void CloseConnection()
        {
            connectionCancel.Cancel();
            try
            {
                listener?.Dispose();
            }
            catch { }

            TimeSpan waitTime = TimeSpan.FromSeconds(2.0);
            if (connectionTask != null && !connectionTask.Wait(waitTime))
            {
                Debug.LogError($"UR connection task did not terminate after {waitTime.TotalSeconds}s.");
            }
        }

        private readonly struct UrMsg
        {
            readonly public char typeChar;
            readonly public string indexString;
            readonly public string contentString;

            public UrMsg(char typeChar, string indexString, string contentString)
            {
                this.typeChar = typeChar;
                this.indexString = indexString;
                this.contentString = contentString;
            }
        }

        private class UrInformation
        {
            public int[] receivedInts = Array.Empty<int>();
            public string[] receivedStrings = Array.Empty<string>();
            public bool[] receivedBools = Array.Empty<bool>();
            public float[] receivedFloats = Array.Empty<float>();

            public int[] sendInts = Array.Empty<int>();
            public string[] sendStrings = Array.Empty<string>();
            public bool[] sendBools = Array.Empty<bool>();
            public float[] sendFloats = Array.Empty<float>();

            public bool[] intNeedsWrite = Array.Empty<bool>();
            public bool[] stringNeedsWrite = Array.Empty<bool>();
            public bool[] boolNeedsWrite = Array.Empty<bool>();
            public bool[] floatNeedsWrite = Array.Empty<bool>();
            public readonly object writeLock = new();

            public void Reset()
            {
                lock (writeLock)
                {
                    receivedInts = Array.Empty<int>();
                    receivedStrings = Array.Empty<string>();
                    receivedBools = Array.Empty<bool>();
                    receivedFloats = Array.Empty<float>();

                    sendInts = Array.Empty<int>();
                    sendStrings = Array.Empty<string>();
                    sendBools = Array.Empty<bool>();
                    sendFloats = Array.Empty<float>();

                    intNeedsWrite = Array.Empty<bool>();
                    stringNeedsWrite = Array.Empty<bool>();
                    boolNeedsWrite = Array.Empty<bool>();
                    floatNeedsWrite = Array.Empty<bool>();
                }
            }
        }
    }
}