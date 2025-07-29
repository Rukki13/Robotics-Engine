using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

using UnityEngine;


namespace FanucRemoteLib
{
    public class FanucConnection
    {
        private readonly IPAddress _robotIp;
        private readonly Encoding _enc = Encoding.ASCII;
        private readonly byte[] _buffer = new byte[1024];
        private Socket commandClient;

        private Task receiveTask = null;
        private CancellationTokenSource receiveCancel = null;
        private readonly TimeSpan receiveTaskWait = TimeSpan.FromMilliseconds(1);
        private readonly string receiveTaskName = "Receive";

        Queue<Dictionary<string, object>> answerBuffer = new Queue<Dictionary<string, object>>();
        //Dictionary<string, object> answerBuffer = null;
        string partial = string.Empty;

        public FanucConnection(IPAddress robotIp)
        {
            _robotIp = robotIp;
            commandClient = null;
        }

        public bool Connect()
        {
            try
            {
                Socket connectionClient;
                IPEndPoint iPEndPoint = new IPEndPoint(_robotIp, 16001);
                connectionClient = new Socket(iPEndPoint.AddressFamily, SocketType.Stream, ProtocolType.Tcp);

                Debug.Log($"Trying to connect to robot");

                connectionClient.Connect(iPEndPoint);

                connectionClient.Send(_enc.GetBytes("{\"Communication\": \"FRC_Connect\"} \r\n"));
                int received = connectionClient.Receive(_buffer);

                if (received > 0)
                {
                    string answerJson = _enc.GetString(_buffer, 0, received);
                    Dictionary<string, object> answerDict = JsonConvert.DeserializeObject<Dictionary<string, object>>(answerJson);

                    if (answerDict != null)
                    {
                        object errorIdJson = answerDict["ErrorID"];
                        object commandPortJson = answerDict["PortNumber"];

                        if ((long)errorIdJson == 0)
                        {
                            int commandPort = (int)(long)commandPortJson;
                            IPEndPoint commandIpEndPoint = new IPEndPoint(_robotIp, commandPort);
                            commandClient = new Socket(commandIpEndPoint.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
                            commandClient.Connect(commandIpEndPoint);

                            StartReceiveTask();

                            connectionClient.Close();

                            Debug.Log($"Connection successful. Commands are sent to port {commandPort}.");

                            return true;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"Connection error: {ex}");
            }

            Debug.LogError($"Could not establish connection to robot.");

            return false;
        }

        private void StartReceiveTask()
        {
            receiveCancel = new CancellationTokenSource();
            CancellationToken token = receiveCancel.Token;

            receiveTask = Task.Run(async () =>
            {
                Debug.Log($"Starting {receiveTaskName} task");

                while (!token.IsCancellationRequested)
                {
                    if (commandClient != null)
                    {
                        int received = commandClient.Receive(_buffer);
                        if (received > 0)
                        {
                            string answer = _enc.GetString(_buffer, 0, received);
                            //Debug.Log($"Got: {answer}");

                            string[] splitJson = answer.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);

                            int idx = 0;
                            bool partialUsed = false;
                            if (!string.IsNullOrEmpty(partial))
                            {
                                try
                                {
                                    Dictionary<string, object> dict = JsonConvert.DeserializeObject<Dictionary<string, object>>(partial + splitJson[idx]);

                                    if (dict != null)
                                    {
                                        answerBuffer.Enqueue(dict);
                                        //answerBuffer = dict;
                                    }
                                    else
                                    {
                                        Debug.LogError($"Oh no: {answer}");
                                    }
                                }
                                catch (Exception ex)
                                {
                                    Debug.LogError($"Problem deserializing \"{answer}\" (\"{partial + splitJson[idx]}\") -- {ex}");
                                }

                                partial = string.Empty;
                                partialUsed = true;
                                idx++;
                            }

                            for (; idx < splitJson.Length - 2; idx++)
                            {
                                try
                                {
                                    Dictionary<string, object> dict = JsonConvert.DeserializeObject<Dictionary<string, object>>(splitJson[idx]);

                                    if (dict != null)
                                    {
                                        answerBuffer.Enqueue(dict);
                                        //answerBuffer = dict;
                                    }
                                    else
                                    {
                                        Debug.LogError($"Oh no: {answer}");
                                    }
                                }
                                catch (Exception ex)
                                {
                                    Debug.LogError($"Problem deserializing \"{answer}\" (\"{splitJson[idx]}\") -- {ex}");
                                }
                            }

                            string last = splitJson.Last().Trim();
                            if (last.StartsWith('{') && !last.EndsWith('}') && !(partialUsed && splitJson.Length == 1))
                            {
                                partial = last;
                            }
                            else
                            {
                                try
                                {
                                    Dictionary<string, object> dict = JsonConvert.DeserializeObject<Dictionary<string, object>>(last);

                                    if (dict != null)
                                    {
                                        answerBuffer.Enqueue(dict);
                                        //answerBuffer = dict;
                                    }
                                    else
                                    {
                                        Debug.LogError($"Oh no: {answer}");
                                    }
                                }
                                catch (Exception ex)
                                {
                                    Debug.LogError($"Problem deserializing \"{answer}\" (\"{last}\") -- {ex}");
                                }
                            }
                        }
                    }
                    await Task.Delay(receiveTaskWait);
                }

                Debug.Log($"Stopped {receiveTaskName} task");
            }, token);
        }

        private void StopReceiveTask()
        {
            receiveCancel?.Cancel();

            if (receiveTask != null)
            {
                bool success = receiveTask.Wait(System.TimeSpan.FromMilliseconds(2000));
                if (!success)
                {
                    Debug.LogError($"{receiveTaskName} task did not finish.");
                }
                receiveTask = null;
            }

            receiveCancel?.Dispose();
            receiveCancel = null;
        }

        public Dictionary<string, object> SendCommand(string command, Dictionary<string, object> additionalArgs = null, bool wait = true)
        {
            return SendMsg("Command", command, additionalArgs, wait);
        }

        public Dictionary<string, object> SendInstruction(string instruction, Dictionary<string, object> additionalArgs = null, bool wait = true)
        {
            Debug.Log("Fanuc SendInstruction " + instruction);
            return SendMsg("Instruction", instruction, additionalArgs, wait);
        }
        public static bool cancel;
        private Dictionary<string, object> SendMsg(string msgType, string command,  Dictionary<string, object> additionalArgs = null, bool wait = true)
        {
            cancel = false;
            if (commandClient != null)
            {
                StringBuilder msg = new StringBuilder();
                msg.Append("{");
                msg.Append($"\"{msgType}\": \"{command}\"");

                if (additionalArgs != null)
                {
                    foreach (string additionalArg in additionalArgs.Keys)
                    {
                        object theArg = additionalArgs[additionalArg];
                        if (theArg is JsonStringProvider jsp)
                        {
                            msg.Append($", \"{additionalArg}\": {jsp.GetJsonString()}");
                        }
                        else if (theArg is string)
                        {
                            msg.Append($", \"{additionalArg}\": \"{theArg}\"");
                        }
                        else
                        {
                            msg.Append($", \"{additionalArg}\": {theArg}");
                        }
                    }
                }

                msg.Append("} \r\n");

                //string msg = $"{{\"Command\": \"{command}\" }} \r\n";
                //Debug.Log($"Sending command: {msg.ToString().Trim()}");

                commandClient.Send(_enc.GetBytes(msg.ToString()));
                if (wait)
                {
                    while (!HasAnswer() && !cancel)
                    {
                        Thread.Sleep(10);
                    }

                    List<Dictionary<string, object>> discarded = new List<Dictionary<string, object>>();
                    DateTime start = DateTime.Now;
                    while (DateTime.Now - start < TimeSpan.FromSeconds(10))
                    {
                        Dictionary<string, object> ans = GetAnswer();
                        if (ans != null)
                        {
                            if (ans.ContainsKey(msgType) && ans[msgType].ToString() == command)
                            {
                                foreach (var disc in discarded)
                                {
                                    answerBuffer.Enqueue(disc);
                                }
                                return ans;
                            }
                            else
                            {
                                discarded.Add(ans);
                                Debug.Log($"Wrong message: {string.Join(" ", ans)}");
                            }
                        }
                    }

                    foreach (var disc in discarded)
                    {
                        answerBuffer.Enqueue(disc);
                    }
                }
            }

            return null;
        }

        public Dictionary<string, object> GetAnswer()
        {
            if (answerBuffer.Count > 0)
            {
                return answerBuffer.Dequeue();
            }
            else
            {
                return null;
            }

            //Dictionary<string, object> ans = new Dictionary<string, object>(answerBuffer);
            //answerBuffer = null;
            //return ans;
        }

        public bool HasAnswer()
        {
            return answerBuffer.Count > 0;
            //return answerBuffer != null;
        }

        //public Dictionary<string, object> SendAny(string any)
        //{
        //    if (commandClient != null)
        //    {
        //        string msg = $"{any} \r\n";
        //        //Debug.Log($"Sending command: {msg.Trim()}");

        //        commandClient.Send(_enc.GetBytes(msg));
        //        int received = commandClient.Receive(_buffer);
        //        if (received > 0)
        //        {
        //            string answerJson = _enc.GetString(_buffer, 0, received);
        //            return JsonSerializer.Deserialize<Dictionary<string, object>>(answerJson);
        //            //Debug.Log($"Command response: {answerJson.Trim()}");
        //        }
        //    }

        //    return null;
        //}

        public void Disconnect()
        {
            if (commandClient != null)
            {
                commandClient.Send(_enc.GetBytes("{\"Communication\": \"FRC_Disconnect\"} \r\n"));
                //int received = commandClient.Receive(_buffer);
                //if (received > 0)
                //{
                //    string answerJson = _enc.GetString(_buffer, 0, received);
                //    Debug.Log($"Disconnect response: {answerJson}");
                //}

                //while (answerBuffer.Count == 0)
                //{
                //    Thread.Sleep(10);
                //}

                while (answerBuffer.Count == 0)
                {
                    Thread.Sleep(10);
                }

                Dictionary<string, object> ans = GetAnswer();
                Debug.Log($"Disconnect response: {string.Join(" ", ans)}");
                Debug.Log($"Messages left in buffer: {string.Join(" ", answerBuffer)}");

                StopReceiveTask();

                try
                {
                    commandClient.Close();
                }
                catch { }

                commandClient = null;
            }
        }

        public struct CartesianPosition
        {
            public static string ConfigurationKey = "Configuration";
            public static string PositionKey = "Position";

            public static string UToolNumberKey = "UToolNumber";
            public static string UFrameNumberKey = "UFrameNumber";
            public static string FrontKey = "Front";
            public static string UpKey = "Up";
            public static string LeftKey = "Left";
            public static string FlipKey = "Flip";
            public static string Turn4Key = "Turn4";
            public static string Turn5Key = "Turn5";
            public static string Turn6Key = "Turn6";

            public static string XKey = "X";
            public static string YKey = "Y";
            public static string ZKey = "Z";
            public static string WKey = "W";
            public static string PKey = "P";
            public static string RKey = "R";
            public static string Ext1Key = "Ext1";
            public static string Ext2Key = "Ext2";
            public static string Ext3Key = "Ext3";

            public Configuration configuration;
            public Position position;

            public CartesianPosition(Dictionary<string, object> dict)
            {
                configuration = new Configuration();
                position = new Position();

                if (dict.ContainsKey(ConfigurationKey) && dict.ContainsKey(PositionKey))
                {
                    try
                    {
                        object configurationJson = dict[ConfigurationKey];
                        object positionJson = dict[PositionKey];

                        configuration.uToolNumber = (sbyte)(configurationJson as JObject)[UToolNumberKey];
                        configuration.uFrameNumber = (sbyte)(configurationJson as JObject)[UFrameNumberKey];
                        configuration.front = (sbyte)(configurationJson as JObject)[FrontKey];
                        configuration.up = (sbyte)(configurationJson as JObject)[UpKey];
                        configuration.left = (sbyte)(configurationJson as JObject)[LeftKey];
                        configuration.flip = (sbyte)(configurationJson as JObject)[FlipKey];
                        configuration.turn4 = (sbyte)(configurationJson as JObject)[Turn4Key];
                        configuration.turn5 = (sbyte)(configurationJson as JObject)[Turn5Key];
                        configuration.turn6 = (sbyte)(configurationJson as JObject)[Turn6Key];
                        position.x = (float)(positionJson as JObject)[XKey];
                        position.y = (float)(positionJson as JObject)[YKey];
                        position.z = (float)(positionJson as JObject)[ZKey];
                        position.w = (float)(positionJson as JObject)[WKey];
                        position.p = (float)(positionJson as JObject)[PKey];
                        position.r = (float)(positionJson as JObject)[RKey];
                        position.ext1 = (float)(positionJson as JObject)[Ext1Key];
                        position.ext2 = (float)(positionJson as JObject)[Ext2Key];
                        position.ext3 = (float)(positionJson as JObject)[Ext3Key];
                    }
                    catch (Exception ex)
                    {
                        Debug.Log($"Cartesian position dict problem: {ex}");
                    }
                }
                else
                {
                    Debug.Log($"Not a cartesian position dict: {string.Join(" ", dict)}");
                }
            }

            public override readonly string ToString()
            {
                return $"{position}\n{configuration}";
            }
        }

        public interface JsonStringProvider
        {
            string GetJsonString();
        }

        public struct Configuration : JsonStringProvider
        {
            public sbyte uToolNumber;
            public sbyte uFrameNumber;
            public sbyte front;
            public sbyte up;
            public sbyte left;
            public sbyte flip;
            public sbyte turn4;
            public sbyte turn5;
            public sbyte turn6;

            public override string ToString()
            {
                return $"" +
                    $"UToolNumber: {uToolNumber,2} UFrameNumber: {uFrameNumber,2} Front: {front,2}\n" +
                    $"         Up: {up,2}         Left: {left,2}  Flip: {flip,2}\n" +
                    $"      Turn4: {turn4,2}        Turn5: {turn5,2} Turn6: {turn6,2}" +
                    $"";
            }

            public readonly string GetJsonString()
            {
                return "{" +
                    $"\"UToolNumber\": {uToolNumber}, " +
                    $"\"UFrameNumber\": {uFrameNumber}, " +
                    $"\"Front\": {front}, " +
                    $"\"Up\": {up}, " +
                    $"\"Left\": {left}, " +
                    $"\"Flip\": {flip}, " +
                    $"\"Turn4\": {turn4}, " +
                    $"\"Turn5\": {turn5}, " +
                    $"\"Turn6\": {turn6} " +
                    "}";
            }
        }

        public struct Position : JsonStringProvider
        {
            public float x;
            public float y;
            public float z;
            public float w;
            public float p;
            public float r;
            public float ext1;
            public float ext2;
            public float ext3;

            public override readonly string ToString()
            {
                return $"" +
                    $" X: {x,8:F3}" + "  " +
                    $" Y: {y,8:F3}" + "  " +
                    $" Z: {z,8:F3}" + "\n" +
                    $" W: {w,8:F3}" + "  " +
                    $" P: {p,8:F3}" + "  " +
                    $" R: {r,8:F3}" + "\n" +
                    $"E1: {ext1,8:F3}" + "  " +
                    $"E2: {ext2,8:F3}" + "  " +
                    $"E3: {ext3,8:F3}" +
                    $"";
            }

            public readonly string GetJsonString()
            {
                return "{" +
                    $"\"X\": {x.ToString("F3", System.Globalization.CultureInfo.InvariantCulture)}, " +
                    $"\"Y\": {y.ToString("F3", System.Globalization.CultureInfo.InvariantCulture)}, " +
                    $"\"Z\": {z.ToString("F3", System.Globalization.CultureInfo.InvariantCulture)}, " +
                    $"\"W\": {w.ToString("F3", System.Globalization.CultureInfo.InvariantCulture)}, " +
                    $"\"P\": {p.ToString("F3", System.Globalization.CultureInfo.InvariantCulture)}, " +
                    $"\"R\": {r.ToString("F3", System.Globalization.CultureInfo.InvariantCulture)}, " +
                    $"\"Ext1\": {ext1.ToString("F3", System.Globalization.CultureInfo.InvariantCulture)}, " +
                    $"\"Ext2\": {ext2.ToString("F3", System.Globalization.CultureInfo.InvariantCulture)}, " +
                    $"\"Ext3\": {ext3.ToString("F3", System.Globalization.CultureInfo.InvariantCulture)}  " +
                    "}";
            }
        }
    }
}
