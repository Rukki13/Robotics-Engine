using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Net.Sockets;
using System.Text.RegularExpressions;
using System.Text;
using System.Threading;
using UnityEngine;
using System.Linq;

public class ConveyorTruIOModule : ConveyorModule
{
#if ROBOT

    public TruIOClient client;
    public bool smallBoxes;
    [System.Serializable]
    public class TruIOClient {
        public string name;
        public string ip;
        public int port;
        public bool[] inputs = new bool[8];
        public bool[] outputs = new bool[8];

        public float updateFrequency;


        Thread updateThread;
        public void StartClient() {
            QuitClient();
            updateThread = new Thread(UpdateClient);
            updateThread.Start();
        }

        void UpdateClient() {

            while (true) {
                try {
                    using (TcpClient client = new TcpClient(ip, port)) {
                        client.ReceiveTimeout = 3000;
                        client.SendTimeout = 3000;
                       
                        using (StreamReader reader = new StreamReader(client.GetStream(), Encoding.ASCII)) {
                            using (StreamWriter writer = new StreamWriter(client.GetStream(), Encoding.ASCII)) {

                                while (client.Connected) {

                                    string outputsString = string.Join("", outputs.Select(val => val ? "1" : "0").Reverse());

                                    //Debug.Log("set_out " + outputsString);
                                    writer.WriteLine("set_out " + outputsString);
                                    writer.Flush();
                                    var response = reader.ReadLine();
                                    //Debug.Log("response: '" + Regex.Escape(response) + "'");
                                    if (response == "set_out success") {
                                    } else {
                                        Debug.LogError("Something whent wrong while receiving from " + name + " (set_out) received " + response);
                                    }

                                    //Debug.Log("read_in ");
                                    writer.WriteLine("read_in ");
                                    writer.Flush();
                                    response = reader.ReadLine();
                                    //Debug.Log("response: '" + Regex.Escape(response) + "'");
                                    
                                    if (response.StartsWith("read_in")) {
                                        string values = response.Substring(response.LastIndexOf(' ') + 1);
                                        if (values.Length == 8) {
                                            inputs = values.Select(val => val == '1' ? true : false).Reverse().ToArray();
                                            //Debug.Log(values);

                                        } else {
                                            Debug.LogError("Something whent wrong while receiving from " + name + " (set_out) received " + response);
                                        }
                                    } else {
                                        Debug.LogError("Something whent wrong while receiving from " + name + " (set_out) received " + response);
                                    }
                                    Thread.Sleep((int)(updateFrequency * 1000));

                                }
                            }
                        }
                    }
                } catch (Exception e) {
                    Debug.LogException(e);
                } finally {
                    Thread.Sleep(1000);
                }
            }

        }

        public void QuitClient() {
            updateThread?.Abort();
        }

    }

    public bool saveConfigs;
    protected void Start() {
        base.Start();

        client = JsonUtility.FromJson<TruIOClient>(File.ReadAllText(Application.persistentDataPath + "/Config_" + id + ".json"));
        client.name = id;
        client.outputs = new bool[8];
        client.inputs = new bool[8];
        
        client.StartClient();
    }

    protected void Update() {
        if (saveConfigs) {
            saveConfigs = false;
            File.WriteAllText(Application.persistentDataPath + "/Config_" + id + ".json", JsonUtility.ToJson(client));
        }
    }

    public bool frontObstacle { get { return !client.inputs[3]; } }
    public bool backObstacle { get { return !client.inputs[5]; } }

    public enum ConveyorSpeed {
        Out,
        Zero,
        In,
    }
    public bool barrier { set { client.outputs[6] = !value; } }

    public ConveyorSpeed frontConveyor { set { 
            switch (value) {
                case ConveyorSpeed.Out:
                    client.outputs[2] = true;
                    client.outputs[3] = true;
                    break;
                case ConveyorSpeed.Zero:
                    client.outputs[2] = false;
                    client.outputs[3] = false;
                    break;
                case ConveyorSpeed.In:
                    client.outputs[2] = true;
                    client.outputs[3] = false;
                    break;
            }
        } 
    }
    public ConveyorSpeed backConveyor {
        set {
            switch (value) {
                case ConveyorSpeed.Out:
                    client.outputs[0] = true;
                    client.outputs[1] = true;
                    break;
                case ConveyorSpeed.Zero:
                    client.outputs[0] = false;
                    client.outputs[1] = false;
                    break;
                case ConveyorSpeed.In:
                    client.outputs[0] = true;
                    client.outputs[1] = false;
                    break;
            }
        }
    }


