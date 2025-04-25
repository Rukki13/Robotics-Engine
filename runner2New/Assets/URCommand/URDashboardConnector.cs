using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using System.Net.Sockets;
using System.Threading.Tasks;
using Renci.SshNet;
using System.IO;
using System;
using System.Linq;
using System.Threading;

public class URDashboardConnector : MonoBehaviour {
    public string robotIP;
    private bool connected = false;
    private bool stop = false;
    private TcpClient client;
    byte[] recvBuf = new byte[1024];
    private bool programIsRunning = false;

    public List<string> URPrograms { get; private set; } = new List<string>();

    public static URDashboardConnector main = null;

    private void Start() {
        
        
    }
    bool wantsQuit;
    private void Awake() {
        if (main == null) {
            main = this;
        }
    }
    /*
    private object scriptLock = new object();

    public IEnumerator RunScript(string script, string name, System.Action<bool> callback = null) {


        script = @$"
def {name}():
    {script.Replace("\n", "\n    ")}
end
";

        Debug.Log("Run Script: " +  script);
        bool ok = false;
        bool done = false;
        stop = false;
        programIsRunning = true;
        Task poseTask = Task.Run(() => {
            lock (scriptLock) {
                for (int i = 0; i < 3; i++) {
                    try {

                        TcpClient scriptClient = new System.Net.Sockets.TcpClient(robotIP, 30002);
                        scriptClient.SendTimeout = 2000;
                        scriptClient.ReceiveTimeout = 2000;
                        NetworkStream s = scriptClient.GetStream();

                        StreamWriter sw = new StreamWriter(s);
                        sw.AutoFlush = true;

                        sw.WriteLine(script);

                        s.Close();
                        scriptClient.Close();


                        ConnectToUR(robotIP);
                        ok = connected;
                       

                        if (connected) {

                            if (ok) {
                                System.Threading.Thread.Sleep(1000);
                                while (CheckProgramRuninnig()) {
                                    if (stop)
                                        break;
                                    System.Threading.Thread.Sleep(1);
                                }
                            }

                            DisconnectFromUR();
                            programIsRunning = false;
                        }
                        done = true;

                    } catch (Exception e) {
                        Debug.Log("Could not connect to UR detail: " + e);
                        connected = false;
                    }
                }

            }
        });

        while (!done) {
            yield return new WaitForSeconds(0.1f);
        }
       

        callback?.Invoke(ok);

        
    }*/


    public IEnumerator RunScript(string program, string name, System.Action<bool> result = null) {
        string tempUrProgramName = "tempScript.script";
        bool saved = false;
        program += "\nsync()";
        SaveScript(tempUrProgramName, program, (success) => saved = success);
        yield return new WaitUntil(() => saved);

        yield return RunURProgram("PlayTempScript.urp", result);
    }
    Thread runThread;
    public IEnumerator RunURProgram(string t_programName, System.Action<bool> result = null) {
        bool ok = false;
        bool done = false;
        stop = false;
        if (!programIsRunning) {
            programIsRunning = true;
            runThread = new Thread(() => {
                while (!wantsQuit && !stop) {
                    ConnectToUR(robotIP);
                    ok = connected;
                    if (connected) {
                        ok = LoadProgramInUR(t_programName);
                        if (ok) {
                            ok = PlayLoadedProgram();
                        }

                        if (ok) {
                            System.Threading.Thread.Sleep(1000);
                            while (CheckProgramRuninnig()) {
                                if (stop)
                                    break;
                                System.Threading.Thread.Sleep(1);
                            }
                        } else {
                            DisconnectFromUR();
                            continue;
                        }

                        DisconnectFromUR();
                        programIsRunning = false;

                        done = true;
                        break;
                    }
                    Thread.Sleep(100);
                }
            });
            runThread.Start();
            yield return new WaitUntil(() => done);

        } else {
            Debug.LogError("we could not another process for UR until the old one is not done yet");
        }

        result?.Invoke(ok);
    }

