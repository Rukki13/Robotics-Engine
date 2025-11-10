using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

public class StartPythonProcess
{
    private string pythonPath;
    private readonly List<System.Diagnostics.Process> processes = new();

    public StartPythonProcess(string pythonPath)
    {
        if (string.IsNullOrEmpty(pythonPath))
        {
            this.pythonPath = "python";
        }
        else
        {
            this.pythonPath = pythonPath;
        }
        Debug.Log(string.Format("Python path: {0}", this.pythonPath));
    }

    ~StartPythonProcess()
    {
        Thread.Sleep(500);
        foreach (System.Diagnostics.Process newProcess in processes)
        {
            if (!newProcess.HasExited)
            {
                newProcess.Kill();
            }
        }
    }

    public void StartScript(string pythonScriptPath, string[] additionalArguments = null, Action runningCb = null,
                            Action<List<string>> finishedCb = null)
    {
        additionalArguments ??= Array.Empty<string>();
        StartProcessTask(pythonScriptPath, additionalArguments, runningCb, false, finishedCb);
    }

    public void StartContiuousScript(string pythonScriptPath, string[] additionalArguments = null,
                                     Action runningCb = null, Action<System.Diagnostics.Process> processCb = null,
                                     Action<string> outputFunction = null)
    {
        additionalArguments ??= Array.Empty<string>();
        StartProcessTask(pythonScriptPath, additionalArguments, runningCb, true, null, processCb, outputFunction);
    }

    private Task StartProcessTask(string pythonScriptPath, string[] additionalArguments, Action runningCb,
                                       bool continuous, Action<List<string>> finishedCb = null,
                                       Action<System.Diagnostics.Process> processCb = null,
                                       Action<string> outputFunction = null)
    {
        return Task.Run(() =>
        {
            StringBuilder argumentStringSb = new(string.Empty);
            argumentStringSb.Append("-u ");  // Makes stdout unbuffered, so that prints are shown as they occur in the Python code and not all at the end
            argumentStringSb.Append($"\"{pythonScriptPath}\"");
            foreach (string arg in additionalArguments)
            {
                argumentStringSb.Append($" {arg}");
            }

            System.Diagnostics.ProcessStartInfo startInfo = new()
            {
                CreateNoWindow = true,
                UseShellExecute = false, // Set to true to see program output for debugging
                FileName = pythonPath,
                Arguments = argumentStringSb.ToString(),
                RedirectStandardError = true,
                RedirectStandardOutput = true
            };

            if (continuous)
            {
                startInfo.RedirectStandardInput = true;
            }

            List<string> output = new();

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
                    string outputLine = e.Data.Trim().Replace("\n", "");
                    output.Add(outputLine);
                    Debug.Log($"PY: {outputLine}\n({pythonScriptPath})");
                }
                catch (Exception ex)
                {
                    Debug.LogError(ex);
                }
            }

            System.Diagnostics.Process newProcess = new();
            if (continuous)
            {
                newProcess.OutputDataReceived += (s, e) =>
                {
                    try
                    {
                        if (e.Data == null)
                        {
                            return;
                        }
                        outputFunction?.Invoke(e.Data.Trim());
                    }
                    catch (Exception ex)
                    {
                        Debug.LogError($"{ex}");
                    }
                };
                newProcess.ErrorDataReceived += (s, e) =>
                {
                    try
                    {
                        if (e.Data == null)
                        {
                            return;
                        }
                        outputFunction?.Invoke(e.Data.Trim());
                    }
                    catch (Exception ex)
                    {
                        Debug.LogError($"{ex}");
                    }
                };
            }
            else
            {
                newProcess.OutputDataReceived += OutputDataReceived;
                newProcess.ErrorDataReceived += OutputDataReceived;
            }
            newProcess.StartInfo = startInfo;
            processes.Add(newProcess);

            Debug.Log(string.Format("{0} {1}", startInfo.FileName, startInfo.Arguments));

            newProcess.Start();
            newProcess.BeginOutputReadLine();

            if (continuous)
            {
                processCb?.Invoke(newProcess);
            }

            while (!outputOccured)
            {
                Thread.Sleep(50);
            }
            runningCb?.Invoke();

            if (!continuous)
            {
                while (!newProcess.HasExited)
                {
                    Thread.Sleep(50);
                }
                finishedCb?.Invoke(output);
                Debug.Log("Python process has exited.");
            }
        });
    }
}
