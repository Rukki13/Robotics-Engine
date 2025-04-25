using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

public class StartPythonProcess : MonoBehaviour
{
    public string processName = "Python process";
    public string pythonPath;
    public string pythonScriptPath;
    public List<string> additionalArguments;

    private System.Threading.Thread processThread = null;
    private System.Diagnostics.Process exeProcess = null;

    //private bool processIsRunning = false;

    private void Awake()
    {
        if (!pythonPath.Contains(":/"))
        {
            //
            //pythonPath = Application.dataPath + "/" + pythonPath;
            pythonPath = "python";// ("C:/Users/baeum/AppData/Local/Programs/Python/Python39/python.exe".Replace("/", "\\"));// Path.Combine(Application.streamingAssetsPath, "python", "Kortex", "venvPy", "Scripts", "python.exe");
        }
        if (!pythonScriptPath.Contains(":/"))
        {
            //pythonScriptPath = Path.Combine(Application.dataPath, pythonScriptPath);
            pythonScriptPath = (Application.streamingAssetsPath + "/" + "Server" + "/" + "KortexControl.py").Replace("/", "\\");
        }

        Debug.Log(string.Format("{0}, Python path: {1}", processName, pythonPath));
        Debug.Log(string.Format("{0}, Python script path: {1}", processName, pythonScriptPath));
    }

    private void OnApplicationQuit()
    {
        System.Threading.Thread.Sleep(500);
        if (exeProcess != null)
        {
            if (!exeProcess.HasExited)
            {
                exeProcess.Kill();
            }
        }

        if (processThread != null)
        {
            processThread.Abort();
        }
    }

    public void StartProcess(Action runningCb)
    {
        //processThread = new System.Threading.Thread(new System.Threading.ThreadStart(StartProcessThread));
        //processThread.Name = "StartProcessThread";
        //processThread.Start();

        StartCoroutine(StartProcessThread(runningCb));
    }

    //private void StartProcessThread()
    private IEnumerator StartProcessThread(Action runningCb)
    {
        StringBuilder argumentStringSb = new StringBuilder(string.Empty);
        argumentStringSb.Append("-u ");  // Makes stdout unbuffered, so that prints are shown as they occur in the Python code and not all at the end
        argumentStringSb.Append($"\"{pythonScriptPath}\"");
        foreach (string arg in additionalArguments)
        {
            argumentStringSb.Append($" {arg}");
        }

        //string argumentString = "\"" + pythonScriptPath + "\"";
        //foreach (string arg in additionalArguments)
        //{
        //    argumentString += " " + arg;
        //}

        //System.Diagnostics.ProcessStartInfo startInfo = new System.Diagnostics.ProcessStartInfo
        //{
        //    CreateNoWindow = true,
        //    UseShellExecute = false,
        //    FileName = pythonPath,
        //    //WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden,
        //    Arguments = argumentString,
        //    // RedirectStandardError = true,  // testing if things improve if no output is read
        //    // RedirectStandardOutput = true
        //};

        System.Diagnostics.ProcessStartInfo startInfo = new System.Diagnostics.ProcessStartInfo
        {
            CreateNoWindow = true,
            UseShellExecute = false, // Set to true to see program output for debugging
            FileName = pythonPath,
            Arguments = argumentStringSb.ToString(),
            RedirectStandardError = true,
            RedirectStandardOutput = true
        };

        bool outputOccured = false;
        void OutputDataReceived(object sender, System.Diagnostics.DataReceivedEventArgs e)
        {
            try
            {
                if (e.Data == null)
                {
                    return;
                }
                outputOccured = true;
                Debug.Log($"Kinova server: {e.Data.Trim().Replace("\n", "")}");
            }
            catch (Exception ex)
            {
                Debug.LogError(ex);
            }
        }

        exeProcess = new System.Diagnostics.Process();
        exeProcess.OutputDataReceived += OutputDataReceived;
        exeProcess.ErrorDataReceived += OutputDataReceived;
        exeProcess.StartInfo = startInfo;

        Debug.Log(string.Format("{0} {1} {2}", processName, startInfo.FileName, startInfo.Arguments));

        exeProcess.Start();
        exeProcess.BeginOutputReadLine();

        yield return new WaitUntil(() => { return outputOccured; });
        runningCb?.Invoke();
        yield return new WaitUntil(() => { return exeProcess.HasExited; });

        Debug.Log("Python process has exited.");

        //Debug.Log(string.Format("{0} starting, calling: {1} {2}", processName, startInfo.FileName, startInfo.Arguments));
        //exeProcess = System.Diagnostics.Process.Start(startInfo);

        //processIsRunning = true;

        //exeProcess.OutputDataReceived += ProcessOutputHandler;
        //exeProcess.ErrorDataReceived += ProcessOutputHandler;
        //// exeProcess.BeginOutputReadLine();  // testing if things improve if no output is read
        //// exeProcess.BeginErrorReadLine();

        //while (!exeProcess.HasExited)
        //{
        //    System.Threading.Thread.Sleep(100);
        //}

        //Debug.Log(string.Format("{0} end", processName));


        //processIsRunning = false;
    }

    //private void ProcessOutputHandler(object sendingProcess, System.Diagnostics.DataReceivedEventArgs outLine)
    //{
    //    //if (!string.IsNullOrEmpty(outLine.Data))
    //    {
    //        // This causes problems if the server is running too long, because for some reason this handler only
    //        // gets called when the server script terminates - but the server script's output still gets written into a buffer somewhere.
    //        Debug.Log(string.Format("{0}: {1}", processName, outLine.Data));
    //    }
    //}
}
