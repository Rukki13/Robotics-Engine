using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

public class MightyZAPClient
{
    private string _pythonPath;
    private string _serialPort;
    private int _deviceId;

    private string pythonScriptPath;

    public MightyZAPClient(string pythonPath, string serialPort, int deviceId)
    {
        if (string.IsNullOrEmpty(pythonPath))
        {
            _pythonPath = "python";
        }
        else
        {
            _pythonPath = pythonPath;
        }
        _serialPort = serialPort;
        _deviceId = deviceId;

        pythonScriptPath = Path.Combine(Application.streamingAssetsPath, "Python", "MightyZAP", "MightyZAPcli.py");
    }
   
    public Task Open()
    {
        return Goto(90f, 100f);
    }

    public Task Close()
    {
        return Goto(40f, 100f);
    }

    public Task Goto(float goalPercent, float speedPercent)
    {
        if (goalPercent < 0 || goalPercent > 100)
        {
            throw new ArgumentException("Goal is a percentage value", "goalPercent");
        }
        if (speedPercent < 0 || speedPercent > 100)
        {
            throw new ArgumentException("Speed is a percentage value", "speedPercent");
        }

        return Task.Run(() =>
        {
            int goalArg = (int)(goalPercent * 100);
            int speedArg = (int)(speedPercent * 100);

            StringBuilder argumentStringSb = new(string.Empty);
            argumentStringSb.Append("-u ");  // Makes stdout unbuffered, so that prints are shown as they occur in the Python code and not all at the end
            argumentStringSb.Append($"\"{pythonScriptPath}\" ");
            argumentStringSb.Append($"{_serialPort} ");
            argumentStringSb.Append($"{_deviceId} ");
            argumentStringSb.Append($"{goalArg} ");
            argumentStringSb.Append($"{speedArg}");

            System.Diagnostics.ProcessStartInfo startInfo = new()
            {
                CreateNoWindow = true,
                UseShellExecute = false, // Set to true to see program output for debugging
                FileName = _pythonPath,
                Arguments = argumentStringSb.ToString(),
                RedirectStandardError = true,
                RedirectStandardOutput = true
            };

            void OutputDataReceived(object sender, System.Diagnostics.DataReceivedEventArgs e)
            {
                try
                {
                    if (e.Data == null)
                    {
                        return;
                    }
                    string outputLine = e.Data.Trim().Replace("\n", "");
                    Debug.Log($"PY: {outputLine}\n({pythonScriptPath})");
                }
                catch (Exception ex)
                {
                    Debug.LogError(ex);
                }
            }

            System.Diagnostics.Process newProcess = new();
            newProcess.OutputDataReceived += OutputDataReceived;
            newProcess.ErrorDataReceived += OutputDataReceived;
            newProcess.StartInfo = startInfo;

            Debug.Log(string.Format("{0} {1}", startInfo.FileName, startInfo.Arguments));

            newProcess.Start();
            newProcess.BeginOutputReadLine();

            while (!newProcess.HasExited)
            {
                Thread.Sleep(50);
            }
            Debug.Log("Python process has exited.");
            Thread.Sleep(100);
        });
    }
}
