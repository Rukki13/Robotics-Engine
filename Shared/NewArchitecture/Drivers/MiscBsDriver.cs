using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

// We are coding in the fast lane today! Written for Ekoda, PLEASE delete it after that.
public class MiscBsDriver : Driver, IMiscBsDriver
{
    [Configurable]
    public string atlasCopcoEkodaExePath;

    [Configurable]
    public string atlasCopcoEkodaOutputPath;

    [Configurable]
    public string zividAppExePath;

    private readonly CancellationTokenSource _cancel = new();
    private readonly CancellationToken _token;

    public override void Initialize()
    {
        base.Initialize();
        if (ownership == Ownership.Local)
        {

        }
    }

    protected override void Update()
    {
        base.Update();
        if (ownership == Ownership.Local)
        {
        }
    }

    protected override void OnApplicationQuit()
    {
        base.OnApplicationQuit();
        if (ownership == Ownership.Local)
        {
            _cancel.Cancel();
        }
    }

    (float peakTorque, float torque, string torqueUnit) IMiscBsDriver.GetAtlasCopcoData()
    {
        if (File.Exists(atlasCopcoEkodaExePath))
        {
            Task t = StartProcessTask(atlasCopcoEkodaExePath);
            t.Wait();

            if (File.Exists(atlasCopcoEkodaOutputPath))
            {
                string atlasCopcoOutput = File.ReadAllText(atlasCopcoEkodaOutputPath);
                string[] split = atlasCopcoOutput.Split(";");

                try
                {
                    float peakTorque = float.Parse(split[0]) / 100.0f;
                    float torque = float.Parse(split[1]) / 100.0f;

                    return new(peakTorque, torque, split[2]);
                }
                catch (Exception ex)
                {
                    Debug.LogError($"Atlas Copco output parse error: {ex}");
                }
            }
        }

        return new(0, 0, "ERROR");
    }

    void IMiscBsDriver.RunZividProgram()
    {
        if (File.Exists(zividAppExePath))
        {
            Task t = StartProcessTask(zividAppExePath);
            t.Wait();
        }
    }

    private Task StartProcessTask(string exePath)
    {
        return Task.Run(() =>
        {
            try
            {
                // Just in case we need some arguments
                StringBuilder argumentStringSb = new(string.Empty);

                System.Diagnostics.ProcessStartInfo startInfo = new()
                {
                    CreateNoWindow = true,
                    UseShellExecute = false, // Set to true to see program output for debugging
                    FileName = exePath,
                    Arguments = argumentStringSb.ToString(),
                    RedirectStandardError = true,
                    RedirectStandardOutput = true
                };

                List<string> output = new();

                void OutputDataReceived(object sender, System.Diagnostics.DataReceivedEventArgs e)
                {
                    try
                    {
                        if (e.Data == null)
                        {
                            return;
                        }
                        string outputLine = e.Data.Trim().Replace("\n", "");
                        Debug.Log($"EXE: {outputLine}\n({exePath})");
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

                while (!newProcess.HasExited && !_token.IsCancellationRequested)
                {
                    Thread.Sleep(50);
                }
                Debug.Log($"{exePath} process has exited.");
            }
            catch (Exception ex)
            {
                Debug.LogError($"Error running {exePath}: {ex}");
            }
        }, _token);
    }
}