    public void GetProgramList() {
        string t_path = Application.persistentDataPath + "/URPrograms";
        Task poseTask = Task.Run(() => {
            while (!wantsQuit) {
                try {

                    ScpClient scpclient = new ScpClient(robotIP, "root", "easybot");
                    scpclient.Connect();

                   //if (Directory.Exists(t_path)) {
                   //    Directory.Delete(t_path, true);
                   //}
                    var directory = Directory.CreateDirectory(t_path);

                    scpclient.Download("/programs/", directory);

                    scpclient.Disconnect();

                    var files = directory.GetFiles("*.urp", SearchOption.AllDirectories);

                    URPrograms.Clear();
                    foreach (var f in files) {
                        URPrograms.Add(f.Name);
                    }

                } catch (Exception e) {
                    Debug.Log("Error GetProgramList: " + e);

                }
                System.Threading.Thread.Sleep(60000);
            }

        });

    }
    private Thread safeThread;
    private void SaveScript(string programName, string urScript, Action<bool> success) {
       
        string t_path = Application.persistentDataPath + "/URPrograms";
        safeThread = new Thread(delegate(){
            while (!wantsQuit) {
                ScpClient scpclient = null;
                try {
                    var directory = Directory.CreateDirectory(t_path);
                    string progPath = System.IO.Path.Combine(t_path, programName);
                    File.WriteAllText(progPath, urScript);
                    File.WriteAllText(progPath + ".verify", "");

                    FileInfo fileInfo = new FileInfo(progPath);
                    scpclient = new ScpClient(robotIP, "root", "easybot");
                    scpclient.Connect();

                    scpclient.Upload(fileInfo, "/programs/"+ programName);
                    Thread.Sleep(10);
                    scpclient.Download("/programs/"+ programName, new FileInfo(progPath + ".verify"));
                    scpclient.Disconnect();
                    Thread.Sleep(10);
                    string verifyScript = File.ReadAllText(progPath + ".verify");
                    bool verified = verifyScript == urScript;
                    if (!verified) {
                        throw new Exception("Verification of script failed!");
                    }
                    Debug.Log("Saved UrProgram " + programName);
                    success(true);
                    break;
                } catch (Exception e) {
                    Debug.LogException(e);
                    Debug.LogError("Error GetProgramList: " + e);
                } finally {
                    try {
                        scpclient?.Disconnect();
                    } catch (Exception e) {
                        Debug.LogException(e);
                    }
                }
                System.Threading.Thread.Sleep(1000);
            }

        });
        safeThread.Start();

    }

    

    public void ConnectToUR(string t_robotIP) {
        try {
            if (client != null) {
                DisconnectFromUR();
            }
            robotIP = t_robotIP;
            client = new TcpClient(robotIP, 29999);
            connected = true;
            client.SendTimeout = 2000;
            client.ReceiveTimeout = 2000;
            ReceiveResponse();
        } catch (Exception e) {
            Debug.LogError("Could not connect to UR detail: " + e);
            connected = false;
        }
    }

    private void OnApplicationQuit() {
        wantsQuit = true;
        stop = true;
        DisconnectFromUR();
    }

    public void DisconnectFromUR() {
        //if (connected)
        {
            try {
                client.Client.Send(System.Text.Encoding.ASCII.GetBytes("Quit\n"));
                ReceiveResponse();
            } catch (System.Exception e) { Debug.LogError("Error while quitting: " + e.Message); connected = false; }

            try {
                client.Close();
            } catch (System.Exception e) { Debug.LogError("Error while closing socket: " + e.Message); connected = false; }
            connected = false;
            client = null;
        }
    }

    public bool LoadProgramInUR(string urProgramName) {
        try {
            SendMessageToDashboardServer("Load " + urProgramName + "\n");
            string response = ReceiveResponse();
            if (response.ToLower().Contains($"loading program:")) {
                return true;
            } else {
                Debug.LogError($"UR program failed, error: {response}");
                return false;
            }
        } catch (Exception e) {
            Debug.LogError("Error in LoadingProgramInUR e:" + e);
            return false;
        }

    }

    public bool PlayLoadedProgram() {
        try {
            SendMessageToDashboardServer("Play\n");
            string response = ReceiveResponse();
            
            if (response.ToLower().Contains("starting program")) {
                return true;
            } else {
                Debug.LogError($"Could Play UR program e: {response}");
                return false;
            }
        } catch (Exception e) {
            Debug.LogError("Error in PlayLoadedProgram e:" + e);
            return false;
        }

    }
    public bool CheckProgramRuninnig() {
        try {
            SendMessageToDashboardServer("Running\n");
            string result = ReceiveResponse();
            if (result.ToLower().Contains("false"))
                return false;
            else
                return true;
        } catch (Exception e) {
            // when we dont know the program is running or not, we return true to avoid bad stuff
            Debug.Log("Error in CheckProgramRuninnig e:" + e);
            return true;
        }
    }

    public bool PauseURProgram() {
        try {
            SendMessageToDashboardServer("pause\n");
            string result = ReceiveResponse();
            if (result.ToLower().Contains("pausing program"))
                return true;
            else
                return false;
        } catch (Exception e) {
            Debug.Log("Error in PauseURProgram e: " + e);
            return false;
        }
    }

    public bool StopURProgram() {
        try {
            stop = true;
            SendMessageToDashboardServer("stop\n");
            string result = ReceiveResponse();
            if (result.ToLower().Contains("stopped"))
                return true;
            else
                return false;
        } catch (Exception e) {
            Debug.Log("Error in StopURProgram e: " + e);
            return false;
        }
    }


    private void SendMessageToDashboardServer(string message) {
        try {
            client.Client.Send(System.Text.Encoding.UTF8.GetBytes(message));
        } catch (Exception e) {
            Debug.Log("Error in sending message to UR: " + e);
        }

    }
    

    private string ReceiveResponse() {
        string received = "";
        try {
            int readbytes = client.Client.Receive(recvBuf);
            string complete = System.Text.Encoding.UTF8.GetString(recvBuf);
            received = complete.Remove(readbytes);
            Debug.Log($"Message from UR {received}");
        } catch (Exception e) {
            Debug.Log("Error in ReceiveResponse detail: " + e);
        }
        return received;
    }
}