    public override IEnumerator BarrierUp(Mission context = null) {
        barrier = true;
        yield return new WaitForSecondsRealtime(2);
    }

    public override IEnumerator BarrierDown(Mission context = null) {
        barrier = false;
        yield return new WaitForSecondsRealtime(2);
    }
    public override IEnumerator HandshakeIn(Mission context = null) {
        //while(frontObstacle && backObstacle) {
        //    yield return context.WaitForErrorResolve("Conveyor already full!");
        //}
        //
        ////barrier = false;
        //
        //if (backObstacle && !frontObstacle) {
        //    smallBoxes = true;
        //} else {
        //    smallBoxes = false;
        //}
        //
        //if (smallBoxes) {
        //    if (!frontObstacle) {
        //        frontConveyor = ConveyorSpeed.In;
        //        while (!frontObstacle) {
        //            yield return new WaitForEndOfFrame();
        //        }
        //        frontConveyor = ConveyorSpeed.Zero;
        //    }
        //} else {
        //    frontConveyor = ConveyorSpeed.In;
        //    backConveyor = ConveyorSpeed.In;
        //    while (!backObstacle) {
        //        yield return new WaitForEndOfFrame();
        //    }
        //    frontConveyor = ConveyorSpeed.Zero;
        //    backConveyor = ConveyorSpeed.Zero;
        //}
        ////barrier = true;
        //yield return null;

        frontConveyor = ConveyorSpeed.In;
        backConveyor = ConveyorSpeed.In;
        var sw = System.Diagnostics.Stopwatch.StartNew();
        while (!frontObstacle) {
            if(backObstacle) {
                backConveyor = ConveyorSpeed.Zero;
            }
            yield return new WaitForEndOfFrame();
        }
        while (frontObstacle) {
            if (backObstacle) {
                backConveyor = ConveyorSpeed.Zero;
            }
            yield return new WaitForEndOfFrame();
            
        }

        frontConveyor = ConveyorSpeed.Zero;
        backConveyor = ConveyorSpeed.Zero;
    }




    public override IEnumerator HandshakeOut(Mission context = null) {
        //while (!frontObstacle && !backObstacle) {
        //    yield return context.WaitForErrorResolve("Conveyor empty!");
        //}
        // barrier = false;
        //yield return new WaitForSeconds(2);
        //bool frontOnly = false;
        //if (smallBoxes && frontObstacle) {
        //    frontOnly = true;
        //}
        //if (frontOnly) {
        //    frontConveyor = ConveyorSpeed.Out;
        //    yield return new WaitForSeconds(3);
        //    while (frontObstacle) {
        //        yield return new WaitForEndOfFrame();
        //    }
        //    yield return new WaitForSeconds(1);
        //    frontConveyor = ConveyorSpeed.Zero;
        //} else {
        //    frontConveyor = ConveyorSpeed.Out;
        //    backConveyor = ConveyorSpeed.Out;
        //    yield return new WaitForSeconds(3);
        //    while (frontObstacle) {
        //        yield return new WaitForEndOfFrame();
        //    }
        //    yield return new WaitForSeconds(1);
        //    frontConveyor = ConveyorSpeed.Zero;
        //    backConveyor = ConveyorSpeed.Zero;
        //}
        //barrier = true;

        frontConveyor = ConveyorSpeed.Out;
        backConveyor = ConveyorSpeed.Out;
        var sw = System.Diagnostics.Stopwatch.StartNew();
        while (!frontObstacle) {
            yield return new WaitForEndOfFrame();
        }
        while (frontObstacle) {
            yield return new WaitForEndOfFrame();
        }

        frontConveyor = ConveyorSpeed.Zero;
        backConveyor = ConveyorSpeed.Zero;

    }

    public override void OnStop() {
        base.OnStop();
        frontConveyor = ConveyorSpeed.Zero;
        backConveyor = ConveyorSpeed.Zero;
        barrier = false;
    }
    private void OnApplicationQuit() {
        client.QuitClient();
    }

   
#endif
}
